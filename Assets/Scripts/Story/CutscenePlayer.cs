using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Playables;

namespace PehliTankhwah
{
    /// <summary>
    /// Plays a talking scene: lines one after another, camera cuts, then the next scene.
    /// Lines wait for the real length of each recording, so nothing needs retiming later.
    /// Animation can come from an optional Timeline running alongside.
    /// </summary>
    public class CutscenePlayer : MonoBehaviour
    {
        [Serializable]
        public class Moment
        {
            [Tooltip("Line name from Dialogue.cs, such as Home_01. Empty = a silent moment.")]
            public string line = "";
            [Tooltip("Cut to this camera position. -1 = stay on the same one.")]
            public int shot = -1;
            [Tooltip("Sound from Audio/Resources/SFX, such as paper. Optional.")]
            public string sound = "";
            [Tooltip("Seconds of quiet after the line.")]
            public float pause = 0.5f;
            public UnityEvent onStart = new UnityEvent();
        }

        public Moment[] moments = new Moment[0];
        public Camera cam;
        [Tooltip("Empty objects marking where the camera goes for each shot.")]
        public Transform[] shots = new Transform[0];
        [Tooltip("Metres per second the camera creeps forward in each shot.")]
        public float creep = 0.04f;
        [Tooltip("Optional. The scene waits for it to finish too.")]
        public PlayableDirector timeline;

        [Header("Sound")]
        public string music = "";
        public float musicVolume = 0.5f;
        public string ambience = "";
        public float ambienceVolume = 0.4f;

        [Header("Timing")]
        public float startDelay = 1.2f;
        public float endHold = 1f;

        bool leaving;

        IEnumerator Start()
        {
            GameAudio.I.Music(music, musicVolume);
            GameAudio.I.Ambience(ambience, ambienceVolume);
            GameUi.I.FilmBars(true);
            CutTo(0);
            if (timeline) timeline.Play();
            yield return new WaitForSeconds(startDelay);

            foreach (var moment in moments)
            {
                CutTo(moment.shot);
                if (moment.sound != "") GameAudio.I.Play(moment.sound, 0.8f);
                moment.onStart.Invoke();
                float seconds = moment.line != "" ? Speech.Say(moment.line) : 0f;
                yield return new WaitForSeconds(seconds + moment.pause);
            }

            while (timeline && timeline.state == PlayState.Playing) yield return null;
            yield return new WaitForSeconds(endHold);
            Leave();
        }

        void CutTo(int shot)
        {
            if (!cam || shot < 0 || shot >= shots.Length) return;
            cam.transform.SetPositionAndRotation(shots[shot].position, shots[shot].rotation);
        }

        void Update()
        {
            if (cam && shots.Length > 0) cam.transform.position += cam.transform.forward * (creep * Time.deltaTime);
            if (GameInput.Source.SkipPressed) Leave();
        }

        void Leave()
        {
            if (leaving) return;
            leaving = true;
            StopAllCoroutines();
            Speech.Stop();
            GameFlow.Next();
        }
    }
}
