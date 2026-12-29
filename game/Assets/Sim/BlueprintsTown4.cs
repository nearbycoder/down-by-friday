// The City: concrete, glass, marble, neon. And at the end, our own yard.
using System;
using System.Collections.Generic;

namespace DBF.Sim
{
    public static partial class Blueprints
    {
        static void CarPark(Bld b)
        {
            // decks like plates on a rack. The two halves are half a storey apart, joined by ramps: drop one plate and count.
            const float W = 30f, th = .32f, fh = 3.0f; b.LintelMat = Co; b.Piece = 1.6f;
            float[] A = { .5f, 4.5f, 8.65f, 11.9f }, B = { 15.3f, 18.6f, 22.7f, 26.4f }; int decks = 6;
            for (int side = 0; side < 2; side++)
            {
                float[] c = side == 0 ? A : B; float y0 = 0; float off = side == 0 ? 0 : fh * .5f; int nd = side == 0 ? decks : decks;
                for (int i = 0; i < nd; i++)
                {
                    float top = off + fh * (i + 1);
                    foreach (var x in c) b.Post(Co, x, .5f, y0, top - th, 1.5f, (byte)(i < 2 ? 1 : 0), .7f);
                    float l = side == 0 ? 0 : c[0] - .5f, r = c[3] + (side == 0 ? .5f : .3f); b.Slab(Co, l, r, top, th, (byte)(i % 2), Flr, 2.1f, 1.75f, c);
                    b.RoomAt(c[0], y0, c[3], top - th, Skins.Bare, i % 2 == side);
                    // parapet at the open edge, and what was left behind
                    if (side == 0) b.Box(Co, 0, top, .22f, top + .95f, 0, 1, 2.1f); if (i == nd - 1) b.Rail(side == 0 ? A[3] - 1.9f : B[0] - .45f, side == 0 ? A[3] + .45f : B[0] + 1.9f, top, .95f, St);
                    if (i < nd - 1) { int bay = b.Pick(3); string s = b.Pick("barrel,crate", "crate+crate,_", "_,barrel", "barrel,barrel,_", "_,crate,plant"); b.Row(c[bay] + .3f, c[bay + 1] - .3f, top, top + fh - th, s); }
                    y0 = top;
                }
            }
            b.Row(4.8f, 8.3f, 0, fh - th, "neon_sign,vending"); b.Row(.7f, 4.2f, 0, fh - th, "desk+telly,chair"); b.Row(19f, 22.3f, 0, 4f, "barrel,_,crate+crate");
            // ramps, up to the right and then up to the left
            for (int i = 0; i < decks; i++)
            {
                float yl = fh * (i + 1), yr = yl + fh * .5f; float l = A[3] + .5f, r = B[0] - .5f;
                b.Brace(Co, l, yl - .16f, r, yr - .16f, .28f, 'v', 'v', 1, 1f, 1.6f);
            }
            // the stair tower, with a letter on it you can see from the ring road
            float s0 = 26.7f, s1 = W; float yy = 0; float[] hh = { 4.18f, 3.0f, 3.0f, 3.0f, 3.0f, 3.0f }; b.Piece = 1.5f;
            for (int i = 0; i < 6; i++) { float f = i == 0 ? 4.5f : 3.0f; var ws = L(new Wl(s0, .32f, Bk, 1, 'd', 0, .7f), new Wl(s1 - .42f, .42f, Bk, 1, i == 0 ? 'd' : 'h', 1, .7f)); b.Level(yy, f, .25f, ws, Co, 0, i == 0 ? "p2*:vending" : i % 2 == 0 ? "p2*:barrel" : "p2:crate"); yy += f; }
            var tp = L(new Wl(s0, .32f, Bk, 1, 'd', 0, .7f), new Wl(s1 - .42f, .42f, Bk, 1, '.', 1, .7f)); b.Level(yy, 2.6f, .3f, tp, Co, 0, "p2*:boiler"); yy += 2.6f; b.Box(St, s0 + .5f, yy, s0 + .7f, yy + .6f, 0, 1, .2f); b.Box(St, s1 - .7f, yy, s1 - .5f, yy + .6f, 0, 1, .2f); b.Box(St, s0 + .3f, yy + .6f, s1 - .3f, yy + 3.2f, Lit, 0, .3f);
            b.Pipe(A[1], 1.4f); b.Pipe(B[2], 2f); b.Pipe(s1 - .2f, 6f);
            b.Keep("tree", W + 4.2f, 0, "the tree");
            b.Done(W, -11, 40);
        }

        static void Bank(Bld b)
        {
            // everything upstairs stands on the vault, and the vault does not mind what you do to it
            const float W = 21f; b.LintelMat = Ma; b.FrameSkin = 2; b.Piece = 1.6f; float x0 = 3.6f, g1 = 5.0f, g2 = 8.6f, g3 = 11.9f;
            // steps and portico
            b.Box(Sn, -.6f, 0, 3.6f, .3f); b.P.Blocks.RemoveAt(b.P.Blocks.Count - 1); for (int i = 0; i < 4; i++) b.Box(Sn, -.9f + i * 1.125f, 0, .225f + i * 1.125f, .3f, Flr); 
            foreach (float x in new[] { .55f, 2.35f }) { b.Box(Ma, x - .55f, .3f, x + .55f, .65f, 0, 0, .8f); b.Post(Ma, x, .78f, .65f, g3 - 1.5f, 1.2f, 0, .55f); b.Box(Ma, x - .5f, g3 - 1.5f, x + .5f, g3 - 1.1f, 0, 0, .75f); }
            // walls: front, vault, back
            b.Stack(Sn, x0, .8f, 3.4f, g1 - .4f, .8f); b.Box(Ma, x0, 2.9f, x0 + .8f, 3.4f); b.Box(Ti, x0 + .1f, .3f, x0 + .22f, 2.9f, 0, 2, 1.4f); b.Box(Ti, x0 + .5f, .3f, x0 + .8f, 1.6f, 0, 2, 1.8f); b.Box(Ti, x0 + .5f, 1.6f, x0 + .8f, 2.9f, 0, 2, 1.8f); b.Slab(Sn, 3.6f, 4.4f, .3f, .3f); 
            b.Stack(Sn, W - .8f, .8f, 0, g1 - .4f, .8f);
            float v0 = 11.2f, v1 = 17.6f, vt = .8f, vh = g1 - .4f; b.Stack(Fe, v0, vt, 0, vh - vt, .95f); b.Stack(Fe, v1 - vt, vt, 0, vh - vt, .95f); b.Slab(Fe, v0, v1, vh, vt, 0, 0, 2f, 1.3f);
            b.RoomAt(v0 + vt, 0, v1 - vt, vh - vt, Skins.Bare, true); b.Row(v0 + vt, v1 - vt, 0, vh - vt, "crate+crate,safe,crate+crate,crate");
            var hall = L(Col(7.0f, Ma, .5f), Col(9.6f, Ma, .5f)); foreach (var c in hall) b.Wall(c, 0, g1 - .4f);
            b.Slab(Co, x0, W, g1, .4f, 0, Flr, 2f, 0, x0 + .4f, 7.0f, 9.6f, v0 + .4f, v1 - .4f, W - .4f);
            b.Fill(4.4f, 6.75f, 0, g1 - .4f, "p1*:plant", 4.4f, 7f); b.Fill(7.25f, 9.35f, 0, g1 - .4f, "p1*:table,chair", 7f, 9.6f); b.Fill(9.85f, v0, 0, g1 - .4f, "p1*:plant", 9.6f, v0); b.Fill(v1, W - .8f, 0, g1 - .4f, "damask*:desk,chair");
            Wl fr(char op) => new Wl(x0, .7f, Sn, 0, op, -1, .8f); Wl bk(char op) => new Wl(W - .7f, .7f, Sn, 0, op, 1, .8f);
            b.Level(g1, g2 - g1, .35f, L(fr('w'), Stud(8.2f, Skins.Damask), new Wl(v0 + .2f, .4f, Bk, 1, 'd', 0, .8f), new Wl(v1 - .6f, .4f, Bk, 1, 'd', 0, .8f), bk('w')), Co, 0, "damask*:desk,armchair,bookcase", "stripe:filing_cabinet,filing_cabinet,chair", "office*:desk,chair,desk,chair,plant", "damask*:desk,plant");
            b.Level(g2, g3 - g2, .5f, L(fr('w'), Stud(7.4f, Skins.Stripe), Stud(11.3f, Skins.Damask), new Wl(v1 - .6f, .4f, Bk, 1, 'd', 0, .8f), bk('w')), Co, 0, "stripe*:table,chair,chair", "office:server,server,filing_cabinet", "damask*:desk,sofa,bookcase,_", "tile:toilet,sink");
            // entablature over the portico, then the pediment
            b.Slab(Ma, -.2f, x0 - .05f, g3 + .0f, 1.1f, 0, 0, 2.1f, 1.3f, .55f, 2.35f); b.Slab(Ma, -.45f, W + .3f, g3 + .4f, .4f, 0, Flr, 2.2f, 1.7f, 2.35f, x0 + .35f, 7.4f, 11.3f, v1 - .4f, W - .35f);
            float y = g3 + .4f; var r = new Bld.RoofSpec { Rafter = Sn, Tile = Tl, TSkin = 0, Tr = .34f, Tt = .12f, OverL = .1f, OverR = .1f, PieceR = 1.5f, PieceT = 1.5f, Posts = 0, PostW = .4f, Attic = "bare", Ridge = false };
            b.Gable(-.3f, W + .15f, y, 3.3f, r); float xm = (-.3f + W + .15f) / 2, sl = 3.3f / (xm + .3f);
            foreach (float d in new[] { -6.6f, -3.3f, 0f, 3.3f, 6.6f }) { float px = xm + d; b.Post(Bk, px, .5f, y, y + 3.3f - Bld.Bite - (MathF.Abs(d) + .25f) * sl + Bld.Bite, .7f, 1, .6f); }
            // the medallion on the peak
            float pk = y + 3.3f - Bld.Bite + .46f * MathF.Cos(MathF.Atan(sl)) - Bld.Bite; b.Box(Ma, xm - .55f, pk, xm + .55f, pk + .4f, 0, 0, .9f); b.Box(Ma, xm - .35f, pk + .4f, xm + .35f, pk + 1.5f, 0, 0, .5f); b.Box(Fe, xm - .05f, pk + 1.5f, xm + .05f, pk + 4.2f, 0, 0, .05f); b.Box(Ti, xm + .05f, pk + 3.3f, xm + 1.35f, pk + 4.1f, 0, 1, .03f);
            b.Pipe(v1 + .3f, 5.8f); b.Pipe(W - .4f, 1.4f); b.Pipe(11.4f, 7.5f);
            b.Keep("statue", W + 4f, 0, "the statue");
            b.Done(W, -12, 31);
        }

        static void Office(Bld b)
        {
            // drawers pulled out of a filing cabinet. The cabinet is the concrete core and it is not in the middle.
            const float W = 25f; b.Piece = 1.85f; b.LintelMat = Co; float k0 = 10.2f, k1 = 14.4f, kw = .55f, g = 4.8f, fh = 3.45f, th = .32f;
            Wl K(float x, char op) => new Wl(x, kw, Co, 0, op, 0, 1.0f);
            // lobby, set back behind glass, with two leaning columns under the long side
            b.Level(0, g, .45f, L(new Wl(5.6f, .12f, Gl, 0, 'g'), K(k0, 'd'), K(k1 - kw, 'd'), new Wl(19.6f, .12f, Gl, 0, 'g')), Co, 0, "p2*:reception_desk,plant", "office*:vending", "p2*:sofa,plant,plant");
            b.Slab(Co, 2.6f, 5.6f, g, .45f, 0, Flr); b.Slab(Co, 19.72f, W - 1.4f, g, .45f, 0, Flr);
            b.Brace(Co, 21.6f, 0, 22.6f, g - .45f, .5f, 'h', 'h', 0, .7f, 1.6f); b.Brace(Co, 3.9f, 0, 3.4f, g - .45f, .45f, 'h', 'h', 0, .7f, 1.6f);
            for (int i = 0; i < b.P.Blocks.Count; i++) if (b.P.Blocks[i].La != 0 && b.P.Blocks[i].Ly < 1.3f) b.Flag(i, BlockFlags.Anchor);
            float[] l = { 2.6f, 2.6f, 0f, 0f, 0f, 3.4f, 3.4f, 1.4f, 1.4f }, r = { W - 1.4f, W - 1.4f, 21.4f, 21.4f, 21.4f, W, W, 19.4f, 19.4f }; float y = g;
            string[] desks = { "office*:desk,chair,desk,chair", "office:desk,plant,filing_cabinet", "office*:table,chair,chair", "office*:desk,chair,server", "office:filing_cabinet,filing_cabinet,desk", "p2*:sofa,plant,vending", "office*:desk,bookcase,chair" };
            for (int i = 0; i < 9; i++)
            {
                float a = l[i], z = r[i], ml = (a + k0) / 2, mr = (k1 + z) / 2; float na = i < 8 ? MathF.Min(a, l[i + 1]) : a, nz = i < 8 ? MathF.Max(z, r[i + 1]) : z;
                string D() => desks[b.Pick(desks.Length)];
                var ws = L(new Wl(a, .14f, Gl, 0, 'g'), Col(ml, St, .2f), K(k0, 'd'), K(k1 - kw, 'd'), Col(mr, St, .2f), new Wl(z - .14f, .14f, Gl, 0, 'g'));
                string left = i == 8 ? "damask*:trophy,desk" : i == 3 ? "office*:desk,plant" : D(); float hh = fh;
                b.Level(y, hh, th, ws, Co, 0, left, i == 8 ? "damask*:table,chair" : D(), i % 3 == 1 ? "tile*:toilet,sink,toilet" : "bare", D(), i == 5 ? "p2*:sofa,plant" : D());
                float top = y + hh; if (na < a - .1f) b.Slab(Co, na, a, top, th, 0, Flr); if (nz > z + .1f) b.Slab(Co, z, nz, top, th, 0, Flr);
                if (i > 0 && l[i - 1] < a - .1f) b.Rail(l[i - 1] + .1f, a - .15f, y); if (i > 0 && r[i - 1] > z + .1f) b.Rail(z + .15f, r[i - 1] - .1f, y);
                y = top;
            }
            // the plant room and an aerial
            b.Level(y, 3.0f, .3f, L(K(k0, '.'), K(k1 - kw, '.')), Co, 0, "bare*:boiler,boiler"); b.Post(St, 12.3f, .2f, y + 3.0f, y + 9.0f, 2f, 0, .15f); b.Slab(St, 11.5f, 12.2f, y + 6.2f, .1f, 0, 0, .1f); b.Slab(St, 12.4f, 13.1f, y + 7.4f, .1f, 0, 0, .1f);
            b.Tank(15.6f, 18.4f, y, .7f, 1.4f, St); b.Rail(1.5f, k0 - .2f, y);
            b.Pipe(k0 + .3f, 2f); b.Pipe(k1 - .3f, 12f); b.Pipe(k0 + .3f, 22f); b.Pipe(k1 - .3f, 30f);
            b.Keep("bus_shelter", W + 4.5f, 0, "the bus shelter");
            b.Done(W, -12, 36);
        }

        static void SignHotel(Bld b)
        {
            // eight floors of tired hotel with a very large hammer on the roof
            const float W = 16.4f; b.LintelMat = Sn; b.Sills = false; b.Piece = 1.5f; float g = 4.6f, fh = 3.05f, th = .3f; float y = 0;
            b.Level(0, g, .4f, L(Ext(0, -1, 1, 's', .5f), Col(4.4f, Ma, .5f), Col(8.0f, Ma, .5f), Ext(11.6f, 0, 1, 'd', .4f), Ext(W - .5f, 1, 1, 'd', .5f)), Co, 0, "damask*:sofa,plant", "damask*:reception_desk+neon_sign", "damask*:chair,floor_lamp,table", "bare*:boiler,barrel,crate+crate"); y = g;
            string[] A = { "floral*:bed,chair", "stripe:bed", "p1*:armchair,floor_lamp", "p2*:bed", "damask:sofa", "nursery:bed", "tile*:bathtub", "p4*:desk+telly,chair", "p3:wardrobe,chair", "stripe*:table+telly,armchair", "tile:toilet,bathtub" }; int k = b.Pick(A.Length);
            for (int i = 0; i < 8; i++)
            {
                bool set = i >= 6; float x0 = set ? 1.9f : 0, x1 = set ? W - 1.9f : W; float s1 = 4.6f + (i & 1) * .5f, s2 = 11.6f - (i & 1) * .4f;
                var ws = L(Ext(x0, -1, 1, 'w', .5f), Stud(s1, (byte)(1 + i % 3)), new Wl(8.1f, .36f, Bk, 0, 'd', 0, .8f), Stud(s2, 2), Ext(x1 - .5f, 1, 1, i % 2 == 0 ? 'w' : 'd', .5f));
                b.Level(y, fh, th, ws, Co, 0, A[(k++ * 4) % A.Length], A[(k++ * 4) % A.Length], A[(k++ * 4) % A.Length], A[(k++ * 4) % A.Length]);
                // iron stairs at the back
                if (!set) { b.Slab(Fe, W, W + 1.45f, y, .1f, 0, Flr, 1.2f, 1.6f); b.Rail(W + .1f, W + 1.45f, y, .85f); b.Brace(Fe, W, y - .8f, W + .85f, y - .1f, .07f); }
                y += fh; if (i == 5) { b.Parapet(Bk, 0, .4f, y, .8f, 1); b.Parapet(Bk, W - .4f, .4f, y, .8f, 1); }
            }
            // the blade sign down the front, five letters
            for (int i = 0; i < 5; i++) { float sy = 8.2f + i * 1.75f; b.Box(St, -.95f, sy, -.12f, sy + 1.6f, Lit, 0, .3f); b.Box(St, -.75f, sy + 1.6f, -.35f, sy + 1.75f, 0, 1, .15f); }
            b.Slab(St, -.95f, 0, 8.2f, .14f, 1, 0, .25f, 2f); b.Slab(St, -.95f, 0, 8.2f + 5 * 1.75f + .12f, .12f, 1, 0, .25f, 2f);
            // the roof sign: legs, two booms, back braces, seven letters with one missing
            float r0 = 1.4f, r1 = W - 1.4f, sb = y + 1.7f; float[] legs = { 2.15f, 5.2f, 8.28f, 11.3f, W - 2.15f }; foreach (var x in legs) b.Post(St, x, .22f, y, sb, 1.7f, 1, .5f);
            for (int i = 0; i < 4; i++) { bool up = i % 2 == 0; b.Brace(St, legs[i] + .11f, up ? y + .3f : sb - .3f, legs[i + 1] - .11f, up ? sb - .3f : y + .3f, .13f, 'v', 'v', 1, .3f); }
            b.Slab(St, r0 - .6f, r1 + .6f, sb + .3f, .3f, 1, 0, .6f, 2.3f, legs); float lw = (r1 - r0 + .8f) / 7, lh = 3.4f, lb = sb + .3f; for (int i = 0; i < 7; i++) { float x = r0 - .4f + lw * i; if (i == 2) { b.Box(St, x + lw * .4f, lb, x + lw * .6f, lb + lh, 0, 1, .2f); continue; } b.Box(St, x + .1f, lb, x + lw - .1f, lb + lh * .5f, Lit, 0, .35f); b.Box(St, x + .1f, lb + lh * .5f, x + lw - .1f, lb + lh, Lit, 0, .35f); }
            b.Slab(St, r0 - .6f, r1 + .6f, lb + lh + .25f, .25f, 1, 0, .5f, 2.3f); b.Box(St, 7.0f, lb + lh + .25f, 9.6f, lb + lh + 1.9f, Lit, 0, .3f);
            b.Pipe(8.3f, 1.8f); b.Pipe(W - .25f, 9f); b.Pipe(8.3f, 15.5f); b.Pipe(.25f, 20f);
            b.Keep("phone_box", W + 4.4f, 0, "the phone box");
            b.Done(W + 1.45f, -12, 28);
        }

        static void Meridian(Bld b)
        {
            // a podium, a tower, a waist you could put your arms round, and more tower on top of that
            const float W = 42f, xc = 21f; b.Piece = 2.3f; b.LintelMat = Co; const float fh = 3.8f, th = .4f, bh = 2.7f; float y = 0;
            string[] O = { "office*:desk,chair,desk", "office:desk,plant", "office*:table,chair,chair", "office*:server,server,server", "office:filing_cabinet,desk", "p2*:sofa,plant", "office*:desk,bookcase", "p1*:table,chair,plant", "office:desk,chair,filing_cabinet", "p4*:desk,telly,chair", "damask*:sofa,floor_lamp", "bare:crate,barrel" };
            string D() => O[b.Pick(O.Length)];
            void Floor(float half, float[] cols, float fh_, string sp = null, int at = -1, char edge = 'g')
            {
                var ws = new List<Wl> { new Wl(xc - half, .18f, Gl, 0, edge) }; foreach (var c in cols) ws.Add(Col(xc + c, St, .42f)); ws.Add(new Wl(xc + half - .18f, .18f, Gl, 0, edge));
                var rs = new string[ws.Count - 1]; for (int i = 0; i < rs.Length; i++) rs[i] = i == at ? sp : D(); rs[0] = b.Pick("office*:plant", "office*:chair", "office:"); rs[rs.Length - 1] = b.Pick("office*:plant", "office:chair", "office*:");
                b.Level(y, fh_, th, ws.ToArray(), Co, 0, rs); y += fh_;
            }
            // a belt truss: two booms with posts and diagonals between. It gathers one set of columns onto another.
            void Belt(float half, float[] lower, float[] upper, float h)
            {
                var at = new List<float>(); foreach (var c in lower) at.Add(c); foreach (var c in upper) if (!at.Exists(q => MathF.Abs(q - c) < .8f)) at.Add(c); at.Add(-half + .25f); at.Add(half - .25f); at.Sort();
                for (int i = 0; i < at.Count; i++) b.Post(St, xc + at[i], .36f, y, y + h - .4f, 3f, 1, .6f);
                for (int i = 0; i + 1 < at.Count; i++) { float a = xc + at[i] + .18f, z = xc + at[i + 1] - .18f; if (z - a < .7f) continue; bool up = (i & 1) == 0; b.Brace(St, a, up ? y + .3f : y + h - .7f, z, up ? y + h - .7f : y + .3f, .26f, 'v', 'v', 1, .6f); }
                var cuts = new List<float>(); foreach (var c in at) cuts.Add(xc + c); b.RoomAt(xc - half + .1f, y, xc + half - .1f, y + h - .4f, Skins.Bare, false);
                y += h; b.Slab(St, xc - half, xc + half, y, .4f, 1, Flr, 2.1f, 2.6f, cuts.ToArray());
            }
            float[] pc = { -18f, -14f, -9.6f, -4.8f, 0, 4.8f, 9.6f, 14f, 18f }, tc = { -9.6f, -4.8f, 0, 4.8f, 9.6f }, wc = { -4.2f, 0, 4.2f }, uc = { -7.6f, -3.8f, 0, 3.8f, 7.6f };
            // podium
            {
                var ws = new List<Wl> { new Wl(0, .6f, Sn, 0, 's', -1, .9f) }; foreach (var c in pc) ws.Add(Col(xc + c, MathF.Abs(c) > 10 ? Ma : St, MathF.Abs(c) > 10 ? .6f : .7f)); ws.Add(new Wl(W - .6f, .6f, Sn, 0, 's', 1, .9f));
                b.Level(y, 5.2f, .45f, ws.ToArray(), Co, 0, "p1*:plant", "p1*:sofa,plant", "p1*:plant,chair", "p1*:reception_desk", "damask*:grandfather_clock,sofa", "p1*:reception_desk", "p1*:plant,vending", "tile*:table,chair,chair", "tile*:cooker,sink,barrel", "tile:"); y += 5.2f;
            }
            Floor(21f, pc, 4.2f); Floor(20.4f, new[] { -18f, -14f, -9.6f, -4.8f, 0, 4.8f, 9.6f, 14f, 18f }, 4.0f);
            foreach (int s in new[] { -1, 1 }) { b.Put("plant", xc + s * 13.5f, y); b.Put("plant", xc + s * 16f, y); b.Box(Co, xc + s * 20.2f - .15f, y, xc + s * 20.2f + .15f, y + .9f, 0, 0, 2.1f); }
            // the tower
            Belt(11.4f, tc, tc, bh); for (int i = 0; i < 7; i++) Floor(11.4f, tc, fh);
            Belt(11.4f, tc, wc, 3.0f);
            // the waist
            for (int i = 0; i < 4; i++) Floor(5.6f, wc, fh);
            // out again
            foreach (int s in new[] { -1, 1 }) b.Brace(St, xc + s * 5.6f, y - 3.0f, xc + s * 7.7f, y - .0f, .34f, 'v', 'h', 1, .7f, 2f);
            b.Slab(St, xc - 9.2f, xc + 9.2f, y + .45f, .45f, 1, Flr, 2.1f, 2.6f, xc - 7.6f, xc - 4.2f, xc, xc + 4.2f, xc + 7.6f); y += .45f;
            Belt(9.2f, wc, uc, 3.0f); for (int i = 0; i < 6; i++) Floor(9.2f, uc, fh);
            // crown, stepped, then the spire
            Belt(9.2f, uc, new[] { -3.8f, 0, 3.8f }, 2.4f); Floor(6.0f, new[] { -3.8f, 0, 3.8f }, 4.4f, "damask*:sofa,plant", 1); b.Rail(xc - 8.8f, xc - 6.2f, y - 4.4f); b.Rail(xc + 6.2f, xc + 8.8f, y - 4.4f);
            foreach (int s in new[] { -1, 1 }) b.Brace(St, xc + s * 5.6f, y, xc + s * .55f, y + 5.2f, .3f, 'h', 'v', 1, 1.2f, 2f);
            b.Post(St, xc, 1.1f, y, y + 5.6f, 1.9f, 0, .6f); b.Post(St, xc, .7f, y + 5.6f, y + 10.4f, 2.4f, 0, .4f); b.Post(St, xc, .36f, y + 10.4f, y + 15.2f, 2.4f, 0, .2f); b.Box(Gl, xc - .2f, y + 15.2f, xc + .2f, y + 15.7f, Lit, 1, .2f);
            b.Pipe(xc - 9.6f, 3f); b.Pipe(xc + 4.8f, 12f); b.Pipe(xc, 25f); b.Pipe(xc + 9.6f, 35f); b.Pipe(xc - 4.2f, 50f); b.Pipe(xc + 3.8f, 70f);
            b.Keep("memorial_clock", W + 6f, 0, "the memorial clock");
            b.Done(W, -13, 56, 2.5f);
        }

        static void Yard(Bld b)
        {
            // ours. Dad built the workshop, you built the rest, and none of it was ever quite finished.
            const float W = 24f; b.Sills = false; b.LintelMat = Ti; b.LintelSkin = 0;
            // the crew hut
            b.Stack(Ti, 0, .2f, 0, .9f, .45f, 1); b.Box(Gl, .06f, .9f, .14f, 1.9f, Lit, 0, 1.4f); b.Box(Ti, 0, 1.9f, .2f, 2.3f, 0, 1); b.Stack(Ti, 3.7f, .2f, 0, 2.3f, .77f, 1); b.Slab(Ti, 0, 3.9f, 2.42f, .12f, 0, Flr, 2f, 1.3f); b.Fill(.2f, 3.7f, 0, 2.3f, "stripe*:armchair,table+telly,chair");
            var r = Bld.RoofSpec.House(Tl, 2); r.Tr = .1f; r.Tt = .07f; r.OverL = .3f; r.OverR = 0; r.Attic = "bare"; b.Gable(0, 3.9f, 2.42f, .9f, r); b.Post(Fe, 3.3f, .16f, 2.42f, 3.0f, 1f); b.P.Blocks.RemoveAt(b.P.Blocks.Count - 1);
            // the workshop: brick, two tall storeys, a hoist beam, a saw-tooth roof
            float x0 = 3.9f, x1 = 15.4f, g = 3.6f, g2 = g + 3.1f; var ws = L(Ext(x0, 0, 0, 'd'), Col(7.7f, Fe, .2f), Col(11.5f, Fe, .2f), Ext(x1 - .45f, 0, 0, 'd'));
            b.Level(0, g, .3f, ws, Ti, 2, "bare*:table,barrel,crate", "bare*:boiler,shelf_pots", "bare*:crate+crate,lawnmower");
            b.Level(g, 3.1f, .28f, L(Ext(x0, -1, 0, 'w'), Stud(8.2f, Skins.Stripe), Stud(11.9f, Skins.Floral), Ext(x1 - .45f, 1, 0, 'w')), Ti, 0, "office*:desk,filing_cabinet,chair", "floral*:sofa,floor_lamp", "tile:cooker,sink");
            float bay = (x1 - x0) / 3; for (int i = 0; i < 3; i++)
            {
                float a = x0 + bay * i, z = a + bay; // upright glass on the left, long slope down to the right
                b.Box(Ti, a, g2, a + .2f, g2 + .3f, 0, 1, 1.9f); b.Box(Gl, a + .06f, g2 + .3f, a + .14f, g2 + 1.35f, Lit, 0, 1.8f); b.Box(Ti, a, g2 + 1.35f, a + .2f, g2 + 1.6f, 0, 1, 1.9f);
                b.Slope(Ti, a - .08f, g2 + 1.7f, z - .19f, g2 - .01f, .12f, 1.8f); b.Slope(Tl, a - .08f, g2 + 1.7f, z - .19f, g2 - .01f, .1f, 1.3f, 1, .12f);
                b.Post(Ti, a + bay * .5f, .16f, g2, g2 + 1.7f - (bay * .5f + .16f) * (1.71f / (bay - .11f)), 1.4f); int n = 4; for (int k = 0; k < n; k++) b.RoomAt(a + .15f, g2 + 1.5f * k / n, z - .2f - (bay - .4f) * (k + .3f) / n, g2 + 1.5f * (k + 1) / n, Skins.Bare, false);
            }
            // the board along the front with our name on it
            // the sorting shed on steel legs, skips under it
            float s0 = x1, s1 = W, top = 5.0f; foreach (float x in new[] { s0 + 4.2f, s1 - .2f }) b.Post(St, x, .26f, 0, top - .35f, 1.6f, 1, .5f); b.Slab(St, s0, s1, top, .35f, 1, Flr, 1.4f, 2.1f, s0 + 4.2f); b.Brace(St, s1 - .33f, top - 1.4f, s1 - 1.5f, top - .35f, .14f, 'v', 'h', 1, .4f); b.Brace(St, s0 + 4.33f, top - 1.4f, s0 + 5.4f, top - .35f, .14f, 'v', 'h', 1, .4f);
            b.RoomAt(s0, 0, s1 - .2f, top - .35f, Skins.Paint2, true); b.Row(s0 + .1f, s0 + 4.0f, 0, 4f, "crate+crate,barrel,barrel"); b.Row(s0 + 4.4f, s1 - .4f, 0, 4f, "crate,_,crate+crate");
            // on top of it: a water tank and the vane
            b.Tank(s0 + 1.2f, s0 + 4.4f, top, 1.3f, 1.7f); float ly = top + 1.3f + .12f + 1.7f; b.Slab(Fe, s0 + 1.1f, s0 + 4.5f, ly + .1f, .1f, 0, Flr, 1.1f, 1.8f); b.Put("weathervane", s0 + 2.8f, ly + .1f);
            b.Put("crate", s1 - 2.45f, top); b.Rail(s0 + 4.7f, s1, top);
            // the chimney Dad is proudest of
            b.Pipe(x0 + .2f, 1.4f); b.Pipe(x1 - .2f, 4.6f); b.Pipe(s0 + 2.8f, 6.2f);
            b.Keep("bench", W + 4.2f, 0, "the bench");
            b.Done(W, -12, 34);
        }
    }
}
