using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>Small helpers for building UI from code. Sizes are for a 1920x1080 screen.</summary>
    public static class UiKit
    {
        public static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 Top = new Vector2(0.5f, 1f);
        public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        public static readonly Vector2 TopRight = new Vector2(1f, 1f);
        public static readonly Vector2 BottomRight = new Vector2(1f, 0f);

        static Font font;
        static Font DefaultFont => font ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static RectTransform Canvas(Transform parent, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        /// <summary>Anchor and pivot are the same point, so position is measured from that corner.</summary>
        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static UnityEngine.UI.Image Box(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color colour)
        {
            var image = Rect(parent, name, anchor, position, size).gameObject.AddComponent<UnityEngine.UI.Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        public static UnityEngine.UI.Image Fill(Transform parent, string name, Color colour)
        {
            var image = Box(parent, name, Centre, Vector2.zero, Vector2.zero, colour);
            Stretch(image.rectTransform);
            return image;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static UnityEngine.UI.Text Label(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            int fontSize, TextAnchor align = TextAnchor.MiddleCenter, string text = "")
        {
            var label = Rect(parent, name, anchor, position, size).gameObject.AddComponent<UnityEngine.UI.Text>();
            label.font = DefaultFont;
            label.fontSize = fontSize;
            label.alignment = align;
            label.color = new Color(0.95f, 0.93f, 0.89f);
            label.supportRichText = true;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.text = text;
            var shadow = label.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return label;
        }

        public static void SetAlpha(UnityEngine.UI.Graphic graphic, float alpha)
        {
            var c = graphic.color;
            c.a = alpha;
            graphic.color = c;
        }
    }
}
