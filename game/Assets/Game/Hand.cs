// The same scripted hand as headless/bot/Hand.cs and headless/tests/pace, so that the autopilot plays the way the game was balanced.
using System; using System.Collections.Generic; using System.Linq; using DBF.Rules; using DBF.Sim;

namespace DBF.Game
{

/// Somebody at the lever. The reader looks for the support that brings down most for the fewest swings and stays on it.
/// The careless one goes at whatever is there, late, and wanders off.
sealed class Hand
{
    readonly bool reader; readonly System.Random rng; int target = -1; float side = -1, until, wobX, wobY, aimX, aimY, pushK = 1; int t, thump, still, backUntil, stuck, shunned = -1; float backX;
    readonly float[] qx = new float[32], qv = new float[32]; readonly int lag; public int Picks;
    public Hand(bool reader, int seed) { this.reader = reader; rng = new System.Random(seed * 7919 + (reader ? 1 : 2)); lag = reader ? 6 : 13; }
    float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    static bool Stands(Site s, int i) => i >= 0 && s.Blocks[i].Body == Site.Stand && s.Blocks[i].Prop < 0 && (s.Blocks[i].Flags & BlockFlags.Keep) == 0;

    void Pick(Site s, float low, float high, float r)
    {
        var bp = s.Plan; var b = s.Blocks; Picks++; int n = Math.Min(s.BlockCount, bp.Blocks.Count); float now = t / 60f; target = -1;
        if (!reader)
        {
            // something that stands, not far off, no thought about what it holds up
            float best = -1; for (int k = 0; k < 60; k++) { int i = rng.Next(n); if (!Stands(s, i) || b[i].Ly + b[i].Hy < low - r * .7f || b[i].Ly - b[i].Hy > high + r) continue; float w = 1f / (3 + Math.Abs(b[i].Lx - s.TipX)) * R(.3f, 1); if (w > best) { best = w; target = i; } }
            side = R(0, 1) < .5f ? -1 : 1; if (target >= 0 && b[target].Lx < bp.Width * .3f) side = -1; else if (target >= 0 && b[target].Lx > bp.Width * .7f) side = 1; until = now + R(5, 12); wobX = R(-1f, 1f); wobY = R(-.8f, .8f); pushK = R(.55f, 1.05f); return;
        }
        float bs = 0, keepX = -100, keepTop = 0; for (int i = 0; i < n; i++) if ((b[i].Flags & BlockFlags.Keep) != 0 && s.KeepIntact) { keepX = b[i].Lx; keepTop = b[i].Ly + b[i].Hy + .3f; }
        for (int i = 0; i < n; i++)
        {
            if (!Stands(s, i) || i == shunned) continue; float y = b[i].Ly, hy = MathF.Abs(MathF.Sin(b[i].La)) * b[i].Hx + MathF.Abs(MathF.Cos(b[i].La)) * b[i].Hy, hx = MathF.Abs(MathF.Cos(b[i].La)) * b[i].Hx + MathF.Abs(MathF.Sin(b[i].La)) * b[i].Hy;
            if (y + hy < low - r * .75f || y - hy > high + r * .75f || y + hy < .65f) continue; float at = Math.Clamp(y, low, high); if (MathF.Abs(at - y) > hy + r * .6f) continue;
            float falls = s.Carries(i) + b[i].Mass; float need = s.SwingsLeft(i);
            for (int q = 0; q < 2; q++)
            {
                // a free run at it from this side
                float sd = q == 0 ? -1 : 1, run = 7; for (int j = 0; j < n; j++) { if (j == i || !Stands(s, j)) continue; if (MathF.Abs(b[j].Ly - at) > b[j].Hy + r * .8f) continue; float d = sd * (b[j].Lx - b[i].Lx) - b[j].Hx - hx; if (d > -.3f && d < run) run = Math.Max(0, d + .1f); }
                if (run < 2 * r) continue; run -= r; float speed = Math.Min(1, .3f + run / 4.5f), sc = falls / (need / (speed * speed) + .6f + .1f * MathF.Abs(b[i].Lx - s.TipX) / 2);
                if (keepX > -99 && at - r < keepTop && (keepX - b[i].Lx) * sd > 0 && MathF.Abs(keepX - b[i].Lx) < 6.5f + r) sc *= .3f;
                sc *= R(.75f, 1.25f); if (sc > bs) { bs = sc; target = i; side = sd; }
            }
        }
        until = now + 16; wobX = R(-.25f, .25f); wobY = R(-.2f, .2f); pushK = R(.85f, 1.05f);
    }

    public string Say(Site s) => target < 0 ? "no target" : $"aims at {s.Blocks[target].Mat} {s.Blocks[target].Lx:0.0},{s.Blocks[target].Ly:0.0} from {(side < 0 ? "left" : "right")} home {aimX:0.0},{aimY:0.0} swings left {s.SwingsLeft(target):0.0} carries {s.Carries(target):0.0}";
    public CraneInput Next(Site s)
    {
        t++; var bp = s.Plan; var c = s.Crane; s.BallPose(0, out float bx, out float by, out _, out float r); s.BallVelocity(0, out float vx, out _);
        float tip = s.TipX, L = Math.Max(1, s.ChainLength), w0 = MathF.Sqrt(9.81f / L); qx[t & 31] = bx - tip; qv[t & 31] = vx - s.TipVx; float lean = qx[(t - lag) & 31], rel = qv[(t - lag) & 31];
        float low = Math.Max(s.TipY - Math.Max(c.ChainMax, bp.LowSwing > 0 ? s.TipY - r - bp.LowSwing : 0), r), high = c.Winch ? s.TipY - c.ChainMin : low;
        if (!Stands(s, target) || t / 60f > until) { if (t % 12 == 0 || target < 0) Pick(s, low, high, r); }
        var inp = new CraneInput { HasTarget = true };
        if (target >= 0) { aimX = s.Blocks[target].Lx + side * (s.Blocks[target].Hx + r * .9f) + wobX; aimY = Math.Clamp(s.Blocks[target].Ly + wobY, low, high); } else { aimX = bp.Width / 2; aimY = low; }
        float reach = Math.Min(L * .85f, 7.5f), amp = MathF.Sqrt(lean * lean + rel * rel / (w0 * w0));
        float home = aimX + side * reach * .22f, push = amp < .5f ? (MathF.Sin(t / 60f * w0) > 0 ? 2.6f : -2.6f) : amp < reach * 1.05f ? -Math.Sign(lean + rel / w0 * .12f) * 3.0f : 0;
        // leaning on something: back off to the open side and start again, after the second time somewhere else
        if (MathF.Abs(vx) < .6f && (MathF.Abs(lean) > 1.0f || by > s.TipY - L + .4f)) still++; else if (still > 0) still--; if (still > (reader ? 40 : 80)) { still = 0; backUntil = t + 90; backX = bx + (bx > tip ? 1 : -1) * 3.2f; if (++stuck % 2 == 0) { shunned = target; target = -1; } }
        if (!reader && rng.Next(240) == 0) pushK = R(.3f, 1.05f);
        inp.TargetX = Math.Clamp(home + push * pushK, bp.CraneMinX, bp.CraneMaxX); inp.TargetY = aimY; if (t < backUntil) { inp.TargetX = Math.Clamp(backX, bp.CraneMinX, bp.CraneMaxX); inp.TargetY = Math.Max(high, by + 2.5f); }
        // tools, when there are any
        if (c.Dynamite > 0 && target >= 0 && s.DynamiteLeft > 0 && t % 240 == 100) { inp.PlaceDynamite = true; inp.DynX = s.Blocks[target].Lx; inp.DynY = s.Blocks[target].Ly; }
        if (c.Dynamite > 0 && t % 240 == 130) inp.LightFuse = true;
        if (c.Thumper && target >= 0 && t > thump && MathF.Abs(tip - s.Blocks[target].Lx) < 6) { thump = t + 200; inp.Thump = true; }
        if (c.Goose && target >= 0 && t % 900 == 450) { inp.SendGoose = true; inp.GooseX = s.Blocks[target].Lx; inp.GooseY = s.Blocks[target].Ly; }
        return inp;
    }
}
}
