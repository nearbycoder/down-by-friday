// How hard the building is to knock down. The unit is one good swing with the crane a player arrives with (Blueprint.Swing, in kJ).
// Glass, plaster, tiles, thin boards and furniture have no hardness: the ball goes through them as if they were weather.
// Everything that carries takes a number of swings: more the more it carries, more the thicker it is. Damage adds up, a lazy swing
// only bruises, every good one takes a chip out, and what falls keeps breaking by its own rules (BreakCost).
using System;

namespace DBF.Sim
{
    public sealed partial class Site
    {
        float[] hits = new float[1024];          // good swings to get through a standing block. 0 = weak
        float[] bear = new float[1024];          // kN it carries in the untouched building
        float swing = 45, bearMax = 1;
        const float Bruise = .12f;               // a hit under this share of a good swing only bruises
        static readonly float[] MatHits = { 1f, 0f, .62f, 1.2f, 1.25f, 0f, 0f, 1.1f, 0f, 1.15f, 1.05f };

        /// kJ of a good swing on this site.
        public float GoodSwing { get { return swing; } }
        /// Good swings until this standing block goes. Under 0.05 for everything that breaks at a touch.
        public float SwingsLeft(int i) { return i < 0 || i >= n0 || blocks[i].Body != Stand ? 0 : Math.Max(.03f, hits[i] * (1 - blocks[i].Damage)); }
        /// Tonnes that rest on this block right now, going by the last look at the loads.
        public float Carries(int i)
        {
            if (i < 0 || i >= n0 || blocks[i].Body != Stand) return 0; float c = 0;
            for (int e = firstBond[i]; e >= 0; e = NextBond(e, i))
            {
                ref Bond b = ref bonds[e]; if (!b.Alive || !b.InK || Abs(b.Ny) < .7f) continue; bool above = b.A == i ? b.Ny > 0 : b.Ny < 0; if (!above) continue;
                Load(ref b, out float N, out _, out _); if (N > 0) c += N;
            }
            return c / G;
        }

        // ---- bites: one lost support brings down its part of the building, then what is left finds a new balance and stands, wounded.
        // How big the bite may be depends on what the support carried. Afterwards every joint that only just held is trusted again,
        // but only just: it glows, and the next good swing near it counts double.
        float allow; int fellAt = -9999; bool proofDue; public static float Hold = 1000f, Trust = .8f, DebrisBite = .1f, Nudge = .01f, DebrisMax = 1, Grade = 1.5f, Low = .2f, Charge = 1f;
        void Grant(float share) { float g = totalMass * bp.Bite * (Low + Grade * MathF.Sqrt(Clamp(share, 0, 1))); if (g > allow) allow = g; proofDue = true; fellAt = Math.Max(fellAt, tick - 30); }
        void Fell(float m) { allow -= m; fellAt = tick; proofDue = true; }
        /// A joint is about to give under its load. Every one that does uses up some of the bite: the weight it carried has to go somewhere.
        /// When the bite is spent, or this joint is the last that keeps a much bigger part up, it catches instead: it holds, only just.
        int looks;
        bool Spare(int e)
        {
            if (isDown) return false; ref Bond b = ref bonds[e]; float N = 0, V = 0, M = 0; if (b.InK) Load(ref b, out N, out V, out M);
            bool keep = allow <= 0; if (!keep && looks-- > 0) keep = Math.Min(Hangs(b.A, e), b.B >= 0 ? Hangs(b.B, e) : 1e9f) is float m && m < 1e8f && m > allow * 1.5f + totalMass * .02f;
            if (!keep) { allow -= Charge * Math.Max(Abs(N), Abs(V)) / G; if (allow <= 0) loadsChanged = stressLive = true; fellAt = tick; proofDue = true; return false; }
            float k = Math.Max(1.05f, b.R / Trust); b.St *= k; b.Sc *= k; b.Ss *= k; b.R = Trust; b.Over = 0; loadsChanged = true; return true;
        }
        /// Tonnes that come loose with block i when joint e goes. Huge when i still has a way to the ground.
        float Hangs(int i, int e)
        {
            int st = ++stampNow, n = 0; float m = 0; tmpB[n++] = i; stamp[i] = st;
            for (int q = 0; q < n; q++)
            {
                int a = tmpB[q]; m += blocks[a].Mass;
                for (int f = firstBond[a]; f >= 0; f = NextBond(f, a)) { if (f == e || !bonds[f].Alive) continue; int j = bonds[f].A == a ? bonds[f].B : bonds[f].A; if (j < 0) return 1e9f; if (stamp[j] == st || blocks[j].Body != Stand) continue; stamp[j] = st; tmpB[n++] = j; }
            }
            return m;
        }
        float Held() { return isDown || allow > 0 ? 1f : 1f / Hold; }
        void Proof()
        {
            if (!proofDue || isDown || factoring || structChanged || tick - fellAt < 110) return; proofDue = false; allow = 0;
            for (int e = 0; e < bondCount; e++)
            {
                ref Bond b = ref bonds[e]; if (!b.Alive || !b.InK) continue; Load(ref b, out float N, out float V, out float M); float r = Ratio(ref b, N, V, M); if (r <= Trust) continue;
                float k = r / Trust; b.St *= k; b.Sc *= k; b.Ss *= k; if (N > 0) b.St = Math.Max(b.St, (Abs(M) / Trust - .46f * N * b.L) * 6 / (b.L * b.L) / Math.Max(b.Hp, .05f)); b.Over = 0; loadsChanged = stressLive = true;
            }
        }

        bool Firm(int i) { return i >= 0 && i < n0 && blocks[i].Body == Stand && hits[i] > 0; }

        void InitHardness()
        {
            if (hits.Length < n0) { hits = new float[n0]; bear = new float[n0]; }
            swing = bp.Swing > 0 ? bp.Swing : 45; bearMax = 1; allow = 0; fellAt = -9999; proofDue = false;
            for (int i = 0; i < n0; i++)
            {
                float up = 0, dn = 0;
                for (int e = firstBond[i]; e >= 0; e = NextBond(e, i))
                {
                    ref Bond b = ref bonds[e]; if (!b.Alive || Abs(b.Ny) < .7f) continue; bool above = b.A == i ? b.Ny > 0 : b.Ny < 0;
                    Load(ref b, out float N, out _, out _); if (N > 0) { if (above) up += N; else dn += N; }
                }
                bear[i] = Math.Max(up, dn); if (Structural(i)) bearMax = Math.Max(bearMax, bear[i]);
            }
            for (int i = 0; i < n0; i++)
            {
                hits[i] = 0; ref Block b = ref blocks[i]; if (!Structural(i)) continue;
                float m = MatHits[(int)b.Mat], w = 2 * Math.Min(b.Hx, b.Hy), l = 2 * Math.Max(b.Hx, b.Hy); if (m <= 0) continue;
                bool main = bear[i] > bearMax * .1f; if (b.Mat == Mat.Timber && !main && (w < .13f || b.Depth < .16f)) continue;
                if (!main && (w < .075f || b.Depth < .12f)) continue;                                      // railings, aerials, letters
                float q = bear[i] / bearMax, k = .14f + .86f * MathF.Sqrt(q), thick = Clamp(MathF.Pow(w * l / .33f, .35f), .5f, 1.5f);
                bool flat = b.Hx > b.Hy * 1.6f && q < .5f; if (flat) k *= .55f;                    // floors and beams give way before walls do
                for (int g = 0; g < bp.Grades.Count; g++) { Grade o = bp.Grades[g]; if (wx[i] >= o.X0 && wx[i] <= o.X1 && wy[i] >= o.Y0 && wy[i] <= o.Y1) k *= o.K; }
                hits[i] = bp.Hits * m * k * thick;
            }
        }

        /// A blow of `units` good swings lands on a standing, carrying block. True when it goes through; `used` is what that took.
        bool Wear(int i, float units, out float used)
        {
            ref Block b = ref blocks[i]; float h = Math.Max(hits[i], .02f), left = h * Math.Max(0, 1 - b.Damage), e = (units - Bruise) / (1 - Bruise); used = 0;
            if (e <= 0) { b.Damage = Math.Min(.97f, b.Damage + .1f * units / h * .1f); return false; }
            if (e >= left) { used = Math.Min(units, left * (1 - Bruise) + Bruise); return true; }
            float was = b.Damage; b.Damage = Math.Min(.985f, was + e / h); used = units;
            int s0 = (int)(was * 3.2f), s1 = (int)(b.Damage * 3.2f); if (s1 > s0 && h > .8f) Emit(Ev.Creak, wx[i], wy[i], .3f + .22f * s1, b.Mat, i);
            return false;
        }

        /// What a joint of the standing building takes, kJ. The weaker of its two sides decides.
        float JointNeed(ref Bond b)
        {
            float soft = 6.5f * b.Tough * (.12f + b.L); if (blocks[b.A].Body != Stand) return soft;
            float h = b.A < n0 ? hits[b.A] : 0; if (b.B >= 0) h = Math.Min(h, b.B < n0 ? hits[b.B] : 0);
            return h > 0 ? Math.Max(soft, swing * h * 1.25f) : soft;
        }
        /// Good swings a carrying joint takes; 0 = nothing carries there.
        float JointHits(ref Bond b) { if (blocks[b.A].Body != Stand) return 0; float h = b.A < n0 ? hits[b.A] : 0; if (b.B >= 0) h = Math.Min(h, b.B < n0 ? hits[b.B] : 0); return h; }
        /// Under 1 where the building carries: there every tool pays in good swings, like the ball.
        float Slow(ref Bond b) { return 1f / Math.Max(1f, JointHits(ref b) * 2); }
        /// What `units` of this crane's good swings take off a carrying joint.
        float Loosen(ref Bond b, float units) { return units * Might() / Math.Max(.4f, JointHits(ref b) * 1.25f); }
        /// How good a full swing with today's ball, chain and engine is on this site. Tools grow with the crane, not past it.
        float Might() { ref Body o = ref bodies[FirstBall]; float m = o.InvMass > 0 ? 1f / o.InvMass : 1; return Clamp(m * G * Math.Max(3, chainLen) * .8f * crane.DamageScale / swing, .15f, 4f); }

        /// The shock runs on from the point of contact into the pieces round it. `through`: the struck block is gone, so its joints may go too.
        void Shock(int i, float px, float py, float units, float radius, float share)
        {
            if (units <= .02f) return; int st = ++stampNow, n = 0; tmpA[n++] = i; stamp[i] = st;
            for (int q = 0; q < n && q < 60; q++)
            {
                int a = tmpA[q];
                for (int e = firstBond[a]; e >= 0; e = NextBond(e, a))
                {
                    ref Bond b = ref bonds[e]; if (!b.Alive) continue; int j = b.A == a ? b.B : b.A;
                    float d = MathF.Sqrt((b.X - px) * (b.X - px) + (b.Y - py) * (b.Y - py)); if (d > radius) continue;
                    float f = 1 - d / radius; f *= f; float need = JointNeed(ref b), loss = f * share * Rnd(.7f, 1.3f) * units * swing / Math.Max(need, .05f);
                    bool firm = need > swing * .6f; b.Hp = firm ? Math.Max(Math.Min(b.Hp, .34f), b.Hp - loss) : b.Hp - loss; stressLive = loadsChanged = true;
                    if (b.Hp <= .02f) BreakBond(e);
                    if (j < 0 || j >= n0 || stamp[j] == st || n >= tmpA.Length) continue; stamp[j] = st; tmpA[n++] = j;
                    if (hits[j] > 0) blocks[j].Damage = Math.Min(.94f, blocks[j].Damage + f * share * .8f * units / Math.Max(hits[j], .3f)); else blocks[j].Damage = Math.Min(.9f, blocks[j].Damage + f * .5f);
                }
            }
        }

        /// A bite out of the face that was struck: the block really gets thinner there, and the bits fly back at the ball.
        void Chip(int i, float px, float py, float nx, float ny, float units)
        {
            if (i >= n0 || units < .2f) return; ref Block b = ref blocks[i]; if (b.Mat == Mat.Steel || b.Mat == Mat.Iron) return;
            float lx = wc[i] * nx + ws[i] * ny, ly = -ws[i] * nx + wc[i] * ny; bool side = Abs(lx) > Abs(ly); float half = side ? b.Hx : b.Hy, full = side ? bp.Blocks[i].Hx : bp.Blocks[i].Hy;
            float cut = Math.Min(.05f, .02f + .02f * units) * Rnd(.7f, 1.3f); if (half - cut * .5f < full * .66f || full < .09f) cut = 0;
            float m = cut > 0 ? b.Mass * cut * .5f / half : 0; int n = units > .8f ? 3 : 2; if (liveAwake > AwakeCap - 120) n = 1;
            if (cut > 0)
            {
                float s = (side ? lx : ly) > 0 ? 1 : -1, ox = side ? -s * cut * .5f : 0, oy = side ? 0 : -s * cut * .5f, dx = wc[i] * ox - ws[i] * oy, dy = ws[i] * ox + wc[i] * oy;
                if (side) b.Hx -= cut * .5f; else b.Hy -= cut * .5f; b.Lx += dx; b.Ly += dy; wx[i] += dx; wy[i] += dy; b.RestX += dx; b.RestY += dy; b.Mass -= m; if (Counts(i)) downMass += m;
            }
            Block src = b;
            for (int k = 0; k < n; k++)
            {
                int j = NewBlock(); if (j < 0) break; InitSide(j); downF[j] = true; ref Block q = ref blocks[j]; q = src; q.Flags = (src.Flags & BlockFlags.Wet) | BlockFlags.Shard; q.Prop = -1; q.Stress = 0; q.Damage = 1; q.Seed = NextU();
                float r = Rnd(.045f, .085f) * (1 + .25f * Math.Min(units, 2)); q.Hx = r; q.Hy = r * Rnd(.55f, 1f); q.Depth = Math.Min(src.Depth, Rnd(.12f, .5f)); q.Mass = Math.Max(.003f, m > 0 ? m / n : .004f); restA[j] = restA[i];
                float ty = Rnd(-.35f, .35f), x = px + nx * (r + .03f) - ny * ty, y = py + ny * (r + .03f) + nx * ty; q.RestX = src.RestX + (x - wx[i]); q.RestY = src.RestY + (y - wy[i]);
                wx[j] = x; wy[j] = y; float a = Rnd(-1.5f, 1.5f); wc[j] = MathF.Cos(a); ws[j] = MathF.Sin(a); tmpC[0] = j; float v = Rnd(.8f, 2.6f) * Math.Min(1.4f, .6f + .4f * units);
                NewBody(tmpC, 0, 1, nx * v + Rnd(-.6f, .6f), ny * v + Rnd(-.2f, 1.8f), Rnd(-9f, 9f), x, y);
            }
        }
    }
}
