using UnityEngine;

namespace PehliTankhwah
{
    [RequireComponent(typeof(Camera))]
    public class ChaseCamera : MonoBehaviour
    {
        public BikeController bike;
        public ChaseDirector director;

        public float back = 4.6f;
        public float height = 1.9f;
        public float lookAhead = 7f;
        public float slowFov = 55f;
        public float fastFov = 72f;

        Camera cam;
        float shake;
        Vector3 forward;

        Transform held;
        float heldFov, heldCreep, heldFor;

        void Awake() => cam = GetComponent<Camera>();
        void OnEnable() { bike.Crashed += OnCrash; director.MirrorBreaks += OnShot; }
        void OnDisable() { bike.Crashed -= OnCrash; director.MirrorBreaks -= OnShot; }
        void Start() => forward = bike.transform.forward;

        void OnCrash(float loss) => shake = 0.5f + loss;
        void OnShot() => shake = 0.6f;

        /// <summary>Film from this moving point instead of behind the player.</summary>
        public void Hold(Transform view, float fieldOfView, float creepPerSecond)
        {
            held = view;
            heldFov = fieldOfView;
            heldCreep = creepPerSecond;
            heldFor = 0f;
        }

        public void Release()
        {
            held = null;
            forward = bike.transform.forward;
            cam.fieldOfView = slowFov;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (held)
            {
                heldFor += dt;
                float n = Time.time * 14f;
                Vector3 rattle = new Vector3(Mathf.PerlinNoise(n, 3f) - 0.5f, Mathf.PerlinNoise(3f, n) - 0.5f, 0f) * 0.02f;
                transform.SetPositionAndRotation(
                    held.position + held.forward * (heldCreep * heldFor) + held.rotation * rattle, held.rotation);
                cam.fieldOfView = heldFov;
                return;
            }

            forward = Vector3.Slerp(forward, bike.transform.forward, 1f - Mathf.Exp(-6f * dt)).normalized;
            float pace = Mathf.Clamp01(bike.Speed / 25f);

            // Pull in close once the bike dies, so the dark feels nearer.
            bool trapped = director.Current >= ChaseDirector.Stage.Stalled;
            float distance = trapped ? back * 0.7f : Mathf.Lerp(back * 0.85f, back, pace);
            Vector3 at = bike.transform.position;
            Vector3 look = at + Vector3.up + forward * lookAhead;
            if (director.Current >= ChaseDirector.Stage.Closing && director.chaser.Visible)
                look = director.chaser.transform.position + Vector3.up;

            shake = Mathf.MoveTowards(shake, 0f, 1.6f * dt);
            float t = Time.time * 22f;
            float strength = shake * 0.7f + pace * 0.05f;
            Vector3 jitter = transform.right * ((Mathf.PerlinNoise(t, 0f) - 0.5f) * strength)
                             + Vector3.up * ((Mathf.PerlinNoise(0f, t) - 0.5f) * strength);

            transform.position = at - forward * distance + Vector3.up * height + jitter;
            Quaternion aim = Quaternion.LookRotation(look - transform.position);
            transform.rotation = trapped ? Quaternion.Slerp(transform.rotation, aim, 1f - Mathf.Exp(-4f * dt)) : aim;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(slowFov, fastFov, pace), 1f - Mathf.Exp(-3f * dt));
        }
    }
}
