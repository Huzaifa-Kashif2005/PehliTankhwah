using System;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>Player bike. Steers freely across the road but cannot leave it.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class BikeController : MonoBehaviour
    {
        public ChasePath path;
        public float startDistance = 8f;

        [Header("Handling")]
        public float acceleration = 7f;
        public float brakeDeceleration = 9f;
        public float coastDeceleration = 5f;
        [Tooltip("Steepest angle to the road, at low speed.")]
        public float maxYawSlow = 24f;
        [Tooltip("Steepest angle to the road, at high speed.")]
        public float maxYawFast = 13f;
        public float steerResponse = 90f;
        public float bikeHalfWidth = 0.35f;
        public float crashInvulnerability = 1.2f;

        [Header("Looks (optional)")]
        public Transform leanRoot;
        public Transform handle;
        public Transform frontWheel;
        public Transform rearWheel;
        public float wheelRadius = 0.3f;
        public float maxLean = 28f;

        // Set by ChaseDirector.
        [NonSerialized] public float MaxSpeed = 14f;
        [NonSerialized] public float MinSpeed;
        [NonSerialized] public float HalfWidth = 4f;
        [NonSerialized] public bool EngineOn;
        /// <summary>During a cinematic the bike holds its lane by itself and cannot crash.</summary>
        [NonSerialized] public bool AutoRide;

        public float Distance { get; private set; }
        public float Lateral { get; private set; }
        public float Speed { get; private set; }
        public float Yaw { get; private set; }
        public int CrashCount { get; private set; }

        /// <summary>Raised on every hit, with the fraction of speed lost.</summary>
        public event Action<float> Crashed;

        Rigidbody body;
        float roadHalfWidth;
        float invulnerableUntil;
        float lean;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            roadHalfWidth = HalfWidth;
            Distance = startDistance;
            Lateral = -HalfWidth * 0.5f; // Pakistan drives on the left.
            transform.SetPositionAndRotation(path.Position(Distance, Lateral),
                Quaternion.LookRotation(path.Forward(Distance)));
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            UpdateSpeed(dt);
            UpdateSteering(dt);

            Distance = Mathf.Min(Distance + Speed * Mathf.Cos(Yaw * Mathf.Deg2Rad) * dt, path.Length);
            body.MovePosition(path.Position(Distance, Lateral));
            body.MoveRotation(Quaternion.LookRotation(path.Forward(Distance)) * Quaternion.Euler(0f, Yaw, 0f));
        }

        void UpdateSpeed(float dt)
        {
            if (!EngineOn)
            {
                Speed = Mathf.MoveTowards(Speed, 0f, coastDeceleration * dt);
                return;
            }
            float throttle = AutoRide ? 0f : GameInput.Source.Throttle;
            float cruise = MaxSpeed * 0.8f;
            float target = throttle >= 0f
                ? Mathf.Lerp(cruise, MaxSpeed, throttle)
                : Mathf.Lerp(cruise, 0f, -throttle);
            target = Mathf.Max(target, MinSpeed);
            Speed = Mathf.MoveTowards(Speed, target, (target > Speed ? acceleration : brakeDeceleration) * dt);
        }

        void UpdateSteering(float dt)
        {
            roadHalfWidth = Mathf.MoveTowards(roadHalfWidth, HalfWidth, 2f * dt);
            float maxYaw = Speed > 0.5f ? Mathf.Lerp(maxYawSlow, maxYawFast, Speed / 25f) : 0f;
            float steer = AutoRide ? Mathf.Clamp(-HalfWidth * 0.4f - Lateral, -1f, 1f) : GameInput.Source.Steer;
            Yaw = Mathf.MoveTowards(Yaw, steer * maxYaw, steerResponse * dt);

            float limit = roadHalfWidth - bikeHalfWidth;
            float wanted = Lateral + Speed * Mathf.Sin(Yaw * Mathf.Deg2Rad) * dt;
            Lateral = Mathf.Clamp(wanted, -limit, limit);
            if (!Mathf.Approximately(wanted, Lateral) && EngineOn && Speed > 6f)
                Speed -= 6f * dt; // scraping the kerb
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float targetLean = -Yaw / maxYawFast * maxLean * Mathf.Clamp01(Speed / 15f);
            lean = Mathf.Lerp(lean, Mathf.Clamp(targetLean, -maxLean, maxLean), 1f - Mathf.Exp(-10f * dt));
            if (leanRoot) leanRoot.localRotation = Quaternion.Euler(0f, 0f, lean);
            if (handle) handle.localRotation = Quaternion.Euler(0f, Yaw, 0f);
            float spin = Speed / wheelRadius * Mathf.Rad2Deg * dt;
            if (frontWheel) frontWheel.Rotate(spin, 0f, 0f, Space.Self);
            if (rearWheel) rearWheel.Rotate(spin, 0f, 0f, Space.Self);
        }

        void OnTriggerEnter(Collider other)
        {
            var hazard = other.GetComponentInParent<Hazard>();
            if (hazard) Crash(hazard.speedLoss);
        }

        public void Crash(float speedLoss)
        {
            if (AutoRide || Time.time < invulnerableUntil || Speed < 2f) return;
            invulnerableUntil = Time.time + crashInvulnerability;
            Speed *= 1f - speedLoss;
            CrashCount++;
            Crashed?.Invoke(speedLoss);
        }
    }
}
