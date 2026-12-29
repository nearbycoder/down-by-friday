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
    sealed class Player { public string Name; public double Skill, Keep, Think, Read; public string[] Halves; public Station[] Melts; public bool Greedy, Kev; public double AwayHoursPerTown; }
    static readonly Player[] players =
    {
        new Player { Name = "careful", Skill = 1.0, Keep = 0.92, Think = 26, Read = 6, Greedy = true, Halves = new[] { "bar", "bell", "magnet" }, Melts = new[] { Station.Engine, Station.Ball, Station.Chain, Station.Boom, Station.Crew } },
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

    static Dictionary<string, double> work = new Dictionary<string, double>();
    static double WorkOf(JobDef j) => work.TryGetValue(j.Blueprint, out var w) ? w : 2;

    public static int Main2(string[] args)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew(); bool quiet = args.Contains("-q"); LoadWork(args.Contains("targets")); Checks();
        var bought = new HashSet<string>(); var keep = new Dictionary<string, double>();
        foreach (var p in players) { double m = Play(p, quiet, bought); keep[p.Name] = m; }
        if (keep["careful"] < 150 || keep["careful"] > 300) Fail($"careful player takes {keep["careful"]:0} minutes, wanted 150 to 300");
        foreach (var u in new GameRules().Upgrades) if (!bought.Contains(u.Id)) { if (u.Excludes != "") Fail("either/or half never bought: " + u.Id); else Console.WriteLine("  note: nobody bought " + u.Id); }
        Console.WriteLine(); foreach (var k in keep) Console.WriteLine($"{k.Key,-8} {k.Value,6:0} min  ({k.Value / 60:0.0} h)");
        Console.WriteLine(fails.Count == 0 ? $"ALL GOOD in {sw.Elapsed.TotalSeconds:0.0} s" : $"{fails.Count} FAILURES in {sw.Elapsed.TotalSeconds:0.0} s"); return fails.Count == 0 ? 0 : 1;
    }

    static void LoadWork(bool targets)
    {
        // calibration.json holds, per job: "work" = shifts a perfect hand needs with a machine of power 1
        if (!targets) foreach (var dir in new[] { AppContext.BaseDirectory, Path.Combine(AppContext.BaseDirectory, ".."), Path.Combine(AppContext.BaseDirectory, "../../.."), Path.Combine(AppContext.BaseDirectory, "../../../.."), Path.Combine(AppContext.BaseDirectory, "../../../headless/bot"), Directory.GetCurrentDirectory(), "headless/bot" })
        {
            var f = Path.Combine(dir, "calibration.json"); if (!File.Exists(f)) continue;
            using var d = System.Text.Json.JsonDocument.Parse(File.ReadAllText(f)); if (!d.RootElement.TryGetProperty("work", out var w)) continue;
            foreach (var x in w.EnumerateObject()) work[x.Name] = x.Value.GetDouble(); Console.WriteLine("work from " + Path.GetFileName(f)); return;
        }
        Console.WriteLine(targets ? "work from the design targets, not from the simulation" : "no calibration.json: using the design targets"); foreach (var j in new GameRules().Jobs) work[j.Blueprint] = Target(j);
    }
    /// What we want: how many shifts a careful player should need, times the power they should have by then.
    public static double Target(JobDef j) { double[][] t = { new[] { .6, .9, 1.2, 2.2 }, new[] { 2.6, 3.0, 3.4, 3.8, 5.0 }, new[] { 2.2, 3.4, 3.8, 4.0, 5.2 }, new[] { 2.6, 3.6, 4.0, 4.4, 5.2 }, new[] { 3.4, 3.8, 4.2, 4.4, 5.6 }, new[] { 4.0 } }; double[] pow = { 1.6, 4.5, 10, 20, 34, 45 }; return t[j.Town][j.Index] * pow[j.Town] * (0.8 + 0.1 * j.Index); }

    static void Num(double v, string what) { if (double.IsNaN(v) || double.IsInfinity(v) || v < 0) throw new Exception(what + " is " + v); }

    static double Play(Player p, bool quiet, HashSet<string> boughtEver)
    {
        Console.WriteLine($"\n==== {p.Name} ====");
        var g = new GameRules(new GameState { Seed = 3 }); var rng = new Random(7); double t = 0, lastNew = 0, worstGap = 0, firstUp = -1, townStart = 0; string worstAt = ""; int moves = 0, bought = 0, townBuys = 0; long clock = 1_700_000_000; g.Away(clock);
        void New(string what) { double gap = t - lastNew; if (gap > worstGap) { worstGap = gap; worstAt = what + " at " + (t / 60).ToString("0", CultureInfo.InvariantCulture) + " min in town " + g.S.Town; } lastNew = t; }
        void Cards(string moment) { for (int i = 0; i < 3; i++) { var c = g.NextStory(moment); if (c == null) break; t += p.Read; New("card"); } }
        FakeSite site = null; int guard = 0;
        Cards("title");
        while (!g.FinaleReady && guard++ < 3000)
        {
            var job = g.CurrentJob; string twist = g.Twist; var spec = g.Crane(); Num(spec.BallMass + spec.ChainMin + spec.ChainMax + spec.TipHeight, "crane"); if (spec.ChainMax <= spec.ChainMin || spec.TipHeight - spec.ChainMax < spec.BallRadius * .8) Fail("crane geometry " + job.Id);
            if (site == null || g.S.JobDown <= 0) { site = new FakeSite(JobBook.More[job.Id].Tonnes) { Kept = rng.NextDouble() < p.Keep + (g.Active("mattress") ? .1 : 0) }; }
            g.BeginShift(); Cards("start"); if (g.S.Today == Day.Overtime) Cards("late");
            double skill = p.Kev ? Math.Max(p.Skill * .8, g.Crane().AutoSwing ? .25 + .6 * g.Crane().AutoSkill : 0) : p.Skill, share = Power(spec, 0) * skill * g.ShiftSeconds / 66 / WorkOf(job), luck = 0.75 + 0.5 * rng.NextDouble(); share *= luck;
            double need = Tuning.DownGoal - site.Down, secs = share >= need ? Math.Max(12, g.ShiftSeconds * need / share) + 5 : g.ShiftSeconds + 3, bring = Math.Min(share, 1 - site.Down); int falls = 3 + rng.Next(5); double had = g.S.Money;
            if (share >= need) bring = Math.Max(bring, Math.Min(1 - site.Down, need + .06));
            for (int f = 0; f < falls; f++)
            {
                double w = bring * (f == falls - 1 ? .4 : .6 / (falls - 1)), m = w * site.Total; site.Falling = (float)m; int bits = 4;
                for (int q = 0; q < bits; q++) { var e = new SimEvent { Kind = Ev.Release, Mat = MatFor(job, rng), Mag = (float)(m / bits), Id = 0, Prop = -1 }; double got = g.OnEvent(e, site); Num(got, "earned"); site.Mass += (float)(m / bits); }
                if (rng.NextDouble() < .5) g.OnEvent(new SimEvent { Kind = Ev.PropBroken, Mag = 1 }, site); site.Falling = 0; for (int q = 0; q < 12; q++) g.Tick(.25f, site);
                double at = t + secs * (f + 1) / falls; if (firstUp < 0) { var cheap = g.Upgrades.Where(g.CanSee).Min(u => g.PriceOf(u)); if (g.S.Money >= cheap) firstUp = at; }
            }
            var day = g.S.Today; t += secs; g.S.PlaySeconds = t; var tally = g.EndShift(site); Num(tally.Total, "tally"); Num(g.S.Money, "money"); if (Math.Abs(g.S.Money - had - tally.Total) > 1e-3 * Math.Max(1, g.S.Money)) Fail($"tally does not add up on {job.Id}: {g.S.Money - had} against {tally.Total}");
            if (tally.Lines.Sum(l => l.amount) is var sum && Math.Abs(sum - tally.Total) > Math.Max(3, tally.Total * .002)) Fail($"lines do not add up on {job.Id}: {sum} against {tally.Total}");
            t += 7; Cards("dusk"); if (tally.JobDone) { New("job done"); site = null; } if (g.Twist != twist && g.Twist != "") New("twist");
            var got2 = new List<string>();
            if (!g.CanMove && !g.FinaleReady) { Cards("yard"); while (Pick(g, p, rng) is { } u) { double before = g.S.Money, pr = g.PriceOf(u); if (!g.Buy(u.Id)) { Fail("could not buy " + u.Id); break; } if (Math.Abs(before - pr - g.S.Money) > 1e-6 * Math.Max(1, before)) Fail("price of " + u.Id); got2.Add(u.Id); boughtEver.Add(u.Id); bought++; townBuys++; New("bought " + u.Id); } t += p.Think * (got2.Count > 0 ? 1 : .5); }
            if (!quiet) Console.WriteLine($"{t / 60,6:0.0}m T{g.S.Town} {job.Id,-11}{day,-10} down {(tally.JobDone ? 1 : g.S.JobDown),4:0%}{(tally.JobDone ? tally.OnTimeDone ? " DONE" : " late" : "     ")} +{GameRules.Money(tally.Total),-13} now {GameRules.Money(g.S.Money),-13} P{Power(spec, 0),5:0.0} {string.Join(" ", got2)}{(g.Twist != "" && g.Twist != twist ? " [" + g.Twist + "]" : "")}");
            if (guard % 7 == 0) { var txt = g.Serialize(); var h = new GameRules(); if (!h.Deserialize(txt) || h.Serialize() != txt) Fail("save does not round-trip"); }
            if (p.AwayHoursPerTown > 0 && guard % 20 == 0) { clock += (long)(p.AwayHoursPerTown * 3600); var a = g.Away(clock); if (a.text != "") { double m = g.TakeAway(guard % 40 == 0); Num(m, "away"); if (m > g.ValueOf(g.CurrentJob) * 3) Fail("away pays too much"); } }
            if (g.CanMove)
            {
                Cards("move"); double mins = (t - townStart) / 60; Console.WriteLine($"-- leaving town {g.S.Town} after {mins:0.0} min, {townBuys} things bought, {GameRules.Money(g.S.Money)} left, {g.Upgrades.Count(g.CanSee)} still on the benches");
                if (g.S.Town == 0 && mins > 15) Fail($"first town takes {mins:0.0} minutes"); g.Move(p.Melts[moves++]); t += 20; New("moved"); townStart = t; townBuys = 0; site = null;
                while (Pick(g, p, rng) is { } u) { if (!g.Buy(u.Id)) break; boughtEver.Add(u.Id); bought++; townBuys++; }
            }
        }
        if (!g.FinaleReady) { Fail(p.Name + " never reaches the ending"); return t / 60; }
        Cards("dusk"); Cards("finale"); int n = 0; while (g.FinaleNext is { } fp) { if (string.IsNullOrEmpty(fp.Line) || !(fp.W > 0) || !(fp.H > 0)) Fail("finale piece " + fp.Id); g.FinalePlaced(); t += 9; if (++n > 50) break; }
        if (!g.S.Finished || n != g.FinaleTotal) Fail("the house does not go up"); Cards("credits"); double end = t / 60; int onTime = g.S.JobsOnTime;
        for (int i = 0; i < 200; i++) { var j = g.CurrentJob; Num(g.ValueOf(j), "overtime"); Num(j.Rate, "overtime rate"); var s = new FakeSite(500); g.BeginShift(); s.Mass = 480; g.OnEvent(new SimEvent { Kind = Ev.Release, Mag = 480, Mat = Mat.Steel }, s); g.EndShift(s); Num(g.S.Money, "overtime money"); }
        Console.WriteLine($"{p.Name}: {end:0} min, {bought} bought, {onTime}/25 on time, {g.S.KeptThings.Count} kept, {g.S.Keepsakes.Count} keepsakes, {g.S.StorySeen.Count} cards, first upgrade {firstUp:0} s, longest quiet spell {worstGap / 60:0.0} min ({worstAt})");
        if (firstUp < 0 || firstUp > 40) Fail($"{p.Name}: first upgrade affordable after {firstUp:0} s"); if (worstGap > 240) Fail($"{p.Name}: {worstGap / 60:0.0} minutes with nothing new, before {worstAt}");
        return end;
    }

    static Mat MatFor(JobDef j, Random r) { double x = r.NextDouble(); if (j.Town == 0) return x < .5 ? Mat.Timber : x < .8 ? Mat.Brick : x < .9 ? Mat.Glass : Mat.Tile; if (j.Town == 1) return x < .65 ? Mat.Brick : x < .8 ? Mat.Timber : x < .9 ? Mat.Plaster : Mat.Tile; if (j.Town == 2) return x < .5 ? Mat.Brick : x < .7 ? Mat.Concrete : x < .85 ? Mat.Timber : x < .93 ? Mat.Glass : Mat.Plaster; return x < .55 ? Mat.Concrete : x < .75 ? Mat.Steel : x < .9 ? Mat.Brick : x < .95 ? Mat.Glass : Mat.Stone; }

    static UpgradeDef Pick(GameRules g, Player p, Random rng)
    {
        var can = g.Upgrades.Where(u => g.CanBuy(u) && g.PriceOf(u) > 0 && (u.Excludes == "" || p.Halves.Contains(u.Id))).ToList(); if (can.Count == 0) return null;
        if (!p.Greedy) return can[rng.Next(can.Count)];
        // careful: most extra power or money for the price, and does not blow it all on a broom when the next ball is one day off
        return can.OrderByDescending(u => Worth(g, u) / Math.Sqrt(Math.Max(1, g.PriceOf(u)))).First();
    }
    static double Worth(GameRules g, UpgradeDef u) => u.Station == Station.Ball ? 1.5 : u.Station == Station.Sorting ? 1.2 : u.ChangesVerb ? 1.1 : 0.8;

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
