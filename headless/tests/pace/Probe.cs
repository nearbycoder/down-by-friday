// Take one box out of a building and print what the joints think of it.  pace probe garage 0,3.1,.4,3.4 [n]
using System; using System.Globalization; using System.Linq; using DBF.Sim;
static class Probe
{
    public static int Go(string[] a)
    {
        var r = a[2].Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); var bp = Blueprints.Build(a[1], 1); var c = new CraneSpec { TipHeight = 60 }; var s = new Site(bp, c, 3); int steps = a.Length > 3 ? int.Parse(a[3]) : 90;
        void Worst(string when, int n) { var q = Enumerable.Range(0, s.BondCount).Where(e => s.Bonds[e].Alive && s.Blocks[s.Bonds[e].A].Body == Site.Stand).OrderByDescending(e => s.Bonds[e].R).Take(n); foreach (var e in q) { ref var b = ref s.Bonds[e]; Console.WriteLine($"  {when} R {b.R:0.00} at {b.X:0.00},{b.Y:0.00} n {b.Nx:0.0},{b.Ny:0.0} L {b.L:0.00} {s.Blocks[b.A].Mat}-{(b.B >= 0 ? s.Blocks[b.B].Mat.ToString() : "ground")} St {b.St:0} Sc {b.Sc:0} Ss {b.Ss:0} Hp {b.Hp:0.00} {s.Explain(e)}"); } }
        for (int i = 0; i < 20; i++) s.Step(new CraneInput()); Worst("before", 3); s.ClearEvents();
        for (int i = 0; i < s.BlockCount; i++) if (s.Blocks[i].Body == Site.Stand && s.Blocks[i].Lx >= r[0] && s.Blocks[i].Lx <= r[2] && s.Blocks[i].Ly >= r[1] && s.Blocks[i].Ly <= r[3]) Console.WriteLine($"  cut {s.Blocks[i].Mat} {s.Blocks[i].Mass:0.00} t at {s.Blocks[i].Lx:0.00},{s.Blocks[i].Ly:0.00} carries {s.Carries(i):0.0} t, {s.SwingsLeft(i):0.0} swings");
        s.CutBox(r[0], r[1], r[2], r[3]);
        for (int i = 0; i < steps; i++) { s.Step(new CraneInput()); if (i == 1 || i == 3 || i % 15 == 14) Worst("t" + (i / 60f).ToString("0.00"), 4); foreach (var e in s.Events) if (e.Kind == Ev.Release) Console.WriteLine($"   {i / 60f:0.00} release {e.Mat} {e.Mag:0.00} t at {e.X:0.0},{e.Y:0.0}"); s.ClearEvents(); }
        Console.WriteLine($"down {s.Down:0.000}"); return 0;
    }
}
