// Bodies: making, splitting, shattering, sleeping, settling into the pile. And the grids that find neighbours.
using System;

namespace DBF.Sim
{
    public sealed partial class Site
    {
        public int[] BodyBlocks = new int[8192]; int arenaTop; int[] arenaSwap = new int[8192];
        int[] freeList = new int[512]; int freeBodies;
        int[] awake = new int[1024]; int awakeCount;
        bool[] dirtyBody = new bool[512]; int[] dirtyList = new int[512]; int dirtyCount;
        byte[] rests = new byte[512];                 // bit 0 touches pile or ground, bit 1 touches the standing building, bit 2 another body
        int[] leanBlock = new int[512]; float[] leanW = new float[512];   // a sleeping body's weight on a standing block
        const int AwakeCap = 450;
        int liveAwake;
        public int ActiveBodies { get { return liveAwake; } }

        int AllocBody()
        {
            if (freeBodies > 0) return freeList[--freeBodies];
            if (bodyCount >= bodies.Length)
            {
                int n = bodies.Length * 2;
                Array.Resize(ref bodies, n); Array.Resize(ref freeList, n); Array.Resize(ref dirtyBody, n); Array.Resize(ref dirtyList, n);
                Array.Resize(ref rests, n); Array.Resize(ref leanBlock, n); Array.Resize(ref leanW, n); Array.Resize(ref restOn, n); Array.Resize(ref awake, n + 16);
                GrowSolver(n);
            }
            return bodyCount++;
        }

        void FreeBody(int bi)
        {
            ref Body o = ref bodies[bi];
            if (!o.Alive || bi < FirstBody) return;
            Unlean(bi);
            o = default(Body); o.Asleep = true;
            dirtyBody[bi] = false;
            freeList[freeBodies++] = bi;
        }

        int ArenaTake(int n)
        {
            if (arenaTop + n > BodyBlocks.Length)
            {
                int live = 0;
                for (int b = FirstBody; b < bodyCount; b++) if (bodies[b].Alive) live += bodies[b].Count;
                int size = BodyBlocks.Length; while (size < (live + n) * 2) size *= 2;
                if (arenaSwap.Length < size) arenaSwap = new int[size];
                int top = 0;
                for (int b = FirstBody; b < bodyCount; b++)
                {
                    ref Body o = ref bodies[b]; if (!o.Alive) continue;
                    Array.Copy(BodyBlocks, o.First, arenaSwap, top, o.Count); o.First = top; top += o.Count;
                }
                var t = BodyBlocks; BodyBlocks = arenaSwap; arenaSwap = t; arenaTop = top;
            }
            int f = arenaTop; arenaTop += n; return f;
        }

        /// Blocks list[start..start+n), now at their world poses, become one body moving with the velocity field v + w x (p - o).
        int NewBody(int[] list, int start, int n, float vx, float vy, float w, float ox, float oy)
        {
            int bi = AllocBody();
            int first = ArenaTake(n);
            float m = 0, x = 0, y = 0;
            for (int k = 0; k < n; k++) { int i = list[start + k]; float bm = blocks[i].Mass; m += bm; x += wx[i] * bm; y += wy[i] * bm; BodyBlocks[first + k] = i; }
            if (!(m > 1e-5f)) m = 1e-5f;
            x /= m; y /= m;
            float I = 0;
            for (int k = 0; k < n; k++)
            {
                int i = BodyBlocks[first + k]; ref Block b = ref blocks[i];
                float dx = wx[i] - x, dy = wy[i] - y;
                I += b.Mass * ((b.Hx * b.Hx + b.Hy * b.Hy) / 3f + dx * dx + dy * dy);
                b.Lx = dx; b.Ly = dy; b.La = MathF.Atan2(ws[i], wc[i]); b.Body = bi;
                b.Flags &= ~BlockFlags.Baked;
            }
            ref Body o = ref bodies[bi];
            o = default(Body);
            o.X = x; o.Y = y; o.A = 0; o.Vx = vx - w * (y - oy); o.Vy = vy + w * (x - ox); o.W = w;
            o.InvMass = 1f / m; o.InvInertia = 1f / Math.Max(I, 1e-5f);
            o.First = first; o.Count = n; o.Alive = true; o.Asleep = false; o.Still = 0;
            rests[bi] = 0; leanBlock[bi] = -1; leanW[bi] = 0; dirtyBody[bi] = false;
            return bi;
        }

        void MarkDirty(int bi) { if (bi >= FirstBody && !dirtyBody[bi]) { dirtyBody[bi] = true; dirtyList[dirtyCount++] = bi; } }

        /// Bodies that lost a block or a joint are taken apart along their remaining joints.
        void SplitDirty()
        {
            for (int d = 0; d < dirtyCount; d++)
            {
                int bi = dirtyList[d];
                if (!bodies[bi].Alive || !dirtyBody[bi]) continue;
                Body o = bodies[bi];
                int n = 0; int st = ++stampNow;
                for (int k = o.First; k < o.First + o.Count; k++) { int i = BodyBlocks[k]; if (blocks[i].Body == bi && (blocks[i].Flags & BlockFlags.Gone) == 0) { tmpA[n++] = i; blocks[i].Body = -2; } }
                FreeBody(bi);
                for (int s = 0; s < n; s++)
                {
                    if (stamp[tmpA[s]] == st) continue;
                    int cnt = 0; tmpB[cnt++] = tmpA[s]; stamp[tmpA[s]] = st;
                    for (int q = 0; q < cnt; q++)
                        for (int e = firstBond[tmpB[q]]; e >= 0; e = NextBond(e, tmpB[q]))
                        {
                            if (!bonds[e].Alive) continue;
                            int j = bonds[e].A == tmpB[q] ? bonds[e].B : bonds[e].A;
                            if (j < 0 || stamp[j] == st || blocks[j].Body != -2) continue;
                            stamp[j] = st; tmpB[cnt++] = j;
                        }
                    NewBody(tmpB, 0, cnt, o.Vx, o.Vy, o.W, o.X, o.Y);
                }
            }
            dirtyCount = 0;
        }

        // ---- breaking -----------------------------------------------------------------------------------------------------
        float[] shX = new float[8], shY = new float[8], shW = new float[8], shH = new float[8];
        int brokenThisTick;

        void CutBonds(int i)
        {
            for (int e = firstBond[i]; e >= 0; e = NextBond(e, i)) if (bonds[e].Alive) KillBond(e);
        }

        /// Takes a block out of whatever holds it. Its world pose stays valid.
        void Detach(int i)
        {
            ref Block b = ref blocks[i];
            CutBonds(i);
            if (b.Body == Stand) { looseCheck = true; WakeAround(i, .15f); staticDirt++; RowChanged(i); }
            else if (b.Body == Pile) { staticDirt++; WakeAround(i, .1f); }
            else MarkDirty(b.Body);
        }

        void Dust(int i)
        {
            ref Block b = ref blocks[i];
            if ((b.Flags & BlockFlags.Gone) != 0) return;
            Detach(i); CountDown(i);
            b.Flags |= BlockFlags.Gone; b.Body = -1; b.Stress = 0;
        }

        /// Breaks a block into two to five pieces that fly on with velocity v (plus a kick along kx,ky), or into dust when it is small.
        void Shatter(int i, float vx, float vy, float w, float cx, float cy, float kx, float ky)
        {
            Block b = blocks[i];
            if ((b.Flags & BlockFlags.Gone) != 0) return;
            float x = wx[i], y = wy[i], c = wc[i], s = ws[i];
            brokenThisTick++;
            float kl = MathF.Sqrt(kx * kx + ky * ky); float nx = kl > .01f ? kx / kl : 0, ny = kl > .01f ? ky / kl : 1;
            if (b.Prop >= 0)
            {
                if (IsKeepsake(i)) { FoundProp(i); return; }
                if ((b.Flags & BlockFlags.Keep) != 0) { LoseKeep(i); }
                Emit(Ev.PropBroken, x, y, Props.All[b.Prop].Value, b.Mat, i, b.Prop, nx, ny);
            }
            else Emit(Ev.Break, x, y, b.Mass, b.Mat, i, -1, nx, ny);
            if (b.Mat == Mat.Glass) Emit(Ev.Glass, x, y, b.Mass, Mat.Glass, i, -1, nx, ny);

            Detach(i); CountDown(i);
            int n = 1; shX[0] = shY[0] = 0; shW[0] = b.Hx; shH[0] = b.Hy;
            float area = 4 * b.Hx * b.Hy;
            int want = b.Mat == Mat.Steel || b.Mat == Mat.Iron ? 2 : b.Mat == Mat.Glass ? 4 : (int)Clamp(area / .22f + Rnd(0, 1.2f), 2, 5);
            if (liveAwake > AwakeCap - 90) want = Math.Min(want, 2);
            if (liveAwake > AwakeCap + 40) want = 0;
            const float min = .125f;
            while (n < want)
            {
                int big = -1; float bs = 0;
                for (int k = 0; k < n; k++) { float l = Math.Max(shW[k], shH[k]); if (l > bs) { bs = l; big = k; } }
                float r = Rnd(.34f, .66f);
                if (bs * Math.Min(r, 1 - r) < min) { r = .5f; if (bs * .5f < min) break; }
                if (shW[big] >= shH[big])
                {
                    float h = shW[big], x0 = shX[big]; shX[big] = x0 - h + h * r; shW[big] = h * r;
                    shX[n] = x0 + h - h * (1 - r); shW[n] = h * (1 - r); shY[n] = shY[big]; shH[n] = shH[big];
                }
                else
                {
                    float h = shH[big], y0 = shY[big]; shY[big] = y0 - h + h * r; shH[big] = h * r;
                    shY[n] = y0 + h - h * (1 - r); shH[n] = h * (1 - r); shX[n] = shX[big]; shW[n] = shW[big];
                }
                n++;
            }
            bool dust = want == 0 || (n == 1 && area < .16f) || b.Prop >= 0;
            if (!dust)
            {
                float rc = MathF.Cos(restA[i]), rs = MathF.Sin(restA[i]);
                for (int k = 0; k < n; k++)
                {
                    int j = NewBlock(); if (j < 0) break;
                    InitSide(j); downF[j] = true;
                    ref Block q = ref blocks[j];
                    q = b;
                    q.Flags = (b.Flags & (BlockFlags.Wet | BlockFlags.Hot | BlockFlags.Floor)) | BlockFlags.Shard;
                    q.Hx = shW[k] * .97f; q.Hy = shH[k] * .97f; q.Mass = Math.Max(.002f, b.Mass * (shW[k] * shH[k]) / (b.Hx * b.Hy));
                    q.RestX = b.RestX + rc * shX[k] - rs * shY[k]; q.RestY = b.RestY + rs * shX[k] + rc * shY[k];
                    q.Stress = 0; q.Damage = Math.Min(1, b.Damage + .3f); q.Seed = NextU(); q.Prop = -1;
                    restA[j] = restA[i];
                    float px = x + c * shX[k] - s * shY[k], py = y + s * shX[k] + c * shY[k];
                    wx[j] = px; wy[j] = py; wc[j] = c; ws[j] = s;
                    tmpC[0] = j;
                    float f = Rnd(.5f, 1.1f), spread = .25f + .12f * kl;
                    int nb = NewBody(tmpC, 0, 1, vx - w * (py - cy) + kx * f + Rnd(-spread, spread), vy + w * (px - cx) + ky * f + Rnd(-spread, spread), w + Rnd(-1.2f, 1.2f) * (.4f + .25f * kl), px, py);
                    bodies[nb].Still = 0;
                }
            }
            ref Block old = ref blocks[i];
            old.Flags |= BlockFlags.Gone; old.Body = -1; old.Stress = 0;
        }
        readonly int[] tmpC = new int[4];

        void FoundProp(int i)
        {
            ref Block b = ref blocks[i];
            if ((b.Flags & BlockFlags.Wet) != 0) return;            // Wet on a keepsake = already found
            b.Flags |= BlockFlags.Wet;
            Emit(Ev.PropFound, wx[i], wy[i], Props.All[b.Prop].Value, b.Mat, i, b.Prop);
        }

        void LoseKeep(int i)
        {
            if (!keepIntact) return;
            if (crane.Mattress && !mattressUsed) { mattressUsed = true; Emit(Ev.Catch, wx[i], wy[i], 1, blocks[i].Mat, i, blocks[i].Prop); return; }
            keepIntact = false;
            Emit(Ev.KeepLost, wx[i], wy[i], 1, blocks[i].Mat, i, blocks[i].Prop);
        }

        /// Furniture and the marked thing are free bodies from the start, asleep where they stand.
        void LoosenProps()
        {
            for (int i = 0; i < n0; i++)
            {
                if (!IsFree(i)) continue;
                staticDirt++;
                tmpC[0] = i;
                int bi = NewBody(tmpC, 0, 1, 0, 0, 0, wx[i], wy[i]);
                blocks[i].Flags |= BlockFlags.Loose;
                bodies[bi].Asleep = true; bodies[bi].Still = 10;
                rests[bi] = wy[i] - blocks[i].Hy < .08f ? (byte)1 : (byte)2;
                LeanOnBelow(bi, i);
            }
            RebuildStatic();
        }
        bool IsFree(int i) { return (blocks[i].Prop >= 0 && (blocks[i].Flags & BlockFlags.Anchor) == 0) || (blocks[i].Flags & BlockFlags.Loose) != 0; }

        void LeanOnBelow(int bi, int i)
        {
            float x = wx[i], y = wy[i] - blocks[i].Hy - .05f;
            int c = CellOf(x, y);
            for (int e = sHead[c]; e >= 0; e = sNext[e])
            {
                int j = sBlock[e]; if (blocks[j].Body != Stand) continue;
                if (Abs(x - wx[j]) < blocks[j].Hx + .05f && Abs(y - wy[j]) < blocks[j].Hy + .1f) { leanBlock[bi] = j; leanW[bi] = blocks[i].Mass * G; extY[j] -= leanW[bi]; loadsChanged = true; return; }
            }
        }
        void Unlean(int bi)
        {
            int j = leanBlock[bi]; if (j >= 0 && j < blockCount && blocks[j].Body == Stand) { extY[j] += leanW[bi]; loadsChanged = true; }
            leanBlock[bi] = -1; leanW[bi] = 0;
        }

        // ---- sleep, settle, pile -------------------------------------------------------------------------------------------
        void Wake(int bi)
        {
            ref Body o = ref bodies[bi];
            if (bi < FirstBody || !o.Alive || !o.Asleep) return;
            o.Asleep = false; o.Still = 0; Unlean(bi);
        }

        void WakeAround(int i, float pad)
        {
            float ex = Abs(wc[i]) * blocks[i].Hx + Abs(ws[i]) * blocks[i].Hy + pad, ey = Abs(ws[i]) * blocks[i].Hx + Abs(wc[i]) * blocks[i].Hy + pad;
            WakeBox(wx[i] - ex, wy[i] - ey, wx[i] + ex, wy[i] + ey + .1f);
        }
        void WakeBox(float x0, float y0, float x1, float y1)
        {
            for (int bi = FirstBody; bi < bodyCount; bi++)
            {
                if (!bodies[bi].Alive || !bodies[bi].Asleep) continue;
                for (int k = bodies[bi].First, e = k + bodies[bi].Count; k < e; k++)
                {
                    int j = BodyBlocks[k];
                    float ex = Abs(wc[j]) * blocks[j].Hx + Abs(ws[j]) * blocks[j].Hy, ey = Abs(ws[j]) * blocks[j].Hx + Abs(wc[j]) * blocks[j].Hy;
                    if (wx[j] + ex < x0 || wx[j] - ex > x1 || wy[j] + ey < y0 || wy[j] - ey > y1) continue;
                    Wake(bi); break;
                }
            }
        }

        void ListAwake()
        {
            awakeCount = 0; liveAwake = 0;
            for (int bi = FirstBall; bi < bodyCount; bi++)
                if (bodies[bi].Alive && !bodies[bi].Asleep) { awake[awakeCount++] = bi; if (bi >= FirstBody) liveAwake++; }
        }

        void SyncPose(int bi)
        {
            ref Body o = ref bodies[bi];
            float c = MathF.Cos(o.A), s = MathF.Sin(o.A);
            for (int k = o.First, e = o.First + o.Count; k < e; k++)
            {
                int i = BodyBlocks[k]; ref Block b = ref blocks[i];
                wx[i] = o.X + c * b.Lx - s * b.Ly; wy[i] = o.Y + s * b.Lx + c * b.Ly;
                if (b.La == 0) { wc[i] = c; ws[i] = s; }
                else { float a = o.A + b.La; wc[i] = MathF.Cos(a); ws[i] = MathF.Sin(a); }
            }
        }

        void AfterSolve()
        {
            for (int k = 0; k < awakeCount; k++)
            {
                int bi = awake[k]; ref Body o = ref bodies[bi];
                if (!o.Alive || bi < FirstBody) continue;
                SyncPose(bi);
                if (o.X < gridX0 - 20 || o.X > gridX1 + 20 || o.Y < -8 || o.Y > 400 || Bad(o.X) || Bad(o.Y) || Bad(o.A))
                {
                    int first = o.First, cnt = o.Count;
                    for (int j = 0; j < cnt; j++) { int i = BodyBlocks[first + j]; if (Bad(wx[i])) { wx[i] = 0; wy[i] = 0; wc[i] = 1; ws[i] = 0; } if (IsKeepsake(i)) FoundProp(i); CountDown(i); CutBonds(i); blocks[i].Flags |= BlockFlags.Gone; blocks[i].Body = -1; }
                    FreeBody(bi); continue;
                }
                float ext = o.Count == 1 ? .4f : 1.5f;
                float v = MathF.Sqrt(o.Vx * o.Vx + o.Vy * o.Vy) + Abs(o.W) * ext;
                float quiet = liveAwake > 250 ? .22f : .11f;
                if (v < quiet) o.Still += Dt; else if (v < .35f && o.Still > 0) o.Still = Math.Max(0, o.Still - Dt * .5f); else o.Still = 0;
                if (o.Still > (liveAwake > 250 ? .25f : .5f) && rests[bi] != 0)
                {
                    o.Asleep = true; o.Vx = o.Vy = o.W = 0;
                    if ((rests[bi] & 2) != 0 && restOn[bi] >= 0 && blocks[restOn[bi]].Body == Stand)
                    {
                        int j = restOn[bi]; leanBlock[bi] = j; leanW[bi] = G / o.InvMass; extY[j] -= leanW[bi]; loadsChanged = true;
                    }
                }
            }
            // sleepers whose bed is the ground or the pile become part of the pile, a few per tick
            int span = Math.Max(1, bodyCount - FirstBody), looks = Math.Min(span, 24 + span / 24);
            for (int q = 0; q < looks; q++)
            {
                if (++settleAt >= bodyCount) settleAt = FirstBody;
                int bi = settleAt; if (bi >= bodyCount) break;
                ref Body o = ref bodies[bi];
                if (!o.Alive || !o.Asleep) continue;
                int only = BodyBlocks[o.First];
                if (blocks[only].Prop >= 0) continue;                       // furniture and keepsakes stay themselves
                o.Still += Dt * (span / (float)looks);
                if (o.Still < 1.2f) continue;
                int bed = Bed(bi);
                if (bed == 1) Bake(bi);
                else if (bed == 0) { Wake(bi); }
            }
            // too much moving at once: the smallest and oldest crumbs turn to dust, then the calm ones are frozen into the pile
            if (liveAwake > AwakeCap)
            {
                int over = liveAwake - AwakeCap;
                for (int pass = 0; pass < 3 && over > 0; pass++)
                    for (int bi = FirstBody; bi < bodyCount && over > 0; bi++)
                    {
                        ref Body o = ref bodies[bi];
                        if (!o.Alive || o.Asleep || o.Count != 1) continue;
                        int i = BodyBlocks[o.First]; if (blocks[i].Prop >= 0) continue;
                        float area = 4 * blocks[i].Hx * blocks[i].Hy; int age = tick - born[i];
                        if (pass == 0 ? area < .1f && age > 60 : pass == 1 ? area < .2f && age > 30 : area < .4f) { Dust(i); FreeBody(bi); over--; }
                    }
                dirtyCount = 0;
                for (int bi = FirstBody; bi < bodyCount; bi++) dirtyBody[bi] = false;
            }
        }
        int settleAt = FirstBody;
        int[] restOn = new int[512];

        /// 1 = rests on ground or pile only, 2 = something else holds it, 0 = nothing under it
        int Bed(int bi)
        {
            ref Body o = ref bodies[bi]; int found = 0;
            for (int k = o.First; k < o.First + o.Count; k++)
            {
                int i = BodyBlocks[k];
                float ex = Abs(wc[i]) * blocks[i].Hx + Abs(ws[i]) * blocks[i].Hy, ey = Abs(ws[i]) * blocks[i].Hx + Abs(wc[i]) * blocks[i].Hy;
                if (wy[i] - ey < .06f) { found |= 1; continue; }
                int cx0 = CellX(wx[i] - ex - .05f), cx1 = CellX(wx[i] + ex + .05f), cy0 = CellY(wy[i] - ey - .08f), cy1 = CellY(wy[i] + ey);
                for (int cy = cy0; cy <= cy1; cy++) for (int cx = cx0; cx <= cx1; cx++)
                    for (int pass = 0; pass < 2; pass++)
                        for (int e = pass == 0 ? sHead[cy * gridW + cx] : dHead[cy * gridW + cx]; e >= 0; e = pass == 0 ? sNext[e] : dNext[e])
                        {
                            int j = pass == 0 ? sBlock[e] : dBlock[e];
                            if (j == i || (blocks[j].Flags & BlockFlags.Gone) != 0 || blocks[j].Body == bi || blocks[j].Body < 0) continue;
                            if (pass == 0 && blocks[j].Body > Pile) continue;
                            if (wy[j] > wy[i] + ey * .5f && blocks[j].Body != Stand) continue;
                            float jx = Abs(wc[j]) * blocks[j].Hx + Abs(ws[j]) * blocks[j].Hy, jy = Abs(ws[j]) * blocks[j].Hx + Abs(wc[j]) * blocks[j].Hy;
                            if (Abs(wx[i] - wx[j]) > ex + jx + .05f || Abs(wy[i] - wy[j]) > ey + jy + .06f) continue;
                            if (wy[j] > wy[i]) continue;
                            found |= blocks[j].Body == Pile ? 1 : blocks[j].Body == Stand ? 2 : 4;
                        }
            }
            return (found & 2) != 0 ? 2 : (found & 1) != 0 ? 1 : (found & 4) != 0 ? 2 : 0;
        }

        void Bake(int bi)
        {
            ref Body o = ref bodies[bi];
            for (int k = o.First; k < o.First + o.Count; k++)
            {
                int i = BodyBlocks[k]; ref Block b = ref blocks[i];
                CutBonds(i); CountDown(i);
                b.Body = Pile; b.Lx = wx[i]; b.Ly = wy[i]; b.La = MathF.Atan2(ws[i], wc[i]); b.Flags |= BlockFlags.Baked; b.Stress = 0;
                StaticInsert(i);
                PileAdd(i);
            }
            FreeBody(bi);
        }

        /// The ball and the bangs dig settled rubble loose again.
        void Unbake(int i)
        {
            if (blocks[i].Body != Pile || liveAwake > AwakeCap - 60) return;
            staticDirt++; tmpC[0] = i;
            WakeAround(i, .05f);
            int bi = NewBody(tmpC, 0, 1, 0, 0, 0, wx[i], wy[i]);
            liveAwake++;
        }

        const float PileCell = .5f; float[] pileH = new float[64]; float pileX0;
        void InitPile() { pileX0 = gridX0; int n = (int)((gridX1 - gridX0) / PileCell) + 2; if (pileH.Length < n) pileH = new float[n]; Array.Clear(pileH, 0, pileH.Length); }
        void PileAdd(int i)
        {
            float ex = Abs(wc[i]) * blocks[i].Hx + Abs(ws[i]) * blocks[i].Hy, ey = Abs(ws[i]) * blocks[i].Hx + Abs(wc[i]) * blocks[i].Hy;
            int a = (int)Clamp((wx[i] - ex - pileX0) / PileCell + .5f, 0, pileH.Length - 1), b = (int)Clamp((wx[i] + ex - pileX0) / PileCell, 0, pileH.Length - 1);
            for (int k = a; k <= b; k++) if (wy[i] + ey > pileH[k]) pileH[k] = wy[i] + ey;
        }
        public float PileHeight(float x)
        {
            float f = Clamp((x - pileX0) / PileCell, 0, pileH.Length - 1.001f); int i = (int)f; f -= i;
            return pileH[i] * (1 - f) + pileH[Math.Min(i + 1, pileH.Length - 1)] * f;
        }
        void RebuildPile()
        {
            Array.Clear(pileH, 0, pileH.Length);
            for (int i = 0; i < blockCount; i++) if (blocks[i].Body == Pile) PileAdd(i);
        }

        // ---- grids ------------------------------------------------------------------------------------------------------------
        const float Cell = 1.25f;
        float gridX0, gridX1; int gridW, gridH;
        int[] sHead = new int[64], sNext = new int[4096], sBlock = new int[4096]; int sCount, staticDirt;
        int[] dHead = new int[64], dNext = new int[4096], dBlock = new int[4096]; int dCount;
        int[] dCells = new int[4096]; int dCellCount;

        void InitGrid(float x0, float x1, float top)
        {
            gridX0 = x0; gridX1 = x1;
            gridW = (int)((x1 - x0) / Cell) + 2; gridH = (int)(top / Cell) + 3;
            int n = gridW * gridH;
            if (sHead.Length < n) { sHead = new int[n]; dHead = new int[n]; }
            for (int i = 0; i < sHead.Length; i++) { sHead[i] = -1; dHead[i] = -1; }
            sCount = dCount = dCellCount = 0; staticDirt = 0;
        }
        int CellX(float x) { int c = (int)((x - gridX0) * (1 / Cell)); return c < 0 ? 0 : c >= gridW ? gridW - 1 : c; }
        int CellY(float y) { int c = (int)(y * (1 / Cell)) + 1; return y < 0 ? 0 : c >= gridH ? gridH - 1 : c; }
        int CellOf(float x, float y) { return CellY(y) * gridW + CellX(x); }

        void StaticInsert(int i)
        {
            float ex = Abs(wc[i]) * blocks[i].Hx + Abs(ws[i]) * blocks[i].Hy, ey = Abs(ws[i]) * blocks[i].Hx + Abs(wc[i]) * blocks[i].Hy;
            int x0 = CellX(wx[i] - ex), x1 = CellX(wx[i] + ex), y0 = CellY(wy[i] - ey), y1 = CellY(wy[i] + ey);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    if (sCount >= sNext.Length) { Array.Resize(ref sNext, sCount * 2); Array.Resize(ref sBlock, sCount * 2); }
                    int c = y * gridW + x; sBlock[sCount] = i; sNext[sCount] = sHead[c]; sHead[c] = sCount++;
                }
        }
        void RebuildStatic()
        {
            for (int i = 0; i < sHead.Length; i++) sHead[i] = -1;
            sCount = 0; staticDirt = 0;
            for (int i = 0; i < blockCount; i++) if (blocks[i].Body == Stand || blocks[i].Body == Pile) StaticInsert(i);
        }
        void DynamicGrid()
        {
            for (int k = 0; k < dCellCount; k++) dHead[dCells[k]] = -1;
            dCount = 0; dCellCount = 0;
            for (int bi = FirstBody; bi < bodyCount; bi++)
            {
                ref Body o = ref bodies[bi]; if (!o.Alive) continue;
                for (int k = o.First, z = o.First + o.Count; k < z; k++)
                {
                    int i = BodyBlocks[k]; ref Block b = ref blocks[i];
                    float ex = Abs(wc[i]) * b.Hx + Abs(ws[i]) * b.Hy, ey = Abs(ws[i]) * b.Hx + Abs(wc[i]) * b.Hy;
                    int x0 = CellX(wx[i] - ex), x1 = CellX(wx[i] + ex), y0 = CellY(wy[i] - ey), y1 = CellY(wy[i] + ey);
                    for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                        {
                            if (dCount >= dNext.Length) { Array.Resize(ref dNext, dCount * 2); Array.Resize(ref dBlock, dCount * 2); }
                            int c = y * gridW + x;
                            if (dHead[c] < 0) { if (dCellCount >= dCells.Length) Array.Resize(ref dCells, dCellCount * 2); dCells[dCellCount++] = c; }
                            dBlock[dCount] = i; dNext[dCount] = dHead[c]; dHead[c] = dCount++;
                        }
                }
            }
        }
    }
}
