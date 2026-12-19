#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>
    /// Plays the game by itself and takes screenshots, to check a build without touching it.
    /// Development builds only:  PehliTankhwah.exe -autoplay give -shots C:\folder
    /// Add  -from 9  to start at that step of GameFlow.Steps.
    /// </summary>
    public class AutoPlay : MonoBehaviour, IInputSource
    {
        int choice;
        string folder;
        float nextShot;
        int shot;
        bool leftWarning;
        ChaseDirector director;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-autoplay");
            if (at < 0) return;
            var auto = new GameObject("AutoPlay").AddComponent<AutoPlay>();
            DontDestroyOnLoad(auto.gameObject);
            auto.choice = at + 1 < args.Length && args[at + 1] == "give" ? 1 : 2;
            int shots = Array.IndexOf(args, "-shots");
            if (shots >= 0 && shots + 1 < args.Length)
            {
                auto.folder = args[shots + 1];
                Directory.CreateDirectory(auto.folder);
            }
            GameInput.Source = auto;
            Application.runInBackground = true; // keep playing when another window is clicked
            int from = Array.IndexOf(args, "-from");
            if (from >= 0 && from + 1 < args.Length && int.TryParse(args[from + 1], out int step)) GameFlow.Go(step);
            GameFlow.StepStarted += step =>
            {
                Debug.Log($"[AutoPlay] {Time.realtimeSinceStartup:0}s {step.World} {step.Cut}   previous scene {auto.Fps():0} fps, slowest frame {auto.slowest * 1000f:0} ms");
                auto.frames = 0;
                auto.since = Time.realtimeSinceStartup;
                auto.slowest = 0f;
                if (step.World != "F_Warning") auto.leftWarning = true;
                else if (auto.leftWarning) Application.Quit(); // back at the start: one full run done
            };
        }

        public float Steer
        {
            get
            {
                if (!director) director = FindAnyObjectByType<ChaseDirector>();
                if (!director) return 0f;
                if (director.GapOverride.HasValue) return Mathf.Sin(Time.time * 9f) > 0f ? 1f : -1f;
                // Weave around whatever is ahead by aiming for the clearer side.
                var bike = director.bike;
                float aim = -bike.HalfWidth * 0.35f;
                Vector3 origin = director.path.Position(bike.Distance, bike.Lateral) + Vector3.up * 0.7f;
                if (Physics.SphereCast(origin, 0.5f, director.path.Forward(bike.Distance), out var hit, 32f, ~0, QueryTriggerInteraction.Ignore))
                {
                    float d = director.path.ClosestDistance(hit.collider.bounds.center);
                    Vector3 right = Vector3.Cross(Vector3.up, director.path.Forward(d));
                    float side = Vector3.Dot(hit.collider.bounds.center - director.path.Position(d), right);
                    aim = side > 0f ? -bike.HalfWidth * 0.6f : bike.HalfWidth * 0.6f;
                    held = aim;
                    heldUntil = Time.time + 0.6f;
                }
                else if (Time.time < heldUntil) aim = held;
                return Mathf.Clamp((aim - bike.Lateral) * 1.5f, -1f, 1f);
            }
        }

        float held, heldUntil, since, slowest;
        int frames;

        float Fps() => frames / Mathf.Max(0.01f, Time.realtimeSinceStartup - since);

        public float Throttle => 1f;
        // Not during the real footage, where SPACE skips a clip.
        public bool KickPressed => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "F_Facts" && Time.frameCount % 40 == 0 && Time.timeSinceLevelLoad > 2f;
        public bool SkipPressed => false;
        public int Choice => Time.timeSinceLevelLoad > 18f ? choice : 0;

        void Update()
        {
            frames++;
            if (Time.unscaledDeltaTime > 3f) Debug.LogWarning($"[AutoPlay] froze for {Time.unscaledDeltaTime:0.0}s");
            if (Time.timeSinceLevelLoad > 1f) slowest = Mathf.Max(slowest, Time.unscaledDeltaTime);
            if (folder == null || Time.unscaledTime < nextShot) return;
            nextShot = Time.unscaledTime + 2f;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{shot++:000}.png"));
        }
    }
}
#endif
