using System;
using System.Collections;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>Robber 2 grabs at the player. Swerve left and right to shake them off.</summary>
    public class ShakeOff : MonoBehaviour
    {
        public ChaseDirector director;
        public BikeController bike;
        public int swervesNeeded = 4;
        public float secondsAllowed = 3.5f;
        public float penalty = 0.35f;

        public event Action Grabbed;
        public event Action<bool> Finished; // true if shaken off

        void OnEnable() => director.BeatEntered += OnBeat;
        void OnDisable() => director.BeatEntered -= OnBeat;

        void OnBeat(ChaseBeat beat)
        {
            if (beat.grab) StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            var chaser = director.chaser;
            director.GapOverride = 1.2f;
            chaser.SideOffset = bike.Lateral > 0f ? -0.9f : 0.9f;
            float giveUp = Time.time + 2.5f;
            while (chaser.Gap > 2.2f && Time.time < giveUp) yield return null;

            Grabbed?.Invoke();
            GameUi.I.Prompt("<  SHAKE THEM OFF  >");
            int swerves = 0, last = 0;
            float end = Time.time + secondsAllowed;
            while (Time.time < end && swerves < swervesNeeded)
            {
                float steer = GameInput.Source.Steer;
                int side = steer > 0.5f ? 1 : steer < -0.5f ? -1 : 0;
                if (side != 0 && side != last)
                {
                    last = side;
                    swerves++;
                }
                yield return null;
            }

            bool free = swerves >= swervesNeeded;
            GameUi.I.Prompt("");
            chaser.SideOffset = 0f;
            director.GapOverride = null;
            if (!free) bike.Crash(penalty);
            Finished?.Invoke(free);
        }
    }
}
