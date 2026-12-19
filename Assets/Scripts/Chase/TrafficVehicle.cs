using UnityEngine;

namespace PehliTankhwah
{
    [RequireComponent(typeof(Rigidbody), typeof(Hazard))]
    public class TrafficVehicle : MonoBehaviour
    {
        public float Distance { get; private set; }
        public float Lateral { get; private set; }
        public bool Oncoming { get; private set; }

        ChasePath path;
        Rigidbody body;
        float speed;

        public void Launch(ChasePath onPath, float distance, float lateral, float metresPerSecond, bool oncoming)
        {
            path = onPath;
            Distance = distance;
            Lateral = lateral;
            speed = metresPerSecond;
            Oncoming = oncoming;
            if (!body)
            {
                body = GetComponent<Rigidbody>();
                body.isKinematic = true;
                body.interpolation = RigidbodyInterpolation.Interpolate;
            }
            transform.SetPositionAndRotation(path.Position(Distance, Lateral), Rotation());
            gameObject.SetActive(true);
            body.position = transform.position;
            body.rotation = transform.rotation;
        }

        Quaternion Rotation() =>
            Quaternion.LookRotation(Oncoming ? -path.Forward(Distance) : path.Forward(Distance));

        void FixedUpdate()
        {
            Distance += (Oncoming ? -speed : speed) * Time.fixedDeltaTime;
            body.MovePosition(path.Position(Distance, Lateral));
            body.MoveRotation(Rotation());
        }
    }
}
