// Plays the whole game three times (careful, sloppy, idle) on a quick model of a shift, and fails loudly when the week stops being fun.
// The model: share of the building brought down in a shift = power of the machine x skill / work in the building. The work comes from calibration.json (the real simulation).
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq;
using DBF.Rules; using DBF.Sim;

sealed class FakeSite : ISite
{
    public float Total, Mass, Falling; public bool Kept = true; readonly Block[] none = new Block[24]; readonly List<SimEvent> ev = new List<SimEvent>();
    public FakeSite(float total) { Total = total; for (int i = 0; i < none.Length; i++) none[i].Prop = (short)(i % 12 == 0 ? i / 12 : -1); }
    public Block[] Blocks => none; public int BlockCount => none.Length; public Body[] Bodies => Array.Empty<Body>(); public int BodyCount => 0; public Room[] Rooms => Array.Empty<Room>(); public int RoomCount => 0; public Pipe[] Pipes => Array.Empty<Pipe>();
    public List<SimEvent> Events => ev; public void ClearEvents() { } public float TipX => 0; public float TipY => 8; public float TipVx => 0; public int BallCount => 1; public void BallPose(int i, out float x, out float y, out float a, out float r) { x = y = a = 0; r = 1; }
    public float ChainLength => 5; public bool ChainSlack => false; public bool Slipped => false; public float Rhythm => 0; public int DynamiteLeft => 0; public IReadOnlyList<DynStick> Sticks => Array.Empty<DynStick>(); public void GoosePose(out bool p, out float x, out float y, out bool c, out float f) { p = c = false; x = y = f = 0; }
    public float TotalMass => Total; public float DownMass => Mass; public float Down => Math.Min(1, Mass / Total); public bool IsDown => Down >= Tuning.DownGoal; public bool KeepIntact => Kept; public float FallingMass => Falling;
    public CraneSpec Crane { get; set; } public void Step(in CraneInput i) { } public void WorldPose(int b, out float x, out float y, out float a) { x = y = a = 0; } public float PileHeight(float x) => 0; public float[] ClearRubble() => new float[(int)Mat.Count]; public byte[] Save() => Array.Empty<byte>(); public void Load(byte[] d) { } public int ActiveBodies => 0;
}

static class Bot
{
    sealed class Player { public string Name; public double Skill, Keep, Think, Read; public string[] Halves; public Station[] Melts; public bool Greedy, Kev, Reader; public double AwayHoursPerTown; }
    static readonly Player[] players =
    {
        new Player { Name = "careful", Reader = true, Skill = 1.0, Keep = 0.92, Think = 26, Read = 6, Greedy = true, Halves = new[] { "bar", "bell", "magnet" }, Melts = new[] { Station.Engine, Station.Ball, Station.Chain, Station.Boom, Station.Crew } },
        new Player { Name = "sloppy", Skill = 0.62, Keep = 0.55, Think = 16, Read = 3, Greedy = false, Halves = new[] { "bungee", "piano", "furnace" }, Melts = new[] { Station.Ball, Station.Crew, Station.Boom, Station.Engine, Station.Sorting } },
        new Player { Name = "idle", Skill = 0.45, Keep = 0.45, Think = 12, Read = 2, Greedy = false, Kev = true, Halves = new[] { "bungee", "bell", "furnace" }, Melts = new[] { Station.Crew, Station.Sorting, Station.Ball, Station.Chain, Station.Boom }, AwayHoursPerTown = 9 },
    };
    static readonly List<string> fails = new List<string>();
    static void Fail(string s) { fails.Add(s); Console.WriteLine("  FAIL " + s); }

    /// How hard a machine works, 1 = the crane you start with. Fitted by eye to the calibration runs, kept simple on purpose.
    public static double Power(CraneSpec c, float height)
    {
        double p = Math.Pow(c.BallMass / 1.2, 0.55) * Math.Pow(c.TipSpeed / 5, 0.25) * c.DamageScale;
        p *= 1 + 0.35 * c.ExtraBalls; if (c.Spikes) p *= 1.2; if (c.Ball == BallKind.Bell) p *= 1.2; else if (c.Ball != BallKind.Iron) p *= 1.15; if (c.Winch) p *= 1.15; if (c.ChainCuts) p *= 1.12; if (c.CanSlip) p *= 1.05;
        if (c.Chain != ChainKind.Chain) p *= 1.06; p *= 1 + 0.2 * c.Flywheel; if (c.Thumper) p *= 1.12; p *= 1 + 0.05 * c.Dynamite; if (c.Spotter) p *= 1.05; p *= 1 + 0.03 * c.Sweepers;
        return p;
    }

    /// Trial numbers from tune, not yet written into Blueprints.
    public static readonly Dictionary<string, double> Hard = new Dictionary<string, double>();
    /// Targets: every building lasts exactly as long as we want it to. For prices, before the simulation is tuned.
    static bool Targets; static bool Real; static int seed0 = 3; static double beta = 1, careless = .62;
#if WITH_SITE
    /// One shift on the real simulation, exactly as Game.cs runs it: step, tick, events. Returns the seconds it took.
    static int Watch = -1; static float vmax; static int hitsSeen;
    /// what the ball does on one day:  watch <save> <seed> <day>
    static void Look(Site s, Hand h, int i)
    {
        s.BallPose(0, out float bx, out float by, out _, out float r); s.BallVelocity(0, out float vx, out float vy); vmax = Math.Max(vmax, MathF.Sqrt(vx * vx + vy * vy));
        if (i == 0) { var b = s.Blocks; for (int k = 0; k < Math.Min(s.BlockCount, s.Plan.Blocks.Count); k++) if (b[k].Body == Site.Stand && b[k].Prop < 0 && b[k].Hy * b[k].Hx > .04f && b[k].Damage > .3f) Console.WriteLine($"   worn {b[k].Mat} at {b[k].Lx:0.0},{b[k].Ly:0.0} damage {b[k].Damage:0.00} left {s.SwingsLeft(k):0.0} carries {s.Carries(k):0.0}"); }
        if (i % 180 == 0) { Console.WriteLine($" {i / 60,3}s down {s.Down:0.000} tip {s.TipX:0.0},{s.TipY:0.0} chain {s.ChainLength:0.0} ball {bx:0.0},{by:0.0} r {r:0.00} fastest {vmax:0.0} | {h.Say(s)}"); vmax = 0; }
    }
    public static void WatchDay(string[] a) { Real = true; Watch = int.Parse(a[3]); var tr = new Trial { From = File.ReadAllText(a[1]), One = true, Seed = int.Parse(a[2]) }; Play(players.First(x => Path.GetFileName(a[1]).StartsWith(x.Name)), true, new HashSet<string>(), tr); Console.WriteLine("shifts " + tr.Shifts); }
    static double RealShift(GameRules g, Site s, Hand h, Player p, Action<double> at)
    {
        s.ClearRubble(); s.ClearEvents(); int n = (int)(g.ShiftSeconds * 60), after = 0, i = 0; bool kev = p.Kev && s.Crane.AutoSwing;
        for (; i < n; i++)
        {
            var inp = kev ? new CraneInput { Idle = true } : h.Next(s); s.Step(inp); g.Tick(1 / 60f, s); foreach (var e in s.Events) Num(g.OnEvent(e, s), "earned"); s.ClearEvents(); if (i % 15 == 0) at(i / 60.0); if (Watch >= 0 && g.S.JobShifts == Watch) Look(s, h, i);
            if (s.IsDown && ++after > 150) break;
        }
        return i / 60.0 + (s.IsDown ? 0 : 3);
    }
#endif
    static string SaveDir = "";
    static Dictionary<string, double> work = new Dictionary<string, double>();
    static readonly Dictionary<string, double[]> mats = new Dictionary<string, double[]>();
    static double WorkOf(JobDef j) => work.TryGetValue(j.Blueprint, out var w) ? w : 2;

    public static int Main2(string[] args)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew(); bool quiet = args.Contains("-q"); Real = args.Contains("real"); Targets = args.Contains("targets"); string only = args.FirstOrDefault(x => players.Any(q => q.Name == x)); foreach (var x in args) if (x.StartsWith("hard=")) foreach (var l in File.ReadAllLines(x.Substring(5))) { var q = l.Split(' '); if (q.Length == 2) Hard[q[0]] = double.Parse(q[1], CultureInfo.InvariantCulture); }
        foreach (var x in args) if (x.StartsWith("seed=")) seed0 = int.Parse(x.Substring(5)); foreach (var x in args) if (x.StartsWith("saves=")) SaveDir = x.Substring(6); LoadWork(args.Contains("targets")); Checks();
        var bought = new HashSet<string>(); var keep = new Dictionary<string, double>();
        foreach (var p in players) { if (only != null && p.Name != only) continue; double m = Play(p, quiet, bought); keep[p.Name] = m; }
        double T(string k) => keep.TryGetValue(k, out var v) ? v : 200; if (T("sloppy") > 360) Fail($"sloppy player takes {T("sloppy"):0} minutes, wanted at most 360");
        if (T("careful") < 150 || T("careful") > 300) Fail($"careful player takes {T("careful"):0} minutes, wanted 150 to 300");
        foreach (var u in new GameRules().Upgrades) if (only == null && !bought.Contains(u.Id)) { if (u.Excludes != "") Fail("either/or half never bought: " + u.Id); else Console.WriteLine("  note: nobody bought " + u.Id); }
        Console.WriteLine(); foreach (var k in keep) Console.WriteLine($"{k.Key,-8} {k.Value,6:0} min  ({k.Value / 60:0.0} h)");
        Console.WriteLine(fails.Count == 0 ? $"ALL GOOD in {sw.Elapsed.TotalSeconds:0.0} s" : $"{fails.Count} FAILURES in {sw.Elapsed.TotalSeconds:0.0} s"); return fails.Count == 0 ? 0 : 1;
    }

#if WITH_SITE
    /// tune <file> [job ids]: walks through the game with the careful player and finds, job by job, how hard each building has to be to last as long as we want.
    /// fit <save dir> <seeds> <what:swing|hits|bite> <factors,..> <jobs,..>: every building from each player's own save; shifts of the careful, the sloppy and the idle one.
    public static void Fit(string[] a)
    {
        Real = true; int seeds = int.Parse(a[2]); var fs = a[4].Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray(); var ids = a[5].Split(','); int n = ids.Length * fs.Length * 3 * seeds; var res = new double[n];
        System.Threading.Tasks.Parallel.For(0, n, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 12 }, i =>
        {
            int sd = i % seeds, pl = i / seeds % 3, f = i / seeds / 3 % fs.Length, j = i / seeds / 3 / fs.Length; var tr = new Trial { From = File.ReadAllText(Path.Combine(a[1], players[pl].Name + "-" + ids[j] + ".txt")), One = true, Seed = sd + 1 };
            if (a[3] == "hits") tr.Hits = fs[f]; else if (a[3] == "bite") tr.Bite = fs[f]; else tr.Hard = fs[f]; Play(players[pl], true, new HashSet<string>(), tr); res[i] = tr.Shifts;
        });
        for (int j = 0; j < ids.Length; j++) { var jd = g0.Jobs.First(x => x.Id == ids[j]); double want = Want[jd.Town][jd.Index]; for (int f = 0; f < fs.Length; f++) { string l = $"{ids[j],-11} want {want:0.0} {a[3]} x{fs[f],-5:0.##}"; double sc = 0; for (int pl = 0; pl < 3; pl++) { var q = Enumerable.Range(0, seeds).Select(k => res[((j * fs.Length + f) * 3 + pl) * seeds + k]).ToArray(); double m = Math.Exp(q.Average(Math.Log)); double w = want * (pl == 0 ? 1 : pl == 1 ? 1.4 : 2), er = Math.Log(m / w); sc += pl == 0 ? Math.Abs(er) : .5 * Math.Max(0, Math.Abs(er) - .3); l += $" | {m,4:0.0} ({string.Join(" ", q.Select(x => x.ToString("0.0", CultureInfo.InvariantCulture)))})"; } Console.WriteLine($"{l} | score {sc:0.00}"); } }
    }
    public static void Tune(string[] a)
    {
        Real = true; var p = players[0]; string save = new GameRules(new GameState { Seed = seed0 }).Serialize(); var o = new System.Text.StringBuilder(); int seeds = 4; foreach (var x in a) if (x.StartsWith("seeds=")) seeds = int.Parse(x.Substring(6));
        var from = a.Length > 2 && a[2].StartsWith("from=") ? a[2].Substring(5) : ""; int start = 0; string dir = Path.GetDirectoryName(Path.GetFullPath(a[1])); int stop = a.Length > 3 && a[3].StartsWith("n=") ? int.Parse(a[3].Substring(2)) : 99;
        if (from != "") { save = File.ReadAllText(Path.Combine(dir, "save-" + from + ".txt")); foreach (var j in g0.Jobs) { if (j.Id == from) break; start++; } }
        for (int ji = start; ji < g0.Jobs.Count && ji < start + stop; ji++)
        {
            var j = g0.Jobs[ji]; File.WriteAllText(Path.Combine(dir, "save-" + j.Id + ".txt"), save); double want = Want[j.Town][j.Index]; var sw = System.Diagnostics.Stopwatch.StartNew(); double lo = .25, hi = 8, best = 1, bestErr = 99; string seen = "";
            for (int round = 0; round < 3; round++)
            {
                int k = 5; var ms = new double[k]; for (int i = 0; i < k; i++) ms[i] = lo * Math.Pow(hi / lo, i / (double)(k - 1)); var res = new double[k * seeds];
                System.Threading.Tasks.Parallel.For(0, k * seeds, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, i => { var tr = new Trial { From = save, One = true, Hard = ms[i / seeds], Seed = i % seeds + 1 }; Play(p, true, new HashSet<string>(), tr); res[i] = tr.Shifts; });
                var avg = Enumerable.Range(0, k).Select(i => res.Skip(i * seeds).Take(seeds).Average()).ToArray(); int at = 0; for (int i = 0; i < k; i++) { double err = Math.Abs(Math.Log(avg[i] / want)); if (err < bestErr) { bestErr = err; best = ms[i]; } if (avg[i] <= want) at = i; seen += $" {ms[i]:0.00}:{avg[i]:0.0}"; }
                lo = ms[at]; hi = ms[Math.Min(k - 1, at + 1)]; if (hi <= lo * 1.05 || bestErr < .06) break;
            }
            // go on from the most ordinary of a few weeks
            var tries = new Trial[6]; System.Threading.Tasks.Parallel.For(0, 6, i => { tries[i] = new Trial { From = save, One = true, Hard = best, Seed = 20 + i }; Play(p, true, new HashSet<string>(), tries[i]); }); var mid = tries.Where(x => x.Save != "").OrderBy(x => x.Shifts).ElementAt(tries.Length / 2); save = mid.Save;
            string line = $"{j.Id,-11} want {want:0.0} got {tries.Average(x => x.Shifts):0.0} ({tries.Min(x => x.Shifts):0.0}-{tries.Max(x => x.Shifts):0.0}) kept {tries.Count(x => x.Kept)}/6 hard {best:0.00} in {sw.Elapsed.TotalSeconds:0} s |{seen}"; Console.WriteLine(line); o.Append(FormattableString.Invariant($"{j.Id} {best:0.000}\n")); File.AppendAllText(a[1], FormattableString.Invariant($"{j.Id} {best:0.000}\n"));
        }
    }
#endif
#if WITH_SITE
    /// without <save> <job> [hard]: how long the building lasts when one tool is taken off the crane.
    public static void Without(string[] a)
    {
        var g = new GameRules(); g.Deserialize(File.ReadAllText(a[1])); double hard = a.Length > 3 ? double.Parse(a[3], CultureInfo.InvariantCulture) : 1;
        var cut = new (string, Action<CraneSpec>)[] { ("everything", c => { }), ("no extra ball", c => c.ExtraBalls = 0), ("no saw", c => c.ChainCuts = false), ("no thumper", c => c.Thumper = false), ("no goose", c => c.Goose = false), ("no spikes, no spread", c => { c.Spikes = false; c.CrackSpread = 0; }), ("no spread", c => c.CrackSpread = 0), ("iron ball", c => c.Ball = BallKind.Iron), ("plain chain", c => c.Chain = ChainKind.Chain), ("no dynamite", c => c.Dynamite = 0), ("no winch", c => c.Winch = false), ("no flywheel", c => c.Flywheel = 0), ("no slip", c => c.CanSlip = false), ("no sweepers", c => c.Sweepers = 0), ("damage 1", c => c.DamageScale = 1), ("arriving ball", c => { c.BallMass *= .4f; c.BallRadius *= .75f; }), ("bare ball", c => { c.ExtraBalls = 0; c.ChainCuts = c.Thumper = c.Goose = c.Spikes = false; c.CrackSpread = 0; c.Ball = BallKind.Iron; c.Chain = ChainKind.Chain; c.Dynamite = 0; }) };
        // the other way round: a bare ball and one tool
        void Bare(CraneSpec c) { c.ExtraBalls = 0; c.ChainCuts = c.Thumper = c.Goose = c.Spikes = false; c.CrackSpread = 0; c.Ball = BallKind.Iron; c.Chain = ChainKind.Chain; c.Dynamite = 0; }
        var full = g.Crane(); if (a.Contains("only")) cut = new (string, Action<CraneSpec>)[] { ("bare ball", Bare), ("+ extra balls", c => { Bare(c); c.ExtraBalls = full.ExtraBalls; }), ("+ saw", c => { Bare(c); c.ChainCuts = true; }), ("+ thumper", c => { Bare(c); c.Thumper = true; }), ("+ goose", c => { Bare(c); c.Goose = true; }), ("+ spikes", c => { Bare(c); c.Spikes = true; }), ("+ spread .4", c => { Bare(c); c.CrackSpread = .4f; }), ("+ spread 1", c => { Bare(c); c.CrackSpread = 1; }), ("+ bell", c => { Bare(c); c.Ball = BallKind.Bell; }), ("+ piano", c => { Bare(c); c.Ball = BallKind.Piano; }), ("+ furnace", c => { Bare(c); c.Ball = BallKind.Furnace; }), ("+ magnet", c => { Bare(c); c.Ball = BallKind.Magnet; }), ("+ bar", c => { Bare(c); c.Chain = ChainKind.Bar; }), ("+ bungee", c => { Bare(c); c.Chain = ChainKind.Bungee; }), ("+ two sticks", c => { Bare(c); c.Dynamite = 2; }), ("+ damage 1.5", c => { Bare(c); c.DamageScale *= 1.5f; }) };
        var o = new string[cut.Length]; System.Threading.Tasks.Parallel.For(0, cut.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, k => { double sum = 0; string l = ""; for (int q = 0; q < 3; q++) { var c = g.Crane(); c.AutoSwing = false; cut[k].Item2(c); var bp = Blueprints.Build(a[2], 3); bp.Swing *= (float)hard; var s = new Site(bp, c, 5 + q); var h = new Hand(true, 9 + q); int i = 0; for (; i < 4200 * 6 && !s.IsDown; i++) { s.Step(h.Next(s)); s.ClearEvents(); if (i % 4200 == 4199) { s.ClearRubble(); if (s.Down > .78f) break; } } sum += i / 4200.0; l += $" {i / 4200.0:0.00}"; } o[k] = $"  {cut[k].Item1,-22}{sum / 3:0.00}  ({l} )"; });
        Console.WriteLine(a[2] + " hard " + hard); foreach (var l in o) Console.WriteLine(l);
    }
#endif
    static void LoadWork(bool targets)
    {
        // calibration.json holds, per job: "work" = shifts a perfect hand needs with a machine of power 1
        if (!targets) foreach (var dir in new[] { AppContext.BaseDirectory, Path.Combine(AppContext.BaseDirectory, ".."), Path.Combine(AppContext.BaseDirectory, "../../.."), Path.Combine(AppContext.BaseDirectory, "../../../.."), Path.Combine(AppContext.BaseDirectory, "../../../headless/bot"), Directory.GetCurrentDirectory(), "headless/bot" })
        {
            var f = Path.Combine(dir, "calibration.json"); if (!File.Exists(f)) continue;
            using var d = System.Text.Json.JsonDocument.Parse(File.ReadAllText(f)); if (!d.RootElement.TryGetProperty("work", out var w)) continue;
            foreach (var x in w.EnumerateObject()) work[x.Name] = x.Value.GetDouble(); if (d.RootElement.TryGetProperty("beta", out var be)) { beta = be.GetDouble(); careless = d.RootElement.GetProperty("careless").GetDouble(); } if (d.RootElement.TryGetProperty("mats", out var ma)) foreach (var x in ma.EnumerateObject()) mats[x.Name] = x.Value.EnumerateArray().Select(q => q.GetDouble()).ToArray(); Console.WriteLine("work from " + Path.GetFileName(f)); return;
        }
        Console.WriteLine(targets ? "work from the design targets, not from the simulation" : "no calibration.json: using the design targets"); foreach (var j in new GameRules().Jobs) work[j.Blueprint] = Target(j);
    }
    /// What we want: how many shifts a careful player should need, times the power they should have by then.
    public static readonly double[][] Want = { new[] { .6, .8, 1, 1.5 }, new[] { 2.5, 3, 3, 4, 5 }, new double[] { 2, 3, 4, 4, 5 }, new[] { 3, 2.5, 4, 4.5, 5 }, new[] { 4, 4.5, 5, 5, 6.3 }, new[] { 3.0 } };
    public static double Target(JobDef j) { double k = g0.Towns[j.Town].Jobs.Length > 1 ? j.Index / (double)(g0.Towns[j.Town].Jobs.Length - 1) : 0; return Want[j.Town][j.Index] * Math.Pow(Power(Kit(j.Town, 0), 0), 1 - k) * Math.Pow(Power(Kit(j.Town, 2), 0), k) * Tuning.DownGoal; }
    static readonly GameRules g0 = new GameRules();
    /// The machine a player has on arriving in a town (0), half way through it (1) and on leaving (2).
    public static CraneSpec Kit(int town, int stage)
    {
        var g = new GameRules(new GameState { Town = town }); var infos = UpgradeBook.Build(); foreach (var u in g.Upgrades) { var i = infos.First(x => x.Def.Id == u.Id); bool other = u.Excludes != "" && string.CompareOrdinal(u.Id, u.Excludes) > 0; if (other || u.Id.StartsWith("dyn")) continue; double cheap = town > 4 ? 0 : infos.Where(x => x.Def.Town == town).OrderBy(x => x.Units).ElementAt(infos.Count(x => x.Def.Town == town) * 2 / 5).Units; if (i.Head <= town || u.Town < town && i.Head == 9 || stage == 2 && u.Town <= town || stage == 1 && u.Town == town && i.Units <= cheap) g.S.Owned.Add(u.Id); }
        for (int k = 0; k < 3; k++) foreach (var u in g.Upgrades) if (g.Has(u.Id) && u.Needs != "" && !g.Has(u.Needs)) g.S.Owned.Add(u.Needs);
        for (int m = 0; m < Math.Min(town, 5); m++) g.S.Melted.Add(new[] { Station.Engine, Station.Ball, Station.Chain, Station.Boom, Station.Crew }[m]);
        return g.Crane();
    }

    static void Num(double v, string what) { if (double.IsNaN(v) || double.IsInfinity(v) || v < 0) throw new Exception(what + " is " + v); }

    /// From = a save to start from, One = stop when this job is down, Hard = how much harder than drawn (for the tuner).
    sealed class Trial { public string From = "", Save = ""; public bool One; public double Hard = 1, Hits, Bite, Shifts; public int Seed; public double Seconds, Yard; public bool Done, Kept; }
    static double Play(Player p, bool quiet, HashSet<string> boughtEver, Trial trial = null)
    {
        void Say(string x) { if (trial == null) Console.WriteLine(x); } Say($"\n==== {p.Name} ===="); void Bad(string x) { if (trial == null) Fail(x); }
        var g = new GameRules(new GameState { Seed = seed0 }); if (trial != null && trial.From != "") g.Deserialize(trial.From); int done0 = g.S.JobsDone; var rng = new Random(7 + (trial?.Seed ?? 0)); double t = 0, lastNew = 0, worstGap = 0, firstUp = -1, townStart = 0; string worstAt = ""; int told = 0; double yard = 0; var dayIds = new Dictionary<string, int>(); int moves = 0, bought = 0, townBuys = 0; long clock = 1_700_000_000; g.Away(clock);
        void New(string what) { double gap = t - lastNew; if (gap > worstGap) { worstGap = gap; worstAt = what + " at " + (t / 60).ToString("0", CultureInfo.InvariantCulture) + " min in town " + g.S.Town; } lastNew = t; }
        void Cards(string moment) { for (int i = 0; i < 3; i++) { var c = g.NextStory(moment); if (c == null) break; t += p.Read; New("card"); told++; } }
        ISite site = null;
#if WITH_SITE
        Hand hand = null;
#endif
        int guard = 0, silent = 0, silentRun = 0, worstRun = 0, dayNotes = 0; var perTown = new List<string>(); double lastVerb = 0, worstVerb = 0; string verbAt = ""; int broke = 0, visits = 0; var shiftsPer = new Dictionary<string, int>();
        Cards("title");
        while (!g.FinaleReady && guard++ < 3000)
        {
            var job = g.CurrentJob; string twist = g.Twist; var spec = g.Crane(); Num(spec.BallMass + spec.ChainMin + spec.ChainMax + spec.TipHeight, "crane"); if (spec.ChainMax <= spec.ChainMin || spec.TipHeight - spec.ChainMax < spec.BallRadius * .8) Bad("crane geometry " + job.Id);
            FakeSite fake = null; if (site == null || g.S.JobDown <= 0)
            {
                if (SaveDir != "" && trial == null) File.WriteAllText(Path.Combine(SaveDir, p.Name + "-" + job.Id + ".txt"), g.Serialize());
                bool kept = rng.NextDouble() < p.Keep + (g.Active("mattress") ? .1 : 0);
#if WITH_SITE
                if (Real) { var bp = Blueprints.Build(job.Id, g.S.Seed); double hard = trial?.Hard ?? 1; if (Hard.TryGetValue(job.Id, out var hh)) hard *= hh; bp.Swing *= (float)hard; if (trial != null && trial.Hits > 0) bp.Hits *= (float)trial.Hits; if (trial != null && trial.Bite > 0) bp.Bite *= (float)trial.Bite; site = new Site(bp, spec, g.S.Seed * 31 + job.Index + (trial?.Seed ?? 0) * 101); hand = new Hand(p.Reader, g.S.Seed * 7 + g.S.JobsDone + (trial?.Seed ?? 0) * 13); } else
#endif
                site = new FakeSite(JobBook.More[job.Id].Tonnes) { Kept = kept };
            }
            fake = site as FakeSite; site.Crane = spec;
            g.BeginShift(); told = 0; if (g.DayNote != "") { t += 2; New("day note"); told++; dayNotes++; dayIds[g.Today.Id] = dayIds.TryGetValue(g.Today.Id, out var dn) ? dn + 1 : 1; } Cards("start"); if (g.S.Today == Day.Overtime) Cards("late");
            double had = g.S.Money, secs = 0, shiftLen = g.ShiftSeconds;
#if WITH_SITE
            if (Real) secs = RealShift(g, (Site)site, hand, p, x => { if (firstUp < 0 && trial == null && g.S.Money >= g.Upgrades.Where(g.CanSee).Min(u => g.PriceOf(u))) firstUp = t + x; }); else
#endif
            {
            double share = Targets ? Tuning.DownGoal / Want[job.Town][job.Index] * (p.Reader ? 1 : p.Kev ? .5 : .6) * g.ShiftSeconds / 75 : Math.Pow(Power(spec, 0), beta) * (p.Kev ? careless * .85 : p.Reader ? 1 : careless) * g.ShiftSeconds / 70 / WorkOf(job), luck = 0.75 + 0.5 * rng.NextDouble(); share *= luck;
            double need = Tuning.DownGoal - fake.Down;
            secs = share >= need ? Math.Max(12, g.ShiftSeconds * need / share) + 5 : g.ShiftSeconds + 3; double bring = Math.Min(share, 1 - fake.Down); int falls = 3 + rng.Next(5);
            if (share >= need) bring = Math.Max(bring, Math.Min(1 - fake.Down, need + .06));
            for (int f = 0; f < falls; f++)
            {
                double w = bring * (f == falls - 1 ? .4 : .6 / (falls - 1)), m = w * fake.Total; fake.Falling = (float)m; int bits = 4;
                for (int q = 0; q < bits; q++) { var e = new SimEvent { Kind = rng.NextDouble() < .6 ? Ev.Release : Ev.Break, Mat = MatFor(job, rng), Mag = (float)(m / bits), Id = 0, Prop = -1 }; double got = g.OnEvent(e, site); Num(got, "earned"); fake.Mass += (float)(m / bits); }
                if (rng.NextDouble() < .5) g.OnEvent(new SimEvent { Kind = Ev.PropBroken, Mag = 1 }, site); fake.Falling = 0; if (rng.NextDouble() < .3) g.OnEvent(new SimEvent { Kind = Ev.PipeBurst, Mag = 1 }, site); for (double q = 0; q < Math.Max(3, secs / falls); q += .25) g.Tick(.25f, site);
                double at = t + secs * (f + 1) / falls; if (firstUp < 0) { var cheap = g.Upgrades.Where(g.CanSee).Min(u => g.PriceOf(u)); if (g.S.Money >= cheap) firstUp = at; }
            }
            }
            var day = g.S.Today; t += secs; g.S.PlaySeconds = t; var tally = g.EndShift(site); Num(tally.Total, "tally"); Num(g.S.Money, "money"); if (Math.Abs(g.S.Money - had - tally.Total) > 1e-3 * Math.Max(1, g.S.Money)) Bad($"tally does not add up on {job.Id}: {g.S.Money - had} against {tally.Total}");
            if (tally.Lines.Sum(l => l.amount) is var sum && Math.Abs(sum - tally.Total) > Math.Max(3, tally.Total * .002)) Bad($"lines do not add up on {job.Id}: {sum} against {tally.Total}");
            t += 7; Cards("dusk"); if (tally.JobDone) { New("job done"); site = null; } if (g.Twist != twist && g.Twist != "") New("twist");
            var got2 = new List<string>();
            shiftsPer[job.Id] = shiftsPer.TryGetValue(job.Id, out var sn) ? sn + 1 : 1;
            if (!g.CanMove && !g.FinaleReady) { Cards("yard"); if (told == 0) { silent++; worstRun = Math.Max(worstRun, ++silentRun); } else silentRun = 0; visits++; int near = g.Upgrades.Count(u => g.CanSee(u) && g.PriceOf(u) <= g.S.Money * 1.6 + 1); if (near < 2) broke++; while (Pick(g, p, rng) is { } u) { double before = g.S.Money, pr = g.PriceOf(u); if (!g.Buy(u.Id)) { Bad("could not buy " + u.Id); break; } if (Math.Abs(before - pr - g.S.Money) > 1e-6 * Math.Max(1, before)) Bad("price of " + u.Id); got2.Add(u.Id); boughtEver.Add(u.Id); bought++; townBuys++; New("bought " + u.Id); if (u.ChangesVerb) { double vg = t - lastVerb; if (vg > worstVerb && g.S.Town < 5) { worstVerb = vg; verbAt = u.Id; } lastVerb = t; } } t += p.Think * (got2.Count > 0 ? 1 : .5); yard += p.Think * (got2.Count > 0 ? 1 : .5); }
            if (!quiet) Say($"{t / 60,6:0.0}m T{g.S.Town} {job.Id,-11}{day,-10} down {(tally.JobDone ? 1 : g.S.JobDown),4:0%}{(tally.JobDone ? tally.OnTimeDone ? " DONE" : " late" : "     ")} +{GameRules.Money(tally.Total),-13} now {GameRules.Money(g.S.Money),-13} P{Power(spec, 0),5:0.0} {string.Join(" ", got2)}{(g.Twist != "" && g.Twist != twist ? " [" + g.Twist + "]" : "")}");
            if (guard % 7 == 0) { var txt = g.Serialize(); var h = new GameRules(); if (!h.Deserialize(txt) || h.Serialize() != txt) Bad("save does not round-trip"); }
            if (p.AwayHoursPerTown > 0 && guard % 20 == 0) { clock += (long)(p.AwayHoursPerTown * 3600); var a = g.Away(clock); if (a.text != "") { double m = g.TakeAway(guard % 40 == 0); Num(m, "away"); if (m > g.ValueOf(g.CurrentJob) * 3) Bad("away pays too much"); } }
            if (trial != null) { if (tally.JobDone) { trial.Shifts += secs / shiftLen; trial.Done = true; trial.Kept = tally.KeptIt; } else trial.Shifts += 1; if (tally.JobDone && !g.CanMove || g.FinaleReady) { trial.Save = g.Serialize(); trial.Seconds = t; return t; } if (trial.Shifts > 9 && trial.Hard > .3) { trial.Save = g.Serialize(); return t; } }
            if (g.CanMove)
            {
                Cards("move"); double mins = (t - townStart) / 60; perTown.Add($"{mins:0}"); Say($"-- leaving town {g.S.Town} after {mins:0.0} min, {townBuys} things bought, {GameRules.Money(g.S.Money)} left, {g.Upgrades.Count(g.CanSee)} still on the benches");
                if (g.S.Town == 0 && (mins > 15 || mins < 8 && p.Name == "careful")) Bad($"first town takes {mins:0.0} minutes"); g.Move(p.Melts[Math.Min(g.S.Town, 4)]); moves++; t += 20; New("moved"); townStart = t; townBuys = 0; site = null;
                var first = new List<string>(); while (Pick(g, p, rng) is { } u) { if (!g.Buy(u.Id)) break; first.Add(u.Id); boughtEver.Add(u.Id); bought++; townBuys++; if (u.ChangesVerb) { double vg = t - lastVerb; if (vg > worstVerb && g.S.Town < 5) { worstVerb = vg; verbAt = u.Id; } lastVerb = t; } }
                if (first.Count > 0) Say($"{t / 60,6:0.0}m T{g.S.Town} on arrival: {string.Join(" ", first)}");
                if (trial != null) { trial.Save = g.Serialize(); trial.Seconds = t; return t; }
            }
        }
        if (!g.FinaleReady) { Bad(p.Name + " never reaches the ending"); return t / 60; }
        Cards("dusk"); Cards("finale"); int n = 0; while (g.FinaleNext is { } fp) { if (string.IsNullOrEmpty(fp.Line) || !(fp.W > 0) || !(fp.H > 0)) Bad("finale piece " + fp.Id); g.FinalePlaced(); t += 9; if (++n > 50) break; }
        if (!g.S.Finished || n != g.FinaleTotal) Bad("the house does not go up"); Cards("credits"); double end = t / 60; int onTime = g.S.JobsOnTime;
        for (int i = 0; i < 200; i++) { var j = g.CurrentJob; Num(g.ValueOf(j), "overtime"); Num(j.Rate, "overtime rate"); var s = new FakeSite(500); g.BeginShift(); s.Mass = 480; g.OnEvent(new SimEvent { Kind = Ev.Release, Mag = 480, Mat = Mat.Steel }, s); g.EndShift(s); Num(g.S.Money, "overtime money"); }
        perTown.Add($"{(t - townStart) / 60:0}"); Say($"{p.Name}: towns {string.Join(" + ", perTown)} min; {guard} shifts, {yard / 60:0} min in the yard, {silent} with nothing to say (longest run {worstRun}), {dayNotes} day notes of {dayIds.Count} kinds; {broke} of {visits} yard visits with fewer than two things near; longest wait for a new verb {worstVerb / 60:0.0} min ({verbAt})");
        Say("shifts: " + string.Join(" ", shiftsPer.Select(x => x.Key + " " + x.Value)));
        if (silent > guard * .12) Bad($"{p.Name}: {silent} of {guard} shifts with nothing new"); Say($"{p.Name}: {end:0} min, {bought} bought, {onTime}/25 on time, {g.S.KeptThings.Count} kept, {g.S.Keepsakes.Count} keepsakes, {g.S.StorySeen.Count} cards, first upgrade {firstUp:0} s, longest quiet spell {worstGap / 60:0.0} min ({worstAt})");
        if (firstUp < 0 || firstUp > 40) Bad($"{p.Name}: first upgrade affordable after {firstUp:0} s"); if (worstGap > 240) Bad($"{p.Name}: {worstGap / 60:0.0} minutes with nothing new, before {worstAt}");
        return end;
    }

    static Mat MatFor(JobDef j, Random r) { double x = r.NextDouble(); if (mats.TryGetValue(j.Id, out var ms)) { for (int i = 0; i < ms.Length; i++) { x -= ms[i]; if (x < 0) return i == (int)Mat.Prop ? Mat.Timber : (Mat)i; } return Mat.Brick; } if (j.Town == 0) return x < .5 ? Mat.Timber : x < .8 ? Mat.Brick : x < .9 ? Mat.Glass : Mat.Tile; if (j.Town == 1) return x < .65 ? Mat.Brick : x < .8 ? Mat.Timber : x < .9 ? Mat.Plaster : Mat.Tile; if (j.Town == 2) return x < .5 ? Mat.Brick : x < .7 ? Mat.Concrete : x < .85 ? Mat.Timber : x < .93 ? Mat.Glass : Mat.Plaster; return x < .55 ? Mat.Concrete : x < .75 ? Mat.Steel : x < .9 ? Mat.Brick : x < .95 ? Mat.Glass : Mat.Stone; }

    static UpgradeDef Pick(GameRules g, Player p, Random rng)
    {
        var can = g.Upgrades.Where(u => g.CanBuy(u) && g.PriceOf(u) > 0 && (u.Excludes == "" || p.Halves.Contains(u.Id))).ToList(); if (can.Count == 0) return null;
        if (!p.Greedy) return can[rng.Next(can.Count)];
        // careful: most extra power or money for the price, and does not blow it all on a broom when the next ball is one day off
        return can.OrderByDescending(u => Worth(g, u) / Math.Sqrt(Math.Max(1, g.PriceOf(u)))).First();
    }
    static double Worth(GameRules g, UpgradeDef u) => u.ChangesVerb ? 1.6 : u.Station == Station.Ball ? 1.5 : u.Station == Station.Sorting ? 1.2 : 0.8;

    static string Models() { foreach (var d in new[] { "models/out", "../../models/out", Path.Combine(AppContext.BaseDirectory, "../../../../models/out"), Path.Combine(AppContext.BaseDirectory, "../../../../../models/out") }) if (Directory.Exists(d)) return d; return null; }
    static double[] Bounds(string file)
    {
        if (!File.Exists(file)) return null; using var r = new BinaryReader(File.OpenRead(file)); string str() => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); if (str() != "BSM2") return null; float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
        for (int p = r.ReadInt32(); p > 0; p--) { str(); str(); for (int n = r.ReadInt32(); n > 0; n--) { float x = r.ReadSingle(), y = r.ReadSingle(); r.ReadBytes(20); x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); } r.ReadBytes(4 * r.ReadInt32()); } return new double[] { x1 - x0, y1 - y0 };
    }

    static void Checks()
    {
        var g = new GameRules(); var ups = g.Upgrades;
        if (ups.Count < 44) Fail("only " + ups.Count + " upgrades"); if (ups.Count(u => u.ChangesVerb) < 16) Fail("too few verbs"); if (g.Jobs.Count != 25) Fail("jobs " + g.Jobs.Count); if (g.StoryCount < 60) Fail("too few cards");
        Console.WriteLine($"{ups.Count} upgrades, {ups.Count(u => u.ChangesVerb)} change the verb, {g.Jobs.Count} jobs, {g.StoryCount} cards");
        foreach (var u in ups) { if (ups.Count(x => x.Id == u.Id) != 1) Fail("twice: " + u.Id); if (u.Needs != "" && g.Def(u.Needs) == null) Fail("needs " + u.Id); if (u.Excludes != "" && g.Def(u.Excludes)?.Excludes != u.Id) Fail("excludes " + u.Id); if (u.Line.Contains('—') || u.Line == "" || u.Line.Count(c => c == '.') < 1) Fail("line " + u.Id); }
        foreach (var j in g.Jobs) { foreach (var s in new[] { j.Brief, j.DoneNote, j.LateNote, j.Name, j.Address, j.Client }) if (string.IsNullOrWhiteSpace(s) || s.Contains('—') || s.Contains('–')) Fail("text in " + j.Id); if (j.Brief.Split('\n').Length != 2) Fail("brief of " + j.Id); if (Props.Find(j.Keepsake) < 0) Fail("keepsake of " + j.Id); if (g.Towns[j.Town].Jobs[j.Index] != j.Id) Fail("order of " + j.Id); }
        foreach (var b in StoryBook.Build()) if (b.Text.Contains('—') || b.Text.Contains('–')) Fail("dash in " + b.Id);
        if (StoryBook.Build().GroupBy(b => b.Id).Any(x => x.Count() > 1)) Fail("story id twice");
        // owning, swapping, refunding
        g.S.Money = 1e9; g.S.Town = 4; foreach (var id in new[] { "winch", "second", "third", "bungee", "piano", "furnace" }) if (!g.Buy(id)) Fail("buy " + id);
        if (g.Active("piano") || !g.Active("furnace")) Fail("two things on one hook"); double m = g.S.Money; g.Toggle("bar"); if (!g.Active("bar") || g.Has("bungee") || g.S.Money != m) Fail("swap is not free"); g.Toggle("piano"); if (g.Crane().Ball != BallKind.Piano) Fail("piano back on"); g.Toggle("piano"); if (g.Crane().Ball != BallKind.Iron) Fail("back to iron");
        foreach (var id in g.S.Owned.ToArray()) g.Refund(id); if (Math.Abs(g.S.Money - 1e9) > 1e-3 || g.S.Owned.Count != 0) Fail("refund leaves " + (1e9 - g.S.Money));
        // the house: every piece exists, has its real size, and rests on the one below
        { var f = new GameRules(); string models = Models(); double top(string id) { for (int i = 0; i < f.FinaleTotal; i++) if (f.FinaleAt(i).Id == id) return f.FinaleAt(i).Y + f.FinaleAt(i).H / 2; return -1; } double foot(string id) { for (int i = 0; i < f.FinaleTotal; i++) if (f.FinaleAt(i).Id == id) return f.FinaleAt(i).Y - f.FinaleAt(i).H / 2; return -1; }
          for (int i = 0; i < f.FinaleTotal; i++) { var q = f.FinaleAt(i); foreach (var prop in new[] { q.Prop, q.AlsoProp }) if (prop != "" && models != null) { var bx = Bounds(Path.Combine(models, prop + ".bsm")); if (bx == null) Fail("no model " + prop); else if (prop == q.Prop && (Math.Abs(bx[0] - q.W) > .02 || Math.Abs(bx[1] - q.H) > .02)) Fail($"{prop} is {bx[0]:0.00} x {bx[1]:0.00}, the piece says {q.W} x {q.H}"); } }
          foreach (var (up, on) in new[] { ("floor", "foundation"), ("walls", "foundation"), ("wall_r", "foundation"), ("piano", "floor"), ("door", "floor"), ("window", "floor"), ("upper_l", "walls"), ("upper_r", "wall_r"), ("roof", "upper_l"), ("roof", "upper_r"), ("vane", "roof"), ("lamp", "window") }) if (Math.Abs(foot(up) - top(on)) > .005) Fail($"{up} stands at {foot(up)}, {on} ends at {top(on)}"); foreach (var id in new[] { "foundation", "tree", "bench", "gate" }) if (Math.Abs(foot(id)) > .005) Fail(id + " floats"); }
        // overtime: the sheet matches the drawing
        { var o = new GameRules(new GameState { Finished = true, Town = 5, Seed = 5 }); var names = new HashSet<string>(); var briefs = new HashSet<string>(); for (int i = 1; i <= 40; i++) { o.S.OvertimeLevel = i; var j = o.CurrentJob; var bp = Blueprints.Overtime(i, 5 + i); names.Add(j.Name); briefs.Add(j.Brief); if (i <= 6) Console.WriteLine($"  overtime {i}: {j.Name}, {j.Address}, {j.Client} | {j.Brief.Replace("\n", " / ")} | keep {j.KeepNote}"); if (j.KeepNote != bp.KeepNote || !j.Brief.Contains(Math.Round(bp.Height).ToString(CultureInfo.InvariantCulture))) Fail("overtime sheet " + i); } if (names.Count < 12 || briefs.Count < 12) Fail("overtime repeats itself"); Console.WriteLine($"  overtime: {names.Count} names, {briefs.Count} briefs in 40"); }
        // the days
        { var ids = new HashSet<string>(); int with = 0; for (int i = 0; i < 400; i++) { var d = new GameRules(new GameState { Town = i % 5, Job = 1, Shifts = i, Seed = 9 }); var e = new GameRules(new GameState { Town = i % 5, Job = 1, Shifts = i, Seed = 9 }); if (d.DayNote != e.DayNote) Fail("the day is not the same twice"); if (d.DayNote == "") continue; with++; ids.Add(d.Today.Id); if (d.DayNote.Contains('{') || d.DayHelp == "") Fail("day line " + d.Today.Id); } if (ids.Count != GameRules.DayConditions.Length || with < 150 || with > 250) Fail($"days: {with} of 400, {ids.Count} kinds"); }
        // every combination of what can hang on the crane
        var r = new Random(1); for (int i = 0; i < 20000; i++) { var s = new GameState { Town = r.Next(6), Seed = i }; var q = new GameRules(s); break; }
        var big = new GameRules(); for (int i = 0; i < 20000; i++) { big.S.Owned.Clear(); big.S.Off.Clear(); big.S.Melted.Clear(); foreach (var u in ups) if (r.Next(2) == 0) big.S.Owned.Add(u.Id); for (int k = 0; k < 6; k++) if (r.Next(2) == 0) big.S.Melted.Add((Station)k); var c = big.Crane(); float low = c.TipHeight - c.ChainMax - c.ExtraBalls * Math.Max(1.3f, c.BallRadius * 2.4f); if (!(c.ChainMax > c.ChainMin) || c.ChainMin < .8f || low < c.BallRadius * .79f || low > 4) { Fail($"crane: chain {c.ChainMin}..{c.ChainMax} tip {c.TipHeight} low {low} balls {c.ExtraBalls} r {c.BallRadius} | {string.Join(" ", big.S.Owned)}"); break; } }
        // saves
        var a = new GameRules(); a.S.Money = 1234.5; a.S.SiteSave = Convert.ToBase64String(new byte[90000]); a.S.MondayTwist = GameRules.Twists[2].Text; string t = a.Serialize(); var b2 = new GameRules();
        if (!b2.Deserialize(t) || b2.S.Money != 1234.5 || b2.Twist != "storm" || b2.S.SiteSave.Length != a.S.SiteSave.Length) Fail("save"); if (!b2.Deserialize(" " + t.Insert(200, "\r\n") + "\n")) Fail("pasted save with line breaks");
        for (int i = 0; i < 300; i++) { var ch = t.ToCharArray(); int k = r.Next(ch.Length); ch[k] = ch[k] == 'A' ? 'B' : 'A'; if (new string(ch) != t && b2.Deserialize(new string(ch))) { Fail("damaged save accepted, at " + k); break; } } foreach (var bad in new[] { null, "", "x", "DBF", "DBF2:", "DBF2::", "DBF9:0:a=1", t.Substring(0, t.Length / 2) }) if (b2.Deserialize(bad)) Fail("bad save accepted");
        string body = "money=50;town=1;job=2;day=3;owned=" + Uri.EscapeDataString("ball2|nonsense") + ";twist=" + Uri.EscapeDataString(GameRules.Twists[0].Text); if (!b2.Deserialize("DBF1:" + SaveText.Checksum(body) + ":" + body) || b2.S.Town != 1 || b2.Twist != "council" || b2.S.Owned.Count != 1) Fail("version 1 save");
        body = "money=NaN;town=99;job=-4;day=77;jobDown=Infinity;overtime=-3"; if (!b2.Deserialize("DBF2:" + SaveText.Checksum(body) + ":" + body) || b2.S.Money != 0 || b2.CurrentJob == null) Fail("silly numbers");
        // the clock
        var w = new GameRules(new GameState { Town = 2, JobsDone = 9 }); long now = 1_700_000_000; if (w.Away(now).text != "") Fail("away on first look"); if (w.Away(now - 99999999).text != "") Fail("clock back"); if (w.Away(long.MaxValue / 4).text == "") Fail("clock far forward pays nothing"); double cap = w.S.AwayMoney; w.TakeAway(true); w.Away(now); w.Away(now + 12 * 3600); if (w.S.AwayMoney > cap * 1.01) Fail("cap"); w.TakeAway(false); if (w.Twist == "") Fail("postcard choice b"); if (w.S.AwayMoney != 0 || w.TakeAway(true) != 0) Fail("paid twice");
    }
}
