using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace PehliTankhwah
{
    /// <summary>
    /// Scenes 9 and 10: a statement, a real clip, the next statement, the next clip, then the credits.
    /// Put clips in Assets/StreamingAssets/Footage as 1.mp4, 2.mp4 and so on. They play in name order.
    /// A text file with the same name (1.txt) is shown as the credit. With no clips, that part is skipped.
    /// </summary>
    public class FactsScreen : MonoBehaviour
    {
        // Check both articles again before the final build.
        static readonly (string fact, string source)[] Facts =
        {
            ("2025\n<size=96>64,323</size>\nstreet crimes reported in Karachi", "Official data, reported by Dawn"),
            ("January to November 2026\n<size=96>18,209</size>\nmobile phones snatched", "Reported by Daily Times"),
            ("In those same 11 months\n<size=96>67</size>\npeople were shot dead during robberies.\n200 more were injured.", "Reported by Daily Times"),
        };

        public float factSeconds = 6.5f;
        [Tooltip("Longest any one clip may run, in seconds.")]
        public float clipLimit = 15f;

        UnityEngine.UI.Text main, small;
        RectTransform canvas;

        public static string[] Clips()
        {
            string folder = Path.Combine(Application.streamingAssetsPath, "Footage");
            if (!Directory.Exists(folder)) return new string[0];
            var found = Directory.GetFiles(folder, "*.mp4");
            System.Array.Sort(found, System.StringComparer.OrdinalIgnoreCase);
            return found;
        }

        IEnumerator Start()
        {
            canvas = UiKit.Canvas(transform, "Facts", 60);
            UiKit.Fill(canvas, "Back", Color.black);
            main = UiKit.Label(canvas, "Fact", UiKit.Centre, new Vector2(0f, 30f), new Vector2(1500f, 520f), 50);
            small = UiKit.Label(canvas, "Source", UiKit.Bottom, new Vector2(0f, 150f), new Vector2(1200f, 50f), 26);
            small.color = new Color(0.6f, 0.58f, 0.54f);
            SetAlpha(0f);
            GameAudio.I.Music("", 0f, 3f);
            GameAudio.I.Ambience("", 0f, 3f);
            yield return new WaitForSeconds(1.5f);

            var cards = new List<(string, string)>(Facts);
            if (GameFlow.Ending == Ending.Gave) cards.Add(("He gave them everything.\nIt was not enough.", ""));
            if (GameFlow.Ending == Ending.Refused) cards.Add(("He said no once.", ""));

            var clips = Clips();
            yield return Card("This was a game.\nFor Karachi, it is not.",
                clips.Length > 0 ? "The footage you will see is real. Press SPACE to skip a clip." : "", factSeconds);
            for (int i = 0; i < Mathf.Max(cards.Count, clips.Length); i++)
            {
                // Loaded while the statement is on screen, so the clip starts without a wait.
                if (i < clips.Length) Load(clips[i]);
                if (i < cards.Count) yield return Card(cards[i].Item1, cards[i].Item2, factSeconds);
                if (i < clips.Length) yield return Footage(clips[i]);
            }

            CloseFootage();

            GameAudio.I.Music("after", 0.5f, 3f);
            var credits = Resources.Load<TextAsset>("Credits");
            yield return Card(credits ? credits.text : "PEHLI TANKHWAH", "", 10f);
            GameAudio.I.Music("", 0f, 2f);
            GameFlow.Next();
        }

        IEnumerator Card(string fact, string source, float seconds)
        {
            main.text = fact;
            small.text = source;
            GameAudio.I.Play("boom", 0.35f);
            yield return FadeText(0f, 1f, 0.8f);
            for (float at = 0f; at < seconds && !GameInput.Source.SkipPressed; at += Time.deltaTime) yield return null;
            yield return FadeText(1f, 0f, 0.6f);
            yield return new WaitForSeconds(0.4f);
        }

        IEnumerator FadeText(float from, float to, float seconds)
        {
            for (float at = 0f; at < seconds; at += Time.deltaTime)
            {
                SetAlpha(Mathf.Lerp(from, to, at / seconds));
                yield return null;
            }
            SetAlpha(to);
        }

        void SetAlpha(float alpha)
        {
            UiKit.SetAlpha(main, alpha);
            UiKit.SetAlpha(small, alpha);
        }

        // One player and one texture for all clips. Making new ones for each clip caused stutters.
        VideoPlayer player;
        RenderTexture texture;
        bool failed, ended;

        void Load(string clip)
        {
            if (!player)
            {
                texture = new RenderTexture(1920, 1080, 0);
                player = gameObject.AddComponent<VideoPlayer>();
                player.playOnAwake = false;
                player.source = VideoSource.Url;
                player.renderMode = VideoRenderMode.RenderTexture;
                player.targetTexture = texture;
                player.aspectRatio = VideoAspectRatio.FitInside;
                player.audioOutputMode = VideoAudioOutputMode.Direct;
                player.errorReceived += (_, message) => { failed = true; Debug.LogError("Footage: " + message); };
                player.loopPointReached += _ => ended = true;
            }
            player.Stop();
            failed = ended = false;
            player.url = clip;
            player.Prepare();
        }

        IEnumerator Footage(string clip)
        {
            for (float at = 0f; !player.isPrepared && !failed && at < 10f; at += Time.unscaledDeltaTime) yield return null;
            if (!player.isPrepared || failed) yield break; // the story goes on without this clip

            // Remove the last picture of the clip before.
            var active = RenderTexture.active;
            RenderTexture.active = texture;
            GL.Clear(false, true, Color.black);
            RenderTexture.active = active;

            var rect = UiKit.Rect(canvas, "Footage", UiKit.Centre, Vector2.zero, Vector2.zero);
            UiKit.Stretch(rect);
            rect.gameObject.AddComponent<UnityEngine.UI.RawImage>().texture = texture;
            string credit = Path.ChangeExtension(clip, ".txt");
            if (File.Exists(credit))
            {
                // Dark strip, so it can be read over a bright picture.
                var back = UiKit.Box(rect, "CreditBack", UiKit.Bottom, new Vector2(0f, 32f), new Vector2(100f, 48f), new Color(0f, 0f, 0f, 0.75f));
                var label = UiKit.Label(rect, "Credit", UiKit.Bottom, new Vector2(0f, 36f), new Vector2(1600f, 40f), 24);
                label.text = File.ReadAllText(credit).Trim();
                back.rectTransform.sizeDelta = new Vector2(label.preferredWidth + 48f, 48f);
            }

            player.Play();
            yield return null;
            for (float at = 0f; !ended && !failed && at < clipLimit && !GameInput.Source.KickPressed; at += Time.deltaTime)
                yield return null;
            player.Pause();
            Destroy(rect.gameObject);
            yield return new WaitForSeconds(0.5f); // also stops one key press skipping two clips
        }

        void CloseFootage()
        {
            if (!player) return;
            player.Stop();
            Destroy(player);
            texture.Release();
            Destroy(texture);
        }
    }
}
