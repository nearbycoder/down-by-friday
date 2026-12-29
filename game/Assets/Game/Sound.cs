// Everything you hear. Effects come from a small pool of voices with rate limits (two hundred bricks must not make mud),
// machines and weather are loops that follow the crane, and the score is stems that join in as the day goes on.
// Clips live in Resources/Audio and are made by audio/build.sh. Works on the web: no filters, no threads, no microphone.
using System;
using System.Collections;
using System.Collections.Generic;
using DBF.Rules;
using DBF.Sim;
using UnityEngine;

namespace DBF.Game
{
    public sealed class Sound : MonoBehaviour
    {
        public static Sound I { get; private set; }
        /// Short descriptions for players who cannot hear them ("a beam creaks"). At most one every couple of seconds.
        public event Action<string> Caption;

        IGame g; Transform root; Camera cam; bool live; double dsp0 = -1; float now;

        // ---- for the screens: Sound.Ui("button"), "toggle", "paper", "stamp", "purchase", "coin", "radio_click", "radio_blip" ----
        /// Also takes the names the screens use: click, tick, no. Wire it with: screens.UiSound += s => Sound.Ui(s);
        public static void Ui(string name) => Ui(name, 1, 1);
        public static void Ui(string name, float volume, float pitch = 1)
        {
            if (I == null || I.g == null) return;
            switch (name) { case "click": name = "button"; break; case "tick": name = "rubble_tick"; volume *= .7f; break; case "no": name = "button"; pitch *= .62f; break; case "coin": pitch *= .84f; break; }
            I.Play(name, volume, pitch, 0, .02f, Bus.Fx, 40);
        }
        /// The dusk card counting up: call per line or per tick, t = 0..1 through the count.
        public static void CountTick(float t) { if (I != null) I.Play("coin", .5f, .84f + .5f * Mathf.Clamp01(t), 0, .04f, Bus.Fx, 60); }
        /// The finale: something was put up. k = 0..1 through the building.
        public static void Placed(float k) { if (I == null) return; I.Play("thud", .5f, 1.05f, 0, 0, Bus.Fx, 30); I.Play("chain_clink", .6f, 1, .1f, 0, Bus.Fx, 60); I.Note(k); }

        enum Bus : byte { Fx, Amb, Music }

        // ---- one-shot voices ----
        sealed class Voice { public AudioSource S; public float Prio, Start, Vol, End; public Bus Bus; public string Fam = ""; }
        sealed class Family { public AudioClip[] Clips = Array.Empty<AudioClip>(); public int Last = -1; public float NextOk, LastVol; public int Max = 3; public float Gap = .05f, Vol = 1; public bool Loaded; }
        const int VoiceCount = 24;
        readonly Voice[] voices = new Voice[VoiceCount];
        readonly Dictionary<string, Family> fam = new Dictionary<string, Family>();
        readonly System.Random rnd = new System.Random(7);
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        // volume, shortest gap between two of them, how many at once
        static readonly (string, float, float, int)[] Table =
        {
            ("hit_", 1f, .07f, 3), ("break_", .62f, .055f, 3), ("break_glass", .7f, .07f, 3), ("collapse_small", .8f, .22f, 2), ("collapse_medium", .92f, .6f, 2), ("collapse_huge", 1f, 1.6f, 1),
            ("creak_timber", .72f, .30f, 2), ("groan_steel", .72f, .8f, 2), ("crack_concrete", .85f, .42f, 2), ("tick_stress", .5f, .05f, 3), ("thud", .62f, .08f, 3), ("thud_heavy", .9f, .25f, 2),
            ("chain_clink", .4f, .12f, 2), ("chain_taut", .6f, .3f, 1), ("spark", .5f, .09f, 2), ("slip", .8f, .2f, 1), ("catch", .8f, .3f, 1), ("thumper", 1f, .2f, 2), ("dynamite", 1f, .08f, 3),
            ("bell", .8f, .35f, 2), ("piano_note", .55f, .05f, 5), ("piano_smash", .9f, .35f, 2), ("magnet_clank", .8f, .2f, 2), ("honk", .7f, .35f, 1), ("wings", .5f, .5f, 1), ("pigeons", .55f, 4f, 1),
            ("pipe_burst", .85f, .4f, 1), ("coin", .42f, .045f, 3), ("rubble_tick", .4f, .05f, 3), ("prop_break", .7f, .1f, 2), ("swoosh", .5f, .35f, 1), ("radio_blip", .6f, .8f, 1), ("radio_click", .7f, .1f, 1),
            ("whistle", .6f, 3f, 1), ("kettle", .4f, 20f, 1), ("sting_fall", .85f, 6f, 1), ("sting_ontime", .95f, 3f, 1), ("sting_late", .85f, 3f, 1), ("sting_found", .85f, 1.5f, 1), ("sting_lost", .8f, 2f, 1), ("sting_move", .9f, 3f, 1),
        };

        Family Fam(string n)
        {
            if (fam.TryGetValue(n, out var f)) return f;
            f = new Family(); int best = -1;
            foreach (var (k, v, gap, max) in Table) if (n.StartsWith(k, StringComparison.Ordinal) && k.Length > best) { best = k.Length; f.Vol = v; f.Gap = gap; f.Max = max; }
            fam[n] = f; Fill(n, f); return f;
        }
        static void Fill(string n, Family f)
        {
            if (f.Loaded) return; f.Loaded = true; var l = new List<AudioClip>();
            for (int i = 1; i <= 12; i++) { var c = Resources.Load<AudioClip>("Audio/" + n + "_" + i); if (c == null) break; l.Add(c); }
            f.Clips = l.ToArray();
        }

        /// Returns the voice, or null when it was held back.
        Voice Play(string name, float vol, float pitch, float delay, float vary, Bus bus, float prio, float pan = 0, bool force = false)
        {
            if (!live || vol < .02f) return null; var f = Fam(name); int n = f.Clips.Length; if (n == 0) return null;
            if (!force && now < f.NextOk && vol < f.LastVol * 1.5f) return null;
            int same = 0; Voice weakest = null, free = null;
            foreach (var v in voices)
            {
                bool busy = v.S.isPlaying || now < v.End && v.S.clip != null && now - v.Start < .3f;
                if (!busy) { free = v; continue; }
                if (v.Fam == name) { same++; }
                if (weakest == null || Rank(v) < Rank(weakest)) weakest = v;
            }
            if (same >= f.Max)
            {   // keep the family's size: replace its quietest member, or stay silent
                Voice q = null; foreach (var v in voices) if (v.Fam == name && v.S.isPlaying && (q == null || Rank(v) < Rank(q))) q = v;
                if (q == null || !force && Rank(q) > vol * 100 + (100 - prio)) return null; free = q;
            }
            if (free == null) { if (weakest == null || Rank(weakest) > vol * 100 + (100 - prio)) return null; free = weakest; }
            int i = n == 1 ? 0 : rnd.Next(n); if (n > 1 && i == f.Last) i = (i + 1) % n; f.Last = i;
            f.NextOk = now + f.Gap * R(.85f, 1.25f); f.LastVol = vol;
            var s = free.S; s.Stop(); s.clip = f.Clips[i]; s.pitch = Mathf.Clamp(pitch * (1 + R(-vary, vary)), .3f, 3f); s.panStereo = Mathf.Clamp(pan, -.8f, .8f); s.priority = (int)Mathf.Clamp(prio + 20, 10, 220);
            free.Vol = vol * f.Vol; free.Prio = prio; free.Start = now + delay; free.Bus = bus; free.Fam = name; free.End = free.Start + s.clip.length / s.pitch; s.volume = Mathf.Clamp01(free.Vol * Gain(bus) * (bus == Bus.Fx ? .9f * crowd : 1));
            if (delay > 0) s.PlayDelayed(delay); else s.Play();
            return free;
        }
        // the short pieces are written in G; each town has its own key
        static readonly int[] Key = { 0, 2, 3, -3, -2 };
        float KeyPitch => g.Phase == Phase.Finale || g.Phase == Phase.Yard || g.Phase == Phase.Credits ? 1 : Mathf.Pow(2, Key[Mathf.Clamp(g.Rules != null ? g.Rules.S.Town : 0, 0, 4)] / 12f);
        void Sting(string n, float vol, float delay) { Play(n, vol, KeyPitch, delay, 0, Bus.Music, 0, 0, true); }
        float Rank(Voice v) { float left = v.End - now, len = Mathf.Max(.05f, v.End - v.Start); return (v.Vol * 100 + (100 - v.Prio)) * Mathf.Clamp01(left / len + .15f); }
        float Gain(Bus b) { var s = g.Settings; return b == Bus.Fx ? s.Effects : b == Bus.Amb ? s.Ambience : s.Music; }

        /// An effect at a place in the world: panned, and quieter off screen.
        Voice At(string name, float x, float y, float vol, float pitch = 1, float vary = .06f, float prio = 100, float delay = 0, bool force = false) { Place(x, y, out float p, out float a); return Play(name, vol * a, pitch, delay, vary, Bus.Fx, prio, p, force); }
        void Place(float x, float y, out float pan, out float att)
        {
            pan = 0; att = 1; if (cam == null) return; var v = cam.WorldToViewportPoint(new Vector3(x, y, 0)); if (v.z < 0) { att = .5f; return; }
            float dx = v.x - .5f, dy = v.y - .5f; pan = Mathf.Clamp(dx * 1.3f, -.75f, .75f); float off = Mathf.Max(0, Mathf.Abs(dx) - .5f) + Mathf.Max(0, Mathf.Abs(dy) - .5f); att = 1 / (1 + 1.6f * off);
        }

        // ---- loops. Each file is one period plus a little of the next; two sources take turns and cross over, so no player's loop gap can be heard ----
        sealed class Loop
        {
            readonly AudioSource[] s = new AudioSource[2]; int cur; readonly string name; readonly float over; bool tried; AudioClip clip;
            public float Vol, Target, Pitch = 1, Pan, Up = 6, Down = 4; public Bus Bus;
            public Loop(Transform root, string name, Bus bus, float over, int prio) { this.name = name; this.over = over; Bus = bus; for (int i = 0; i < 2; i++) { s[i] = Source(root, name); s[i].priority = prio; } }
            public void Tick(float dt, float gain)
            {
                Vol = Mathf.MoveTowards(Vol, Target, dt * (Target > Vol ? Up : Down)); float v = Vol * gain;
                if (v < .003f) { if (s[0].isPlaying) s[0].Stop(); if (s[1].isPlaying) s[1].Stop(); return; }
                if (clip == null) { if (tried) return; tried = true; clip = Later.Clip(name); if (clip == null) { tried = !Later.Coming; return; } s[0].clip = s[1].clip = clip; }
                if (clip.loadState != AudioDataLoadState.Loaded) { if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData(); return; }
                var a = s[cur]; var b = s[1 - cur]; float len = clip.length, ov = Mathf.Min(over, len * .4f);
                if (!a.isPlaying) { a.time = 0; a.Play(); }
                float t = a.time, k = Mathf.Clamp01((t - (len - ov)) / (ov * .8f));   // same material in both: a straight cross is exact
                if (k > 0) { if (!b.isPlaying) { b.time = 0; b.Play(); } a.volume = v * (1 - k); b.volume = v * k; if (k >= 1) { a.Stop(); cur = 1 - cur; } }
                else { a.volume = v; }
                a.pitch = b.pitch = Mathf.Clamp(Pitch, .3f, 3); a.panStereo = b.panStereo = Pan;
            }
            public void Free() { s[0].Stop(); s[1].Stop(); s[0].clip = s[1].clip = null; if (clip != null) Resources.UnloadAsset(clip); clip = null; tried = false; Vol = Target = 0; }
        }
        static AudioSource Source(Transform root, string name) { var o = new GameObject(name); o.transform.SetParent(root, false); var s = o.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = false; s.spatialBlend = 0; s.dopplerLevel = 0; s.bypassEffects = s.bypassListenerEffects = s.bypassReverbZones = true; return s; }
        readonly List<Loop> loops = new List<Loop>();
        Loop idle, load, tracks, whoosh, run, reel, debS, debM, debL, fuse, jet, furnace, magnet, ambA, ambB; string ambName = "";
        readonly Dictionary<string, Loop> amb = new Dictionary<string, Loop>();
        Loop L(string n, float up = 6, float down = 4, int prio = 70) { var l = new Loop(root, n, Bus.Fx, .5f, prio) { Up = up, Down = down }; loops.Add(l); return l; }

        // ---- the score ----
        sealed class Deck
        {
            public string Name; public AudioClip[] Clips; public AudioSource[,] S; public float[] Level = new float[3], Want = new float[3]; public float Fade, FadeTo = 1, FadeRate = .7f; public double Next, Len; public int Turn; public bool Started, Once; public int Stems;
            public void Stop() { foreach (var s in S) if (s != null) { s.Stop(); s.clip = null; } if (Clips != null) foreach (var c in Clips) if (c != null) Resources.UnloadAsset(c); Clips = null; }
        }
        static readonly string[] Stem = { "bed", "rhythm", "melody" };
        static readonly string[] TownMusic = { "lane", "row", "sea", "works", "city" }, TownAmb = { "allotment", "street", "seaside", "power", "city" };
        readonly List<Deck> decks = new List<Deck>(); readonly HashSet<string> missing = new HashSet<string>(); readonly Dictionary<string, float> lens = new Dictionary<string, float>();
        float crowd = 1, duck = 1, duckTo = 1, duckHold, duckRel = .5f, hush = 1, hushT, hushOk;
        void Duck(float to, float hold, float rel = .5f) { if (to < duckTo || duckHold <= 0) { duckTo = to; } duckHold = Mathf.Max(duckHold, hold); duckRel = rel; }

        public void Init(IGame game)
        {
            if (g != null) return; I = this; g = game; root = new GameObject("Voices").transform; root.SetParent(transform, false);
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            for (int i = 0; i < VoiceCount; i++) voices[i] = new Voice { S = Source(root, "voice" + i) };
            idle = L("loop_engine_idle", 1.2f, 1f, 60); load = L("loop_engine_load", 3f, 1.6f, 60); tracks = L("loop_tracks", 5, 3.5f); whoosh = L("loop_whoosh", 8, 5, 65); run = L("loop_chain_run", 8, 7); reel = L("loop_reel", 8, 8);
            debS = L("loop_debris_small", 6, 1.6f); debM = L("loop_debris_medium", 6, 1.3f); debL = L("loop_debris_large", 6, 1f, 50); fuse = L("loop_fuse", 8, 10, 50); jet = L("loop_jet", 2.5f, 1f); furnace = L("loop_furnace", 1.5f, 1.5f); magnet = L("loop_magnet", 2, 2);
            var t = Resources.Load<TextAsset>("Audio/music");
            if (t != null) foreach (var line in t.text.Split('\n')) { var p = line.Trim().Split(' '); if (p.Length >= 2 && float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s)) lens[p[0]] = s; }
            g.SimEvent += OnSim; g.PhaseChanged += OnPhase; g.Earned += OnEarned; g.Bought += OnBought; g.Toast += OnToast; g.FallEnded += OnFall; g.CardShown += OnCard;
            StartCoroutine(Warm()); StartCoroutine(Later.Fetch());
        }
        void OnDestroy() { if (g != null) { g.SimEvent -= OnSim; g.PhaseChanged -= OnPhase; g.Earned -= OnEarned; g.Bought -= OnBought; g.Toast -= OnToast; g.FallEnded -= OnFall; g.CardShown -= OnCard; } if (I == this) I = null; }
        IEnumerator Warm()
        {   // the sounds of the first minute first, a family a frame, so nothing hitches later
            string[] first = { "hit_timber", "hit_brick", "creak_timber", "tick_stress", "break_timber", "break_brick", "break_glass", "collapse_small", "crack_concrete", "thud", "coin", "chain_clink", "chain_taut", "button", "hit_glass", "collapse_medium", "thud_heavy", "break_plaster", "break_tile", "hit_plaster", "hit_tile", "purchase", "paper", "stamp", "radio_blip", "groan_steel", "hit_concrete", "hit_steel", "hit_stone", "break_concrete", "break_steel", "break_stone", "collapse_huge", "prop_break", "spark", "swoosh", "honk" };
            foreach (var n in first) { Fam(n); yield return null; }
        }

        // ---- frame ----
        float bx, by, bvx, bvy, speed, lastSpeed, lastChain, chainRate, tip, tipAcc, lastTipV; bool haveBall, rising, wasSlack; float clinkIn, warmth, fallMass; bool scared, engineOn;
        void Update()
        {
            if (g == null) return; float dt = Mathf.Min(Time.unscaledDeltaTime, .1f); now = Time.unscaledTime;
            // the browser keeps the clock still until the first touch; nothing is started before it moves, so nothing piles up
            double d = AudioSettings.dspTime; if (!live) { if (dsp0 < 0) dsp0 = d; else if (d > dsp0 + .02) live = true; else { AudioListener.volume = g.Settings.Master; return; } }
            AudioListener.volume = Mathf.Clamp01(g.Settings.Master); if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            var phase = g.Phase; bool paused = g.Paused;
            if (paused) duckHold = Mathf.Max(duckHold, .05f); else duckHold -= dt;
            float dGoal = paused ? .45f : duckHold > 0 ? duckTo : 1; if (duckHold <= 0 && !paused) duckTo = 1; duck = Mathf.MoveTowards(duck, dGoal, dt * (dGoal < duck ? 6 : duckRel));
            hushT -= dt; hush = Mathf.MoveTowards(hush, hushT > 0 ? .4f : 1, dt * (hushT > 0 ? 3 : .8f));
            Machines(phase, paused, dt); Places(phase, dt); Score(phase, d, dt);
            float sum = 0; foreach (var v in voices) if (v.S.isPlaying && now >= v.Start) sum += v.Vol * Mathf.Clamp01((v.End - now) / Mathf.Max(.1f, v.End - v.Start)); foreach (var l in loops) sum += l.Vol * .4f;
            float room = sum > 1.7f ? 1.7f / sum : 1; crowd = Mathf.MoveTowards(crowd, room, dt * (room < crowd ? 9 : .8f)); float fx = Gain(Bus.Fx) * .9f * crowd;
            foreach (var l in loops) l.Tick(dt, fx); foreach (var v in voices) if (v.S.isPlaying) v.S.volume = Mathf.Clamp01(v.Vol * (v.Bus == Bus.Fx ? fx : Gain(v.Bus)));
        }

        void Machines(Phase phase, bool paused, float dt)
        {
            foreach (var l in loops) l.Target = 0; var s = g.Site; if (s == null || paused || phase != Phase.Shift && phase != Phase.Title && phase != Phase.Finale) { haveBall = false; return; }
            float quiet = phase == Phase.Title ? .45f : 1; var c = s.Crane;
            // ball
            s.BallPose(0, out float x, out float y, out _, out float r);
            if (haveBall && dt > 1e-4f) { float vx = (x - bx) / dt, vy = (y - by) / dt; if (vx * vx + vy * vy < 3600) { bvx = Mathf.Lerp(bvx, vx, 1 - Mathf.Exp(-dt * 18)); bvy = Mathf.Lerp(bvy, vy, 1 - Mathf.Exp(-dt * 18)); } } else bvx = bvy = 0;
            bx = x; by = y; haveBall = true; speed = Mathf.Sqrt(bvx * bvx + bvy * bvy); Place(x, y, out float bp, out float ba); float big = Mathf.Clamp(r / .55f, .7f, 3f);
            whoosh.Target = Mathf.Pow(Mathf.InverseLerp(2.2f, 15, speed), 1.35f) * .75f * ba * quiet; whoosh.Pitch = (.62f + speed * .052f) / Mathf.Pow(big, .3f); whoosh.Pan = bp;
            if (speed < lastSpeed && rising && speed > 6.5f && phase == Phase.Shift) At("swoosh", x, y, Mathf.InverseLerp(5, 16, speed), (.8f + speed * .025f) / Mathf.Pow(big, .3f), .05f, 150);
            rising = speed > lastSpeed; lastSpeed = Mathf.Lerp(lastSpeed, speed, .6f);
            // chain
            float cl = s.ChainLength; if (dt > 1e-4f) chainRate = Mathf.Lerp(chainRate, (cl - lastChain) / dt, 1 - Mathf.Exp(-dt * 14)); lastChain = cl; float cr = Mathf.Abs(chainRate);
            if (s.Slipped && chainRate < -.4f) { reel.Target = .5f * quiet; reel.Pitch = Mathf.Clamp(.8f + cr * .05f, .8f, 1.6f); } else if (cr > .25f && cr < 40) { run.Target = Mathf.Clamp01(cr / 4) * .5f * quiet; run.Pitch = Mathf.Clamp(.7f + cr * .14f, .7f, 1.9f); }
            run.Pan = reel.Pan = bp; if (wasSlack && !s.ChainSlack && speed > 1.5f) At("chain_clink", x, y + cl * .4f, .7f, 1, .1f, 130); wasSlack = s.ChainSlack;
            clinkIn -= dt * (speed * .25f + .1f); if (clinkIn < 0) { clinkIn = R(1.2f, 3.4f); if (speed > 1) At("chain_clink", x, y + cl * .5f, R(.2f, .5f) * quiet, 1, .12f, 170); }
            // crane
            float tv = s.TipVx, ta = dt > 1e-4f ? Mathf.Abs(tv - lastTipV) / dt : 0; lastTipV = tv; tip = Mathf.Lerp(tip, Mathf.Abs(tv), 1 - Mathf.Exp(-dt * 9)); tipAcc = Mathf.Lerp(tipAcc, Mathf.Min(ta, 20), 1 - Mathf.Exp(-dt * 6)); float work = Mathf.Clamp01(tip / Mathf.Max(1, c != null ? c.TipSpeed : 5) * .7f + tipAcc * .035f + reel.Target * .6f);
            Place(s.TipX - 8, 1.5f, out float cp, out _); cp *= .6f; idle.Target = (.42f - .24f * work) * quiet; idle.Pitch = 1 + .16f * work; idle.Pan = cp; load.Target = Mathf.Pow(work, .8f) * .5f * quiet; load.Pitch = .74f + .36f * work; load.Pan = cp; tracks.Target = Mathf.InverseLerp(.35f, 4, tip) * .36f * quiet; tracks.Pitch = Mathf.Clamp(.62f + tip * .1f, .6f, 1.7f); tracks.Pan = cp;
            // rubble in motion
            fallMass = Mathf.Lerp(fallMass, Mathf.Max(0, s.FallingMass), 1 - Mathf.Exp(-dt * 8)); debS.Target = Mathf.InverseLerp(.05f, 1.2f, fallMass) * .5f * quiet; debM.Target = Mathf.InverseLerp(1.5f, 10, fallMass) * .6f * quiet; debL.Target = Mathf.InverseLerp(9, 60, fallMass) * .85f * quiet;
            // tools
            if (c != null && c.Ball == BallKind.Furnace) { furnace.Target = (.32f + .3f * Mathf.InverseLerp(0, 12, speed)) * ba * quiet; furnace.Pitch = .9f + speed * .015f; furnace.Pan = bp; }
            if (c != null && c.Ball == BallKind.Magnet) { magnet.Target = .3f * ba * quiet; magnet.Pitch = .97f + speed * .006f; magnet.Pan = bp; }
            var st = s.Sticks; if (st != null) for (int i = 0; i < st.Count; i++) if (st[i].Lit) { Place(st[i].X, st[i].Y, out float fp, out float fa); fuse.Target = .65f * fa; fuse.Pan = fp; fuse.Pitch = 1 + .25f * Mathf.Clamp01(1 - st[i].Fuse / 2.5f); break; }
            var pp = s.Pipes; if (pp != null) for (int i = 0; i < pp.Length; i++) if (pp[i].Burst) { Place(pp[i].X, pp[i].Y, out float jp, out float ja); jet.Target = Mathf.Max(jet.Target, .5f * ja * quiet); jet.Pan = jp; }
        }

        void Places(Phase phase, float dt)
        {
            string want = phase == Phase.Yard || phase == Phase.Move || phase == Phase.Dusk || phase == Phase.Finale || phase == Phase.Credits ? "yard" : TownAmb[Mathf.Clamp(g.Rules != null ? g.Rules.S.Town : 0, 0, 4)];
            if (want != ambName) { ambName = want; if (!amb.ContainsKey(want)) amb[want] = new Loop(root, "amb_" + want, Bus.Amb, 1f, 80) { Up = .35f, Down = .35f }; }
            float v = Gain(Bus.Amb) * (.55f + .45f * hush) * (.6f + .4f * duck); foreach (var kv in amb) { kv.Value.Target = kv.Key == ambName ? (phase == Phase.Finale || phase == Phase.Credits ? .5f : .9f) : 0; kv.Value.Tick(dt, v); }
        }

        void Score(Phase phase, double d, float dt)
        {
            string want; var r = g.Rules; int town = Mathf.Clamp(r != null ? r.S.Town : 0, 0, 4);
            switch (phase) { case Phase.Yard: case Phase.Move: want = "yard"; break; case Phase.Finale: want = "finale"; break; case Phase.Credits: want = "credits"; break; case Phase.Dusk: want = decks.Count > 0 ? decks[decks.Count - 1].Name : TownMusic[town]; break; default: want = TownMusic[town]; break; }
            Deck top = decks.Count > 0 ? decks[decks.Count - 1] : null;
            if (top == null || top.Name != want)
            {
                foreach (var o in decks) { o.FadeTo = 0; o.FadeRate = phase == Phase.Shift ? .8f : .5f; }
                top = null; foreach (var o in decks) if (o.Name == want) top = o;
                if (top != null) { decks.Remove(top); decks.Add(top); top.FadeTo = 1; } else { top = missing.Contains(want) ? null : Load(want); if (top != null) decks.Add(top); else if (!Later.Coming) missing.Add(want); }
            }
            if (top != null)
            {
                float p = g.ShiftTime, down = g.Site != null ? g.Site.Down : 0; warmth = Mathf.MoveTowards(warmth, 0, dt * .02f);
                top.Want[0] = 1;
                if (phase == Phase.Shift) { top.Want[1] = Mathf.Clamp01((p - .06f) / .1f + warmth * 1.5f); top.Want[2] = Mathf.Clamp01((p - .34f) / .12f + (warmth - .5f) * 2 + (down > .6f ? .7f : 0)); }
                else if (phase == Phase.Title) { top.Want[1] = .55f; top.Want[2] = 1; }
                else if (phase == Phase.Dusk) { top.Want[1] = 0; top.Want[2] = .55f; }
                else if (phase == Phase.Finale) { float k = r != null && r.FinaleTotal > 0 ? (float)r.S.FinalePieces / r.FinaleTotal : 1; top.Want[1] = Mathf.Clamp01(k * 4); top.Want[2] = Mathf.Clamp01((k - .2f) * 4); }
                else { top.Want[1] = r != null ? Mathf.Clamp01(.35f + r.S.Owned.Count * .06f) : 1; top.Want[2] = 1; }
            }
            float gain = Gain(Bus.Music) * duck * (.5f + .5f * hush);
            for (int i = decks.Count - 1; i >= 0; i--)
            {
                var k = decks[i]; k.Fade = Mathf.MoveTowards(k.Fade, k.FadeTo, dt * k.FadeRate); if (k.FadeTo <= 0 && k.Fade <= 0) { k.Stop(); decks.RemoveAt(i); foreach (var s in k.S) if (s != null) Destroy(s.gameObject); continue; }
                if (!k.Started) { bool ok = true; foreach (var c in k.Clips) { if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData(); if (c.loadState != AudioDataLoadState.Loaded) ok = c.loadState == AudioDataLoadState.Failed; } if (!ok) continue; k.Started = true; int there = 0; foreach (var c in k.Clips) if (c.loadState == AudioDataLoadState.Loaded) there++; Debug.Log($"SOUND music {k.Name}: {there} of {k.Stems} parts play"); k.Next = d + .15; for (int j = 0; j < 3; j++) k.Level[j] = k.Want[j]; }
                // the next time round is booked a second and a half ahead; the last bar rings on over the first one
                if (d > k.Next - 1.5) { if (d > k.Next + .05) k.Next = d + .15; if (!k.Once || k.Turn == 0) { for (int j = 0; j < k.Stems; j++) { var s = k.S[j, k.Turn & 1]; s.Stop(); s.clip = k.Clips[j]; s.PlayScheduled(k.Next); } k.Turn++; k.Next += k.Len; } }
                for (int j = 0; j < k.Stems; j++) { k.Level[j] = Mathf.MoveTowards(k.Level[j], k.Want[j], dt * .3f); float v = Mathf.Clamp01(k.Level[j] * k.Fade * gain * (k.Stems == 3 ? 1.35f - .175f * (k.Level[1] + k.Level[2]) : 1)); k.S[j, 0].volume = v; k.S[j, 1].volume = v; }
            }
        }
        Deck Load(string n)
        {
            var k = new Deck { Name = n }; var l = new List<AudioClip>(); foreach (var s in Stem) { var c = Later.Clip("mus_" + n + "_" + s); if (c != null) l.Add(c); }
            if (l.Count == 0) { var c = Later.Clip("mus_" + n); if (c != null) l.Add(c); }
            if (l.Count == 0) return null; k.Clips = l.ToArray(); k.Stems = l.Count; k.S = new AudioSource[l.Count, 2]; for (int i = 0; i < l.Count; i++) for (int j = 0; j < 2; j++) { k.S[i, j] = Source(root, "music"); k.S[i, j].priority = 0; }
            k.Len = lens.TryGetValue("mus_" + n, out float s2) ? s2 : l[0].length; return k;
        }
        void OnApplicationPause(bool p) { AudioListener.pause = p; if (!p) foreach (var k in decks) { foreach (var s in k.S) s.Stop(); k.Next = 0; } }

        // ---- the building ----
        static string MatName(Mat m) { switch (m) { case Mat.Plaster: return "plaster"; case Mat.Timber: case Mat.Prop: return "timber"; case Mat.Concrete: return "concrete"; case Mat.Steel: case Mat.Iron: return "steel"; case Mat.Glass: return "glass"; case Mat.Tile: return "tile"; case Mat.Stone: case Mat.Marble: return "stone"; default: return "brick"; } }
        static readonly string[] HitN = Names("hit_"), BreakN = Names("break_"); static string[] Names(string p) { var a = new string[(int)Mat.Count]; for (int i = 0; i < a.Length; i++) a[i] = p + MatName((Mat)i); return a; }
        static float Loud(float mag, float full) => Mathf.Pow(Mathf.Clamp01(Mathf.Abs(mag) / full), .45f);
        void OnSim(SimEvent e)
        {
            if (!live) return; bool shift = g.Phase == Phase.Shift || g.Phase == Phase.Finale; float q = shift ? 1 : .5f; int mi = Mathf.Min((int)e.Mat, (int)Mat.Count - 1); var crane = g.Site != null ? g.Site.Crane : null; float heft = crane != null ? Mathf.Clamp(Mathf.Pow(crane.BallMass / 1.2f, .12f), .9f, 1.4f) : 1;
            switch (e.Kind)
            {
                case Ev.Hit:
                {
                    float v = Loud(e.Mag, 9f * Mathf.Max(1, crane != null ? crane.BallMass * .6f : 1)); if (v < .16f) { At("tick_stress", e.X, e.Y, v * 2 * q, .8f, .15f, 170); break; }
                    At(HitN[mi], e.X, e.Y, (.25f + .75f * v) * q, (1.12f - .16f * v) / heft, .06f, 30); warmth = Mathf.Min(1, warmth + .08f * v);
                    if (crane != null && v > .35f) { if (crane.Ball == BallKind.Bell) { At("bell", e.X, e.Y, v * q, 1, .003f, 35); Say("the bell rings"); } else if (crane.Ball == BallKind.Piano) { if (v > .7f) At("piano_smash", e.X, e.Y, v * q, 1, .04f, 35); else At("piano_note", e.X, e.Y, v * q, 1, 0, 60); } else if (crane.Ball == BallKind.Magnet && (e.Mat == Mat.Steel || e.Mat == Mat.Iron)) At("magnet_clank", e.X, e.Y, v * q, 1, .06f, 50); }
                    if (v > .55f) { Duck(.75f, .15f, 1.2f); Pigeons(e.X, e.Y); }
                    break;
                }
                case Ev.Break: { float m = Mathf.Max(.01f, e.Mag); At(BreakN[mi], e.X, e.Y, Mathf.Clamp(.28f + .5f * Mathf.Pow(m, .4f), .2f, 1) * q, Mathf.Clamp(1.16f - .17f * Mathf.Log(1 + m * 3, 2), .68f, 1.25f), .08f, 110); break; }
                case Ev.Glass: At("break_glass", e.X, e.Y, Mathf.Clamp(.45f + e.Mag, .4f, 1) * q, 1.04f, .1f, 90); break;
                case Ev.Release:
                {
                    float m = e.Mag; if (m < .35f) { At("tick_stress", e.X, e.Y, .5f * q, .9f, .1f, 150); break; }
                    warmth = Mathf.Min(1, warmth + .06f * Mathf.Sqrt(m));
                    if (m > 26) { At("collapse_huge", e.X, e.Y, q, 1, .04f, 5, 0, true); Duck(.18f, 2.6f, .3f); Say("a great deal comes down"); } else if (m > 5) { At("collapse_medium", e.X, e.Y, (.65f + .35f * Mathf.InverseLerp(5, 26, m)) * q, 1.08f - .14f * Mathf.InverseLerp(5, 26, m), .05f, 15); Duck(.4f, 1.1f, .4f); Say("a wall comes down"); } else { At("collapse_small", e.X, e.Y, (.4f + .6f * Mathf.InverseLerp(.35f, 5, m)) * q, 1.2f - .25f * Mathf.InverseLerp(.35f, 5, m), .06f, 60); if (m > 2) Duck(.7f, .4f, .8f); }
                    if (m > 3) Pigeons(e.X, e.Y); break;
                }
                case Ev.Creak:
                {
                    float m = Mathf.Clamp01(e.Mag); bool wood = e.Mat == Mat.Timber || e.Mat == Mat.Prop || e.Mat == Mat.Plaster, steel = e.Mat == Mat.Steel || e.Mat == Mat.Iron; float v = (.35f + .65f * m) * q;
                    if (m < .45f) { At("tick_stress", e.X, e.Y, v * .8f, wood ? 1.1f : .85f, .18f, 140); if (!wood && !steel) break; }
                    if (m > .3f) At(wood ? "creak_timber" : steel ? "groan_steel" : "crack_concrete", e.X, e.Y, v, 1.08f - .16f * m, .08f, 25);
                    if (m > .65f && shift) { if (now > hushOk) { hushT = .8f; hushOk = now + 5; } Say(wood ? "a beam creaks" : steel ? "steel groans" : "something cracks"); }   // the world holds its breath
                    break;
                }
                case Ev.Thud: { float v = Loud(e.Mag, 60); if (v > .72f) { At("thud_heavy", e.X, e.Y, v * q, 1.12f - .2f * v, .06f, 40); Duck(.6f, .3f, .8f); } else if (v > .1f) At("thud", e.X, e.Y, v * 1.1f * q, 1.2f - .3f * v, .1f, 120); break; }
                case Ev.PropBroken: Prop(e, q); break;
                case Ev.PropFound: Sting("sting_found", 1, .1f); At("chain_clink", e.X, e.Y, .5f); Duck(.35f, 2.2f, .5f); Say("something worth keeping"); break;
                case Ev.KeepLost: At("prop_break", e.X, e.Y, 1, .85f, 0, 10); Sting("sting_lost", .9f, .35f); Duck(.25f, 2.4f, .4f); Say("that was the thing to keep"); break;
                case Ev.Boom: At("dynamite", e.X, e.Y, 1, Mathf.Clamp(1.12f - e.Mag * .04f, .8f, 1.1f), .06f, 0, 0, true); Duck(.12f, 1.6f, .35f); Say("dynamite"); Pigeons(e.X, e.Y); break;
                case Ev.Thump: At("thumper", e.X, e.Y, 1, 1, .04f, 10, 0, true); Duck(.5f, .5f, .8f); break;
                case Ev.Spark: At("spark", e.X, e.Y, Mathf.Clamp(.3f + .5f * Loud(e.Mag, 20), .3f, .9f) * q, 1, .15f, 150); break;
                case Ev.ChainTaut: { float v = Loud(e.Mag, 12); if (v > .25f) At("chain_taut", e.X, e.Y, v * q, 1.08f - .12f * v, .06f, 80); break; }
                case Ev.Slip: At("slip", e.X, e.Y, 1, 1, .05f, 20); break;
                case Ev.Catch: At("catch", e.X, e.Y, .95f, 1, .05f, 20); break;
                case Ev.PipeBurst: At("pipe_burst", e.X, e.Y, 1, 1, .06f, 30); Say("water main"); break;
                case Ev.RoomGone: At("break_plaster", e.X, e.Y, .75f * q, .82f, .08f, 100); break;
                case Ev.Down: if (shift) { Duck(.3f, 1.8f, .4f); Sting("sting_fall", 1, 1.1f); lastSting = now; } break;
                case Ev.Honk: At("honk", e.X, e.Y, 1, 1, .04f, 20); if (rnd.Next(2) == 0) At("wings", e.X, e.Y, .8f, 1, .08f, 90, .12f); Say("Barbara has a view"); break;
                case Ev.Fuse: At("paper", e.X, e.Y, .6f, 1.4f); Say("fuse lit"); break;
                case Ev.Bell: At("bell", e.X, e.Y, Mathf.Clamp(Loud(e.Mag, 10), .4f, 1) * q, 1, .003f, 30); break;
            }
        }
        void Prop(SimEvent e, float q)
        {
            string n = e.Prop >= 0 && e.Prop < Props.All.Length ? Props.All[e.Prop].Name : "";
            switch (n)
            {
                case "piano": At("piano_smash", e.X, e.Y, q, 1, .03f, 15, 0, true); break;
                case "bell_brass": At("bell", e.X, e.Y, .8f * q, 1.5f, 0, 25); break;
                case "grandfather_clock": case "memorial_clock": At("prop_break", e.X, e.Y, q); At("bell", e.X, e.Y, .4f * q, 1.9f, .02f, 50, .15f); break;
                case "toilet": case "sink": case "bathtub": case "shelf_pots": case "teapot": case "gnome": case "flower_bed": At("break_tile", e.X, e.Y, .8f * q, .9f, .08f, 60); break;
                case "telly": case "chandelier": case "arcade": case "jukebox": case "neon_sign": case "vending": case "phone_box": case "bus_shelter": At("break_glass", e.X, e.Y, .9f * q, 1.05f, .08f, 60); At("prop_break", e.X, e.Y, .6f * q); break;
                case "cooker": case "boiler": case "filing_cabinet": case "safe": case "server": case "turbine": case "lawnmower": case "barrel": case "time_clock": case "diving_helmet": case "birdcage": At("break_steel", e.X, e.Y, .8f * q, .95f, .1f, 60); break;
                default: At("prop_break", e.X, e.Y, .8f * q, 1, .1f, 80); break;
            }
        }
        void Pigeons(float x, float y) { if (scared || g.Phase != Phase.Shift) return; scared = true; At("pigeons", x, y + 4, .8f, 1, .05f, 60, .18f); }

        // ---- the business ----
        static readonly float[] Penta = { 1, 1.1225f, 1.2599f, 1.4983f, 1.6818f, 2f, 2.2449f }; int run5; float lastEarn, lastSting = -99;
        void OnEarned(double money, Vector2 p, float size) { run5 = now - lastEarn < 1.1f ? Mathf.Min(run5 + 1, Penta.Length - 1) : 0; lastEarn = now; At("coin", p.x, p.y, .4f + .5f * Mathf.Clamp01(size), Penta[run5] * .84f, .004f, 90, .05f); if (size > .5f) At("rubble_tick", p.x, p.y, .6f, .9f, .05f, 120, .1f); }
        void OnBought(UpgradeDef u) { Play("purchase", 1, u != null && u.ChangesVerb ? .92f : 1.02f, 0, .02f, Bus.Fx, 5); Play("coin", .7f, .84f, .42f, 0, Bus.Fx, 40, 0, true); if (u == null) return; string id = u.Id ?? ""; if (id.IndexOf("goose", StringComparison.OrdinalIgnoreCase) >= 0) Play("honk", 1, 1, .7f, .03f, Bus.Fx, 10); else if (id.IndexOf("bell", StringComparison.OrdinalIgnoreCase) >= 0) Play("bell", .7f, 1, .6f, 0, Bus.Fx, 10); else if (id.IndexOf("piano", StringComparison.OrdinalIgnoreCase) >= 0) Play("piano_note", 1, 1, .6f, 0, Bus.Fx, 10); }
        void OnToast(string t) { Play("radio_click", .8f, 1, 0, .04f, Bus.Fx, 60); }
        void OnCard(StoryCard c) { if (c == null) return; string f = c.From ?? ""; if (f.IndexOf("Maureen", StringComparison.OrdinalIgnoreCase) >= 0 || f.IndexOf("Kev", StringComparison.OrdinalIgnoreCase) >= 0) Play("radio_blip", 1, 1, .08f, .06f, Bus.Fx, 20); else Play("paper", 1, 1, 0, .06f, Bus.Fx, 20); }
        void OnFall(float tonnes)
        {   // a sting only for a fall that was big for this building, and not twice in a row
            float whole = g.Site != null ? Mathf.Max(4, g.Site.TotalMass) : 40; if (g.Phase != Phase.Shift || now - lastSting < 14) return;
            if (tonnes > whole * .28f && tonnes > 3) { lastSting = now; Duck(.3f, 1.6f, .4f); Sting("sting_fall", .9f, .35f); }
        }
        void OnPhase(Phase p)
        {
            scared = false; warmth = 0; haveBall = false; duckHold = 0; duckTo = 1;
            switch (p)
            {
                case Phase.Shift: Play("engine_start", .8f, 1, 0, .03f, Bus.Fx, 10); break;
                case Phase.Dusk: { var t = g.LastTally; Play("whistle", .7f, KeyPitch, 0, 0, Bus.Fx, 10); if (t != null && t.JobDone) { Sting(t.OnTimeDone ? "sting_ontime" : "sting_late", 1, 1.7f); Duck(.12f, 6.2f, .3f); } break; }
                case Phase.Yard: Play("kettle", .5f, 1, 2.5f, .02f, Bus.Amb, 90); if (g.Rules != null && g.Rules.S.Owned.Exists(u => u.IndexOf("goose", StringComparison.OrdinalIgnoreCase) >= 0)) Play("honk", .35f, 1, 5f, .04f, Bus.Amb, 90); break;
                case Phase.Move: Play("sting_move", 1, 1, .1f, 0, Bus.Music, 0, 0, true); Duck(.1f, 5f, .3f); break;
            }
        }
        void Note(float k) { var f = Fam("piano_note"); if (f.Clips.Length == 0) return; f.Last = -1; int i = Mathf.Clamp(Mathf.RoundToInt(k * (f.Clips.Length - 1)), 0, f.Clips.Length - 1); var v = Play("piano_note", .5f, 1, .05f, 0, Bus.Music, 40, 0, true); if (v != null) { v.S.Stop(); v.S.clip = f.Clips[i]; v.S.Play(); } }
        float sayAt; void Say(string t) { if (Caption == null || !g.Settings.Captions || now < sayAt) return; sayAt = now + 2.2f; Caption(t); }
    }
}
