// Checks every blueprint and draws them. Usage: draw [ids...] [--out dir] [--seed n] [--overtime n] [--check]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DBF.Sim;

namespace DBF.Draw
{
    static class Program
    {
        static int Main(string[] args)
        {
            string outDir = "../../scratch/buildings/out"; int seed = 1, overtime = 0; bool check = false; var ids = new List<string>();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--out") outDir = args[++i]; else if (args[i] == "--seed") seed = int.Parse(args[++i]);
                else if (args[i] == "--overtime") overtime = int.Parse(args[++i]); else if (args[i] == "--check") check = true; else ids.Add(args[i]);
            }
            if (ids.Count == 0 && overtime == 0) ids.AddRange(Blueprints.Ids);
            Directory.CreateDirectory(outDir); int bad = 0; var jobs = new List<(string, Bld)>();
            foreach (var id in ids) jobs.Add((id, Blueprints.Draw(id, seed)));
            for (int k = 1; k <= overtime; k++) jobs.Add(("overtime" + k, Blueprints.DrawOvertime(k, seed)));
            Console.WriteLine($"{"id",-12}{"blocks",7}{"struct",7}{"props",6}{"rooms",6}{"pipes",6}{"tonnes",9}{"width",7}{"height",8}  keepsake, keep");
            foreach (var (id, b) in jobs)
            {
                var p = b.P; var err = Check(id, p); int st = p.Blocks.Count(x => x.Prop < 0);
                Console.WriteLine($"{id,-12}{p.Blocks.Count,7}{st,7}{p.Blocks.Count - st,6}{p.Rooms.Count,6}{p.Pipes.Count,6}{p.Blocks.Sum(x => x.Mass),9:0.0}{p.Width,7:0.0}{p.Height,8:0.0}  {Blueprints.Keepsake(id)}, {p.KeepNote}");
                foreach (var e in err.Take(12)) Console.WriteLine("    ! " + e); if (err.Count > 12) Console.WriteLine($"    ! ... {err.Count - 12} more");
                foreach (var n in b.Notes.Take(12)) Console.WriteLine("    . " + n);
                bad += err.Count;
            }
            if (!check) Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 5 }, j =>
            {
                string svg = Path.Combine(outDir, j.Item1 + ".svg"), png = Path.Combine(outDir, j.Item1 + ".png"); File.WriteAllText(svg, Svg(j.Item1, j.Item2.P));
                var pr = Process.Start(new ProcessStartInfo("rsvg-convert", $"\"{svg}\" -o \"{png}\"") { UseShellExecute = false }); pr.WaitForExit();
            });
            Console.WriteLine(bad == 0 ? "all sound" : bad + " problems"); return bad == 0 ? 0 : 1;
        }

        // ------------------------------------------------ checks
        struct V { public float X, Y; public V(float x, float y) { X = x; Y = y; } }
        static V[] Corners(in Block b)
        {
            float c = MathF.Cos(b.La), s = MathF.Sin(b.La); var r = new V[4]; int i = 0;
            foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { float x = sx * b.Hx, y = sy * b.Hy; r[i++] = new V(b.Lx + x * c - y * s, b.Ly + x * s + y * c); }
            return r;
        }
        /// Largest separation over the four face axes. Negative = how deep they overlap.
        static float Sep(in Block a, in Block b)
        {
            float best = float.MinValue; float dx = b.Lx - a.Lx, dy = b.Ly - a.Ly;
            for (int k = 0; k < 4; k++)
            {
                float an = (k < 2 ? a.La : b.La) + (k & 1) * MathF.PI / 2, ax = MathF.Cos(an), ay = MathF.Sin(an);
                float ra = a.Hx * MathF.Abs(MathF.Cos(a.La - an)) + a.Hy * MathF.Abs(MathF.Sin(a.La - an)), rb = b.Hx * MathF.Abs(MathF.Cos(b.La - an)) + b.Hy * MathF.Abs(MathF.Sin(b.La - an));
                best = MathF.Max(best, MathF.Abs(dx * ax + dy * ay) - ra - rb);
            }
            return best;
        }
        static string Name(Block b, int i) => $"#{i} {(b.Prop >= 0 ? Props.All[b.Prop].Name : b.Mat.ToString())} at {b.Lx:0.00},{b.Ly:0.00} ({b.Hx * 2:0.00}x{b.Hy * 2:0.00}{(b.La != 0 ? " a" + b.La.ToString("0.00") : "")})";
        public static List<string> Check(string id, Blueprint p)
        {
            var err = new List<string>(); var B = p.Blocks; int n = B.Count; var adj = new List<int>[n]; for (int i = 0; i < n; i++) adj[i] = new List<int>();
            var order = Enumerable.Range(0, n).OrderBy(i => B[i].Lx - R(B[i])).ToArray(); float R(Block b) => MathF.Sqrt(b.Hx * b.Hx + b.Hy * b.Hy);
            for (int a = 0; a < n; a++) for (int c = a + 1; c < n; c++)
                {
                    int i = order[a], j = order[c]; var x = B[i]; var y = B[j]; if (y.Lx - R(y) > x.Lx + R(x) + .02f) break; if (MathF.Abs(x.Ly - y.Ly) > R(x) + R(y) + .02f) continue;
                    float s = Sep(x, y); bool sl = x.La != 0 || y.La != 0; float ok = sl && x.Prop < 0 && y.Prop < 0 ? .075f : .0012f;
                    if (s < -ok) err.Add($"overlap {-s:0.000}: {Name(x, i)} / {Name(y, j)}");
                    if (x.Prop >= 0 && (x.Flags & BlockFlags.Loose) != 0 || y.Prop >= 0 && (y.Flags & BlockFlags.Loose) != 0) continue;
                    if (s > (sl ? .012f : .0012f)) continue;
                    if (!sl) { float ox = MathF.Min(x.Lx + x.Hx, y.Lx + y.Hx) - MathF.Max(x.Lx - x.Hx, y.Lx - y.Hx), oy = MathF.Min(x.Ly + x.Hy, y.Ly + y.Hy) - MathF.Max(x.Ly - x.Hy, y.Ly - y.Hy); if (MathF.Max(ox, oy) < .055f) continue; }
                    adj[i].Add(j); adj[j].Add(i);
                }
            var seen = new bool[n]; var q = new Queue<int>(); for (int i = 0; i < n; i++) if ((B[i].Flags & BlockFlags.Anchor) != 0) { seen[i] = true; q.Enqueue(i); }
            while (q.Count > 0) foreach (int j in adj[q.Dequeue()]) if (!seen[j]) { seen[j] = true; q.Enqueue(j); }
            for (int i = 0; i < n; i++)
            {
                var b = B[i]; if (b.Hx < .015f || b.Hy < .015f) err.Add("sliver " + Name(b, i)); if (float.IsNaN(b.Lx + b.Ly + b.La + b.Hx + b.Hy)) err.Add("NaN " + Name(b, i));
                if ((b.Flags & BlockFlags.Loose) == 0) { if (!seen[i]) err.Add("floating " + Name(b, i)); continue; }
                float bot = b.Ly - b.Hy; if (bot < .002f) { if (bot < -.002f) err.Add("sunk " + Name(b, i)); continue; }
                float cover = 0, l = b.Lx, r = b.Lx; for (int j = 0; j < n; j++) { var o = B[j]; if (j == i || o.La != 0) continue; if (MathF.Abs(o.Ly + o.Hy - bot) > .003f) continue; float x0 = MathF.Max(o.Lx - o.Hx, b.Lx - b.Hx), x1 = MathF.Min(o.Lx + o.Hx, b.Lx + b.Hx); if (x1 > x0) { cover += x1 - x0; l = MathF.Min(l, x0); r = MathF.Max(r, x1); } }
                if (cover < b.Hx * .5f || l > b.Lx - b.Hx * .2f || r < b.Lx + b.Hx * .2f) err.Add($"not resting ({cover:0.00}) " + Name(b, i));
            }
            string k = Blueprints.Keepsake(id); if (k != "") { int c = B.Count(b => b.Prop >= 0 && Props.All[b.Prop].Name == k); if (c != 1) err.Add($"keepsake {k}: {c} of them"); }
            foreach (var g in B.Where(b => b.Prop >= 0 && Props.All[b.Prop].Keepsake && Props.All[b.Prop].Name != k)) err.Add("stray keepsake " + Props.All[g.Prop].Name);
            if (id.StartsWith("overtime") == false && B.Count(b => (b.Flags & BlockFlags.Keep) != 0) == 0) err.Add("nothing to keep");
            return err;
        }

        // ------------------------------------------------ picture
        static readonly string[] Room = { "#d9cfbd", "#d8a7a0", "#a9b98c", "#8c3d4a", "#a9cfe0", "#cfe9e6", "#c9ccc4", "#8d8274", "#e0b45c", "#6fa7a0", "#d98e6a", "#7d8fb5" };
        static string Fill(in Block b)
        {
            bool lit = (b.Flags & BlockFlags.Lit) != 0;
            switch (b.Mat)
            {
                case Mat.Brick: return new[] { "#a4513c", "#b99a5e", "#d8d3c8" }[b.Skin % 3];
                case Mat.Plaster: return "#e8e0d0"; case Mat.Timber: return lit ? "#ffcf5a" : new[] { "#9a6b3c", "#4f7f78", "#6d3f22" }[b.Skin % 3];
                case Mat.Concrete: return b.Skin == 1 ? "#85857e" : "#a8a8a0"; case Mat.Steel: return lit ? "#ff5f8a" : new[] { "#3f5a78", "#8a4a26", "#8f9aa5" }[b.Skin % 3];
                case Mat.Glass: return lit ? "#ffd978" : b.Skin == 1 ? "#58b7a9" : "#a8d8ea"; case Mat.Tile: return new[] { "#c0603a", "#4a5566", "#38332f" }[b.Skin % 3];
                case Mat.Stone: return b.Skin == 1 ? "#2c2a2e" : "#cbbf9f"; case Mat.Iron: return "#2b2f36"; case Mat.Marble: return "#efe6e4"; default: return "#ff9d2e";
            }
        }
        static string Svg(string id, Blueprint p)
        {
            float x0 = -4, x1 = p.Width + 4, y1 = p.Height + 1.5f; foreach (var b in p.Blocks) { x0 = MathF.Min(x0, b.Lx - b.Hx - .5f); x1 = MathF.Max(x1, b.Lx + b.Hx + .5f); y1 = MathF.Max(y1, b.Ly + b.Hy + .5f); }
            float w = x1 - x0, h = y1 + 1, s = MathF.Min(1500 / w, 1300 / h); s = MathF.Min(s, 110);
            var o = new StringBuilder(); var ci = CultureInfo.InvariantCulture; string F(float v) => v.ToString("0.###", ci);
            o.Append($"<svg xmlns='http://www.w3.org/2000/svg' width='{F(w * s)}' height='{F(h * s)}' viewBox='{F(x0)} {F(-y1)} {F(w)} {F(h)}' font-family='DejaVu Sans'><rect x='{F(x0)}' y='{F(-y1)}' width='{F(w)}' height='{F(h)}' fill='#b9c7d3'/><rect x='{F(x0)}' y='0' width='{F(w)}' height='1' fill='#4c4a3f'/>");
            foreach (var r in p.Rooms) { o.Append($"<rect x='{F(r.X)}' y='{F(-r.Y - r.H)}' width='{F(r.W)}' height='{F(r.H)}' fill='{Room[r.Skin % Room.Length]}' opacity='{(r.Lit ? "1" : ".62")}'/>"); if (r.Lit) o.Append($"<circle cx='{F(r.LampX)}' cy='{F(-r.LampY)}' r='.14' fill='#fff3b0' stroke='#e0a020' stroke-width='.04'/>"); }
            float lw = MathF.Max(.012f, .7f / s);
            foreach (var b in p.Blocks)
            {
                bool keep = (b.Flags & BlockFlags.Keep) != 0, ks = b.Prop >= 0 && Props.All[b.Prop].Name == Blueprints.Keepsake(id);
                string t = $"transform='translate({F(b.Lx)} {F(-b.Ly)}) rotate({F(-b.La * 57.29578f)})'";
                o.Append($"<rect {t} x='{F(-b.Hx)}' y='{F(-b.Hy)}' width='{F(b.Hx * 2)}' height='{F(b.Hy * 2)}' fill='{(keep ? "#5fd06a" : ks ? "#ff3ec8" : Fill(b))}' {(b.Mat == Mat.Glass ? "opacity='.8'" : "")} stroke='#1c1a18' stroke-width='{F(lw)}' {(b.Prop >= 0 ? "rx='.08'" : "")}/>");
                if (b.Prop >= 0) { string nm = Props.All[b.Prop].Name.Replace('_', ' '); float fs = MathF.Min(.3f, MathF.Max(b.Hx, b.Hy) * 2 * .95f / (nm.Length * .62f)); bool up = b.Hy > b.Hx * 1.3f; o.Append($"<text transform='translate({F(b.Lx)} {F(-b.Ly)}) rotate({(up ? -90 : 0)})' x='0' y='{F(fs * .35f)}' font-size='{F(fs)}' text-anchor='middle' fill='#201812'>{nm}</text>"); }
            }
            foreach (var q in p.Pipes) o.Append($"<circle cx='{F(q.X)}' cy='{F(-q.Y)}' r='.12' fill='#1e90ff' stroke='#fff' stroke-width='.03'/>");
            float ft = h * .022f; o.Append($"<text x='{F(x0 + ft * .5f)}' y='{F(-y1 + ft * 1.3f)}' font-size='{F(ft)}' fill='#111'>{id}  {p.Blocks.Count} blocks  {p.Width:0.0} x {p.Height:0.0} m</text></svg>");
            return o.ToString();
        }
    }
}
