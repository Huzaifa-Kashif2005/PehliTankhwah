using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>The bike's mirror and the distance to home. F1 shows test numbers.</summary>
    public class ChaseHud : MonoBehaviour
    {
        public ChaseDirector director;
        public BikeController bike;
        [Tooltip("Camera looking backwards from the bike.")]
        public Camera mirrorCamera;

        RenderTexture mirror;
        RectTransform cracks;
        Canvas hud;
        UnityEngine.UI.RawImage glass;
        UnityEngine.UI.Text home, debug;

        void Awake()
        {
            mirror = new RenderTexture(512, 150, 24);
            mirrorCamera.targetTexture = mirror;

            var canvas = UiKit.Canvas(transform, "ChaseHud", 50);
            hud = canvas.GetComponent<Canvas>();
            UiKit.Box(canvas, "MirrorFrame", UiKit.Top, new Vector2(0f, -24f), new Vector2(528f, 166f), new Color(0.03f, 0.03f, 0.03f));
            var rect = UiKit.Rect(canvas, "MirrorGlass", UiKit.Top, new Vector2(0f, -32f), new Vector2(512f, 150f));
            glass = rect.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            glass.texture = mirror;
            glass.uvRect = new Rect(1f, 0f, -1f, 1f); // flipped left to right, like a real mirror
            glass.raycastTarget = false;

            cracks = UiKit.Rect(rect, "Cracks", UiKit.Centre, Vector2.zero, new Vector2(512f, 150f));
            cracks.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var hit = new Vector2(60f, 12f);
            for (int i = 0; i < 11; i++)
            {
                var line = UiKit.Box(cracks, "Crack", UiKit.Centre, hit, new Vector2(i % 3 == 0 ? 3f : 1.5f, 520f), new Color(0.75f, 0.8f, 0.85f, 0.55f));
                line.rectTransform.pivot = new Vector2(0.5f, 0f);
                line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 32.7f + (i % 2) * 9f);
            }
            cracks.gameObject.SetActive(false);

            home = UiKit.Label(canvas, "Home", UiKit.TopRight, new Vector2(-48f, -40f), new Vector2(420f, 60f), 34, TextAnchor.UpperRight);
            debug = UiKit.Label(canvas, "Debug", UiKit.TopLeft, new Vector2(32f, -32f), new Vector2(620f, 120f), 24, TextAnchor.UpperLeft);
            debug.gameObject.SetActive(false);
        }

        void OnEnable() => director.MirrorBreaks += OnMirrorBreaks;
        void OnDisable() => director.MirrorBreaks -= OnMirrorBreaks;

        void OnMirrorBreaks()
        {
            mirrorCamera.enabled = false;
            glass.texture = null;
            glass.color = new Color(0.06f, 0.07f, 0.08f);
            cracks.gameObject.SetActive(true);
        }

        void OnDestroy()
        {
            if (mirrorCamera) mirrorCamera.targetTexture = null;
            mirror.Release();
            Destroy(mirror);
        }

        void Update()
        {
            hud.enabled = !director.Cinematic;
            home.text = $"Home  {director.MetresToHome:0} m";
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys != null && keys.f1Key.wasPressedThisFrame) debug.gameObject.SetActive(!debug.gameObject.activeSelf);
            if (debug.gameObject.activeSelf)
                debug.text = $"{director.Current}  {(director.Beat ? director.Beat.name : "")}\n" +
                             $"{bike.Speed * 3.6f:0} km/h   gap {(director.chaser.Visible ? director.chaser.Gap.ToString("0.0") : "-")} m   " +
                             $"hits {bike.CrashCount}   {1f / Mathf.Max(0.001f, Time.smoothDeltaTime) * Time.timeScale:0} fps";
        }
    }
}
