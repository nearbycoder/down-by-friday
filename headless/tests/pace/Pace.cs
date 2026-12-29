// How long does each building last? Two scripted hands play the real simulation with the crane the rules would give them by then.
//   pace [ids] [--shifts 12] [--seeds 2] [--threads 6] [--hands rc] [--kit week|arrive|late] [--v] [--set Hits=5,Spread=.7]
// week = the crane you arrive with plus what the takings of the week so far would have bought.
using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using System.Runtime.InteropServices; using System.Text; using System.Threading.Tasks;
using DBF.Rules; using DBF.Sim;

/// Somebody at the lever. The reader looks for the support that brings down most for the fewest swings and stays on it.
/// The careless one goes at whatever is there, late, and wanders off.
sealed class Hand
{
    readonly bool reader; readonly Random rng; int target = -1; float side = -1, until, wobX, wobY, aimX, aimY, pushK = 1; int t, thump, still, backUntil, stuck, shunned = -1; float backX;
    readonly float[] qx = new float[32], qv = new float[32]; readonly int lag; public int Picks;
    public Hand(bool reader, int seed) { this.reader = reader; rng = new Random(seed * 7919 + (reader ? 1 : 2)); lag = reader ? 6 : 13; }
    float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    static bool Stands(Site s, int i) => i >= 0 && s.Blocks[i].Body == Site.Stand && s.Blocks[i].Prop < 0 && (s.Blocks[i].Flags & BlockFlags.Keep) == 0;

    void Pick(Site s, float low, float high, float r)
    {
        var bp = s.Plan; var b = s.Blocks; Picks++; int n = Math.Min(s.BlockCount, bp.Blocks.Count); float now = t / 60f; target = -1;
        if (!reader)
        {
            // something that stands, not far off, no thought about what it holds up
            float best = -1; for (int k = 0; k < 60; k++) { int i = rng.Next(n); if (!Stands(s, i) || b[i].Ly + b[i].Hy < low - r * .7f || b[i].Ly - b[i].Hy > high + r) continue; float w = 1f / (3 + Math.Abs(b[i].Lx - s.TipX)) * R(.3f, 1); if (w > best) { best = w; target = i; } }
            side = R(0, 1) < .5f ? -1 : 1; if (target >= 0 && b[target].Lx < bp.Width * .3f) side = -1; else if (target >= 0 && b[target].Lx > bp.Width * .7f) side = 1; until = now + R(5, 12); wobX = R(-1f, 1f); wobY = R(-.8f, .8f); pushK = R(.55f, 1.05f); return;
        }
        float bs = 0, keepX = -100, keepTop = 0; for (int i = 0; i < n; i++) if ((b[i].Flags & BlockFlags.Keep) != 0 && s.KeepIntact) { keepX = b[i].Lx; keepTop = b[i].Ly + b[i].Hy + .3f; }
        for (int i = 0; i < n; i++)
        {
            if (!Stands(s, i) || i == shunned) continue; float y = b[i].Ly, hy = MathF.Abs(MathF.Sin(b[i].La)) * b[i].Hx + MathF.Abs(MathF.Cos(b[i].La)) * b[i].Hy, hx = MathF.Abs(MathF.Cos(b[i].La)) * b[i].Hx + MathF.Abs(MathF.Sin(b[i].La)) * b[i].Hy;
            if (y + hy < low - r * .75f || y - hy > high + r * .75f || y + hy < .65f) continue; float at = Math.Clamp(y, low, high); if (MathF.Abs(at - y) > hy + r * .6f) continue;
            float falls = s.Carries(i) + b[i].Mass; float need = s.SwingsLeft(i);
            for (int q = 0; q < 2; q++)
            {
                // a free run at it from this side
                float sd = q == 0 ? -1 : 1, run = 7; for (int j = 0; j < n; j++) { if (j == i || !Stands(s, j)) continue; if (MathF.Abs(b[j].Ly - at) > b[j].Hy + r * .8f) continue; float d = sd * (b[j].Lx - b[i].Lx) - b[j].Hx - hx; if (d > -.3f && d < run) run = Math.Max(0, d + .1f); }
                if (run < 2 * r) continue; run -= r; float speed = Math.Min(1, .3f + run / 4.5f), sc = falls / (need / (speed * speed) + .6f + .1f * MathF.Abs(b[i].Lx - s.TipX) / 2);
                if (keepX > -99 && at - r < keepTop && (keepX - b[i].Lx) * sd > 0 && MathF.Abs(keepX - b[i].Lx) < 6.5f + r) sc *= .3f;
                sc *= R(.75f, 1.25f); if (sc > bs) { bs = sc; target = i; side = sd; }
            }
        }
        until = now + 16; wobX = R(-.25f, .25f); wobY = R(-.2f, .2f); pushK = R(.85f, 1.05f);
    }

    public string Say(Site s) => target < 0 ? "no target" : $"aims at {s.Blocks[target].Mat} {s.Blocks[target].Lx:0.0},{s.Blocks[target].Ly:0.0} from {(side < 0 ? "left" : "right")} home {aimX:0.0},{aimY:0.0} swings left {s.SwingsLeft(target):0.0} carries {s.Carries(target):0.0}";
    public CraneInput Next(Site s)
    {
        t++; var bp = s.Plan; var c = s.Crane; s.BallPose(0, out float bx, out float by, out _, out float r); s.BallVelocity(0, out float vx, out _);
        float tip = s.TipX, L = Math.Max(1, s.ChainLength), w0 = MathF.Sqrt(9.81f / L); qx[t & 31] = bx - tip; qv[t & 31] = vx - s.TipVx; float lean = qx[(t - lag) & 31], rel = qv[(t - lag) & 31];
        float low = Math.Max(s.TipY - Math.Max(c.ChainMax, bp.LowSwing > 0 ? s.TipY - r - bp.LowSwing : 0), r), high = c.Winch ? s.TipY - c.ChainMin : low;
        if (!Stands(s, target) || t / 60f > until) { if (t % 12 == 0 || target < 0) Pick(s, low, high, r); }
        var inp = new CraneInput { HasTarget = true };
        if (target >= 0) { aimX = s.Blocks[target].Lx + side * (s.Blocks[target].Hx + r * .9f) + wobX; aimY = Math.Clamp(s.Blocks[target].Ly + wobY, low, high); } else { aimX = bp.Width / 2; aimY = low; }
        float reach = Math.Min(L * .85f, 7.5f), amp = MathF.Sqrt(lean * lean + rel * rel / (w0 * w0));
        float home = aimX + side * reach * .22f, push = amp < .5f ? (MathF.Sin(t / 60f * w0) > 0 ? 2.6f : -2.6f) : amp < reach * 1.05f ? -Math.Sign(lean + rel / w0 * .12f) * 3.0f : 0;
        // leaning on something: back off to the open side and start again, after the second time somewhere else
        if (MathF.Abs(vx) < .6f && (MathF.Abs(lean) > 1.0f || by > s.TipY - L + .4f)) still++; else if (still > 0) still--; if (still > (reader ? 40 : 80)) { still = 0; backUntil = t + 90; backX = bx + (bx > tip ? 1 : -1) * 3.2f; if (++stuck % 2 == 0) { shunned = target; target = -1; } }
        if (!reader && rng.Next(240) == 0) pushK = R(.3f, 1.05f);
        inp.TargetX = Math.Clamp(home + push * pushK, bp.CraneMinX, bp.CraneMaxX); inp.TargetY = aimY; if (t < backUntil) { inp.TargetX = Math.Clamp(backX, bp.CraneMinX, bp.CraneMaxX); inp.TargetY = Math.Max(high, by + 2.5f); }
        // tools, when there are any
        if (c.Dynamite > 0 && target >= 0 && s.DynamiteLeft > 0 && t % 240 == 100) { inp.PlaceDynamite = true; inp.DynX = s.Blocks[target].Lx; inp.DynY = s.Blocks[target].Ly; }
        if (c.Dynamite > 0 && t % 240 == 130) inp.LightFuse = true;
        if (c.Thumper && target >= 0 && t > thump && MathF.Abs(tip - s.Blocks[target].Lx) < 6) { thump = t + 200; inp.Thump = true; }
        if (c.Goose && target >= 0 && t % 900 == 450) { inp.SendGoose = true; inp.GooseX = s.Blocks[target].Lx; inp.GooseY = s.Blocks[target].Ly; }
        return inp;
    }
}

static class Pace
{
    [DllImport("libSystem")] static extern ulong clock_gettime_nsec_np(int id);
    static double Cpu() => OperatingSystem.IsMacOS() ? clock_gettime_nsec_np(16) / 1e6 : System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    public static readonly Dictionary<string, float> Want = new() { ["shed"] = .6f, ["greenhouse"] = .8f, ["privy"] = 1, ["garage"] = 1.5f, ["endhouse"] = 2.5f, ["cornershop"] = 3, ["twodown"] = 3, ["chapel"] = 4, ["row"] = 5, ["kiosk"] = 2, ["arcade"] = 3, ["boarding"] = 4, ["lido"] = 4, ["grand"] = 5, ["gatehouse"] = 3, ["chimney"] = 2.5f, ["bunker"] = 4, ["turbine"] = 4.5f, ["cooling"] = 5, ["carpark"] = 4, ["bank"] = 4.5f, ["office"] = 5, ["signhotel"] = 5, ["meridian"] = 6.5f, ["yard"] = 3 };

    /// What hangs on the crane after `spent` (0..1) of a town's shopping.
    public static CraneSpec Kit(int town, float spent, int today, out string what)
    {
        var g = new GameRules(new GameState { Town = town }); var info = UpgradeBook.Build(); foreach (var u in info) if (u.Head <= town || u.Def.Town < town && u.Def.Excludes == "" && !u.Def.Id.StartsWith("dyn")) g.S.Owned.Add(u.Def.Id);
        if (town > 1) g.S.Owned.Add("bar"); if (town > 2) g.S.Owned.Add("bell"); if (town > 3) g.S.Owned.Add("magnet");
        var shop = info.Where(u => u.Def.Town <= town && !g.S.Owned.Contains(u.Def.Id) && (u.Def.Excludes == "" || u.Def.Id is "bar" or "bell" or "magnet")).OrderBy(u => u.Units).ToList(); double all = shop.Sum(u => u.Units), sum = 0; var got = new List<string>();
        foreach (var u in shop) { sum += u.Units; if (sum > all * spent + 1e-6) break; g.S.Owned.Add(u.Def.Id); got.Add(u.Def.Id); }
        for (int m = 0; m < Math.Min(town, 5); m++) g.S.Melted.Add(new[] { Station.Engine, Station.Chain, Station.Sorting, Station.Boom, Station.Crew }[m]);
        if (town == 4) { g.S.Job = 4; } what = string.Join(" ", got); var c = g.Crane(); if (town == 4) c.TipHeight -= g.CraneLift; c.AutoSwing = false; return c;
    }

    sealed class Res { public string Id; public bool Reader; public float Shifts, Down, MaxGap, AvgGap, Far, BigFall; public int Falls, Big, Awake, HitsN, Good; public bool Keep, Done; public double MsMax, MsAvg, Ms999; public float E50, E90; public string By = "", Days = "", Kit = "", MaxAt = ""; public int Over8; }

    static int Log; static string Trace = ""; static float TraceAt;
    static Res Run(string id, bool reader, int seed, int shifts, string kit, Dictionary<string, float> set)
    {
        var g = new GameRules(); var job = g.Jobs.First(j => j.Id == id); int town = job.Town; float before = 0, all = 0; foreach (var j in g.Jobs) if (j.Town == town) { all += Want[j.Id]; if (j.Index < job.Index) before += Want[j.Id]; }
        var bp = Blueprints.Build(id, 1); foreach (var kv in set) { if (kv.Key == "Hx") { bp.Hits *= kv.Value; continue; } var f = typeof(Blueprint).GetField(kv.Key); f.SetValue(bp, kv.Value); }
        float At(int d) => kit == "arrive" ? 0 : kit == "late" ? 1 : Math.Min(1, (before + d * (reader ? 1 : .6f)) / Math.Max(.1f, all));
        var c = Kit(town, At(0), 1, out var what); float baseTip = c.TipHeight; var s = new Site(bp, c, seed); var h = new Hand(reader, seed); var r = new Res { Id = id, Reader = reader, Kit = what };
        var ms = new List<float>(); double sum = 0; float last = 0, lastLoose = 0, t = 0, fall = 0, quiet = 0, seen = 0; var es = new List<float>(); int loose = 0; float[] lift = { 0, 6, 12, 18, 0, 0 };
        for (int d = 0; d < shifts && !s.IsDown; d++)
        {
            if (d > 0) { s.ClearRubble(); s.ClearEvents(); s.Crane = Kit(town, At(d), 1, out what); } if (id == "meridian") { float up = d < 6 ? lift[Math.Min(d + 1, 5)] : 0; s.Crane.TipHeight += up; s.Crane.ChainMax += up; }
            last = s.DownMass; seen = s.DownMass;
            for (int i = 0; i < 70 * 60; i++)
            {
                var inp = h.Next(s); double a = Cpu(); s.Step(inp); double z = Cpu() - a; t += 1 / 60f; if (t > 3) { ms.Add((float)z); if (z > r.MsMax) { r.MsMax = z; r.MaxAt = $"{t:0}s aw{s.ActiveBodies}"; } if (z > 8) r.Over8++; } sum += z; r.Awake = Math.Max(r.Awake, s.ActiveBodies);
                if (Trace != "" && t >= TraceAt && t < TraceAt + .4f) { s.BallPose(0, out float qx, out float qy, out _, out _); s.BallVelocity(0, out float qvx, out float qvy); Console.WriteLine($"      {t:0.000} ball {qx:0.00},{qy:0.00} v {qvx:0.0},{qvy:0.0} tip {s.TipX:0.00} tv {s.TipVx:0.0} chain {s.ChainLength:0.00} dist {MathF.Sqrt((qx - s.TipX) * (qx - s.TipX) + (qy - s.TipY) * (qy - s.TipY)):0.00} slack {s.ChainSlack}"); }
                if (Log > 0) foreach (var e in s.Events) if ((e.Kind == Ev.Hit && e.Mag * e.Mag * .5f / s.Crane.BallMass > bp.Swing * .1f || e.Kind == Ev.Break && e.Mag > s.TotalMass * .002f || e.Kind == Ev.Release && e.Mag > s.TotalMass * .004f || e.Kind is Ev.Boom or Ev.Thump or Ev.Honk) && Log-- > 0) Console.WriteLine($"{t,6:0.00} {e.Kind,-8}{e.Mat,-9}{(e.Kind == Ev.Hit ? "units " + (e.Mag * e.Mag * .5f / s.Crane.BallMass / bp.Swing).ToString("0.00") + (e.Id >= 0 ? $" left {s.SwingsLeft(e.Id):0.0}" : "") : "mass " + e.Mag.ToString("0.00"))} at {e.X:0.0},{e.Y:0.0}  down {s.Down:0.000}");
                foreach (var e in s.Events) if (e.Kind == Ev.Hit && e.Mat != Mat.Prop) { float E = .5f * e.Mag * e.Mag / s.Crane.BallMass; r.HitsN++; if (E > bp.Swing * .3f) { es.Add(E); r.Good++; } } else if (e.Kind == Ev.KeepLost) { s.BallPose(0, out float kx, out float ky, out _, out float kr); r.By = $"keep lost {t:0}s " + (MathF.Abs(kx - e.X) < kr + 1.6f && MathF.Abs(ky - e.Y) < kr + 1.8f ? "by ball" : "by debris"); } else if (e.Kind == Ev.Release) r.BigFall = Math.Max(r.BigFall, e.Mag / s.TotalMass);
                s.ClearEvents();
                float dm = s.DownMass - last; last = s.DownMass; if (dm > s.TotalMass * .0012f) { r.MaxGap = Math.Max(r.MaxGap, t - lastLoose); lastLoose = t; loose++; }
                fall += dm; if (dm > s.TotalMass * .0005f) quiet = 0; else quiet += 1 / 60f; if (quiet > 1.2f) { if (fall > s.TotalMass * .03f) r.Falls++; if (fall > s.TotalMass * .15f) r.Big++; fall = 0; }
                if (s.IsDown) { r.Shifts = d + (i + 1) / 4200f; r.Done = true; break; }
                if (s.Down >= .78f && i == 70 * 60 - 1) { r.Shifts = d + 1; r.Done = true; }
            }
            r.Days += (s.IsDown ? "DOWN" : s.Down.ToString("0.00")) + " "; if (r.Done) break;
        }
        if (fall > s.TotalMass * .03f) r.Falls++; if (fall > s.TotalMass * .15f) r.Big++;
        r.MaxGap = Math.Max(r.MaxGap, t - lastLoose); if (!r.Done) r.Shifts = shifts / Math.Max(.05f, s.Down / .86f); r.Down = s.Down; r.Keep = s.KeepIntact; r.AvgGap = t / Math.Max(1, loose); r.MsAvg = sum / Math.Max(1, ms.Count); ms.Sort(); r.Ms999 = ms.Count > 0 ? ms[(int)(ms.Count * .999)] : 0; es.Sort(); if (es.Count > 0) { r.E50 = es[es.Count / 2]; r.E90 = es[(int)(es.Count * .9)]; }
        for (int i = bp.Blocks.Count; i < s.BlockCount; i++) if (s.Blocks[i].Body >= 0 && s.Blocks[i].Mass > .02f) { s.WorldPose(i, out float x, out _, out _); r.Far = Math.Max(r.Far, Math.Max(-x, x - bp.Width) / Math.Max(3, bp.Height)); }
        return r;
    }

    /// The thread pool does not grow on a busy machine, so these are our own threads.
    static void Many(int n, int threads, Action<int> f)
    {
        int at = -1; var ts = Enumerable.Range(0, Math.Min(n, threads)).Select(_ => new System.Threading.Thread(() => { for (int i; (i = System.Threading.Interlocked.Increment(ref at)) < n;) f(i); }, 16 << 20)).ToList(); foreach (var t in ts) t.Start(); foreach (var t in ts) t.Join();
    }

    static int Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "shot") return DBF.Shot.Program.Main(a.Skip(1).ToArray()); if (a.Length > 0 && a[0] == "probe") return Probe.Go(a);
        if (a.Length > 0 && a[0] == "sheet") return Sheet.Go(a, (id, d, pace) => { var g = new GameRules(); var job = g.Jobs.First(j => j.Id == id); float before = 0, all = 0; foreach (var j in g.Jobs) if (j.Town == job.Town) { all += Want[j.Id]; if (j.Index < job.Index) before += Want[j.Id]; } var c = Kit(job.Town, Math.Min(1, (before + d * pace) / Math.Max(.1f, all)), 1, out _); if (id == "meridian") { float up = d < 3 ? 6 * (d + 1) : 0; c.TipHeight += up; c.ChainMax += up; } return c; });
        string O(string k, string d) { int i = Array.IndexOf(a, "--" + k); return i < 0 ? d : i + 1 < a.Length && !a[i + 1].StartsWith("--") ? a[i + 1] : "1"; }
        var ids = a.Length > 0 && !a[0].StartsWith("--") && a[0] != "all" ? a[0].Split(',') : Blueprints.Ids; int shifts = int.Parse(O("shifts", "0")), seeds = int.Parse(O("seeds", "2")), threads = int.Parse(O("threads", "6")); string hands = O("hands", "rc"), kit = O("kit", "week"); bool v = O("v", "0") == "1";
        if (O("kits", "0") == "1") { for (int t = 0; t < 6; t++) foreach (var q in new[] { 0f, .5f, 1f }) { var c = Kit(t, q, 1, out var w); Console.WriteLine($"T{t} {q:0.0} ball {c.BallMass} r{c.BallRadius} x{1 + c.ExtraBalls} tip {c.TipHeight:0.0} chain {c.ChainMin:0.0}-{c.ChainMax:0.0} speed {c.TipSpeed}/{c.TipAccel} winch {c.Winch} spikes {c.Spikes} {c.Chain} {c.Ball} dyn {c.Dynamite} dmg {c.DamageScale:0.0} fly {c.Flywheel} saw {c.ChainCuts} | {w}"); } return 0; }
        var set = new Dictionary<string, float>(); if (O("set", "") != "") foreach (var kv in O("set", "").Split(',')) { var q = kv.Split('='); var sf = typeof(Site).GetField(q[0], System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public); if (sf != null) { sf.SetValue(null, float.Parse(q[1], CultureInfo.InvariantCulture)); continue; } set[q[0]] = float.Parse(q[1], CultureInfo.InvariantCulture); }
        Run("shed", true, 1, 1, "arrive", new());       // warm up the compiler
        if (O("fit", "0") != "0")
        {
            // find the hardness that makes the reader take as long as we want: pace ids --fit 5 [--seeds 2]
            int rounds = int.Parse(O("fit", "5")); Many(ids.Length, threads, k =>
            {
                string id = ids[k]; float want = Want[id], m = 1; var line = new StringBuilder(); float best = 1, bd = 9;
                for (int n = 0; n < rounds; n++)
                {
                    var st = new Dictionary<string, float>(set) { ["Hx"] = m }; float got = 0, care = 0; int keep = 0, falls = 0; float gap = 0; for (int q = 1; q <= seeds; q++) { var r = Run(id, true, q, (int)MathF.Ceiling(want * 1.8f), kit, st); got += r.Shifts / seeds; keep += r.Keep ? 1 : 0; falls += r.Falls; gap = Math.Max(gap, r.MaxGap); } { var r = Run(id, false, 1, (int)MathF.Ceiling(want * 2.4f), kit, st); care = r.Shifts; }
                    line.Append($" x{m:0.00}:{got:0.0}/{care:0.0}(k{keep} f{falls / (float)seeds:0} w{gap:0})"); float d = MathF.Abs(MathF.Log(got / want)); if (d < bd) { bd = d; best = m; } if (d < .15f) break; m *= Math.Clamp(MathF.Pow(want / got, .8f), .45f, 2.6f);
                }
                Console.WriteLine($"{id,-11} want {want:0.0} hits {Blueprints.Build(id, 1).Hits * best:0.0} (x{best:0.00}) {line}");
            }); return 0;
        }
        Log = int.Parse(O("log", "0")); Trace = O("trace", ""); if (Trace != "") TraceAt = float.Parse(Trace, CultureInfo.InvariantCulture); var work = new List<(string id, bool r, int seed)>(); foreach (var id in ids) foreach (var h in hands) for (int s = 0; s < seeds; s++) work.Add((id, h == 'r', s + 1)); var res = new Res[work.Count];
        Many(work.Count, threads, i => { try { res[i] = Run(work[i].id, work[i].r, work[i].seed, shifts > 0 ? shifts : (int)MathF.Ceiling(Want[work[i].id] * (work[i].r ? 1.6f : 2.4f)), kit, set); } catch (Exception e) { Console.WriteLine(work[i].id + " " + e); res[i] = new Res { Id = work[i].id, Reader = work[i].r, Shifts = -1 }; } if (v) { var r = res[i]; Console.WriteLine($"   {r.Id,-11}{(r.Reader ? "reader  " : "careless")} #{work[i].seed} {r.Shifts,5:0.0}  {r.Days} {r.By} | kit {r.Kit}"); } });
        Console.WriteLine($"{"",-11}{"",-9}{"want",5}{"shifts",7}  {"range",-10}{"falls",6}{"big",5}{"wait",6}{"avg",5}{"keep",6}{"awake",6} {"hits/70s",8}{"E50",6}{"E90",6}{"far",5}{"biggest",8}   ms avg/p99.9/max");
        foreach (var id in ids) foreach (var h in hands)
            {
                var q = res.Where(x => x.Id == id && x.Reader == (h == 'r')).ToList(); float m = q.Average(x => x.Shifts), w = Want[id] * (h == 'r' ? 1 : 1.7f); string flag = m < w * .7f ? " <<" : m > w * 1.4f ? " >>" : "";
                Console.WriteLine($"{(h == 'r' ? id : ""),-11}{(h == 'r' ? "reader" : "careless"),-9}{w,5:0.0}{m,7:0.0}  {q.Min(x => x.Shifts),4:0.0}-{q.Max(x => x.Shifts),-5:0.0}{q.Average(x => x.Falls),6:0.0}{q.Average(x => x.Big),5:0.0}{q.Max(x => x.MaxGap),6:0}{q.Average(x => x.AvgGap),5:0.0}{q.Count(x => x.Keep),4}/{q.Count}{q.Max(x => x.Awake),6} {q.Average(x => x.Good / Math.Max(.1f, x.Shifts)),8:0}{q.Average(x => x.E50),6:0}{q.Average(x => x.E90),6:0}{q.Max(x => x.Far),5:0.0}{q.Average(x => x.BigFall),8:0.00}   {q.Average(x => x.MsAvg):0.00}/{q.Max(x => x.Ms999):0.0}/{q.Max(x => x.MsMax):0.0} {q.OrderByDescending(x => x.MsMax).First().MaxAt} over8:{q.Sum(x => x.Over8)}{flag}");
            }
        return 0;
    }
}
