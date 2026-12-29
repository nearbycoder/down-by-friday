// How falling pieces come apart: long ones break their back, narrow feet crush, and nothing tall is left balancing on the pile.
using System;

namespace DBF.Sim
{
    public sealed partial class Site
    {
        float[] pvx = new float[512], pvy = new float[512], pvw = new float[512];
        int[] cand = new int[512]; int[] candList = new int[64]; int candCount;
        int[] cfNext = new int[4096], cfHead = new int[64];
        int[] crushList = new int[256]; int crushCount;
        float[] crushCap = new float[1024];

        void InitFracture()
        {
            crushCount = 0;
            if (crushCap.Length < n0) crushCap = new float[n0];
            for (int i = 0; i < n0; i++)
            {
                float c = 0; for (int e = firstBond[i]; e >= 0; e = NextBond(e, i)) if (Abs(bonds[e].Ny) > .7f && bonds[e].Sc > c) c = bonds[e].Sc;
                crushCap[i] = Math.Max(c, Pull[(int)blocks[i].Mat] * 20 * Math.Max(.05f, bp.BondScale));
            }
        }

        void BeforeSolve()
        {
            if (pvx.Length < bodies.Length) { Array.Resize(ref pvx, bodies.Length); Array.Resize(ref pvy, bodies.Length); Array.Resize(ref pvw, bodies.Length); Array.Resize(ref cand, bodies.Length); }
            for (int k = 0; k < awakeCount; k++) { int b = awake[k]; pvx[b] = bodies[b].Vx; pvy[b] = bodies[b].Vy; pvw[b] = bodies[b].W; }
        }

        /// Blocks that were squeezed too hard last tick give way now.
        void CrushQueued()
        {
            brokenThisTick = 0;
            for (int k = 0; k < crushCount; k++)
            {
                int i = crushList[k]; int b = blocks[i].Body; if (b < 0 || b == Pile || (blocks[i].Flags & BlockFlags.Gone) != 0 || blocks[i].Prop >= 0) continue;
                ref Body o = ref bodies[b]; bool st = b == Stand;
                Shatter(i, st ? 0 : o.Vx, st ? 0 : o.Vy, st ? 0 : o.W, o.X, o.Y, Rnd(-.8f, .8f), .2f);
            }
            crushCount = 0;
        }

        void Squeeze(int i, float force, float len)
        {
            if (i < 0 || blocks[i].Prop >= 0 || blocks[i].Body == Pile || (blocks[i].Flags & BlockFlags.Shard) != 0 || crushCount >= crushList.Length) return;
            float cap = (i < n0 ? crushCap[i] : 200) * (1 - .5f * blocks[i].Damage), r = force / (len * cap);
            if (r < 1) return;
            blocks[i].Damage = Math.Min(1, blocks[i].Damage + Dt * (.5f + 1.6f * Math.Min(r - 1, 6)));
            if (blocks[i].Damage >= .99f) crushList[crushCount++] = i;
        }

        void AfterForces()
        {
            // which bodies are long and heavy enough to care about
            candCount = 0;
            bool turn = (tick & 1) == 0;
            for (int k = 0; k < awakeCount; k++)
            {
                int bi = awake[k]; cand[bi] = -1;
                if (bi < FirstBody || !turn || bodies[bi].Count < 5 || candCount >= candList.Length) continue;
                cand[bi] = candCount; cfHead[candCount] = -1; candList[candCount++] = bi;
            }
            if (cfNext.Length < contacts.Length * 2) cfNext = new int[contacts.Length * 2];
            for (int ci = 0; ci < contactCount; ci++)
            {
                ref Contact c = ref contacts[ci]; if (c.N == 0) continue;
                float jn = c.P0.Jn + (c.N > 1 ? c.P1.Jn : 0); if (jn <= 0) continue;
                float ma = c.Ba >= FirstBody && !bodies[c.Ba].Asleep ? bodies[c.Ba].InvMass : 1, mb = c.Bb >= FirstBody ? bodies[c.Bb].InvMass : 1;
                if (ma < .4f || mb < .4f)
                {
                    float len = .3f; if (c.N > 1 && c.P0.Jn > 0 && c.P1.Jn > 0) { float dx = c.P0.X - c.P1.X, dy = c.P0.Y - c.P1.Y; len = Math.Max(.3f, MathF.Sqrt(dx * dx + dy * dy)); }
                    float f = jn * SubSteps / Dt; Squeeze(c.A, f, len); if (c.B >= 0) Squeeze(c.B, f, len);
                }
                if (candCount == 0) continue;
                if (c.Ba >= FirstBody && !bodies[c.Ba].Asleep && cand[c.Ba] >= 0) { cfNext[ci * 2] = cfHead[cand[c.Ba]]; cfHead[cand[c.Ba]] = ci * 2; }
                if (c.Bb >= FirstBody && cand[c.Bb] >= 0) { cfNext[ci * 2 + 1] = cfHead[cand[c.Bb]]; cfHead[cand[c.Bb]] = ci * 2 + 1; }
            }
            for (int k = 0; k < candCount; k++) if (cfHead[k] >= 0) Back(candList[k], k);
        }

        /// The beam check: what would each cross-section of this piece have to carry for it to move as one?
        void Back(int bi, int slot)
        {
            ref Body o = ref bodies[bi]; int f0 = o.First, f1 = o.First + o.Count;
            float xx = 0, yy = 0, xy = 0;
            for (int k = f0; k < f1; k++) { int i = BodyBlocks[k]; float dx = wx[i] - o.X, dy = wy[i] - o.Y, m = blocks[i].Mass; xx += m * dx * dx; yy += m * dy * dy; xy += m * dx * dy; }
            float ang = .5f * MathF.Atan2(2 * xy, xx - yy), ux = MathF.Cos(ang), uy = MathF.Sin(ang), tx = -uy, ty = ux;
            float s0 = 1e9f, s1 = -1e9f, t0 = 1e9f, t1 = -1e9f;
            for (int k = f0; k < f1; k++)
            {
                int i = BodyBlocks[k]; float dx = wx[i] - o.X, dy = wy[i] - o.Y, s = dx * ux + dy * uy, t = dx * tx + dy * ty, h = Math.Min(blocks[i].Hx, blocks[i].Hy);
                if (s - h < s0) s0 = s - h; if (s + h > s1) s1 = s + h; if (t - h < t0) t0 = t - h; if (t + h > t1) t1 = t + h;
            }
            float len = s1 - s0, thick = Math.Max(.2f, t1 - t0); if (len < 2.4f || len < thick * 1.7f) return;
            float ax = (o.Vx - pvx[bi]) / Dt, ay = (o.Vy - pvy[bi]) / Dt + G, al = (o.W - pvw[bi]) / Dt, w2 = o.W * o.W;
            int cuts = (int)Clamp(len / .7f, 3, 14); float worst = 1, wcut = 0; int crossed = 0;
            for (int q = 1; q < cuts; q++)
            {
                float cut = s0 + len * q / cuts;
                // the joints that cross here
                float cap = 0, sum = 0, tm = 0; int n = 0;
                for (int k = f0; k < f1; k++)
                {
                    int i = BodyBlocks[k]; float si = (wx[i] - o.X) * ux + (wy[i] - o.Y) * uy; if (si > cut) continue;
                    for (int e = firstBond[i]; e >= 0; e = NextBond(e, i))
                    {
                        ref Bond b = ref bonds[e]; if (!b.Alive) continue; int j = b.A == i ? b.B : b.A; if (j < 0) continue;
                        float sj = (wx[j] - o.X) * ux + (wy[j] - o.Y) * uy; if (sj <= cut) continue;
                        float st = b.St * b.L * b.Hp, t = ((wx[i] + wx[j]) * .5f - o.X) * tx + ((wy[i] + wy[j]) * .5f - o.Y) * ty;
                        sum += st; tm += st * t; cap += st * b.L / 6; n++;
                    }
                }
                if (n == 0) continue; tm /= Math.Max(sum, 1e-4f);
                if (n > 1) cap += sum * thick * .22f;
                float px = o.X + ux * cut + tx * tm, py = o.Y + uy * cut + ty * tm, fx = 0, fy = 0, mo = 0;
                for (int k = f0; k < f1; k++)
                {
                    int i = BodyBlocks[k]; float dx = wx[i] - o.X, dy = wy[i] - o.Y; if (dx * ux + dy * uy <= cut) continue;
                    float m = blocks[i].Mass, gx = m * (ax - al * dy - w2 * dx), gy = m * (ay + al * dx - w2 * dy);
                    fx += gx; fy += gy; mo += (wx[i] - px) * gy - (wy[i] - py) * gx + al * m * (blocks[i].Hx * blocks[i].Hx + blocks[i].Hy * blocks[i].Hy) / 3;
                }
                for (int r = cfHead[slot]; r >= 0; r = cfNext[r])
                {
                    ref Contact c = ref contacts[r >> 1]; float sg = (r & 1) == 1 ? 1 : -1;
                    for (int z = 0; z < c.N; z++)
                    {
                        float cx = z == 0 ? c.P0.X : c.P1.X, cy = z == 0 ? c.P0.Y : c.P1.Y, jn = z == 0 ? c.P0.Jn : c.P1.Jn, jt = z == 0 ? c.P0.Jt : c.P1.Jt;
                        if ((cx - o.X) * ux + (cy - o.Y) * uy <= cut) continue;
                        float k2 = sg * SubSteps / Dt, gx = (c.Nx * jn - c.Ny * jt) * k2, gy = (c.Ny * jn + c.Nx * jt) * k2;
                        fx -= gx; fy -= gy; mo -= (cx - px) * gy - (cy - py) * gx;
                    }
                }
                float N = -(fx * ux + fy * uy);                      // squeezed along the length: helps masonry
                float need = Abs(mo) - Math.Max(0, N) * thick * .16f + Math.Max(0, -N) * thick * .16f;
                float R = need / Math.Max(cap * (n > 1 ? 6f : 3f), .01f);
                if (R > worst) { worst = R; wcut = cut; crossed = n; }
            }
            if (crossed == 0) return;
            backStrain[bi & 511] += Dt * 2 * (worst - .6f) * 4;
            if (backStrain[bi & 511] < .35f) return;
            backStrain[bi & 511] = 0;
            float ex = o.X + ux * wcut, ey = o.Y + uy * wcut; int broke = 0;
            for (int k = f0; k < f1; k++)
            {
                int i = BodyBlocks[k]; if ((wx[i] - o.X) * ux + (wy[i] - o.Y) * uy > wcut) continue;
                for (int e = firstBond[i]; e >= 0; e = NextBond(e, i))
                {
                    ref Bond b = ref bonds[e]; if (!b.Alive) continue; int j = b.A == i ? b.B : b.A; if (j < 0) continue;
                    if ((wx[j] - o.X) * ux + (wy[j] - o.Y) * uy <= wcut) continue; BreakBond(e); broke++;
                }
            }
            if (broke > 0) Emit(Ev.Creak, ex, ey, 1, blocks[BodyBlocks[f0]].Mat, BodyBlocks[f0]);
        }
        readonly float[] backStrain = new float[512]; readonly byte[] nudges = new byte[512];

        /// Rubble will not rest in a thin tall stack: with a drop on one side the upper bits slide off that way.
        bool Slump(int bi)
        {
            ref Body o = ref bodies[bi]; if (o.Y < 1.7f || (rests[bi] & 2) != 0 || nudges[bi & 511] > 7) return false;
            int i = BodyBlocks[o.First]; if (blocks[i].Prop >= 0) return false;
            float ex = Abs(wc[i]) * blocks[i].Hx + Abs(ws[i]) * blocks[i].Hy, r = ex + 1.1f, hl = Heap(o.X - r, o.Y), hr = Heap(o.X + r, o.Y), drop = o.Y - Math.Min(hl, hr);
            if (drop < 1.7f) return false;
            float d = hl < hr - .3f ? -1 : hr < hl - .3f ? 1 : Rnd() < .5f ? -1 : 1, k = Math.Min(1.6f, .5f + .25f * drop) * Math.Min(1, .5f + o.InvMass);
            o.Vx += d * k; o.Vy += .25f; o.W -= d * k * .9f; o.Still = 0; nudges[bi & 511]++; return true;
        }
        /// Height of whatever lies under (x, y): settled, sleeping or standing.
        float Heap(float x, float y)
        {
            int cx = CellX(x); for (int cy = CellY(y); cy >= 0; cy--)
            {
                float best = -1; int c = cy * gridW + cx;
                for (int pass = 0; pass < 2; pass++)
                    for (int e = pass == 0 ? sHead[c] : dHead[c]; e >= 0; e = pass == 0 ? sNext[e] : dNext[e])
                    {
                        int j = pass == 0 ? sBlock[e] : dBlock[e]; if (blocks[j].Body < 0) continue;
                        float ex = Abs(wc[j]) * blocks[j].Hx + Abs(ws[j]) * blocks[j].Hy, ey = Abs(ws[j]) * blocks[j].Hx + Abs(wc[j]) * blocks[j].Hy;
                        if (Abs(wx[j] - x) > ex || wy[j] - ey > y) continue; if (wy[j] + ey > best) best = wy[j] + ey;
                    }
                if (best > 0) return Math.Min(best, y);
            }
            return 0;
        }

        /// A piece that wants to rest while still standing tall loses joints until it lies down.
        bool Crumble(int bi)
        {
            ref Body o = ref bodies[bi]; if (o.Count < 2) return false;
            float y0 = 1e9f, y1 = -1e9f;
            for (int k = o.First; k < o.First + o.Count; k++) { int i = BodyBlocks[k]; float ey = Abs(ws[i]) * blocks[i].Hx + Abs(wc[i]) * blocks[i].Hy; y0 = Math.Min(y0, wy[i] - ey); y1 = Math.Max(y1, wy[i] + ey); }
            if (y1 - y0 < 1.9f) return false;
            int cut = 0; float low = y0 + (y1 - y0) * .45f;
            for (int k = o.First; k < o.First + o.Count; k++)
            {
                int i = BodyBlocks[k]; if (wy[i] > low && Rnd() > .3f) continue;
                for (int e = firstBond[i]; e >= 0; e = NextBond(e, i)) if (bonds[e].Alive && Rnd() < .3f) { BreakBond(e); cut++; }
            }
            if (cut == 0) { int i = BodyBlocks[o.First + (int)(Rnd() * .999f * o.Count)]; for (int e = firstBond[i]; e >= 0; e = NextBond(e, i)) if (bonds[e].Alive) { BreakBond(e); break; } }
            o.Still = 0; float lean = Rnd() < .5f ? -1 : 1; o.W += lean * Rnd(.1f, .3f); o.Vx -= lean * Rnd(.1f, .4f);
            Emit(Ev.Creak, o.X, y0 + .5f, .6f, blocks[BodyBlocks[o.First]].Mat, BodyBlocks[o.First]);
            return true;
        }
    }
}
