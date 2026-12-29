// Contact sheets of a scripted hand at work, over several shifts, with the crane of the week.
//   pace sheet endhouse out.png [--hand r|c] [--seed 1] [--n 16] [--shifts 6] [--from s --to s] [--cols 4] [--w 420] [--stress] [--view x0,y0,x1,y1] [--big] (--big: the seconds round the biggest falls)
using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using DBF.Sim; using DBF.Shot;
static class Sheet
{
    public static int Go(string[] a, Func<string, int, float, CraneSpec> kitFor)
    {
        string O(string k, string d) { int i = Array.IndexOf(a, "--" + k); return i < 0 ? d : i + 1 < a.Length && !a[i + 1].StartsWith("--") ? a[i + 1] : "1"; } float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        string id = a[1]; bool reader = O("hand", "r") == "r"; int seed = int.Parse(O("seed", "1")), n = int.Parse(O("n", "16")), shifts = int.Parse(O("shifts", "8")), cols = int.Parse(O("cols", "4"));
        (Site, Blueprint, Hand) Make() { var bp0 = Blueprints.Build(id, 1); return (new Site(bp0, kitFor(id, 0, reader ? 1 : .6f), seed), bp0, new Hand(reader, seed)); }
        // first pass: when does what come down
        var (s, bp, h) = Make(); var falls = new List<(float t, float m)>(); float last = 0, acc = 0, t0 = 0, end = 0; int tick = 0; var days = "";
        void Step(Site q, Hand hand) { int day = tick / 4200; if (tick % 4200 == 0 && tick > 0) { q.ClearRubble(); q.Crane = kitFor(id, day, reader ? 1 : .6f); } q.Step(hand.Next(q)); q.ClearEvents(); tick++; }
        while (tick < shifts * 4200 && !s.IsDown) { Step(s, h); float d = s.DownMass - last; last = s.DownMass; if (d > 0) { if (acc == 0) t0 = tick / 60f; acc += d; } if (tick % 90 == 0) { if (acc > s.TotalMass * .02f) falls.Add((t0, acc / s.TotalMass)); acc = 0; } if (tick % 4200 == 0) days += s.Down.ToString("0.00") + " "; }
        end = tick / 60f; Console.WriteLine($"{id} {(reader ? "reader" : "careless")} #{seed}: {(s.IsDown ? "down" : "up")} after {end:0} s ({end / 70:0.0} shifts)  {days}\n  falls: " + string.Join("  ", falls.Select(f => $"{f.t:0}s {f.m:0.00}")));
        float from = F(O("from", "0")), to = F(O("to", (end + 4).ToString(CultureInfo.InvariantCulture))); float[] at = Enumerable.Range(0, n).Select(k => from + (to - from) * k / Math.Max(1, n - 1)).ToArray();
        if (O("big", "0") == "1") { var top = falls.OrderByDescending(f => f.m).Take(Math.Max(1, n / cols)).OrderBy(f => f.t).ToList(); at = top.SelectMany(f => Enumerable.Range(0, cols).Select(k => f.t - .4f + k * 3.2f / cols)).ToArray(); }
        int rows = (at.Length + cols - 1) / cols, W = int.Parse(O("w", "420")) * 2; float x0 = -7, y0 = -.8f, x1 = bp.Width + 8, y1 = bp.Height + 1.5f; if (O("view", "") != "") { var q = O("view", "").Split(',').Select(F).ToArray(); x0 = q[0]; y0 = q[1]; x1 = q[2]; y1 = q[3]; } int H = (int)(W * (y1 - y0) / (x1 - x0)) & ~1; var cv = new Canvas(cols * W, rows * H);
        (s, bp, h) = Make(); tick = 0; for (int f = 0; f < at.Length; f++) { while (tick < at[f] * 60) Step(s, h); Program.Draw(cv, s, f % cols * W, f / cols * H, W, H, x0, y0, x1, y1, O("stress", "0") == "1"); if (O("say", "0") == "1") { s.BallPose(0, out float bx, out float by, out _, out _); Console.WriteLine($"  {at[f]:0.0}s down {s.Down:0.00} ball {bx:0.0},{by:0.0} tip {s.TipX:0.0} chain {s.ChainLength:0.0} {h.Say(s)}"); } }
        cv.Save(a[2]); return 0;
    }
}
