using System.Collections.Generic;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>
    /// The chase road centre line. Put this on an object named ChasePath; its children, in order,
    /// are the points of a smooth curve. Everything on the road is placed by distance along it
    /// (metres) and lateral offset (metres, right is positive).
    /// </summary>
    public class ChasePath : MonoBehaviour
    {
        const float Step = 1f;
        const int SubdivisionsPerSegment = 64;

        Vector3[] samples;
        float spacing;
        float length;

        public float Length { get { EnsureBuilt(); return length; } }

        void EnsureBuilt() { if (samples == null) Rebuild(); }

        public void Rebuild()
        {
            var points = new List<Vector3>();
            foreach (Transform child in transform) points.Add(child.position);
            Build(points);
        }

        public void Build(IReadOnlyList<Vector3> points)
        {
            if (points.Count < 2)
            {
                Debug.LogError("ChasePath needs at least 2 child points.", this);
                samples = new[] { Vector3.zero, Vector3.forward };
                spacing = length = 1f;
                return;
            }

            var raw = new List<Vector3> { points[0] };
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector3 p1 = points[i], p2 = points[i + 1];
                Vector3 p0 = i > 0 ? points[i - 1] : 2f * p1 - p2;
                Vector3 p3 = i + 2 < points.Count ? points[i + 2] : 2f * p2 - p1;
                for (int j = 1; j <= SubdivisionsPerSegment; j++)
                    raw.Add(CatmullRom(p0, p1, p2, p3, j / (float)SubdivisionsPerSegment));
            }

            length = 0f;
            for (int i = 1; i < raw.Count; i++) length += Vector3.Distance(raw[i - 1], raw[i]);

            // Resample at equal spacing so distance lookups are cheap.
            int count = Mathf.Max(2, Mathf.CeilToInt(length / Step) + 1);
            spacing = length / (count - 1);
            samples = new Vector3[count];
            samples[0] = raw[0];
            float walked = 0f;
            int seg = 1;
            for (int i = 1; i < count - 1; i++)
            {
                float target = i * spacing;
                float d = Vector3.Distance(raw[seg - 1], raw[seg]);
                while (walked + d < target && seg < raw.Count - 1)
                {
                    walked += d;
                    seg++;
                    d = Vector3.Distance(raw[seg - 1], raw[seg]);
                }
                samples[i] = Vector3.Lerp(raw[seg - 1], raw[seg], d > 0f ? (target - walked) / d : 0f);
            }
            samples[count - 1] = raw[raw.Count - 1];
        }

        public Vector3 Position(float distance)
        {
            EnsureBuilt();
            float f = Mathf.Clamp(distance, 0f, length) / spacing;
            int i = Mathf.Min((int)f, samples.Length - 2);
            return Vector3.Lerp(samples[i], samples[i + 1], f - i);
        }

        public Vector3 Forward(float distance)
        {
            Vector3 d = Position(Mathf.Min(distance + 1f, Length)) - Position(Mathf.Max(distance - 1f, 0f));
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward;
        }

        public Vector3 Position(float distance, float lateral) =>
            Position(distance) + Vector3.Cross(Vector3.up, Forward(distance)).normalized * lateral;

        /// <summary>Distance along the road of the point nearest to a world position.</summary>
        public float ClosestDistance(Vector3 world)
        {
            EnsureBuilt();
            int best = 0;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < samples.Length; i++)
            {
                float sqr = (samples[i] - world).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; best = i; }
            }
            return best * spacing;
        }

        static Vector3 CatmullRom(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t)
                    + (3f * b - a - 3f * c + d) * (t * t * t));

        void OnDrawGizmosSelected()
        {
            if (transform.childCount < 2) return;
            if (!Application.isPlaying) Rebuild();
            Gizmos.color = Color.yellow;
            for (int i = 1; i < samples.Length; i++) Gizmos.DrawLine(samples[i - 1], samples[i]);
        }
    }
}
