using System.Collections;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>
    /// Stand-in motion for box scenes: slide somewhere, or bob and come back.
    /// Call Play() from any event. Replace with real animation later.
    /// </summary>
    public class SimpleMove : MonoBehaviour
    {
        [Tooltip("Movement in the object's own directions, in metres.")]
        public Vector3 offset = Vector3.forward;
        public float seconds = 1f;
        [Tooltip("Return to the start, like a kick or a laugh.")]
        public bool andBack;
        public int repeats = 1;

        public void Play()
        {
            StopAllCoroutines();
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            Vector3 from = transform.position;
            Vector3 to = from + transform.rotation * offset;
            for (int i = 0; i < repeats; i++)
            {
                for (float at = 0f; at < seconds; at += Time.deltaTime)
                {
                    float t = at / seconds;
                    transform.position = Vector3.Lerp(from, to, andBack ? Mathf.Sin(t * Mathf.PI) : t);
                    yield return null;
                }
            }
            transform.position = andBack ? from : to;
        }
    }
}
