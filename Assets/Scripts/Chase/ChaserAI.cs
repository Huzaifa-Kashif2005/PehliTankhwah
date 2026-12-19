using System;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>The robbers' bike. It speeds up or slows down to hold the gap the director asks for.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class ChaserAI : MonoBehaviour
    {
        public ChasePath path;
        public BikeController player;
        public TrafficSpawner traffic;
        [Tooltip("Headlight object, switched on and off.")]
        public GameObject headlight;
        [Tooltip("Child holding the models, hidden when the robbers are gone.")]
        public GameObject visuals;

        [Tooltip("Higher = they correct the gap faster.")]
        public float gapResponse = 0.8f;
        public float maxSpeed = 34f;
        public float steerSpeed = 2.5f;

        [NonSerialized] public float TargetGap = 40f;
        [NonSerialized] public float SideOffset;

        public float Distance { get; private set; }
        public float Lateral { get; private set; }
        public float Gap => player.Distance - Distance;
        public bool Visible => visuals.activeSelf;

        enum Mode { Hidden, Following, Waiting, Closing }
        Mode mode = Mode.Hidden;
        Rigidbody body;

        public static float FollowSpeed(float playerSpeed, float gap, float targetGap, float response, float max) =>
            Mathf.Clamp(playerSpeed + (gap - targetGap) * response, 0f, max);

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            Hide();
        }

        public void Hide()
        {
            mode = Mode.Hidden;
            visuals.SetActive(false);
            headlight.SetActive(false);
        }

        public void AppearBehind(float gap)
        {
            mode = Mode.Following;
            Distance = Mathf.Max(0f, player.Distance - gap);
            Lateral = player.Lateral;
            visuals.SetActive(true);
            headlight.SetActive(true);
            Place(true, false);
        }

        /// <summary>The headlight that switches on at the end of the lane.</summary>
        public void AppearAhead(float metres)
        {
            mode = Mode.Waiting;
            Distance = Mathf.Min(player.Distance + metres, path.Length);
            Lateral = 0f;
            visuals.SetActive(true);
            headlight.SetActive(true);
            Place(true, true);
        }

        public void CloseIn() => mode = Mode.Closing;

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (mode == Mode.Following)
            {
                float speed = FollowSpeed(player.Speed, Gap, TargetGap, gapResponse, maxSpeed);
                // They never overtake, so the threat always stays behind the player.
                Distance = Mathf.Min(Distance + speed * dt, player.Distance);
                Lateral = Mathf.MoveTowards(Lateral, SafeLateral(), steerSpeed * dt);
                Place(false, false);
            }
            else if (mode == Mode.Closing)
            {
                Distance = Mathf.MoveTowards(Distance, player.Distance + 4f, 4f * dt);
                Place(false, true);
            }
        }

        float SafeLateral()
        {
            float limit = Mathf.Max(0f, player.HalfWidth - 0.4f);
            float side = SideOffset;
            // Straight behind at this distance they would fill the camera, so they hang to one side.
            if (side == 0f && Gap < 8f) side = player.Lateral > 0f ? -1.6f : 1.6f;
            float wanted = player.Lateral + side;
            if (traffic)
            {
                foreach (var car in traffic.Active)
                {
                    if (Mathf.Abs(car.Distance - Distance) > 14f || Mathf.Abs(car.Lateral - wanted) > 1.6f) continue;
                    wanted = car.Lateral + (car.Lateral > 0f ? -1.8f : 1.8f);
                    break;
                }
            }
            return Mathf.Clamp(wanted, -limit, limit);
        }

        void Place(bool snap, bool facingBack)
        {
            Vector3 position = path.Position(Distance, Lateral);
            Vector3 forward = path.Forward(Distance);
            Quaternion rotation = Quaternion.LookRotation(facingBack ? -forward : forward);
            if (snap)
            {
                transform.SetPositionAndRotation(position, rotation);
                body.position = position;
                body.rotation = rotation;
            }
            else
            {
                body.MovePosition(position);
                body.MoveRotation(rotation);
            }
        }
    }
}
