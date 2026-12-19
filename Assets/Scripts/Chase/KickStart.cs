using System;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>The third kick starts the bike, until the night it does not.</summary>
    public class KickStart : MonoBehaviour
    {
        public int kicksNeeded = 3;
        [Tooltip("Seconds before the next kick counts. Match the kick animation.")]
        public float kickCooldown = 0.7f;

        public bool Active { get; private set; }
        public int Kicks { get; private set; }

        public event Action<int> Kicked; // which kick, starting at 1
        public event Action Started;
        public event Action Failed;

        bool willStart;
        float nextKickTime;

        public void Begin(bool engineWillStart)
        {
            willStart = engineWillStart;
            Kicks = 0;
            Active = true;
            nextKickTime = 0f;
        }

        void Update()
        {
            if (Active && GameInput.Source.KickPressed) TryKick();
        }

        /// <summary>Also called by ChaseDirector when the player freezes up.</summary>
        public void TryKick()
        {
            if (!Active || Time.time < nextKickTime) return;
            nextKickTime = Time.time + kickCooldown;
            Kicks++;
            bool last = Kicks >= kicksNeeded;
            if (last) Active = false;
            Kicked?.Invoke(Kicks);
            if (last) (willStart ? Started : Failed)?.Invoke();
        }
    }
}
