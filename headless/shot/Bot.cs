// A player who swings well, and two hand-made buildings that need no blueprint file.
using System;
using DBF.Sim;

namespace DBF.Headless
{
    public sealed class Bot
    {
        readonly Site s; float aim, aimY; int t; public float Skill = 1f;
        public Bot(Site s) { this.s = s; }
        public CraneInput Next()
        {
            t++;
            var inp = new CraneInput();
            var bp = s.Plan;
            if (t % 40 == 1)
            {
                float best = 1e9f; aim = bp.Width / 2; aimY = 1.5f;
                var b = s.Blocks;
                for (int i = 0; i < s.BlockCount; i++)
                {
                    if (b[i].Body != Site.Stand || b[i].Prop >= 0 || (b[i].Flags & (BlockFlags.Keep | BlockFlags.Gone)) != 0) continue;
                    if (b[i].Ly + b[i].Hy < .7f) continue;
                    float d = Math.Abs(b[i].Lx - s.TipX) + .5f * Math.Abs(b[i].Ly - 2f); if (d < best) { best = d; aim = b[i].Lx; aimY = b[i].Ly; }
                }
            }
            s.BallPose(0, out float x, out float y, out _, out _); s.BallVelocity(0, out float vx, out _);
            float L = Math.Max(1, s.ChainLength), w0 = MathF.Sqrt(9.81f / L), bx = x - s.TipX, vr = vx - s.TipVx;
            float amp = MathF.Sqrt(bx * bx + vr * vr / (w0 * w0)) / L;
            float side = s.TipX < aim ? -1 : 1, stand = Math.Clamp(aim + side * L * .35f, bp.CraneMinX + 1, bp.CraneMaxX - 1);
            float pump = amp < .08f ? (t / (int)(MathF.PI / w0 * 60) % 2 == 0 ? 1 : -1) : -Math.Clamp(bx / L * 6f, -1, 1) * (amp < 1.05f ? 1 : 0);
            float home = Math.Clamp((stand - s.TipX) * .5f, -1, 1);
            inp.Drive = Math.Clamp(pump * .8f * Skill + home * .45f, -1, 1);
            if (s.Crane.Winch) { float want = s.TipY - Math.Clamp(aimY, 1f, s.TipY - 1); inp.Hoist = Math.Clamp(-(want - L), -1, 1); }
            return inp;
        }
    }

    public static class Handmade
    {
        static void Box(Blueprint bp, Mat m, float x, float y, float w, float h, BlockFlags f = 0) => bp.Blocks.Add(new Block { Mat = m, Lx = x + w / 2, Ly = y + h / 2, Hx = w / 2, Hy = h / 2, Prop = -1, Room = -1, Flags = f, Depth = 2 });

        /// A brick house, `storeys` high: walls of panels, timber floors, a concrete roof.
        public static Blueprint Tower(int storeys, float width = 6)
        {
            var bp = new Blueprint { Id = "tower" + storeys, Width = width };
            float y = 0;
            for (int s = 0; s < storeys; s++)
            {
                for (int k = 0; k < 4; k++) for (int c = 0; c < 3; c++) Box(bp, Mat.Brick, c * (width - .5f) / 2, y + k * .65f, .5f, .65f, k == 0 && s == 0 ? BlockFlags.Anchor : 0);
                y += 2.6f;
                int n = (int)MathF.Round(width / 1.5f); for (int k = 0; k < n; k++) Box(bp, s == storeys - 1 ? Mat.Concrete : Mat.Timber, k * width / n, y, width / n, .3f, BlockFlags.Floor);
                bp.Rooms.Add(new Room { X = .5f, Y = y - 2.6f, W = width - 1, H = 2.6f, Health = 1, Lit = true });
                y += .3f;
            }
            bp.Height = y; return bp;
        }
        /// A tall chimney, two bricks wide.
        public static Blueprint Chimney(float h = 20)
        {
            var bp = new Blueprint { Id = "stack", Width = 2.4f, Height = h };
            int n = (int)(h / .8f); for (int k = 0; k < n; k++) for (int c = 0; c < 3; c++) Box(bp, Mat.Brick, c * .8f, k * .8f, .8f, .8f, k == 0 ? BlockFlags.Anchor : 0);
            return bp;
        }
    }
}
