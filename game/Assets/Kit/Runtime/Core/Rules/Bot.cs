using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Kit {
    /// <summary>How a pretend player behaves. Careful, Sloppy and Idle are the three every game must please; add your own.</summary>
    public class BotPlayer
    {
        public string Name; /// <summary>How well the verb is played, 0 to 1. Scale the yield of the verb by it.</summary>
        public double Skill = 1; /// <summary>The share of the time a hand is on the verb at all.</summary>
        public double Busy = 1; /// <summary>Seconds between looks at the shop.</summary>
        public double ShopEvery = 2; /// <summary>True buys what pays back soonest, false buys whatever it can.</summary>
        public bool Clever = true;
        /// <summary>Plays this long, then goes away for that long. 0 never leaves. Time away goes to BotGame.Away.</summary>
        public double PlayFor, AwayFor;
        public static BotPlayer Careful => new() { Name = "careful", Skill = .9, Busy = .95, ShopEvery = 2 };
        public static BotPlayer Sloppy => new() { Name = "sloppy", Skill = .45, Busy = .6, ShopEvery = 12, Clever = false };
        public static BotPlayer Idle => new() { Name = "idle", Skill = .3, Busy = .15, ShopEvery = 20, Clever = false, PlayFor = 120, AwayFor = 900 };
        public static BotPlayer[] All => new[] { Careful, Sloppy, Idle };
    }
     /// <summary>One thing that can be bought now or soon. List what the player can see, including what is still too dear.</summary>
    public struct BotBuy
    {
        public string Id; public double Price; public bool CanPay; public Action Buy; /// <summary>How much it adds to income per second, as well as you can tell. The careful player divides price by it.</summary>
        public double Gain; /// <summary>Bought before anything else: story steps, new areas, the ending.</summary>
        public bool First;
        public BotBuy(string id, double price, bool canPay, Action buy, double gain = 0, bool first = false) { Id = id; Price = price; CanPay = canPay; Buy = buy; Gain = gain; First = first; }
    }
     /// <summary>
    /// Wrap your rules in one of these and tools/balance.sh plays the whole game in a second or two. Needs a constructor without arguments.
    /// </summary>
    public abstract class BotGame
    {
        public virtual string Title => GetType().Name;
        public abstract void New(ulong seed);
        /// <summary>Run the rules for dt seconds. `verb` is 0 when nobody is playing, otherwise the skill of the player this step.</summary>
        public abstract void Step(double dt, double verb);
        public abstract IEnumerable<BotBuy> Shop();
        public abstract bool Ended { get; }
        /// <summary>Everything that must stay finite: money, income, multipliers, positions.</summary>
        public abstract IEnumerable<(string name, double value)> Numbers();
        /// <summary>Money per second right now, the verb included. Optional: it lets the careful player save up for a First item instead of buying things that would only delay it.</summary>
        public virtual double Income => 0;
        /// <summary>Pay out time away.</summary>
        public virtual void Away(double seconds) { for (double t = 0; t < seconds; t += 1) Step(1, 0); }
        /// <summary>Called each time the player looks at the shop: prestige, choices, sending helpers. Return a name when something happened, otherwise null.</summary>
        public virtual string Decide(BotPlayer p, double now) => null;
        /// <summary>A number that goes up when there is something new: acts, areas, finds. A rise counts as something to do.</summary>
        public virtual double Progress => 0;
        /// <summary>Shown in the report every ten minutes.</summary>
        public virtual string Say() => "";
        public virtual double StepSize => .1;
         // What makes a run fail. Override to be stricter.
        public virtual double LongestGap => 240; public virtual double MaxHours => 12; public virtual double MinHours => 0; public virtual double FirstBuyWithin => 60;
    }
     public class BotReport
    {
        public string Game, Player; public double Seconds, PlayedSeconds, EndAt = -1, Gap, GapAt; public string GapAfter = "start"; public readonly List<(double at, string what, double price)> Buys = new(); public readonly List<(double at, string text)> Notes = new(); public readonly List<string> Wrong = new(); public bool Good => Wrong.Count == 0;
        /// <summary>Longest first: the stretches with nothing to buy and nothing new.</summary>
        public readonly List<(double len, double at, string after)> Gaps = new();
        public string Text(bool all = false)
        {
            var b = new StringBuilder(); b.AppendLine($"== {Game}, {Player} player: {(Good ? "PASS" : "FAIL")}"); b.AppendLine($"   ending       {(EndAt < 0 ? "never reached" : Big.Time(EndAt) + $" of play ({Big.Time(Seconds)} by the clock)")}"); b.AppendLine($"   bought       {Buys.Count}, first at {(Buys.Count > 0 ? Big.Time(Buys[0].at) : "never")}"); b.AppendLine($"   longest gap  {Big.Time(Gap)} from {Big.Time(GapAt)}, after {GapAfter}");
            foreach (var g in Gaps.Skip(1).Take(4)) b.AppendLine($"   other gap    {Big.Time(g.len)} from {Big.Time(g.at)}, after {g.after}"); foreach (var w in Wrong) b.AppendLine("   WRONG        " + w); if (!all) return b.ToString();
            var seen = new HashSet<string>(); foreach (var (at, what, price) in Buys) if (seen.Add(what)) b.AppendLine($"   {Big.Time(at),9}  {what} ({Big.Text(price, BigStyle.Suffix)})"); foreach (var (at, t) in Notes) b.AppendLine($"   {Big.Time(at),9}  -- {t}"); return b.ToString();
        }
    }
     public static class Bot
    {
        /// <summary>Plays until the ending or MaxHours of play. Times in the report are seconds of play, without time away.</summary>
        public static BotReport Play(BotGame g, BotPlayer p, ulong seed = 1)
        {
            var r = new BotReport { Game = g.Title, Player = p.Name }; var rng = new Rng(seed, 99); double t = 0, wall = 0, shop = 0, verbLeft = 0, last = 0, session = 0, dt = g.StepSize, note = 600, progress; bool busy = false; string after = "start"; long n = 0; g.New(seed); progress = g.Progress;
            void Useful(string what) { double len = t - last; if (len > 20) r.Gaps.Add((len, last, after)); if (len > r.Gap) { r.Gap = len; r.GapAt = last; r.GapAfter = after; } last = t; after = what; }
            bool Finite() { foreach (var (name, v) in g.Numbers()) if (!Big.Ok(v)) { r.Wrong.Add($"{name} is {v} at {Big.Time(t)}"); return false; } return true; }
            try
            {
                while (!g.Ended && t < g.MaxHours * 3600)
                {
                    // Hands come and go in bursts of a few seconds, in the right proportion.
                    if ((verbLeft -= dt) <= 0) { busy = rng.Chance(p.Busy); verbLeft = rng.Range(2.0, 8.0); }
                    g.Step(dt, busy ? p.Skill : 0); t += dt; wall += dt; session += dt; if ((++n & 15) == 0 && !Finite()) break; if (g.Progress > progress) { progress = g.Progress; Useful("progress " + Big.Text(progress, BigStyle.Suffix, 1)); r.Notes.Add((t, "progress " + Big.Text(progress, BigStyle.Suffix, 1))); }
                    if ((shop -= dt) <= 0)
                    {
                        shop = p.ShopEvery; for (int k = 0; k < 500; k++)
                        {
                            var can = g.Shop().Where(x => x.CanPay).ToList(); if (can.Count == 0) break; var b = can.FirstOrDefault(x => x.First); if (b.Buy == null) b = p.Clever ? Best(g.Shop().ToList(), can, g.Income) : rng.Pick(can); if (b.Buy == null) break;
                            if (!Big.Ok(b.Price) || b.Price < 0) r.Wrong.Add($"{b.Id} costs {b.Price}"); b.Buy(); r.Buys.Add((t, b.Id, b.Price)); Useful(b.Id); if (g.Ended || !p.Clever && rng.Chance(.3)) break; if (k == 499) r.Notes.Add((t, "still buying after 500 in one look")); if (r.Buys.Count > 200000) break;
                        }
                        var d = g.Decide(p, t); if (d != null) { r.Notes.Add((t, d)); Useful(d); }
                    }
                    if (t >= note) { note += 600; var s = g.Say(); if (!string.IsNullOrEmpty(s)) r.Notes.Add((t, s)); }
                    if (p.AwayFor > 0 && session >= p.PlayFor) { session = 0; g.Away(p.AwayFor); wall += p.AwayFor; shop = 0; if (!Finite()) break; }
                }
            }
            catch (Exception e) { r.Wrong.Add($"threw at {Big.Time(t)}: {e.GetType().Name}: {e.Message} {e.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}"); }
            Finite(); if (r.Wrong.Count > 1) { var u = r.Wrong.Distinct().Take(8).ToList(); r.Wrong.Clear(); r.Wrong.AddRange(u); } Useful("the end"); r.Seconds = wall; r.PlayedSeconds = t; r.Gaps.Sort((a, b) => b.len.CompareTo(a.len)); if (g.Ended) r.EndAt = t; else r.Wrong.Add($"no ending after {Big.Time(t)} of play");
            if (r.Gap > g.LongestGap) r.Wrong.Add($"nothing to do for {Big.Time(r.Gap)} from {Big.Time(r.GapAt)}, after {r.GapAfter} (limit {Big.Time(g.LongestGap)})"); if (r.EndAt >= 0 && r.EndAt < g.MinHours * 3600) r.Wrong.Add($"over too soon, wanted {g.MinHours} h"); if (r.Buys.Count == 0 || p.Clever && r.Buys[0].at > g.FirstBuyWithin) r.Wrong.Add($"first purchase later than {g.FirstBuyWithin} s"); return r;
        }
        // Soonest payback. If something dearer pays back twice as fast and is close, wait for it (returns an empty BotBuy).
        static BotBuy Best(List<BotBuy> all, List<BotBuy> can, double income)
        { double Pay(BotBuy b) => b.Gain > 0 ? b.Price / b.Gain : 1e30 + b.Price; var best = can.OrderBy(Pay).First();
            // Saving for a new act: do not spend on what would only make it later.
            var goal = all.FirstOrDefault(b => b.First); if (goal.Buy != null && income > 0 && best.Gain > 0 && Pay(best) > goal.Price / income) return default;
            var want = all.Where(b => !b.CanPay && b.Gain > 0).OrderBy(Pay).FirstOrDefault(); if (want.Buy != null && best.Gain > 0 && Pay(want) * 2 < Pay(best) && want.Price < best.Price * 4) return default; return best;
        }
    } }
