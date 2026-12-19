using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>First screen: what the game contains, and the controls.</summary>
    public class WarningScreen : MonoBehaviour
    {
        void Start()
        {
            GameAudio.I.Music("", 0f);
            GameAudio.I.Ambience("", 0f);
            var canvas = UiKit.Canvas(transform, "Warning", 60);
            UiKit.Fill(canvas, "Back", Color.black);
            UiKit.Label(canvas, "Text", UiKit.Centre, new Vector2(0f, 130f), new Vector2(1300f, 320f), 38, TextAnchor.MiddleCenter,
                "This game shows armed robbery, a gunshot and grief.\n\nIt is based on what happens to real people in Karachi.\n\nIt ends with real CCTV footage of robberies and a shooting.");
            UiKit.Label(canvas, "Keys", UiKit.Centre, new Vector2(0f, -150f), new Vector2(1300f, 120f), 27, TextAnchor.MiddleCenter,
                "<color=#9A948A>W A S D or arrows  ride        SPACE  kick-start\nENTER  skip a scene        ESC  pause</color>");
            UiKit.Label(canvas, "Begin", UiKit.Bottom, new Vector2(0f, 110f), new Vector2(900f, 60f), 34, TextAnchor.MiddleCenter,
                "Press SPACE to begin");
        }

        void Update()
        {
            if (GameInput.Source.KickPressed || GameInput.Source.SkipPressed) GameFlow.Next();
        }
    }
}
