using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>
    /// Runs scenes 4 to 6: the first kick-start, the calm ride, being followed, the chase,
    /// the false escape and the stall. Every run ends in the same lane, whatever the player does.
    /// </summary>
    public class ChaseDirector : MonoBehaviour
    {
        public enum Stage { Parked, Riding, Confronted, Stalling, Stalled, Closing, Caught }

        public ChasePath path;
        public BikeController bike;
        public KickStart kick;
        public ChaserAI chaser;
        [Tooltip("Close-ups of the robbers when they first arrive. Optional.")]
        public RobberIntro intro;
        [Tooltip("Where the bike dies. The phone rings here.")]
        public Transform stallPoint;

        [Header("Tuning")]
        public float minimumGap = 4f;
        public float gapLostPerCrash = 3f;
        public float crashMemory = 6f;
        public float chaseMinSpeed = 9f;
        public float confrontSeconds = 2.5f;
        public float confrontTimeScale = 0.35f;
        public float homeAfterStall = 400f;
        [Tooltip("If the player does nothing, the kicks happen anyway after this long.")]
        public float freezeSeconds = 10f;
        [Tooltip("Go on to the choice scene when caught.")]
        public bool loadNextScene = true;

        public Stage Current { get; private set; } = Stage.Parked;
        public ChaseBeat Beat { get; private set; }
        public bool MirrorBroken { get; private set; }
        /// <summary>True while the camera is off the player. The HUD hides.</summary>
        public bool Cinematic { get; set; }
        /// <summary>Set by ShakeOff while the robbers are close enough to grab.</summary>
        public float? GapOverride { get; set; }
        public float MetresToHome => Mathf.Max(0f, stallDistance + homeAfterStall - bike.Distance);

        public event Action<ChaseBeat> BeatEntered;
        public event Action Confronted;     // they pull level
        public event Action MirrorBreaks;   // a shot hits the mirror
        public event Action EngineDied;
        public event Action PhoneRings;
        public event Action HeadlightAhead;
        public event Action Caught;

        readonly List<ChaseBeat> beats = new List<ChaseBeat>();
        readonly List<float> crashTimes = new List<float>();
        float stallDistance;
        float normalTimeScale = 1f;
        bool slowed;

        void Awake()
        {
            foreach (var beat in GetComponentsInChildren<ChaseBeat>())
            {
                beat.StartDistance = path.ClosestDistance(beat.transform.position);
                beats.Add(beat);
            }
            beats.Sort((a, b) => a.StartDistance.CompareTo(b.StartDistance));
            stallDistance = path.ClosestDistance(stallPoint.position);
            if (beats.Count == 0) Debug.LogError("ChaseDirector has no ChaseBeat children.", this);
        }

        void OnEnable()
        {
            bike.Crashed += OnCrash;
            kick.Started += OnEngineStarted;
            kick.Kicked += OnKicked;
            kick.Failed += OnKickFailed;
        }

        void OnDisable()
        {
            bike.Crashed -= OnCrash;
            kick.Started -= OnEngineStarted;
            kick.Kicked -= OnKicked;
            kick.Failed -= OnKickFailed;
            EndSlowMotion();
        }

        void Start()
        {
            EnterBeat(beats[0]);
            StartCoroutine(CallHome());
        }

        IEnumerator CallHome()
        {
            GameUi.I.ShowPhone("Sana", "on call");
            yield return new WaitForSeconds(1.2f);
            yield return new WaitForSeconds(Speech.Say("Bike_01") + 0.3f);
            yield return new WaitForSeconds(Speech.Say("Bike_02") + 0.3f);
            GameUi.I.HidePhone();
            BeginKicks(true);
        }

        public ChaseBeat BeatAt(float distance)
        {
            ChaseBeat found = beats[0];
            foreach (var beat in beats)
            {
                if (beat.StartDistance > distance) break;
                found = beat;
            }
            return found;
        }

        public float TrafficAt(float distance) => BeatAt(distance).traffic;

        public static float GapAfterCrashes(float gap, int crashes, float lostPerCrash, float minimum) =>
            Mathf.Max(minimum, gap - crashes * lostPerCrash);

        void FixedUpdate()
        {
            if (Current != Stage.Riding) return;
            var beat = BeatAt(bike.Distance);
            if (beat != Beat) EnterBeat(beat);
            if (Current != Stage.Riding) return;

            crashTimes.RemoveAll(t => Time.time - t > crashMemory);
            chaser.TargetGap = GapOverride ?? GapAfterCrashes(Beat.targetGap, crashTimes.Count, gapLostPerCrash, minimumGap);
            if (Beat.phase == ChasePhase.FalseEscape && chaser.Visible && chaser.Gap > 60f) chaser.Hide();
            if (bike.Distance >= stallDistance) StartCoroutine(Stall());
        }

        void EnterBeat(ChaseBeat beat)
        {
            var previous = Beat;
            Beat = beat;
            bike.MaxSpeed = beat.maxSpeed;
            bike.HalfWidth = beat.halfWidth;
            bike.MinSpeed = beat.phase == ChasePhase.Calm ? 0f : chaseMinSpeed;

            if (beat.phase == ChasePhase.Followed)
            {
                chaser.AppearBehind(beat.targetGap + 15f);
                Speech.Say("Ride_01");
            }
            else if (beat.phase == ChasePhase.Chase && (previous == null || previous.phase != ChasePhase.Chase))
            {
                if (!chaser.Visible) chaser.AppearBehind(20f);
                StartCoroutine(Confront());
            }
            else if (beat.phase == ChasePhase.FalseEscape)
            {
                chaser.headlight.SetActive(false);
                Speech.Say("Ride_03");
            }

            if (beat.breaksMirror && !MirrorBroken)
            {
                MirrorBroken = true;
                MirrorBreaks?.Invoke();
            }
            BeatEntered?.Invoke(beat);
            beat.onEnter?.Invoke();
        }

        IEnumerator Confront()
        {
            Current = Stage.Confronted;
            if (intro) yield return intro.Play();
            chaser.TargetGap = 1f;
            chaser.SideOffset = bike.Lateral > 0f ? -1.6f : 1.6f;
            float giveUp = Time.time + 5f;
            while (chaser.Gap > 3f && Time.time < giveUp) yield return null;

            normalTimeScale = Time.timeScale;
            Time.timeScale = normalTimeScale * confrontTimeScale;
            slowed = true;
            GameUi.I.FilmBars(true);
            Confronted?.Invoke();
            Speech.Say("Ride_02");
            yield return new WaitForSeconds(confrontSeconds * confrontTimeScale);
            EndSlowMotion();
            GameUi.I.FilmBars(false);
            if (intro) intro.HandBack();

            chaser.SideOffset = 0f;
            Current = Stage.Riding;
            GameUi.I.Prompt("RUN");
            yield return new WaitForSeconds(1.5f);
            GameUi.I.Prompt("");
        }

        void EndSlowMotion()
        {
            if (!slowed) return;
            slowed = false;
            Time.timeScale = normalTimeScale;
        }

        IEnumerator Stall()
        {
            Current = Stage.Stalling;
            chaser.Hide();
            bike.EngineOn = false;
            EngineDied?.Invoke();
            while (bike.Speed > 0f) yield return null;
            yield return new WaitForSeconds(1.5f);
            Current = Stage.Stalled;
            BeginKicks(false);
        }

        void BeginKicks(bool engineWillStart)
        {
            kick.Begin(engineWillStart);
            GameUi.I.Prompt("SPACE  kick-start");
            StartCoroutine(KickForFrozenPlayer());
        }

        IEnumerator KickForFrozenPlayer()
        {
            int seen = 0;
            float deadline = Time.time + freezeSeconds;
            while (kick.Active)
            {
                if (kick.Kicks != seen)
                {
                    seen = kick.Kicks;
                    deadline = Time.time + freezeSeconds;
                }
                else if (Time.time > deadline) kick.TryKick();
                yield return null;
            }
        }

        void OnKicked(int number)
        {
            if (Current == Stage.Stalled && number == kick.kicksNeeded - 1) StartCoroutine(PhoneThenHeadlight());
        }

        IEnumerator PhoneThenHeadlight()
        {
            PhoneRings?.Invoke();
            GameUi.I.ShowPhone("Sana", "calling...");
            yield return new WaitForSeconds(2f);
            chaser.AppearAhead(35f);
            HeadlightAhead?.Invoke();
        }

        void OnEngineStarted()
        {
            bike.EngineOn = true;
            Current = Stage.Riding;
            GameUi.I.Prompt("");
        }

        void OnKickFailed() => StartCoroutine(CloseIn());

        IEnumerator CloseIn()
        {
            Current = Stage.Closing;
            GameUi.I.Prompt("");
            while (!chaser.Visible) yield return null; // a quick player can kick before the headlight
            yield return new WaitForSeconds(1.5f);
            chaser.CloseIn();
            while (chaser.Distance - bike.Distance > 4.5f) yield return null;
            Current = Stage.Caught;
            Caught?.Invoke();
            yield return new WaitForSeconds(1f);
            if (loadNextScene) GameFlow.Next();
        }

        void OnCrash(float speedLoss) => crashTimes.Add(Time.time);
    }
}
