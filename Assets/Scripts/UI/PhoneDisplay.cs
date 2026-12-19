using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>
    /// A working screen on a 3D phone. Put this on an empty object lying on the glass:
    /// its blue arrow points INTO the phone, its green arrow to the top of the phone.
    /// </summary>
    public class PhoneDisplay : MonoBehaviour
    {
        const float W = 360f, H = 720f;

        [Tooltip("Width of the glass in metres.")]
        public float glassWidth = 0.08f;

        GameObject root, call, chat, buttons;
        UnityEngine.UI.Text callState;

        void Awake()
        {
            root = new GameObject("Screen", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            // Extra pixels, because the camera gets very close.
            root.AddComponent<UnityEngine.UI.CanvasScaler>().dynamicPixelsPerUnit = 4f;
            ((RectTransform)root.transform).sizeDelta = new Vector2(W, H);
            root.transform.localScale = Vector3.one * (glassWidth / W);

            UiKit.Fill(root.transform, "Wallpaper", new Color(0.05f, 0.09f, 0.13f));
            Text(root.transform, "Clock", UiKit.TopLeft, new Vector2(18f, -10f), new Vector2(120f, 28f), 18, TextAnchor.MiddleLeft, "9:47 PM");
            Text(root.transform, "Battery", UiKit.TopRight, new Vector2(-18f, -10f), new Vector2(120f, 28f), 18, TextAnchor.MiddleRight, "12%");

            call = Page("Call");
            var photo = UiKit.Box(call.transform, "Photo", UiKit.Top, new Vector2(0f, -120f), new Vector2(150f, 150f), new Color(0.55f, 0.3f, 0.38f));
            Text(photo.transform, "Initial", UiKit.Centre, Vector2.zero, new Vector2(150f, 150f), 84, TextAnchor.MiddleCenter, "S");
            Text(call.transform, "Name", UiKit.Top, new Vector2(0f, -292f), new Vector2(340f, 62f), 48, TextAnchor.MiddleCenter, "Sana");
            callState = Text(call.transform, "State", UiKit.Top, new Vector2(0f, -356f), new Vector2(340f, 36f), 24, TextAnchor.MiddleCenter, "");
            buttons = UiKit.Rect(call.transform, "Buttons", UiKit.Centre, Vector2.zero, Vector2.zero).gameObject;
            UiKit.Stretch((RectTransform)buttons.transform);
            Button("Decline", -85f, new Color(0.78f, 0.16f, 0.14f));
            Button("Answer", 85f, new Color(0.16f, 0.62f, 0.28f));

            chat = Page("Chat");
            UiKit.Box(chat.transform, "Header", UiKit.Top, new Vector2(0f, -46f), new Vector2(W, 78f), new Color(0.07f, 0.24f, 0.22f));
            Text(chat.transform, "Name", UiKit.TopLeft, new Vector2(24f, -58f), new Vector2(300f, 50f), 32, TextAnchor.MiddleLeft, "Sana");
            Text(chat.transform, "Missed", UiKit.Top, new Vector2(0f, -150f), new Vector2(330f, 34f), 20, TextAnchor.MiddleCenter, "<color=#E0675C>Missed call  9:47 PM</color>");
            UiKit.Box(chat.transform, "Bubble", UiKit.Top, new Vector2(-14f, -206f), new Vector2(308f, 150f), new Color(0.15f, 0.21f, 0.25f));
            Text(chat.transform, "Message", UiKit.Top, new Vector2(-14f, -214f), new Vector2(280f, 100f), 30, TextAnchor.MiddleLeft,
                "Khana thanda ho raha hai. Kahan ho?");
            Text(chat.transform, "Time", UiKit.Top, new Vector2(-14f, -318f), new Vector2(280f, 28f), 17, TextAnchor.MiddleRight, "<color=#9AA5AB>9:48 PM</color>");
            Off();
        }

        GameObject Page(string name)
        {
            var page = UiKit.Rect(root.transform, name, UiKit.Centre, Vector2.zero, Vector2.zero);
            UiKit.Stretch(page);
            return page.gameObject;
        }

        void Button(string text, float x, Color colour)
        {
            UiKit.Box(buttons.transform, text, UiKit.Bottom, new Vector2(x, 96f), new Vector2(128f, 58f), colour);
            Text(buttons.transform, text + "Text", UiKit.Bottom, new Vector2(x, 96f), new Vector2(128f, 58f), 24, TextAnchor.MiddleCenter, text);
        }

        static UnityEngine.UI.Text Text(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size, int points, TextAnchor align, string text)
        {
            var label = UiKit.Label(parent, name, anchor, at, size, points, align, text);
            Destroy(label.GetComponent<UnityEngine.UI.Shadow>());
            return label;
        }

        public void Off() => root.SetActive(false);

        public void Calling(string state, bool ringing)
        {
            root.SetActive(true);
            call.SetActive(true);
            chat.SetActive(false);
            callState.text = state;
            buttons.SetActive(ringing);
        }

        public void Message()
        {
            root.SetActive(true);
            call.SetActive(false);
            chat.SetActive(true);
        }
    }
}
