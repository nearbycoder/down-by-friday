// Checks the site simulation. simtests [filter] [--secs 90] [--threads 6]. Exit code 1 on any failure.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DBF.Headless;
using DBF.Sim;

static class Program
{
    static int failures; static readonly object gate = new object();
    static void Fail(StringBuilder sb, string what) { sb.Append("  FAIL " + what); Interlocked.Increment(ref failures); }

    public static CraneSpec Kit(Blueprint bp)
    {
        // about what a player owns by the time this building comes up
        float h = Math.Max(bp.Height, 2.5f), big = Math.Clamp((float)Math.Sqrt(bp.Blocks.Count / 60.0), 1f, 5f);
        var c = new CraneSpec { TipHeight = Math.Clamp(h * .75f + 4, 7.5f, 60), BallRadius = .5f + .13f * big, BallMass = 1.1f * big * big, Winch = bp.Blocks.Count > 120, WinchSpeed = 4 + big, TipSpeed = 5 + big * .6f, TipAccel = 9 + big };
        c.ChainMax = c.TipHeight - c.BallRadius - .9f; c.ChainMin = 2.5f; return c;
    }

    static ulong Hash(Site s)
    {
        ulong h = 14695981039346656037; void Add(float f) { h = (h ^ (uint)BitConverter.SingleToInt32Bits(f)) * 1099511628211; }
        for (int i = 0; i < s.BlockCount; i++) { s.WorldPose(i, out float x, out float y, out float a); Add(x); Add(y); Add(a); Add((float)s.Blocks[i].Flags); }
        Add(s.TipX); Add(s.DownMass); return h;
    }
    static string Sick(Site s)
    {
        for (int i = 0; i < s.BlockCount; i++)
        {
            ref var b = ref s.Blocks[i]; if ((b.Flags & BlockFlags.Gone) != 0) continue; s.WorldPose(i, out float x, out float y, out float a);
            if (!(Math.Abs(x) < 1000) || !(Math.Abs(y) < 1000) || float.IsNaN(a) || !(b.Mass > 0)) return $"block {i} at {x},{y},{a} mass {b.Mass}";
            if (y < -1.5f) return $"block {i} under the ground at {y}";
        }
        for (int k = 0; k < s.BallCount; k++) { s.BallPose(k, out float x, out float y, out float a, out _); if (!(Math.Abs(x) < 500) || !(Math.Abs(y) < 500) || float.IsNaN(a)) return $"ball {x},{y},{a}"; }
        return null;
    }

    static void One(string id, Func<Blueprint> make, int secs)
    {
        var sb = new StringBuilder(); Blueprint bp; try { bp = make(); } catch (Exception e) { lock (gate) { Console.WriteLine(id + "  FAIL blueprint " + e.GetType().Name + " " + e.Message); failures++; } return; }
        try
        {
            var sw = Stopwatch.StartNew(); var s = new Site(bp, Kit(bp), 7); double build = sw.Elapsed.TotalMilliseconds;
            sb.Append($"{id,-18} {bp.Width,5:0.0}x{bp.Height,-5:0.0} blocks {bp.Blocks.Count,4} bonds {s.BondCount,4} {s.TotalMass,6:0}t build {build,4:0}ms");
            if (s.Patched > 0) sb.Append($" loose-drawn {s.Patched}");
            // untouched
            float worstR = 0; for (int e = 0; e < s.BondCount; e++) worstR = Math.Max(worstR, s.Bonds[e].R);
            int broke = 0; sw.Restart(); for (int t = 0; t < 20 * 60; t++) { s.Step(new CraneInput()); foreach (var e in s.Events) if (e.Kind == Ev.Release || e.Kind == Ev.Break || e.Kind == Ev.PropBroken || e.Kind == Ev.KeepLost || e.Kind == Ev.PropFound) broke++; s.ClearEvents(); }
            double idle = sw.Elapsed.TotalMilliseconds / 1200;
            if (broke > 0 || s.Down > 0) Fail(sb, $"moves on its own ({broke} events, down {s.Down:0.00}, R {worstR:0.00})");
            // bot
            s = new Site(bp, Kit(bp), 7); var bot = new Bot(s); double total = 0, worst = 0; int steps = 0, downAt = -1, awake = 0; bool found = false; float big = 0; string sick = null; int heavy = 0;
            var times = new List<double>();
            for (int t = 0; t < secs * 60; t++)
            {
                sw.Restart(); s.Step(bot.Next()); double ms = sw.Elapsed.TotalMilliseconds; total += ms; steps++; times.Add(ms); if (ms > 8) heavy++;
                awake = Math.Max(awake, s.ActiveBodies);
                foreach (var e in s.Events) { if (e.Kind == Ev.PropFound) found = true; if (e.Kind == Ev.Release) big = Math.Max(big, e.Mag); if (float.IsNaN(e.X + e.Y + e.Mag)) sick = "event " + e.Kind; }
                s.ClearEvents(); if (t % 30 == 0) sick ??= Sick(s); if (sick != null) break;
                if (s.IsDown && downAt < 0) downAt = t; if (downAt >= 0 && t > downAt + 12 * 60) break;
            }
            times.Sort(); worst = times[(int)(times.Count * .995)];
            sb.Append($" | down {(downAt < 0 ? "never" : (downAt / 60).ToString() + "s"),5} ({s.Down:0.00}) biggest fall {big,5:0}t awake {awake,3} idle {idle:0.00} avg {total / steps:0.00} p99.5 {worst:0.0} max {times[^1]:0.0}ms");
            if (sick != null) Fail(sb, sick); if (downAt < 0 && s.Down <= 0) Fail(sb, "nothing came of it");   // most take days: tests/pace plays whole weeks
            bool has = bp.Blocks.Any(b => b.Prop >= 0 && Props.All[b.Prop].Keepsake); if (has && !found) sb.Append(" (keepsake not found yet)");
            float hang = 0; for (int i = 0; i < s.BlockCount; i++) if (s.Blocks[i].Body == Site.Stand && s.Blocks[i].Prop < 0 && (s.Blocks[i].Flags & BlockFlags.Keep) == 0) hang = Math.Max(hang, s.Blocks[i].Ly); if (downAt >= 0 && hang > 2) sb.Append($" still standing to {hang:0.0}m");
            // same inputs, same result; and a save in the middle
            ulong[] h = new ulong[2]; byte[] save = null; float downThen = 0; int standThen = 0;
            for (int r = 0; r < 2; r++)
            {
                var q = new Site(bp, Kit(bp), 3); var b2 = new Bot(q); for (int t = 0; t < 12 * 60; t++) { q.Step(b2.Next()); q.ClearEvents(); }
                h[r] = Hash(q); if (r == 1) { q.ClearRubble(); save = q.Save(); downThen = q.DownMass; standThen = Standing(q); }
            }
            if (h[0] != h[1]) Fail(sb, "not deterministic");
            var l = new Site(bp, Kit(bp), 3); l.Load(save);
            if (Math.Abs(l.DownMass - downThen) > .5f + downThen * .02f || Standing(l) != standThen) Fail(sb, $"save/load: down {l.DownMass:0.0} was {downThen:0.0}, standing {Standing(l)} was {standThen}");
            int moved = 0; for (int t = 0; t < 240; t++) { l.Step(new CraneInput()); foreach (var e in l.Events) if (e.Kind == Ev.Release) moved++; l.ClearEvents(); }
            if (moved > 3) sb.Append($" (settles {moved} after load)");
            sb.Append($" save {save.Length}b");
            // damaged saves
            var rnd = new Random(5); for (int k = 0; k < 6; k++) { var bad = (byte[])save.Clone(); if (bad.Length > 0) for (int z = 0; z < 5; z++) bad[rnd.Next(bad.Length)] ^= (byte)rnd.Next(1, 255); if (k == 4) bad = bad.Take(bad.Length / 2).ToArray(); if (k == 5) bad = new byte[] { 1, 2, 3 }; var g = new Site(bp, Kit(bp), 3); g.Load(bad); for (int t = 0; t < 10; t++) g.Step(new CraneInput()); if (Sick(g) != null) Fail(sb, "garbage save"); }
        }
        catch (Exception e) { Fail(sb, e.GetType().Name + " " + e.Message + " " + e.StackTrace?.Split('\n').FirstOrDefault()); }
        lock (gate) Console.WriteLine(sb.ToString());
    }
    static int Standing(Site s) { int n = 0; for (int i = 0; i < s.BlockCount; i++) if (s.Blocks[i].Body == Site.Stand) n++; return n; }

    static int Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "shot") return DBF.Shot.Program.Main(a.Skip(1).ToArray());
        string filter = a.Length > 0 && !a[0].StartsWith("--") ? a[0] : ""; int secs = 90, threads = 6;
        for (int i = 0; i < a.Length - 1; i++) { if (a[i] == "--secs") secs = int.Parse(a[i + 1]); if (a[i] == "--threads") threads = int.Parse(a[i + 1]); }
        var jobs = new List<(string, Func<Blueprint>)> { ("tower3", () => Handmade.Tower(3)), ("tower8", () => Handmade.Tower(8, 9)), ("stack", () => Handmade.Chimney()) };
        foreach (var id in Blueprints.Ids) { var q = id; jobs.Add((q, () => Blueprints.Build(q, 1))); }
        jobs = jobs.Where(j => j.Item1.Contains(filter)).ToList();
        var sw = Stopwatch.StartNew();
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = threads }, j => One(j.Item1, j.Item2, secs));
        if (filter == "" || filter == "tools") Tools.Run(ref failures);
        Console.WriteLine($"{jobs.Count} buildings, {failures} failures, {sw.Elapsed.TotalSeconds:0} s");
        return failures > 0 ? 1 : 0;
    }
}
