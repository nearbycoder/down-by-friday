// Contacts and the solver: soft-constraint sub-stepping in the manner of Box2D v3 (bias pass, relax pass, warm starting).
using System;
using System.Runtime.CompilerServices;

namespace DBF.Sim
{
    public sealed partial class Site
    {
        struct CPoint { public float X, Y, Sep, Rax, Ray, Rbx, Rby, Adj, Jn, Jt, Mn, Mt, Vn0, Max; public int Id; }
        struct Contact
        {
            public int A, B;                 // blocks; A may be Ground or a ball (BallKey - i)
            public int Ba, Bb;               // bodies
            public float Nx, Ny, Fric, Rest; // normal from A to B
            public int N; public CPoint P0, P1;
            public bool Fixed, Struck;
        }
        const int Ground = -2, BallKey = -10;
        const int SubSteps = 4;

        Contact[] contacts = new Contact[4096], old = new Contact[4096]; int contactCount, oldCount;
        int[] hashHead = new int[8192], hashNext = new int[4096];
        // per body, for the length of one step
        float[] mdx = new float[512], mdy = new float[512], mda = new float[512];
        void GrowSolver(int n) { Array.Resize(ref mdx, n); Array.Resize(ref mdy, n); Array.Resize(ref mda, n); }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int Hash(int a, int b) { unchecked { uint h = (uint)a * 73856093u ^ (uint)b * 19349663u; return (int)((h ^ (h >> 15)) & 8191); } }

        // ---- finding --------------------------------------------------------------------------------------------------------
        void FindContacts()
        {
            var t = contacts; contacts = old; old = t; oldCount = contactCount; contactCount = 0;
            for (int i = 0; i < hashHead.Length; i++) hashHead[i] = -1;
            if (hashNext.Length < old.Length) hashNext = new int[old.Length];
            for (int i = 0; i < oldCount; i++) { if (old[i].N == 0) continue; int h = Hash(old[i].A, old[i].B); hashNext[i] = hashHead[h]; hashHead[h] = i; }
            if (staticDirt > 600 || (staticDirt > 0 && (tick & 63) == 0)) RebuildStatic();
            DynamicGrid();
            for (int k = 0; k < awakeCount; k++)
            {
                int bi = awake[k];
                if (bi < FirstBody) { BallContacts(bi - FirstBall); continue; }
                int first = bodies[bi].First, end = first + bodies[bi].Count;
                for (int q = first; q < end; q++) BlockContacts(BodyBlocks[q], bi);
            }
        }

        void BlockContacts(int i, int bi)
        {
            ref Block b = ref blocks[i]; ref Body o = ref bodies[bi];
            float vx = o.Vx - o.W * (wy[i] - o.Y), vy = o.Vy + o.W * (wx[i] - o.X);
            float ext = b.Hx + b.Hy;
            float fast = Math.Min(.4f, (MathF.Sqrt(vx * vx + vy * vy) + Abs(o.W) * ext * .5f) * Dt);
            float margin = .02f + fast;
            float ex = Abs(wc[i]) * b.Hx + Abs(ws[i]) * b.Hy + margin, ey = Abs(ws[i]) * b.Hx + Abs(wc[i]) * b.Hy + margin;
            float x = wx[i], y = wy[i];
            if (y - ey < 0) GroundContact(i, bi, margin);
            int st = ++stampNow; stamp[i] = st;
            int x0 = CellX(x - ex), x1 = CellX(x + ex), y0 = CellY(y - ey), y1 = CellY(y + ey);
            for (int cy = y0; cy <= y1; cy++) for (int cx = x0; cx <= x1; cx++)
                {
                    int c = cy * gridW + cx;
                    for (int e = sHead[c]; e >= 0; e = sNext[e])
                    {
                        int j = sBlock[e]; if (stamp[j] == st) continue; stamp[j] = st;
                        if ((uint)blocks[j].Body > Pile) continue;
                        if (Overlap(i, j, x, y, ex, ey)) Pair(j, i, blocks[j].Body, bi, margin);
                    }
                    for (int e = dHead[c]; e >= 0; e = dNext[e])
                    {
                        int j = dBlock[e]; if (stamp[j] == st) continue; stamp[j] = st;
                        int bj = blocks[j].Body; if (bj == bi || bj < FirstBody) continue;
                        bool sl = bodies[bj].Asleep;
                        if (!sl && bj > bi) continue;                    // the other one will find us
                        if (!Overlap(i, j, x, y, ex, ey)) continue;
                        if (sl)
                        {
                            float sp = o.Vx * o.Vx + o.Vy * o.Vy + o.W * o.W * .2f;
                            if (sp > .5f) Wake(bj);
                        }
                        Pair(j, i, bj, bi, margin);
                    }
                }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        bool Overlap(int i, int j, float x, float y, float ex, float ey)
        {
            float c = Abs(wc[j]), s = Abs(ws[j]);
            return Abs(wx[j] - x) <= ex + c * blocks[j].Hx + s * blocks[j].Hy && Abs(wy[j] - y) <= ey + s * blocks[j].Hx + c * blocks[j].Hy;
        }

        ref Contact Next()
        {
            if (contactCount >= contacts.Length) { Array.Resize(ref contacts, contactCount * 2); Array.Resize(ref hashNext, contacts.Length); }
            ref Contact c = ref contacts[contactCount]; c = default(Contact); return ref c;
        }

        void Pair(int a, int b, int ba, int bb, float margin)
        {
            ref Contact c = ref Next();
            if (!BoxBox(a, b, margin, ref c)) return;
            c.A = a; c.B = b; c.Ba = ba; c.Bb = bb;
            c.Fric = .62f; c.Rest = .06f;
            if (blocks[a].Mat == Mat.Glass || blocks[b].Mat == Mat.Glass) c.Fric = .35f;
            Recall(ref c); contactCount++;
        }

        void Recall(ref Contact c)
        {
            for (int e = hashHead[Hash(c.A, c.B)]; e >= 0; e = hashNext[e])
            {
                ref Contact o = ref old[e]; if (o.A != c.A || o.B != c.B) continue;
                if (o.N > 0) { Match(ref c.P0, ref o.P0); if (c.N > 1) Match(ref c.P1, ref o.P0); }
                if (o.N > 1) { Match(ref c.P0, ref o.P1); if (c.N > 1) Match(ref c.P1, ref o.P1); }
                return;
            }
        }
        static void Match(ref CPoint p, ref CPoint q) { if (p.Id == q.Id) { p.Jn = q.Jn; p.Jt = q.Jt; } }

        void GroundContact(int i, int bi, float margin)
        {
            ref Contact c = ref Next();
            float ax = wc[i] * blocks[i].Hx, ay = ws[i] * blocks[i].Hx, bx = -ws[i] * blocks[i].Hy, by = wc[i] * blocks[i].Hy;
            // the two lowest corners
            float y0 = 9e9f, y1 = 9e9f, X0 = 0, X1 = 0; int i0 = 0, i1 = 0;
            for (int k = 0; k < 4; k++)
            {
                float sx = (k & 1) == 0 ? -1 : 1, sy = (k & 2) == 0 ? -1 : 1;
                float px = wx[i] + sx * ax + sy * bx, py = wy[i] + sx * ay + sy * by;
                if (py < y0) { y1 = y0; X1 = X0; i1 = i0; y0 = py; X0 = px; i0 = k; } else if (py < y1) { y1 = py; X1 = px; i1 = k; }
            }
            if (y0 > margin) return;
            c.N = 1; c.P0.X = X0; c.P0.Y = y0 * .5f; c.P0.Sep = y0; c.P0.Id = i0;
            if (y1 < margin) { c.N = 2; c.P1.X = X1; c.P1.Y = y1 * .5f; c.P1.Sep = y1; c.P1.Id = i1; }
            c.Nx = 0; c.Ny = 1; c.A = Ground; c.B = i; c.Ba = Pile; c.Bb = bi; c.Fric = .75f; c.Rest = .08f;
            Recall(ref c); contactCount++;
        }

        bool BoxBox(int a, int b, float margin, ref Contact c)
        {
            float cax = wc[a], sax = ws[a], cbx = wc[b], sbx = ws[b];
            float ahx = blocks[a].Hx, ahy = blocks[a].Hy, bhx = blocks[b].Hx, bhy = blocks[b].Hy;
            float dx = wx[b] - wx[a], dy = wy[b] - wy[a];
            float dAx = cax * dx + sax * dy, dAy = -sax * dx + cax * dy, dBx = cbx * dx + sbx * dy, dBy = -sbx * dx + cbx * dy;
            float cc = Abs(cax * cbx + sax * sbx), ss = Abs(cax * sbx - sax * cbx);
            float s0 = Abs(dAx) - ahx - cc * bhx - ss * bhy; if (s0 > margin) return false;
            float s1 = Abs(dAy) - ahy - ss * bhx - cc * bhy; if (s1 > margin) return false;
            float s2 = Abs(dBx) - bhx - cc * ahx - ss * ahy; if (s2 > margin) return false;
            float s3 = Abs(dBy) - bhy - ss * ahx - cc * ahy; if (s3 > margin) return false;
            // the axis with the least overlap, with a small preference for the first so the choice does not flicker
            float best = s0; int ax = 0; const float tol = .004f;
            if (s1 > best + tol) { best = s1; ax = 1; }
            if (s2 > best + tol) { best = s2; ax = 2; }
            if (s3 > best + tol) { best = s3; ax = 3; }
            bool flip = ax >= 2; int r = flip ? b : a, q = flip ? a : b;
            float rc = wc[r], rs = ws[r], nx, ny, rh, rside;
            float dd = ax == 0 ? dAx : ax == 1 ? dAy : ax == 2 ? -dBx : -dBy;
            if ((ax & 1) == 0) { nx = rc; ny = rs; rh = blocks[r].Hx; rside = blocks[r].Hy; } else { nx = -rs; ny = rc; rh = blocks[r].Hy; rside = blocks[r].Hx; }
            if (dd < 0) { nx = -nx; ny = -ny; }
            // incident edge on q: the face most against n
            float qc = wc[q], qs = ws[q], nqx = qc * nx + qs * ny, nqy = -qs * nx + qc * ny;
            float ex, ey, tx, ty, eh; int face;
            if (Abs(nqx) > Abs(nqy)) { float sg = nqx > 0 ? -1 : 1; ex = wx[q] + qc * sg * blocks[q].Hx; ey = wy[q] + qs * sg * blocks[q].Hx; tx = -qs; ty = qc; eh = blocks[q].Hy; face = sg > 0 ? 0 : 1; }
            else { float sg = nqy > 0 ? -1 : 1; ex = wx[q] - qs * sg * blocks[q].Hy; ey = wy[q] + qc * sg * blocks[q].Hy; tx = qc; ty = qs; eh = blocks[q].Hx; face = sg > 0 ? 2 : 3; }
            float ux = -ny, uy = nx;                                   // along the reference face
            float px = ex - wx[r], py = ey - wy[r];
            float m = px * ux + py * uy, d = tx * ux + ty * uy;
            float t0 = -eh, t1 = eh;
            if (Abs(d) > 1e-5f)
            {
                float a0 = (-rside - m) / d, a1 = (rside - m) / d; if (a0 > a1) { float z = a0; a0 = a1; a1 = z; }
                if (a0 > t0) t0 = a0; if (a1 < t1) t1 = a1;
                if (t0 > t1) { float mid = Clamp((t0 + t1) * .5f, -eh, eh); t0 = t1 = mid; }
            }
            float p0x = ex + tx * t0, p0y = ey + ty * t0, p1x = ex + tx * t1, p1y = ey + ty * t1;
            float g0 = (p0x - wx[r]) * nx + (p0y - wy[r]) * ny - rh, g1 = (p1x - wx[r]) * nx + (p1y - wy[r]) * ny - rh;
            int id = (ax << 4) | (face << 2);
            c.N = 0;
            if (g0 <= margin) { c.P0.X = p0x - nx * g0 * .5f; c.P0.Y = p0y - ny * g0 * .5f; c.P0.Sep = g0; c.P0.Id = id; c.N = 1; }
            if (g1 <= margin && t1 - t0 > .01f)
            {
                if (c.N == 0) { c.P0.X = p1x - nx * g1 * .5f; c.P0.Y = p1y - ny * g1 * .5f; c.P0.Sep = g1; c.P0.Id = id | 1; }
                else { c.P1.X = p1x - nx * g1 * .5f; c.P1.Y = p1y - ny * g1 * .5f; c.P1.Sep = g1; c.P1.Id = id | 1; }
                c.N++;
            }
            if (c.N == 0) return false;
            if (flip) { nx = -nx; ny = -ny; }
            c.Nx = nx; c.Ny = ny;
            return true;
        }

        void BallContacts(int k)
        {
            ref Body o = ref bodies[FirstBall + k]; float R = ballR[k];
            float margin = .03f + Math.Min(.6f, MathF.Sqrt(o.Vx * o.Vx + o.Vy * o.Vy) * Dt);
            float ex = R + margin, x = o.X, y = o.Y;
            if (y - R < margin)
            {
                ref Contact c = ref Next();
                c.A = Ground; c.B = BallKey - k; c.Ba = Pile; c.Bb = FirstBall + k; c.Nx = 0; c.Ny = 1; c.N = 1; c.Fric = .25f; c.Rest = .1f;
                c.P0.X = x; c.P0.Y = (y - R) * .5f; c.P0.Sep = y - R; c.P0.Id = 1; Recall(ref c); contactCount++;
            }
            int st = ++stampNow;
            int x0 = CellX(x - ex), x1 = CellX(x + ex), y0 = CellY(y - ex), y1 = CellY(y + ex);
            for (int cy = y0; cy <= y1; cy++) for (int cx = x0; cx <= x1; cx++)
                    for (int pass = 0; pass < 2; pass++)
                        for (int e = pass == 0 ? sHead[cy * gridW + cx] : dHead[cy * gridW + cx]; e >= 0; e = pass == 0 ? sNext[e] : dNext[e])
                        {
                            int j = pass == 0 ? sBlock[e] : dBlock[e]; if (stamp[j] == st) continue; stamp[j] = st;
                            int bj = blocks[j].Body; if (bj < 0 || (pass == 0 && bj > Pile) || (pass == 1 && bj < FirstBody)) continue;
                            if ((blocks[j].Flags & BlockFlags.Glued) != 0) continue;
                            float lx = wc[j] * (x - wx[j]) + ws[j] * (y - wy[j]), ly = -ws[j] * (x - wx[j]) + wc[j] * (y - wy[j]);
                            float hx = blocks[j].Hx, hy = blocks[j].Hy;
                            if (Abs(lx) > hx + ex || Abs(ly) > hy + ex) continue;
                            float qx = Clamp(lx, -hx, hx), qy = Clamp(ly, -hy, hy), nx, ny, sep;
                            float gx = lx - qx, gy = ly - qy, g2 = gx * gx + gy * gy;
                            if (g2 > 1e-8f) { float g = MathF.Sqrt(g2); sep = g - R; nx = gx / g; ny = gy / g; }
                            else
                            {
                                float dx = hx - Abs(lx), dy = hy - Abs(ly);
                                if (dx < dy) { nx = lx < 0 ? -1 : 1; ny = 0; sep = -dx - R; qx = nx * hx; } else { nx = 0; ny = ly < 0 ? -1 : 1; sep = -dy - R; qy = ny * hy; }
                            }
                            if (sep > margin) continue;
                            if (pass == 1 && bodies[bj].Asleep) Wake(bj);
                            ref Contact c = ref Next();
                            // normal from the block to the ball
                            c.A = j; c.B = BallKey - k; c.Ba = bj; c.Bb = FirstBall + k; c.N = 1; c.Fric = .3f; c.Rest = .12f;
                            c.Nx = wc[j] * nx - ws[j] * ny; c.Ny = ws[j] * nx + wc[j] * ny;
                            c.P0.X = wx[j] + wc[j] * qx - ws[j] * qy; c.P0.Y = wy[j] + ws[j] * qx + wc[j] * qy; c.P0.Sep = sep; c.P0.Id = 1;
                            Recall(ref c); contactCount++;
                        }
        }

        // ---- solving --------------------------------------------------------------------------------------------------------
        void Solve()
        {
            const float h = Dt / SubSteps, inv = 1f / h;
            for (int k = 0; k < awakeCount; k++) { int b = awake[k]; mdx[b] = mdy[b] = mda[b] = 0; rests[b] = 0; restOn[b] = -1; }
            mdx[Stand] = mdy[Stand] = mda[Stand] = mdx[Pile] = mdy[Pile] = mda[Pile] = 0;
            // soft contact numbers: 30 Hz, heavily damped
            const float zeta = 10f, omega = 2 * MathF.PI * 30f, a1 = 2 * zeta + h * omega, a2 = h * omega * a1, a3 = 1f / (1f + a2);
            const float biasRate = omega / a1, massScale = a2 * a3, impScale = a3, push = 2.2f;
            for (int ci = 0; ci < contactCount; ci++)
            {
                ref Contact c = ref contacts[ci]; if (c.N == 0) continue;
                if (c.A >= 0) { if (blocks[c.A].Body < 0) { c.N = 0; continue; } c.Ba = blocks[c.A].Body; }
                if (c.B >= 0) { if (blocks[c.B].Body < 0) { c.N = 0; continue; } c.Bb = blocks[c.B].Body; }
                ref Body A = ref bodies[c.Ba]; ref Body B = ref bodies[c.Bb];
                if (A.Asleep) { mdx[c.Ba] = mdy[c.Ba] = mda[c.Ba] = 0; }
                Prep(ref c, ref c.P0, ref A, ref B); if (c.N > 1) Prep(ref c, ref c.P1, ref A, ref B);
            }
            RopePrep();
            for (int s = 0; s < SubSteps; s++)
            {
                for (int k = 0; k < awakeCount; k++)
                {
                    int bi = awake[k]; ref Body o = ref bodies[bi];
                    o.Vy -= G * h; float d = bi < FirstBody ? 1f - .035f * h : 1f - .05f * h; o.Vx *= d; o.Vy *= d; o.W *= 1f - .25f * h;
                }
                RopeForces(h, (s + 1f) / SubSteps);
                for (int ci = 0; ci < contactCount; ci++)
                {
                    ref Contact c = ref contacts[ci]; if (c.N == 0) continue;
                    ref Body A = ref bodies[c.Ba]; ref Body B = ref bodies[c.Bb];
                    Apply(ref c, ref c.P0, ref A, ref B, c.P0.Jn, c.P0.Jt); if (c.N > 1) Apply(ref c, ref c.P1, ref A, ref B, c.P1.Jn, c.P1.Jt);
                }
                RopeWarm();
                RopeSolve(h, true);
                for (int ci = 0; ci < contactCount; ci++)
                {
                    ref Contact c = ref contacts[ci]; if (c.N == 0) continue;
                    ref Body A = ref bodies[c.Ba]; ref Body B = ref bodies[c.Bb];
                    Row(ref c, ref c.P0, ref A, ref B, inv, biasRate, massScale, impScale, push); if (c.N > 1) Row(ref c, ref c.P1, ref A, ref B, inv, biasRate, massScale, impScale, push);
                }
                for (int k = 0; k < awakeCount; k++)
                {
                    int bi = awake[k]; ref Body o = ref bodies[bi];
                    float v2 = o.Vx * o.Vx + o.Vy * o.Vy;
                    if (!(v2 < 2500f)) { if (Bad(v2)) { o.Vx = o.Vy = o.W = 0; } else { float f = 50f / MathF.Sqrt(v2); o.Vx *= f; o.Vy *= f; } }
                    if (o.W > 14f) o.W = 14f; else if (o.W < -14f) o.W = -14f; else if (Bad(o.W)) o.W = 0;
                    mdx[bi] += o.Vx * h; mdy[bi] += o.Vy * h; mda[bi] += o.W * h;
                }
                RopeSolve(h, false);
                for (int ci = 0; ci < contactCount; ci++)
                {
                    ref Contact c = ref contacts[ci]; if (c.N == 0) continue;
                    ref Body A = ref bodies[c.Ba]; ref Body B = ref bodies[c.Bb];
                    Row(ref c, ref c.P0, ref A, ref B, inv, 0, 1, 0, push); if (c.N > 1) Row(ref c, ref c.P1, ref A, ref B, inv, 0, 1, 0, push);
                }
            }
            for (int k = 0; k < awakeCount; k++) { int b = awake[k]; ref Body o = ref bodies[b]; o.X += mdx[b]; o.Y += mdy[b]; o.A += mda[b]; }
            // bounce, then what each contact did
            for (int ci = 0; ci < contactCount; ci++)
            {
                ref Contact c = ref contacts[ci]; if (c.N == 0) continue;
                ref Body A = ref bodies[c.Ba]; ref Body B = ref bodies[c.Bb];
                Bounce(ref c, ref c.P0, ref A, ref B); if (c.N > 1) Bounce(ref c, ref c.P1, ref A, ref B);
                float jn = c.P0.Jn + (c.N > 1 ? c.P1.Jn : 0), jt = c.P0.Jt + (c.N > 1 ? c.P1.Jt : 0);
                if (jn > 0)
                {
                    if (c.Bb >= FirstBody) rests[c.Bb] |= c.Ba == Pile ? (byte)1 : c.Ba == Stand ? (byte)2 : (byte)4;
                    if (c.Ba >= FirstBody) rests[c.Ba] |= c.Bb == Pile ? (byte)1 : c.Bb == Stand ? (byte)2 : (byte)4;
                    if (c.Ba == Stand && c.A >= 0)
                    {
                        // what leans, lands or pushes on the building is carried by it
                        float fx = -(c.Nx * jn - c.Ny * jt) * SubSteps * .9f, fy = -(c.Ny * jn + c.Nx * jt) * SubSteps * .9f;   // momentum this tick
                        if (c.Bb >= FirstBody && !bodies[c.Bb].Asleep && c.Ny > .4f) restOn[c.Bb] = c.A;
                        pushX[c.A] += fx; pushY[c.A] += fy;
                        // the statics must not take a blow for a load: what the ball does is in StrikeFirm, and a lump that lands leans at most a few times its weight
                        float most = c.Bb < FirstBody ? 0 : 2.5f * G * Dt / Math.Max(B.InvMass, 1e-4f), got = MathF.Sqrt(fx * fx + fy * fy);
                        if (got > most) { float f = c.Bb < FirstBody ? .03f : most / got; fx *= f; fy *= f; }
                        AddPress(c.A, fx, fy);
                    }
                }
            }
            RopeDone();
        }

        void Prep(ref Contact c, ref CPoint p, ref Body A, ref Body B)
        {
            float ia = A.Asleep ? 0 : A.InvMass, ja = A.Asleep ? 0 : A.InvInertia, ib = B.Asleep ? 0 : B.InvMass, jb = B.Asleep ? 0 : B.InvInertia;
            p.Rax = p.X - A.X; p.Ray = p.Y - A.Y; p.Rbx = p.X - B.X; p.Rby = p.Y - B.Y;
            p.Adj = p.Sep;
            float ra = p.Rax * c.Ny - p.Ray * c.Nx, rb = p.Rbx * c.Ny - p.Rby * c.Nx;
            float kn = ia + ib + ja * ra * ra + jb * rb * rb; p.Mn = kn > 0 ? 1f / kn : 0;
            float tx = -c.Ny, ty = c.Nx; ra = p.Rax * ty - p.Ray * tx; rb = p.Rbx * ty - p.Rby * tx;
            float kt = ia + ib + ja * ra * ra + jb * rb * rb; p.Mt = kt > 0 ? 1f / kt : 0;
            float vx = (B.Vx - B.W * p.Rby) - (A.Vx - A.W * p.Ray), vy = (B.Vy + B.W * p.Rbx) - (A.Vy + A.W * p.Rax);
            p.Vn0 = vx * c.Nx + vy * c.Ny; p.Max = 0;
            if (kn <= 0) { c.N = 0; return; }
            p.Jn *= .98f; p.Jt *= .98f;
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void Apply(ref Contact c, ref CPoint p, ref Body A, ref Body B, float jn, float jt)
        {
            float px = c.Nx * jn - c.Ny * jt, py = c.Ny * jn + c.Nx * jt;
            if (!A.Asleep) { A.Vx -= A.InvMass * px; A.Vy -= A.InvMass * py; A.W -= A.InvInertia * (p.Rax * py - p.Ray * px); }
            if (!B.Asleep) { B.Vx += B.InvMass * px; B.Vy += B.InvMass * py; B.W += B.InvInertia * (p.Rbx * py - p.Rby * px); }
        }
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        void Row(ref Contact c, ref CPoint p, ref Body A, ref Body B, float inv, float biasRate, float massScale, float impScale, float push)
        {
            float wA = mda[c.Ba], wB = mda[c.Bb];
            float dx = mdx[c.Bb] - mdx[c.Ba] - wB * p.Rby + wA * p.Ray, dy = mdy[c.Bb] - mdy[c.Ba] + wB * p.Rbx - wA * p.Rax;
            float sep = p.Adj + dx * c.Nx + dy * c.Ny;
            float vx = (B.Vx - B.W * p.Rby) - (A.Vx - A.W * p.Ray), vy = (B.Vy + B.W * p.Rbx) - (A.Vy + A.W * p.Rax);
            float bias = 0, ms = 1, js = 0;
            if (sep > 0) bias = sep * inv;
            else if (biasRate > 0) { bias = Math.Max(biasRate * (sep + .005f > 0 ? 0 : sep + .005f), -push); ms = massScale; js = impScale; }
            float vn = vx * c.Nx + vy * c.Ny;
            float j = -p.Mn * ms * (vn + bias) - js * p.Jn;
            float nj = p.Jn + j; if (nj < 0) nj = 0; j = nj - p.Jn; p.Jn = nj; if (nj > p.Max) p.Max = nj;
            float vt = -vx * c.Ny + vy * c.Nx;
            // the normal push changes the sideways speed only a little: one combined update
            float t = -p.Mt * vt, lim = c.Fric * p.Jn, nt = p.Jt + t; if (nt > lim) nt = lim; else if (nt < -lim) nt = -lim; t = nt - p.Jt; p.Jt = nt;
            Apply(ref c, ref p, ref A, ref B, j, t);
        }
        void Bounce(ref Contact c, ref CPoint p, ref Body A, ref Body B)
        {
            if (p.Vn0 > -1.2f || p.Max <= 0 || c.Rest <= 0) return;
            float vx = (B.Vx - B.W * p.Rby) - (A.Vx - A.W * p.Ray), vy = (B.Vy + B.W * p.Rbx) - (A.Vy + A.W * p.Rax);
            float vn = vx * c.Nx + vy * c.Ny, j = -p.Mn * (vn + c.Rest * p.Vn0);
            float nj = Math.Max(p.Jn + j, 0); j = nj - p.Jn; p.Jn = nj;
            Apply(ref c, ref p, ref A, ref B, j, 0);
        }

        // ---- impacts: what a blow does before the solver makes everything stop ------------------------------------------------------
        const float HitScale = 9.5f;   // DebrisBite: how much of a good swing falling rubble is worth, kJ for kJ
        /// kJ to shatter this block
        float BreakCost(int i)
        {
            ref Block b = ref blocks[i];
            float area = 4 * b.Hx * b.Hy, c = HitScale * Tuning.Tough[(int)b.Mat] * (.12f + area) * Math.Max(.35f, bp.BondScale);
            if ((b.Flags & BlockFlags.Shard) != 0) c *= 1.7f;
            if ((b.Flags & BlockFlags.Hot) != 0) c *= .5f;
            return c * (1f - .8f * b.Damage);
        }
        float thudNow;

        void Impacts()
        {
            int count = contactCount; thudNow = 0;
            for (int ci = 0; ci < count; ci++)
            {
                ref Contact c = ref contacts[ci]; if (c.N == 0) continue;
                bool ball = c.B <= BallKey;
                if (c.A >= 0 && blocks[c.A].Body < 0) { c.N = 0; continue; }
                if (c.B >= 0 && blocks[c.B].Body < 0) { c.N = 0; continue; }
                // the deepest point speaks for the contact
                bool one = c.N < 2 || c.P0.Sep <= c.P1.Sep;
                float px = one ? c.P0.X : c.P1.X, py = one ? c.P0.Y : c.P1.Y, sep = one ? c.P0.Sep : c.P1.Sep;
                if (c.A >= 0) c.Ba = blocks[c.A].Body; if (c.B >= 0) c.Bb = blocks[c.B].Body;
                ref Body A = ref bodies[c.Ba]; ref Body B = ref bodies[c.Bb];
                float ax = px - A.X, ay = py - A.Y, bx = px - B.X, by = py - B.Y;
                float vx = (B.Vx - B.W * by) - (A.Vx - A.W * ay), vy = (B.Vy + B.W * bx) - (A.Vy + A.W * ax);
                float app = -(vx * c.Nx + vy * c.Ny);
                if (app < (ball ? .7f : 1.6f)) { if (ball && c.A >= 0) BallTouch(ref c, vx, vy, px, py); continue; }
                if (sep > app * Dt + .012f) continue;
                float ia = A.Asleep ? 0 : A.InvMass, ja = A.Asleep ? 0 : A.InvInertia, ib = B.Asleep ? 0 : B.InvMass, jb = B.Asleep ? 0 : B.InvInertia;
                float ra = ax * c.Ny - ay * c.Nx, rb = bx * c.Ny - by * c.Nx, K = ia + ib + ja * ra * ra + jb * rb * rb;
                if (!(K > 0)) continue;
                float J = app / K, E = .5f * J * app;
                if (ball) BallHit(ref c, ref A, ref B, ci, px, py, app, K, E);
                else Crash(ref c, ref A, ref B, px, py, app, K, E, J);
            }
        }

        /// Takes just enough speed out of both bodies to pay for a break.
        float Pay(ref Contact c, ref Body A, ref Body B, float px, float py, float app, float K, float cost)
        {
            float left = app * app - 2 * cost * K; float va = left > 0 ? MathF.Sqrt(left) : 0;
            float j = (app - va) / K, jx = c.Nx * j, jy = c.Ny * j;
            if (!A.Asleep) { A.Vx -= A.InvMass * jx; A.Vy -= A.InvMass * jy; A.W -= A.InvInertia * ((px - A.X) * jy - (py - A.Y) * jx); }
            if (!B.Asleep) { B.Vx += B.InvMass * jx; B.Vy += B.InvMass * jy; B.W += B.InvInertia * ((px - B.X) * jy - (py - B.Y) * jx); }
            return j;
        }

        void BallHit(ref Contact c, ref Body A, ref Body B, int ci, float px, float py, float app, float K, float E)
        {
            int i = c.A, k = BallKey - c.B; if (i < 0) { if (app > 1.5f) Emit(Ev.Thud, px, py, app / K, Mat.Stone); return; }
            Mat m = blocks[i].Mat; float bmass = B.InvMass > 0 ? 1f / B.InvMass : 0;
            float dirx = -c.Nx, diry = -c.Ny;                          // the way the blow goes, into the block
            float power = E * crane.DamageScale * BallPower(k, m);
            bool fresh = !WasTouching(c.A, c.B);
            if (fresh || app > 2.5f) Emit(Ev.Hit, px, py, app * bmass, m, i, blocks[i].Prop, dirx, diry);
            if ((m == Mat.Steel || m == Mat.Iron) && app > 1.5f) Emit(Ev.Spark, px, py, app, m, i, -1, c.Nx, c.Ny);
            if (app > 1.5f) Blow(px);
            BallSpecial(k, i, px, py, app, power);
            if ((blocks[i].Flags & BlockFlags.Gone) != 0) { c.N = 0; return; }
            if (IsKeepsake(i)) { FoundProp(i); return; }
            if ((blocks[i].Flags & BlockFlags.Keep) != 0 && power > Math.Max(3f, swing * .1f)) LoseKeep(i);
            if (blocks[i].Body == Pile) { if (app > 1f) { DigPile(px, py, B.Vx, B.Vy, bmass, ballR[k]); if (blocks[i].Body != Pile) { ref Body bb = ref bodies[FirstBall + k]; bb.Vx *= .97f; bb.Vy *= .97f; c.N = 0; } } return; }
            float spread = crane.CrackSpread + (crane.Spikes ? .5f : 0);
            if (Firm(i)) { StrikeFirm(ref c, ref A, ref B, k, i, ci, px, py, app, K, power, spread, dirx, diry); return; }
            float cost = BreakCost(i);
            if (power >= cost && brokenThisTick < 40)
            {
                float vnow = B.Vx, vnow2 = B.Vy;
                float pay = cost / Math.Max(.2f, crane.DamageScale * BallPower(k, m));
                float j = Pay(ref c, ref A, ref B, px, py, app, K, pay);
                bool standing = blocks[i].Body == Stand;
                Cracks(i, px, py, (power - cost * .5f) * .45f, 1.1f + ballR[k] + 2.2f * spread, dirx * j, diry * j);
                float take = .45f + .2f * Rnd();
                float bvx = A.Asleep ? 0 : A.Vx, bvy = A.Asleep ? 0 : A.Vy, bw = A.Asleep ? 0 : A.W, ox = A.X, oy = A.Y;
                Shatter(i, bvx, bvy, bw, ox, oy, (vnow - bvx) * take, (vnow2 - bvy) * take + app * .06f);
                contacts[ci].N = 0;
            }
            else
            {
                blocks[i].Damage = Math.Min(.97f, blocks[i].Damage + .06f + .75f * power / Math.Max(cost, .1f));
                float j = app / K;
                Cracks(i, px, py, power * .7f, 1.3f + ballR[k] + 2.5f * spread, dirx * j, diry * j);
            }
        }

        readonly int[] struckAt = new int[MaxBalls];
        /// The ball against something that carries: crack, chip, bounce, or through.
        void StrikeFirm(ref Contact c, ref Body A, ref Body B, int k, int i, int ci, float px, float py, float app, float K, float power, float spread, float dirx, float diry)
        {
            // the best honest swing starts with the chain level. Going over the top is a show, not twice the work
            float level = 2 * G * Math.Max(3, chainLen), v2 = app * app; if (v2 > level) power *= (level + (v2 - level) * .15f) / v2;
            float units = power / swing; if (struckAt[k] == tick) units *= .45f; struckAt[k] = tick;      // one blow across a joint is still one blow
            float reach = 1.0f + ballR[k] * .9f + .7f * spread, share = .42f + .12f * spread;
            if (brokenThisTick < 40 && Wear(i, units, out float used))
            {
                float vnow = B.Vx, vnow2 = B.Vy, eff = Math.Max(.2f, crane.DamageScale * BallPower(k, blocks[i].Mat));
                Pay(ref c, ref A, ref B, px, py, app, K, used * swing / eff * .92f); Grant(bear[i] / bearMax);
                Shock(i, px, py, Math.Min(units, used + .5f), reach + .3f, share); Emit(Ev.Creak, px, py, 1, blocks[i].Mat, i);
                float take = .32f + .15f * Rnd(), kx = vnow * take, ky = vnow2 * take + Math.Min(app * .05f, .6f), kl = MathF.Sqrt(kx * kx + ky * ky), most = Math.Min(7f, 2.2f + 3f * MathF.Sqrt(ballR[k])); if (kl > most) { kx *= most / kl; ky *= most / kl; }
                Shatter(i, 0, 0, 0, A.X, A.Y, kx, ky);
                contacts[ci].N = 0;
            }
            else
            {
                Shock(i, px, py, units - Bruise, reach, share); c.Rest = .34f;                             // it rings, and the ball comes back to you
                Chip(i, px, py, -dirx, -diry, units);
            }
        }

        bool WasTouching(int a, int b)
        {
            for (int e = hashHead[Hash(a, b)]; e >= 0; e = hashNext[e]) if (old[e].A == a && old[e].B == b) return true;
            return false;
        }

        /// The joints round a blow lose some of their strength, nearest first. Energy in kJ.
        void Cracks(int i, float px, float py, float energy, float radius, float jx, float jy)
        {
            if (energy <= .05f) return;
            int body = blocks[i].Body; if (body < 0 || body == Pile) return;
            int st = ++stampNow, n = 0; tmpA[n++] = i; stamp[i] = st;
            for (int q = 0; q < n && q < 60; q++)
            {
                int a = tmpA[q];
                for (int e = firstBond[a]; e >= 0; e = NextBond(e, a))
                {
                    ref Bond b = ref bonds[e]; if (!b.Alive) continue;
                    int j = b.A == a ? b.B : b.A;
                    float mx, my; if (j >= 0) { mx = (wx[a] + wx[j]) * .5f; my = (wy[a] + wy[j]) * .5f; } else { mx = b.X; my = b.Y; }
                    float d = MathF.Sqrt((mx - px) * (mx - px) + (my - py) * (my - py));
                    if (d > radius) continue;
                    float f = 1 - d / radius;
                    float need = JointNeed(ref b);
                    b.Hp -= f * f * Rnd(.6f, 1.4f) * energy / Math.Max(need, .05f);
                    if (b.Hp <= 0.02f) { BreakBond(e); }
                    if (j >= 0 && stamp[j] != st && n < tmpA.Length) { stamp[j] = st; tmpA[n++] = j; blocks[j].Damage = Math.Min(.92f, blocks[j].Damage + .22f * f * f * energy / Math.Max(BreakCost(j), .5f)); }
                }
            }
        }

        /// Something heavy lands on something else.
        void Crash(ref Contact c, ref Body A, ref Body B, float px, float py, float app, float K, float E, float J)
        {
            if (E < .12f) return;
            int a = c.A, b = c.B; bool ga = a < 0;
            if (E > 2f || J > 1.2f) { if (J > thudNow * 1.5f || J > 6) { thudNow = Math.Max(thudNow, J); Emit(Ev.Thud, px, py, J, blocks[b].Mat, b, -1, c.Nx, c.Ny); } }
            float ca = ga || c.Ba == Pile ? 1e9f : BreakCost(a), cb = c.Bb == Pile ? 1e9f : BreakCost(b);
            Mat ma = ga ? Mat.Stone : blocks[a].Mat;
            bool firm = !ga && c.Ba == Stand && Firm(a), wears = false; if (!ga && c.Ba == Stand && !firm) { float far = Reach(px); ca /= .25f + .75f * far; }          // falling debris takes less with it far from the blow
            float ea = ga ? 0 : E * cb / (ca + cb), eb = E * ca / (ca + cb);
            if (firm && brokenThisTick <= 28) wears = Wear(a, Math.Min(ea / swing * DebrisBite, DebrisMax), out _);
            if (!ga && blocks[a].Prop >= 0) PropKnock(a, ea, app); if (blocks[b].Prop >= 0) PropKnock(b, eb, app);
            bool ba = !ga && c.Ba != Pile && (firm ? wears : ea > ca && CanCrush(a, ea)), bb = c.Bb != Pile && eb > cb && CanCrush(b, eb);
            if (brokenThisTick > 28) { ba = bb = false; }
            float avx = A.Asleep ? 0 : A.Vx, avy = A.Asleep ? 0 : A.Vy, aw = A.Asleep ? 0 : A.W, aox = A.X, aoy = A.Y, bvx = B.Vx, bvy = B.Vy, bw = B.W, box = B.X, boy = B.Y;
            float pay = (ba ? firm ? Math.Min(ea, ca * 4) : ca : 0) + (bb ? cb : 0), j = J;
            if (pay > 0) { j = Pay(ref c, ref A, ref B, px, py, app, K, pay); c.N = 0; }
            float rad = Math.Min(5.5f, .9f + .16f * MathF.Sqrt(E));
            // joints in both bodies feel it
            if (firm) Shock(a, px, py, Math.Min(Math.Min(ea / swing, 3) * DebrisBite, DebrisMax), rad, .3f);
            else if (!ga && c.Ba != Pile && blocks[a].Prop < 0) { blocks[a].Damage = Math.Min(.95f, blocks[a].Damage + .5f * ea / Math.Max(ca, .1f)); Cracks(a, px, py, Math.Min(ea, 900) * .5f, rad, -c.Nx * j, -c.Ny * j); }
            if (c.Bb != Pile && blocks[b].Prop < 0) { blocks[b].Damage = Math.Min(.95f, blocks[b].Damage + .5f * eb / Math.Max(cb, .1f)); Cracks(b, px, py, Math.Min(eb, 900) * .8f, rad * 1.15f, c.Nx * j, c.Ny * j); }
            float kick = Math.Min(app * .22f, 2.2f);
            if (ba) { bool st = c.Ba == Stand; Shatter(a, st ? 0 : avx, st ? 0 : avy, st ? 0 : aw, aox, aoy, -c.Nx * kick, -c.Ny * kick); }
            if (bb) { float side = Rnd(-1f, 1f) * app * .3f; Shatter(b, bvx * .55f, bvy * .55f, bw * .5f, box, boy, c.Nx * kick - c.Ny * side, c.Ny * kick + c.Nx * side); }
        }
        bool CanCrush(int i, float e)
        {
            ref Block b = ref blocks[i];
            if (b.Prop >= 0) return false;
            if ((b.Flags & BlockFlags.Shard) == 0) return true;
            return 4 * b.Hx * b.Hy > .3f || (b.Mat == Mat.Glass && e > .5f);
        }
        void PropKnock(int i, float e, float app)
        {
            if (IsKeepsake(i)) { if (app > 1.8f) FoundProp(i); return; }
            if ((blocks[i].Flags & BlockFlags.Keep) != 0) { if (e > Math.Max(7f, swing * .11f)) LoseKeep(i); return; }
            if (e > BreakCost(i) * .6f && (blocks[i].Flags & BlockFlags.Gone) == 0 && brokenThisTick < 30) { ref Body o = ref bodies[blocks[i].Body]; Shatter(i, o.Vx, o.Vy, o.W, o.X, o.Y, 0, 0); }
        }

        void DigPile(float x, float y, float vx, float vy, float mass, float r)
        {
            int x0 = CellX(x - r), x1 = CellX(x + r), y0 = CellY(y - r), y1 = CellY(y + r), n = 0;
            for (int cy = y0; cy <= y1; cy++) for (int cx = x0; cx <= x1; cx++)
                    for (int e = sHead[cy * gridW + cx]; e >= 0 && n < 14; e = sNext[e])
                    {
                        int j = sBlock[e]; if (blocks[j].Body != Pile) continue;
                        float dx = wx[j] - x, dy = wy[j] - y; if (dx * dx + dy * dy > r * r * 1.4f) continue;
                        Unbake(j); if (blocks[j].Body == Pile) continue;
                        ref Body o = ref bodies[blocks[j].Body]; float f = Math.Min(.7f, .5f * mass * o.InvMass * .2f + .25f);
                        o.Vx = vx * f + Rnd(-.4f, .4f); o.Vy = Math.Max(vy * f, 0) + Rnd(.3f, 1.2f); o.W = Rnd(-2, 2); n++;
                    }
        }
    }
}
