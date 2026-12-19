using UnityEngine;
using UnityEngine.Events;

namespace PehliTankhwah
{
    public enum ChasePhase { Calm, Followed, Chase, FalseEscape }

    /// <summary>
    /// One part of the ride. Place the object on the road where that part begins.
    /// Order comes from road position, not from the name.
    /// </summary>
    public class ChaseBeat : MonoBehaviour
    {
        public ChasePhase phase = ChasePhase.Chase;
        [Tooltip("How far back the robbers try to stay, in metres.")]
        public float targetGap = 15f;
        public float maxSpeed = 22f;
        [Tooltip("Half the drivable road width, in metres.")]
        public float halfWidth = 4f;
        [Range(0f, 1f)] public float traffic = 0.5f;
        [Tooltip("A shot breaks the mirror when this part begins.")]
        public bool breaksMirror;
        [Tooltip("Robber 2 grabs at the player here. Keep about 100 m clear of obstacles.")]
        public bool grab;
        [Tooltip("Scripted cars, lights, anything else.")]
        public UnityEvent onEnter = new UnityEvent();

        public float StartDistance { get; set; }
    }
}
