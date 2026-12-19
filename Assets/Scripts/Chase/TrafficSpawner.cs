using System.Collections.Generic;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>Reuses a fixed set of vehicles, so nothing is created during the chase.</summary>
    public class TrafficSpawner : MonoBehaviour
    {
        public ChasePath path;
        public BikeController player;
        public ChaseDirector director;
        public TrafficVehicle[] prefabs = new TrafficVehicle[0];
        [Tooltip("8 for weak PCs, up to 20 on Hamza's PC.")]
        public int poolSize = 8;
        public float spawnAhead = 110f;
        public float removeBehind = 60f;
        [Tooltip("Smallest distance between vehicles when one appears.")]
        public float spacing = 22f;
        public float laneOffset = 2f;

        public List<TrafficVehicle> Active { get; } = new List<TrafficVehicle>();
        readonly List<TrafficVehicle> idle = new List<TrafficVehicle>();
        float nextSpawn;

        /// <summary>No new vehicles, and the ones near the player leave. Used during cinematics.</summary>
        public bool Paused { get; set; }

        void Start()
        {
            if (prefabs.Length == 0) return;
            for (int i = 0; i < poolSize; i++)
            {
                var car = Instantiate(prefabs[i % prefabs.Length], transform);
                car.gameObject.SetActive(false);
                idle.Add(car);
            }
        }

        void FixedUpdate()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                float d = Active[i].Distance;
                bool gone = d < player.Distance - removeBehind || d > player.Distance + spawnAhead + 40f
                            || d < 2f || d > path.Length - 2f || director.TrafficAt(d) <= 0f
                            || (Paused && Mathf.Abs(d - player.Distance) < 60f);
                if (!gone) continue;
                Active[i].gameObject.SetActive(false);
                idle.Add(Active[i]);
                Active.RemoveAt(i);
            }

            if (Paused || Time.time < nextSpawn || idle.Count == 0 || player.Speed < 3f) return;
            nextSpawn = Time.time + 0.5f;
            float at = player.Distance + spawnAhead;
            if (at > path.Length - 10f || Random.value > director.TrafficAt(at)) return;
            foreach (var car in Active)
                if (Mathf.Abs(car.Distance - at) < spacing) return;

            bool oncoming = Random.value < 0.5f;
            int pick = Random.Range(0, idle.Count);
            var next = idle[pick];
            idle.RemoveAt(pick);
            // Same-direction traffic keeps left.
            next.Launch(path, at, oncoming ? laneOffset : -laneOffset, Random.Range(7f, 10f), oncoming);
            Active.Add(next);
        }
    }
}
