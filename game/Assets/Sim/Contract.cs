// The contract between the simulation (plain C#, no Unity types) and everything that draws, scores or tests it.
// Units: metres, tonnes, seconds, radians. X right, Y up, ground at Y = 0. Depth (Z) exists only in the renderer.
using System;
using System.Collections.Generic;

namespace DBF.Sim
{
    /// What a piece is made of. Decides density, strength, how it breaks, its sound, its texture and its price.
    public enum Mat : byte { Brick, Plaster, Timber, Concrete, Steel, Glass, Tile, Stone, Prop, Iron, Marble, Count }

    [Flags]
    public enum BlockFlags : ushort
    {
        None = 0,
        Shard = 1,      // a fragment: draw it with torn edges
        Keep = 2,       // the marked thing that pays a bonus if it survives
        Lit = 4,        // glows: a lamp, a lit window
        Anchor = 8,     // founded in the ground
        Wet = 16,
        Hot = 32,       // burning
        Loose = 64,     // free from the start (furniture standing on a floor)
        Floor = 128,    // a slab or joist (drawn with a floor finish on top)
        Baked = 256,    // settled for good: part of the pile, no longer simulated
        Gone = 512,     // removed (swept, crushed, turned to dust)
        Glued = 1024,   // stuck to the magnet ball
    }

    /// One convex box. The renderer draws one instance per live block.
    public struct Block
    {
        public Mat Mat;
        public BlockFlags Flags;
        public byte Skin;            // texture variant, see Skins
        public short Prop;           // index into Props.Names, or -1
        public float Hx, Hy;         // half size
        public float Depth;          // half depth, renderer only
        public float RestX, RestY;   // where it stood in the drawing: keeps textures continuous across cracks
        public float Lx, Ly, La;     // pose inside its body
        public int Body;             // owning body, -1 when Gone
        public float Mass;
        public float Stress;         // 0 calm .. 1 about to fail. Drives creaks, dust trickles and the spotter's view
        public float Damage;         // 0..1 cracks
        public int Room;             // index into Site.Rooms or -1
        public uint Seed;
    }

    public struct Body
    {
        public float X, Y, A;        // centre of mass pose
        public float Vx, Vy, W;
        public float InvMass, InvInertia; // 0 when standing (anchored to the ground)
        public int First, Count;     // slice into Site.BodyBlocks
        public bool Alive, Asleep;
        public float Still;          // seconds of stillness
    }

    /// A room's back wall. No collision. It falls to dust when the frame round it goes.
    public struct Room
    {
        public float X, Y, W, H;     // lower left corner and size
        public byte Skin;            // wallpaper, see Skins
        public bool Lit;             // the lamp is on
        public float LampX, LampY;
        public float Health;         // 1 whole .. 0 gone
    }

    public enum Ev : byte
    {
        Hit,         // the ball struck a block. Mag = impulse
        Break,       // a block shattered. Mag = mass
        Release,     // a piece of building came away. Mag = mass
        Creak,       // a bond is overloaded. Mag = 0..1
        Thud,        // something heavy landed. Mag = impulse
        Glass, PropBroken, PropFound, KeepLost,
        Boom,        // dynamite. Mag = radius
        Thump,       // the thumper. Mag = radius
        Spark,       // steel on steel
        ChainTaut, Slip, Catch,
        PipeBurst,   // a water main opened at X,Y
        RoomGone,    // Id = room
        Down,        // the building counts as down
        Honk,        // the goose did something
        Fuse, Bell, Count
    }

    public struct SimEvent
    {
        public Ev Kind; public Mat Mat; public short Prop; public int Id;
        public float X, Y, Mag, Nx, Ny;
    }

    public enum BallKind : byte { Iron, Piano, Bell, Furnace, Magnet, Count }
    public enum ChainKind : byte { Chain, Bungee, Bar, Count }

    /// Everything the upgrades change about the machine. Rules.Crane(state) builds it; Site reads it every step, so changes are live.
    public sealed class CraneSpec
    {
        public float BallRadius = 0.55f;
        public float BallMass = 1.2f;         // tonnes
        public BallKind Ball = BallKind.Iron;
        public ChainKind Chain = ChainKind.Chain;
        public bool Spikes;                   // bites: cracks run further from the point of contact
        public int ExtraBalls;                // each hangs under the last on its own chain
        public bool ChainCuts;                // the chain saws through what it is dragged across
        public float ChainMin = 2.0f, ChainMax = 5.0f;
        public bool Winch;                    // Hoist input works
        public float WinchSpeed = 2.0f;
        public bool CanSlip;                  // Action lets go of the ball; press again (or wait) to reel it in
        public float TipSpeed = 5.0f, TipAccel = 9.0f;
        public float TipHeight = 8.0f;        // boom tip above the ground
        public float Flywheel;                // 0..1: extra pull when you turn round in time with the swing
        public bool Thumper;                  // Tool 2
        public int Dynamite;                  // sticks per shift
        public bool Goose;
        public bool AutoSwing;                // Kev swings when nobody touches the controls
        public float AutoSkill = 0.4f;        // 0..1
        public float DamageScale = 1f;        // from melted parts only
        public float CrackSpread = 0f;        // 0..1 bell and spikes
        public bool Spotter;                  // stress glow
        public bool Mattress;                 // first fall onto the kept thing is caught
        public int Sweepers;                  // people who clear settled rubble during the shift
    }

    /// One frame of player intent. Mouse, touch, keys, pad, Kev and the bots all produce this.
    public struct CraneInput
    {
        public bool HasTarget; public float TargetX, TargetY;  // absolute: where the pointer is in the world
        public float Drive;        // -1..1 relative drive (keys, stick) used when HasTarget is false
        public float Hoist;        // -1 down .. 1 up (keys, stick)
        public bool Action;        // held: slip / let go
        public bool Thump;         // pressed this step
        public bool PlaceDynamite; public float DynX, DynY;    // tap on the building
        public bool LightFuse;
        public bool SendGoose; public float GooseX, GooseY;
        public bool Idle;          // nobody is steering: AutoSwing may take over
    }

    /// The drawing of a building before anything has happened to it. Blueprints fills it, Site turns it into blocks and bonds.
    public sealed class Blueprint
    {
        public string Id = "";
        public float Width, Height;                 // of the building, standing on x = 0..Width
        public float CraneMinX = -14, CraneMaxX = 40; // travel of the boom tip
        public List<Block> Blocks = new List<Block>();   // Lx,Ly hold world centre, La the angle; Body unused
        public List<Room> Rooms = new List<Room>();
        public List<Pipe> Pipes = new List<Pipe>();
        public float BondScale = 1f;                // overall strength
        public float SafetyFactor = 2.2f;           // how much more than its own weight each joint can take
        public string KeepNote = "";                // "the bench", for the job sheet
        // how hard the job is, counted in good swings
        public float Swing;                         // kJ of one good swing with the crane a player arrives with. 0 = a small crane
        public float Hits = 4f;                     // good swings it takes to get through the piece that carries most
        public float LowSwing;                      // on low buildings the ball may hang this close to the ground whatever the chain. 0 = off
        public float Spread = .5f;                  // how quickly a collapse dies away sideways, per metre from the blow. More = smaller bites
        public float Bite = .14f;                   // share of the whole that one lost support of middling importance may bring down
        public List<Grade> Grades = new List<Grade>(); // parts that are tougher or weaker than the rest
    }
    public struct Pipe { public float X, Y; public bool Burst; }
    /// Every block with its middle in this box takes K times the usual number of swings.
    public struct Grade { public float X0, Y0, X1, Y1, K; }

    public static class Skins
    {
        // For rooms and plaster: wallpaper. For masonry: which brick. For timber: raw, painted, varnished.
        public const byte Plain = 0, Floral = 1, Stripe = 2, Damask = 3, Nursery = 4, BathTile = 5, Office = 6, Bare = 7, Paint1 = 8, Paint2 = 9, Paint3 = 10, Paint4 = 11, Shell = 12;
    }

    public static class Props
    {
        // Index = Block.Prop. The model file is models/out/<name>.glb with its origin at the centre of a Hx*2 by Hy*2 box.
        public struct Def { public string Name; public float W, H, Mass; public bool Keepsake; public int Value; public Def(string n, float w, float h, float m, bool k = false, int v = 1) { Name = n; W = w; H = h; Mass = m; Keepsake = k; Value = v; } }
        public static readonly Def[] All =
        {
            // everyday
            new Def("armchair", 0.9f, 0.95f, 0.04f), new Def("sofa", 1.9f, 0.85f, 0.07f), new Def("bed", 2.0f, 1.0f, 0.08f), new Def("wardrobe", 1.1f, 2.0f, 0.09f),
            new Def("table", 1.4f, 0.75f, 0.04f), new Def("chair", 0.45f, 0.9f, 0.01f), new Def("bookcase", 1.0f, 2.0f, 0.10f), new Def("cooker", 0.6f, 0.95f, 0.06f),
            new Def("bathtub", 1.65f, 0.65f, 0.12f), new Def("toilet", 0.45f, 0.85f, 0.03f), new Def("sink", 0.6f, 0.9f, 0.03f), new Def("telly", 0.7f, 0.6f, 0.02f),
            new Def("floor_lamp", 0.4f, 1.6f, 0.01f), new Def("boiler", 0.9f, 1.5f, 0.2f), new Def("desk", 1.4f, 0.8f, 0.06f), new Def("filing_cabinet", 0.5f, 1.3f, 0.06f),
            new Def("reception_desk", 2.6f, 1.15f, 0.25f), new Def("vending", 0.9f, 1.85f, 0.2f), new Def("crate", 0.8f, 0.8f, 0.05f), new Def("barrel", 0.62f, 0.9f, 0.08f),
            new Def("lawnmower", 1.0f, 0.95f, 0.04f), new Def("shelf_pots", 1.2f, 1.6f, 0.05f), new Def("turbine", 4.0f, 2.2f, 6f), new Def("control_desk", 2.0f, 1.2f, 0.3f),
            new Def("server", 0.7f, 2.0f, 0.25f), new Def("plant", 0.6f, 1.3f, 0.03f), new Def("arcade", 0.8f, 1.8f, 0.12f), new Def("ice_cream_cone", 1.0f, 2.2f, 0.1f),
            // keepsakes: one per building, each comes back at the end
            new Def("piano", 1.5f, 1.3f, 0.25f, true, 20), new Def("safe", 0.8f, 0.9f, 0.5f, true, 30), new Def("gnome", 0.35f, 0.6f, 0.02f, true, 5), new Def("rocking_horse", 1.1f, 1.0f, 0.03f, true, 8),
            new Def("grandfather_clock", 0.55f, 2.1f, 0.08f, true, 12), new Def("gramophone", 0.6f, 0.9f, 0.02f, true, 10), new Def("sewing_machine", 0.9f, 1.0f, 0.05f, true, 9), new Def("trophy", 0.35f, 0.55f, 0.01f, true, 7),
            new Def("birdcage", 0.6f, 1.5f, 0.01f, true, 8), new Def("jukebox", 0.9f, 1.5f, 0.15f, true, 25), new Def("carousel_horse", 1.5f, 1.8f, 0.12f, true, 25), new Def("ships_wheel", 1.0f, 1.0f, 0.05f, true, 14),
            new Def("neon_sign", 2.4f, 0.8f, 0.08f, true, 22), new Def("chandelier", 1.6f, 1.2f, 0.1f, true, 28), new Def("time_clock", 0.45f, 0.7f, 0.03f, true, 11), new Def("teapot", 0.35f, 0.3f, 0.005f, true, 6),
            new Def("diving_helmet", 0.5f, 0.6f, 0.05f, true, 16), new Def("telescope", 1.2f, 1.5f, 0.05f, true, 18), new Def("portrait", 0.9f, 1.1f, 0.01f, true, 13), new Def("bell_brass", 0.6f, 0.65f, 0.15f, true, 15),
            // things to keep standing (usually beside the building, on the ground)
            new Def("bench", 1.6f, 0.85f, 0.08f), new Def("tree", 3.2f, 4.6f, 1.2f), new Def("cat_window", 1.2f, 1.4f, 0.1f), new Def("phone_box", 0.95f, 2.4f, 0.4f), new Def("statue", 1.0f, 2.6f, 0.9f),
            new Def("bus_shelter", 2.8f, 2.4f, 0.4f), new Def("pigeon_loft", 1.6f, 1.8f, 0.2f), new Def("flower_bed", 2.0f, 0.5f, 0.3f), new Def("weathervane", 0.8f, 1.3f, 0.02f), new Def("memorial_clock", 1.1f, 4.2f, 1.1f),
        };
        public static int Find(string name) { for (int i = 0; i < All.Length; i++) if (All[i].Name == name) return i; return -1; }
    }

    public interface ISite
    {
        // state to draw. Arrays may be longer than the counts.
        Block[] Blocks { get; } int BlockCount { get; }
        Body[] Bodies { get; } int BodyCount { get; }
        Room[] Rooms { get; } int RoomCount { get; }
        Pipe[] Pipes { get; }
        List<SimEvent> Events { get; }      // everything since the last ClearEvents()
        void ClearEvents();
        // the crane
        float TipX { get; } float TipY { get; } float TipVx { get; }
        int BallCount { get; } void BallPose(int i, out float x, out float y, out float a, out float r);
        float ChainLength { get; } bool ChainSlack { get; } bool Slipped { get; }
        float Rhythm { get; }               // 0..1 how well the last few turns matched the swing
        int DynamiteLeft { get; } IReadOnlyList<DynStick> Sticks { get; }
        void GoosePose(out bool present, out float x, out float y, out bool carrying, out float facing);
        // progress
        float TotalMass { get; } float DownMass { get; } float Down { get; }  // 0..1. At DownGoal the job is done
        bool IsDown { get; } bool KeepIntact { get; }
        float FallingMass { get; }          // loose and moving right now, for the collapse combo
        // running
        CraneSpec Crane { get; set; }
        void Step(in CraneInput input);     // one tick of Tuning.Dt
        void WorldPose(int block, out float x, out float y, out float a);
        float PileHeight(float x);
        /// Overnight: the skips take the settled rubble. Returns tonnes per material (index = Mat).
        float[] ClearRubble();
        byte[] Save(); void Load(byte[] data);
        int ActiveBodies { get; }
    }
    public struct DynStick { public float X, Y; public int Block; public float Fuse; public bool Lit; }

    public static class Tuning
    {
        public const float Dt = 1f / 60f;
        public const float Gravity = 9.81f;
        public const float DownGoal = 0.86f;      // share of the building's mass that must be down
        public static readonly string[] MatNames = { "brick", "plaster", "timber", "concrete", "steel", "glass", "tile", "stone", "prop", "iron", "marble" };
        /// tonnes per square metre of face, for a wall about half a metre deep
        public static readonly float[] Density = { 0.95f, 0.45f, 0.35f, 1.2f, 1.9f, 0.6f, 0.6f, 1.3f, 0.3f, 1.7f, 1.35f };
        /// how hard a hit it takes to shatter, and how well joints hold
        public static readonly float[] Tough = { 1.0f, 0.35f, 0.7f, 2.2f, 5.0f, 0.12f, 0.4f, 1.8f, 0.5f, 3.5f, 1.4f };
    }
}
