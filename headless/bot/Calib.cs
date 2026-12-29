#if WITH_SITE
// Plays the real simulation with a scripted hand and writes down how fast each building comes down. Feeds calibration.json.
//   calibrate <part file> <ids|town:n|all> [arrive,mid,leave] [threads] [seeds]    one part, kept short on purpose
//   merge <part files...>                                                         all parts -> calibration.json, with the fit
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text; using System.Threading.Tasks;
using DBF.Sim; using DBF.Rules;
static class Calib
{
    sealed class Sample { public string Job = "", Kit = ""; public bool Reader; public int Seed; public float Shifts, Tonnes, Biggest; public double Power, Ms; public List<float> Down = new List<float>(); public bool Keep; public double[] Mats; public double First; }
    const int Days = 8; const float Seconds = 70; static readonly string[] Stages = { "arrive", "mid", "leave" };

    static Sample Run(string id, int town, int stage, bool reader, int seed)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew(); var bp = Blueprints.Build(id, 1); float[] lift = { 6, 12, 18, 0, 0, 0, 0, 0 };
        CraneSpec Crane(int d) { var c = Bot.Kit(town, stage); c.AutoSwing = false; if (id == "meridian") { c.TipHeight += lift[d]; c.ChainMax += lift[d]; } return c; }
        var s = new Site(bp, Crane(0), seed); var h = new Hand(reader, seed); var r = new Sample { Job = id, Kit = Stages[stage], Reader = reader, Seed = seed, Tonnes = s.TotalMass, Power = Bot.Power(Bot.Kit(town, stage), 0), Mats = new double[(int)Mat.Count], First = -1 };
        for (int i = 0; i < s.BlockCount; i++) if (s.Blocks[i].Mass > 0 && (s.Blocks[i].Flags & BlockFlags.Keep) == 0) r.Mats[(int)s.Blocks[i].Mat] += s.Blocks[i].Mass; double all = r.Mats.Sum(); for (int i = 0; i < r.Mats.Length; i++) r.Mats[i] /= all;
        for (int d = 0; d < Days; d++)
        {
            if (d > 0) { s.ClearRubble(); s.Crane = Crane(d); } int n = (int)(Seconds * 60), end = -1;
            for (int i = 0; i < n; i++) { s.Step(h.Next(s)); r.Biggest = Math.Max(r.Biggest, s.FallingMass / s.TotalMass); s.ClearEvents(); if (r.First < 0 && s.Down > .2f) r.First = d * Seconds + i / 60.0; if (s.IsDown) { end = i; break; } }
            r.Down.Add(s.Down); if (end >= 0) { r.Shifts = d + (end + 1) / (float)n; break; } if (s.Down >= GameRules.NearEnough) { r.Shifts = d + 1; break; }
        }
        if (r.Shifts <= 0) r.Shifts = Math.Min(16, Days * .86f / Math.Max(.05f, s.Down));
        r.Keep = s.KeepIntact; r.Ms = sw.Elapsed.TotalMilliseconds; return r;
    }

    /// overtime <swing factor> <levels> <seeds>: the endless jobs after the ending, with everything the yard sells
    public static void Overtime(string[] a)
    {
        float f = float.Parse(a[1], CultureInfo.InvariantCulture); int n = int.Parse(a[2]), k = int.Parse(a[3]); var res = new float[n, k * 2]; var tall = new float[n];
        Parallel.For(0, n * k * 2, new ParallelOptions { MaxDegreeOfParallelism = 12 }, q =>
        {
            int l = q / (k * 2), sd = q % (k * 2); var bp = Blueprints.Overtime(l + 1, 4 + l); bp.Swing *= f; tall[l] = bp.Height; var c = Bot.Kit(4, 2); c.AutoSwing = false; float need = bp.Height * .8f; if (c.TipHeight < need) { c.ChainMax += need - c.TipHeight; c.TipHeight = need; }
            var s = new Site(bp, c, 31 + sd); var h = new Hand(sd % 2 == 0, sd + 1); float r = 10; for (int d = 0; d < 9 && r > 9; d++) { if (d > 0) s.ClearRubble(); for (int i = 0; i < 75 * 60; i++) { s.Step(h.Next(s)); s.ClearEvents(); if (s.IsDown) { r = d + (i + 1) / 4500f; break; } } if (r > 9 && s.Down >= GameRules.NearEnough) r = d + 1; } res[l, sd] = r;
        });
        for (int l = 0; l < n; l++) Console.WriteLine($"overtime {l + 1,2} x{f:0.##} {tall[l],4:0} m | reader {string.Join(" ", Enumerable.Range(0, k).Select(q => res[l, q * 2].ToString("0.0")))} | careless {string.Join(" ", Enumerable.Range(0, k).Select(q => res[l, q * 2 + 1].ToString("0.0")))}");
    }

    /// Does it stand if nobody touches it?
    public static void Stand(string[] a)
    {
        var g = new GameRules(); foreach (var id in a[1].Split(',')) { var bp = Blueprints.Build(id, 1); var s = new Site(bp, Bot.Kit(g.Jobs.First(j => j.Id == id).Town, 0), 3); for (int i = 0; i < 1200; i++) { s.Step(new CraneInput()); s.ClearEvents(); } Console.WriteLine($"{id,-11} untouched 20 s: {s.Down:0.000}"); }
    }

    public static void Go(string[] a)
    {
        var g = new GameRules(); var ids = a[2] == "all" ? g.Jobs.Select(j => j.Id).ToArray() : a[2].StartsWith("town:") ? g.Jobs.Where(j => j.Town == int.Parse(a[2].Substring(5))).Select(j => j.Id).ToArray() : a[2].Split(',');
        var stages = (a.Length > 3 ? a[3] : "arrive,mid,leave").Split(','); int threads = a.Length > 4 ? int.Parse(a[4]) : 4, seeds = a.Length > 5 ? int.Parse(a[5]) : 2; var work = new List<(string id, int town, int st, bool r, int seed)>();
        foreach (var id in ids) foreach (var st in stages) foreach (var r in new[] { true, false }) for (int s = 1; s <= seeds; s++) work.Add((id, g.Jobs.First(j => j.Id == id).Town, Array.IndexOf(Stages, st), r, s));
        var o = new StringBuilder(); var w0 = System.Diagnostics.Stopwatch.StartNew();
        Parallel.ForEach(work, new ParallelOptions { MaxDegreeOfParallelism = threads }, w => { var r = Run(w.id, w.town, w.st, w.r, w.seed); string line = FormattableString.Invariant($"{{\"job\":\"{r.Job}\",\"kit\":\"{r.Kit}\",\"hand\":\"{(r.Reader ? "reader" : "careless")}\",\"seed\":{r.Seed},\"shifts\":{r.Shifts:0.00},\"power\":{r.Power:0.00},\"tonnes\":{r.Tonnes:0.0},\"biggest\":{r.Biggest:0.00},\"keep\":{(r.Keep ? "true" : "false")},\"first\":{r.First:0},\"days\":[{string.Join(",", r.Down.Select(d => d.ToString("0.00", CultureInfo.InvariantCulture)))}],\"mats\":[{string.Join(",", r.Mats.Select(d => d.ToString("0.000", CultureInfo.InvariantCulture)))}]}}"); lock (o) o.Append(line).Append('\n'); });
        File.WriteAllText(a[1], o.ToString()); Console.WriteLine($"{a[2]} {work.Count} runs in {w0.Elapsed.TotalSeconds:0} s -> {a[1]}");
    }

    /// The fit: shifts = work of the building / (power ^ beta x hand). Least squares on logarithms.
    public static void Merge(string[] a)
    {
        var rows = new List<System.Text.Json.JsonElement>(); foreach (var f in a.Skip(1)) foreach (var l in File.ReadAllLines(f)) if (l.Length > 2) rows.Add(System.Text.Json.JsonDocument.Parse(l).RootElement.Clone());
        var g = new GameRules(); double Sh(System.Text.Json.JsonElement e) => Math.Max(.05, e.GetProperty("shifts").GetDouble()); string J(System.Text.Json.JsonElement e) => e.GetProperty("job").GetString(); bool Rd(System.Text.Json.JsonElement e) => e.GetProperty("hand").GetString() == "reader"; double Pw(System.Text.Json.JsonElement e) => e.GetProperty("power").GetDouble();
        double beta = 0, num = 0, den = 0, skill = 0; int sn = 0;
        foreach (var x in rows.GroupBy(e => J(e) + Rd(e))) { double mp = x.Average(e => Math.Log(Pw(e))), ms = x.Average(e => Math.Log(Sh(e))); foreach (var e in x) { num -= (Math.Log(Pw(e)) - mp) * (Math.Log(Sh(e)) - ms); den += Math.Pow(Math.Log(Pw(e)) - mp, 2); } } beta = Math.Clamp(den > 0 ? num / den : 1, 0, 1.5);
        foreach (var x in rows.GroupBy(e => J(e) + e.GetProperty("kit").GetString())) { var c = x.Where(e => !Rd(e)).ToList(); var r = x.Where(Rd).ToList(); if (c.Count == 0 || r.Count == 0) continue; skill += c.Average(e => Math.Log(Sh(e))) - r.Average(e => Math.Log(Sh(e))); sn++; } skill = Math.Exp(-skill / Math.Max(1, sn));
        var b = new StringBuilder("{ \"beta\": ").Append(beta.ToString("0.000", CultureInfo.InvariantCulture)).Append(", \"careless\": ").Append(skill.ToString("0.000", CultureInfo.InvariantCulture)).Append(",\n\"work\": {"); bool first = true; double err = 0; int en = 0;
        foreach (var j in g.Jobs)
        {
            var x = rows.Where(e => J(e) == j.Id).ToList(); if (x.Count == 0) { Console.WriteLine("nothing on " + j.Id); continue; } double w = Math.Exp(x.Average(e => Math.Log(Sh(e)) + beta * Math.Log(Pw(e)) + (Rd(e) ? 0 : Math.Log(skill))));
            foreach (var e in x) { err += Math.Abs(Math.Log(Sh(e)) - Math.Log(w / Math.Pow(Pw(e), beta) / (Rd(e) ? 1 : skill))); en++; }
            string Col(string kit, bool r) { var q = x.Where(e => Rd(e) == r && e.GetProperty("kit").GetString() == kit).ToList(); return q.Count == 0 ? "  -" : q.Average(Sh).ToString("0.0", CultureInfo.InvariantCulture).PadLeft(4); }
            Console.WriteLine($"{j.Id,-11} want {Bot.Want[j.Town][j.Index],4:0.0} | reader {Col("arrive", true)} {Col("mid", true)} {Col("leave", true)} | careless {Col("arrive", false)} {Col("mid", false)} {Col("leave", false)} | kept {x.Count(e => e.GetProperty("keep").GetBoolean())}/{x.Count} | biggest {x.Average(e => e.GetProperty("biggest").GetDouble()):0.00} | {x[0].GetProperty("tonnes").GetDouble():0.0} t | work {w:0.00}");
            b.Append(first ? "" : ", ").Append(FormattableString.Invariant($"\"{j.Id}\": {w:0.000}")); first = false;
        }
        b.Append("},\n\"tonnes\": {").Append(string.Join(", ", g.Jobs.Where(j => rows.Any(e => J(e) == j.Id)).Select(j => FormattableString.Invariant($"\"{j.Id}\": {rows.First(e => J(e) == j.Id).GetProperty("tonnes").GetDouble():0.0}")))).Append("},\n\"mats\": {").Append(string.Join(",\n", g.Jobs.Where(j => rows.Any(e => J(e) == j.Id)).Select(j => $"\"{j.Id}\": {rows.First(e => J(e) == j.Id).GetProperty("mats").GetRawText()}"))).Append("},\n\"samples\": [\n").Append(string.Join(",\n", rows.OrderBy(e => { int k = 0; foreach (var j in g.Jobs) { if (j.Id == J(e)) break; k++; } return k; }).Select(e => { string t = e.GetRawText(); int m = t.IndexOf(",\"mats\""); return m < 0 ? t : t.Substring(0, m) + "}"; }))).Append("\n] }\n");
        Console.WriteLine($"beta {beta:0.00}, careless hand {skill:0.00}, mean error {err / Math.Max(1, en):0.00} (log)"); File.WriteAllText("headless/bot/calibration.json", b.ToString());
    }
}
#endif
