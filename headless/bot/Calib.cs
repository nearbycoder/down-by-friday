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

    public static Sample Run(string id, CraneSpec c, string kit, float skill, float seconds, int days, int seed = 5, float bond = 1, float safety = 0)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew(); var bp = Blueprints.Build(id, 1); bp.BondScale *= bond; if (safety > 0) bp.SafetyFactor = safety; var s = new Site(bp, c, seed); var h = new Hand(skill, seed);
        var r = new Sample { Job = id, Kit = kit, Skill = skill, Total = s.TotalMass, Width = bp.Width, Height = bp.Height, Blocks = s.BlockCount, Power = c.BallMass };
        float t = 0;
        for (int d = 0; d < days; d++)
        {
            int n = (int)(seconds * 60), end = -1;
            for (int i = 0; i < n && sw.Elapsed.TotalSeconds < 5; i++) { var inp = h.Next(s, bp, t); inp.Idle = false; s.Step(inp); t += 1 / 60f; r.Biggest = Math.Max(r.Biggest, s.FallingMass); s.ClearEvents(); if (s.IsDown && end < 0) { end = i; break; } }
            r.Down.Add(s.IsDown ? d + Math.Max(0.02f, end / (float)n) + 10 : s.Down);
            if (s.IsDown || sw.Elapsed.TotalSeconds > 5) break; s.ClearRubble();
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

    /// Does it stand if nobody touches it? And what does the first blow do?
    public static void Stand(string[] a)
    {
        var g = new GameRules(); foreach (var id in a[1].Split(','))
        {
            var bp = Blueprints.Build(id, 1); var c = Kit(g.Jobs.First(j => j.Id == id).Town, false, out _); var s = new Site(bp, c, 3); for (int i = 0; i < 1200; i++) { s.Step(new CraneInput()); s.ClearEvents(); }
            Console.Write($"{id,-11} untouched 20 s: {s.Down:0.000}   blow by blow:"); var h = new Hand(.95f, 3); float t = 0; float hit = 0; float lastDown = 0;
            for (int i = 0; i < 1500 && !s.IsDown; i++) { s.Step(h.Next(s, bp, t)); t += 1 / 60f; foreach (var e in s.Events) { if (e.Kind == Ev.Hit) { hit = Math.Max(hit, e.Mag); s.BallPose(0, out var x, out var y, out _, out _); if (s.Down > lastDown + .01f || lastDown == 0) { Console.Write($" [{t:0.0}s {e.Mat} mag {e.Mag:0.0} y {y:0.0} down {s.Down:0.00}]"); lastDown = Math.Max(.001f, s.Down); } } } s.ClearEvents(); }
            Console.WriteLine($" end {t:0.0}s down {s.Down:0.00}");
        }
    }

    /// How many shifts each building takes as the blows get softer.
    public static void Sweep(string[] a)
    {
        // each setting is damage/bond/safety
        var ids = a[1].Split(','); var sets = a[2].Split(',').Select(x => x.Split('/').Select(y => float.Parse(y, CultureInfo.InvariantCulture)).ToArray()).ToArray(); int seeds = 2; var g = new GameRules();
        var work = new List<(string id, float[] ds, float sk, int seed)>(); foreach (var id in ids) foreach (var d in sets) for (int q = 0; q < seeds; q++) work.Add((id, d, q == 0 ? .95f : .7f, q));
        var res = new float[work.Count]; var txt = new string[work.Count];
        Parallel.For(0, work.Count, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i => { var w = work[i]; var c = Kit(g.Jobs.First(j => j.Id == w.id).Town, false, out var n); c.DamageScale *= w.ds[0]; var r = Run(w.id, c, n, w.sk, 70, 5, 11 + w.seed, w.ds[1], w.ds[2]); var l = r.Down[^1]; txt[i] = l >= 10 ? (l - 10).ToString("0.00") : "x" + l.ToString("0.00") + "@" + r.Down.Count; Console.WriteLine($"{w.id,-11} {string.Join("/", w.ds),-12} skill {w.sk:0.00} {txt[i],9}  days {string.Join(" ", r.Down.Select(x => x >= 10 ? "DOWN" : x.ToString("0.00")))}  {r.Ms:0} ms of {r.Blocks}"); });
        
    }

    /// Shifts a perfect hand with a machine of power 1 would need: the number the quick model runs on.
    static double WorkFrom(Sample r, GameRules g)
    {
        if (r.Down.Count == 0) return 1; double l = r.Down[^1], days = l >= 10 ? Math.Max(.05, l - 10) : r.Down.Count * .86 / Math.Max(.03, l);
        for (int i = 0; i < r.Down.Count; i++) if (r.Down[i] < 10 && r.Down[i] >= GameRules.NearEnough) { days = i + 1; break; }
        return Bot.Power(Kit(g.Jobs.First(j => j.Id == r.Job).Town, false, out _), 0) * (r.Skill > .8f ? 1 : .62) * days / .86;
    }

    public static void Go(string[] a)
    {
        var only = a.Length > 1 ? a[1].Split(',') : null; int days = a.Length > 2 ? int.Parse(a[2]) : 5; var work = new List<(string id, int town, bool late, float skill)>(); var g = new GameRules();
        foreach (var j in g.Jobs) if (only == null || only.Contains(j.Id)) foreach (var late in new[] { false }) foreach (var sk in new[] { .95f, .5f }) work.Add((j.Id, j.Town, late, sk));
        var res = new Sample[work.Count];
        Parallel.For(0, work.Count, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i => { var w = work[i]; try { var c = Kit(w.town, w.late, out var n); res[i] = Run(w.id, c, n, w.skill, 70, days); } catch (Exception e) { res[i] = new Sample { Job = w.id, Kit = "ERR " + e.GetType().Name + " " + e.Message.Split('\n')[0] + e.StackTrace.Split('\n')[0] }; } });
        var b = new StringBuilder("{ \"samples\": [\n");
        foreach (var r in res)
        {
            Console.WriteLine($"{r.Job,-11}{r.Kit,-9} skill {r.Skill:0.00} mass {r.Total,7:0} t  {r.Width,5:0.0} x {r.Height,5:0.0}  n {r.Blocks,5} fall {r.Biggest,6:0} keep {(r.Keep ? "y" : "n")} {r.Ms,6:0} ms | " + string.Join(" ", r.Down.Select(d => d >= 10 ? "DOWN@" + (d - 10).ToString("0.00") : d.ToString("0.00"))));
            b.Append(FormattableString.Invariant($"{{\"job\":\"{r.Job}\",\"kit\":\"{r.Kit}\",\"skill\":{r.Skill},\"tonnes\":{r.Total:0.0},\"width\":{r.Width:0.0},\"height\":{r.Height:0.0},\"ball\":{r.Power:0.0},\"keep\":{(r.Keep ? "true" : "false")},\"days\":[{string.Join(",", r.Down.Select(d => d.ToString("0.000", CultureInfo.InvariantCulture)))}]}}")).Append(r == res[^1] ? "\n" : ",\n");
        }
        if (only == null) File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "../../../headless/bot", "calibration.json"), b.Append("],\n\"work\": {").Append(string.Join(", ", res.GroupBy(r => r.Job).Select(x => FormattableString.Invariant($"\"{x.Key}\": {x.Average(r => WorkFrom(r, g)):0.000}")))).Append("} }\n").ToString());
    }
}
#endif
