using System.Collections;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>
    /// Scene 8, first half: the dropped phone on the wet road. The camera moves in until
    /// the phone's own screen fills the view. She calls. Then she writes.
    /// </summary>
    public class AfterScene : MonoBehaviour
    {
        public Camera cam;
        [Tooltip("Camera position right above the phone screen.")]
        public Transform closeUp;
        public PhoneDisplay phone;
        [Tooltip("The phone object, shaken a little while it rings. Optional.")]
        public Transform phoneBody;
        [Tooltip("Light from the phone screen. Optional.")]
        public GameObject phoneGlow;
        public float moveSeconds = 3f;

        IEnumerator Start()
        {
            if (phoneGlow) phoneGlow.SetActive(false);
            GameUi.I.FilmBars(true);
            GameAudio.I.Music("", 0f);
            GameAudio.I.Ambience("night", 0.4f, 3f);

            // The robbers' bike, getting further away.
            var engine = GameAudio.Loop(gameObject, "engine_robber");
            for (float at = 0f; at < 4f; at += Time.deltaTime)
            {
                engine.volume = 0.5f * (1f - at / 4f);
                engine.pitch = 1.3f - at * 0.12f;
                yield return null;
            }
            engine.Stop();

            phone.Calling("calling...", true);
            if (phoneGlow) phoneGlow.SetActive(true);
            var ring = GameAudio.Loop(gameObject, "ringtone");
            ring.volume = 0.55f;
            Vector3 from = cam.transform.position, rest = phoneBody ? phoneBody.position : Vector3.zero;
            for (float at = 0f; at < 8f; at += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(0f, 1f, at / moveSeconds);
                cam.transform.position = Vector3.Lerp(from, closeUp.position, t);
                // Keep the phone in the middle of the picture all the way down.
                cam.transform.rotation = Quaternion.LookRotation(
                    phone.transform.position - cam.transform.position, Vector3.Slerp(Vector3.up, closeUp.up, t));
                if (phoneBody) // vibrating on the road, in pulses
                    phoneBody.position = rest + phoneBody.right * (at % 1.6f < 1f ? Mathf.Sin(at * 160f) * 0.0006f : 0f);
                yield return null;
            }
            ring.Stop();
            if (phoneBody) phoneBody.position = rest;

            phone.Calling("Missed call", false);
            yield return new WaitForSeconds(2f);

            GameAudio.I.Play("message", 0.7f);
            phone.Message();
            yield return new WaitForSeconds(1.2f);
            GameUi.I.Subtitle("", "The food is getting cold. Where are you?", 4.5f);
            GameAudio.I.Music("after", 0.55f, 4f);
            yield return new WaitForSeconds(5f);
            GameFlow.Next();
        }
    }
}
