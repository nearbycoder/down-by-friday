// Saltby-on-Sea: cream paint, thin columns, too many bulbs.
using System;
using System.Collections.Generic;

namespace DBF.Sim
{
    public static partial class Blueprints
    {
        static void Bulbs(Bld b, float x0, float x1, float y, int n) { for (int i = 0; i < n; i++) { float x = x0 + (x1 - x0) * (i + .5f) / n; b.Box(Gl, x - .07f, y - .14f, x + .07f, y, Lit, 1, .1f); } }

        static void Kiosk(Bld b)
        {
            // four sticks and a hat. The hat is much too big.
            const float W = 4.4f, y1 = 2.5f;
            foreach (var (x, s) in new[] { (0f, -1), (W - .16f, 1) }) { b.Stack(Ti, x, .16f, 0, .95f, .5f, 1); b.Post(Ti, x + .08f, .16f, .95f, y1, .8f, 1, .3f); }
            b.Box(Ti, .16f, .95f, .75f, 1.03f, 0, 2, 1.6f); b.Post(Ti, 1.5f, .1f, 0, y1, 1.25f, 1, .2f); b.Post(Ti, 2.9f, .1f, 0, y1, 1.25f, 1, .2f);
            b.Slab(Ti, -.7f, W + .7f, y1 + .22f, .22f, 1, Flr, 2f, 1.0f); Bulbs(b, -.65f, -.05f, y1, 2); Bulbs(b, W + .05f, W + .65f, y1, 2); Bulbs(b, .2f, 1.4f, y1, 4); Bulbs(b, 1.6f, 2.8f, y1, 4); Bulbs(b, 3.0f, W - .2f, y1, 4);
            float y = y1 + .22f; b.Slab(Ti, -.45f, W + .45f, y + .5f, .5f, 1, 0, 1.9f, 1.1f);
            // a stepped hat with a painted star of a cone on it
            b.Slab(Ti, .35f, W - .35f, y + .85f, .35f, 0, Flr, 1.6f, 1.25f);
            float yy = y + .85f; b.Brace(Ti, .5f, yy, 1.45f, yy + .8f, .1f, 'h', 'v', 1, 1.4f); b.Brace(Ti, W - .5f, yy, W - 1.45f, yy + .8f, .1f, 'h', 'v', 1, 1.4f);
            b.Box(Ti, 1.45f, yy, 1.6f, yy + .97f, 0, 0, 1f); b.Box(Ti, W - 1.6f, yy, W - 1.45f, yy + .97f, 0, 0, 1f); b.Slab(Ti, 1.45f, W - 1.45f, yy + 1.09f, .12f, 0, Flr, 1.4f, .8f);
            b.Put("ice_cream_cone", W / 2, yy + 1.09f);
            b.RoomAt(.16f, 0, W - .16f, y1, Skins.Paint1, true);
            b.Put("birdcage", 3.65f, 0); b.Put("vending", 2.2f, 0); b.Put("barrel", .85f, 0); 
            b.Pipe(.1f, .5f);
            b.Keep("bench", W + 2.8f, 0, "the bench");
            b.Done(W, -9, 13);
        }

        static void Arcade(Bld b)
        {
            // nothing but show: a tower at one end, a sign on stilts, and six thin columns doing all the work
            const float W = 15f, g = 3.9f; b.FrameSkin = 1; b.LintelMat = Mat.Concrete;
            float t = 3.3f, c = 11.0f; // tower | hall | cafe
            // tower
            var tw = L(Ext(0, -1, 2, 's', .4f), Ext(t - .4f, 1, 2, 'd', .4f));
            b.Level(0, g, .3f, tw, Co, 0, "p3*:desk,plant");
            tw[0].Op = 'w'; tw[1].Op = '.'; b.Level(g, 2.7f, .25f, tw, Co, 0, "stripe*:desk,filing_cabinet"); tw[0].Op = tw[1].Op = 'h'; b.Level(g + 2.7f, 2.2f, .25f, tw, Co, 0, "p1*:crate,barrel");
            float ty = g + 4.9f; b.Slab(Co, -.25f, t + .25f, ty + .2f, .2f, 0, 0, 2.2f, 1.3f); float tt = b.Dome(Fe, t / 2, ty + .2f, 1.45f, 1.7f, 7, .16f); b.Slices(ty + .2f, ty + 1.7f, .3f, q => t / 2 - 1.45f * MathF.Sqrt(MathF.Max(0, 1 - (q - ty - .2f) * (q - ty - .2f) / 2.89f)), q => t / 2 + 1.45f * MathF.Sqrt(MathF.Max(0, 1 - (q - ty - .2f) * (q - ty - .2f) / 2.89f)), Skins.Paint2, true);
            b.Box(Fe, t / 2 - .18f, tt, t / 2 + .18f, tt + .25f, 0, 0, .3f); b.Box(Fe, t / 2 - .05f, tt + .25f, t / 2 + .05f, tt + 1.5f, 0, 0, .06f); b.Box(Ti, t / 2 + .05f, tt + .95f, t / 2 + .75f, tt + 1.4f, 0, 1, .03f);
            // hall on columns
            float hw = c - t; var cols = new List<Wl>(); int nc = 4; for (int i = 1; i <= nc; i++) cols.Add(Col(t + hw * i / (nc + 1), Fe, .16f)); foreach (var q in cols) b.Wall(q, 0, g - .45f);
            b.Slab(St, t, c, g - .15f, .3f, 0, 0, 1.2f, 1.6f, cols[0].C, cols[1].C, cols[2].C, cols[3].C); b.Slab(Ti, t, c, g, .15f, 0, Flr, 2f, 1.6f, cols[0].C, cols[1].C, cols[2].C, cols[3].C);
            var bay = new[] { "p4*:arcade", "p4*:arcade", "p4*:jukebox", "p4*:arcade", "p4*:arcade" };
            for (int i = 0; i <= nc; i++) { float a = i == 0 ? t : cols[i - 1].C, z = i == nc ? c : cols[i].C; b.Fill(a + (i > 0 ? .08f : 0), z - (i < nc ? .08f : 0), 0, g - .45f, bay[i], a, z); }
            for (int i = 0; i <= nc; i++) { float a = i == 0 ? t : cols[i - 1].C + .1f, z = i == nc ? c : cols[i].C - .1f; Bulbs(b, a + .1f, z - .1f, g - .45f, 4); }
            // the sign: stilts, back board, letters
            float s0 = t + .7f, s1 = c - .7f, sy = g + .8f; int ns = 5; var sx = new float[ns]; for (int i = 0; i < ns; i++) sx[i] = s0 + .1f + (s1 - s0 - .2f) * i / (ns - 1);
            foreach (var x in sx) b.Post(St, x, .14f, g, sy, 1f, 1, .2f); b.Slab(St, s0, s1, sy + .15f, .15f, 1, 0, .4f, 2f, sx[1], sx[2], sx[3]);
            for (int i = 0; i < 6; i++) { float lw = (s1 - s0) / 6; b.Box(Ti, s0 + lw * i, sy + .15f, s0 + lw * (i + 1), sy + 1.75f, Lit, 1, .2f); }
            b.Slab(St, s0 + .6f, s1 - .6f, sy + 1.9f, .15f, 1, 0, .4f, 2f);
            for (int i = 0; i < 4; i++) { float lw = .7f, x = (s0 + s1) / 2 - 2 * lw + i * lw; b.Box(St, x + .04f, sy + 1.9f, x + lw - .04f, sy + 2.8f, Lit, 0, .15f); }
            // the cafe
            var k = L(Ext(c, 0, 2, 'd', .4f), Ext(W - .4f, 1, 2, 's', .4f)); b.Level(0, g, .3f, k, Co, 0, "tile*:vending,table,chair");
            k[0].Op = 'w'; k[0].Side = -1; k[1].Op = 's'; b.Level(g, 2.8f, .25f, k, Co, 0, "p3*:table,chair,plant"); b.Parapet(Bk, c, .4f, g + 2.8f, .8f, 2); b.Parapet(Bk, W - .4f, .4f, g + 2.8f, .8f, 2);
            b.Dome(Ti, (c + W) / 2, g + 2.8f, 1.3f, 1.2f, 6, .14f, 1);
            // the balcony
            b.Slab(Co, W, W + .95f, g, .2f, 0, 0, 1.6f, 1f); b.Rail(W + .05f, W + .95f, g); b.Brace(Fe, W, g - .95f, W + .8f, g - .2f, .07f);
            b.Pipe(t - .2f, 1f); b.Pipe(c + .2f, 5f);
            b.Keep("phone_box", W + 3.4f, 0, "the phone box");
            b.Done(W, -11, 26);
        }

        static void Boarding(Bld b)
        {
            // tall, narrow, and every bay window hangs off the front wall
            const float W = 10.4f; float x0 = .95f; b.Sills = false; b.LintelMat = Mat.Concrete;
            float[] h = { 3.0f, 2.8f, 2.7f, 2.6f }; float y = 0;
            string[][] rooms =
            {
                new[] { "p1:", "p1*:table,chair,chair", "stripe:reception_desk", "tile*:cooker,sink" },
                new[] { "floral:chair", "floral*:bed", "damask*:sofa,floor_lamp", "tile:toilet" },
                new[] { "stripe*:chair", "stripe*:bed", "p3:bed,chair", "nursery*:wardrobe" },
                new[] { "p2:bed,chair", "p1*:ships_wheel,desk", "stripe:chair" },
            };
            for (int i = 0; i < 4; i++)
            {
                bool bay = i < 3; var ws = new List<Wl>(); if (bay) ws.Add(new Wl(0, .3f, i == 0 ? Bk : Ti, i == 0 ? (byte)2 : (byte)1, 's', -1, .8f));
                ws.Add(Ext(x0, -1, 2, bay ? 'd' : 'w', .45f)); ws.Add(Stud(4.6f + (i & 1) * .3f, (byte)(1 + i % 3))); ws.Add(new Wl(7.7f, .34f, Bk, 0, 'd', 0, .75f)); ws.Add(Ext(W - .45f, 1, 2, i == 1 ? 'd' : 'w'));
                b.Level(y, h[i], .27f, ws.ToArray(), Ti, 0, rooms[i]); y += h[i];
                // iron stairs on the back
                if (i < 3) { b.Slab(Fe, W, W + 1.5f, y, .1f, 0, Flr, 1.2f, 1.6f); b.Brace(Fe, W, y - .75f, W + .9f, y - .1f, .07f); b.Rail(W + .1f, W + 1.5f, y, .85f); b.Post(Fe, W + 1.45f, .09f, y - (i == 0 ? h[0] : h[i] - .85f), y - .1f, 1.5f, 0, 1.0f); }
            }
            // hat of the bay
            b.Slope(Tl, -.12f, h[0] + h[1] + h[2] - .02f, .97f, h[0] + h[1] + h[2] + .75f, .12f, 1.4f, 1);
            // steep roof with a room in it
            float ry = y, rh = 2.3f; b.Slope(Ti, x0 + .02f, ry - .02f, x0 + 1.0f, ry + rh, .14f, 1.25f); b.Slope(Tl, x0 + .02f, ry - .02f, x0 + 1.0f, ry + rh, .11f, .85f, 1, .14f);
            float rr = W - 1.17f; b.Slope(Ti, rr - 1.0f, ry + rh, rr - .02f, ry - .02f, .14f, 1.25f); b.Slope(Tl, rr - 1.0f, ry + rh, rr - .02f, ry - .02f, .11f, .85f, 1, .14f);
            float a0 = x0 + 1.18f, a1 = rr - 1.18f; b.Post(Ti, a0, .16f, ry, ry + rh, 1.2f); b.Post(Ti, a1, .16f, ry, ry + rh, 1.2f); b.Post(Ti, 5.1f, .16f, ry, ry + rh, 1.2f);
            b.Slab(Ti, x0 + .9f, rr - .9f, ry + rh + .2f, .2f, 0, Flr, 2f, 1.3f, a0, 5.1f, a1); b.Slab(Tl, x0 + .8f, rr - .8f, ry + rh + .3f, .1f, 2, 0, 2.1f, 1.3f);
            b.Fill(a0 + .08f, 5.02f, ry, ry + rh, "bare*:bed"); b.Fill(5.18f, a1 - .08f, ry, ry + rh, "bare:crate,barrel");
            b.Chimney(W - .5f, .9f, ry, ry + 4.0f, 2, 3); b.Chimney(5.1f, .9f, ry + rh + .3f, ry + rh + 1.7f, 2, 3);
            b.Pipe(7.87f, 1.2f); b.Pipe(W - .2f, 6.4f); b.Pipe(1.2f, 9.3f);
            b.Keep("cat_window", W + 4.6f, 0, "the cat's window");
            b.Done(W + 1.5f, -11, 24);
        }

        static void Lido(Bld b)
        {
            // long, white and low, with one tall thing at each end: the clock fin and the diving tower
            const float W = 26f; b.LintelMat = Mat.Concrete; b.FrameMat = Mat.Steel; b.FrameSkin = 0; b.Piece = 1.5f;
            // the fin
            b.Stack(Co, 3.0f, .9f, 0, 10.5f, .95f); b.Box(Co, 2.7f, 10.5f, 4.2f, 10.8f, 0, 0, 1.2f); b.Box(St, 2.75f, 8.6f, 3.0f, 10.0f, Lit, 0, .8f);
            // entrance hall and cafe above it
            var e = L(Ext(0, -1, 0, 's', .35f, Co), new Wl(3.0f, .9f, Co, 0, 'n')); b.Wall(e[0], 0, 2.95f); b.Fill(.35f, 3.0f, 0, 2.95f, "p1*:desk,plant"); b.Slab(Co, -.9f, 3.0f, 3.2f, .25f, 0, Flr, 2f, 1.4f, .17f);
            e[0].Op = 'g'; e[0].W = .12f; e[0].X = .1f; b.Wall(e[0], 3.2f, 6.0f, true); b.Fill(.22f, 3.0f, 3.2f, 6.0f, "p1*:table,chair"); b.Slab(Co, -.9f, 3.0f, 6.25f, .25f, 0, Flr, 2f, 1.4f, .17f); b.Rail(-.85f, .05f, 3.2f);
            // cafe
            float c0 = 3.9f, c1 = 11.6f; var u = L(Col(6.5f, Co, .34f), Col(9.1f, Co, .34f)); var end = Ext(c1 - .35f, 1, 0, 'd', .35f, Co);
            foreach (var w in u) b.Wall(w, 0, 2.95f); b.Wall(end, 0, 2.95f); b.Slab(Co, c0, c1 + 1.3f, 3.2f, .25f, 0, Flr, 2f, 1.5f, 6.5f, 9.1f, c1 - .17f);
            b.Fill(c0, 6.33f, 0, 2.95f, "tile:toilet,sink,toilet", c0, 6.5f); b.Fill(6.67f, 8.93f, 0, 2.95f, "tile*:diving_helmet,barrel", 6.5f, 9.1f); b.Fill(9.27f, c1 - .35f, 0, 2.95f, "tile:shelf_pots", 9.1f, c1 - .35f);
            foreach (var x in new[] { 6.5f, 9.1f }) b.Post(St, x, .16f, 3.2f, 5.7f, 1.3f, 0, .3f);
            b.Wall(new Wl(c1 - .3f, .12f, Gl, 0, 'g', 1), 3.2f, 5.7f, true); b.Slab(Co, c0, c1 + .9f, 5.95f, .25f, 0, Flr, 2f, 1.5f, 6.5f, 9.1f, c1 - .24f);
            b.Fill(c0, 6.42f, 3.2f, 5.7f, "p1*:table,chair,plant", c0, 6.5f); b.Fill(6.58f, 9.02f, 3.2f, 5.7f, "p1*:table,chair", 6.5f, 9.1f); b.Fill(9.18f, c1 - .3f, 3.2f, 5.7f, "p1*:vending,chair", 9.1f, c1 - .3f);
            b.Rail(c1 - .1f, c1 + 1.25f, 3.2f); b.Rail(c0 + .1f, c1 + .8f, 5.95f, .8f);
            // the pool, built up above ground because the beach would not be dug
            float p0 = 13.6f, p1 = 21.6f; b.Stack(Co, p0, .6f, 0, 1.7f, .85f, 1); b.Stack(Co, p1 - .6f, .6f, 0, 1.7f, .85f, 1); b.Slab(Co, p0 - .4f, p0 + .6f, 1.9f, .2f, 0, Flr, 2.1f); b.Slab(Co, p1 - .6f, p1 + .5f, 1.9f, .2f, 0, Flr, 2.1f);
            b.RoomAt(p0 + .6f, 0, p1 - .6f, 1.55f, Skins.BathTile, true, (p0 + p1) / 2, .5f);
            b.Slope(Co, p0 + 3.6f, -.0f, p1 - .58f, 1.0f, .18f, 1.15f, 0);
            // the diving tower, all on one leg
            float d = 22.9f; b.Stack(Co, d, 1.0f, 0, 9.4f, .95f); foreach (var (yy, len) in new[] { (3.2f, 2.6f), (6.1f, 3.4f), (9.7f, 4.2f) }) { if (yy < 9) { b.Slab(Co, d - len, d, yy, .28f, 0, Flr, 1.1f, 1.2f); b.Rail(d - 1.3f, d - .02f, yy, .85f); } else { b.Slab(Co, d - len, d + 1.6f, yy, .3f, 0, Flr, 1.1f, 1.3f, d, d + 1f); b.Rail(d - 1.3f, d + 1.55f, yy, .85f); } }
            b.Brace(Co, d, 4.3f, d - 1.5f, 5.82f, .24f, 'v', 'h', 0, 1f); b.Brace(Co, d, 7.4f, d - 1.9f, 9.4f, .26f, 'v', 'h', 0, 1f);
            // ladder tower at the back
            b.Post(St, d + 2.0f, .14f, 0, 9.4f, 1.6f, 0, .9f); foreach (float yy in new[] { 3.2f, 6.1f }) b.Slab(St, d + 1f, d + 2.07f, yy, .1f, 0, Flr, .9f, 1.2f); b.P.Blocks.RemoveAll(q => q.Mat == St && MathF.Abs(q.Lx - d - 2f) < .01f);
            foreach (var (a, z) in new[] { (0f, 3.1f), (3.2f, 6.0f), (6.1f, 9.4f) }) b.Post(St, d + 1.95f, .14f, a, z, 1.5f, 0, .9f); b.Slab(Co, d + 1.6f, d + 2.1f, 9.7f, .3f, 0, Flr, 1.1f);
            b.Pipe(3.4f, 1.2f); b.Pipe(p0 + .3f, .8f); b.Pipe(p1 - .3f, .8f);
            b.Keep("memorial_clock", W + 3.2f, 0, "the memorial clock");
            b.Done(W, -11, 36);
        }

        static void Grand(Bld b)
        {
            // two wings, a dome, and under the dome a ballroom held up by four marble columns
            const float W = 31f; b.LintelMat = Mat.Stone; b.Piece = 1.55f; float x1 = 8.6f, x2 = W - 8.6f, xm = W / 2, g = 5.0f; byte cr = 2;
            // ground floor: foyer, ballroom, dining room
            float[] cx = { x1 + 2.7f, x1 + 5.4f, x2 - 5.4f, x2 - 2.7f };
            var ws = L(Ext(0, -1, cr, 's', .5f), Ext(4.4f, 0, cr, 'd', .34f), Ext(x1 - .25f, 0, cr, 'd', .5f), Col(cx[0], Ma, .6f), Col(cx[1], Ma, .6f), Col(cx[2], Ma, .6f), Col(cx[3], Ma, .6f), Ext(x2 - .25f, 0, cr, 'd', .5f), Ext(W - 4.75f, 0, cr, 'd', .34f), Ext(W - .5f, 1, cr, 's', .5f));
            b.Level(0, g, .4f, ws, Co, 0, "p1*:plant,reception_desk", "p1*:sofa,plant", "damask*:chair,chair", "damask*:table+telly", "damask*:chandelier,chair", "damask*:table,chair", "damask*:plant,chair", "p3*:table,chair,chair", "tile*:cooker,cooker,sink,barrel");
            float y = g; string[] A = { "floral*:bed", "stripe:bed,chair", "p1*:armchair,floor_lamp", "damask:wardrobe,chair", "p2:bed", "nursery*:bed", "stripe*:desk,chair", "floral:sofa", "tile*:bathtub", "tile:bathtub", "p3:bed", "damask*:bed", "stripe:crate+crate", "p1:table,chair" };
            float[] hs = { 3.1f, 3.0f, 3.0f, 2.9f }; int pick = b.Pick(A.Length);
            for (int i = 0; i < 4; i++)
            {
                bool wing = i < 3; float hh = hs[i];
                var us = new List<Wl>(); if (wing) { us.Add(Ext(0, -1, cr, 's', .5f)); us.Add(Stud(4.0f + (i & 1) * .5f, (byte)(1 + i))); }
                us.Add(Ext(x1 - .25f, wing ? 0 : -1, cr, wing ? 'd' : 'w', .5f)); us.Add(Stud(cx[0] + .3f, 1)); us.Add(new Wl(cx[1] - .17f, .34f, Bk, 0, 'd', 0, .8f)); us.Add(new Wl(cx[2] - .17f, .34f, Bk, 0, 'd', 0, .8f)); us.Add(Stud(cx[3] - .3f, 2)); us.Add(Ext(x2 - .25f, wing ? 0 : 1, cr, wing ? 'd' : 'w', .5f));
                if (wing) { us.Add(Stud(W - 4.0f - (i & 1) * .5f, 3)); us.Add(Ext(W - .5f, 1, cr, 's', .5f)); }
                var rs = new string[us.Count - 1]; for (int k = 0; k < rs.Length; k++) rs[k] = A[(pick++ * 5) % A.Length];
                rs[rs.Length / 2] = i % 2 == 0 ? "p1*:plant,floor_lamp" : "p1*:sofa";       // the landing
                b.Level(y, hh, .3f, us.ToArray(), Co, 0, rs);
                if (wing) { // balconies
                    b.Slab(Co, -.9f, 0, y, .2f, 0, 0, 1.6f, 1f); b.Rail(-.88f, 0, y, .9f); b.Slab(Co, W, W + .9f, y, .2f, 0, 0, 1.6f, 1f); b.Rail(W, W + .88f, y, .9f);
                }
                y += hh;
                if (i == 2)
                {   // wing roofs: a balustrade and a turret each
                    foreach (var (c, s) in new[] { (1.85f, -1), (W - 1.85f, 1) })
                    {
                        var tw = L(Ext(c - 1.6f, -1, cr, 'w', .34f), Ext(c + 1.6f - .34f, 1, cr, 'w', .34f)); b.Level(y, 2.6f, .25f, tw, Co, 0, "p1*:telly"); float ty = y + 2.6f;
                        float te = b.Dome(Fe, c, ty, 1.5f, 1.7f, 7, .16f); b.Slices(ty, ty + 1.6f, .32f, q => c - 1.45f * MathF.Sqrt(MathF.Max(0, 1 - (q - ty) * (q - ty) / 2.89f)), q => c + 1.45f * MathF.Sqrt(MathF.Max(0, 1 - (q - ty) * (q - ty) / 2.89f)), Skins.Paint2);
                        b.Box(Fe, c - .12f, te, c + .12f, te + .25f, 0, 0, .15f); b.Box(Fe, c - .04f, te + .25f, c + .04f, ty + 3.4f, 0, 0, .05f); b.Box(Ti, c + .04f, ty + 2.8f, c + .8f, ty + 3.3f, 0, 1, .03f);
                    }
                    b.Rail(3.75f, x1 - .3f, y, .9f, Mat.Stone); b.Rail(x2 + .3f, W - 3.75f, y, .9f, Mat.Stone);
                }
            }
            // drum and dome
            float r = 5.6f; b.Slab(Co, x1 - .5f, x2 + .5f, y + .25f, .25f, 0, 0, 2.2f, 1.6f, xm); y += .25f;
            foreach (int s in new[] { -1, 1 }) { b.Stack(Bk, xm + s * (r - .1f) - .25f, .5f, y, y + 1.3f, .65f, cr); b.Post(Ma, xm + s * (r - .1f) - s * .9f, .3f, y, y + 1.3f, 1.3f, 0, .4f); }
            foreach (float x in new[] { -2.2f, 0f, 2.2f }) b.Post(St, xm + x, .22f, y, y + 1.3f, 1.3f, 0, .3f);
            b.Slab(Co, xm - r - .25f, xm + r + .25f, y + 1.55f, .25f, 0, Flr, 2.1f, 1.45f, xm - 2.2f, xm, xm + 2.2f); b.RoomAt(xm - r + .15f, y, xm + r - .15f, y + 1.3f, Skins.Damask, true);
            float dy = y + 1.55f, dh = 4.4f; float ly = b.Dome(St, xm, dy, r - .1f, dh, 13, .24f, 0); Func<float, float> half = q => (r - .1f) * MathF.Sqrt(MathF.Max(0, 1 - (q - dy) * (q - dy) / (dh * dh)));
            b.Slices(dy, dy + dh - .1f, .32f, q => xm - half(q), q => xm + half(q), Skins.Paint2, true);
            foreach (float px in new[] { -2.6f, 0f, 2.6f }) b.Post(St, xm + px, .22f, dy, Bld.UnderDome(xm, dy, r - .1f, dh, 13, .24f, xm + px, .22f) - (px == 0 ? Bld.Bite : 0), 1.5f, 0, .25f);
            b.Box(Co, xm - .8f, ly, xm + .8f, ly + .25f, 0, 0, .9f); b.Post(Ma, xm - .55f, .2f, ly + .25f, ly + 1.45f, 1.2f, 0, .7f); b.Post(Ma, xm + .55f, .2f, ly + .25f, ly + 1.45f, 1.2f, 0, .7f); b.Box(Gl, xm - .3f, ly + .25f, xm + .3f, ly + 1.45f, Lit, 1, .4f);
            b.Box(Co, xm - .85f, ly + 1.45f, xm + .85f, ly + 1.65f, 0, 0, .9f); float lt = b.Dome(Fe, xm, ly + 1.65f, .6f, .65f, 5, .12f); b.Box(Fe, xm - .05f, lt, xm + .05f, ly + 3.9f, 0, 0, .05f); b.Box(Ti, xm + .05f, ly + 3.2f, xm + 1.05f, ly + 3.85f, 0, 1, .03f);
            b.Pipe(x1, 1.2f); b.Pipe(x2, 1.2f); b.Pipe(cx[1], 9.5f); b.Pipe(W - .25f, 7f); b.Pipe(cx[2], 13f);
            b.Keep("bench", W + 5f, 0, "the bench");
            b.Done(W, -12, 42);
        }
    }
}
