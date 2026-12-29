#if WITH_SITE
// Plays the real simulation with a scripted hand and writes down how fast each building comes down. Feeds calibration.json.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using System.Threading; using System.Threading.Tasks;
using DBF.Sim; using DBF.Rules;
static class Calib
{
    public sealed class Sample { public string Job = "", Kit = ""; public float Skill, Total, Width, Height, Power; public List<float> Down = new List<float>(); public bool Keep; public double Ms; public float Biggest; public int Blocks; }

    /// A hand on the lever. skill 1 = pumps in time, picks the height; 0.4 = roughly in time, no plan.
    public sealed class Hand
    {
        readonly float skill; readonly Random rng; float side = -1, aimX, aimY, next, wob;
        public Hand(float skill, int seed) { this.skill = skill; rng = new Random(seed); }
        public CraneInput Next(Site s, Blueprint bp, float t)
        {
            s.BallPose(0, out float bx, out float by, out _, out float r);
            float tip = s.TipX, L = Math.Max(1, s.ChainLength), lean = bx - tip;
            if (t >= next)
            {
                next = t + 1.2f; wob = (float)(rng.NextDouble() - .5) * (1 - skill) * 3f;
                // nearest thing still standing, low first
                float best = 1e9f; aimX = bp.Width / 2; aimY = 1.6f; float low = 1.3f; var bl = s.Blocks;
                for (int i = 0; i < s.BlockCount; i++)
                {
                    if (bl[i].Body != 0 || bl[i].Prop >= 0 || (bl[i].Flags & (BlockFlags.Gone | BlockFlags.Baked | BlockFlags.Keep)) != 0) continue;
                    float d = Math.Abs(bl[i].Lx - tip) * .8f + Math.Abs(bl[i].Ly - low - 1) * .5f + (bl[i].Ly < .6f ? 4 : 0) + (bl[i].Mat == Mat.Glass ? 2 : 0);
                    if (d < best) { best = d; aimX = bl[i].Lx; aimY = bl[i].Ly; }
                }
                aimX += wob;
            }
            // stand off by a good swing and throw the tip across as the ball passes under
            float reach = Math.Min(L * .75f, 7f), v = lean;
            s.BallVelocity(0, out float vx, out _); float rel = vx - s.TipVx; float w = MathF.Sqrt(9.81f / L);
            float amp = MathF.Sqrt(lean * lean + rel * rel / (w * w));
            float home = aimX + (aimX > tip ? -1 : 1) * reach * .55f;
            float push = amp < reach * (0.55f + .6f * skill) ? -Math.Sign(lean + (1 - skill) * .5f * rel / w) * (1.6f + 2.2f * skill) : 0;
            if (amp < .4f) push = MathF.Sin(t * w) > 0 ? 2.5f : -2.5f;
            return new CraneInput { HasTarget = true, TargetX = Math.Clamp(home + push, bp.CraneMinX, bp.CraneMaxX), TargetY = Math.Max(r + .35f, Math.Min(aimY, bp.Height)) };
        }
    }

    public static Sample Run(string id, CraneSpec c, string kit, float skill, float seconds, int days, int seed = 5)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew(); var bp = Blueprints.Build(id, 1); var s = new Site(bp, c, seed); var h = new Hand(skill, seed);
        var r = new Sample { Job = id, Kit = kit, Skill = skill, Total = s.TotalMass, Width = bp.Width, Height = bp.Height, Blocks = s.BlockCount, Power = c.BallMass };
        float t = 0;
        for (int d = 0; d < days; d++)
        {
            int n = (int)(seconds * 60), end = -1;
            for (int i = 0; i < n && sw.Elapsed.TotalSeconds < 8; i++) { var inp = h.Next(s, bp, t); inp.Idle = false; s.Step(inp); t += 1 / 60f; r.Biggest = Math.Max(r.Biggest, s.FallingMass); s.ClearEvents(); if (s.IsDown && end < 0) { end = i; break; } }
            r.Down.Add(s.IsDown ? d + Math.Max(0.02f, end / (float)n) + 10 : s.Down);
            if (s.IsDown || sw.Elapsed.TotalSeconds > 6) break; s.ClearRubble();
        }
        r.Keep = s.KeepIntact; r.Ms = sw.Elapsed.TotalMilliseconds; return r;
    }

    /// The machine a player has on arriving in a town, and by the end of it.
    public static CraneSpec Kit(int town, bool late, out string name)
    {
        var g = new GameRules(new GameState { Town = town }); foreach (var u in g.Upgrades) { var i = UpgradeBook.Build().First(x => x.Def.Id == u.Id); if (i.Head <= town || u.Town < town && u.Excludes == "" && !u.Id.StartsWith("dyn")) g.S.Owned.Add(u.Id); if (late && u.Town <= town && !g.S.Owned.Contains(u.Id) && u.Excludes == "" && !u.Id.StartsWith("dyn")) g.S.Owned.Add(u.Id); }
        for (int m = 0; m < Math.Min(town, 5); m++) g.S.Melted.Add(new[] { Station.Engine, Station.Chain, Station.Sorting, Station.Boom, Station.Crew }[m]);
        name = "T" + town + (late ? "late" : "early"); return g.Crane();
    }

    /// How many shifts each building takes as the blows get softer.
    public static void Sweep(string[] a)
    {
        var ids = a[1].Split(','); var scales = a[2].Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); int seeds = 2; var g = new GameRules();
        var work = new List<(string id, float ds, float sk, int seed)>(); foreach (var id in ids) foreach (var d in scales) foreach (var sk in new[] { .95f, .5f }) for (int q = 0; q < seeds; q++) work.Add((id, d, sk, q));
        var res = new float[work.Count]; var txt = new string[work.Count];
        Parallel.For(0, work.Count, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i => { var w = work[i]; var c = Kit(g.Jobs.First(j => j.Id == w.id).Town, false, out var n); c.DamageScale *= w.ds; var r = Run(w.id, c, n, w.sk, 70, 5, 11 + w.seed); var l = r.Down[^1]; txt[i] = l >= 10 ? (l - 10).ToString("0.00") : "x" + l.ToString("0.00"); });
        int k = 0; foreach (var id in ids) foreach (var d in scales) { Console.Write($"{id,-11} x{d,-5}"); foreach (var sk in new[] { "careful", "sloppy" }) { Console.Write($" | {sk} "); for (int q = 0; q < seeds; q++) Console.Write($"{txt[k++],6}"); } Console.WriteLine(); }
    }

    public static void Go(string[] a)
    {
        var only = a.Length > 1 ? a[1].Split(',') : null; int days = a.Length > 2 ? int.Parse(a[2]) : 5; var work = new List<(string id, int town, bool late, float skill)>(); var g = new GameRules();
        foreach (var j in g.Jobs) if (only == null || only.Contains(j.Id)) foreach (var late in new[] { false, true }) foreach (var sk in new[] { .95f, .5f }) work.Add((j.Id, j.Town, late, sk));
        var res = new Sample[work.Count];
        Parallel.For(0, work.Count, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i => { var w = work[i]; try { var c = Kit(w.town, w.late, out var n); res[i] = Run(w.id, c, n, w.skill, 70, days); } catch (Exception e) { res[i] = new Sample { Job = w.id, Kit = "ERR " + e.GetType().Name + " " + e.Message.Split('\n')[0] + e.StackTrace.Split('\n')[0] }; } });
        var b = new StringBuilder("[\n");
        foreach (var r in res)
        {
            Console.WriteLine($"{r.Job,-11}{r.Kit,-9} skill {r.Skill:0.00} mass {r.Total,7:0} t  {r.Width,5:0.0} x {r.Height,5:0.0}  n {r.Blocks,5} fall {r.Biggest,6:0} keep {(r.Keep ? "y" : "n")} {r.Ms,6:0} ms | " + string.Join(" ", r.Down.Select(d => d >= 10 ? "DOWN@" + (d - 10).ToString("0.00") : d.ToString("0.00"))));
            b.Append(FormattableString.Invariant($"{{\"job\":\"{r.Job}\",\"kit\":\"{r.Kit}\",\"skill\":{r.Skill},\"tonnes\":{r.Total:0.0},\"width\":{r.Width:0.0},\"height\":{r.Height:0.0},\"ball\":{r.Power:0.0},\"keep\":{(r.Keep ? "true" : "false")},\"days\":[{string.Join(",", r.Down.Select(d => d.ToString("0.000", CultureInfo.InvariantCulture)))}]}}")).Append(r == res[^1] ? "\n" : ",\n");
        }
        if (only == null) File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "../../../..", "calibration.json"), b.Append("]\n").ToString());
    }
}
#endif
