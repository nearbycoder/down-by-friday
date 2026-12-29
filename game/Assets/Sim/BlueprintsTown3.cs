// Cold Ash Works: brick stacks, black steel, wet concrete.
using System;
using System.Collections.Generic;

namespace DBF.Sim
{
    public static partial class Blueprints
    {
        static void Gatehouse(Bld b)
        {
            // a clock room over the road. One end sits on a proper lodge, the other on a single slim pier.
            const float W = 10.6f; b.Sills = false; float g = 4.4f; float px = W - 1.0f;
            // the lodge, two low storeys
            var lo = L(Ext(0, -1, 0, 'w'), Ext(3.35f, 1, 0, 'd')); b.LintelMat = Mat.Stone;
            b.Level(0, g, .4f, lo, Co, 0, "p2*:desk,time_clock,chair");
            // the slim pier with an iron collar half way up
            b.Stack(Bk, px, .7f, 0, 2.0f, .5f, 0); b.Box(Fe, px - .08f, 2.0f, px + .78f, 2.14f, 0, 0, 2.05f); b.Stack(Bk, px, .7f, 2.14f, g - .4f, .5f, 0);
            // two girders across the road and the floor on them
            b.Slab(St, 3.8f, W + .1f, g, .4f, 1, Flr, 2f, 1.9f, px + .35f);
            b.Brace(St, px, g - 1.5f, px - 1.1f, g - .4f, .16f, 'v', 'h', 1, 1.6f); b.Brace(St, 3.8f, g - 1.5f, 4.9f, g - .4f, .16f, 'v', 'h', 1, 1.6f);
            // the room above
            var up = L(Ext(0, -1, 0, 'w'), Ext(3.35f, 0, 0, 'd', .45f), Stud(6.6f, Skins.Paint2), Ext(W - .45f - .1f, 1, 0, 'w'));
            b.Level(g, 2.9f, .27f, up, Ti, 0, "office*:filing_cabinet,desk", "p2*:table,chair,chair", "office:bookcase,filing_cabinet");
            float y = g + 2.9f; var r = Bld.RoofSpec.House(Tl, 1); r.OverL = .35f; r.OverR = 0; r.Attic = "bare:|"; float cx = 5.6f;
            // clock turret in the middle, a pitched roof each side of it
            b.Gable(0, cx - .9f, y, 1.7f, r); r.OverL = 0; r.OverR = .35f; b.Gable(cx + .9f, W - .1f, y, 1.7f, r);
            b.Stack(Bk, cx - .9f, .4f, y, y + 2.6f, .65f, 0); b.Stack(Bk, cx + .5f, .4f, y, y + 2.6f, .65f, 0); b.Box(Co, cx - 1.0f, y + 2.6f, cx + 1.0f, y + 2.85f, Flr); b.RoomAt(cx - .5f, y, cx + .5f, y + 2.6f, Skins.Office, true);
            b.Box(Ti, cx - .7f, y + 2.85f, cx + .7f, y + 4.25f, Lit, 1, .8f); b.Box(Sn, cx - .9f, y + 4.25f, cx + .9f, y + 4.45f, 0, 0, 1f);
            b.Brace(Tl, cx - .8f, y + 4.45f, cx - .05f, y + 5.3f, .12f, 'h', 'x', 1, 1f); b.Brace(Tl, cx + .8f, y + 4.45f, cx + .05f, y + 5.3f, .12f, 'h', 'x', 1, 1f); b.Post(Fe, cx, .1f, y + 4.45f, y + 6.3f, 1f, 0, .1f);
            b.Pipe(3.6f, 1.2f); b.Pipe(px + .3f, 3f);
            b.Keep("bus_shelter", W + 3.6f, 0, "the bus shelter");
            b.Done(W, -11, 22);
        }

        static void TallChimney(Bld b)
        {
            // thirty metres of brick with a hole down the middle. Take a bite low on one side and it walks that way.
            const float H = 31f, xc = 3.0f; float half(float y) => 2.75f - 1.35f * MathF.Min(1, y / H) + (y < 3.2f ? .25f : 0); float thick(float y) => y < 3.2f ? 1.25f : 1.0f - .5f * y / H;
            int n = 32; float h = H / n; float yb = 0; var bands = new List<float>();
            for (int i = 0; i < n; i++)
            {
                float y = i * h, ro = half(y + h * .5f), t = thick(y + h * .5f); bool band = i > 2 && i % 4 == 3;
                float y0 = yb, y1 = y + h; if (band) { b.Slab(Fe, xc - ro - .06f, xc + ro + .06f, y0 + .1f, .1f, 1, 0, 2.05f, 9f, xc - ro + t, xc + ro - t); y0 += .1f; bands.Add(y0); }
                foreach (int s in new[] { -1, 1 })
                {
                    float a = s < 0 ? xc - ro : xc + ro - t;
                    if (t >= .8f) { float cut = (i & 1) == 0 ? .4f : .6f; b.Box(Bk, a, y0, a + t * cut, y1, 0, (byte)(i % 9 == 8 ? 1 : 0)); b.Box(Bk, a + t * cut, y0, a + t, y1, 0, (byte)(i % 9 == 8 ? 1 : 0)); }
                    else b.Box(Bk, a, y0, a + t, y1, 0, (byte)(i > n - 4 || i % 9 == 8 ? 1 : 0));
                }
                yb = y1;
            }
            // crown
            float rt = half(H); b.Slab(Sn, xc - rt - .25f, xc + rt + .25f, H + .3f, .3f, 0, 0, 2.2f, 1.2f); foreach (int s in new[] { -1, 1 }) { b.Box(Bk, xc + s * (rt - .05f) - .3f, H + .3f, xc + s * (rt - .05f) + .3f, H + 1.0f, 0, 1); b.Box(Sn, xc + s * (rt - .05f) - .38f, H + 1.0f, xc + s * (rt - .05f) + .38f, H + 1.2f); }
            b.Box(Fe, xc + rt - .1f, H + 1.2f, xc + rt - .02f, H + 3.0f, 0, 0, .06f);
            b.Slices(0, H - .02f, 1.2f, q => xc - half(q) + thick(q), q => xc + half(q) - thick(q), Skins.Bare);
            // somebody has been going up there with a telescope
            b.Put("telescope", xc, bands[bands.Count - 1]);
            // the boiler house at its foot, with a flue into the stack
            float x0 = xc + 3.0f, x1 = x0 + 5.6f; var ws = L(Ext(x0 + .1f, -1, 0, '.'), Ext(x1 - .45f, 1, 0, 'd')); b.Wall(ws[0], 0, 3.0f); b.Wall(ws[1], 0, 3.0f);
            b.Fill(x0 + .55f, x1 - .45f, 0, 3.0f, "bare*:boiler,boiler,armchair,barrel"); b.Slab(St, x0 + .1f, x1, 3.2f, .2f, 1, Flr, 2f, 1.5f); b.Box(Fe, xc + 3.0f, 2.2f, x0 + .1f, 2.9f, 0, 0, .6f);
            var r = Bld.RoofSpec.House(Tl, 1); r.OverL = 0; r.Attic = "bare:|crate"; b.Gable(x0 + .1f, x1, 3.2f, 1.5f, r);
            b.Pipe(x1 - .2f, .8f); b.Pipe(x0 + .3f, 1.5f);
            b.Keep("statue", x1 + 5.5f, 0, "the statue");
            b.Done(x1, -11, 26, 2.4f);
        }

        static void Bunker(Bld b)
        {
            // three thousand sacks of coal held over your head by four legs
            const float W = 18.5f; const byte coal = 1; float[] cx = { .5f, 5.7f, 10.9f }; float yb = 5.2f, y1 = 13.0f, w = .6f; b.LintelMat = Co;
            foreach (var x in cx) { b.Stack(Co, x - .4f, .8f, 0, yb - .35f, .95f, 1, .8f); b.Stack(Co, x - w / 2, w, yb, y1, .95f, 0); }
            b.Slab(Co, cx[0] - .4f, cx[2] + .4f, yb, .35f, 1, Flr, 2f, 1.5f, cx[1]);
            for (int k = 0; k < 2; k++)
            {
                float a = cx[k] + w / 2, z = cx[k + 1] - w / 2, m = (a + z) / 2;
                b.Brace(Co, a, yb + 2.0f, m - .35f, yb, .3f, 'v', 'h', 0, 2f, 1.5f); b.Brace(Co, z, yb + 2.0f, m + .35f, yb, .3f, 'v', 'h', 0, 2f, 1.5f);
                b.RoomAt(a, yb, z, y1, Skins.Bare, false);
                // the coal
                float cy = yb; int row = 0;
                while (cy < y1 - (k == 0 ? 1.7f : 3.4f))
                {
                    float open = MathF.Min(1f, (cy - yb) / 2.0f), wL = MathF.Min(z - m, .02f + (z - m) * open - (open < 1 ? .33f : 0)), ch = .9f; if (cy < yb + .5f) { ch = .8f; wL = .24f; }
                    if (wL > .2f) { float l = m - wL, rr = m + wL; int c = Math.Max(1, (int)MathF.Round((rr - l) / 1.0f)); if (c > 1 && (row & 1) == 1) c++; for (int j = 0; j < c; j++) b.Box(Sn, l + (rr - l) * j / c, cy, l + (rr - l) * (j + 1) / c, cy + ch, 0, coal, 1.9f); }
                    cy += ch; row++;
                }
            }
            // the loading floor on top, with a cabin
            b.Slab(Co, cx[0] - w / 2 - .4f, cx[2] + w / 2 + .4f, y1 + .3f, .3f, 0, Flr, 2f, 1.5f, cx[0], cx[1], cx[2]); float t = y1 + .3f;
            var ws = L(Ext(1.2f, -1, 0, 'w', .34f), Stud(4.2f, Skins.Office), Ext(7.2f, 1, 0, 'd', .34f)); b.Level(t, 2.7f, .2f, ws, St, 1, "office*:control_desk", "bare*:safe,chair"); b.Slab(Tl, 1.0f, 7.75f, t + 2.8f, .1f, 2, 0, 2.1f, 1.6f);
            b.Rail(cx[0] - .6f, 1.15f, t); b.Tank(2.2f, 4.6f, t + 2.8f, .8f, 1.5f);
            // the conveyor coming up from the yard, on a trestle
            float hx = cx[2] - .9f, hy = t + 3.2f, fx = W + 1.3f, fy = 0; b.Post(St, hx, .22f, t, hy, 1.6f, 1, 1f); b.Post(St, cx[2] + .3f, .22f, t, hy + .02f - 2.0f * .0f - (cx[2] + .3f - hx) * (hy - fy) / (fx - hx) - .02f, 1.4f, 1, 1f);
            float sl = (hy - fy) / (fx - hx); b.Slope(St, hx - .2f, hy + .2f * sl - Bld.Bite, fx, fy - Bld.Bite + .0f, .34f, 1.75f, 1, 0, 1.2f); b.Slope(St, hx + .6f, hy - .6f * sl - Bld.Bite, fx - 2.4f, fy + 2.4f * sl - Bld.Bite, .12f, 1.75f, 0, 1.3f, 1.2f);
            for (int i = 0; i < 4; i++) { float x = hx + 1.3f + i * 1.75f, yy = hy - (x - hx) * sl; float an = -MathF.Atan(sl), nx = -MathF.Sin(an), ny = MathF.Cos(an); b.Obb(St, x + nx * (.34f + .48f), yy - Bld.Bite + ny * (.34f + .48f), .12f, .96f, an, 0, 0, .9f); }
            foreach (float x in new[] { 13.6f, 16.3f }) { float top = hy - (x + .13f - hx) * sl + Bld.Bite; b.Post(St, x, .26f, 0, top, 1.7f, 1, 1f); }
            b.Brace(St, 13.73f, .6f, 16.17f, 3.1f, .12f, 'v', 'v', 1, .5f); b.Slab(St, 13.73f, 16.17f, 3.7f, .16f, 1, 0, .8f, 2.6f);
            // what grew underneath
            b.Fill(cx[0] + .4f, cx[1] - .4f, 0, yb - .35f, "!:barrel,crate+crate,_,crate"); b.Fill(cx[1] + .4f, cx[2] - .4f, 0, yb - .35f, "!:lawnmower,_,barrel,barrel");
            b.Pipe(cx[1], 2.4f); b.Pipe(cx[2], 1.2f);
            b.Keep("bench", W + 4.5f, 0, "the bench");
            b.Done(W, -11, 30);
        }

        static void Turbine(Bld b)
        {
            // one enormous room. The roof is a set of long trusses, the walls are mostly window, and there is a crane indoors.
            const float W = 36f, hx = 25.5f, yt = 13.2f; b.LintelMat = Co; float cw = .5f;
            // main columns, with a brick skirt and tall glazing outside the left one
            b.Post(St, .75f, cw, 0, yt, 1.65f, 0, .8f); b.Post(St, hx, cw, 0, yt, 1.65f, 0, .8f);
            b.Stack(Bk, 0, .5f, 0, 3.6f, .72f, 1); b.Box(Co, -.06f, 3.6f, .5f, 3.8f); for (int i = 0; i < 5; i++) { float y = 3.8f + i * 1.7f; b.Box(Gl, .16f, y, .26f, y + 1.58f, i % 2 == 1 ? Lit : 0, 0, 1.9f); b.Box(St, .1f, y + 1.58f, .5f, y + 1.7f, 0, 0, 1.9f); }
            b.Box(Bk, 0, 12.3f, .5f, yt, 0, 1);
            // crane rail brackets, the crane beam, its hook
            float ry = 9.6f; b.Box(St, 1.0f, ry - .5f, 1.6f, ry, 0, 1, .8f); b.Box(St, hx - .85f, ry - .5f, hx - .25f, ry, 0, 1, .8f); b.Brace(St, 1.0f, ry - 1.2f, 1.5f, ry - .5f, .14f, 'v', 'h', 1, .6f); b.Brace(St, hx - .25f, ry - 1.2f, hx - .75f, ry - .5f, .14f, 'v', 'h', 1, .6f);
            b.Slab(St, 1.05f, hx - .3f, ry + .65f, .65f, 0, 0, .9f, 2.45f); b.Box(St, 15.2f, ry + .65f, 17.0f, ry + 1.45f, 0, 1, .8f); b.Post(Fe, 16.1f, .14f, ry - 2.4f, ry, 1.2f, 0, .1f); b.Box(Fe, 15.75f, ry - 2.9f, 16.45f, ry - 2.4f, 0, 0, .3f);
            // roof truss: bottom chord, rising top chord, posts and diagonals
            float rise = 2.6f, xl = .5f, xr = hx + .25f, xm = (xl + xr) / 2; b.Slab(St, xl, xr, yt + .3f, .3f, 0, 0, .5f, 2.1f, .75f, hx); float y0 = yt + .3f; int np = 8; float sp = (xm - xl) / 4;
            float under(float x) => y0 + .55f + (x < xm ? (x - xl) : (xr - x)) / (xm - xl) * rise;
            b.Slope(St, xl - .5f, under(xl) - .5f * rise / (xm - xl) - Bld.Bite, xm, y0 + .55f + rise - Bld.Bite, .22f, 1.65f, 0, 0, 1.2f); b.Slope(St, xm, y0 + .55f + rise - Bld.Bite, xr + .5f, under(xr) - .5f * rise / (xm - xl) - Bld.Bite, .22f, 1.65f, 0, 0, 1.2f);
            b.Slope(Tl, xl - .5f, under(xl) - .5f * rise / (xm - xl) - Bld.Bite, xm - 2.2f, under(xm - 2.2f) - Bld.Bite, .12f, 1.5f, 2, .22f); b.Slope(Tl, xm + 2.2f, under(xm + 2.2f) - Bld.Bite, xr + .5f, under(xr) - .5f * rise / (xm - xl) - Bld.Bite, .12f, 1.5f, 2, .22f);
            for (int i = 0; i <= np; i++) { float x = i == 0 ? xl + .15f : i == np ? xr - .15f : xl + sp * i; float top = MathF.Min(under(x - .09f), under(x + .09f)); b.Post(St, x, .18f, y0, top, 4f, 0, .4f); }
            for (int i = 1; i < np; i++) { float x = xl + sp * i, d = i < 4 ? 1 : i > 4 ? -1 : 0; if (d == 0) continue; float xa = x + d * .09f, xb = x + d * (sp - .09f); b.Brace(St, xa, y0 + .25f, xb, under(xb - d * .1f) - .45f, .12f, 'v', 'v', 1, .3f); }
            // the glass lantern along the ridge
            float lx = 2.0f, lb = under(xm - lx) + .22f / MathF.Cos(MathF.Atan(rise / (xm - xl))) - Bld.Bite - .02f; foreach (int s in new[] { -1, 1 }) { b.Box(St, xm + s * lx - .1f, lb, xm + s * lx + .1f, lb + .5f, 0, 0, 1.8f); b.Box(Gl, xm + s * lx - .05f, lb + .5f, xm + s * lx + .05f, lb + 1.7f, Lit, 0, 1.8f); b.Box(St, xm + s * lx - .1f, lb + 1.7f, xm + s * lx + .1f, lb + 1.8f, 0, 0, 1.8f); }
            b.Slab(St, xm - lx - .5f, xm + lx + .5f, lb + 1.98f, .18f, 0, 0, 2f, 1.3f); b.RoomAt(xm - lx + .1f, lb + .3f, xm + lx - .1f, lb + 1.8f, Skins.Plain, true);
            // back wall of the hall in tall bays
            for (int i = 0; i < 5; i++) { float a = .5f + (hx - .75f) * i / 5, z = .5f + (hx - .75f) * (i + 1) / 5; b.RoomAt(a, 0, z, 4.4f, Skins.Paint2, i % 2 == 0, float.NaN, 4.1f); b.RoomAt(a, 4.4f, z, yt, Skins.Plain, i % 2 == 1); }
            b.Slices(y0, y0 + rise + .4f, .38f, q => xl + MathF.Max(0, (q - y0 - .5f) / rise) * (xm - xl), q => xr - MathF.Max(0, (q - y0 - .5f) / rise) * (xm - xl), Skins.Bare);
            // three sets on plinths
            foreach (float x in new[] { 5.2f, 12.2f, 19.2f }) { b.Slab(Co, x - 2.4f, x + 2.4f, 1.1f, 1.1f, 0, Flr, 1.2f, 1.7f); b.Put("turbine", x, 1.1f); }
            b.Put("barrel", 8.7f, 0); b.Put("crate", 15.7f, 0); b.Put("chair", 22.6f, 0); b.Put("portrait", 23.6f, 0);
            // offices and switch rooms on the end
            string[][] rm = { new[] { "bare*:boiler,boiler,barrel", "tile:toilet,sink,toilet" }, new[] { "office*:control_desk,chair", "office*:server,server,server" }, new[] { "p2:filing_cabinet,desk,chair", "office*:desk,filing_cabinet,plant" } };
            float yy = 0; for (int i = 0; i < 3; i++) { var ws = L(new Wl(hx + .25f, .45f, Bk, 1, 'd', 0, .75f), Stud(31.0f, Skins.Office), Ext(W - .5f, 1, 1, 'w', .5f)); b.Level(yy, 3.4f, .3f, ws, Co, 0, rm[i]); yy += 3.4f; }
            b.Parapet(Bk, W - .5f, .5f, yy, .9f, 1); b.Tank(31.6f, 34.6f, yy, 1.1f, 1.6f); b.Stack(Bk, 28.2f, .9f, yy, yy + 4.6f, .75f, 0, 1f);
            b.Pipe(26f, 1.2f); b.Pipe(W - .3f, 5f); b.Pipe(.3f, 2f); b.Pipe(31f, 8f);
            b.Keep("memorial_clock", W + 4f, 0, "the memorial clock");
            b.Done(W, -12, 46);
        }

        static void Cooling(Bld b)
        {
            // a shell no thicker than a door for its size, on a ring of leaning legs. Break the ring and it folds.
            const float xc = 14.5f, yL = 4.6f, H = 38f, yThr = 28f, rThr = 7.6f, c = 21.5f; float R(float y) => rThr * MathF.Sqrt(1 + (y - yThr) * (y - yThr) / (c * c) * (y > yThr ? 1.0f : 1.05f));
            int n = 30; float h = (H - yL) / n;
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < n; i++)
                {
                    float a = yL + h * i, z = a + h, t = i == 0 ? .95f : i < 4 ? .75f : i >= n - 1 ? .8f : .58f; float xa = xc + s * R(a), xz = xc + s * R(z); byte sk = (byte)(i % 7 > 4 ? 1 : 0);
                    b.Slope(Co, xa, a, xz, z, t, 9f, sk, -t / 2);
                }
                // the legs: a leaning pair each side, splayed like a trestle
                float x0 = xc + s * R(yL), foot = x0 + s * 1.5f; b.Brace(Co, foot, 0, x0 + s * .1f, yL - .02f, .5f, 'h', 'x', 1, 1.8f, 1.6f); b.Brace(Co, x0 - s * 1.9f, 0, x0 - s * .1f, yL - .02f, .42f, 'h', 'x', 1, 1.2f, 1.6f);
                b.Box(Co, foot - .6f, -.0f, foot + .6f, .01f); b.P.Blocks.RemoveAt(b.P.Blocks.Count - 1);
            }
            for (int i = 0; i < b.P.Blocks.Count; i++) { var k = b.P.Blocks[i]; if (k.Ly < 1.3f) b.Flag(i, BlockFlags.Anchor); }
            // the packing: a forest of props that the water used to run through
            float r0 = R(yL) - .5f, px = r0 - 1.7f; var cols = new List<float>(); for (int i = -3; i <= 3; i++) cols.Add(xc + px * i / 3f * .93f); foreach (var x in cols) b.Post(Co, x, .32f, 0, 5.0f, 1.7f, 1, 1.0f);
            b.Slab(Co, cols[0] - .8f, cols[6] + .8f, 5.3f, .3f, 1, Flr, 1.9f, 2.0f, cols.ToArray()); for (int i = 0; i < 6; i++) { float m = (cols[i] + cols[i + 1]) / 2; b.Post(Ti, m, .2f, 5.3f, 6.5f, 1.2f, 0, 1.2f); } foreach (var x in cols) b.Post(Ti, x, .2f, 5.3f, 6.5f, 1.2f, 0, 1.2f);
            float ix = R(6.6f) - .40f; b.Slab(Ti, xc - ix, xc + ix, 6.75f, .25f, 0, Flr, 1.9f, 2.1f, cols.ToArray());
            b.Post(St, xc, .7f, 0, 0.001f, 1f); b.P.Blocks.RemoveAt(b.P.Blocks.Count - 1);
            // the gangway across the throat, where the peregrine man used to sit
            float gy = yThr - 1f, gi = R(gy) - .29f; b.Slab(St, xc - gi, xc + gi, gy, .22f, 1, Flr, .7f, 1.7f); b.Rail(xc - 2.4f, xc + 2.4f, gy, 1.0f, St); b.Put("carousel_horse", xc, 6.75f); b.Put("chair", xc - 1.2f, gy); b.Put("crate", xc + .9f, gy);
            // the lip
            foreach (int s in new[] { -1, 1 }) b.Box(Co, xc + s * R(H) - .6f, H - .05f, xc + s * R(H) + .6f, H + .4f, 0, 0, 2.1f);
            // the far side of the shell
            b.Slices(6.8f, H, 1.15f, q => xc - R(q) + .1f, q => xc + R(q) - .1f, Skins.Bare); b.RoomAt(cols[0] - .6f, 0, cols[6] + .6f, 5.0f, Skins.Paint2, false);
            b.Put("barrel", xc - 1.6f, 0); b.Put("crate", xc + 1.6f, 0);
            b.Pipe(cols[2], 2.4f); b.Pipe(cols[4], 2.4f); b.Pipe(xc, 6.6f);
            b.Keep("tree", xc + R(0) + 8.5f, 0, "the tree");
            b.Done(xc + R(yL) + 1.5f, -12, 44, 2.4f);
        }
    }
}
