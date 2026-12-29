// Tanner's Row: brick, slate and chimneys.
using System;
using System.Collections.Generic;

namespace DBF.Sim
{
    public static partial class Blueprints
    {
        static void CornerShop(Bld b)
        {
            // the whole corner stands on one iron column behind the shop window
            const float W = 8.4f; b.Sills = true; b.LintelMat = Mat.Stone;
            float g = 3.1f, f1 = g + 2.7f, f2 = f1 + 2.6f;
            // shop front
            b.Box(Ti, 0, 0, .3f, .5f, 0, 1, 1.9f); b.Box(Gl, .1f, .5f, .17f, 1.6f, Lit, 0, 1.8f); b.Box(Gl, .1f, 1.6f, .17f, g - .34f, Lit, 0, 1.8f);
            b.Post(Fe, .62f, .2f, 0, g - .34f, 1.4f, 0, .2f);
            var ws = L(Ext(5.2f, 0, 0, 'd', .34f), Ext(W - .45f, 1, 0, 'd')); foreach (var w in ws) b.Wall(w, 0, g - .34f);
            b.Slab(Ti, 0, 5.37f, g, .34f, 2, Flr, 2f, 1.4f, .62f); b.Slab(Ti, 5.37f, W, g, .34f, 0, Flr, 2f, 1.4f);
            b.Fill(.75f, 5.2f, 0, g - .34f, "p1*:reception_desk,shelf_pots", .1f, 5.2f); b.Fill(5.54f, W - .45f, 0, g - .34f, "bare:barrel,crate+crate");
            // the flat above
            var u = L(Ext(0, -1, 0, 'w'), Stud(4.3f, Skins.Floral), Ext(W - .45f, 1, 0, 'w'));
            b.Level(g, 2.7f, .25f, u, Ti, 0, "floral*:sofa,gramophone,floor_lamp", "tile:table,cooker,sink");
            var t = L(Ext(0, -1, 0, 'w'), Stud(3.4f, Skins.Stripe), Stud(5.7f, Skins.Nursery), Ext(W - .45f, 1, 0));
            b.Level(f1, 2.6f, .25f, t, Ti, 0, "stripe:bed,chair", "tile*:toilet,sink", "nursery*:bed");
            // parapet, sign, chimneys
            b.Parapet(Bk, 0, .45f, f2, 1.1f, 0); b.Parapet(Bk, W - .45f, .45f, f2, .8f, 0);
            var r = Bld.RoofSpec.House(Tl, 1); r.OverL = r.OverR = 0; r.Attic = "bare"; r.Tr = .12f; b.Gable(.45f, 6.2f, f2, 1.45f, r);
            b.Chimney(6.65f, .9f, f2, f2 + 2.5f, 0, 2); b.Aerial(6.65f, f2 + 2.5f);
            // awning
            b.Slope(Ti, -.95f, g - 1.0f, .03f, g - .22f, .08f, 2f, 1); 
            b.Pipe(5.37f, 1.4f); b.Pipe(W - .2f, 4.2f);
            b.Keep("phone_box", W + 2.6f, 0, "the phone box");
            b.Done(W, -10, 19);
        }

        static void TwoDown(Bld b)
        {
            // a pair joined at the chimney. Whichever goes first pulls on the other.
            const float W = 10.6f, xm = W / 2; b.Sills = true;
            var ws = L(Ext(0, -1, 0, 'w'), Stud(2.6f, Skins.Floral), new Wl(xm - .45f, .9f, Bk, 0, '.', 0, .7f), Stud(W - 2.6f, Skins.Stripe), Ext(W - .45f, 1, 0, 'w'));
            b.Level(0, 2.75f, .27f, ws, Ti, 0, "floral*:sewing_machine,chair", "tile:cooker,sink", "tile*:sink,cooker", "damask*:table+telly,chair");
            ws[2] = Ext(xm - .225f, 0); ws[1] = Stud(3.0f, Skins.Nursery); ws[3] = Stud(W - 3.0f, Skins.Paint1);
            b.Level(2.75f, 2.6f, .25f, ws, Ti, 0, "stripe:bed", "nursery*:wardrobe", "tile:toilet,sink", "p1*:bed");
            float y = 5.35f; var r = Bld.RoofSpec.House(Tl, 1); r.OverR = 0; r.Attic = "bare:crate|crate";
            b.Gable(0, xm - .55f, y, 2.3f, r); r.OverR = .3f; r.OverL = 0; r.Attic = "bare*:barrel|crate"; b.Gable(xm + .55f, W, y, 2.3f, r);
            b.Chimney(xm, 1.1f, y, y + 3.6f, 0, 2); b.Aerial(xm, y + 3.6f, 1.6f);
            b.Pipe(xm, 1.3f); b.Pipe(W - .2f, 3.9f);
            b.Keep("flower_bed", W + 2.4f, 0, "the flower bed");
            b.Done(W, -10, 21);
        }

        static void Chapel(Bld b)
        {
            // the roof pushes out, the buttresses push back, and a bell sits on top of the argument
            const float W = 13f, y1 = 5.6f; float xl = .95f, xr = W - .95f, xm = W / 2;
            // buttresses, stepped
            b.Stack(Sn, 0, .95f, 0, 2.6f, .65f); b.Stack(Sn, .42f, .53f, 2.6f, 4.4f, .6f); b.Slope(Sn, -.02f, 2.6f - .02f, .44f, 3.05f, .16f, 1f);
            b.Stack(Sn, W - .95f, .95f, 0, 2.6f, .65f); b.Stack(Sn, W - .95f, .53f, 2.6f, 4.4f, .6f); b.Slope(Sn, W - .44f, 3.05f, W + .02f, 2.6f - .02f, .16f, 1f);
            // nave walls with coloured glass
            for (int k = 0; k < 2; k++)
            {
                float x = k == 0 ? xl : xr - .5f; bool l = k == 0;
                b.Stack(Sn, x, .5f, 0, 1.5f, .75f);
                float px = l ? x + .32f : x; b.Post(Sn, px + .09f, .18f, 1.5f, 4.3f, 1.4f, 0, 1.7f);
                float gx = l ? x + .06f : x + .37f; for (int i = 0; i < 2; i++) b.Box(Gl, gx, 1.5f + 1.4f * i, gx + .07f, 2.9f + 1.4f * i, Lit, 1, 1.6f);
                b.Stack(Sn, x, .5f, 4.3f, y1, .65f);
            }
            b.Slab(Ti, xl, xr, y1 + .3f, .3f, 2, Flr, .5f, 1.75f, xm);
            float inL = xl + .5f, inR = xr - .5f;
            // vestry and the gallery over it
            float vx = 8.6f; b.Wall(Stud(vx, Skins.Paint2, 'd'), 0, 2.6f); b.Slab(Ti, vx - .7f, inR, 2.85f, .25f, 2, Flr, 2f, 1.3f, vx); b.Rail(vx - .7f, vx - .55f, 2.85f, .95f, Ti);
            b.Fill(inL, vx - .1f, 0, 2.6f, "!:reception_desk,chair,chair,chair,chair,chair,chair"); b.Fill(vx + .1f, inR, 0, 2.6f, "p2*:wardrobe,table");
            b.Fill(vx - .4f, inR, 2.85f, y1, "!:bookcase,chair,chair");
            b.RoomAt(inL, 0, vx - .1f, 2.6f, Skins.Plain, true); b.RoomAt(inL, 2.6f, inR, y1, Skins.Plain, true, 4.4f, 4.6f);
            var r = Bld.RoofSpec.House(Tl, 1); r.Posts = 3; r.PostW = .26f; r.Attic = "plain*"; r.Tr = .2f; r.Tt = .13f; r.OverL = r.OverR = .35f; r.Ridge = true;
            float y = y1 + .3f, rise = 4.3f; b.Gable(xl, xr, y, rise, r);
            // struts from the foot of the king post
            float q = (xm - xl) * .5f; b.Brace(Ti, xm - .13f, y + .2f, xm - q + .13f, y + rise * .5f - .5f, .18f, 'v', 'v'); b.Brace(Ti, xm + .13f, y + .2f, xm + q - .13f, y + rise * .5f - .5f, .18f, 'v', 'v');
            // the bellcote
            float by = 0; foreach (var k in b.P.Blocks) if (k.La == 0 && MathF.Abs(k.Lx - xm) < .01f) by = MathF.Max(by, k.Ly + k.Hy);
            b.Box(Sn, xm - .8f, by, xm + .8f, by + .3f, 0, 0, 1f); b.Post(Sn, xm - .62f, .3f, by + .3f, by + 1.3f, .5f, 0, .8f); b.Post(Sn, xm + .62f, .3f, by + .3f, by + 1.3f, .5f, 0, .8f);
            b.Box(Sn, xm - .85f, by + 1.3f, xm + .85f, by + 1.55f, 0, 0, 1f); b.Box(Sn, xm - .5f, by + 1.55f, xm + .5f, by + 1.85f, 0, 0, .8f); b.Box(Fe, xm - .05f, by + 1.85f, xm + .05f, by + 2.7f, 0, 0, .05f); b.Box(Fe, xm - .3f, by + 2.7f, xm + .3f, by + 2.8f, 0, 0, .05f); b.Box(Fe, xm - .05f, by + 2.8f, xm + .05f, by + 3.1f, 0, 0, .05f);
            b.Put("bell_brass", xm, by + .3f);
            // the lych gate with the weathervane on it
            float lx = W + 2.4f; b.Keep("weathervane", lx, 0, "the weathervane");
            b.Pipe(xr - .25f, .8f); b.Pipe(vx, 1.4f);
            b.Done(W, -11, 23);
        }

        /// A run of terrace houses. xs = party wall centres, first and last are the end walls.
        static void Terrace(Bld b, float[] xs, float[] studs, string[] ground, string[] first, float y0, string[] attics, byte[] skins, bool endL, bool endR, float rise = 2.2f)
        {
            int n = xs.Length - 1; var ws = new List<Wl>(); var us = new List<Wl>();
            for (int i = 0; i <= n; i++)
            {
                byte s = skins[Math.Min(i, n - 1)]; bool e0 = i == 0, e1 = i == n; float w = .45f, x = e0 ? xs[i] : e1 ? xs[i] - w : xs[i] - w / 2;
                char op = e0 && endL || e1 && endR ? 'w' : '.';
                ws.Add(Ext(x, e0 ? -1 : e1 ? 1 : 0, s, op)); us.Add(Ext(x, e0 ? -1 : e1 ? 1 : 0, s, op));
                if (i < n) { float k = xs[i] + (xs[i + 1] - xs[i]) * studs[i]; ws.Add(Stud(k, Skins.Floral)); us.Add(Stud(k + .15f, Skins.Stripe)); }
            }
            b.Level(y0, 2.75f, .27f, ws.ToArray(), Ti, 0, ground); b.Level(y0 + 2.75f, 2.6f, .25f, us.ToArray(), Ti, 0, first);
            float y = y0 + 5.35f;
            for (int i = 0; i < n; i++)
            {
                var r = Bld.RoofSpec.House(Tl, 1); r.OverL = i == 0 && endL ? .3f : 0; r.OverR = i == n - 1 && endR ? .3f : 0; r.Attic = attics[i]; r.PieceR = 1.9f; r.PieceT = 1.2f;
                float a = i == 0 ? xs[0] + (endL ? 0 : .9f) : xs[i] + .45f, c = i == n - 1 ? xs[n] - (endR ? 0 : .9f) : xs[i + 1] - .45f; b.Gable(a, c, y, rise + (i & 1) * .15f, r);
            }
            for (int i = 0; i <= n; i++) { if (i == 0 && endL || i == n && endR) continue; float c = i == 0 ? xs[0] + .45f : i == n ? xs[n] - .45f : xs[i]; b.Chimney(c, .9f, y, y + 3.2f + (i % 2) * .4f, skins[Math.Min(i, n - 1)], i % 2 == 0 ? 2 : 3); if (i % 2 == 0) b.Aerial(c, y + 3.2f, 1.4f); }
        }

        static void TheRow(Bld b)
        {
            // one house was bombed out of the middle in 1941. The timbers across the gap still hold the two halves apart.
            const float hw = 4.6f, gap = 3.4f; b.Sills = false;
            float g0 = hw * 3, g1 = g0 + gap, W = g1 + hw * 2;
            Terrace(b, new[] { 0, hw, hw * 2, hw * 3 }, new[] { .58f, .6f, .58f },
                new[] { "floral*:armchair,floor_lamp", "tile:cooker,sink", "damask:sofa", "tile*:cooker,chair", "stripe*:table+telly,chair", "tile:sink,barrel" },
                new[] { "stripe:bed", "tile*:toilet,sink", "p2*:bed", "nursery:wardrobe,chair", "floral:bed", "p1*:desk" },
                0, new[] { "bare:crate|", "bare*:crate|", "bare:|barrel" }, new byte[] { 0, 1, 0 }, true, false);
            Terrace(b, new[] { g1, g1 + hw, W }, new[] { .6f, .58f },
                new[] { "damask*:grandfather_clock,armchair", "tile:cooker,sink", "p1:sofa", "tile*:cooker,sink" },
                new[] { "nursery*:bed", "tile:toilet,sink", "stripe*:wardrobe,chair", "floral:bed" },
                0, new[] { "bare:|", "bare*:crate|" }, new byte[] { 0, 1 }, false, true);
            // the flying shores
            foreach (float y in new[] { 2.75f, 5.35f }) b.Slab(Ti, g0, g1, y - .01f, .24f, 0, 0, .5f, 1.8f);
            float gm = g0 + gap / 2; foreach (float y in new[] { 0f, 2.75f }) foreach (int s in new[] { -1, 1 }) b.Brace(Ti, gm + s * gap / 2, y + .7f, gm + s * .12f, y + (y == 0 ? 2.5f : 2.35f), .16f);
            b.Put("bathtub", g0 + gap / 2, 0);
            // the ghost of the house that was there
            b.RoomAt(g0, 0, g0 + .001f + gap, 2.4f, Skins.Floral, false); b.RoomAt(g0, 2.74f, g1, 5.1f, Skins.Nursery, false);
            b.Pipe(hw, 1.2f); b.Pipe(hw * 2, 4f); b.Pipe(g1 + hw, 1.2f); b.Pipe(W - .2f, 3.8f);
            b.Keep("tree", W + 3.4f, 0, "the tree");
            b.Done(W, -11, 37);
        }
    }
}
