using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kit
{
    /// <summary>
    /// A score in layers that run on one clock. Every stem of a song is a loop of exactly the same length; raise Level from 0 to 1 as the game goes on and they join one by one, on the bar.
    /// Clips come from Resources/Music: "farm_0, farm_1, farm_2" is a song called farm with three layers.
    /// </summary>
    public static class Music
    {
        class Song { public string Name; public AudioSource[] A; public float[] Now; public float[] At; public float Fade, Goal; public double Start; public float Bar; public int Beat; }
        static readonly List<Song> songs = new(); static string want = ""; static float check; static double lastDsp; static bool alive;
        /// <summary>How much of the score is heard, 0 to 1. Layer k of n comes in at k / n, unless you gave your own places in Play.</summary>
        public static float Level; /// <summary>Seconds for a layer to come in.</summary>
        public static float LayerFade = 2.5f; public static float Vol = .8f; public static string Current => want;
        /// <summary>Turn one layer up or down by hand on top of Level: drums for a chase. -1 gives it back.</summary>
        public static void Layer(int i, float vol) { if (vol < 0) byHand.Remove(i); else byHand[i] = vol; } static readonly Dictionary<int, float> byHand = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Reset() { songs.Clear(); byHand.Clear(); want = ""; Level = 0; hooked = null; alive = false; lastDsp = 0; } static Transform hooked;

        /// <summary>Starts a song and fades the last one out. Asking for the song that is playing changes nothing. `bar` is the length of a bar in seconds, so that layers join on it.</summary>
        public static void Play(string name, float bar = 0, float[] places = null)
        {
            if (want == name) return; var clips = new List<AudioClip>(); var one = Resources.Load<AudioClip>("Music/" + name); if (one) clips.Add(one); for (int i = 0; i < 12; i++) { var c = Resources.Load<AudioClip>($"Music/{name}_{i}"); if (!c) break; clips.Add(c); } Play(name, clips, bar, places);
        }
        public static void Play(string name, IList<AudioClip> clips, float bar = 0, float[] places = null)
        {
            if (want == name) return; var root = Snd.Root; if (hooked != root) { hooked = root; Host.LateTick += Frame; } want = name; foreach (var s in songs) s.Goal = 0; if (clips.Count == 0) { Debug.LogWarning("Music: no clips Resources/Music/" + name); return; }
            var n = new Song { Name = name, A = new AudioSource[clips.Count], Now = new float[clips.Count], At = places ?? new float[clips.Count], Goal = 1, Bar = bar }; if (places == null) for (int i = 0; i < clips.Count; i++) n.At[i] = (float)i / clips.Count; for (int i = 0; i < clips.Count; i++) { var a = Snd.Source("music " + name + " " + i); a.clip = clips[i]; a.loop = true; a.volume = 0; a.priority = 0; if (Mathf.Abs(clips[i].samples - clips[0].samples) > 2) Debug.LogWarning($"Music: {name} layer {i} is {clips[i].samples} samples long, layer 0 is {clips[0].samples}. They will drift apart."); n.A[i] = a; n.Now[i] = n.At[i] <= Level ? 1 : 0; } songs.Add(n);
        }
        public static void Stop(float seconds = 1.5f) { want = ""; stopFade = seconds; foreach (var s in songs) s.Goal = 0; } static float stopFade = 1.5f;
        /// <summary>Seconds into the loop, for things that move to the beat.</summary>
        public static double Time { get { foreach (var s in songs) if (s.Name == want && s.Start > 0 && s.A[0].isPlaying) return s.A[0].timeSamples / (double)s.A[0].clip.frequency; return 0; } }
        static void Frame()
        {
            float dt = Mathf.Min(.1f, UnityEngine.Time.unscaledDeltaTime); double dsp = AudioSettings.dspTime; if (dsp != lastDsp) alive = true; lastDsp = dsp; if (!alive) return; bool look = (check -= dt) < 0; if (look) check = 1.5f;
            for (int k = songs.Count - 1; k >= 0; k--)
            {
                var s = songs[k]; if (s.Start == 0) { if (s.Goal == 0) { Drop(k); continue; } foreach (var a in s.A) if (a.clip.loadState == AudioDataLoadState.Loading) goto next; else if (a.clip.loadState == AudioDataLoadState.Unloaded) { a.clip.LoadAudioData(); goto next; } s.Start = dsp + .12; foreach (var a in s.A) a.PlayScheduled(s.Start); }
                s.Fade = Mathf.MoveTowards(s.Fade, s.Goal, dt / Mathf.Max(.05f, s.Goal > 0 ? .8f : stopFade)); if (s.Goal == 0 && s.Fade <= 0) { Drop(k); continue; }
                bool onBar = true; if (s.Bar > .05f && s.A[0].isPlaying) { int b = (int)(s.A[0].time / s.Bar); onBar = b != s.Beat; s.Beat = b; } for (int i = 0; i < s.A.Length; i++) { bool on = s.At[i] <= Level + 1e-4f; float to = byHand.TryGetValue(i, out var h) ? h : on ? 1 : 0; if (onBar || s.Now[i] > 0 && s.Now[i] < 1 || h > 0) s.Now[i] = Mathf.MoveTowards(s.Now[i], to, Mathf.Max(dt / Mathf.Max(.05f, LayerFade), onBar ? .002f : 0)); s.A[i].volume = Mathf.Clamp01(Mathf.Sin(s.Now[i] * Mathf.PI / 2) * Mathf.Sin(s.Fade * Mathf.PI / 2) * Vol * Settings.Now.Music * Settings.Now.Master * Snd.DuckNow); }
                // Layers start on the same sample and stay there. A stalled phone can break that, so look now and then.
                if (look && s.A[0].isPlaying) for (int i = 1; i < s.A.Length; i++) { if (!s.A[i].isPlaying) { s.A[i].Play(); s.A[i].timeSamples = s.A[0].timeSamples; continue; } int d = Mathf.Abs(s.A[i].timeSamples - s.A[0].timeSamples), n = s.A[0].clip.samples; d = Mathf.Min(d, n - d); if (d > s.A[0].clip.frequency / 16) s.A[i].timeSamples = Mathf.Min(s.A[0].timeSamples, s.A[i].clip.samples - 1); }
                next:;
            }
        }
        static void Drop(int k) { foreach (var a in songs[k].A) UnityEngine.Object.Destroy(a.gameObject); songs.RemoveAt(k); }
    }
}
