using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PehliTankhwah
{
    /// <summary>
    /// Screen parts shared by every scene: fade, film bars, subtitles, prompts, the phone and pause.
    /// Creates itself on first use and survives scene changes.
    /// </summary>
    public class GameUi : MonoBehaviour
    {
        static GameUi instance;

        public static GameUi I
        {
            get
            {
                if (!instance)
                {
                    instance = new GameObject("GameUi").AddComponent<GameUi>();
                    DontDestroyOnLoad(instance.gameObject);
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        const float BarHeight = 118f;

        UnityEngine.UI.Image black, barTop, barBottom, subtitleBack;
        UnityEngine.UI.Text subtitle, prompt, phoneTitle, phoneBody;
        RectTransform phone;
        GameObject pausePanel;
        float subtitleUntil, barTarget, bar;
        float scaleBeforePause = 1f;
        int fadeId;

        void Awake()
        {
            var main = UiKit.Canvas(transform, "Main", 100);
            barTop = UiKit.Box(main, "BarTop", UiKit.Top, Vector2.zero, new Vector2(4000f, 0f), Color.black);
            barBottom = UiKit.Box(main, "BarBottom", UiKit.Bottom, Vector2.zero, new Vector2(4000f, 0f), Color.black);
            prompt = UiKit.Label(main, "Prompt", UiKit.Centre, new Vector2(0f, -190f), new Vector2(1400f, 120f), 54);
            prompt.fontStyle = FontStyle.Bold;

            phone = UiKit.Box(main, "Phone", UiKit.BottomRight, new Vector2(-70f, 150f), new Vector2(360f, 210f),
                new Color(0.05f, 0.07f, 0.1f, 0.96f)).rectTransform;
            UiKit.Box(phone, "Edge", UiKit.Top, Vector2.zero, new Vector2(360f, 6f), new Color(0.3f, 0.75f, 0.45f));
            phoneTitle = UiKit.Label(phone, "Title", UiKit.Top, new Vector2(0f, -28f), new Vector2(330f, 50f), 36);
            phoneBody = UiKit.Label(phone, "Body", UiKit.Top, new Vector2(0f, -84f), new Vector2(320f, 110f), 25);
            phone.gameObject.SetActive(false);

            var over = UiKit.Canvas(transform, "Over", 200);
            black = UiKit.Fill(over, "Fade", new Color(0f, 0f, 0f, 0f));
            // Subtitles sit above the fade, so a line can be heard and read over black.
            subtitleBack = UiKit.Box(over, "SubtitleBack", UiKit.Bottom, new Vector2(0f, 132f), new Vector2(100f, 98f), new Color(0f, 0f, 0f, 0.62f));
            subtitle = UiKit.Label(over, "Subtitle", UiKit.Bottom, new Vector2(0f, 140f), new Vector2(1600f, 82f), 34);
            subtitleBack.enabled = false;

            var pause = UiKit.Canvas(transform, "Pause", 300);
            pausePanel = UiKit.Fill(pause, "Panel", new Color(0f, 0f, 0f, 0.82f)).gameObject;
            UiKit.Label(pausePanel.transform, "Text", UiKit.Centre, Vector2.zero, new Vector2(1200f, 400f), 46,
                TextAnchor.MiddleCenter, "PAUSED\n\n<size=32>ESC  continue        Q  quit</size>");
            pausePanel.SetActive(false);
        }

        public void ResetForNewScene()
        {
            Prompt("");
            HidePhone();
            ClearSubtitle();
            barTarget = 0f;
        }

        // ---------- fade ----------

        public IEnumerator Fade(float target, float seconds)
        {
            int mine = ++fadeId; // a newer fade or cut wins
            float from = black.color.a, at = 0f;
            while (at < seconds && mine == fadeId)
            {
                at += Mathf.Min(Time.unscaledDeltaTime, 0.05f); // a slow load must not skip the fade
                UiKit.SetAlpha(black, Mathf.Lerp(from, target, at / seconds));
                yield return null;
            }
            if (mine == fadeId) UiKit.SetAlpha(black, target);
        }

        public void CutToBlack()
        {
            fadeId++;
            UiKit.SetAlpha(black, 1f);
        }

        // ---------- words ----------

        public void FilmBars(bool on) => barTarget = on ? BarHeight : 0f;

        public void Subtitle(string urdu, string english, float seconds)
        {
            string small = $"<size=27><color=#D8D2C4><i>{english}</i></color></size>";
            subtitle.text = urdu == "" ? small : $"{urdu}\n{small}";
            subtitleBack.rectTransform.sizeDelta = new Vector2(Mathf.Min(subtitle.preferredWidth, 1600f) + 56f, urdu == "" ? 62f : 98f);
            subtitleBack.rectTransform.anchoredPosition = new Vector2(0f, urdu == "" ? 150f : 132f);
            subtitleBack.enabled = true;
            subtitleUntil = Time.unscaledTime + seconds;
        }

        public void ClearSubtitle()
        {
            subtitle.text = "";
            subtitleBack.enabled = false;
        }

        public void Prompt(string text) => prompt.text = text;

        public void ShowPhone(string title, string body)
        {
            phoneTitle.text = title;
            phoneBody.text = body;
            phone.gameObject.SetActive(true);
        }

        public void HidePhone() => phone.gameObject.SetActive(false);

        // ---------- pause ----------

        void SetPaused(bool paused)
        {
            if (paused == pausePanel.activeSelf) return;
            if (paused) scaleBeforePause = Time.timeScale;
            Time.timeScale = paused ? 0f : scaleBeforePause;
            AudioListener.pause = paused;
            pausePanel.SetActive(paused);
        }

        void Update()
        {
            if (subtitle.text.Length > 0 && !pausePanel.activeSelf && Time.unscaledTime > subtitleUntil) ClearSubtitle();

            bar = Mathf.MoveTowards(bar, barTarget, 240f * Time.unscaledDeltaTime);
            barTop.rectTransform.sizeDelta = barBottom.rectTransform.sizeDelta = new Vector2(4000f, bar);

            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame) SetPaused(!pausePanel.activeSelf);
            if (pausePanel.activeSelf && keys.qKey.wasPressedThisFrame)
            {
                SetPaused(false);
                Application.Quit();
            }
        }
    }
}
