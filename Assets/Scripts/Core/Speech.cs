using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>Says a line: plays the recording if there is one, and shows the subtitle.</summary>
    public static class Speech
    {
        /// <summary>Returns how long the line lasts, in seconds.</summary>
        public static float Say(string key)
        {
            if (!Dialogue.Lines.TryGetValue(key, out var line))
            {
                Debug.LogError($"No dialogue line called '{key}'.");
                return 0f;
            }
            float recorded = GameAudio.I.Voice(key);
            float seconds = recorded > 0f ? recorded + 0.3f : line.Seconds;
            GameUi.I.Subtitle(line.Urdu, line.English, seconds);
            return seconds;
        }

        public static void Stop()
        {
            GameAudio.I.StopVoice();
            GameUi.I.ClearSubtitle();
        }
    }
}
