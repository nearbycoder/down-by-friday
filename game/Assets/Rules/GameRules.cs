// The rulebook: money, the machine, the week, moving on, time away and the last thing you build.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DBF.Sim;

namespace DBF.Rules
{
    public sealed partial class GameRules : IRules
    {
        public const int LastTown = 4, YardTown = 5;
        /// What a tonne of each stuff is worth against a tonne of brick, before any sorting.
        public static readonly double[] BasePrice = { 1.0, 0.6, 0.9, 0.95, 1.3, 1.0, 1.1, 1.2, 1.5, 1.4, 1.6 };

        readonly List<UpgradeInfo> infos = UpgradeBook.Build();
        readonly Dictionary<string, UpgradeInfo> byId = new Dictionary<string, UpgradeInfo>();
        readonly List<UpgradeDef> defs = new List<UpgradeDef>();
        readonly List<JobDef> jobs = JobBook.Build();
        readonly List<TownDef> towns = JobBook.Towns();
        readonly List<MeltDef> melts = JobBook.Melts();
        Dictionary<string, double> paid = new Dictionary<string, double>();   // what each owned thing cost, for full refunds

        // the shift in progress
        double rubble, comboMoney, sortMoney, dayMoney, clock, loudest, glassQuiet, dueLater, loudestBefore; int fallsToday, bounties, glassRun; readonly double[] tonnes = new double[(int)Mat.Count];
        double paidMass; bool baseline; float fall, biggest, quiet; double fallMoney; string found = ""; Mat lastMat = Mat.Brick;

        public GameState S { get; private set; }
        public IReadOnlyList<UpgradeDef> Upgrades { get { Prices(); return defs; } }
        public IReadOnlyList<JobDef> Jobs => jobs;
        public IReadOnlyList<TownDef> Towns => towns;
        public IReadOnlyList<MeltDef> Melts => melts;
        /// The job that was finished most recently, for the letter at dusk. Null before the first.
        public JobDef LastJob { get; private set; }
        public Tally LastTally { get; private set; }

        public GameRules(GameState s = null)
        {
            foreach (var i in infos) { byId[i.Def.Id] = i; defs.Add(i.Def); }
            S = s ?? new GameState();
            Sanitise(S); Reprice();
        }

        // ------------------------------------------------------------------ owning things
        public bool Has(string id) => S.Owned.Contains(id);
        public bool Active(string id) => S.Owned.Contains(id) && !S.Off.Contains(id);
        public UpgradeDef Def(string id) => byId.TryGetValue(id, out var i) ? i.Def : null;
        /// "head" = what hangs on the hook, "line" = what it hangs from, "" = always in use.
        public string Slot(string id) => byId.TryGetValue(id, out var i) ? i.Slot : "";
        /// What it costs right now: nothing if you already own the other half.
        public double PriceOf(UpgradeDef u) { Prices(); return u == null ? 0 : u.Excludes != "" && Has(u.Excludes) && !Has(u.Id) ? 0 : u.Cost; }
        /// Came with the crane or from an earlier town, so there is nothing to give back.
        public bool CanRefund(string id) => Has(id) && paid.TryGetValue(id, out var p) && p > 0;

        int pricedFor = -1;
        void Prices() { if (pricedFor != S.Town) Reprice(); }
        void Reprice() { pricedFor = S.Town; foreach (var i in infos) i.Def.Cost = UpgradeBook.Price(i, S.Town); }

        public bool CanSee(UpgradeDef u) => u != null && u.Town <= S.Town && !Has(u.Id) && (u.Needs == "" || Has(u.Needs));
        public bool CanBuy(UpgradeDef u) => CanSee(u) && S.Money + 1e-6 >= PriceOf(u);

        public bool Buy(string id)
        {
            if (!byId.TryGetValue(id ?? "", out var i) || !CanBuy(i.Def)) return false;
            if (i.Def.Excludes != "" && Has(i.Def.Excludes)) { Toggle(id); return true; }
            double c = PriceOf(i.Def);
            S.Money = Math.Max(0, S.Money - c); S.Owned.Add(id); paid[id] = c;
            Use(i); return true;
        }

        void Use(UpgradeInfo i)
        {
            S.Off.Remove(i.Def.Id);
            if (i.Slot != "") foreach (var o in infos) if (o != i && o.Slot == i.Slot && Has(o.Def.Id) && !S.Off.Contains(o.Def.Id)) S.Off.Add(o.Def.Id);
        }

        /// Free, always. Owned and in use: puts it down. Owned and put down: picks it up. Other half owned: swaps them over.
        public void Toggle(string id)
        {
            if (!byId.TryGetValue(id ?? "", out var i)) return;
            if (Has(id)) { if (S.Off.Contains(id)) Use(i); else S.Off.Add(id); return; }
            string other = i.Def.Excludes;
            if (other == "" || !Has(other)) return;
            S.Owned[S.Owned.IndexOf(other)] = id; S.Off.Remove(other);
            if (paid.TryGetValue(other, out var p)) { paid.Remove(other); paid[id] = p; }
            Use(i);
        }

        /// Everything back, including whatever was bolted on top of it.
        public void Refund(string id)
        {
            if (!CanRefund(id)) return;
            foreach (var o in infos) if (o.Def.Needs == id && Has(o.Def.Id)) Refund(o.Def.Id);
            foreach (var o in infos) if (o.Def.Needs == id && Has(o.Def.Id)) return;    // something older is bolted to it
            S.Money += paid[id]; paid.Remove(id); S.Owned.Remove(id); S.Off.Remove(id);
        }

        bool Melted(Station s) => S.Melted.Contains(s);

        // ------------------------------------------------------------------ the machine
        static readonly float[] BallR = { 0.55f, 0.68f, 0.84f, 1.00f, 1.16f, 1.36f, 1.55f, 1.70f };
        static readonly float[] BallM = { 1.2f, 2.2f, 4.0f, 6.8f, 10.5f, 17f, 24f, 32f };
        static readonly float[] Tip = { 8f, 10.5f, 14f, 18f, 24f, 30f, 36f };
        static readonly float[] Speed = { 5f, 6.4f, 7.8f, 9.4f, 11.2f, 13f };
        static readonly float[] Accel = { 9f, 12f, 15f, 18.5f, 22f, 26f };

        int Tier(params string[] ids) { int n = 0; foreach (var id in ids) if (Active(id)) n++; return n; }
        public int BallTier => Math.Min(7, Tier("ball2", "ball3", "ball4", "ball5", "ball6", "ball7") + (Melted(Station.Ball) ? 1 : 0) + (Twist == "hire" ? 1 : 0));
        public int BoomTier => Math.Min(6, Tier("boom2", "boom3", "boom4", "boom5", "boom6") + (Melted(Station.Boom) ? 1 : 0));

        /// Meridian Tower only: how far the crane has gone up with you today, metres. Already included in Crane().TipHeight.
        public float CraneLift => CurrentJob.Id == "meridian" ? LiftByDay[Math.Min((int)S.Today, 5)] : 0f;
        static readonly float[] LiftByDay = { 0f, 6f, 12f, 18f, 0f, 0f };

        public CraneSpec Crane()
        {
            int b = BallTier, h = BoomTier, t = Math.Min(5, Tier("tracks2", "tracks3", "tracks4", "tracks5") + (Melted(Station.Engine) ? 1 : 0));
            var c = new CraneSpec
            {
                BallRadius = BallR[b], BallMass = BallM[b], TipHeight = Tip[h] + CraneLift, TipSpeed = Speed[t], TipAccel = Accel[t],
                Spikes = Active("spikes") || Melted(Station.Ball), ExtraBalls = Active("third") && Active("second") ? 2 : Active("second") ? 1 : 0,
                ChainCuts = Active("saw") || Melted(Station.Chain), Winch = Active("winch") || Melted(Station.Chain), CanSlip = Active("slip"),
                Thumper = Active("thumper"), Goose = Active("goose") || Twist == "geese", Spotter = Active("spotter"), Mattress = Active("mattress"),
                AutoSwing = Active("kev") || Melted(Station.Crew), AutoSkill = Melted(Station.Crew) ? 0.9f : Active("kev2") ? 0.78f : 0.4f,
                Flywheel = Active("flywheel2") ? 1f : Active("flywheel") ? (Melted(Station.Engine) ? 0.8f : 0.55f) : Melted(Station.Engine) ? 0.55f : 0f,
                Dynamite = (Active("dyn3") ? 7 : Active("dyn2") ? 4 : Active("dyn1") ? 2 : 0) + (Twist == "gas" ? 2 : 0),
                Sweepers = (Active("sweep3") ? 5 : Active("sweep2") ? 3 : Active("sweep1") ? 1 : 0) + (Melted(Station.Crew) ? 1 : 0) + (Twist == "council" ? 2 : 0),
                DamageScale = (1f + 0.1f * S.Melted.Count) * (Twist == "storm" ? 1.3f : 1f) * (1f + 0.3f * DaysOver)
            };
            c.WinchSpeed = 2.2f + (Active("winch2") ? 1.8f : 0f) + (Active("winch3") ? 3.5f : 0f) + (Melted(Station.Chain) ? 2.2f : 0f) + 0.08f * (c.TipHeight - 8f);
            c.Chain = Active("bungee") ? ChainKind.Bungee : Active("bar") ? ChainKind.Bar : ChainKind.Chain;
            if (Active("magnet")) c.Ball = BallKind.Magnet; else if (Active("furnace")) c.Ball = BallKind.Furnace;
            else if (Active("piano")) c.Ball = BallKind.Piano; else if (Active("bell")) c.Ball = BallKind.Bell;
            c.CrackSpread = Math.Min(1f, (c.Spikes ? 0.4f : 0f) + (c.Ball == BallKind.Bell ? 0.6f : 0f) + (Active("fork") ? 0.5f : 0f));
            // Without a winch the lowest ball hangs at shoulder height; the longer chain lets it down to the knees.
            float r = c.BallRadius, low = c.ExtraBalls > 0 ? r * 0.8f : r, under = c.ExtraBalls * Math.Max(1.3f, r * 2.4f);
            c.TipHeight = Math.Max(c.TipHeight, under + low + 1.35f + 2.0f + r);    // three big balls need headroom whatever the boom
            c.ChainMax = Math.Max(2.4f, c.TipHeight - under - low - (Active("chain2") ? c.Winch ? 0.25f : 0.9f : 1.35f));
            c.ChainMin = Active("chain3") ? r + 1.0f : Math.Max(2.0f + r * 0.5f, c.TipHeight * 0.32f);
            if (c.ChainMin > c.ChainMax - 0.5f) c.ChainMin = c.ChainMax - 0.5f;
            DayCrane(c); return c;
        }

        public float ShiftSeconds => 66f + (Active("urn") ? 6f : 0f) + (Active("floods") ? 9f : 0f) + (Active("floods2") ? 9f : 0f) + (Twist == "lamp" ? 12f : 0f) + DaySeconds;

        // ------------------------------------------------------------------ jobs
        public JobDef CurrentJob
        {
            get
            {
                if (S.Finished) return OvertimeJob();
                var t = towns[Math.Max(0, Math.Min(S.Town, YardTown))];
                string id = t.Jobs[Math.Max(0, Math.Min(S.Job, t.Jobs.Length - 1))];
                foreach (var j in jobs) if (j.Id == id) return j;
                return jobs[0];
            }
        }
        public bool TownDone => S.Job >= towns[Math.Max(0, Math.Min(S.Town, YardTown))].Jobs.Length;
        public double ValueOf(JobDef j) => S.Finished && ReferenceEquals(j, overtime) ? overtimeValue : JobBook.More.TryGetValue(j.Id, out var m) ? m.Value : 100;


        // ------------------------------------------------------------------ what missing Friday changes
        public sealed class TwistDef { public string Id = "", Text = "", Help = ""; public int FromTown; }
        public static readonly TwistDef[] Twists =
        {
            new TwistDef { Id = "council", Text = "The council has sent a second pair of hands. Both pairs brought brooms.", Help = "Two more sweepers until it is down." },
            new TwistDef { Id = "scouts", Text = "The 4th Scouts have come to watch. They are paying for the big falls in biscuit money.", Help = "Big falls count half as much again until it is down." },
            new TwistDef { Id = "storm", Text = "A storm came through on Sunday night and loosened everything it could reach.", Help = "Every blow does a third more until it is down." },
            new TwistDef { Id = "hire", Text = "The hire shop has sent the wrong ball. It is the next size up. We are not ringing them.", Help = "Your ball is one size bigger until it is down." },
            new TwistDef { Id = "lamp", Text = "Mr Pell has lent us his own lamp, so that at least he can see what we are doing.", Help = "Shifts are twelve seconds longer until it is down." },
            new TwistDef { Id = "geese", Text = "Barbara has brought a friend. The friend has looked at the building and is willing to start.", Help = "The goose will fetch loose bits until it is down.", FromTown = 1 },
            new TwistDef { Id = "gas", Text = "The gas board found two old sticks of dynamite in a cupboard and would like them used.", Help = "Two sticks a shift until it is down.", FromTown = 1 },
        };
        /// The id of the twist in force, "" for none. S.MondayTwist holds the sentence to show.
        public string Twist { get { if (S.MondayTwist == "") return ""; foreach (var t in Twists) if (t.Text == S.MondayTwist) return t.Id; return ""; } }
        /// One plain line saying what the twist does for you, "" for none.
        public string TwistHelp { get { foreach (var t in Twists) if (t.Text == S.MondayTwist) return t.Help; return ""; } }
        void PickTwist()
        {
            uint h = (uint)(S.Seed * 7919 + S.Town * 131 + S.Job * 31 + S.OvertimeLevel * 17 + S.JobsDone);
            h ^= h >> 13; h *= 2654435761u; h ^= h >> 16;
            for (int k = 0; k < Twists.Length; k++)
            {
                var t = Twists[(int)((h + (uint)k) % (uint)Twists.Length)];
                if (t.FromTown > S.Town || t.Id == "geese" && Has("goose") || t.Id == "hire" && BallTier >= 7) continue;
                S.MondayTwist = t.Text; return;
            }
        }

        // ------------------------------------------------------------------ the working day
        public void BeginShift()
        {
            rubble = comboMoney = sortMoney = dayMoney = paidMass = clock = loudest = loudestBefore = dueLater = 0; fallsToday = bounties = glassRun = 0; glassQuiet = 99; encore = 0; sinceFall = 99; baseline = false; fall = biggest = quiet = 0; fallMoney = 0; found = "";
            Array.Clear(tonnes, 0, tonnes.Length);
        }

        public double ComboNow { get { return ComboFor(fall); } }
        float comboTotal = 1f;
        /// One fall that brings down a twelfth of the building starts to pay extra; half of it at once pays three times.
        double ComboFor(float t)
        {
            if (!(comboTotal > 0) || t <= 0) return 1;
            double share = t / comboTotal, x = 1 + Math.Max(0, Math.Min(2.0, (share - (Active("film") ? 0.04 : 0.08)) * 4.8));
            if (Twist == "scouts") x = 1 + (x - 1) * 1.5;
            return Math.Round(x * 10) / 10;
        }
        /// Tonnes in the fall in progress.
        public float FallNow => fall;

        // Each bench in the sorting shed wants something different from you, so what you own changes how you bring a building down.
        double SortFactor(Mat m, bool whole, double shareSoFar)
        {
            double f = 1;
            switch (m)
            {
                case Mat.Brick: if (Active("bricks")) f = whole ? 2.4 : 1.2; break;                          // whole bricks: undercut, do not smash
                case Mat.Glass: if (Active("kiln")) f = 2 + Math.Min(8, glassRun); break;                   // one window after another
                case Mat.Tile: if (Active("slates")) f = shareSoFar < 0.02 ? 6 : 2; break;                  // the roof before the walls
                case Mat.Prop: if (Active("copper")) f = 4; break;
                case Mat.Steel: case Mat.Iron: if (Active("magyard")) f = Active("magnet") ? 3 : 2; break;
                case Mat.Concrete: if (Active("crusher")) f = whole ? 1.5 : 3; break;                       // concrete the other way round: small pieces
                case Mat.Stone: case Mat.Marble: if (Active("marble")) f = whole ? 5 : 2; break;
            }
            if (Active("skip") && dayStart >= 0 && paidMass - dayStart < 0.10 * comboTotal) f += 1;         // the first load of the day
            if (Active("belt") && clock > ShiftSeconds * 0.5) f += 1;                                       // the second half of it
            return Melted(Station.Sorting) ? 1 + (f - 1) * 2 : f;
        }
        /// The band plays on while falls follow each other. 1 = quiet.
        public double BandNow => Active("band") ? 1 + 0.25 * Math.Min(6, encore) : 1;
        int encore; double sinceFall = 99;
        double dayStart = -1;

        double Pay(double mass, Mat m, ISite site, bool whole = true)
        {
            if (!(mass > 0) || site == null || !(site.TotalMass > 0)) return 0;
            comboTotal = site.TotalMass; quiet = 0; lastMat = m; double before = fall / site.TotalMass;
            fall += (float)mass; if (fall > biggest) biggest = fall;
            if (m == Mat.Glass) { glassRun = glassQuiet < 4 ? glassRun + 1 : 0; glassQuiet = 0; }
            double basePay = mass / site.TotalMass * ValueOf(CurrentJob) * BasePrice[Math.Min((int)m, BasePrice.Length - 1)];
            double sorted = basePay * (SortFactor(m, whole, before) - 1), day = (basePay + sorted) * DayBonus(m), extra = (basePay + sorted) * (ComboNow * BandNow * (Active("golden") && clock > ShiftSeconds - 15 ? 3 : 1) - 1), all = basePay + sorted + day + extra;
            if (double.IsNaN(all) || double.IsInfinity(all) || all < 0) return 0;
            rubble += basePay; sortMoney += sorted; dayMoney += day; comboMoney += extra; fallMoney += all; tonnes[(int)m] += mass;
            Earn(all); return all;
        }
        void Earn(double x) { if (!(x > 0) || double.IsInfinity(x)) return; S.Money += x; S.MoneyThisTown += x; S.MoneyEver += x; }

        // Money follows mass: every tonne of the building is paid for once, when it comes away or, failing that, when it turns out to be on the ground.
        void Baseline(ISite site)
        {
            if (baseline) return; baseline = true; paidMass = dayStart = Math.Max(0, Math.Min(1, S.JobDown)) * site.TotalMass; comboTotal = site.TotalMass; propCount = 0;
            var b = site.Blocks; int n = b == null ? 0 : Math.Min(site.BlockCount, b.Length); for (int i = 0; i < n; i++) if (b[i].Prop >= 0) propCount++;
        }
        int propCount;
        double Flush(ISite site, bool all = false) { Baseline(site); double d = (all ? site.TotalMass : Math.Min(site.DownMass, site.TotalMass)) - paidMass; if (d <= 1e-4) return 0; double got = Pay(d, lastMat, site); paidMass += d; return got; }
        /// All the furniture in a building together is worth about a seventh of it, more with the pipes stripped out.
        double PayProp(ISite site)
        {
            Baseline(site); double v = ValueOf(CurrentJob) * 0.15 / Math.Max(8, propCount), f = SortFactor(Mat.Prop, true, 1), day = DayId == "clearance" ? v * f * 4 : v * f * DayBonus(Mat.Prop);
            rubble += v; sortMoney += v * (f - 1); dayMoney += day; Earn(v * f + day); return v * f + day;
        }

        public double OnEvent(in SimEvent e, ISite site)
        {
            if (e.Kind == Ev.PropFound) { NoteKeepsake(e.Prop); return 0; }
            if (site == null) return 0;
            if (e.Kind == Ev.Release || e.Kind == Ev.Break)
            {
                Baseline(site);
                // a piece that breaks again on the way down has been paid for already
                double d = e.Kind == Ev.Release ? Math.Min(site.TotalMass - paidMass, Math.Max(0, e.Mag)) : Math.Min(site.DownMass - paidMass, Math.Max(0, e.Mag));
                if (double.IsNaN(d) || d <= 1e-4) return 0;
                if (!ticking && fall > 0 && site.FallingMass < 0.02f * site.TotalMass) EndFall();
                double got = Pay(d, e.Mat, site, e.Kind == Ev.Release); paidMass += d; return got;
            }
            if (e.Kind == Ev.PropBroken) return PayProp(site);
            if (e.Kind == Ev.PipeBurst && Active("copper")) { Baseline(site); double v = ValueOf(CurrentJob) * 0.03 * (Melted(Station.Sorting) ? 2 : 1); sortMoney += v; Earn(v); return v; }
            return e.Kind == Ev.Thud || e.Kind == Ev.Down ? Flush(site) : 0;
        }

        /// Call once per simulated step (or frame). Ends a fall when the dust settles. Returns any money that no event carried.
        public double Tick(float dt, ISite site)
        {
            ticking = true; double got = site != null ? Flush(site) : 0;
            quiet += Math.Max(0, dt); clock += Math.Max(0, dt); glassQuiet += Math.Max(0, dt); sinceFall += Math.Max(0, dt); if (fall <= 0 && sinceFall > 6) encore = 0;
            if (fall > 0 && (quiet > 2.5f || quiet > 0.9f && (site == null || site.FallingMass < 0.015f * site.TotalMass))) EndFall();
            got += dueLater; dueLater = 0; return got;
        }
        bool ticking;
        void EndFall()
        {
            if (fall > S.BiggestFall) S.BiggestFall = fall;
            double share = comboTotal > 0 ? fall / comboTotal : 0; if (share > loudest) loudest = share;
            bool record = fallsToday > 0 && share > loudestBefore * 1.05 && share >= 0.03; loudestBefore = Math.Max(loudestBefore, share);
            if (record && Active("bookie")) { double v = ValueOf(CurrentJob) * 0.05; comboMoney += v; Earn(v); dueLater += v; }
            if (share >= 0.01) { fallsToday++; encore++; sinceFall = 0; if (DayId == "infants" && bounties < 10) { bounties++; double v = ValueOf(CurrentJob) * 0.02; dayMoney += v; Earn(v); dueLater += v; } }
            fall = 0; fallMoney = 0; quiet = 0;
        }

        void NoteKeepsake(int prop)
        {
            if (prop < 0 || prop >= Props.All.Length) return;
            string n = Props.All[prop].Name;
            if (!Props.All[prop].Keepsake && n != CurrentJob.Keepsake) return;
            if (found == "") found = n;
        }

        /// At the end of a day this much is as good as down: Kev does the stumps with a crowbar, so nobody spends a week chasing a doorstep.
        public const float NearEnough = 0.78f;
        /// Days past the first Friday, and on the small jobs of the first town three for every day after the second. A building that has been knocked about for more than a week gets tired: every blow does more and less of it has to come down. Nobody is ever stuck.
        public int DaysOver => S.Town == 0 && !S.Finished ? 3 * Math.Max(0, S.JobShifts - 1) : S.Today == Day.Overtime ? Math.Max(0, S.JobShifts - 5) : 0;
        float Near => Math.Max(0f, NearEnough - (Active("nightcrew") ? 0.11f : 0f) - 0.10f * DaysOver);

        public Tally EndShift(ISite site)
        {
            var job = CurrentJob; var t = new Tally(); double v = ValueOf(job);
            bool down = site != null && (site.IsDown || site.Down >= Near) && !TownDone;
            if (site != null) { Flush(site); if (down) { if (fall > 0) EndFall(); comboTotal = site.TotalMass; float b0 = biggest; Flush(site, true); biggest = b0; fall = 0; } }   // what is left standing at that point is swept up with the rest
            if (fall > 0) EndFall();
            for (int i = 0; i < tonnes.Length; i++) t.Tonnes += (float)tonnes[i];
            t.Rubble = rubble; t.Combo = comboMoney; t.BiggestFall = biggest;
            double photo = 0, dusk = DayDusk(site, v); if (dusk > 0) { dayMoney += dusk; Earn(dusk); }
            if (Active("photo") && biggest > 0 && comboTotal > 0) { photo = v * (Active("film") ? 1.05 : 0.35) * Math.Min(1, biggest / comboTotal); Earn(photo); }
            t.Sorting = sortMoney; t.Day = dayMoney; t.Combo += photo;
            t.Lines.Add(("Rubble, " + Tonnes(t.Tonnes), rubble));
            if (comboMoney > 0.5) t.Lines.Add(("Timber: " + Tonnes(biggest) + " in one go", comboMoney));
            if (sortMoney > 0.5) t.Lines.Add(("Sorting", sortMoney));
            if (dayMoney > 0.5) t.Lines.Add((Today != null && Today.Pays != "" ? Today.Pays : "Luck", dayMoney));
            if (photo > 0.5) t.Lines.Add(("The photographer", photo));
            if (found != "" && AddKeepsake(found)) t.KeepsakeFound = found;
            if (down)
            {
                t.JobDone = true; bool saturday = S.Today == Day.Overtime && S.JobShifts == 5 && Active("saturday"); t.OnTimeDone = S.Today <= Day.Friday || saturday; t.KeptIt = site.KeepIntact;
                if (t.OnTimeDone) { t.OnTime = job.Pay; Earn(t.OnTime); t.Lines.Add((saturday ? "Down by Saturday, which counts" : "Down " + (S.Today == Day.Friday ? "by" : "before") + " Friday", t.OnTime)); S.JobsOnTime++; }
                if (Active("clerk") && S.Today < Day.Friday) { double early = v * 0.09 * (Day.Friday - S.Today); t.OnTime += early; Earn(early); t.Lines.Add(("Days not needed: " + (Day.Friday - S.Today).ToString(CultureInfo.InvariantCulture), early)); }
                if (t.KeptIt)
                {
                    t.Keep = v * 0.18; Earn(t.Keep); t.Lines.Add((Cap(job.KeepNote == "" ? "it" : job.KeepNote) + (job.KeepNote.EndsWith("s", StringComparison.Ordinal) && !job.KeepNote.EndsWith("'s", StringComparison.Ordinal) ? " are" : " is") + " still there", t.Keep));
                    if (!S.Finished && !S.KeptThings.Contains(job.Id)) S.KeptThings.Add(job.Id);
                }
                // whatever was hidden inside always turns up
                if (!S.Finished && job.Keepsake != "" && AddKeepsake(job.Keepsake)) t.KeepsakeFound = job.Keepsake;
                S.JobsDone++; if (S.Finished) S.OvertimeLevel++;
            }
            if (t.KeepsakeFound != "")
            {
                t.Keepsake = v * 0.12 * (Active("auction") ? 3 : 1); Earn(t.Keepsake);
                t.Lines.Add(("Found: " + Nice(t.KeepsakeFound), t.Keepsake));
            }
            if (t.JobDone && Active("auction") && S.Keepsakes.Count > 0)
            {
                // the shelf goes on show, and everything on it earns its keep
                double show = v * 0.02 * Math.Min(20, S.Keepsakes.Count); t.Keepsake += show; Earn(show); t.Lines.Add(("The shelf, on show", show));
            }
            t.Total = t.Rubble + t.Combo + t.Sorting + t.OnTime + t.Keep + t.Keepsake + t.Day;
            S.TonnesEver += t.Tonnes; S.Shifts++; S.DaysWorked++; S.JobShifts++;
            if (biggest > S.BiggestFall) S.BiggestFall = biggest;
            lastJobDone = t.JobDone; lastOnTime = t.OnTimeDone;
            if (t.JobDone)
            {
                LastJob = job; S.Job = S.Finished ? 0 : S.Job + 1; S.Today = Day.Monday; S.JobDown = 0; S.JobShifts = 0; S.SiteSave = ""; S.MondayTwist = "";
            }
            else
            {
                if (site != null) S.JobDown = Clamp01(Math.Max(site.Down, baseline && site.TotalMass > 0 ? (float)(paidMass / site.TotalMass) : 0));
                if (S.Today == Day.Friday) { S.Today = Day.Overtime; PickTwist(); }
                else if (S.Today < Day.Friday) S.Today++;
            }
            BeginShift(); LastTally = t; return t;
        }
        bool lastJobDone, lastOnTime;

        bool AddKeepsake(string n) { if (n == "" || S.Keepsakes.Contains(n)) return false; S.Keepsakes.Add(n); return true; }
        static float Clamp01(float x) => x >= 0 ? Math.Min(1, x) : 0;
        static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        static string Tonnes(double t) => t.ToString(t < 10 ? "0.0" : "#,0", CultureInfo.InvariantCulture) + " tonnes";
        /// "rocking_horse" -> "a rocking horse"
        public static string Nice(string prop)
        {
            switch (prop) { case "bell_brass": return "a brass bell"; case "ships_wheel": return "a ship's wheel"; case "grandfather_clock": return "a grandfather clock"; case "cat_window": return "the cat's window"; case "neon_sign": return "a neon sign"; }
            string w = prop.Replace('_', ' '); return (w.Length > 0 && "aeiou".IndexOf(w[0]) >= 0 ? "an " : "a ") + w;
        }

        // ------------------------------------------------------------------ moving on
        public bool CanMove => !S.Finished && S.Town < YardTown && TownDone;
        /// The yard is flat and there is one more thing to put up.
        public bool FinaleReady => !S.Finished && S.Town == YardTown && TownDone;
        public bool InFinale => FinaleReady;
        /// After the credits, and again to skip ahead: endless buildings.
        public void StartOvertime() { S.FinalePieces = Math.Max(S.FinalePieces, FinaleTotal); S.Finished = true; S.OvertimeLevel++; S.Job = 0; S.Today = Day.Monday; S.JobDown = 0; S.JobShifts = 0; S.SiteSave = ""; S.MondayTwist = ""; BeginShift(); }

        public void Move(Station melt)
        {
            if (!CanMove) return;
            if (!Melted(melt) && melt < Station.Count) S.Melted.Add(melt);
            double left = S.Money / UpgradeBook.Scale[S.Town];
            S.Town++; S.Job = 0; S.Today = Day.Monday; S.JobDown = 0; S.JobShifts = 0; S.SiteSave = ""; S.MondayTwist = "";
            S.Money = UpgradeBook.Round((45 + Math.Min(60, Math.Max(0, left) * 0.5)) * UpgradeBook.Scale[S.Town]); S.MoneyThisTown = 0;
            // The old crane is scrap. Tools ride in the van; the steps go back to this town's head start, whether or not you had bought them.
            foreach (var i in infos)
            {
                bool step = i.Head < 9;
                if (step && i.Head > S.Town) { S.Owned.Remove(i.Def.Id); S.Off.Remove(i.Def.Id); }
                if (step && i.Head <= S.Town && !Has(i.Def.Id)) S.Owned.Add(i.Def.Id);
            }
            foreach (var i in infos) if (i.Def.Needs != "" && Has(i.Def.Id) && !Has(i.Def.Needs)) S.Owned.Add(i.Def.Needs);
            paid.Clear(); Reprice(); BeginShift();
        }
        /// What would come free with the crane in the next town.
        public List<UpgradeDef> HeadStart() { var l = new List<UpgradeDef>(); foreach (var i in infos) if (i.Head <= S.Town + 1) l.Add(i.Def); return l; }

        // ------------------------------------------------------------------ time away
        public const double AwayCap = 12 * 3600;
        sealed class Postcard { public string Text = "", A = "", B = ""; public string Twist = ""; }
        static readonly Postcard[] cards =
        {
            new Postcard { Text = "Mr Bickerstaff has been selling the shed off as firewood, a plank at a time, and has kept our half in a biscuit tin. It comes to {0}.", A = "Take the tin", B = "Let him hire us a bigger ball", Twist = "hire" },
            new Postcard { Text = "Tanner's Row had a street party on the bit where the row was. They passed a hat round for you. There is {0} in it, and a sausage roll.", A = "Take the hat", B = "Ask for two pairs of hands instead", Twist = "council" },
            new Postcard { Text = "Saltby has put a coin telescope where the Grand was. People pay to look at the gap. Your share is {0}.", A = "Take the coins", B = "Ask Mr Pell for longer hours with it", Twist = "lamp" },
            new Postcard { Text = "Cold Ash is selling bits of cooling tower as paperweights. They have posted us {0}, wrapped round one.", A = "Take the money", B = "Have the scouts bussed in to watch", Twist = "scouts" },
        };
        int postcard;

        public (string text, string choiceA, string choiceB) Away(long nowUtc)
        {
            long last = S.LastSeenUtc; S.LastSeenUtc = Math.Max(0, nowUtc);
            if (S.AwayMoney > 0 && S.AwayNote != "") return AwayCard();
            if (last <= 0 || nowUtc <= last || S.Town == 0 && S.JobsDone == 0) return ("", "", "");
            double secs = Math.Min(AwayCap, nowUtc - last);
            if (secs < 180) return ("", "", "");
            // A full night is worth about a building and a half at the going rate. Old towns pay more the more of them there are.
            double v = S.Finished ? overtimeOr(300000) : ValueOf(CurrentJob);
            double hours = secs / 3600, pay = v * (0.35 + 0.12 * Math.Min(S.Town, 5)) * (hours / 12) * 1.5;
            S.AwayMoney = UpgradeBook.Round(Math.Max(1, pay)); S.AwayNote = "card";
            return AwayCard();
            double overtimeOr(double d) => overtimeValue > 0 ? overtimeValue : d;
        }
        (string, string, string) AwayCard()
        {
            int n = Math.Max(1, Math.Min(S.Town, cards.Length)); postcard = (S.Shifts + S.Seed) % n;
            if (S.Finished) postcard = (S.Shifts + S.Seed) % cards.Length;
            var c = cards[postcard]; string b = c.B + (S.MondayTwist != "" ? " (it replaces this week's luck)" : "");
            return (string.Format(CultureInfo.InvariantCulture, c.Text, Money(S.AwayMoney)), c.A, b);
        }
        /// a = the money. b = help on this job until it is down, and a third of the money.
        public double TakeAway(bool a)
        {
            double m = S.AwayMoney; if (!(m > 0)) return 0;
            if (!a) { m = UpgradeBook.Round(m / 3); foreach (var t in Twists) if (t.Id == cards[postcard].Twist) S.MondayTwist = t.Text; }
            S.AwayMoney = 0; S.AwayNote = ""; Earn(m); return m;
        }
        /// £1,240 or £3.42 million. For anything that shows money.
        public static string Money(double v)
        {
            if (double.IsNaN(v) || v < 0) v = 0;
            if (v >= 1e12) return "£" + (v / 1e12).ToString("#,0.##", CultureInfo.InvariantCulture) + " trillion";
            if (v >= 1e9) return "£" + (v / 1e9).ToString("0.##", CultureInfo.InvariantCulture) + " billion";
            if (v >= 1e6) return "£" + (v / 1e6).ToString("0.##", CultureInfo.InvariantCulture) + " million";
            return "£" + Math.Floor(v).ToString("#,0", CultureInfo.InvariantCulture);
        }
    }
}
