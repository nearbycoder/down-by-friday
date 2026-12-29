using System;
using System.Collections.Generic;
namespace DBF.Sim
{
    public sealed partial class Site
    {
        float glueMass, glueR;
        int dynUsed; readonly List<DynStick> sticks = new List<DynStick>();
        public int DynamiteLeft { get { return Math.Max(0, crane.Dynamite - dynUsed); } }
        public IReadOnlyList<DynStick> Sticks { get { return sticks; } }
        public void GoosePose(out bool present, out float x, out float y, out bool carrying, out float facing) { present = crane.Goose; x = -6; y = 0; carrying = false; facing = 1; }
        void InitTools() { dynUsed = 0; sticks.Clear(); }
        void ToolsTick(in CraneInput input) { }
        float BallPower(int k, Mat m) { return crane.Spikes ? 1.25f : 1; }
        void BallTouch(ref Contact c, float vx, float vy, float px, float py) { }
        void BallSpecial(int k, int i, float px, float py, float app, float power) { }
    }
}
namespace DBF.Sim
{
    public sealed partial class Site
    {
        /// Takes every standing block whose centre lies in the box away at once. For tests and pictures.
        public void CutBox(float x0, float y0, float x1, float y1)
        {
            for (int i = 0; i < n0; i++) if (blocks[i].Body == Stand && wx[i] >= x0 && wx[i] <= x1 && wy[i] >= y0 && wy[i] <= y1) Dust(i);
        }
    }
}
