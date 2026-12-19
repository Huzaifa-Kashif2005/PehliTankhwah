using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PehliTankhwah.Tests
{
    public class ChaseTests
    {
        const float Speedup = 8f;

        sealed class FakePlayer : IInputSource
        {
            public float Throttle { get; set; }
            public float FixedSteer;
            public bool Kicks, Swerves;
            public int Pick;
            public float Steer => Swerves ? (Mathf.Sin(Time.time * 8f) > 0f ? 1f : -1f) : FixedSteer;
            public bool KickPressed => Kicks;
            public bool SkipPressed => false;
            public int Choice => Pick;
        }

        sealed class Log
        {
            public readonly List<string> Beats = new List<string>();
            public bool Mirror, Phone, Headlight, Caught;
            public bool? ShookOff;
            public int Crashes;
            public float SmallestGap = float.MaxValue, LargestGap, ChaseStarted, ChaseEnded;
        }

        [TearDown]
        public void Reset() => Time.timeScale = 1f;

        [Test]
        public void Path_IsEvenlySpaced_AndFindsItsOwnPoints()
        {
            var path = new GameObject("path").AddComponent<ChasePath>();
            path.Build(new[] { Vector3.zero, new Vector3(0, 0, 60), new Vector3(40, 0, 110), new Vector3(40, 0, 170) });
            for (float d = 5f; d < path.Length - 5f; d += 7.3f)
            {
                Assert.AreEqual(5f, Vector3.Distance(path.Position(d), path.Position(d + 5f)), 0.15f);
                Assert.AreEqual(d, path.ClosestDistance(path.Position(d)), 1.1f);
            }
            Vector3 side = path.Position(10f, 2f) - path.Position(10f);
            Assert.AreEqual(2f, side.magnitude, 0.01f);
            Assert.Greater(side.x, 0f, "positive lateral must be to the right");
            Object.DestroyImmediate(path.gameObject);
        }

        [Test]
        public void Robbers_SpeedUpWhenFar_SlowDownWhenClose()
        {
            Assert.Greater(ChaserAI.FollowSpeed(20f, 30f, 15f, 0.8f, 34f), 20f);
            Assert.Less(ChaserAI.FollowSpeed(20f, 5f, 15f, 0.8f, 34f), 20f);
            Assert.AreEqual(34f, ChaserAI.FollowSpeed(20f, 500f, 15f, 0.8f, 34f));
            Assert.AreEqual(9f, ChaseDirector.GapAfterCrashes(15f, 2, 3f, 4f));
            Assert.AreEqual(4f, ChaseDirector.GapAfterCrashes(8f, 9, 3f, 4f));
        }

        [Test]
        public void EverySoundTheCodeNames_Exists()
        {
            foreach (string name in new[] { "home", "chase", "drone", "after" })
                Assert.IsNotNull(Resources.Load<AudioClip>("Music/" + name), name);
            foreach (string name in new[]
                     {
                         "engine_old", "engine_robber", "engine_start", "engine_die", "kick_fail", "gunshot", "glass", "skid",
                         "crash", "horn_car", "horn_bus", "ringtone", "message", "heartbeat", "breathing", "fan", "tube_buzz",
                         "city_day", "city_night", "night", "wind_rush", "lamp_off", "paper", "whoosh", "click", "boom"
                     })
                Assert.IsNotNull(Resources.Load<AudioClip>("SFX/" + name), name);
            Assert.IsNotNull(Resources.Load<TextAsset>("Credits"));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FullThrottle_StillEndsInTheLane()
        {
            var log = new Log();
            yield return Ride(new FakePlayer { Throttle = 1f, Kicks = true, Swerves = true }, log);
            CheckStory(log);
            Assert.IsTrue(log.ShookOff == true, "swerving must shake them off");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PlayerWhoDoesNothing_StillEndsInTheLane()
        {
            var log = new Log();
            yield return Ride(new FakePlayer(), log);
            CheckStory(log);
            Assert.IsTrue(log.ShookOff == false, "doing nothing must not shake them off");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PlayerWhoBrakesAndHugsTheWall_StillEndsInTheLane()
        {
            var log = new Log();
            yield return Ride(new FakePlayer { Throttle = -1f, FixedSteer = 1f, Kicks = true }, log);
            CheckStory(log);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator WholeGame_Give() { yield return WholeGame(1, Ending.Gave); }

        [UnityTest, Timeout(600000)]
        public IEnumerator WholeGame_Refuse() { yield return WholeGame(2, Ending.Refused); }

        [UnityTest, Timeout(600000)]
        public IEnumerator WholeGame_TimeRunsOut_CountsAsRefusing() { yield return WholeGame(0, Ending.Refused); }

        static void CheckStory(Log log)
        {
            Debug.Log($"[ChaseTest] beats={string.Join(",", log.Beats)} chase={log.ChaseEnded - log.ChaseStarted:0}s " +
                      $"gap={log.SmallestGap:0.0}..{log.LargestGap:0.0}m crashes={log.Crashes} shook={log.ShookOff}");
            Assert.IsTrue(log.Caught, "the player must always be caught");
            CollectionAssert.AreEqual(new[]
            {
                "Beat_00_Followed", "Beat_01_Main", "Beat_02_Market", "Beat_02_Grab", "Beat_03_Mirror", "Beat_04_Flyover", "Beat_05_FalseEscape"
            }, log.Beats.Where(b => b != "Beat_00_Calm").ToArray());
            Assert.IsTrue(log.Mirror && log.Phone && log.Headlight);
            Assert.Greater(log.SmallestGap, 0.3f, "robbers must not pass through the player");
            Assert.Less(log.LargestGap, 45f, "the player must not lose the robbers");
            Assert.AreEqual(Speedup, Time.timeScale, 0.001f, "slow motion must end");
        }

        static IEnumerator Ride(FakePlayer input, Log log)
        {
            GameInput.Source = input;
            Random.InitState(11);
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("W_Chase");
            yield return null; // let every Start run first
            var director = Object.FindAnyObjectByType<ChaseDirector>();
            director.loadNextScene = false;
            director.BeatEntered += b => log.Beats.Add(b.name);
            director.MirrorBreaks += () => log.Mirror = true;
            director.PhoneRings += () => log.Phone = true;
            director.HeadlightAhead += () => log.Headlight = true;
            director.Caught += () => log.Caught = true;
            director.bike.Crashed += _ => log.Crashes++;
            Object.FindAnyObjectByType<ShakeOff>().Finished += free => log.ShookOff = free;
            Time.timeScale = Speedup;

            float brake = input.Throttle;
            float limit = Time.time + 900f;
            while (!log.Caught && Time.time < limit)
            {
                // Holding the brake in the calm part would just park the bike, which is allowed there.
                if (brake < 0f) input.Throttle = director.Beat.phase == ChasePhase.Calm ? 0f : brake;
                if (director.Beat.phase == ChasePhase.Chase && director.Current == ChaseDirector.Stage.Riding)
                {
                    if (log.ChaseStarted == 0f) log.ChaseStarted = Time.time;
                    log.ChaseEnded = Time.time;
                    log.SmallestGap = Mathf.Min(log.SmallestGap, director.chaser.Gap);
                    log.LargestGap = Mathf.Max(log.LargestGap, director.chaser.Gap);
                }
                yield return null;
            }
        }

        static IEnumerator WholeGame(int pick, Ending expected)
        {
            GameInput.Source = new FakePlayer { Throttle = 1f, Kicks = true, Swerves = true, Pick = pick };
            Random.InitState(5);
            var visited = new List<string>();
            var ending = Ending.None;
            void OnStep(GameFlow.Step step)
            {
                visited.Add(step.Cut ?? step.World);
                if (step.World == "F_Facts") ending = GameFlow.Ending;
                // Let go of SPACE on the second warning screen, or the next test starts mid-game.
                if (visited.Count(v => v == "F_Warning") == 2) GameInput.Source = new FakePlayer();
            }

            GameFlow.StepStarted += OnStep;
            Time.timeScale = Speedup;
            GameFlow.Go(0);
            float limit = Time.time + 1500f;
            while (Time.time < limit && visited.Count(v => v == "F_Warning") < 2) yield return null;
            GameFlow.StepStarted -= OnStep;
            GameInput.Source = new FakePlayer();

            Debug.Log("[FlowTest] " + string.Join(" > ", visited));
            CollectionAssert.AreEqual(new[]
            {
                "F_Warning", "W_Title", "C_Home", "C_Morning", "C_Office", "W_Chase", "C_Choice", "C_After", "C_Waiting", "F_Facts", "F_Warning"
            }, visited);
            Assert.AreEqual(expected, ending);
        }
    }
}
