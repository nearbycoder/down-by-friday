using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kit
{
    /// <summary>
    /// Sound effects. Snd.Hit("clang", pos) and nothing else is needed: clips come from Resources/Sfx by name, "clang1, clang2, clang3" are picked in turn, the pitch wanders,
    /// calls that come too close together merge into one louder hit, and no sound can take all the voices.
    /// </summary>
    public static class Snd
    {
        public class Def { public string Name; public AudioClip[] Clips; /// <summary>Most of this sound at once.</summary>
            public int Cap = 4; /// <summary>Calls within this many seconds become one.</summary>
            public float Merge = .045f; /// <summary>Pitch wander, plus and minus.</summary>
            public float Wander = .06f; public float Vol = 1, Pitch = 1; public float Near = 6, Far = 90; /// <summary>0 is a UI sound, 1 comes from its place.</summary>
            public float Space = 1; public bool Ambience; internal float last = -9; internal int turn; internal Voice voice; }
        internal class Voice { public AudioSource A; public Def D; public float Gain, Since; public int Merged; }
        const int Voices = 28; static readonly Dictionary<string, Def> defs = new(); static readonly List<Voice> pool = new(); static readonly List<Loop> loops = new(); static Transform root; static float duck = 1, duckGoal = 1, duckLeft, limit = 1; static readonly System.Random rng = new(5);
        /// <summary>How hard the limiter is working, 1 is not at all. If it often drops under 0.6 your mix is too loud.</summary>
        public static float Limiting => limit; internal static float DuckNow => duck; public static int Playing { get { int n = 0; foreach (var v in pool) if (v.A.isPlaying) n++; return n; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Start() { defs.Clear(); pool.Clear(); loops.Clear(); duck = duckGoal = limit = 1; root = null; }
        static void Ready() { if (root) return; root = new GameObject("Sound").transform; root.SetParent(Host.I.transform, false); for (int i = 0; i < Voices; i++) pool.Add(new Voice { A = Source("voice " + i) }); Host.LateTick += Frame; Host.Shown += s => AudioListener.pause = !s; }
        internal static AudioSource Source(string n) { var g = new GameObject(n); g.transform.SetParent(root, false); var a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0; a.spatialBlend = 0; return a; }
        internal static Transform Root { get { Ready(); return root; } }
        /// <summary>Change how a sound behaves: Snd.Set("coin").Cap = 8. With clips it also registers sounds that are not in Resources.</summary>
        public static Def Set(string name, params AudioClip[] clips) { if (!defs.TryGetValue(name, out var d)) { d = new Def { Name = name }; if (clips.Length > 0) d.Clips = clips; else { var l = new List<AudioClip>(); var c = Resources.Load<AudioClip>("Sfx/" + name); if (c) l.Add(c); for (int i = 1; i < 20; i++) { c = Resources.Load<AudioClip>("Sfx/" + name + i); if (!c) break; l.Add(c); } d.Clips = l.ToArray(); if (l.Count == 0) Debug.LogWarning("Snd: no clip Resources/Sfx/" + name); } defs[name] = d; } else if (clips.Length > 0) d.Clips = clips; return d; }
        /// <summary>Flat, for UI and rewards.</summary>
        public static void Hit(string name, float vol = 1, float pitch = 1) => Go(Set(name), null, vol, pitch);
        public static void Hit(string name, Vector3 at, float vol = 1, float pitch = 1) => Go(Set(name), at, vol, pitch);
        /// <summary>A run of rewards climbs a scale: step 0, 1, 2... walks up a pentatonic scale and stops at two octaves.</summary>
        public static void Step(string name, int step, float vol = 1) { int[] p = { 0, 2, 4, 7, 9 }; step = Mathf.Clamp(step, 0, 10); float was = Set(name).Wander; defs[name].Wander = 0; Hit(name, vol, Mathf.Pow(2, (p[step % 5] + 12 * (step / 5)) / 12f)); defs[name].Wander = was; }
        static void Go(Def d, Vector3? at, float vol, float pitch)
        {
            Ready(); if (d.Clips.Length == 0 || vol <= .001f || Settings.Now.Sfx * Settings.Now.Master <= .001f) return; float now = Time.unscaledTime;
            // Too soon after the last: make that one louder instead. Ten at once is about twice one, not ten times.
            if (now - d.last < d.Merge && d.voice != null && d.voice.D == d && d.voice.A.isPlaying) { var m = d.voice; m.Merged++; m.Gain = Mathf.Min(Mathf.Max(m.Gain, vol * d.Vol) + vol * d.Vol * .25f / m.Merged, 1.6f * d.Vol); return; }
            Voice free = null, own = null, weak = null; int mine = 0; float low = 9; foreach (var v in pool) { if (!v.A.isPlaying) { free ??= v; continue; } if (v.D == d) { mine++; if (own == null || v.Since < own.Since) own = v; } float s = v.Gain * (1 - .5f * Mathf.Clamp01((now - v.Since) / 1.5f)); if (s < low) { low = s; weak = v; } } var use = mine >= d.Cap ? own : free ?? (low < vol * d.Vol ? weak : null); if (use == null) return;
            int k = d.Clips.Length == 1 ? 0 : d.turn = (d.turn + 1 + rng.Next(d.Clips.Length - 1)) % d.Clips.Length; use.D = d; use.Gain = vol * d.Vol; use.Since = d.last = now; use.Merged = 0; d.voice = use; var a = use.A; a.Stop(); a.clip = d.Clips[k]; a.pitch = Mathf.Clamp(pitch * d.Pitch * (1 + ((float)rng.NextDouble() * 2 - 1) * d.Wander), .1f, 3); a.spatialBlend = at == null ? 0 : d.Space; a.minDistance = d.Near; a.maxDistance = d.Far; if (at != null) a.transform.position = at.Value; a.volume = Mathf.Clamp01(use.Gain * Bus(d.Ambience) * limit); a.Play();
        }
        static float Bus(bool amb) => (amb ? Settings.Now.Ambience : Settings.Now.Sfx) * Settings.Now.Master;
        /// <summary>Quiets music and ambience for a moment under something important.</summary>
        public static void Duck(float to = .35f, float seconds = 1) { duckGoal = Mathf.Min(duckGoal, to); duckLeft = Mathf.Max(duckLeft, seconds); }

        /// <summary>A sound that goes on: wind, an engine, scraping. Set Vol and Pitch every frame; it glides, and starts and stops itself.</summary>
        public class Loop { internal AudioSource A; public float Vol, Pitch = 1; /// <summary>Seconds to follow a change.</summary>
            public float Glide = .12f; public bool Ambience; public Transform Follow; public Vector3 At { set => A.transform.position = value; } public void End() { Vol = 0; ended = true; } internal bool ended; }
        public static Loop Hum(string name, bool ambience = false, Transform follow = null) { Ready(); var d = Set(name); var l = new Loop { A = Source("loop " + name), Ambience = ambience, Follow = follow }; l.A.loop = true; l.A.clip = d.Clips.Length > 0 ? d.Clips[0] : null; l.A.volume = 0; l.A.spatialBlend = follow ? 1 : 0; l.A.minDistance = d.Near; l.A.maxDistance = d.Far; loops.Add(l); return l; }

        static void Frame()
        {
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime); if (duckLeft > 0) duckLeft -= dt; else duckGoal = 1; duck = Mathf.MoveTowards(duck, duckGoal, dt * (duckGoal < duck ? 8 : 1.2f));
            // The browser gives no way to touch the mixed sound, so this looks at what is about to sound together and turns all of it down. Unrelated sounds add up as power, not as volume.
            float p = 0; foreach (var v in pool) if (v.A.isPlaying) { float g = v.Gain * Far(v.A); p += g * g; } foreach (var l in loops) if (l.A.isPlaying) { float g = l.A.volume * Far(l.A); p += g * g * .5f; } float want = p > 1.4f ? Mathf.Sqrt(1.4f / p) : 1; limit = want < limit ? Mathf.Lerp(limit, want, .7f) : Mathf.MoveTowards(limit, want, dt * 1.5f);
            foreach (var v in pool) if (v.A.isPlaying) v.A.volume = Mathf.Clamp01(v.Gain * Bus(v.D.Ambience) * limit * (v.D.Ambience ? duck : 1));
            for (int i = loops.Count - 1; i >= 0; i--) { var l = loops[i]; float goal = Mathf.Clamp01(l.Vol) * Bus(l.Ambience) * limit * (l.Ambience ? duck : 1), k = 1 - Mathf.Exp(-dt / Mathf.Max(.01f, l.Glide)); l.A.volume = Mathf.Lerp(l.A.volume, goal, k); l.A.pitch = Mathf.Lerp(l.A.pitch, l.Pitch, k); if (l.Follow) l.A.transform.position = l.Follow.position; if (goal > .003f && !l.A.isPlaying && l.A.clip) { l.A.time = (float)rng.NextDouble() * l.A.clip.length * .9f; l.A.Play(); } else if (goal <= .003f && l.A.volume < .004f) { if (l.A.isPlaying) l.A.Stop(); if (l.ended) { UnityEngine.Object.Destroy(l.A.gameObject); loops.RemoveAt(i); } } }
        }
        static AudioListener ear; static float Far(AudioSource a) { if (a.spatialBlend < .01f) return 1; if (!ear) ear = UnityEngine.Object.FindAnyObjectByType<AudioListener>(); if (!ear) return 1; return 1 - Mathf.InverseLerp(a.minDistance, a.maxDistance, (ear.transform.position - a.transform.position).magnitude) * a.spatialBlend; }
    }
}
