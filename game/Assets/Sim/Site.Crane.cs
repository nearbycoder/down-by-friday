// The crane: a tip that is dragged about, a chain, and one to four very heavy things hanging from it.
using System;

namespace DBF.Sim
{
    public sealed partial class Site
    {
        float tipX, tipY, tipVx, tipAx, chainLen, linkLen = 1.6f, rhythm;
        float[] ballR = new float[MaxBalls]; int ballCount = 1;
        float[] ropeJ = new float[MaxBalls], ropeNx = new float[MaxBalls], ropeNy = new float[MaxBalls], ropeM = new float[MaxBalls], ropeC = new float[MaxBalls];
        bool slipped, slack, wasSlack, actionWas; float slipTime, reelLen; bool reeling;
        float tipSubX;

        public float TipX { get { return tipX; } }
        public float TipY { get { return tipY; } }
        public float TipVx { get { return tipVx; } }
        public int BallCount { get { return ballCount; } }
        public float ChainLength { get { return reeling ? reelLen : chainLen; } }
        public bool ChainSlack { get { return slack; } }
        public bool Slipped { get { return slipped; } }
        public float Rhythm { get { return rhythm; } }
        public void BallPose(int i, out float x, out float y, out float a, out float r)
        {
            i = i < 0 ? 0 : i >= ballCount ? ballCount - 1 : i;
            ref Body o = ref bodies[FirstBall + i]; x = o.X; y = o.Y; a = o.A; r = ballR[i];
        }
        public void BallVelocity(int i, out float vx, out float vy) { ref Body o = ref bodies[FirstBall + Math.Min(Math.Max(i, 0), MaxBalls - 1)]; vx = o.Vx; vy = o.Vy; }

        float RestLength() { return Clamp(tipY - ballR[0] - .9f, crane.ChainMin, Math.Max(crane.ChainMin, LongestChain())); }
        /// On low buildings the crane driver lets out a few more links, or the ball would sail over the walls.
        float LongestChain() { return bp.LowSwing > 0 ? Math.Max(crane.ChainMax, tipY - ballR[0] - bp.LowSwing - (crane.ExtraBalls > 0 ? crane.ExtraBalls * linkLen : 0)) : crane.ChainMax; }

        void InitCrane()
        {
            tipY = Math.Max(2.5f, crane.TipHeight);
            tipX = Math.Max(bp.CraneMinX, -4.5f); tipVx = tipAx = 0; rhythm = 0; slipped = reeling = slack = wasSlack = actionWas = false; slipTime = 0;
            ballCount = 1 + (int)Clamp(crane.ExtraBalls, 0, MaxBalls - 1);
            glueMass = 0; glueR = 0;
            for (int k = 0; k < MaxBalls; k++) ropeJ[k] = 0;
            SetBalls();
            chainLen = RestLength();
            float y = tipY - chainLen;
            for (int k = 0; k < MaxBalls; k++) { ref Body o = ref bodies[FirstBall + k]; o.X = tipX; o.Y = Math.Max(ballR[k], y); o.A = 0; o.Vx = o.Vy = o.W = 0; o.Count = 0; o.Asleep = false; o.Alive = k < ballCount; y -= linkLen; }
        }

        void SetBalls()
        {
            int want = 1 + (int)Clamp(crane.ExtraBalls, 0, MaxBalls - 1);
            for (int k = ballCount; k < want; k++) { ref Body o = ref bodies[FirstBall + k]; ref Body p = ref bodies[FirstBall + k - 1]; o.X = p.X; o.Y = Math.Max(.3f, p.Y - linkLen); o.Vx = p.Vx; o.Vy = p.Vy; o.W = 0; o.A = 0; }
            ballCount = want;
            for (int k = 0; k < MaxBalls; k++)
            {
                ref Body o = ref bodies[FirstBall + k]; o.Alive = k < ballCount;
                float s = k == 0 ? 1 : .8f;
                ballR[k] = Clamp(crane.BallRadius * s, .15f, 4) + (k == 0 ? glueR : 0);
                float m = Math.Max(.05f, crane.BallMass * s * s * s) + (k == 0 ? glueMass : 0);
                o.InvMass = o.Alive ? 1f / m : 0; o.InvInertia = slipped && k == 0 ? 1f / (.4f * m * ballR[k] * ballR[k]) : 0;
            }
            linkLen = Math.Max(1.3f, crane.BallRadius * 2.4f);
        }

        void CraneTick(in CraneInput input)
        {
            SetBalls();
            ref Body ball = ref bodies[FirstBall];
            tipY += Clamp(Math.Max(2.5f, crane.TipHeight) - tipY, -2f * Dt, 2f * Dt);
            CraneInput inp = input;
            if (Bad(inp.TargetX) || Bad(inp.TargetY)) inp.HasTarget = false;
            if (Bad(inp.Drive)) inp.Drive = 0; if (Bad(inp.Hoist)) inp.Hoist = 0;
            if (inp.Idle && crane.AutoSwing) Kev(ref inp);

            // the pull: full power at once, a hard but not instant top speed, and it brakes in time to stop where you point
            float fly = crane.Flywheel * rhythm, maxV = Math.Max(.5f, crane.TipSpeed * (1 + .7f * fly)), acc = Math.Max(1f, crane.TipAccel * (1 + .9f * fly));
            float wantV;
            if (inp.HasTarget)
            {
                float d = Clamp(inp.TargetX, bp.CraneMinX, bp.CraneMaxX) - tipX, ad = Abs(d);
                float brake = MathF.Sqrt(2 * acc * .8f * ad);
                wantV = Math.Min(maxV, Math.Min(brake, ad * 9f)) * (d < 0 ? -1 : 1);
            }
            else wantV = Clamp(inp.Drive, -1, 1) * maxV;
            // the ball pulls back: a stuck ball holds the boom
            float bx = ball.X - tipX, by = ball.Y - tipY, bl = MathF.Sqrt(bx * bx + by * by), lim = chainLen + (reeling ? 1e6f : 0);
            if (!slipped && !reeling && bl > lim + .25f && bx * wantV < 0) wantV *= Clamp(1 - (bl - lim - .25f) * 1.5f, 0, 1);
            float dv = Clamp(wantV - tipVx, -acc * Dt, acc * Dt); float old = tipVx; tipVx += dv;
            float nx = tipX + tipVx * Dt;
            if (nx < bp.CraneMinX) { nx = bp.CraneMinX; tipVx = Math.Max(0, tipVx); }
            if (nx > bp.CraneMaxX) { nx = bp.CraneMaxX; tipVx = Math.Min(0, tipVx); }
            tipSubX = tipX; tipX = nx; tipAx = (tipVx - old) / Dt;

            // chain length
            float lo = Math.Max(.8f, crane.ChainMin), hi = Math.Max(lo, Math.Min(LongestChain(), tipY - ballR[0] * .9f)), wantL = RestLength();
            if (crane.Winch)
            {
                if (Abs(inp.Hoist) > .02f) { wantL = chainLen - inp.Hoist * crane.WinchSpeed * .25f; winchHold = wantL; }
                else if (inp.HasTarget && !float.IsInfinity(inp.TargetY)) { wantL = tipY - inp.TargetY; winchHold = 0; }
                else if (winchHold > 0) wantL = winchHold;
            }
            wantL = Clamp(wantL, lo, hi); if (winchHold > 0) winchHold = Clamp(winchHold, lo, hi);
            chainLen += Clamp((wantL - chainLen) * 6 * Dt, -crane.WinchSpeed * Dt, crane.WinchSpeed * Dt);

            // rhythm: is the crane feeding the swing or fighting it
            float th = MathF.Atan2(bx, -by), spin = ((ball.Vx - tipVx) * -by + ball.Vy * bx) / Math.Max(.5f, bl * bl);
            float feed = -tipAx * spin; float swing = Abs(spin) * MathF.Sqrt(Math.Max(1, chainLen / G));
            if (Abs(tipAx) > 1.5f && swing > .08f) rhythm += Dt * (feed > 0 ? 1.1f : -1.5f); else rhythm -= Dt * (swing > .25f ? .05f : .35f);
            rhythm = Clamp(rhythm, 0, 1);
            if (fly > .01f && !slipped && Abs(th) < 1.3f) { float g = 1.1f * fly * Dt / Math.Max(.2f, MathF.Sqrt(ball.Vx * ball.Vx + ball.Vy * ball.Vy)); if (g < .2f) { ball.Vx += ball.Vx * g; ball.Vy += ball.Vy * g; } }

            // letting go
            if (crane.CanSlip)
            {
                if (inp.Action && !actionWas && !slipped && !reeling) { slipped = true; slipTime = 0; ball.W = Clamp(-ball.Vx / ballR[0] * .4f, -6, 6); Emit(Ev.Slip, ball.X, ball.Y, MathF.Sqrt(ball.Vx * ball.Vx + ball.Vy * ball.Vy)); }
                if (slipped)
                {
                    slipTime += Dt;
                    if ((slipTime > .3f && !inp.Action) || slipTime > 4.5f || bl > 34) { slipped = false; reeling = true; reelLen = bl; }
                }
            }
            else if (slipped) { slipped = false; reeling = true; reelLen = bl; }
            actionWas = inp.Action;
            if (reeling)
            {
                reelLen = Math.Min(reelLen, bl + .3f); reelLen -= (6.5f + 2.2f * (reelLen - chainLen)) * Dt;
                if (reelLen <= chainLen) { reeling = false; Emit(Ev.Catch, ball.X, ball.Y, 1); }
            }
            Unjam(ref ball, bx, by, bl);
            if (Bad(ball.X) || Bad(ball.Y)) { ball.X = tipX; ball.Y = Math.Max(ballR[0], tipY - chainLen); ball.Vx = ball.Vy = ball.W = 0; }
        }
        float winchHold;

        // A ball that lies on a roof with a slack chain, or is hooked behind a wall, is heaved free: first towards the crane, then the other way,
        // and if nothing helps the driver takes it off and hangs it up again.
        float jam, heave; int heaves;
        void Unjam(ref Body ball, float bx, float by, float bl)
        {
            float v = Abs(ball.Vx) + Abs(ball.Vy); bool hangs = Abs(bx) < .5f && bl > chainLen - .3f;
            if (slipped || reeling || hangs || v > .5f && heave <= 0) { jam = Math.Max(0, jam - 2 * Dt); if (hangs || jam <= 0) heaves = 0; }
            else jam += Dt;
            if (jam > 2f && heave <= 0) { heave = .8f; jam = .6f; heaves++; }
            if (heave <= 0) return; heave -= Dt;
            if (heaves > 3) { heave = 0; heaves = 0; jam = 0; ball.X = tipX; ball.Y = Math.Max(ballR[0], tipY - Math.Min(chainLen, RestLength())); ball.Vx = tipVx; ball.Vy = ball.W = 0; Emit(Ev.Catch, ball.X, ball.Y, 1); return; }
            float dir = (bx > 0 ? -1 : 1) * (heaves == 2 ? -1 : 1); ball.Vx += Clamp(dir * 4.5f - ball.Vx, -22 * Dt, 22 * Dt); if (by < -1.2f) ball.Vy += Clamp(4f - ball.Vy, 0, (G + 16) * Dt);
        }

        /// The apprentice: keeps the swing going and edges towards whatever still stands.
        void Kev(ref CraneInput inp)
        {
            float skill = Clamp(crane.AutoSkill, .05f, 1);
            ref Body ball = ref bodies[FirstBall];
            if ((tick % 30) == 1 || kevAim < -9e8f)
            {
                float best = 1e9f; kevAim = bp.Width * .5f; kevY = 1.5f;
                float reach = tipY - Math.Min(crane.ChainMax, tipY - ballR[0]) - ballR[0];
                for (int i = 0; i < n0; i++)
                {
                    if (blocks[i].Body != Stand || !Structural(i)) continue;
                    float top = wy[i] + blocks[i].Hy; if (top < reach - .2f) continue;
                    float d = Abs(wx[i] - tipX) + .6f * Abs(wy[i] - 2f) + (wy[i] < .5f ? 3 : 0); if (d < best) { best = d; kevAim = wx[i]; kevY = wy[i]; }
                }
            }
            float L = Math.Max(1, chainLen), w0 = MathF.Sqrt(G / L);
            float bx = ball.X - tipX, by = tipY - ball.Y, vrel = (ball.Vx - tipVx);
            // pull against the ball as it passes: tip speed opposite to the lean, a little late when he is not very good
            float amp = Clamp(MathF.Sqrt(bx * bx + vrel * vrel / (w0 * w0)) / L, 0, 1.4f), goal = .45f + .5f * skill;
            float side = tipX < kevAim ? -1 : 1, stand = Clamp(kevAim + side * L * .42f, bp.CraneMinX + 1, bp.CraneMaxX - 1);
            float lean = bx / L; float phase = lean - (1 - skill) * .25f * vrel / (w0 * L);
            float pump = amp < .06f ? (stand > tipX ? 1 : -1) * ((tick / (int)Math.Max(20, MathF.PI / w0 * 60)) % 2 == 0 ? 1f : -1f) : -Clamp(phase * 5f, -1, 1) * (amp < goal ? 1 : .15f);
            float home = Clamp((stand - tipX) * .5f, -1, 1);
            inp.HasTarget = false; inp.Drive = Clamp(pump * (.25f + .55f * skill) + home * (.35f + .15f * (1 - skill)), -1, 1);
            if (crane.Winch) { float want = tipY - Clamp(kevY, ballR[0], tipY - 1), d = want - chainLen; inp.Hoist = Clamp(-d, -.6f, .6f); }
            if (crane.CanSlip) inp.Action = false;
        }
        float kevAim = -1e9f, kevY;

        // ---- ropes, inside the solver ---------------------------------------------------------------------------------------------------------
        bool RopeOn(int k) { return k < ballCount && !(k == 0 && slipped); }
        void RopePrep() { for (int k = 0; k < ballCount; k++) { ropeJ[k] *= .9f; if (!RopeOn(k)) ropeJ[k] = 0; } }
        void RopeForces(float h, float at)
        {
            ropeAt = at;
            for (int k = 0; k < ballCount; k++)
            {
                if (!RopeOn(k)) continue;
                ref Body b = ref bodies[FirstBall + k];
                float ax, ay; if (k == 0) { ax = tipSubX + (tipX - tipSubX) * at; ay = tipY; } else { ref Body a = ref bodies[FirstBall + k - 1]; ax = a.X + mdx[FirstBall + k - 1]; ay = a.Y + mdy[FirstBall + k - 1]; }
                float dx = b.X + mdx[FirstBall + k] - ax, dy = b.Y + mdy[FirstBall + k] - ay, l = MathF.Sqrt(dx * dx + dy * dy); if (l < .01f) { dx = 0; dy = -1; l = 1; }
                ropeNx[k] = dx / l; ropeNy[k] = dy / l;
                float len = k > 0 ? linkLen : reeling ? reelLen : chainLen;
                ropeC[k] = l - len;
                float im = b.InvMass + (k > 0 ? bodies[FirstBall + k - 1].InvMass : 0); ropeM[k] = im > 0 ? 1f / im : 0;
                if (k == 0 && crane.Chain == ChainKind.Bungee && !reeling)
                {
                    float give = l - len * .8f; if (give > 0)
                    {
                        float m = 1f / b.InvMass, vn = (b.Vx - tipVx) * ropeNx[0] + b.Vy * ropeNy[0];
                        float f = m * (26f * give + 1.1f * vn); if (f > 0) { b.Vx -= ropeNx[0] * f * b.InvMass * h; b.Vy -= ropeNy[0] * f * b.InvMass * h; }
                    }
                    ropeC[0] = l - len * 1.6f;
                }
            }
        }
        float ropeAt;
        void RopeWarm()
        {
            for (int k = 0; k < ballCount; k++) if (RopeOn(k)) RopeApply(k, ropeJ[k]);
        }
        void RopeApply(int k, float j)
        {
            ref Body b = ref bodies[FirstBall + k]; b.Vx += ropeNx[k] * j * b.InvMass; b.Vy += ropeNy[k] * j * b.InvMass;
            if (k > 0) { ref Body a = ref bodies[FirstBall + k - 1]; a.Vx -= ropeNx[k] * j * a.InvMass; a.Vy -= ropeNy[k] * j * a.InvMass; }
        }
        void RopeSolve(float h, bool bias)
        {
            for (int it = 0; it < (ballCount > 1 ? 4 : 1); it++)
                for (int k = 0; k < ballCount; k++)
                {
                    if (!RopeOn(k)) continue;
                    ref Body b = ref bodies[FirstBall + k];
                    float vx = b.Vx, vy = b.Vy; if (k == 0) vx -= tipVx; else { ref Body a = ref bodies[FirstBall + k - 1]; vx -= a.Vx; vy -= a.Vy; }
                    float vn = vx * ropeNx[k] + vy * ropeNy[k], c = ropeC[k], push;
                    bool bar = k == 0 && crane.Chain == ChainKind.Bar && !reeling;
                    if (bar) push = bias ? Clamp(c * .25f / h, -12, 12) : 0;
                    else push = c < 0 ? c / h : bias ? Math.Min(c * .2f / h, 10) : 0;
                    if (!bias && c < 0 && !bar) push = c / h;
                    float j = -ropeM[k] * (vn + push), nj = ropeJ[k] + j; if (!bar && nj > 0) nj = 0; float most = ChainG * G * h / Math.Max(b.InvMass, 1e-4f) * (k == 0 ? ballCount : 1); if (nj < -most) nj = -most; else if (nj > most) nj = most; j = nj - ropeJ[k]; ropeJ[k] = nj;
                    RopeApply(k, j);
                }
        }
        const float ChainG = 8f;                 // the most the chain can pull, in ball weights. A caught ball is not fired out like a pip
        void RopeDone()
        {
            // a caught ball drags on the boom
            if (RopeOn(0)) { float a = -ropeJ[0] * SubSteps / Dt * bodies[FirstBall].InvMass; if (a > 3.5f * G) tipVx += Clamp((a - 3.5f * G) * ropeNx[0] * .12f * Dt, -1, 1); }
            for (int k = 0; k < ballCount; k++)
            {
                ref Body b = ref bodies[FirstBall + k];
                float ax = k == 0 ? tipX : bodies[FirstBall + k - 1].X, ay = k == 0 ? tipY : bodies[FirstBall + k - 1].Y;
                float dx = b.X - ax, dy = b.Y - ay, l = MathF.Sqrt(dx * dx + dy * dy);
                if (k == 0)
                {
                    float len = reeling ? reelLen : chainLen; bool was = slack;
                    slack = slipped || (crane.Chain == ChainKind.Chain && l < len - .08f);
                    if (was && !slack && !slipped && -ropeJ[0] * SubSteps * b.InvMass > .9f) Emit(Ev.ChainTaut, b.X, b.Y, Math.Min(1, -ropeJ[0] * SubSteps * b.InvMass * .25f));
                }
                if (RopeOn(k))
                {
                    float want = MathF.Atan2(dx, -dy), d = want - b.A; while (d > MathF.PI) d -= 2 * MathF.PI; while (d < -MathF.PI) d += 2 * MathF.PI;
                    if (l > .3f) b.A += d * (slack && k == 0 ? .08f : .5f); b.W = 0;
                    if (b.A > 60 || b.A < -60) b.A = 0;
                }
                // hard stop for a runaway
                float maxL = k > 0 ? linkLen * 1.5f : slipped || reeling ? 60 : chainLen * (crane.Chain == ChainKind.Bungee ? 1.8f : 1.25f) + 1;
                if (l > maxL) { b.X = ax + dx / l * maxL; b.Y = Math.Max(ballR[k], ay + dy / l * maxL); float vn = (b.Vx * dx + b.Vy * dy) / l; if (vn > 0) { b.Vx -= vn * dx / l; b.Vy -= vn * dy / l; } }
                if (b.Y < ballR[k] * .6f) b.Y = ballR[k] * .6f;
            }
        }
    }
}
