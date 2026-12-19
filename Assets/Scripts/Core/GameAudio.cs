using System.Collections.Generic;
using UnityEngine;

namespace PehliTankhwah
{
    /// <summary>
    /// All sound goes through here. It creates itself on first use and survives scene changes.
    /// Clips load by name from Assets/Audio/Resources/Music, SFX and Voice.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        const float VoiceDuck = 0.45f; // music level while someone speaks

        static GameAudio instance;
        static bool quitting;

        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

        public static GameAudio I
        {
            get
            {
                if (!instance && !quitting)
                {
                    instance = new GameObject("GameAudio").AddComponent<GameAudio>();
                    DontDestroyOnLoad(instance.gameObject);
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            quitting = false;
            clips.Clear();
        }

        sealed class Channel
        {
            public AudioSource Source;
            public float Target, Level, PerSecond = 1f;
        }

        Channel musicA, musicB, ambience;
        AudioSource effects, voice;
        float duck = 1f;

        public string MusicName { get; private set; } = "";

        void Awake()
        {
            musicA = NewChannel();
            musicB = NewChannel();
            ambience = NewChannel();
            effects = NewSource(gameObject, false);
            voice = NewSource(gameObject, false);
        }

        void OnApplicationQuit() => quitting = true;

        Channel NewChannel() => new Channel { Source = NewSource(gameObject, true) };

        static AudioSource NewSource(GameObject on, bool loop)
        {
            var source = on.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        public static AudioClip Clip(string path, bool warn = true)
        {
            if (clips.TryGetValue(path, out var clip)) return clip;
            clip = Resources.Load<AudioClip>(path);
            if (!clip && warn) Debug.LogWarning($"Sound not found: Assets/Audio/Resources/{path}");
            clips[path] = clip;
            return clip;
        }

        /// <summary>Crossfades to a track. An empty name fades to silence.</summary>
        public void Music(string track, float volume = 0.6f, float fadeSeconds = 2f)
        {
            if (track == MusicName && track != "")
            {
                musicA.Target = volume;
                return;
            }
            MusicName = track;
            (musicA, musicB) = (musicB, musicA);
            musicB.Target = 0f;
            musicB.PerSecond = 1f / Mathf.Max(0.02f, fadeSeconds);
            Begin(musicA, track == "" ? null : Clip("Music/" + track), volume, fadeSeconds);
        }

        /// <summary>Background of the place: city_day, city_night, night, fan, tube_buzz.</summary>
        public void Ambience(string sound, float volume = 0.5f, float fadeSeconds = 1.5f)
        {
            var clip = sound == "" ? null : Clip("SFX/" + sound);
            if (clip && ambience.Source.clip == clip && ambience.Source.isPlaying) ambience.Target = volume;
            else Begin(ambience, clip, volume, fadeSeconds);
        }

        static void Begin(Channel channel, AudioClip clip, float volume, float fadeSeconds)
        {
            channel.PerSecond = 1f / Mathf.Max(0.02f, fadeSeconds);
            channel.Level = 0f;
            channel.Source.volume = 0f;
            channel.Source.clip = clip;
            channel.Target = clip ? volume : 0f;
            if (clip) channel.Source.Play();
            else channel.Source.Stop();
        }

        public void Play(string sound, float volume = 1f)
        {
            var clip = Clip("SFX/" + sound);
            if (clip) effects.PlayOneShot(clip, volume);
        }

        /// <summary>For sounds that may not be supplied, such as the azaan recording.</summary>
        public void PlayIfPresent(string sound, float volume = 1f)
        {
            var clip = Clip("SFX/" + sound, false);
            if (clip) effects.PlayOneShot(clip, volume);
        }

        /// <summary>A looping sound that the caller controls. It starts silent.</summary>
        public static AudioSource Loop(GameObject owner, string sound)
        {
            var source = NewSource(owner, true);
            source.clip = Clip("SFX/" + sound);
            source.volume = 0f;
            if (source.clip) source.Play();
            return source;
        }

        /// <summary>Plays a recording if it exists. Returns its length, or 0.</summary>
        public float Voice(string key)
        {
            voice.Stop();
            var clip = Clip("Voice/VO_" + key, false);
            if (!clip) return 0f;
            voice.clip = clip;
            voice.Play();
            return clip.length;
        }

        public void StopVoice() => voice.Stop();

        /// <summary>Total silence this instant. Used for the cut to black.</summary>
        public void Cut()
        {
            foreach (var channel in new[] { musicA, musicB, ambience })
            {
                channel.Target = channel.Level = channel.Source.volume = 0f;
                channel.Source.Stop();
            }
            MusicName = "";
            effects.Stop();
            voice.Stop();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            duck = Mathf.MoveTowards(duck, voice.isPlaying ? VoiceDuck : 1f, 2.5f * dt);
            Step(musicA, dt, duck);
            Step(musicB, dt, duck);
            Step(ambience, dt, 1f);
        }

        static void Step(Channel channel, float dt, float scale)
        {
            channel.Level = Mathf.MoveTowards(channel.Level, channel.Target, channel.PerSecond * dt);
            channel.Source.volume = channel.Level * scale;
            if (channel.Level <= 0f && channel.Target <= 0f && channel.Source.isPlaying) channel.Source.Stop();
        }
    }
}
