using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace PehliTankhwah
{
    /// <summary>
    /// Scene 7. Give or refuse, 8 seconds. Both end the same way, off screen:
    /// a cut to black, then one gunshot. Running out of time counts as refusing.
    /// </summary>
    public class ChoiceScene : MonoBehaviour
    {
        public Camera cam;
        [Header("Camera positions")]
        [Tooltip("They walk out of the headlight.")]
        public Transform shotArrive;
        public Transform shotFace1;
        public Transform shotFace2;
        public Transform shotRobbers;
        public Transform shotBilal;
        public Transform shotChoice;
        public Transform shotGive;
        public Transform shotCry;
        public Transform shotRefuse;
        [Tooltip("The window above that lights up and scares them.")]
        public GameObject windowLight;

        [Header("Start animations here")]
        public UnityEvent onArrive = new UnityEvent();
        public UnityEvent onChoiceOpens = new UnityEvent();
        public UnityEvent onGive = new UnityEvent();
        public UnityEvent onCry = new UnityEvent();
        public UnityEvent onWindowLight = new UnityEvent();
        public UnityEvent onRefuse = new UnityEvent();

        public float choiceSeconds = 8f;
        public float blackSeconds = 4f;

        AudioSource heart, breath, ring;

        IEnumerator Start()
        {
            if (windowLight) windowLight.SetActive(false);
            GameUi.I.FilmBars(true);
            GameAudio.I.Music("drone", 0.7f, 0.5f);
            GameAudio.I.Ambience("night", 0.25f);
            heart = GameAudio.Loop(gameObject, "heartbeat");
            breath = GameAudio.Loop(gameObject, "breathing");
            ring = GameAudio.Loop(gameObject, "ringtone");
            heart.volume = 0.6f;
            breath.volume = 0.4f;
            ring.volume = 0.3f;

            CutTo(shotArrive);
            onArrive.Invoke();
            yield return new WaitForSeconds(3.2f);
            foreach (var face in new[] { shotFace1, shotFace2 })
            {
                if (!face) continue;
                GameAudio.I.Play("boom", 0.6f);
                CutTo(face);
                yield return new WaitForSeconds(1.7f);
            }
            CutTo(shotRobbers);
            yield return new WaitForSeconds(Speech.Say("Lane_01") + 0.4f);
            ring.Stop();
            CutTo(shotBilal);
            yield return new WaitForSeconds(Speech.Say("Lane_02") + 0.4f);

            CutTo(shotChoice);
            onChoiceOpens.Invoke();
            var ui = ChoiceUi.Open(transform);
            int picked = 0;
            float left = choiceSeconds;
            while (picked == 0 && left > 0f)
            {
                left -= Time.deltaTime;
                float urgency = 1f - left / choiceSeconds;
                heart.pitch = 1.1f + urgency * 1.1f;
                heart.volume = 0.6f + urgency * 0.4f;
                ui.Show(left / choiceSeconds);
                picked = GameInput.Source.Choice;
                yield return null;
            }
            GameAudio.I.Play("click", 0.6f);
            ui.Close();

            GameFlow.Ending = picked == 1 ? Ending.Gave : Ending.Refused;
            if (picked == 1) yield return Give();
            else yield return Refuse();

            // Never shown. Only the dark and the sound.
            GameUi.I.CutToBlack();
            GameUi.I.ClearSubtitle();
            GameAudio.I.Cut();
            heart.Stop();
            breath.Stop();
            yield return new WaitForSeconds(0.25f);
            GameAudio.I.Play("gunshot");
            yield return new WaitForSeconds(blackSeconds);
            GameFlow.Next();
        }

        IEnumerator Give()
        {
            CutTo(shotGive);
            onGive.Invoke();
            GameAudio.I.Play("paper", 0.9f);
            yield return new WaitForSeconds(3f); // they turn to leave; it looks over
            CutTo(shotCry);
            onCry.Invoke();
            breath.volume = 0.9f;
            breath.pitch = 1.15f;
            yield return new WaitForSeconds(Speech.Say("Give_01") + 0.6f);
            CutTo(shotRobbers);
            yield return new WaitForSeconds(Speech.Say("Give_02"));
            if (windowLight) windowLight.SetActive(true);
            onWindowLight.Invoke();
            GameAudio.I.Play("lamp_off", 0.8f);
            yield return new WaitForSeconds(0.9f);
        }

        IEnumerator Refuse()
        {
            CutTo(shotRefuse);
            onRefuse.Invoke();
            yield return new WaitForSeconds(Speech.Say("Refuse_01") + 0.5f);
            CutTo(shotRobbers);
            yield return new WaitForSeconds(1.2f);
        }

        void CutTo(Transform shot)
        {
            if (cam && shot) cam.transform.SetPositionAndRotation(shot.position, shot.rotation);
        }

        void Update()
        {
            if (cam) cam.transform.position += cam.transform.forward * (0.05f * Time.deltaTime);
        }
    }
}
