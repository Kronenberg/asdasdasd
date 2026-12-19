using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Axiom.Core
{
    /// <summary>
    /// Sound effects and music. Clips load from Resources:
    ///   Audio/SFX/&lt;name&gt;   short sounds (made by Design/tools/sfxgen.py)
    ///   Audio/Music/&lt;name&gt; looping tracks (music_menu, music_solar, music_earth, music_flight) and jingle_win
    /// A missing clip is simply silent, so the game works with any subset of files.
    /// </summary>
    [AutoStaticsCleanup] // audio objects and the clip cache are rebuilt on every Play
    public static partial class Sfx
    {
        public static float SfxVolume = 1f;
        public static float MusicVolume = 0.55f;

        const int Voices = 10;
        const float MinGap = 0.05f; // the same sound is not restarted faster than this

        static GameObject root;
        static AudioSource[] voices;
        static int nextVoice;
        static AudioSource loop;
        static AudioSource musicA, musicB;
        static string musicName;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        // ---------- short sounds ----------

        public static void Play(string name, float volume = 1f, float pitchJitter = 0.04f)
        {
            var clip = Load("Audio/SFX/" + name);
            if (clip == null) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(name, out var t) && now - t < MinGap) return;
            lastPlayed[name] = now;

            Ensure();
            var src = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.PlayOneShot(clip, volume * SfxVolume);
        }

        public static void Click() => Play("sfx_click");
        public static void Hover() => Play("sfx_hover", 0.8f, 0.02f);
        public static void Pick() => Play("sfx_pick");
        public static void Drop() => Play("sfx_drop", 0.8f);
        public static void Correct() => Play("sfx_correct", 1f, 0f);
        public static void Wrong() => Play("sfx_wrong", 1f, 0f);
        public static void Sparkle() => Play("sfx_sparkle", 0.8f, 0.08f);

        /// <summary>A sound that plays after a delay (e.g. with an animation); skipped if owner is destroyed first.</summary>
        public static void PlayLater(Component owner, float delay, string name, float volume = 1f)
        {
            if (owner == null) return;
            Tween.Delay(owner, delay, () => Play(name, volume));
        }

        // ---------- looping sound (rocket engine) ----------

        /// <summary>Starts a looping sound that stops by itself when owner is destroyed.</summary>
        public static void StartLoop(string name, GameObject owner, float volume = 1f)
        {
            var clip = Load("Audio/SFX/" + name);
            if (clip == null) return;
            Ensure();
            loop.clip = clip;
            loop.volume = volume * SfxVolume;
            loop.Play();
            if (owner != null && owner.GetComponent<LoopOwner>() == null) owner.AddComponent<LoopOwner>();
        }

        public static void StopLoop()
        {
            if (loop != null) loop.Stop();
        }

        class LoopOwner : MonoBehaviour
        {
            void OnDestroy() => StopLoop();
        }

        // ---------- music ----------

        /// <summary>Cross-fades to a looping track; the same track keeps playing without a restart.</summary>
        public static void Music(string name)
        {
            if (name == musicName) return;
            var clip = string.IsNullOrEmpty(name) ? null : Load("Audio/Music/" + name);
            if (clip == null && !string.IsNullOrEmpty(name)) return; // file not there yet: keep what plays
            musicName = name;
            Ensure();

            var old = musicA;
            musicA = musicB;
            musicB = old;
            Runner.Fade(musicB, 0f, 0.8f, true);
            if (clip == null) return;
            musicA.clip = clip;
            musicA.volume = 0f;
            musicA.Play();
            Runner.Fade(musicA, MusicVolume, 1.2f, false);
        }

        /// <summary>A short tune over the music (results screen); the music dips while it plays.</summary>
        public static void Jingle(string name)
        {
            var clip = Load("Audio/Music/" + name);
            if (clip == null) return;
            Ensure();
            voices[nextVoice].PlayOneShot(clip, SfxVolume);
            nextVoice = (nextVoice + 1) % voices.Length;
            if (musicA.isPlaying) Runner.Duck(musicA, MusicVolume * 0.3f, MusicVolume, Mathf.Min(clip.length, 6f));
        }

        // ---------- internals ----------

        static AudioClip Load(string path)
        {
            if (clips.TryGetValue(path, out var c)) return c;
            c = Resources.Load<AudioClip>(path);
            clips[path] = c; // remember misses too
            return c;
        }

        static void Ensure()
        {
            if (root != null) return;
            root = new GameObject("Audio");
            Object.DontDestroyOnLoad(root);
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) voices[i] = NewSource(false);
            loop = NewSource(true);
            musicA = NewSource(true);
            musicB = NewSource(true);
            root.AddComponent<Runner>();
        }

        static AudioSource NewSource(bool looping)
        {
            var s = root.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = looping;
            s.spatialBlend = 0f;
            return s;
        }

        /// <summary>Volume fades that keep running across screen changes.</summary>
        [AutoStaticsCleanup]
        partial class Runner : MonoBehaviour
        {
            static Runner instance;
            readonly List<(AudioSource src, float from, float to, float time, float dur, bool stop)> fades =
                new List<(AudioSource, float, float, float, float, bool)>();

            void Awake() => instance = this;

            public static void Fade(AudioSource src, float to, float dur, bool stopAtEnd)
            {
                instance.fades.RemoveAll(f => f.src == src);
                instance.fades.Add((src, src.volume, to, 0f, dur, stopAtEnd));
            }

            public static void Duck(AudioSource src, float low, float back, float hold)
            {
                Fade(src, low, 0.25f, false);
                instance.Invoke(nameof(Unduck), hold);
                instance.duckSrc = src;
                instance.duckBack = back;
            }

            AudioSource duckSrc;
            float duckBack;

            void Unduck()
            {
                if (duckSrc != null && duckSrc == musicA) Fade(duckSrc, duckBack, 1f, false);
            }

            void Update()
            {
                for (int i = fades.Count - 1; i >= 0; i--)
                {
                    var f = fades[i];
                    f.time += Time.unscaledDeltaTime;
                    float k = f.dur <= 0f ? 1f : Mathf.Clamp01(f.time / f.dur);
                    f.src.volume = Mathf.Lerp(f.from, f.to, k);
                    if (k >= 1f)
                    {
                        if (f.stop) f.src.Stop();
                        fades.RemoveAt(i);
                    }
                    else fades[i] = f;
                }
            }
        }
    }
}
