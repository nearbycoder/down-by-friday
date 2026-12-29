// Draws a site as a contact sheet, so anybody can look at a collapse without opening Unity.
//   shot --bp <id|tower3|chimney> --out x.png [--at 0,1,2,...] or [--from 0 --to 12 --n 12] [--input bot|kev|none|script] [--seed 1] [--cols 4] [--w 420]
//        [--view x0,y0,x1,y1] [--ball r,mass] [--tip h] [--chain max] [--set name=value,...] [--stress]
//   script: "t:x;t:x..." moves the pointer to world x at time t (straight lines between). --cut "x0,y0,x1,y1@t" removes the blocks in that box.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DBF.Headless;
using DBF.Sim;

namespace DBF.Shot
{
    static class Program
    {
        static readonly float[][] Col = {
            new[]{.62f,.30f,.22f}, new[]{.86f,.82f,.74f}, new[]{.70f,.50f,.28f}, new[]{.60f,.61f,.60f}, new[]{.36f,.42f,.50f}, new[]{.60f,.82f,.86f},
            new[]{.38f,.38f,.46f}, new[]{.72f,.68f,.58f}, new[]{.40f,.62f,.42f}, new[]{.25f,.25f,.28f}, new[]{.90f,.88f,.90f} };
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        public static int Main(string[] a)
        {
            var o = new Dictionary<string, string>();
            for (int i = 0; i < a.Length; i++) if (a[i].StartsWith("--")) o[a[i][2..]] = i + 1 < a.Length && !a[i + 1].StartsWith("--") ? a[++i] : "1";
            string G(string k, string d) => o.TryGetValue(k, out var v) ? v : d;
            string id = G("bp", "tower3"); int seed = int.Parse(G("seed", "1"));
            Blueprint bp = Make(id, seed); if (bp == null) { Console.WriteLine("no such blueprint: " + id + "\n" + string.Join(" ", Blueprints.Ids)); return 1; }
            var crane = new CraneSpec();
            if (o.ContainsKey("ball")) { var q = o["ball"].Split(','); crane.BallRadius = F(q[0]); crane.BallMass = F(q[1]); }
            if (o.ContainsKey("tip")) crane.TipHeight = F(o["tip"]); if (o.ContainsKey("chain")) crane.ChainMax = F(o["chain"]);
            if (o.ContainsKey("set")) foreach (var kv in o["set"].Split(',')) { var q = kv.Split('='); var f = typeof(CraneSpec).GetField(q[0]); f.SetValue(crane, f.FieldType == typeof(bool) ? q[1] != "0" && q[1] != "false" : f.FieldType == typeof(int) ? int.Parse(q[1]) : f.FieldType.IsEnum ? Enum.Parse(f.FieldType, q[1]) : (object)F(q[1])); }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var s = new Site(bp, crane, seed); double build = sw.Elapsed.TotalMilliseconds;
            float[] at = o.ContainsKey("at") ? o["at"].Split(',').Select(F).ToArray() : Enumerable.Range(0, int.Parse(G("n", "12"))).Select(k => F(G("from", "0")) + k * (F(G("to", "12")) - F(G("from", "0"))) / Math.Max(1, int.Parse(G("n", "12")) - 1)).ToArray();
            int cols = int.Parse(G("cols", "4")), rows = (at.Length + cols - 1) / cols, W = int.Parse(G("w", "420")) * 2;
            float x0 = -8, y0 = -.8f, x1 = bp.Width + 8, y1 = Math.Max(bp.Height + 2, crane.TipHeight + .5f);
            if (o.ContainsKey("view")) { var q = o["view"].Split(',').Select(F).ToArray(); x0 = q[0]; y0 = q[1]; x1 = q[2]; y1 = q[3]; }
            int Hh = (int)(W * (y1 - y0) / (x1 - x0)) & ~1; var cv = new Canvas(cols * W, rows * Hh);
            string input = G("input", "bot"); var bot = new Bot(s); var ev = new int[(int)Ev.Count]; double worst = 0, total = 0; int steps = 0, tickNo = 0, maxAwake = 0;
            var log = o.ContainsKey("log");
            for (int f = 0; f < at.Length; f++)
            {
                while (tickNo < at[f] * 60)
                {
                    CraneInput inp = default; float t = tickNo / 60f;
                    if (input == "bot") inp = bot.Next(); else if (input == "kev") inp.Idle = true; else if (input == "none") inp.Drive = 0; else Script(input, t, ref inp);
                    if (o.ContainsKey("cut")) { var q = o["cut"].Split('@'); if (tickNo == (int)(F(q[1]) * 60)) { var r = q[0].Split(',').Select(F).ToArray(); s.CutBox(r[0], r[1], r[2], r[3]); } }
                    if (o.ContainsKey("act")) foreach (var z in o["act"].Split(';')) { var q = z.Split('@'); float tt = F(q[1]); if (q[0].StartsWith("hold") ? t >= tt && t < tt + 1 : tickNo == (int)(tt * 60)) { var r = q[0].Split(','); switch (r[0]) { case "hold": inp.Action = true; break; case "thump": inp.Thump = true; break; case "dyn": inp.PlaceDynamite = true; inp.DynX = F(r[1]); inp.DynY = F(r[2]); break; case "fuse": inp.LightFuse = true; break; case "goose": inp.SendGoose = true; inp.GooseX = F(r[1]); inp.GooseY = F(r[2]); break; } } }
                    sw.Restart(); s.Step(in inp); double ms = sw.Elapsed.TotalMilliseconds; if (tickNo > 60) { worst = Math.Max(worst, ms); } total += ms; steps++; tickNo++; maxAwake = Math.Max(maxAwake, s.ActiveBodies);
                    foreach (var e in s.Events) { ev[(int)e.Kind]++; if (log && e.Kind != Ev.Creak && e.Kind != Ev.Break && e.Kind != Ev.Thud && e.Kind != Ev.Glass && e.Kind != Ev.Spark) Console.WriteLine($"{t:0.00} {e.Kind} {e.Mat} mag {e.Mag:0.0} at {e.X:0.0},{e.Y:0.0}"); }
                    s.ClearEvents();
                }
                if (o.ContainsKey("stress")) { float mr = 0; int me = -1; for (int e = 0; e < s.BondCount; e++) if (s.Bonds[e].Alive && s.Blocks[s.Bonds[e].A].Body == Site.Stand && s.Bonds[e].R > mr) { mr = s.Bonds[e].R; me = e; } if (me >= 0) Console.WriteLine($"{at[f]:0.0}s worst joint {mr:0.00} at {s.Bonds[me].X:0.0},{s.Bonds[me].Y:0.0} St {s.Bonds[me].St:0} Sc {s.Bonds[me].Sc:0} Ss {s.Bonds[me].Ss:0} L {s.Bonds[me].L:0.00}"); }
                Draw(cv, s, f % cols * W, f / cols * Hh, W, Hh, x0, y0, x1, y1, o.ContainsKey("stress"));
            }
            cv.Save(G("out", "shot.png"));
            Console.WriteLine($"{id}: blocks {bp.Blocks.Count} bonds {s.BondCount} mass {s.TotalMass:0} t, build {build:0} ms, step avg {total / Math.Max(1, steps):0.00} worst {worst:0.0} ms, awake max {maxAwake}, down {s.Down:0.00} isDown {s.IsDown}, patched {s.Patched}, blocks now {s.BlockCount}, bodies {s.BodyCount}");
            Console.WriteLine(string.Join(" ", ev.Select((n, i) => n > 0 ? $"{(Ev)i}:{n}" : "").Where(q => q != "")));
            return 0;
        }
        public static Blueprint Make(string id, int seed)
        {
            if (id.StartsWith("tower") && int.TryParse(id[5..], out int n)) return Handmade.Tower(n); if (id == "stack") return Handmade.Chimney();
            return Array.IndexOf(Blueprints.Ids, id) >= 0 || id.StartsWith("overtime") ? Blueprints.Build(id, seed) : null;
        }
        static void Script(string s, float t, ref CraneInput inp)
        {
            float pt = 0, px = float.NaN; inp.HasTarget = true;
            foreach (var k in s.Split(';')) { var q = k.Split(':'); float kt = F(q[0]), kx = F(q[1]); if (kt >= t) { inp.TargetX = float.IsNaN(px) ? kx : px + (kx - px) * (t - pt) / Math.Max(.001f, kt - pt); inp.TargetY = 1.5f; return; } pt = kt; px = kx; }
            inp.TargetX = px; inp.TargetY = 1.5f;
        }
        internal static void Draw(Canvas c, Site s, int ox, int oy, int W, int H, float x0, float y0, float x1, float y1, bool stress)
        {
            float k = W / (x1 - x0); int cx1 = ox + W - 4, cy1 = oy + H - 4; float X(float x) => ox + (x - x0) * k; float Y(float y) => oy + H - (y - y0) * k;
            for (int y = oy; y < cy1; y++) { float f = (float)(y - oy) / H; c.Rect(ox, y, cx1, y + 1, .93f - .10f * f, .90f - .12f * f, .84f - .16f * f); }
            foreach (var r in s.Rooms) if (r.Health > 0) { float l = r.Lit ? 1.05f : .7f; Span<float> q = stackalloc float[] { X(r.X), Y(r.Y), X(r.X + r.W), Y(r.Y), X(r.X + r.W), Y(r.Y + r.H), X(r.X), Y(r.Y + r.H) }; c.Poly(q, .80f * l, .72f * l, .58f * l, .8f * r.Health, ox, oy, cx1, cy1); }
            c.Rect(ox, (int)Y(0), cx1, cy1, .33f, .34f, .30f);
            var b = s.Blocks; Span<float> p = stackalloc float[8];
            for (int i = 0; i < s.BlockCount; i++)
            {
                if ((b[i].Flags & BlockFlags.Gone) != 0) continue; s.WorldPose(i, out float x, out float y, out float a); float cs = MathF.Cos(a), sn = MathF.Sin(a);
                var col = Col[(int)b[i].Mat]; float v = .9f + (b[i].Seed % 97) / 97f * .2f, r = col[0] * v, g = col[1] * v, bl = col[2] * v;
                if ((b[i].Flags & BlockFlags.Baked) != 0) { r = r * .8f + .05f; g = g * .8f + .05f; bl = bl * .8f + .05f; }
                if ((b[i].Flags & BlockFlags.Hot) != 0) { r = 1; g = .5f; bl = .1f; }
                if ((b[i].Flags & BlockFlags.Keep) != 0) { r = .2f; g = .7f; bl = .9f; }
                if (b[i].Prop >= 0 && Props.All[b[i].Prop].Keepsake) { r = .95f; g = .75f; bl = .1f; }
                float t = b[i].Stress; r += (1 - r) * t; g += (.1f - g) * t; bl += (.1f - bl) * t;
                for (int pass = 0; pass < 2; pass++)
                {
                    float hx = b[i].Hx - pass * .8f / k, hy = b[i].Hy - pass * .8f / k; if (hx <= 0 || hy <= 0) continue;
                    p[0] = X(x + cs * hx - sn * hy); p[1] = Y(y + sn * hx + cs * hy); p[2] = X(x - cs * hx - sn * hy); p[3] = Y(y - sn * hx + cs * hy); p[4] = X(x - cs * hx + sn * hy); p[5] = Y(y - sn * hx - cs * hy); p[6] = X(x + cs * hx + sn * hy); p[7] = Y(y + sn * hx - cs * hy);
                    float d = pass == 0 ? .45f : 1 - .35f * b[i].Damage; c.Poly(p, r * d, g * d, bl * d, 1, ox, oy, cx1, cy1);
                }
            }
            if (stress) for (int e = 0; e < s.BondCount; e++) { ref var o = ref s.Bonds[e]; if (!o.Alive || b[o.A].Body != Site.Stand) continue; float t = Math.Clamp(o.R, 0, 1.5f) / 1.5f; float tx = -o.Ny * o.L / 2, ty = o.Nx * o.L / 2; c.Line(X(o.X - tx), Y(o.Y - ty), X(o.X + tx), Y(o.Y + ty), 3, t, 1 - t, .1f, ox, oy, cx1, cy1); }
            float ax = s.TipX, ay = s.TipY;
            for (int i = 0; i < s.BallCount; i++) { s.BallPose(i, out float x, out float y, out _, out float r); if (!(s.Slipped && i == 0)) c.Line(X(ax), Y(ay), X(x), Y(y), 3, .15f, .15f, .15f, ox, oy, cx1, cy1); ax = x; ay = y; c.Disc(X(x), Y(y), r * k, .22f, .22f, .25f, ox, oy, cx1, cy1); }
            c.Line(X(s.TipX - 7), Y(0), X(s.TipX), Y(s.TipY), 5, .85f, .55f, .1f, ox, oy, cx1, cy1);
            foreach (var d in s.Sticks) c.Disc(X(d.X), Y(d.Y), 6, .9f, .1f, .1f, ox, oy, cx1, cy1);
            s.GoosePose(out bool pr, out float gx, out float gy, out _, out _); if (pr) c.Disc(X(gx), Y(gy + .3f), .3f * k, 1, 1, 1, ox, oy, cx1, cy1);
            c.Rect(ox, oy, ox + (int)((W - 4) * s.Down), oy + 8, .85f, .3f, .2f);
        }
    }
}
