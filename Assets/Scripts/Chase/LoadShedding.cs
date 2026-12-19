using System.Collections.Generic;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>While the player is being followed, the street lights ahead go out one by one.</summary>
    public class LoadShedding : MonoBehaviour
    {
        public ChaseDirector director;
        public BikeController player;
        [Tooltip("Parent of the street light objects. Each child is switched off whole.")]
        public Transform lamps;
        public float secondsBetween = 0.9f;
        public float reach = 90f;

        readonly List<(float distance, GameObject lamp)> lit = new List<(float, GameObject)>();
        float next;

        void Start()
        {
            foreach (Transform lamp in lamps)
                lit.Add((director.path.ClosestDistance(lamp.position), lamp.gameObject));
            lit.Sort((a, b) => a.distance.CompareTo(b.distance));
        }

        void Update()
        {
            if (director.Beat == null || director.Beat.phase != ChasePhase.Followed || Time.time < next) return;
            next = Time.time + secondsBetween;
            lit.RemoveAll(l => l.distance < player.Distance);
            if (lit.Count == 0 || lit[0].distance > player.Distance + reach) return;
            lit[0].lamp.SetActive(false);
            lit.RemoveAt(0);
        }
    }
}
