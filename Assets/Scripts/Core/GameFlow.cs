using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PehliTankhwah
{
    public enum Ending { None, Gave, Refused }

    /// <summary>
    /// Plays the whole game in order. Each scene calls GameFlow.Next() when it is finished.
    /// A step is a world scene, plus an optional cutscene scene loaded on top of it.
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        public readonly struct Step
        {
            public readonly string World, Cut;
            public Step(string world, string cut = null) { World = world; Cut = cut; }
        }

        public static readonly Step[] Steps =
        {
            new Step("F_Warning"),
            new Step("W_Title"),
            new Step("W_Home", "C_Home"),
            new Step("W_Street", "C_Morning"),
            new Step("W_Office", "C_Office"),
            new Step("W_Chase"),
            new Step("W_Lane", "C_Choice"),
            new Step("W_Lane", "C_After"),
            new Step("W_Home", "C_Waiting"),
            new Step("F_Facts"),
        };

        /// <summary>What the player chose in the lane.</summary>
        public static Ending Ending { get; set; }
        public static event Action<Step> StepStarted;

        static GameFlow runner;
        static int current = -1;
        static bool loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            runner = null;
            current = -1;
            loading = false;
            Ending = Ending.None;
            StepStarted = null;
        }

        public static void Next()
        {
            if (loading) return;
            if (current < 0) current = IndexOfOpenScene(); // Play was pressed in the middle of the game
            Go(current + 1);
        }

        public static void Go(int step)
        {
            if (loading) return;
            if (!runner)
            {
                runner = new GameObject("GameFlow").AddComponent<GameFlow>();
                DontDestroyOnLoad(runner.gameObject);
            }
            if (step >= Steps.Length) step = 0; // after the credits, back to the first screen
            if (step == 0) Ending = Ending.None;
            loading = true;
            runner.StartCoroutine(runner.Load(step));
        }

        static int IndexOfOpenScene()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                string open = SceneManager.GetSceneAt(i).name;
                int byCut = Array.FindIndex(Steps, s => s.Cut == open);
                if (byCut >= 0) return byCut;
            }
            return Array.FindIndex(Steps, s => s.World == SceneManager.GetActiveScene().name);
        }

        IEnumerator Load(int step)
        {
            yield return GameUi.I.Fade(1f, 0.8f);
            // A scene that is not in Build Settings is skipped, so an unfinished game still runs.
            while (step < Steps.Length && !Ready(Steps[step])) step++;
            if (step >= Steps.Length)
            {
                Debug.LogError("No more scenes in Build Settings to load.");
                loading = false;
                yield break;
            }

            current = step;
            Time.timeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Speech.Stop();
            GameUi.I.ResetForNewScene();
            yield return SceneManager.LoadSceneAsync(Steps[step].World, LoadSceneMode.Single);
            if (Steps[step].Cut != null)
                yield return SceneManager.LoadSceneAsync(Steps[step].Cut, LoadSceneMode.Additive);
            loading = false;
            StepStarted?.Invoke(Steps[step]);
            yield return GameUi.I.Fade(0f, 0.8f);
        }

        static bool Ready(Step step)
        {
            foreach (string scene in new[] { step.World, step.Cut })
            {
                if (scene == null || Application.CanStreamedLevelBeLoaded(scene)) continue;
                Debug.LogWarning($"Scene '{scene}' is not in Build Settings. Skipping this step.");
                return false;
            }
            return true;
        }
    }
}
