using System.Collections;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>Engines, heartbeat, horns and music for the ride. Needs no wiring beyond the references.</summary>
    public class ChaseAudio : MonoBehaviour
    {
        public ChaseDirector director;
        public BikeController bike;
        public KickStart kick;
        public ShakeOff shakeOff;
        public TrafficSpawner traffic;

        AudioSource engine, robbers, wind, heart, breath, ring;
        float nextHorn;

        void Awake()
        {
            engine = GameAudio.Loop(gameObject, "engine_old");
            robbers = GameAudio.Loop(gameObject, "engine_robber");
            wind = GameAudio.Loop(gameObject, "wind_rush");
            heart = GameAudio.Loop(gameObject, "heartbeat");
            breath = GameAudio.Loop(gameObject, "breathing");
            ring = GameAudio.Loop(gameObject, "ringtone");
            ring.Stop();
        }

        void OnEnable()
        {
            director.BeatEntered += OnBeat;
            director.Confronted += OnConfronted;
            director.MirrorBreaks += OnMirror;
            director.EngineDied += OnEngineDied;
            director.PhoneRings += OnPhone;
            director.HeadlightAhead += OnHeadlight;
            bike.Crashed += OnCrash;
            kick.Kicked += OnKick;
            kick.Started += OnStarted;
            shakeOff.Grabbed += OnGrab;
        }

        void OnDisable()
        {
            director.BeatEntered -= OnBeat;
            director.Confronted -= OnConfronted;
            director.MirrorBreaks -= OnMirror;
            director.EngineDied -= OnEngineDied;
            director.PhoneRings -= OnPhone;
            director.HeadlightAhead -= OnHeadlight;
            bike.Crashed -= OnCrash;
            kick.Kicked -= OnKick;
            kick.Started -= OnStarted;
            shakeOff.Grabbed -= OnGrab;
        }

        void OnBeat(ChaseBeat beat)
        {
            var audio = GameAudio.I;
            switch (beat.phase)
            {
                case ChasePhase.Calm:
                    audio.Music("home", 0.4f);
                    audio.Ambience("city_night", 0.45f);
                    break;
                case ChasePhase.Followed:
                    audio.Music("drone", 0.6f, 6f);
                    audio.Ambience("night", 0.3f, 5f);
                    break;
                case ChasePhase.Chase:
                    audio.Music("chase", 0.6f, 0.6f);
                    break;
                case ChasePhase.FalseEscape:
                    audio.Music("", 0f, 2.5f);
                    StartCoroutine(WarmthReturns());
                    break;
            }
        }

        IEnumerator WarmthReturns()
        {
            yield return new WaitForSeconds(5f);
            if (director.Current == ChaseDirector.Stage.Riding) GameAudio.I.Music("home", 0.5f, 4f);
        }

        void OnConfronted() => GameAudio.I.Play("skid", 0.6f);
        void OnGrab() => GameAudio.I.Play("whoosh", 0.8f);
        void OnHeadlight() => GameAudio.I.Music("drone", 0.75f, 0.3f);

        void OnMirror()
        {
            GameAudio.I.Play("gunshot", 0.9f);
            GameAudio.I.Play("glass", 0.8f);
        }

        void OnEngineDied()
        {
            GameAudio.I.Play("engine_die", 0.8f);
            GameAudio.I.Music("", 0f, 1.5f);
        }

        void OnPhone()
        {
            ring.volume = 0.7f;
            ring.Play();
        }


        void OnCrash(float loss)
        {
            GameAudio.I.Play("crash", 0.5f + loss);
            GameAudio.I.Play("skid", 0.35f);
        }

        void OnKick(int number)
        {
            bool starts = number == kick.kicksNeeded && director.Current == ChaseDirector.Stage.Parked;
            if (!starts) GameAudio.I.Play("kick_fail", 0.8f);
        }

        void OnStarted() => GameAudio.I.Play("engine_start", 0.8f);

        void Update()
        {
            float dt = Time.deltaTime;
            float pace = Mathf.Clamp01(bike.Speed / 28f);
            engine.pitch = 0.75f + pace * 0.95f;
            Ease(engine, bike.EngineOn ? 0.3f + pace * 0.22f : 0f, 1.5f, dt);
            Ease(wind, pace * pace * 0.4f, 1f, dt);

            var chaser = director.chaser;
            bool behind = chaser.Visible && director.Current < ChaseDirector.Stage.Stalling
                          && director.Beat.phase != ChasePhase.FalseEscape;
            float near = behind ? Mathf.Clamp01(1f - chaser.Gap / 45f) : 0f;
            bool closing = director.Current >= ChaseDirector.Stage.Closing;
            if (closing) near = 0.45f;
            robbers.pitch = closing ? 0.7f : 0.9f + pace * 0.8f;
            Ease(robbers, near * 0.6f, 0.8f, dt);

            bool trapped = director.Current >= ChaseDirector.Stage.Stalled;
            float fear = trapped ? 1f : near;
            heart.pitch = 1f + fear * 0.8f;
            Ease(heart, fear * 0.75f, 0.4f, dt);
            Ease(breath, trapped ? 0.55f : near * 0.45f, 0.25f, dt);

            Horns();
        }

        static void Ease(AudioSource source, float target, float perSecond, float dt) =>
            source.volume = Mathf.MoveTowards(source.volume, target, perSecond * dt);

        void Horns()
        {
            if (Time.time < nextHorn || bike.Speed < 8f) return;
            foreach (var car in traffic.Active)
            {
                float ahead = car.Distance - bike.Distance;
                if (!car.Oncoming || ahead < 5f || ahead > 28f || Mathf.Abs(car.Lateral - bike.Lateral) > 2f) continue;
                nextHorn = Time.time + 2.5f;
                GameAudio.I.Play(car.name.StartsWith("Minibus") || car.name.StartsWith("Truck") ? "horn_bus" : "horn_car", 0.6f);
                return;
            }
        }
    }
}
