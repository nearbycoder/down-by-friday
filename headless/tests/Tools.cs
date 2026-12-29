// Every tool in turn on a small house: does it do its part, and does nothing go wrong. How much a tool is worth in a week is fitted and tested in tests/pace.
using System;
using System.Linq;
using System.Text;
using DBF.Headless;
using DBF.Sim;

static class Tools
{
    static int[] count = new int[(int)Ev.Count];
    static float Go(string name, Blueprint bp, CraneSpec c, int secs, Func<int, Site, Bot, CraneInput> input, Func<Site, string> check, ref int failures)
    {
        Array.Clear(count, 0, count.Length); var s = new Site(bp, c, 5); var b = new Bot(s); string bad = null; double worst = 0; var sw = new System.Diagnostics.Stopwatch();
        try
        {
            for (int t = 0; t < secs * 60 && bad == null; t++)
            {
                var i = input(t, s, b); sw.Restart(); s.Step(in i); worst = Math.Max(worst, sw.Elapsed.TotalMilliseconds);
                foreach (var e in s.Events) count[(int)e.Kind]++; s.ClearEvents();
                for (int k = 0; k < s.BallCount; k++) { s.BallPose(k, out float x, out float y, out float a, out _); if (!(Math.Abs(x) < 300) || !(Math.Abs(y) < 300) || float.IsNaN(a)) bad = $"ball {k} at {x},{y} t={t}"; }
            }
            bad ??= check(s);
        }
        catch (Exception e) { bad = e.GetType().Name + " " + e.Message + " " + e.StackTrace?.Split('\n').FirstOrDefault(); }
        Console.WriteLine($"tool {name,-12} down {s.Down:0.00} worst {worst:0.0}ms  {string.Join(" ", count.Select((n, i) => n > 0 ? $"{(Ev)i}:{n}" : "").Where(q => q != ""))}{(bad != null ? "  FAIL " + bad : "")}");
        if (bad != null) failures++; return s.Down;
    }
    static CraneSpec Base() => new CraneSpec { TipHeight = 10, ChainMax = 8, ChainMin = 2, BallMass = 2.2f, BallRadius = .68f };
    public static void Run(ref int failures)
    {
        Func<int, Site, Bot, CraneInput> bot = (t, s, b) => b.Next(), still = (t, s, b) => default;
        string Down(Site s) => count[(int)Ev.Hit] > 3 && count[(int)Ev.Creak] + count[(int)Ev.Break] + count[(int)Ev.ChainTaut] > 0 ? null : "hardly touched it"; var bp = Handmade.Tower(3);
        CraneSpec c = Base(); c.AutoSwing = true; c.AutoSkill = .4f; Go("kev", bp, c, 60, (t, s, b) => new CraneInput { Idle = true }, s => count[(int)Ev.Hit] > 3 ? null : "Kev never hits it", ref failures);
        c = Base(); c.Spikes = true; c.CrackSpread = .4f; Go("spikes", bp, c, 40, bot, Down, ref failures);
        c = Base(); c.ExtraBalls = 2; c.ChainMax = 5; Go("three balls", bp, c, 40, bot, Down, ref failures);
        c = Base(); c.Chain = ChainKind.Bungee; Go("bungee", bp, c, 60, bot, Down, ref failures);
        c = Base(); c.Chain = ChainKind.Bar; Go("bar", bp, c, 40, bot, Down, ref failures);
        c = Base(); c.ChainCuts = true; Go("saw chain", bp, c, 40, bot, Down, ref failures);
        c = Base(); c.CanSlip = true; Go("slip", bp, c, 40, (t, s, b) => { var i = b.Next(); i.Action = t % 300 > 240; return i; }, s => count[(int)Ev.Slip] > 2 && count[(int)Ev.Catch] > 1 ? null : "never let go or never came back", ref failures);
        c = Base(); c.Ball = BallKind.Piano; Go("piano", bp, c, 40, bot, Down, ref failures);
        c = Base(); c.Ball = BallKind.Bell; c.CrackSpread = .6f; Go("bell", bp, c, 40, bot, s => count[(int)Ev.Bell] > 0 ? null : "no bell", ref failures);
        c = Base(); c.Ball = BallKind.Furnace; Go("furnace", bp, c, 40, bot, Down, ref failures);
        c = Base(); c.Ball = BallKind.Magnet; Go("magnet", Steel(), c, 40, bot, s => { for (int i = 0; i < s.BlockCount; i++) if ((s.Blocks[i].Flags & BlockFlags.Glued) != 0) return null; return "nothing stuck"; }, ref failures);
        c = Base(); c.Thumper = true; Go("thumper", bp, c, 40, (t, s, b) => new CraneInput { Thump = t % 200 == 100 }, s => count[(int)Ev.Thump] > 5 ? null : "the ground did not care", ref failures);
        c = Base(); c.Dynamite = 3; Go("dynamite", bp, c, 12, (t, s, b) => new CraneInput { PlaceDynamite = t == 30 || t == 40 || t == 50, DynX = t == 30 ? 0 : t == 40 ? 3 : 6, DynY = 1, LightFuse = t == 90 }, s => count[(int)Ev.Boom] == 3 ? null : "damp", ref failures);
        c = Base(); c.Goose = true; Go("goose", bp, c, 60, (t, s, b) => new CraneInput { SendGoose = t % 400 == 60, GooseX = 0, GooseY = 1 }, s => count[(int)Ev.Honk] > 3 ? null : "the goose is no use", ref failures);
        c = Base(); c.Sweepers = 3; Go("sweepers", bp, c, 60, bot, Down, ref failures);
        c = Base(); c.ExtraBalls = 3; c.ChainMax = 4; c.Spikes = c.CanSlip = c.ChainCuts = c.Thumper = c.Goose = c.Winch = true; c.Dynamite = 9; c.Ball = BallKind.Furnace; c.Flywheel = 1; c.Sweepers = 4; c.TipSpeed = 13; c.TipAccel = 26;
        var rnd = new Random(3); Go("everything", Handmade.Tower(8, 12), c, 60, (t, s, b) => { var i = b.Next(); if (rnd.Next(80) == 0) i.PlaceDynamite = true; i.DynX = rnd.Next(12); i.DynY = rnd.Next(20); i.LightFuse = rnd.Next(200) == 0; i.Thump = rnd.Next(100) == 0; i.Action = t % 400 > 300; i.SendGoose = rnd.Next(500) == 0; i.GooseX = 3; i.GooseY = 3; return i; }, Down, ref failures);
    }
    static Blueprint Steel()
    {
        var bp = Handmade.Tower(2); for (int i = 0; i < bp.Blocks.Count; i++) { var b = bp.Blocks[i]; if (b.Mat == Mat.Brick) { b.Mat = Mat.Iron; b.Mass = 0; bp.Blocks[i] = b; } } bp.BondScale = .15f; bp.SafetyFactor = 1.2f; return bp;
    }
}
