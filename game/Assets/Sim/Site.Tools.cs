// Everything the yard sells that is not simply a bigger number: spikes, bell, furnace, magnet, saw chain, thumper, dynamite, goose, sweepers.
using System;
using System.Collections.Generic;

namespace DBF.Sim
{
    public sealed partial class Site
    {
        // dynamite
        int dynUsed; readonly List<DynStick> sticks = new List<DynStick>(16);
        // magnet
        float glueMass, glueR; int glued;
        // fire
        int[] hot = new int[256]; int hotCount;
        // thumper: rings running along the ground
        struct Wave { public float X, R, Max; } readonly Wave[] waves = new Wave[4]; int thumpReady;
        int bellReady, sawAt, noteAt;
        // the goose
        enum GooseDo : byte { Home, Fly, Peck, Back }
        GooseDo gDo; float gX, gY, gFace = 1, gTime; int gBond = -1; bool gCarry; int gRest;
        float sweepDebt; int swept;

        public int DynamiteLeft { get { return Math.Max(0, crane.Dynamite - dynUsed); } }
        public IReadOnlyList<DynStick> Sticks { get { return sticks; } }
        public void GoosePose(out bool present, out float x, out float y, out bool carrying, out float facing) { present = crane.Goose; x = gX; y = gY; carrying = gCarry; facing = gFace; }

        void InitTools()
        {
            dynUsed = 0; sticks.Clear(); hotCount = 0; thumpReady = bellReady = sawAt = noteAt = 0; for (int i = 0; i < waves.Length; i++) waves[i] = default(Wave);
            gDo = GooseDo.Home; gX = tipX - 6.5f; gY = 0; gFace = 1; gBond = -1; gCarry = false; gRest = 0; glued = 0; sweepDebt = 0; swept = 0;
        }

        void ToolsTick(in CraneInput input)
        {
            if (input.Thump && crane.Thumper && tick >= thumpReady) Thump(tipX);
            if (input.PlaceDynamite && !Bad(input.DynX) && !Bad(input.DynY)) Place(input.DynX, input.DynY);
            if (input.LightFuse) LightAll();
            if (input.SendGoose && crane.Goose && !Bad(input.GooseX) && !Bad(input.GooseY)) SendGoose(input.GooseX, input.GooseY);
            WavesTick(); FuseTick(); FireTick();
            if (crane.Goose) GooseTick();
            if (crane.Sweepers > 0) SweepTick();
            if (crane.ChainCuts) SawTick();
            if (crane.Ball == BallKind.Magnet) MagnetTick(); else if (glued > 0) DropGlued();
        }

        // ---- kinds of ball ---------------------------------------------------------------------------------------------------
        float BallPower(int k, Mat m)
        {
            float p = crane.Spikes ? 1.3f : 1;
            if (k > 0) return p;
            switch (crane.Ball)
            {
                case BallKind.Furnace: return m == Mat.Timber || m == Mat.Plaster ? p * 2f : p * 1.1f;
                case BallKind.Magnet: return m == Mat.Steel || m == Mat.Iron ? p * 1.8f : p;
                case BallKind.Bell: return m == Mat.Glass || m == Mat.Tile ? p * 2f : p;
                default: return p;
            }
        }

        /// Leaning on something also counts for something.
        void BallTouch(ref Contact c, float vx, float vy, float px, float py)
        {
            int i = c.A; if (blocks[i].Body < 0) return;
            if (crane.Ball == BallKind.Furnace && c.B == BallKey) Ignite(i);
            // caught behind something with the whole crane pulling: it grinds its way out
            if (c.B == BallKey && !slack && blocks[i].Body == Stand && blocks[i].Prop < 0 && vx * vx + vy * vy < .5f)
            {
                float pull = -ropeJ[0] * SubSteps / Dt * bodies[FirstBall].InvMass, side = (ropeNx[0] * c.Nx + ropeNy[0] * c.Ny); if (side > .25f && pull > 3f) { blocks[i].Damage = Math.Min(1, blocks[i].Damage + Dt * .3f / Math.Max(.5f, hits[Math.Min(i, n0 - 1)])); if (blocks[i].Damage >= 1) { Blow(px); if (i < n0) Grant(bear[i] / bearMax); Shatter(i, 0, 0, 0, px, py, -c.Nx, -c.Ny); return; } }
            }
            if (crane.Spikes && blocks[i].Prop < 0 && blocks[i].Body == Stand)
            {
                float drag = Abs(-vx * c.Ny + vy * c.Nx); if (drag < .8f) return;
                blocks[i].Damage = Math.Min(.97f, blocks[i].Damage + drag * Dt * (Firm(i) ? .12f / Math.Max(.4f, hits[i]) : .35f / Tuning.Tough[(int)blocks[i].Mat]));
            }
        }

        void BallSpecial(int k, int i, float px, float py, float app, float power)
        {
            if (k > 0) return;
            switch (crane.Ball)
            {
                case BallKind.Piano:                                        // a chord: soft and wide
                    if (app < 1.6f || tick < noteAt) return; noteAt = tick + 9;
                    ShakeBonds(px, py, 3.4f + ballR[0], .05f + .012f * Math.Min(app, 12), false);
                    if (app > 4) Emit(Ev.Hit, px, py, app * 2, Mat.Prop, i, (short)Props.Find("piano"));
                    break;
                case BallKind.Bell:
                    if (app < 1.2f || tick < bellReady) return; bellReady = tick + 26;
                    float r = 4.5f + 5f * crane.CrackSpread + Math.Min(app, 14) * .35f;
                    Emit(Ev.Bell, px, py, r, Mat.Iron); ShakeBonds(px, py, r, .05f + .016f * Math.Min(app, 14), true);
                    break;
                case BallKind.Furnace: Ignite(i); if (app > 3) for (int e = firstBond[i]; e >= 0; e = NextBond(e, i)) if (bonds[e].Alive) { int j = bonds[e].A == i ? bonds[e].B : bonds[e].A; if (j >= 0 && Rnd() < .5f) Ignite(j); } break;
            }
        }

        /// Every joint within r loses up to `take` of its strength, most near the middle. Glass does not like it.
        void ShakeBonds(float x, float y, float r, float take, bool shatterGlass)
        {
            Blow(x);
            for (int e = 0; e < bondCount; e++)
            {
                ref Bond b = ref bonds[e]; if (!b.Alive || blocks[b.A].Body != Stand) continue;
                float dx = b.X - x, dy = b.Y - y, d2 = dx * dx + dy * dy; if (d2 > r * r) continue;
                float f = 1 - MathF.Sqrt(d2) / r;
                float slow = Slow(ref b), loss = (.35f + .65f * f) * Rnd(.6f, 1.4f) * (slow < 1 ? Loosen(ref b, take * .9f) : take / MathF.Sqrt(Math.Max(.3f, b.Tough))); stressLive = true; loadsChanged = true;
                b.Hp = slow < 1 ? Math.Max(Math.Min(b.Hp, .42f), b.Hp - loss) : b.Hp - loss;   // shaking loosens what carries, it takes a blow to finish it
                if (b.Hp < .03f) BreakBond(e);
            }
            if (!shatterGlass) return;
            int max = 10;
            for (int i = 0; i < n0 && max > 0; i++)
                if (blocks[i].Mat == Mat.Glass && blocks[i].Body == Stand && blocks[i].Prop < 0)
                { float dx = wx[i] - x, dy = wy[i] - y; if (dx * dx + dy * dy < r * r * .6f && Rnd() < .6f) { Shatter(i, 0, 0, 0, 0, 0, Rnd(-1, 1), 0); max--; } }
        }

        // ---- furnace -------------------------------------------------------------------------------------------------------------
        void Ignite(int i)
        {
            ref Block b = ref blocks[i];
            if ((b.Flags & (BlockFlags.Hot | BlockFlags.Gone | BlockFlags.Keep | BlockFlags.Wet)) != 0 || b.Body < 0 || IsKeepsake(i)) return;
            if (hotCount >= hot.Length) return;
            b.Flags |= BlockFlags.Hot; hot[hotCount++] = i;
            if (b.Mat == Mat.Steel || b.Mat == Mat.Iron) for (int e = firstBond[i]; e >= 0; e = NextBond(e, i)) { bonds[e].Hp *= .8f; stressLive = loadsChanged = true; }
        }
        static bool Burns(Mat m) { return m == Mat.Timber || m == Mat.Prop; }
        void FireTick()
        {
            if (hotCount == 0 || tick % 6 != 0) return;
            int keep = 0; int n = hotCount;
            for (int k = 0; k < n; k++)
            {
                int i = hot[k]; ref Block b = ref blocks[i];
                if ((b.Flags & (BlockFlags.Gone | BlockFlags.Hot)) != BlockFlags.Hot) continue;
                float dt = 6 * Dt;
                if (!Burns(b.Mat))
                {
                    if (Rnd() < dt / 3f) { b.Flags &= ~BlockFlags.Hot; continue; }
                    hot[keep++] = i; continue;
                }
                b.Damage = Math.Min(1, b.Damage + dt / (b.Body == Stand ? 5.5f : 9f));
                for (int e = firstBond[i]; e >= 0; e = NextBond(e, i))
                {
                    if (!bonds[e].Alive) continue; bonds[e].Hp -= dt / 6f; stressLive = loadsChanged = true;
                    int j = bonds[e].A == i ? bonds[e].B : bonds[e].A;
                    if (j >= 0 && Burns(blocks[j].Mat) && (blocks[j].Flags & BlockFlags.Hot) == 0 && Rnd() < dt * .32f) spread = j;
                    if (bonds[e].Hp < .03f) BreakBond(e);
                }
                if (b.Damage >= 1)
                {
                    Emit(Ev.Break, wx[i], wy[i], b.Mass, b.Mat, i); Blow(wx[i]); Dust(i); continue;
                }
                hot[keep++] = i;
                if (spread >= 0 && keep < k) { int j = spread; blocks[j].Flags |= BlockFlags.Hot; hot[keep++] = j; }
                else if (spread >= 0) { late[lateCount & 15] = spread; lateCount++; }
                spread = -1;
            }
            hotCount = keep;
            for (int k = 0; k < Math.Min(lateCount, 16); k++) Ignite(late[k]);
            lateCount = 0;
        }
        int spread = -1, lateCount; readonly int[] late = new int[16];

        // ---- magnet ----------------------------------------------------------------------------------------------------------------
        void MagnetTick()
        {
            ref Body ball = ref bodies[FirstBall]; float R = ballR[0], reach = R + 2.6f;
            int x0 = CellX(ball.X - reach), x1 = CellX(ball.X + reach), y0 = CellY(ball.Y - reach), y1 = CellY(ball.Y + reach);
            for (int cy = y0; cy <= y1; cy++) for (int cx = x0; cx <= x1; cx++)
                {
                    for (int e = sHead[cy * gridW + cx]; e >= 0; e = sNext[e])
                    {
                        int j = sBlock[e]; if (blocks[j].Body != Pile || !Iron(j)) continue;
                        float dx = ball.X - wx[j], dy = ball.Y - wy[j]; if (dx * dx + dy * dy < reach * reach * .7f) Unbake(j);
                    }
                    for (int e = dHead[cy * gridW + cx]; e >= 0; e = dNext[e])
                    {
                        int j = dBlock[e]; int bj = blocks[j].Body; if (bj < FirstBody || !Iron(j) || bodies[bj].Count != 1) continue;
                        float dx = ball.X - wx[j], dy = ball.Y - wy[j], d = MathF.Sqrt(dx * dx + dy * dy); if (d > reach || d < .01f) continue;
                        Wake(bj); ref Body o = ref bodies[bj];
                        float gap = d - R - Math.Min(blocks[j].Hx, blocks[j].Hy);
                        if (gap < .22f && glued < 26) { Glue(j, bj); continue; }
                        float pull = 26f / (1 + gap * gap); o.Vx += (dx / d * pull + (ball.Vx - o.Vx) * 1.5f) * Dt; o.Vy += (dy / d * pull + G * .6f) * Dt;
                    }
                }
        }
        bool Iron(int i) { Mat m = blocks[i].Mat; return (m == Mat.Steel || m == Mat.Iron) && blocks[i].Prop < 0 && (blocks[i].Flags & (BlockFlags.Gone | BlockFlags.Glued)) == 0 && (blocks[i].Hx < 1.6f && blocks[i].Hy < 1.6f); }
        void Glue(int i, int bi)
        {
            ref Body ball = ref bodies[FirstBall]; ref Block b = ref blocks[i];
            float c = MathF.Cos(ball.A), s = MathF.Sin(ball.A), dx = wx[i] - ball.X, dy = wy[i] - ball.Y;
            CutBonds(i); FreeBody(bi); CountDown(i);
            b.Body = FirstBall; b.Lx = c * dx + s * dy; b.Ly = -s * dx + c * dy; b.La = MathF.Atan2(ws[i], wc[i]) - ball.A; b.Flags |= BlockFlags.Glued;
            glued++; float area = 4 * b.Hx * b.Hy, R = ballR[0]; glueR = Math.Min(crane.BallRadius * .8f, MathF.Sqrt(R * R + area * .3f) - crane.BallRadius); glueMass = Math.Min(crane.BallMass * .8f, glueMass + b.Mass);
            Emit(Ev.Spark, wx[i], wy[i], 2, b.Mat, i);
        }
        void DropGlued()
        {
            for (int i = 0; i < blockCount && glued > 0; i++)
            {
                if ((blocks[i].Flags & BlockFlags.Glued) == 0) continue;
                WorldPose(i, out float x, out float y, out float a); wx[i] = x; wy[i] = y; wc[i] = MathF.Cos(a); ws[i] = MathF.Sin(a);
                blocks[i].Flags &= ~BlockFlags.Glued; tmpC[0] = i; NewBody(tmpC, 0, 1, bodies[FirstBall].Vx, bodies[FirstBall].Vy, 0, x, y); glued--;
            }
            glued = 0; glueMass = glueR = 0;
        }

        // ---- the chain that saws -----------------------------------------------------------------------------------------------------
        void SawTick()
        {
            if (slipped) return;
            ref Body ball = ref bodies[FirstBall];
            float dx = ball.X - tipX, dy = ball.Y - tipY, l = MathF.Sqrt(dx * dx + dy * dy); if (l < .5f) return;
            float nx = -dy / l, ny = dx / l, vt = tipVx * nx, vb = ball.Vx * nx + ball.Vy * ny; int n = (int)(l / .22f), st = ++stampNow; float drag = 0;
            for (int k = 1; k < n; k++)
            {
                float t = k / (float)n, px = tipX + dx * t, py = tipY + dy * t, v = Abs(vt + (vb - vt) * t); if (v < .5f) continue;
                for (int e = sHead[CellOf(px, py)]; e >= 0; e = sNext[e])
                {
                    int i = sBlock[e]; if (stamp[i] == st || blocks[i].Body != Stand || (blocks[i].Flags & BlockFlags.Keep) != 0) continue;
                    float lx = wc[i] * (px - wx[i]) + ws[i] * (py - wy[i]), ly = -ws[i] * (px - wx[i]) + wc[i] * (py - wy[i]);
                    if (Abs(lx) > blocks[i].Hx || Abs(ly) > blocks[i].Hy) continue;
                    stamp[i] = st; float tough = Tuning.Tough[(int)blocks[i].Mat];
                    blocks[i].Damage += Dt * crane.DamageScale * (Firm(i) ? Math.Min(v, 6f) * .03f * Might() / Math.Max(.4f, hits[i]) : v * .42f / tough); drag += tough;
                    if (tick >= sawAt) { sawAt = tick + 7; Emit(blocks[i].Mat == Mat.Steel || blocks[i].Mat == Mat.Iron ? Ev.Spark : Ev.Hit, px, py, v, blocks[i].Mat, i, -1, nx, ny); }
                    if (blocks[i].Damage >= 1) { blocks[i].Damage = 1; Blow(px); if (i < n0) Grant(bear[i] / bearMax); Shatter(i, 0, 0, 0, 0, 0, nx * vb * .15f, ny * vb * .15f); break; }
                }
            }
            if (drag > 0) { float f = 1 - Math.Min(.02f, drag * .0015f); ball.Vx *= f; ball.Vy *= f; }
        }

        // ---- thumper --------------------------------------------------------------------------------------------------------------------
        void Thump(float x)
        {
            thumpReady = tick + 150; int w = 0; for (int i = 0; i < waves.Length; i++) if (waves[i].Max <= 0) { w = i; break; }
            waves[w].X = x; waves[w].R = 0; waves[w].Max = 15; Emit(Ev.Thump, x, 0, 15, Mat.Stone);
        }
        void WavesTick()
        {
            for (int w = 0; w < waves.Length; w++)
            {
                if (waves[w].Max <= 0) continue; float r0 = waves[w].R, r1 = r0 + 20f * Dt, x = waves[w].X, f = 1 - r0 / waves[w].Max; waves[w].R = r1; if (r1 >= waves[w].Max) { waves[w].Max = 0; continue; }
                for (int e = 0; e < bondCount; e++)
                {
                    ref Bond b = ref bonds[e]; if (!b.Alive || b.Y > 3.2f || blocks[b.A].Body != Stand) continue; float d = Abs(b.X - x); if (d < r0 || d >= r1) continue;
                    if ((tick & 7) == 0) Blow(b.X);
                    bool firm = Slow(ref b) < 1; b.Hp -= f * (b.B < 0 ? 1.25f : 1 - b.Y * .25f) * Rnd(.7f, 1.3f) * (firm ? Loosen(ref b, .07f) : .3f * crane.DamageScale / MathF.Sqrt(Math.Max(.4f, b.Tough))) * (.6f + 1.6f * Math.Max(blocks[b.A].Damage, b.B >= 0 ? blocks[b.B].Damage : 0)); stressLive = loadsChanged = true;
                    if (!firm) blocks[b.A].Damage = Math.Min(.9f, blocks[b.A].Damage + .05f * f);
                    if (b.Hp < .03f) { if (firm) Grant(.3f * bear[b.A] / bearMax); BreakBond(e); }
                }
                for (int bi = FirstBody; bi < bodyCount; bi++)
                {
                    ref Body o = ref bodies[bi]; if (!o.Alive || o.Y > 4) continue; float d = Abs(o.X - x); if (d < r0 || d >= r1) continue;
                    Wake(bi); o.Vy += 2.4f * f; o.W += Rnd(-1.5f, 1.5f) * f;
                }
            }
        }

        // ---- dynamite ------------------------------------------------------------------------------------------------------------------------
        void Place(float x, float y)
        {
            if (DynamiteLeft <= 0) return; int best = -1; float bd = 9f, bx = x, by = y;
            for (int i = 0; i < blockCount; i++)
            {
                int b = blocks[i].Body; if (b < 0 || b == Pile || blocks[i].Prop >= 0 || (blocks[i].Flags & (BlockFlags.Keep | BlockFlags.Glued)) != 0) continue;
                float dx = x - wx[i], dy = y - wy[i], lx = wc[i] * dx + ws[i] * dy, ly = -ws[i] * dx + wc[i] * dy, qx = Clamp(lx, -blocks[i].Hx, blocks[i].Hx), qy = Clamp(ly, -blocks[i].Hy, blocks[i].Hy);
                float d = (lx - qx) * (lx - qx) + (ly - qy) * (ly - qy) + (b == Stand ? 0 : 1); if (d < bd) { bd = d; best = i; bx = wx[i] + wc[i] * qx - ws[i] * qy; by = wy[i] + ws[i] * qx + wc[i] * qy; }
            }
            if (best < 0) return; dynUsed++; DynStick s; s.X = bx; s.Y = by; s.Block = best; s.Fuse = 1.6f; s.Lit = false; sticks.Add(s);
            WorldPose(best, out float px, out float py, out float a); stickLocal[(sticks.Count - 1) & 63] = (bx - px) * MathF.Cos(a) + (by - py) * MathF.Sin(a); stickLocalY[(sticks.Count - 1) & 63] = -(bx - px) * MathF.Sin(a) + (by - py) * MathF.Cos(a);
        }
        readonly float[] stickLocal = new float[64], stickLocalY = new float[64];
        void LightAll()
        {
            int n = 0; for (int i = 0; i < sticks.Count; i++) { DynStick s = sticks[i]; if (s.Lit) continue; s.Lit = true; s.Fuse = 1.4f + .28f * n++; sticks[i] = s; Emit(Ev.Fuse, s.X, s.Y, s.Fuse, Mat.Stone, i); }
        }
        void FuseTick()
        {
            for (int i = 0; i < sticks.Count; i++)
            {
                DynStick s = sticks[i];
                if (s.Block >= 0 && s.Block < blockCount && blocks[s.Block].Body >= 0) { WorldPose(s.Block, out float px, out float py, out float a); float c = MathF.Cos(a), q = MathF.Sin(a); s.X = px + c * stickLocal[i & 63] - q * stickLocalY[i & 63]; s.Y = py + q * stickLocal[i & 63] + c * stickLocalY[i & 63]; }
                else if (s.Block >= 0) { s.Block = -1; } else if (s.Y > .15f) s.Y = Math.Max(.15f, s.Y - 5 * Dt);
                if (s.Lit) s.Fuse -= Dt;
                sticks[i] = s;
                if (s.Lit && s.Fuse <= 0) { for (int k = i; k < sticks.Count - 1; k++) { stickLocal[k & 63] = stickLocal[(k + 1) & 63]; stickLocalY[k & 63] = stickLocalY[(k + 1) & 63]; } sticks.RemoveAt(i); i--; Boom(s.X, s.Y, 2.9f + .15f * Math.Min(10, bp.Height * .1f)); }
            }
        }

        /// A bang: shatters what is close, cracks what is near, throws what is loose.
        void Boom(float x, float y, float r)
        {
            Emit(Ev.Boom, x, y, r, Mat.Stone); int cnt = blockCount, broken = 0;
            for (int i = 0; i < cnt; i++)
            {
                int b = blocks[i].Body; if (b < 0 || b < FirstBody && b > Pile) continue;
                float dx = wx[i] - x, dy = wy[i] - y, d = Math.Max(0, MathF.Sqrt(dx * dx + dy * dy) - Math.Min(blocks[i].Hx, blocks[i].Hy)); if (d > r) continue;
                float f = 1 - d / r, l = Math.Max(.2f, MathF.Sqrt(dx * dx + dy * dy)), push = 9f * f;
                if (blocks[i].Prop >= 0) { PropKnock(i, 40 * f, 9 * f); if ((blocks[i].Flags & BlockFlags.Gone) != 0) continue; }
                else if (b != Pile && broken < 26 && (Firm(i) ? Wear(i, 3.6f * f * f * Math.Min(2, crane.DamageScale), out _) : 95 * f * f * crane.DamageScale > BreakCost(i))) { broken++; if (b == Stand && i < n0) Grant(bear[i] / bearMax); float bvx = b == Stand ? 0 : bodies[b].Vx, bvy = b == Stand ? 0 : bodies[b].Vy; Shatter(i, bvx, bvy, 0, wx[i], wy[i], dx / l * push * .8f, dy / l * push * .8f + 1.5f * f); continue; }
                else if (b == Stand) { if (!Firm(i)) blocks[i].Damage = Math.Min(.95f, blocks[i].Damage + .7f * f); continue; }
                if (b == Pile) { Unbake(i); b = blocks[i].Body; if (b == Pile) continue; }
                if (b >= FirstBody) { Wake(b); ref Body o = ref bodies[b]; float m = Math.Min(1, o.InvMass * .8f) * push / Math.Max(1, o.Count * .4f); o.Vx += dx / l * m; o.Vy += dy / l * m + m * .3f; o.W += Rnd(-3, 3) * f * Math.Min(1, o.InvMass); }
            }
            ShakeBonds(x, y, r * 1.35f, .7f, true);
            for (int k = 0; k < ballCount; k++) { ref Body o = ref bodies[FirstBall + k]; float dx = o.X - x, dy = o.Y - y, l = MathF.Sqrt(dx * dx + dy * dy); if (l < r * 1.5f && l > .1f) { float p = 5f * (1 - l / (r * 1.5f)) * Math.Min(1, o.InvMass * 2); o.Vx += dx / l * p; o.Vy += dy / l * p; } }
        }

        // ---- Barbara -----------------------------------------------------------------------------------------------------------------------------
        void SendGoose(float x, float y)
        {
            int best = -1; float bs = -1e9f;
            for (int e = 0; e < bondCount; e++)
            {
                ref Bond b = ref bonds[e]; if (!b.Alive || blocks[b.A].Body != Stand || (blocks[b.A].Flags & BlockFlags.Keep) != 0) continue;
                float d = MathF.Sqrt((b.X - x) * (b.X - x) + (b.Y - y) * (b.Y - y)), s = Math.Min(b.R, 1.5f) * 3 - d * (d > 3 ? 2 : .5f); if (s > bs) { bs = s; best = e; }
            }
            if (best < 0) return; gBond = best; gDo = GooseDo.Fly; gCarry = false; gTime = 0; Emit(Ev.Honk, gX, gY, .4f, Mat.Prop);
        }
        void GooseTick()
        {
            float homeX = tipX - 6.5f; gTime += Dt;
            switch (gDo)
            {
                case GooseDo.Home:
                    float d = homeX - gX; if (Abs(d) > 1.2f || walking) { walking = Abs(d) > .25f; float v = Clamp(d * 2, -2.4f, 2.4f); gX += v * Dt; if (Abs(v) > .1f) gFace = v > 0 ? 1 : -1; }
                    gY = Math.Max(0, gY - 3 * Dt); gRest++;
                    if (gRest > 60 * 16 && !isDown) { gRest = 0; SendGoose(bodies[FirstBall].X, 2f); }
                    break;
                case GooseDo.Fly:
                    if (gBond < 0 || !bonds[gBond].Alive || blocks[bonds[gBond].A].Body != Stand) { gDo = GooseDo.Back; break; }
                    if (FlyTo(bonds[gBond].X - gFace * .35f, bonds[gBond].Y)) { gDo = GooseDo.Peck; gTime = 0; }
                    break;
                case GooseDo.Peck:
                    if (gBond < 0 || !bonds[gBond].Alive || blocks[bonds[gBond].A].Body != Stand) { gCarry = true; gDo = GooseDo.Back; Emit(Ev.Honk, gX, gY, 1, Mat.Prop); break; }
                    if (gTime > .32f)
                    {
                        gTime = 0; ref Bond b = ref bonds[gBond]; b.Hp -= Slow(ref b) < 1 ? Loosen(ref b, .045f) : .17f / MathF.Sqrt(Math.Max(.35f, b.Tough)); Blow(b.X); if (b.Hp < .05f) Grant(.3f * bear[b.A] / bearMax); stressLive = loadsChanged = true; Emit(Ev.Honk, b.X, b.Y, .25f, blocks[b.A].Mat);
                        if (b.Hp < .05f) BreakBond(gBond);
                    }
                    break;
                case GooseDo.Back:
                    if (FlyTo(homeX, 0)) { gDo = GooseDo.Home; gCarry = false; gRest = 0; }
                    break;
            }
        }
        bool walking;
        bool FlyTo(float x, float y)
        {
            float dx = x - gX, dy = y - gY, d = MathF.Sqrt(dx * dx + dy * dy); if (d < .15f) { gX = x; gY = y; return true; }
            float arc = Math.Min(2.2f, d * .5f), v = Math.Min(8.5f, 2 + d * 3), sy = dy + arc * (Abs(dx) > 1.5f ? 1 : 0), l = MathF.Sqrt(dx * dx + sy * sy) + 1e-4f;
            gX += dx / l * v * Dt; gY = Math.Max(0, gY + sy / l * v * Dt); if (Abs(dx) > .2f) gFace = dx > 0 ? 1 : -1; return false;
        }

        // ---- sweepers --------------------------------------------------------------------------------------------------------------------------------
        void SweepTick()
        {
            sweepDebt += crane.Sweepers * Dt * .8f; if (sweepDebt < 1) return; sweepDebt -= 1;
            int best = -1; float bs = -1e9f;
            for (int k = 0; k < 40; k++)
            {
                int i = (int)(NextU() % (uint)Math.Max(1, blockCount)); if (blocks[i].Body != Pile) continue;
                float s = wy[i] + (wx[i] < 0 || wx[i] > bp.Width ? .6f : 0); if (s > bs) { bs = s; best = i; }
            }
            if (best < 0) return; Dust(best); swept++; if (swept % 12 == 0) RebuildPile();
        }

        /// Takes every standing block whose centre lies in the box away at once. For tests and pictures.
        public void CutBox(float x0, float y0, float x1, float y1)
        {
            for (int i = 0; i < n0; i++) if (blocks[i].Body == Stand && wx[i] >= x0 && wx[i] <= x1 && wy[i] >= y0 && wy[i] <= y1) { Blow(wx[i]); Dust(i); }
        }
    }
}
