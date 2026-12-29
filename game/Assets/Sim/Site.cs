// The building site: rigid bodies, a statics solver for what still stands, the crane, and everything the yard sells.
// Plain C#, deterministic, no allocation in Step once warmed up.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace DBF.Sim
{
    public sealed partial class Site : ISite
    {
        // fixed body slots: everything standing hangs off body 0, everything settled off body 1, then the balls
        public const int Stand = 0, Pile = 1, FirstBall = 2, MaxBalls = 4, FirstBody = FirstBall + MaxBalls;
        const float Dt = Tuning.Dt, G = Tuning.Gravity;

        readonly Blueprint bp;
        readonly int seed;
        CraneSpec crane;
        uint rng;
        int tick;

        Block[] blocks = new Block[1024]; int blockCount, n0;
        Body[] bodies = new Body[512]; int bodyCount;
        Room[] rooms = Array.Empty<Room>();
        Pipe[] pipes = Array.Empty<Pipe>();
        readonly List<SimEvent> events = new List<SimEvent>(256);

        // per block, beside the drawable part
        float[] wx = new float[1024], wy = new float[1024], wc = new float[1024], ws = new float[1024];   // world pose
        float[] restA = new float[1024];
        float[] pushX = new float[1024], pushY = new float[1024];    // momentum just put into a standing block
        float[] extX = new float[1024], extY = new float[1024];      // what leans on a standing block, kN
        int[] firstBond = new int[1024];
        int[] stamp = new int[1024]; int stampNow;
        int[] born = new int[1024];
        bool[] downF = new bool[1024];
        float[] qx = new float[1024], qy = new float[1024];          // where the statics think a block is: dents do not move it
        float totalMass, downMass, fallingMass;
        bool isDown; int downTick;
        bool keepIntact = true, mattressUsed;

        int[] tmpA = new int[1024], tmpB = new int[1024];

        public Site(Blueprint bp, CraneSpec crane, int seed)
        {
            this.bp = bp ?? new Blueprint();
            this.crane = crane ?? new CraneSpec();
            this.seed = seed;
            Reset();
        }

        public Block[] Blocks { get { return blocks; } }
        public int BlockCount { get { return blockCount; } }
        public Body[] Bodies { get { return bodies; } }
        public int BodyCount { get { return bodyCount; } }
        public Room[] Rooms { get { return rooms; } }
        public int RoomCount { get { return rooms.Length; } }
        public Pipe[] Pipes { get { return pipes; } }
        public List<SimEvent> Events { get { return events; } }
        public void ClearEvents() { events.Clear(); }
        public Blueprint Plan { get { return bp; } }
        public int Tick { get { return tick; } }
        public CraneSpec Crane { get { return crane; } set { crane = value ?? new CraneSpec(); } }
        public float TotalMass { get { return totalMass; } }
        public float DownMass { get { return downMass; } }
        public float Down { get { float d = totalMass > 0 ? Math.Min(1f, Math.Max(0f, downMass / totalMass)) : 1f; return isDown && d < Tuning.DownGoal ? Tuning.DownGoal : d; } }
        public bool IsDown { get { return isDown; } }
        public bool KeepIntact { get { return keepIntact; } }
        public float FallingMass { get { return fallingMass; } }

        // ---- small helpers -------------------------------------------------------------------------------------
        uint NextU() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return rng; }
        float Rnd() { return (NextU() >> 8) * (1f / 16777216f); }
        float Rnd(float a, float b) { return a + (b - a) * Rnd(); }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        [MethodImpl(MethodImplOptions.AggressiveInlining)] static float Abs(float v) { return v < 0 ? -v : v; }
        static bool Bad(float v) { return float.IsNaN(v) || float.IsInfinity(v); }

        void Emit(Ev k, float x, float y, float mag, Mat m = Mat.Brick, int id = -1, short prop = -1, float nx = 0, float ny = 1)
        {
            if (events.Count >= 1500) return;
            SimEvent e; e.Kind = k; e.Mat = m; e.Prop = prop; e.Id = id; e.X = x; e.Y = y; e.Mag = mag; e.Nx = nx; e.Ny = ny;
            events.Add(e);
        }

        void GrowBlocks(int need)
        {
            if (need <= blocks.Length) return;
            int n = Math.Max(need, blocks.Length * 2);
            Array.Resize(ref blocks, n); Array.Resize(ref wx, n); Array.Resize(ref wy, n); Array.Resize(ref wc, n); Array.Resize(ref ws, n);
            Array.Resize(ref restA, n); Array.Resize(ref pushX, n); Array.Resize(ref pushY, n); Array.Resize(ref extX, n); Array.Resize(ref extY, n);
            Array.Resize(ref firstBond, n); Array.Resize(ref stamp, n); Array.Resize(ref born, n); Array.Resize(ref downF, n); Array.Resize(ref qx, n); Array.Resize(ref qy, n);
            Array.Resize(ref tmpA, n); Array.Resize(ref tmpB, n);
        }

        const int MaxBlocks = 9000;
        int recycle;
        /// A fresh block slot. Once the site is full, the slots of vanished blocks are used again.
        int NewBlock()
        {
            if (blockCount < MaxBlocks) { GrowBlocks(blockCount + 1); int i = blockCount++; stamp[i] = 0; return i; }
            for (int k = 0; k < blockCount; k++)
            {
                if (++recycle >= blockCount) recycle = n0;
                if (recycle >= n0 && (blocks[recycle].Flags & BlockFlags.Gone) != 0) return recycle;
            }
            return -1;
        }

        void Reset()
        {
            rng = (uint)seed * 2654435761u ^ 0x9E3779B9u; if (rng == 0) rng = 1;
            tick = 0; stampNow = 0; Array.Clear(stamp, 0, stamp.Length);
            events.Clear();
            totalMass = downMass = fallingMass = 0; isDown = false; downTick = 0; keepIntact = true; mattressUsed = false; recycle = 0;
            n0 = bp.Blocks.Count;
            GrowBlocks(n0 * 2 + 1024);
            blockCount = n0;
            float minX = Math.Min(bp.CraneMinX, 0) - 12, maxX = Math.Max(bp.CraneMaxX, bp.Width) + 12, top = Math.Max(bp.Height, 10);
            for (int i = 0; i < n0; i++)
            {
                Block b = bp.Blocks[i];
                if (!(b.Hx > 0.01f)) b.Hx = 0.05f;
                if (!(b.Hy > 0.01f)) b.Hy = 0.05f;
                if (b.Prop >= Props.All.Length) b.Prop = -1;
                if (b.Mat != Mat.Prop && b.Prop == 0 && b.Mass <= 0) b.Prop = -1;       // default(Block) leaves Prop at 0
                if (!(b.Mass > 0)) b.Mass = b.Prop >= 0 ? Props.All[b.Prop].Mass : Tuning.Density[(int)b.Mat] * 4 * b.Hx * b.Hy;
                b.Mass = Math.Max(b.Mass, 0.002f);
                b.RestX = b.Lx; b.RestY = b.Ly; b.Stress = 0;
                if (b.Depth <= 0) b.Depth = 2f;
                if (b.Seed == 0) b.Seed = NextU();
                b.Body = Stand;
                b.Flags &= ~(BlockFlags.Gone | BlockFlags.Baked | BlockFlags.Shard | BlockFlags.Glued);
                blocks[i] = b;
                InitSide(i);
                wx[i] = qx[i] = b.Lx; wy[i] = qy[i] = b.Ly; wc[i] = MathF.Cos(b.La); ws[i] = MathF.Sin(b.La); restA[i] = b.La;
                minX = Math.Min(minX, b.Lx - 12); maxX = Math.Max(maxX, b.Lx + 12); top = Math.Max(top, b.Ly + b.Hy);
                if (Counts(i)) totalMass += b.Mass;
            }
            rooms = bp.Rooms.ToArray();
            for (int i = 0; i < rooms.Length; i++) if (!(rooms[i].Health > 0)) rooms[i].Health = 1;
            pipes = bp.Pipes.ToArray();

            bodyCount = FirstBody;
            for (int i = 0; i < bodies.Length; i++) bodies[i] = default(Body);
            for (int i = 0; i < FirstBody; i++) bodies[i].Alive = i < FirstBall;
            bodies[Stand].Asleep = bodies[Pile].Asleep = true;
            freeBodies = 0; arenaTop = 0; awakeCount = 0; contactCount = 0; oldCount = 0;

            float reach = Math.Min(top * 0.7f, 90f);
            InitGrid(minX - reach, maxX + reach, top + 6);
            InitPile();
            for (int i = 0; i < n0; i++) StaticInsert(i);
            BuildStructure();
            LoosenProps();
            InitStrengths();
            InitHardness();
            InitFracture();
            InitRooms();
            InitCrane();
            InitTools();
        }

        void InitSide(int i)
        {
            pushX[i] = pushY[i] = extX[i] = extY[i] = 0; firstBond[i] = -1; born[i] = tick; downF[i] = false; stamp[i] = 0;
        }

        /// Counts towards the job: part of the building, not furniture and not the thing to keep.
        bool Structural(int i) { return blocks[i].Prop < 0 && (blocks[i].Flags & BlockFlags.Keep) == 0; }
        bool IsKeepsake(int i) { int p = blocks[i].Prop; return p >= 0 && Props.All[p].Keepsake; }

        public void WorldPose(int block, out float x, out float y, out float a)
        {
            if (block < 0 || block >= blockCount) { x = y = a = 0; return; }
            ref Block b = ref blocks[block];
            int bi = b.Body;
            if (bi <= Pile) { x = b.Lx; y = b.Ly; a = b.La; return; }
            ref Body o = ref bodies[bi];
            float c = MathF.Cos(o.A), s = MathF.Sin(o.A);
            x = o.X + c * b.Lx - s * b.Ly; y = o.Y + s * b.Lx + c * b.Ly; a = o.A + b.La;
        }

        // ---- one tick --------------------------------------------------------------------------------------------
        public void Step(in CraneInput input)
        {
            tick++;
            CraneTick(in input);
            ToolsTick(in input);
            StructureTick();
            ListAwake();
            FindContacts();
            CrushQueued();
            Impacts();
            SplitDirty();
            if (looseCheck) DropUnanchored();
            ListAwake();
            BeforeSolve();
            Solve();
            AfterForces();
            AfterSolve();
            SplitDirty();
            RoomsTick();
            Progress();
        }

        // ---- rooms and pipes ----------------------------------------------------------------------------------------
        float[] roomMass = Array.Empty<float>(); int[] roomFirst = Array.Empty<int>(), roomBlocks = Array.Empty<int>(); int[] pipeBlock = Array.Empty<int>();
        void InitRooms()
        {
            roomMass = new float[rooms.Length]; roomFirst = new int[rooms.Length + 1];
            var list = new List<int>();
            for (int r = 0; r < rooms.Length; r++)
            {
                roomFirst[r] = list.Count;
                ref Room o = ref rooms[r];
                for (int i = 0; i < n0; i++)
                {
                    if (!Structural(i)) continue;
                    float ex = Abs(wc[i]) * blocks[i].Hx + Abs(ws[i]) * blocks[i].Hy, ey = Abs(ws[i]) * blocks[i].Hx + Abs(wc[i]) * blocks[i].Hy;
                    if (wx[i] + ex < o.X - .12f || wx[i] - ex > o.X + o.W + .12f || wy[i] + ey < o.Y - .12f || wy[i] - ey > o.Y + o.H + .12f) continue;
                    list.Add(i); roomMass[r] += 4 * blocks[i].Hx * blocks[i].Hy;
                }
            }
            roomFirst[rooms.Length] = list.Count; roomBlocks = list.ToArray();
            pipeBlock = new int[pipes.Length];
            for (int p = 0; p < pipes.Length; p++)
            {
                int best = -1; float bd = 4;
                for (int i = 0; i < n0; i++)
                {
                    if (!Structural(i)) continue;
                    float dx = Math.Max(0, Abs(wx[i] - pipes[p].X) - blocks[i].Hx), dy = Math.Max(0, Abs(wy[i] - pipes[p].Y) - blocks[i].Hy), d = dx * dx + dy * dy;
                    if (d < bd) { bd = d; best = i; }
                }
                pipeBlock[p] = best;
            }
        }
        void RoomsTick()
        {
            for (int p = 0; p < pipes.Length; p++)
                if (!pipes[p].Burst && pipeBlock[p] >= 0 && blocks[pipeBlock[p]].Body != Stand) { pipes[p].Burst = true; Emit(Ev.PipeBurst, pipes[p].X, pipes[p].Y, 1, Mat.Iron, p); }
            for (int r = tick & 7; r < rooms.Length; r += 8)
            {
                ref Room o = ref rooms[r];
                if (o.Health <= 0) continue;
                float m = 0;
                for (int k = roomFirst[r]; k < roomFirst[r + 1]; k++) { int i = roomBlocks[k]; if (blocks[i].Body == Stand) m += 4 * blocks[i].Hx * blocks[i].Hy; }
                float share = roomMass[r] > 0 ? m / roomMass[r] : 0;
                float want = share > .97f ? 1 : Clamp((share - .42f) / .5f, 0, 1);
                if (want < o.Health) o.Health = Math.Max(want, o.Health - .22f);
                if (o.Lit && o.Health < .55f) o.Lit = false;
                if (o.Health <= 0.001f) { o.Health = 0; o.Lit = false; Emit(Ev.RoomGone, o.X + o.W / 2, o.Y + o.H / 2, o.W * o.H, Mat.Plaster, r); }
            }
        }

        // ---- how far along the job is -------------------------------------------------------------------------------
        void CountDown(int i) { if (!downF[i]) { downF[i] = true; if (i >= n0 || Counts(i)) downMass += blocks[i].Mass; } }
        /// Footings and ground slabs do not count: nobody can swing at them.
        bool Counts(int i) { return Structural(i) && blocks[i].RestY + Abs(MathF.Sin(restA[i])) * blocks[i].Hx + Abs(MathF.Cos(restA[i])) * blocks[i].Hy > .6f; }

        /// Nothing left that the ball could reach: a few stumps do not hold up the job.
        bool OnlyStubs()
        {
            float low = Math.Max(1.2f, crane.TipHeight - Math.Max(crane.ChainMin, LongestChain()) - crane.BallRadius + .35f), m = 0;
            for (int i = 0; i < n0; i++) if (blocks[i].Body == Stand && Counts(i) && wy[i] + Abs(ws[i]) * blocks[i].Hx + Abs(wc[i]) * blocks[i].Hy > low) m += blocks[i].Mass;
            return m < totalMass * .035f;
        }

        void Progress()
        {
            fallingMass = 0;
            bool check = (tick & 3) == 0;
            for (int k = 0; k < awakeCount; k++)
            {
                int bi = awake[k]; ref Body o = ref bodies[bi];
                if (bi < FirstBody || !o.Alive) continue;
                float sp = o.Vx * o.Vx + o.Vy * o.Vy;
                if (sp > 1f) fallingMass += o.InvMass > 0 ? 1f / o.InvMass : 0;
                if (!check) continue;
                for (int j = o.First; j < o.First + o.Count; j++)
                {
                    int i = BodyBlocks[j]; if (downF[i]) continue;
                    float dx = wx[i] - blocks[i].RestX, dy = wy[i] - blocks[i].RestY;
                    if (dx * dx + dy * dy > .16f) CountDown(i);
                }
            }
            if (!isDown && totalMass > 0 && (Down >= Tuning.DownGoal || ((tick & 31) == 0 && Down > .6f && OnlyStubs())))
            {
                isDown = true; downTick = tick;
                Emit(Ev.Down, bp.Width * .5f, 1, downMass);
            }
            if (isDown)
            {
                if (tick == downTick + 80) for (int i = 0; i < n0; i++) if (IsKeepsake(i) && (blocks[i].Flags & BlockFlags.Gone) == 0) FoundProp(i);   // it always turns up
                CrumbleLeftovers();
            }
        }
    }
}
