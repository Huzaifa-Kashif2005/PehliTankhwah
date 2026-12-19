using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>The two options and the time running out.</summary>
    public class ChoiceUi : MonoBehaviour
    {
        const float BarWidth = 900f;

        UnityEngine.UI.Image bar;
        RectTransform give, refuse;

        public static ChoiceUi Open(Transform parent)
        {
            var ui = UiKit.Canvas(parent, "ChoiceUi", 120).gameObject.AddComponent<ChoiceUi>();
            ui.give = ui.Option("1", "GIVE IT", -300f);
            ui.refuse = ui.Option("2", "REFUSE", 300f);
            UiKit.Box(ui.transform, "BarBack", UiKit.Bottom, new Vector2(0f, 236f), new Vector2(BarWidth, 6f), new Color(1f, 1f, 1f, 0.15f));
            ui.bar = UiKit.Box(ui.transform, "Bar", UiKit.Bottom, new Vector2(0f, 236f), new Vector2(BarWidth, 6f), Color.white);
            return ui;
        }

        RectTransform Option(string key, string text, float x)
        {
            var box = UiKit.Box(transform, text, UiKit.Bottom, new Vector2(x, 268f), new Vector2(480f, 104f), new Color(0f, 0f, 0f, 0.72f));
            UiKit.Box(box.transform, "Line", UiKit.Bottom, Vector2.zero, new Vector2(480f, 3f), new Color(0.85f, 0.8f, 0.7f, 0.8f));
            UiKit.Label(box.transform, "Text", UiKit.Centre, Vector2.zero, new Vector2(460f, 90f), 44,
                TextAnchor.MiddleCenter, $"<color=#E8B04A>{key}</color>   {text}");
            return box.rectTransform;
        }

        /// <param name="left">1 = full time, 0 = none.</param>
        public void Show(float left)
        {
            left = Mathf.Clamp01(left);
            bar.rectTransform.sizeDelta = new Vector2(BarWidth * left, 6f);
            bar.color = Color.Lerp(new Color(0.85f, 0.1f, 0.08f), Color.white, left);
            float tremble = (1f - left) * 5f;
            give.anchoredPosition = new Vector2(-300f + Random.Range(-tremble, tremble), 268f);
            refuse.anchoredPosition = new Vector2(300f + Random.Range(-tremble, tremble), 268f);
        }

        public void Close() => Destroy(gameObject);
    }
}
