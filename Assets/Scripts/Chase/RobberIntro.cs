using System;
using System.Collections;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>
    /// The moment they arrive: the headlight rushing in, then each face, very close.
    /// The player's bike steers itself until the shots are over.
    /// </summary>
    public class RobberIntro : MonoBehaviour
    {
        [Serializable]
        public class FaceShot
        {
            [Tooltip("Camera position: a child of Bike_Robber, so it rides along with them.")]
            public Transform view;
            public float seconds = 1.8f;
            public float fieldOfView = 30f;
            [Tooltip("Metres the camera creeps forward during the shot.")]
            public float creep = 0.15f;
        }

        public ChaseDirector director;
        public ChaseCamera cam;
        public TrafficSpawner traffic;
        public FaceShot[] shots = new FaceShot[0];
        [Tooltip("Light that makes the faces readable. On only during the shots.")]
        public GameObject faceLight;
        public float gapDuringShots = 14f;

        public IEnumerator Play()
        {
            director.Cinematic = true;
            director.bike.AutoRide = true;
            traffic.Paused = true;
            director.chaser.TargetGap = gapDuringShots;
            GameUi.I.FilmBars(true);
            if (faceLight) faceLight.SetActive(true);

            foreach (var shot in shots)
            {
                GameAudio.I.Play("boom", 0.8f);
                cam.Hold(shot.view, shot.fieldOfView, shot.creep / Mathf.Max(0.1f, shot.seconds));
                yield return new WaitForSeconds(shot.seconds);
            }

            if (faceLight) faceLight.SetActive(false);
            cam.Release();
            director.Cinematic = false;
        }

        /// <summary>Called when the player takes over again.</summary>
        public void HandBack()
        {
            director.bike.AutoRide = false;
            traffic.Paused = false;
        }
    }
}
