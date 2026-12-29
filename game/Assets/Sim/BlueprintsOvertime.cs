// Work without end: a new building every time, made of wings in any style from any town, a little bigger than the last.
using System;
using System.Collections.Generic;

namespace DBF.Sim
{
    public static partial class Blueprints
    {
        public static Blueprint Overtime(int level, int seed)
        {
            // whoever gets here owns the whole workshop: a good swing is worth 1200 kJ
            var p = DrawOvertime(level, seed).P; p.Swing = 1200; p.Hits = 3.5f + .16f * Math.Min(Math.Max(1, level), 24); p.Spread = 1.2f; return p;
        }

        static readonly string[] OtHome = { "floral*:bed,chair", "stripe:wardrobe,chair", "damask*:sofa,floor_lamp", "nursery:bed", "tile*:bathtub,toilet", "tile:cooker,sink,chair", "p1*:table+telly,armchair", "p2:bed", "p3*:armchair,floor_lamp", "stripe*:table,chair,chair", "bare:crate,barrel", "damask:bookcase,armchair" };
        static readonly string[] OtWork = { "office*:desk,chair,plant", "office:filing_cabinet,desk", "office*:server,server", "p2*:sofa,plant", "office*:control_desk", "bare*:boiler,barrel", "bare:crate+crate,barrel", "p4*:arcade,arcade", "tile:toilet,sink", "p1*:vending,table", "office*:desk+telly,chair" };

        internal static Bld DrawOvertime(int level, int seed)
        {
            level = Math.Max(1, level); var b = new Bld("overtime", seed * 131 + level * 7919); for (int i = 0; i < 9; i++) b.Next();
            float grow = MathF.Min(level, 24); float width = 8f + grow * 1.25f + b.Rand(-1.5f, 1.5f); int wings = Math.Clamp(1 + (int)(grow / 4) + b.Pick(2), 1, 5); float tall = 6.5f + grow * 1.9f; float budget = 260 + grow * 38;
            while (width / wings < 5.2f && wings > 1) wings--;
            var ws = new float[wings]; float sum = 0; for (int i = 0; i < wings; i++) { ws[i] = b.Rand(.75f, 1.3f); sum += ws[i]; }
            float x = 0; int hero = b.Pick(wings);
            for (int i = 0; i < wings; i++)
            {
                float w = MathF.Round(width * ws[i] / sum * 10) / 10; float h = i == hero ? tall : tall * b.Rand(.35f, .8f);
                Wing(b, x, w, h, i == 0, i == wings - 1, i == hero, budget * (i == hero ? .5f : .5f / Math.Max(1, wings - 1)) + (wings == 1 ? budget * .5f : 0)); x += w;
            }
            { var k = b.Pick(("bench", "the bench"), ("tree", "the tree"), ("phone_box", "the phone box"), ("statue", "the statue"), ("bus_shelter", "the bus shelter"), ("flower_bed", "the flower bed"), ("cat_window", "the cat's window")); b.Keep(k.Item1, x + 3.6f + b.Rand(0, 1.5f), 0, k.Item2); }
            return b.DoneBld(x, -11, x + 10 + MathF.Min(tall * .2f, 8));
        }

        static void Wing(Bld b, float x0, float w, float h, bool first, bool last, bool hero, float budget)
        {
            int style = b.Pick(6); // 0 red brick house, 1 stock brick works, 2 white seaside, 3 concrete, 4 steel and glass, 5 stone
            Mat wall = style <= 2 ? Bk : style == 3 ? Co : style == 4 ? St : Sn; byte sk = (byte)(style <= 2 ? style : 0); Mat fl = style == 0 || style == 2 && h < 12 ? Ti : Co; var life = style == 1 || style >= 3 ? OtWork : OtHome; float ow = style == 5 ? .6f : .45f;
            b.LintelMat = style == 2 || style == 3 ? Co : Sn; b.FrameSkin = (byte)b.Pick(1, 1, 2); float fh = b.Rand(2.9f, 3.5f), th = fl == Ti ? .27f : .33f; int floors = Math.Max(1, (int)MathF.Round(h / fh)); int bays = Math.Clamp((int)MathF.Round(w / 3.7f), 1, 6);
            float per = 2 * 5 + bays * 3 + w / 1.4f + bays * 2; if (floors * per > budget) { b.Piece = 1.9f; } else b.Piece = 1.45f; float course = floors * per > budget ? 1.15f : .8f;
            float y = 0; float ground = floors > 2 ? fh + b.Rand(.6f, 1.4f) : fh; bool columns = floors > 2 && b.R01() < .6f; float lean = 0;
            for (int f = 0; f < floors; f++)
            {
                float hh = f == 0 ? ground : fh; var ws = new List<Wl>(); char eo = first ? (f == 0 ? 's' : 'w') : '.', el = last ? (f == 0 ? 'd' : 'w') : (b.R01() < .3f ? 'd' : '.');
                bool glassy = style == 4; if (glassy) { ws.Add(first ? new Wl(x0, .14f, Gl, 0, 'g') : new Wl(x0, .3f, St, 0, 'c')); } else ws.Add(new Wl(x0, ow, wall, sk, eo, first ? -1 : 0, course));
                for (int i = 1; i < bays; i++)
                {
                    float c = x0 + w * i / bays + (columns && f == 0 || glassy ? 0 : ((f + i) % 2 - .5f) * .5f);
                    if (glassy) ws.Add(Col(c, St, .3f)); else if (columns && f == 0) ws.Add(style == 5 || style == 2 ? Col(c, Ma, .5f) : Col(c, Fe, .24f)); else if (bays > 3 && i == bays / 2) ws.Add(new Wl(c - .17f, .34f, wall == St ? Bk : wall, sk, 'd', 0, course)); else ws.Add(Stud(c, (byte)(1 + b.Pick(3))));
                }
                if (glassy) ws.Add(last ? new Wl(x0 + w - .14f, .14f, Gl, 0, 'g') : new Wl(x0 + w - .3f, .3f, St, 0, 'c')); else ws.Add(new Wl(x0 + w - ow, ow, wall, sk, el, last ? 1 : 0, course));
                var rs = new string[ws.Count - 1]; for (int i = 0; i < rs.Length; i++) rs[i] = life[b.Pick(life.Length)];
                b.Level(y, hh, th, ws.ToArray(), fl, 0, rs); y += hh; lean += 0;
                if (last && f > 0 && f < floors - 1 && b.R01() < .3f && !glassy) { b.Slab(Co, x0 + w, x0 + w + .9f, y - hh, .2f, 0, 0, 1.6f, 1f); b.Rail(x0 + w + .02f, x0 + w + .88f, y - hh, .9f); }
                b.Pipe(ws[b.Pick(ws.Count)].C, y - hh * .6f);
            }
            // a hat
            int hat = style == 0 ? b.Pick(0, 0, 1) : style == 4 ? b.Pick(3, 4) : b.Pick(1, 2, 3, 4, 5); if (w < 5 && hat == 4) hat = 1; if (w > 13 && (hat == 0 || hat == 2)) hat = 4; float in0 = x0 + ow, in1 = x0 + w - ow;
            switch (hat)
            {
                case 0: { var r = Bld.RoofSpec.House(Tl, (byte)b.Pick(2)); r.OverL = first ? .3f : 0; r.OverR = last ? .3f : 0; r.Attic = "bare:crate|"; r.PieceT = 1.4f; b.Gable(x0, x0 + w, y, MathF.Min(w * .36f, 3.4f), r); break; }
                case 1: { b.Parapet(wall == St ? Co : wall, x0 + (first ? 0 : .06f), .4f, y, .9f, sk); b.Parapet(wall == St ? Co : wall, x0 + w - .4f - (last ? 0 : .06f), .4f, y, .9f, sk); if (w > 4) b.Chimney(x0 + w * b.Rand(.35f, .65f), .9f, y, y + b.Rand(1.8f, 3.4f), sk, 3); break; }
                case 2: { float r = MathF.Min(w * .5f - .3f, 5.5f), dh = r * .85f, xc = x0 + w / 2; int n = r > 3 ? 11 : 7; float t = r > 3 ? .22f : .16f; float top = b.Dome(style == 5 ? St : Fe, xc, y, r, dh, n, t); b.Slices(y, y + dh * .95f, .34f, q => xc - r * MathF.Sqrt(MathF.Max(0, 1 - (q - y) * (q - y) / (dh * dh))), q => xc + r * MathF.Sqrt(MathF.Max(0, 1 - (q - y) * (q - y) / (dh * dh))), Skins.Paint2, true); b.Post(St, xc, .22f, y, Bld.UnderDome(xc, y, r, dh, n, t, xc, .22f) - Bld.Bite, 1.6f, 0, .25f); b.Box(Fe, xc - .12f, top, xc + .12f, top + .25f, 0, 0, .15f); b.Box(Fe, xc - .05f, top + .25f, xc + .05f, top + 1.6f, 0, 0, .05f); b.Box(Ti, xc + .05f, top + 1.0f, xc + .95f, top + 1.55f, 0, 1, .03f); break; }
                case 3: { if (w > 4.2f) { float c = x0 + w * b.Rand(.4f, .6f), tw = MathF.Min(1.6f, w * .3f); b.Tank(c - tw, c + tw, y, b.Rand(.9f, 2.2f), b.Rand(1.3f, 2.2f)); } if (w > 7.5f) b.Rail(x0 + .1f, x0 + 1.4f, y); break; }
                case 4: { float a = x0 + .5f, z = x0 + w - .5f, sy = y + 1.3f; int n = Math.Max(2, (int)MathF.Round((z - a) / 2.6f)); var legs = new List<float>(); for (int i = 0; i <= n; i++) { float lx = a + .2f + (z - a - .4f) * i / n; legs.Add(lx); b.Post(St, lx, .2f, y, sy, 1.6f, 1, .4f); } for (int i = 0; i < n; i++) b.Brace(St, legs[i] + .1f, y + .25f, legs[i + 1] - .1f, sy - .25f, .12f, 'v', 'v', 1, .3f); b.Slab(St, a, z, sy + .25f, .25f, 1, 0, .5f, 2.2f, legs.ToArray()); int lt = Math.Max(2, (int)((z - a) / 1.5f)); float lw = (z - a) / lt, lh = MathF.Min(2.6f, .9f + h * .06f); for (int i = 0; i < lt; i++) if (b.R01() > .12f) b.Box(St, a + lw * i + .08f, sy + .25f, a + lw * (i + 1) - .08f, sy + .25f + lh, Lit, 0, .3f); break; }
                default: { b.Post(St, x0 + w * .5f, .3f, y, y + MathF.Min(3 + h * .15f, 8), 1.8f, 0, .2f); b.Parapet(wall == St ? Co : wall, x0 + (first ? 0 : .06f), .4f, y, .7f, sk); b.Parapet(wall == St ? Co : wall, x0 + w - .4f - (last ? 0 : .06f), .4f, y, .7f, sk); break; }
            }
        }
    }
}
