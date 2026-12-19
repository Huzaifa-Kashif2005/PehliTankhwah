using System.Collections;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>Scene 1: Karachi wakes up. A slow push in, then the title.</summary>
    public class TitleScene : MonoBehaviour
    {
        public Transform cam;
        public float metresPerSecond = 0.6f;
        public float titleAt = 7f;
        public float length = 15f;

        UnityEngine.UI.Text title, meaning;

        IEnumerator Start()
        {
            GameUi.I.FilmBars(true);
            GameAudio.I.Music("", 0f);
            GameAudio.I.Ambience("city_day", 0.4f, 4f);
            GameAudio.I.PlayIfPresent("azaan", 0.6f);

            var canvas = UiKit.Canvas(transform, "Title", 60);
            title = UiKit.Label(canvas, "Name", UiKit.Centre, new Vector2(0f, 40f), new Vector2(1700f, 160f), 112);
            meaning = UiKit.Label(canvas, "Meaning", UiKit.Centre, new Vector2(0f, -60f), new Vector2(1200f, 60f), 34);
            title.text = "PEHLI TANKHWAH";
            meaning.text = "First Salary";
            SetAlpha(0f);

            yield return new WaitForSeconds(titleAt);
            GameAudio.I.Play("boom", 0.7f);
            GameAudio.I.Music("home", 0.45f, 3f);
            for (float a = 0f; a < 1f; a += Time.deltaTime / 1.5f)
            {
                SetAlpha(a);
                yield return null;
            }
            SetAlpha(1f);
            yield return new WaitForSeconds(Mathf.Max(1f, length - titleAt - 1.5f));
            GameFlow.Next();
        }

        void SetAlpha(float a)
        {
            UiKit.SetAlpha(title, a);
            UiKit.SetAlpha(meaning, a * 0.8f);
        }

        void Update()
        {
            if (cam) cam.position += cam.forward * (metresPerSecond * Time.deltaTime);
            if (GameInput.Source.SkipPressed) GameFlow.Next();
        }
    }
}
