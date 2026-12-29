// What still stands is a frame of stiff joints. Its real loads are found by an exact statics solve (skyline Cholesky, three unknowns
// per block), done a slice per tick and restarted from the first row that changed. The ordering puts the top of the building first,
// so knocking out something low down costs little. Joints that carry more than they were built for creak, wait, then go.
using System;
using System.Collections.Generic;

namespace DBF.Sim
{
    public sealed partial class Site
    {
        public struct Bond
        {
            public int A, B, NextA, NextB;      // blocks; B = -1: the ground
            public float X, Y, Nx, Ny, L;       // middle of the joint in the drawing, normal from A to B, length
            public double Kn, Kt, Kr;
            public float St, Sc, Ss;            // strengths, kN per metre: pulled apart, crushed, slid
            public float Tough, Hp, Over, Pause, R; // R = load / strength
            public bool Alive, InK;
        }
        Bond[] bonds = new Bond[1024]; int bondCount;
        public Bond[] Bonds { get { return bonds; } }
        public int BondCount { get { return bondCount; } }
        bool looseCheck, loadsChanged;
        int NextBond(int e, int block) { return bonds[e].A == block ? bonds[e].NextA : bonds[e].NextB; }

        // kN/m a joint holds whatever it carried in the drawing, when pulled apart. Shear is 1.6 times and crushing 14 times that.
        static readonly float[] Pull = { 15f, 7f, 34f, 40f, 170f, 5f, 6f, 17f, 8f, 110f, 20f };
        static readonly double[] Stiff = { 1.0, .5, .6, 2.5, 12, .7, .4, 1.5, .5, 8, 1.5 };

        // skyline matrix
        int[] rowOf = new int[1024], blockAt = new int[1024]; int rows;
        int[] ptr = new int[4], fc0 = new int[4], fcol = new int[4];
        double[] L = new double[1024], rhs = new double[4], uu = new double[4];
        int factorAt, factorFrom; bool factoring;
        const int Budget = 2600000;              // multiply-adds per tick
        public long LastFlops;

        void BuildStructure()
        {
            bondCount = 0; looseCheck = false; loadsChanged = true; for (int k = 0; k < blowT.Length; k++) blowT[k] = -9999;
            // joints between everything that touches
            for (int i = 0; i < n0; i++)
            {
                if (IsFree(i) || (blocks[i].Flags & BlockFlags.Keep) != 0) { if (!IsFree(i)) GroundBond(i); continue; }
                float ex = Abs(wc[i]) * blocks[i].Hx + Abs(ws[i]) * blocks[i].Hy + .07f, ey = Abs(ws[i]) * blocks[i].Hx + Abs(wc[i]) * blocks[i].Hy + .07f;
                int st = ++stampNow; stamp[i] = st;
                for (int cy = CellY(wy[i] - ey); cy <= CellY(wy[i] + ey); cy++) for (int cx = CellX(wx[i] - ex); cx <= CellX(wx[i] + ex); cx++)
                        for (int e = sHead[cy * gridW + cx]; e >= 0; e = sNext[e])
                        {
                            int j = sBlock[e]; if (j <= i || stamp[j] == st) continue; stamp[j] = st;
                            if (IsFree(j) || (blocks[j].Flags & BlockFlags.Keep) != 0 || !Overlap(i, j, wx[i], wy[i], ex, ey)) continue;
                            Contact c = default(Contact);
                            if (!BoxBox(i, j, .06f, ref c)) continue;
                            float len = c.N < 2 ? 0 : MathF.Sqrt((c.P0.X - c.P1.X) * (c.P0.X - c.P1.X) + (c.P0.Y - c.P1.Y) * (c.P0.Y - c.P1.Y));
                            bool square = Abs(ws[i] * wc[j] - wc[i] * ws[j]) < .02f;
                            if (square && len < .05f) continue;
                            if (!square) len = Math.Max(len, .14f);
                            float mx = c.N < 2 ? c.P0.X : (c.P0.X + c.P1.X) * .5f, my = c.N < 2 ? c.P0.Y : (c.P0.Y + c.P1.Y) * .5f;
                            AddBond(i, j, mx, my, c.Nx, c.Ny, len);
                        }
                GroundBond(i);
            }
            // order: along the shorter way across the building, top first
            rows = 0;
            if (rowOf.Length < n0) { rowOf = new int[n0]; blockAt = new int[n0]; }
            var key = new float[n0]; var idx = new int[n0];
            for (int i = 0; i < n0; i++) { idx[i] = i; key[i] = -wy[i] * 1000 + wx[i] * .1f; }
            Array.Sort(key, idx); SetOrder(idx); long c1 = Envelope(false);
            for (int i = 0; i < n0; i++) { idx[i] = i; key[i] = wx[i] * 1000 - wy[i] * .1f; }
            Array.Sort(key, idx); SetOrder(idx); long c2 = Envelope(false);
            if (c1 <= c2 * 1.5) { for (int i = 0; i < n0; i++) { idx[i] = i; key[i] = -wy[i] * 1000 + wx[i] * .1f; } Array.Sort(key, idx); SetOrder(idx); }
            Envelope(true);
            factorAt = 0; factorFrom = 0; factoring = false; pressCount = 0; Array.Clear(pressed, 0, pressed.Length); Array.Clear(pressX, 0, pressX.Length); Array.Clear(pressY, 0, pressY.Length);
        }
        void SetOrder(int[] idx) { rows = 0; for (int k = 0; k < idx.Length; k++) { rowOf[idx[k]] = rows; blockAt[rows++] = idx[k]; } }

        long Envelope(bool allocate)
        {
            if (allocate && ptr.Length < rows * 3 + 3) { ptr = new int[rows * 3 + 3]; fc0 = new int[rows * 3 + 3]; fcol = new int[rows * 3 + 3]; rhs = new double[rows * 3 + 3]; uu = new double[rows * 3 + 3]; }
            long cost = 0; int size = 0;
            for (int r = 0; r < rows; r++)
            {
                int m = r, a = blockAt[r];
                for (int e = firstBond[a]; e >= 0; e = NextBond(e, a)) { int j = bonds[e].A == a ? bonds[e].B : bonds[e].A; if (j >= 0 && rowOf[j] < m) m = rowOf[j]; }
                long w = (r - m) * 3 + 2; cost += w * w * 3;
                if (allocate) for (int q = 0; q < 3; q++) { int i = r * 3 + q; fc0[i] = m * 3; ptr[i] = size; size += i - m * 3 + 1; }
            }
            if (allocate && L.Length < size) L = new double[size];
            return cost;
        }

        void GroundBond(int i)
        {
            float ex = Abs(wc[i]) * blocks[i].Hx + Abs(ws[i]) * blocks[i].Hy, ey = Abs(ws[i]) * blocks[i].Hx + Abs(wc[i]) * blocks[i].Hy;
            if ((blocks[i].Flags & BlockFlags.Anchor) == 0 && wy[i] - ey > .06f) return;
            AddBond(i, -1, wx[i], Math.Max(0, wy[i] - ey), 0, -1, ex * 2);
        }

        void AddBond(int a, int b, float x, float y, float nx, float ny, float len)
        {
            if (bondCount >= bonds.Length) Array.Resize(ref bonds, bondCount * 2);
            ref Bond o = ref bonds[bondCount]; o = default(Bond);
            int ma = (int)blocks[a].Mat, mb = b >= 0 ? (int)blocks[b].Mat : ma;
            o.A = a; o.B = b; o.X = x; o.Y = y; o.Nx = nx; o.Ny = ny; o.L = len; o.Hp = 1; o.Alive = true;
            o.NextA = firstBond[a]; firstBond[a] = bondCount; o.NextB = -1;
            if (b >= 0) { o.NextB = firstBond[b]; firstBond[b] = bondCount; }
            float d = b >= 0 ? Abs((wx[b] - wx[a]) * nx + (wy[b] - wy[a]) * ny) : Abs(wy[a] - y); if (d < .12f) d = .12f;
            double E = 1e5 * 2 / (1 / Stiff[ma] + 1 / Stiff[mb]);
            if (Infill(ma) || Infill(mb)) E *= .03;                     // panes and partitions fill holes, they hold nothing up
            o.Kn = E * len / d; o.Kt = o.Kn * .4; o.Kr = o.Kn * len * len / 12;
            float p = Math.Min(Pull[ma], Pull[mb]) * Math.Max(.05f, bp.BondScale);
            o.St = p; o.Ss = p * 1.6f; o.Sc = p * 14; o.Tough = Math.Min(Tuning.Tough[ma], Tuning.Tough[mb]); o.Pause = Rnd(.15f, .75f);
            bondCount++;
        }

        static bool Infill(int m) { return m == (int)Mat.Glass || m == (int)Mat.Plaster || m == (int)Mat.Tile; }
        void InitStrengths()
        {
            for (int e = 0; e < bondCount; e++) bonds[e].InK = bonds[e].Alive;
            looseCheck = false;
            DropUnanchoredAtStart();
            SyncK(); factorAt = 0; Factor(long.MaxValue); factoring = false; factorFrom = rows; structChanged = false; stressLive = false; weak = 1; SolveLoads(); loadsChanged = false;
            float sf = Math.Max(1.15f, bp.SafetyFactor * 1.45f);
            for (int e = 0; e < bondCount; e++)
            {
                ref Bond b = ref bonds[e]; if (!b.Alive) continue;
                Load(ref b, out float N, out float V, out float M);
                float t = N > 0 ? (Abs(M) - .4f * N * b.L) * 6 / (b.L * b.L) : (6 * Abs(M) / b.L - N) / b.L, c = (6 * Abs(M) / b.L + N) / b.L, s = Abs(V) / b.L;
                b.St = Math.Max(b.St, sf * t); b.Sc = Math.Max(b.Sc, sf * c); b.Ss = Math.Max(b.Ss, sf * s);
                b.R = Ratio(ref b, N, V, M);
            }
        }

        /// The drawing may hold pieces that touch nothing. They are tied to the nearest neighbour so an untouched building always stands.
        void DropUnanchoredAtStart()
        {
            for (int guard = 0; guard < 400; guard++)
            {
                int st = Flood(); int lost = -1;
                for (int i = 0; i < n0; i++) if (blocks[i].Body == Stand && !IsFree(i) && stamp[i] != st) { lost = i; break; }
                if (lost < 0) return;
                int near = -1; float bd = 1e9f;
                for (int j = 0; j < n0; j++)
                {
                    if (stamp[j] != st || blocks[j].Body != Stand || (blocks[j].Flags & BlockFlags.Keep) != 0) continue;
                    float dx = Math.Max(0, Abs(wx[lost] - wx[j]) - blocks[lost].Hx - blocks[j].Hx), dy = Math.Max(0, Abs(wy[lost] - wy[j]) - blocks[lost].Hy - blocks[j].Hy), d = dx * dx + dy * dy;
                    if (d < bd) { bd = d; near = j; }
                }
                if (near < 0) { AddBond(lost, -1, wx[lost], Math.Max(0, wy[lost] - blocks[lost].Hy), 0, -1, blocks[lost].Hx * 2); }
                else
                {
                    float dx = wx[near] - wx[lost], dy = wy[near] - wy[lost], l = MathF.Sqrt(dx * dx + dy * dy); if (l < .01f) { dx = 0; dy = -1; l = 1; }
                    AddBond(lost, near, (wx[near] + wx[lost]) * .5f, (wy[near] + wy[lost]) * .5f, dx / l, dy / l, .2f);
                }
                bonds[bondCount - 1].InK = true;
                Envelope(true); Patched++;
            }
        }
        public int Patched;                      // blocks in the drawing that touched nothing: a hint for whoever draws

        int Flood()
        {
            int st = ++stampNow, n = 0;
            for (int e = 0; e < bondCount; e++) if (bonds[e].Alive && bonds[e].B < 0 && blocks[bonds[e].A].Body == Stand && stamp[bonds[e].A] != st) { stamp[bonds[e].A] = st; tmpA[n++] = bonds[e].A; }
            for (int q = 0; q < n; q++)
            {
                int a = tmpA[q];
                for (int e = firstBond[a]; e >= 0; e = NextBond(e, a))
                {
                    if (!bonds[e].Alive) continue; int j = bonds[e].A == a ? bonds[e].B : bonds[e].A;
                    if (j < 0 || stamp[j] == st || blocks[j].Body != Stand) continue;
                    stamp[j] = st; tmpA[n++] = j;
                }
            }
            return st;
        }

        /// Every part of the building that lost its way to the ground becomes one falling body.
        void DropUnanchored()
        {
            looseCheck = false;
            int st = Flood();
            for (int i = 0; i < n0; i++)
            {
                if (blocks[i].Body != Stand || stamp[i] == st) continue;
                int n = 0; tmpB[n++] = i; stamp[i] = st; float m = 0, x = 0, y = 0, jx = 0, jy = 0;
                for (int q = 0; q < n; q++)
                {
                    int a = tmpB[q];
                    m += blocks[a].Mass; x += wx[a] * blocks[a].Mass; y += wy[a] * blocks[a].Mass; jx += pushX[a]; jy += pushY[a];
                    for (int e = firstBond[a]; e >= 0; e = NextBond(e, a))
                    {
                        if (!bonds[e].Alive) continue; int j = bonds[e].A == a ? bonds[e].B : bonds[e].A;
                        if (j < 0 || stamp[j] == st || blocks[j].Body != Stand) continue;
                        stamp[j] = st; tmpB[n++] = j;
                    }
                }
                x /= m; y /= m;
                float I = 0, l = 0;
                for (int q = 0; q < n; q++) { int a = tmpB[q]; float dx = wx[a] - x, dy = wy[a] - y; I += blocks[a].Mass * (dx * dx + dy * dy + .1f); l += dx * pushY[a] - dy * pushX[a]; pushX[a] = pushY[a] = 0; extX[a] = extY[a] = 0; RowChanged(a); blocks[a].Stress = 0; }
                staticDirt += n;
                float vx = Clamp(jx / m, -5, 5), vy = Clamp(jy / m, -3, 3), w = Clamp(l / Math.Max(I, .01f), -2.5f, 2.5f);
                // sleepers on it start to move with it
                float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
                for (int q = 0; q < n; q++) { int a = tmpB[q]; x0 = Math.Min(x0, wx[a] - blocks[a].Hx - .1f); x1 = Math.Max(x1, wx[a] + blocks[a].Hx + .1f); y0 = Math.Min(y0, wy[a] - blocks[a].Hy - .1f); y1 = Math.Max(y1, wy[a] + blocks[a].Hy + .15f); }
                WakeBox(x0, y0, x1, y1);
                // a tall piece goes over like a tree, towards the side that has nothing under it any more
                if (y1 - y0 > 2.2f * (x1 - x0) && y0 > .2f || y1 - y0 > 6 && y1 - y0 > 1.5f * (x1 - x0))
                {
                    float sm = 0, sx = 0; for (int k = 0; k < n0; k++) if (blocks[k].Body == Stand && stamp[k] == st && blocks[k].Prop < 0 && wy[k] < y0 + 1.5f && wx[k] > x0 - 1 && wx[k] < x1 + 1 && tmpIsland(k, n)) { float g = blocks[k].Mass * (wy[k] > y0 - 2 ? 1 : .3f); sm += g; sx += g * wx[k]; }
                    float off = sm > 0 ? x - sx / sm : 0; if (Abs(w) < .25f) w = Clamp(w - (Abs(off) > .08f ? (off > 0 ? 1 : -1) : Rnd() < .5f ? 1 : -1) * Math.Min(.2f, .9f / (y1 - y0)), -.6f, .6f);
                }
                int bi = NewBody(tmpB, 0, n, vx, vy, w, x, y);
                for (int q = 0; q < n; q++) if (IsKeepsake(tmpB[q])) FoundProp(tmpB[q]);
                Fell(m); Emit(Ev.Release, x, y, m, blocks[i].Mat, bi, blocks[i].Prop);
            }
        }

        bool tmpIsland(int k, int n) { for (int q = 0; q < n; q++) if (tmpB[q] == k) return false; return true; }

        void KillBond(int e)
        {
            ref Bond b = ref bonds[e]; if (!b.Alive) return;
            b.Alive = false; b.R = 0;
            if (blocks[b.A].Body == Stand) RowChanged(b.A); if (b.B >= 0 && blocks[b.B].Body == Stand) RowChanged(b.B);
        }
        /// A joint gives way, in the standing building or inside something that is falling.
        void BreakBond(int e)
        {
            ref Bond b = ref bonds[e]; if (!b.Alive) return;
            KillBond(e);
            int bi = blocks[b.A].Body;
            if (bi == Stand) { looseCheck = true; RowChanged(b.A); if (b.B >= 0) RowChanged(b.B); }
            else MarkDirty(bi);
        }
        void RowChanged(int i) { if (i < n0 && rowOf[i] < factorFrom) factorFrom = rowOf[i]; structChanged = true; }
        bool structChanged;

        void AddPress(int i, float px, float py)
        {
            // momentum per tick to a smoothed force; a blow is short, so only part of it counts as load
            pressX[i] += px * (.05f / Dt); pressY[i] += py * (.05f / Dt);
            if (!pressed[i]) { pressed[i] = true; pressList[pressCount++] = i; }
        }
        float[] pressX = new float[1024], pressY = new float[1024]; bool[] pressed = new bool[1024]; int[] pressList = new int[1024]; int pressCount;

        void SyncK()
        {
            for (int e = 0; e < bondCount; e++) bonds[e].InK = bonds[e].Alive && blocks[bonds[e].A].Body == Stand;
            if (liveK.Length < n0) liveK = new bool[n0];
            for (int i = 0; i < n0; i++) liveK[i] = blocks[i].Body == Stand;
            if (pressX.Length < n0) { pressX = new float[n0]; pressY = new float[n0]; pressed = new bool[n0]; pressList = new int[n0]; }
        }

        bool[] liveK = new bool[1024];                 // who was standing when this solve began

        // ---- the solve --------------------------------------------------------------------------------------------------------------
        unsafe bool Factor(long budget)
        {
            long spent = 0; double* D = stackalloc double[9];
            fixed (double* l0 = L)
            {
                while (factorAt < rows)
                {
                    int r = factorAt, a = blockAt[r], b0 = r * 3;
                    bool live = liveK[a];
                    int m = r;
                    if (live) for (int e = firstBond[a]; e >= 0; e = NextBond(e, a)) { ref Bond b = ref bonds[e]; if (!b.InK) continue; int j = b.A == a ? b.B : b.A; if (j >= 0 && rowOf[j] < m) m = rowOf[j]; }
                    int f = m * 3;
                    for (int q = 0; q < 3; q++) { int i = b0 + q; fcol[i] = f; double* li = l0 + ptr[i] - fc0[i]; for (int k = f; k <= i; k++) li[k] = 0; }
                    double* l1 = l0 + ptr[b0] - fc0[b0], l2 = l0 + ptr[b0 + 1] - fc0[b0 + 1], l3 = l0 + ptr[b0 + 2] - fc0[b0 + 2];
                    if (!live) { l1[b0] = 1; l2[b0 + 1] = 1; l3[b0 + 2] = 1; factorAt++; spent += 4; continue; }
                    for (int k = 0; k < 9; k++) D[k] = 0;
                    for (int e = firstBond[a]; e >= 0; e = NextBond(e, a))
                    {
                        ref Bond b = ref bonds[e]; if (!b.InK) continue;
                        int j = b.A == a ? b.B : b.A;
                        double nx = b.Nx, ny = b.Ny, tx = -ny, ty = nx, rx = b.X - qx[a], ry = b.Y - qy[a], rn = rx * ny - ry * nx, rt = rx * ty - ry * tx;
                        double kn = b.Kn, kt = b.Kt, kr = b.Kr;
                        D[0] += kn * nx * nx + kt * tx * tx; D[3] += kn * ny * nx + kt * ty * tx; D[4] += kn * ny * ny + kt * ty * ty;
                        D[6] += kn * rn * nx + kt * rt * tx; D[7] += kn * rn * ny + kt * rt * ty; D[8] += kn * rn * rn + kt * rt * rt + kr;
                        if (j < 0 || rowOf[j] >= r) continue;
                        double sx = b.X - qx[j], sy = b.Y - qy[j], sn = sx * ny - sy * nx, sT = sx * ty - sy * tx; int c = rowOf[j] * 3;
                        l1[c] -= kn * nx * nx + kt * tx * tx; l1[c + 1] -= kn * nx * ny + kt * tx * ty; l1[c + 2] -= kn * nx * sn + kt * tx * sT;
                        l2[c] -= kn * ny * nx + kt * ty * tx; l2[c + 1] -= kn * ny * ny + kt * ty * ty; l2[c + 2] -= kn * ny * sn + kt * ty * sT;
                        l3[c] -= kn * rn * nx + kt * rt * tx; l3[c + 1] -= kn * rn * ny + kt * rt * ty; l3[c + 2] -= kn * rn * sn + kt * rt * sT + kr;
                    }
                    l1[b0] = D[0]; l2[b0] = D[3]; l2[b0 + 1] = D[4]; l3[b0] = D[6]; l3[b0 + 1] = D[7]; l3[b0 + 2] = D[8];
                    for (int q = 0; q < 3; q++)
                    {
                        int i = b0 + q; double* li = q == 0 ? l1 : q == 1 ? l2 : l3; double sq = 0;
                        for (int k = f; k < i; k++)
                        {
                            int fk = fcol[k], s = fk > f ? fk : f; double* lk = l0 + ptr[k] - fc0[k];
                            double v = (li[k] - Dot(li + s, lk + s, k - s)) / lk[k];
                            li[k] = v; sq += v * v;
                        }
                        double d = li[i] - sq; li[i] = d > 1e-3 ? Math.Sqrt(d) : 1e6;
                    }
                    long w = b0 - f + 3; spent += w * w * 3 / 2 + 60; factorAt++;
                    if (spent > budget) break;
                }
            }
            LastFlops = spent;
            return factorAt >= rows;
        }
        static unsafe double Dot(double* a, double* b, int n)
        {
            double s0 = 0, s1 = 0, s2 = 0, s3 = 0; int i = 0;
            for (; i + 4 <= n; i += 4) { s0 += a[i] * b[i]; s1 += a[i + 1] * b[i + 1]; s2 += a[i + 2] * b[i + 2]; s3 += a[i + 3] * b[i + 3]; }
            for (; i < n; i++) s0 += a[i] * b[i];
            return s0 + s1 + s2 + s3;
        }

        unsafe void SolveLoads()
        {
            int n = rows * 3;
            for (int r = 0; r < rows; r++)
            {
                int a = blockAt[r], i = r * 3;
                if (!liveK[a] || blocks[a].Body != Stand) { uu[i] = uu[i + 1] = uu[i + 2] = 0; continue; }
                uu[i] = extX[a] + pressX[a]; uu[i + 1] = extY[a] + pressY[a] - blocks[a].Mass * G; uu[i + 2] = 0;
            }
            fixed (double* l0 = L, u = uu)
            {
                for (int i = 0; i < n; i++) { int f = fcol[i]; double* li = l0 + ptr[i] - fc0[i]; u[i] = (u[i] - Dot(li + f, u + f, i - f)) / li[i]; }
                for (int i = n - 1; i >= 0; i--) { int f = fcol[i]; double* li = l0 + ptr[i] - fc0[i]; double v = u[i] / li[i]; u[i] = v; if (v != 0) for (int k = f; k < i; k++) u[k] -= li[k] * v; }
            }
        }

        void Load(ref Bond b, out float N, out float V, out float M)
        {
            int i = rowOf[b.A] * 3; double nx = b.Nx, ny = b.Ny, tx = -ny, ty = nx;
            double rx = b.X - qx[b.A], ry = b.Y - qy[b.A], th = uu[i + 2], dx = -(uu[i] - th * ry), dy = -(uu[i + 1] + th * rx), da = -th;
            if (b.B >= 0) { int j = rowOf[b.B] * 3; double sx = b.X - qx[b.B], sy = b.Y - qy[b.B], tj = uu[j + 2]; dx += uu[j] - tj * sy; dy += uu[j + 1] + tj * sx; da += tj; }
            N = (float)(-b.Kn * (dx * nx + dy * ny)); V = (float)(b.Kt * (dx * tx + dy * ty)); M = (float)(b.Kr * da);
            if (Bad(N)) N = 0; if (Bad(V)) V = 0; if (Bad(M)) M = 0;
        }

        /// For tests: what a joint carries, in words.
        public string Explain(int e) { ref Bond b = ref bonds[e]; Load(ref b, out float N, out float V, out float M); return $"N {N:0.0} V {V:0.0} M {M:0.0}"; }

        float Ratio(ref Bond b, float N, float V, float M)
        {
            // what is squeezed together does not tear: it rocks, and only goes when the weight leaves the joint altogether
            float am = Abs(M), hp = Math.Max(b.Hp, .05f), t = N > 0 ? am / (.46f * N * b.L + b.St * hp * b.L * b.L / 6) : (6 * am / b.L - N) / b.L / (b.St * hp);
            float c = (6 * am / b.L * .6f + N) / b.L / (b.Sc * hp), s = (Abs(V) - .5f * Math.Max(N, 0)) / b.L / (b.Ss * hp);
            float r = Math.Max(t, Math.Max(c, s)); return r > 0 ? r : 0;
        }

        // A collapse feeds on the blow that started it and dies away sideways, so a long building comes down in bites.
        readonly float[] blowX = new float[6]; readonly int[] blowT = new int[6]; int blowAt;
        void Blow(float x)
        {
            for (int k = 0; k < blowX.Length; k++) if (tick - blowT[k] < 480 && Abs(blowX[k] - x) < .8f) { blowT[k] = tick; return; }
            if (allow < totalMass * Nudge) { allow = Math.Max(allow, totalMass * Nudge); proofDue = true; fellAt = Math.Max(fellAt, tick - 60); }
            blowX[blowAt] = x; blowT[blowAt] = tick; blowAt = (blowAt + 1) % blowX.Length;
        }
        float Reach(float x)
        {
            if (isDown) return 1; float d = 1e9f; for (int k = 0; k < blowX.Length; k++) if (tick - blowT[k] < 480 && Abs(blowX[k] - x) < d) d = Abs(blowX[k] - x);
            return 1f / (1f + bp.Spread * Clamp(d - 2.4f, 0, 12));
        }

        float heldWas = 1; int creakAt; float weak = 1;             // weak < 1: after the building counts as down the rest is let go gently
        void StructureTick()
        {
            // loads from what leans and hits: they fade
            if (pressCount > 0)
            {
                int keep = 0;
                for (int k = 0; k < pressCount; k++)
                {
                    int i = pressList[k]; pressX[i] *= .82f; pressY[i] *= .82f;
                    if (blocks[i].Body != Stand || Abs(pressX[i]) + Abs(pressY[i]) < .3f) { pressX[i] = pressY[i] = 0; pressed[i] = false; } else pressList[keep++] = i;
                    pushX[i] *= .92f; pushY[i] *= .92f;
                }
                pressCount = keep; loadsChanged = true;
            }
            if (!factoring && structChanged)
            {
                structChanged = false; SyncK(); factorAt = Math.Min(factorFrom, rows); factorFrom = rows; factoring = true;
            }
            bool fresh = false;
            if (factoring) { if (Factor(Budget)) { factoring = false; fresh = true; } }
            else if (loadsChanged && (tick & 1) == 0) fresh = true;
            if (fresh)
            {
                loadsChanged = pressCount > 0; SolveLoads(); float held = Held(); heldWas = held;
                for (int e = 0; e < bondCount; e++)
                {
                    ref Bond b = ref bonds[e]; if (!b.Alive || !b.InK) continue;
                    Load(ref b, out float N, out float V, out float M); b.R = Ratio(ref b, N, V, M) / weak * Reach(b.X) * held;
                }
                stressLive = true;
            }
            if (Held() != heldWas && !factoring) loadsChanged = stressLive = true;
            Proof();
            if (!stressLive) return;
            // patience: an overloaded joint holds for a moment
            bool any = false; float worst = 0; int wb = -1; looks = 24;
            for (int e = 0; e < bondCount; e++)
            {
                ref Bond b = ref bonds[e]; if (!b.Alive || !b.InK) continue;
                if (b.R > 1)
                {
                    any = true; float over = Math.Min(b.R, 9) - 1;
                    b.Over += Dt * (.55f + 1.9f * over);
                    if (b.R > worst) { worst = b.R; wb = e; }
                    if (b.Over >= b.Pause && !Spare(e)) BreakBond(e);
                }
                else if (b.Over > 0) b.Over = Math.Max(0, b.Over - Dt * .5f);
            }
            if (wb >= 0 && tick >= creakAt) { creakAt = tick + 5 + (int)(NextU() % 9); Emit(Ev.Creak, bonds[wb].X, bonds[wb].Y, Clamp((worst - .8f) * .7f, .15f, 1), blocks[bonds[wb].A].Mat, bonds[wb].A); }
            // what the picture shows
            if ((tick & 1) == 0)
            {
                int still = 0;
                for (int i = 0; i < n0; i++)
                {
                    if (blocks[i].Body != Stand) continue; float r = 0;
                    for (int e = firstBond[i]; e >= 0; e = NextBond(e, i)) if (bonds[e].Alive && bonds[e].R > r) r = bonds[e].R;
                    float want = Clamp((r - .5f) * 1.6f, 0, 1), d = want - blocks[i].Stress; if (Abs(d) > .002f) still++;
                    blocks[i].Stress += d * .2f;
                }
                if (still == 0 && !any && !factoring && pressCount == 0) stressLive = false;
            }
        }
        bool stressLive;

        /// Once the job is done nothing is left hanging: joints tire, then let go.
        void CrumbleLeftovers()
        {
            int t = tick - downTick; if (t < 60) return;
            if ((t % 12) == 0 && t < 60 * 25)
            {
                weak = Math.Max(.12f, weak - .03f); loadsChanged = true; stressLive = true;
                if (t > 60 * 3)
                    for (int k = 0; k < 6; k++)
                    {
                        int e = bondCount > 0 ? (int)(NextU() % (uint)bondCount) : 0; if (e >= bondCount) break;
                        if (!bonds[e].Alive || blocks[bonds[e].A].Body != Stand || (blocks[bonds[e].A].Flags & BlockFlags.Keep) != 0) continue;
                        if (bonds[e].Y > 1.1f) BreakBond(e);
                    }
            }
        }
    }
}
