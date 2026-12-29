using System;
using System.Collections.Generic;
using DBF.Sim;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace DBF.Game
{
    /// <summary>
    /// Draws the building: every block, the furniture and the insides of the rooms, all instanced, straight from the simulation.
    ///   Bind(site)        once per building
    ///   Stepped()         right after every site.Step: keeps the last two states
    ///   Alpha, Draw(cam)  once a frame: 0..1 between the two, then draw (for all cameras, culled for this one)
    /// Set SelfDraw to let it draw in LateUpdate instead (with Alpha).
    /// </summary>
    [ExecuteAlways]
    public sealed class SiteView : MonoBehaviour
    {
        [Range(0, 1)] public float Alpha = 1;
        public Camera Eye;                                  // for culling; Camera.main if empty
        public bool SelfDraw;                               // LateUpdate draws; otherwise call Draw
        public float LampPower = 3.4f;                      // how strong the room lamps are; raise it as the day goes
        public Color LampColour = new Color(1f, .77f, .50f);
        public Color Dust = new Color(.55f, .47f, .38f);    // what the rubble is powdered with
        public float DustEverywhere;                        // 0..1: after a big fall, let it sink back slowly
        public bool Spotter;                                // show stress
        public int MostPieces = 3200;                       // rubble is drawn with fewer pieces beyond this
        public Color PaintTint = new Color(.42f, .56f, .55f);   // painted timber and steel on the outside, per town
        public Color BrickTint = Color.white;
        public int Drawn { get; private set; }
        public ISite Site { get; private set; }

        const int K_Plain = 0, K_Brick = 1, K_Plaster = 2, K_Timber = 3, K_Concrete = 4, K_FloorTimber = 5, K_FloorConcrete = 6, K_Roof = 7, K_Stone = 8, K_Steel = 9, K_Glass = 10, K_Lining = 11, K_Pleat = 12;
        struct Looks { public Vector4 size, kind; public Vector4 tint; public Vector4 skin; public Vector2 origin; public float restA; public float rx, ry; public uint seed; public byte mat; public bool known; public float hx, hy; }
        struct Pose { public float x, y, a; }
        struct Decor { public Vector3 at, half; public int layer, kind; public Color tint, glow; public float bevel; public byte mesh; }   // mesh 1 = lampshade

        Looks[] looks = new Looks[0]; Pose[] was = new Pose[0], now = new Pose[0]; Vector4[] torn = new Vector4[0]; int[] beside = new int[0]; int bound; int stepped;
        Decor[][] decor = new Decor[0][]; float[] flick = new float[0]; Texture2D rooms; NativeArray<Vector4> roomData;
        readonly Dictionary<Mesh, Batch> props = new Dictionary<Mesh, Batch>(); readonly List<Batch> propList = new List<Batch>(); Batch whole, ragged, rubble, pane, lining, shades, bits; Mesh[] propMesh = new Mesh[0]; bool[] propAsked = new bool[0];
        static readonly int Rooms_ = Shader.PropertyToID("_DbfRooms"), DustP = Shader.PropertyToID("_DbfDustCol"), Spot = Shader.PropertyToID("_DbfSpotter");
        readonly Vector3[] corners = new Vector3[4];

        // ------------------------------------------------------------ one draw call's worth of pieces
        sealed class Batch
        {
            const int N = 500; readonly Matrix4x4[] m = new Matrix4x4[N]; readonly Vector4[] size = new Vector4[N], rest = new Vector4[N], tint = new Vector4[N], torn = new Vector4[N], skin = new Vector4[N], kind = new Vector4[N], glow = new Vector4[N]; int n; readonly MaterialPropertyBlock b = new MaterialPropertyBlock(); RenderParams rp; readonly Mesh mesh; public int Total;
            static readonly int S = Shader.PropertyToID("_Size"), R = Shader.PropertyToID("_Rest"), T = Shader.PropertyToID("_Tint"), O = Shader.PropertyToID("_Torn"), K = Shader.PropertyToID("_Skin4"), D = Shader.PropertyToID("_Kind"), G = Shader.PropertyToID("_Glow");
            public Batch(Mesh mesh, Material mat, bool shadow) { this.mesh = mesh; rp = new RenderParams(mat) { matProps = b, shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, worldBounds = new Bounds(Vector3.zero, Vector3.one * 2000), layer = 0 }; }
            public void Add(in Matrix4x4 at, in Vector4 size, in Vector4 rest, in Vector4 tint, in Vector4 torn, in Vector4 skin, in Vector4 kind, in Vector4 glow) { int i = n++; m[i] = at; this.size[i] = size; this.rest[i] = rest; this.tint[i] = tint; this.torn[i] = torn; this.skin[i] = skin; this.kind[i] = kind; this.glow[i] = glow; if (n == N) Flush(); }
            public void Flush() { if (n == 0) return; b.SetVectorArray(S, size); b.SetVectorArray(R, rest); b.SetVectorArray(T, tint); b.SetVectorArray(O, torn); b.SetVectorArray(K, skin); b.SetVectorArray(D, kind); b.SetVectorArray(G, glow); Graphics.RenderMeshInstanced(rp, mesh, 0, m, n); Total += n; n = 0; }
        }
        void Batches()
        {
            Surfaces.Bind(); if (whole != null) return; whole = new Batch(PieceMesh.Plain, Surfaces.Block, true); ragged = new Batch(PieceMesh.Broken, Surfaces.Block, true); rubble = new Batch(PieceMesh.Chunk, Surfaces.Block, true); bits = new Batch(PieceMesh.Plain, Surfaces.Block, false); pane = new Batch(PieceMesh.Plain, Surfaces.Pane, false); lining = new Batch(PieceMesh.Plain, Surfaces.Panel, true); shades = new Batch(PieceMesh.Shade, Surfaces.Model, false);
        }

        // ------------------------------------------------------------ binding a building
        public void Bind(ISite site)
        {
            Site = site; Batches(); int n = site.BlockCount; bound = n; Grow(Mathf.Max(n, site.Blocks.Length)); Array.Clear(torn, 0, torn.Length); for (int i = 0; i < looks.Length; i++) looks[i].known = false;
            int rc = Mathf.Max(1, site.RoomCount); if (rooms && rooms.width < rc) { if (Application.isPlaying) Destroy(rooms); else DestroyImmediate(rooms); rooms = null; } if (!rooms) rooms = new Texture2D(Mathf.NextPowerOfTwo(rc), 4, TextureFormat.RGBAFloat, false, true) { name = "rooms", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            decor = new Decor[site.RoomCount][]; flick = new float[site.RoomCount]; for (int i = 0; i < site.RoomCount; i++) decor[i] = Furnish(site.Rooms[i], i);
            Neighbours(n); for (int i = 0; i < n; i++) Look(i, true); Snap();
        }
        void OnDisable() { if (rooms) { if (Application.isPlaying) Destroy(rooms); else DestroyImmediate(rooms); rooms = null; } }
        void Grow(int n) { if (looks.Length >= n) return; n = Mathf.NextPowerOfTwo(n); Array.Resize(ref looks, n); Array.Resize(ref was, n); Array.Resize(ref now, n); Array.Resize(ref torn, n); Array.Resize(ref beside, n * 12); Array.Resize(ref propMesh, n); Array.Resize(ref propAsked, n); }
        /// <summary>Forget the state before this one (after a load, or a new building).</summary>
        public void Snap() { if (Site == null) return; Take(now); Array.Copy(now, was, now.Length); stepped = 2; }
        /// <summary>Right after every site.Step.</summary>
        public void Stepped() { if (Site == null) return; Fit(); (was, now) = (now, was); Take(now); stepped = 2; }
        /// <summary>The other way to do it: Before() just before every step, Draw(alpha) once a frame.</summary>
        public void Before() { if (Site == null) return; Fit(); Take(was); stepped = 2; }
        public void Draw(float alpha) { if (Site == null) return; Alpha = alpha; Fit(); Take(now); Draw(Eye ? Eye : Camera.main); }
        void Fit() { if (Site.Blocks.Length > looks.Length) Grow(Site.Blocks.Length); }
        void Take(Pose[] p) { var b = Site.Blocks; int n = Site.BlockCount; for (int i = 0; i < n; i++) { if ((b[i].Flags & BlockFlags.Gone) != 0) continue; Site.WorldPose(i, out p[i].x, out p[i].y, out p[i].a); } }

        // Who stood next to whom in the drawing: three places along each side. -1 open air, -2 - room when a room is there.
        void Neighbours(int n)
        {
            var bl = Site.Blocks; var rm = Site.Rooms; int rc = Site.RoomCount; var grid = new Dictionary<long, List<int>>(); long Key(int x, int y) => ((long)x << 32) ^ (uint)y;
            bool Solid(in Block b) => b.Prop < 0 && (b.Flags & (BlockFlags.Loose | BlockFlags.Shard)) == 0;
            for (int i = 0; i < n; i++) { if (!Solid(bl[i])) continue; Site.WorldPose(i, out _, out _, out float wa); float r = Mathf.Sqrt(bl[i].Hx * bl[i].Hx + bl[i].Hy * bl[i].Hy) + .05f; for (int y = Mathf.FloorToInt((bl[i].RestY - r) / 1.5f); y <= Mathf.FloorToInt((bl[i].RestY + r) / 1.5f); y++) for (int x = Mathf.FloorToInt((bl[i].RestX - r) / 1.5f); x <= Mathf.FloorToInt((bl[i].RestX + r) / 1.5f); x++) { var k = Key(x, y); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<int>(); l.Add(i); } }
            for (int i = 0; i < n; i++)
            {
                ref var b = ref bl[i]; for (int k = 0; k < 12; k++) beside[i * 12 + k] = -1; if (!Solid(b)) continue; float a = Angle(i), c = Mathf.Cos(a), s = Mathf.Sin(a);
                for (int side = 0; side < 4; side++) for (int k = 0; k < 3; k++)
                {
                    float q = (k - 1) * .72f, lx = side == 0 ? -b.Hx - .035f : side == 1 ? b.Hx + .035f : q * b.Hx, ly = side == 2 ? -b.Hy - .035f : side == 3 ? b.Hy + .035f : q * b.Hy; float x = b.RestX + c * lx - s * ly, y = b.RestY + s * lx + c * ly; int found = -1;
                    if (grid.TryGetValue(Key(Mathf.FloorToInt(x / 1.5f), Mathf.FloorToInt(y / 1.5f)), out var l)) foreach (var j in l) { if (j == i) continue; float dx = x - bl[j].RestX, dy = y - bl[j].RestY, aj = Angle(j), cj = Mathf.Cos(aj), sj = Mathf.Sin(aj); if (Mathf.Abs(cj * dx + sj * dy) <= bl[j].Hx + .01f && Mathf.Abs(-sj * dx + cj * dy) <= bl[j].Hy + .01f) { found = j; break; } }
                    if (found < 0) for (int r = 0; r < rc; r++) if (x > rm[r].X - .02f && x < rm[r].X + rm[r].W + .02f && y > rm[r].Y - .02f && y < rm[r].Y + rm[r].H + .02f) { found = -2 - r; break; }
                    beside[i * 12 + side * 3 + k] = found;
                }
            }
        }
        // the angle in the drawing: bodies stand unturned at the start, so a piece's own angle is it
        float Angle(int i) => Site.Blocks[i].La;

        static Vector4 V(Color c, float w) { c = c.linear; return new Vector4(c.r, c.g, c.b, w); }
        static float Rnd(uint s, int k) { unchecked { uint h = s * 2654435761u + (uint)k * 374761393u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777215f; } }

        // What a block is made of, as the shader wants it
        void Look(int i, bool original)
        {
            ref var b = ref Site.Blocks[i]; ref var k = ref looks[i]; k.known = true; k.rx = b.RestX; k.ry = b.RestY; k.seed = b.Seed; k.mat = (byte)b.Mat; k.hx = b.Hx; k.hy = b.Hy; propAsked[i] = false; propMesh[i] = null; int layer, kind = K_Plain; float bevel = .012f; Color tint = Color.white; bool floor = (b.Flags & BlockFlags.Floor) != 0; int skin = b.Skin;
            switch (b.Mat)
            {
                case Mat.Brick: layer = skin == 1 ? Surfaces.BrickStock : skin == 2 ? Surfaces.BrickWhite : Surfaces.BrickRed; kind = K_Brick; tint = BrickTint; break;
                case Mat.Plaster: layer = Surfaces.Plaster; kind = K_Plaster; tint = new Color(.93f, .90f, .84f); break;
                case Mat.Timber: layer = skin == 1 ? Surfaces.TimberPaint : skin == 2 ? Surfaces.TimberVarnish : Surfaces.TimberRaw; kind = floor ? K_FloorTimber : K_Timber; if (skin == 1 && !floor) tint = PaintTint; if (floor) layer = Surfaces.TimberRaw; break;
                case Mat.Concrete: layer = skin == 1 ? Surfaces.ConcreteWet : Surfaces.Concrete; kind = floor ? K_FloorConcrete : K_Concrete; break;
                case Mat.Steel: layer = skin == 1 ? Surfaces.SteelRust : skin == 2 ? Surfaces.SteelBare : Surfaces.SteelPaint; kind = K_Steel; bevel = .02f; if (skin == 0) tint = PaintTint; break;
                case Mat.Glass: layer = Surfaces.Glass; kind = K_Glass; bevel = .008f; tint = skin == 1 ? new Color(.80f, .42f, .22f) : new Color(.86f, .84f, .78f); break;
                case Mat.Tile: layer = skin == 0 ? Surfaces.TileClay : skin == 1 ? Surfaces.Slate : Surfaces.Asphalt; kind = original && b.La < -.02f ? 13 : K_Roof; break;
                case Mat.Stone: layer = Surfaces.Stone; kind = K_Stone; bevel = .02f; break;
                case Mat.Iron: layer = Surfaces.IronCast; kind = K_Steel; bevel = .02f; break;
                case Mat.Marble: layer = Surfaces.Marble; kind = K_Stone; bevel = .018f; break;
                default: layer = Surfaces.TimberVarnish; bevel = .03f; break;
            }
            bool shard = !original || (b.Flags & BlockFlags.Shard) != 0; k.restA = original && !shard ? b.La : 0; float c = Mathf.Cos(k.restA), s = Mathf.Sin(k.restA); k.origin = new Vector2(c * b.RestX + s * b.RestY, -s * b.RestX + c * b.RestY);
            k.size = new Vector4(b.Hx, b.Hy, Mathf.Max(b.Depth, .02f), layer); k.kind = new Vector4(kind, bevel, 0, 0); k.tint = V(tint, (b.Seed & 0xffff) / 65535f); k.skin = Vector4.one * layer; if (floor && kind == K_FloorTimber) { k.skin.w = Surfaces.TimberVarnish; k.skin.z = Surfaces.Plaster; }
            if (shard) { k.size.z = Mathf.Min(k.size.z, 2); return; }
            for (int side = 0; side < 4; side++) for (int q = 0; q < 3; q++) { int o = beside[i * 12 + side * 3 + (q == 0 ? 1 : q == 1 ? 0 : 2)]; if (o > -2) continue; int r = -2 - o; if (kind == K_Glass) continue; int fin = side == 3 ? FloorFinish(Site.Rooms[r].Skin, layer) : side == 2 ? Surfaces.Plaster : kind == K_Steel || kind == K_Timber ? layer : Paper(Site.Rooms[r].Skin); k.skin[side] = fin + 32 * (r + 1); break; }
        }
        static int Paper(int skin) => skin switch { Skins.Floral => Surfaces.Floral, Skins.Stripe => Surfaces.Stripe, Skins.Damask => Surfaces.Damask, Skins.Nursery => Surfaces.Nursery, Skins.BathTile => Surfaces.WallTile, _ => Surfaces.Plaster };
        static int FloorFinish(int skin, int own) => skin switch { Skins.BathTile => Surfaces.WallTile, Skins.Office => Surfaces.Fabric, Skins.Bare => own, Skins.Shell => own, Skins.Damask => Surfaces.TimberVarnish, _ => own == Surfaces.Concrete || own == Surfaces.ConcreteWet ? own : Surfaces.TimberVarnish };
        static Color Paint(int skin) => skin switch { Skins.Paint1 => new Color(.60f, .68f, .55f), Skins.Paint2 => new Color(.53f, .69f, .70f), Skins.Paint3 => new Color(.84f, .56f, .44f), Skins.Paint4 => new Color(.85f, .68f, .36f), Skins.Office => new Color(.72f, .76f, .71f), Skins.Shell => new Color(.60f, .64f, .68f), Skins.Bare => new Color(.70f, .65f, .57f), _ => new Color(.90f, .82f, .68f) };
        static Color Wood(int skin) => skin switch { Skins.Damask => new Color(.30f, .17f, .10f), Skins.Nursery => new Color(.92f, .90f, .84f), Skins.Office => new Color(.42f, .34f, .26f), Skins.BathTile => new Color(.90f, .91f, .88f), Skins.Paint3 => new Color(.93f, .87f, .78f), _ => new Color(.88f, .83f, .73f) };

        // ------------------------------------------------------------ what hangs and leans on a back wall
        const float Wall = 1.90f;
        Decor[] Furnish(in Room r, int id)
        {
            var l = new List<Decor>(24); uint seed = (uint)(id * 7919 + 13) ^ (uint)(r.X * 97 + r.Y * 1013); int skin = r.Skin; Color wood = Wood(skin); float x0 = r.X, x1 = r.X + r.W, y0 = r.Y, y1 = r.Y + r.H, w = r.W, h = r.H; bool bare = skin == Skins.Bare || skin == Skins.Shell, tile = skin == Skins.BathTile, office = skin == Skins.Office;
            void Put(float x, float y, float z, float hx, float hy, float hz, int layer, Color tint, float bevel = .008f, int kind = K_Plain, Color glow = default) => l.Add(new Decor { at = new Vector3(x, y, z), half = new Vector3(hx, hy, hz), layer = layer, tint = tint, bevel = bevel, kind = kind, glow = glow });
            Put((x0 + x1) / 2, (y0 + y1) / 2, Wall + .06f, w / 2 + .06f, h / 2 + .06f, .06f, Paper(skin), Paint(skin), .002f, K_Lining);
            if (h < .9f || w < .5f) return l.ToArray(); float cx = (x0 + x1) / 2, hw = w / 2;
            // skirting, rails, coving
            if (!bare) { Put(cx, y0 + .085f, Wall - .018f, hw, .085f, .02f, Surfaces.TimberPaint, wood, .01f); Put(cx, y0 + .178f, Wall - .012f, hw, .012f, .014f, Surfaces.TimberPaint, wood, .01f); if (h > 1.9f) { Put(cx, y1 - .05f, Wall - .035f, hw, .05f, .04f, Surfaces.Plaster, new Color(.94f, .91f, .85f), .03f); if (h > 2.15f && !office && !tile) Put(cx, y1 - .40f, Wall - .014f, hw, .022f, .02f, Surfaces.TimberPaint, wood, .01f); } }
            if ((skin == Skins.Damask || skin == Skins.Stripe) && h > 2f) { Put(cx, y0 + .53f, Wall - .008f, hw, .35f, .010f, Surfaces.TimberPaint, wood * .94f, .003f); Put(cx, y0 + .90f, Wall - .022f, hw, .028f, .026f, Surfaces.TimberPaint, wood, .012f); int np = Mathf.Max(1, Mathf.RoundToInt(w / .62f)); for (int i = 0; i < np; i++) Put(x0 + w * (i + .5f) / np, y0 + .54f, Wall - .022f, w / np * .5f - .075f, .24f, .008f, Surfaces.TimberPaint, wood * .97f, .008f); }
            if (tile && h > 1.8f) Put(cx, y0 + 1.42f, Wall - .008f, hw, .03f, .012f, Surfaces.Enamel, new Color(.22f, .40f, .40f), .008f);
            // the wall is laid out in bays: a door, windows, pictures, a radiator
            int bays = Mathf.Max(1, Mathf.FloorToInt(w / 1.25f)); float bw = w / bays; int door = h > 2.15f && w > 2.2f && Rnd(seed, 1) < .62f ? (int)(Rnd(seed, 2) * bays) % bays : -1; if (door >= 0 && bays > 2 && door == bays / 2) door = 0;
            for (int i = 0; i < bays; i++)
            {
                float x = x0 + bw * (i + .5f), q = Rnd(seed, 10 + i), q2 = Rnd(seed, 40 + i);
                if (i == door) { Door(x, y0, office ? new Color(.45f, .32f, .22f) : wood); continue; }
                bool win = !bare && h > 1.7f && (bays == 1 ? q < .45f : q < .5f) && bw > 1f; float wy = y0 + Mathf.Min(h * .56f, 1.5f), wh = Mathf.Min(.60f, h * .26f), ww = Mathf.Min(.42f, bw * .36f);
                if (win) { Window(x, wy, ww, wh, q2); if (wy - wh - y0 > .72f && q2 < .6f) Put(x, y0 + .40f, Wall - .06f, ww * .95f, .24f, .05f, Surfaces.Enamel, new Color(.90f, .87f, .80f), .02f, K_Pleat); }
                else if (!tile && h > 1.7f) { if (q < .86f) Pictures(x, y0 + Mathf.Min(h * .60f, 1.58f), bw, q2, i); }
                else if (tile && h > 1.8f) { Put(x, y0 + 1.72f, Wall - .02f, .24f, .32f, .012f, Surfaces.Brass, new Color(.8f, .8f, .8f), .01f); Put(x, y0 + 1.72f, Wall - .036f, .215f, .295f, .006f, Surfaces.SteelBare, new Color(.80f, .90f, .92f), .004f); }
            }
            // a carpet, and the lamp
            if (!bare && !tile && w > 1.8f) { var c = Rug(Rnd(seed, 5)); float rw = Mathf.Min(w * .33f, 1.5f); Put(cx + (Rnd(seed, 6) - .5f) * w * .15f, y0 + .012f, .1f, rw, .012f, 1.15f, Surfaces.Fabric, c, .008f); Put(cx + (Rnd(seed, 6) - .5f) * w * .15f, y0 + .016f, .1f, rw - .12f, .012f, 1.02f, Surfaces.Fabric, Color.Lerp(c, new Color(.90f, .80f, .62f), .55f), .004f); Put(cx + (Rnd(seed, 6) - .5f) * w * .15f, y0 + .020f, .1f, rw - .17f, .012f, .97f, Surfaces.Fabric, c * .9f, .004f); }
            float ly = Mathf.Clamp(r.LampY, y0 + .4f, y1 - .05f), lx = Mathf.Clamp(r.LampX, x0 + .2f, x1 - .2f); if (h > 1.5f) { float cord = (y1 - ly) * .5f; if (cord > .02f) Put(lx, y1 - cord, LampZ, .006f, cord, .006f, Surfaces.Rubber, new Color(.25f, .2f, .16f), .002f); Put(lx, y1 - .012f, LampZ, .05f, .014f, .05f, Surfaces.Brass, Color.white, .01f); l.Add(new Decor { at = new Vector3(lx, ly + .16f, LampZ), half = Vector3.one, mesh = 1, tint = skin == Skins.Nursery ? new Color(1f, .82f, .80f) : tile || office ? new Color(.95f, 1f, .97f) : Color.white, layer = 0 }); }
            return l.ToArray();

            void Frame(float x, float y, float hw_, float hh, float t, float d, int layer, Color c) { Put(x - hw_ - t, y, Wall - d, t, hh + t * 2, d, layer, c, .008f); Put(x + hw_ + t, y, Wall - d, t, hh + t * 2, d, layer, c, .008f); Put(x, y + hh + t, Wall - d, hw_, t, d, layer, c, .008f); Put(x, y - hh - t, Wall - d, hw_, t, d, layer, c, .008f); }
            void Door(float x, float y, Color c)
            {
                Put(x, y + .985f, Wall - .008f, .39f, .985f, .012f, Surfaces.TimberPaint, c * .98f, .004f); foreach (var (px, py, ph) in new[] { (-.18f, .50f, .27f), (.18f, .50f, .27f), (-.18f, 1.36f, .42f), (.18f, 1.36f, .42f) }) { Put(x + px, y + py, Wall - .018f, .135f, ph, .010f, Surfaces.TimberPaint, c * .80f, .008f); Put(x + px, y + py, Wall - .024f, .100f, ph - .035f, .010f, Surfaces.TimberPaint, c, .012f); }
                Put(x - .44f, y + 1.02f, Wall - .022f, .05f, 1.02f, .024f, Surfaces.TimberPaint, c, .012f); Put(x + .44f, y + 1.02f, Wall - .022f, .05f, 1.02f, .024f, Surfaces.TimberPaint, c, .012f); Put(x, y + 2.03f, Wall - .024f, .50f, .055f, .026f, Surfaces.TimberPaint, c, .012f); Put(x + .32f, y + 1.0f, Wall - .055f, .028f, .028f, .028f, Surfaces.Brass, Color.white, .026f);
            }
            void Window(float x, float y, float hw_, float hh, float q)
            {
                Put(x, y, Wall - .004f, hw_, hh, .006f, Surfaces.Paper, Color.white, .002f, K_Plain, new Color(1, 1, 1, .5f)); Frame(x, y, hw_, hh, .035f, .03f, Surfaces.TimberPaint, wood); Put(x, y + hh * .12f, Wall - .02f, hw_, .018f, .02f, Surfaces.TimberPaint, wood, .006f); Put(x, y, Wall - .018f, .012f, hh, .018f, Surfaces.TimberPaint, wood, .006f); Put(x, y - hh - .085f, Wall - .07f, hw_ + .11f, .018f, .075f, Surfaces.TimberPaint, wood, .012f);
                var cc = Rug(q * 7 % 1); cc = Color.Lerp(cc, new Color(.93f, .82f, .66f), .35f); float cw = hw_ * .34f; Put(x - hw_ - .01f, y - .06f, Wall - .10f, cw, hh + .20f, .022f, Surfaces.Fabric, cc, .02f, K_Pleat); Put(x + hw_ + .01f, y - .06f, Wall - .10f, cw, hh + .20f, .022f, Surfaces.Fabric, cc, .02f, K_Pleat); Put(x, y + hh + .16f, Wall - .11f, hw_ + cw + .05f, .014f, .014f, Surfaces.Brass, Color.white, .012f);
            }
            void Pictures(float x, float y, float bay, float q, int i)
            {
                int k = q < .3f && bay > 1.1f ? 3 : 1; for (int j = 0; j < k; j++) { float pw = k == 3 ? .11f : .20f + .10f * Rnd(seed, 60 + i), ph = k == 3 ? .15f : .18f + .12f * Rnd(seed, 70 + i), px = x + (k == 3 ? (j - 1) * .34f : 0), py = y + (k == 3 && j == 1 ? .05f : 0); bool gilt = Rnd(seed, 80 + i) < .5f; Put(px, py, Wall - .012f, pw + .035f, ph + .035f, .016f, gilt ? Surfaces.Brass : Surfaces.TimberVarnish, gilt ? new Color(.95f, .85f, .65f) : new Color(.8f, .7f, .6f), .012f); Put(px, py, Wall - .026f, pw, ph, .005f, Surfaces.Paper, new Color(.93f, .90f, .82f), .003f); var art = Color.HSVToRGB(Rnd(seed, 90 + i + j * 7), .45f, .62f); Put(px, py - ph * .02f, Wall - .030f, pw * .72f, ph * .74f, .004f, Surfaces.Paper, art, .003f); Put(px - pw * .1f, py - ph * .32f, Wall - .033f, pw * .58f, ph * .36f, .003f, Surfaces.Paper, art * .55f, .003f); }
            }
        }
        static Color Rug(float q) => q < .2f ? new Color(.58f, .20f, .16f) : q < .4f ? new Color(.20f, .36f, .40f) : q < .6f ? new Color(.62f, .42f, .16f) : q < .8f ? new Color(.30f, .38f, .24f) : new Color(.46f, .26f, .36f);
        const float LampZ = .35f;

        void PushRooms(float time)
        {
            int rc = Site.RoomCount; if (!rooms) return; roomData = rooms.GetRawTextureData<Vector4>(); int W = rooms.width; var lc = LampColour.linear;
            for (int i = 0; i < rc; i++)
            {
                ref var r = ref Site.Rooms[i]; float f = 1; if (r.Lit && r.Health < .995f && r.Health > 0) f = Mathf.PerlinNoise(time * 11, i * 3.7f) > .34f + .3f * (1 - r.Health) ? 1 : .12f; flick[i] = r.Lit && r.Health > .22f ? f : 0; bool cool = r.Skin == Skins.Office || r.Skin == Skins.BathTile; float p = LampPower * flick[i] * Mathf.Clamp(.55f + r.W * r.H * .045f, .6f, 1.7f);
                roomData[i] = new Vector4(Mathf.Clamp(r.LampX, r.X + .2f, r.X + r.W - .2f), Mathf.Min(r.LampY, r.Y + r.H - .12f) - .16f, LampZ, 5.5f + r.W * .6f); roomData[i + W] = new Vector4(r.X, r.Y, r.X + r.W, r.Y + r.H); roomData[i + W * 2] = new Vector4(cool ? p * .92f : lc.r * p, cool ? p * .86f : lc.g * p, cool ? p * .66f : lc.b * p, Mathf.SmoothStep(0, r.Skin == Skins.Shell ? .3f : 1, Mathf.InverseLerp(.1f, .9f, r.Health)));      // a cooling tower is open to the sky
                var c = Paint(r.Skin).linear; roomData[i + W * 3] = new Vector4(c.r, c.g, c.b, Mathf.Clamp01(r.Health));
            }
            rooms.Apply(false, false); Shader.SetGlobalTexture(Rooms_, rooms);
        }

        // ------------------------------------------------------------ drawing
        void LateUpdate() { if (Application.isPlaying && SelfDraw && Site != null) Draw(Alpha); }
        static Matrix4x4 At(float x, float y, float z, float a) { float c = Mathf.Cos(a), s = Mathf.Sin(a); var m = new Matrix4x4(); m.m00 = c; m.m01 = -s; m.m10 = s; m.m11 = c; m.m22 = 1; m.m03 = x; m.m13 = y; m.m23 = z; m.m33 = 1; return m; }

        public void Draw(Camera eye)
        {
            if (Site == null) return; Batches(); float dt = Application.isPlaying ? Mathf.Min(Time.deltaTime, .05f) : 1, time = Application.isPlaying ? Time.time : 1.3f; PushRooms(time); var d = Dust.linear; Shader.SetGlobalVector(DustP, new Vector4(d.r, d.g, d.b, DustEverywhere)); Shader.SetGlobalFloat(Spot, Spotter ? 1 : 0);
            // what the lens can see of the slab of air the building stands in, with room for shadows that fall into view
            float vx0 = -1e9f, vx1 = 1e9f, vy0 = -1e9f, vy1 = 1e9f; if (eye) { vx0 = vy0 = 1e9f; vx1 = vy1 = -1e9f; float z = 3 - eye.transform.position.z; for (int i = 0; i < 4; i++) { var ray = eye.ViewportPointToRay(new Vector3(i & 1, i >> 1, 0)); if (ray.direction.z < .05f) { vx0 = vy0 = -1e9f; vx1 = vy1 = 1e9f; break; } var p = ray.GetPoint(z / ray.direction.z); vx0 = Mathf.Min(vx0, p.x); vx1 = Mathf.Max(vx1, p.x); vy0 = Mathf.Min(vy0, p.y); vy1 = Mathf.Max(vy1, p.y); } vx0 -= 5; vx1 += 5; vy0 -= 1.5f; vy1 += 5; }
            var bl = Site.Blocks; int n = Site.BlockCount; float al = stepped > 0 ? Mathf.Clamp01(Alpha) : 1; float ease = 1 - Mathf.Exp(-dt * 9); int count = 0; bool thrifty = Drawn > MostPieces; var zero = Vector4.zero;
            for (int i = 0; i < n; i++)
            {
                ref var b = ref bl[i]; if ((b.Flags & BlockFlags.Gone) != 0) { looks[i].known = false; continue; } ref var k = ref looks[i]; if (!k.known || k.seed != b.Seed || k.rx != b.RestX || k.ry != b.RestY || k.mat != (byte)b.Mat || k.hx != b.Hx || k.hy != b.Hy) { bool grew = k.known && k.seed == b.Seed; Look(i, i < bound && (b.Flags & BlockFlags.Shard) == 0 && k.rx == b.RestX && k.ry == b.RestY); if (!grew) was[i] = now[i]; torn[i] = Vector4.one; }
                Pose p0 = was[i], p1 = now[i]; float x, y, a; if (al >= 1 || Mathf.Abs(p0.x - p1.x) + Mathf.Abs(p0.y - p1.y) > 4) { x = p1.x; y = p1.y; a = p1.a; } else { x = Mathf.Lerp(p0.x, p1.x, al); y = Mathf.Lerp(p0.y, p1.y, al); float da = p1.a - p0.a; if (da > Mathf.PI) da -= Mathf.PI * 2; else if (da < -Mathf.PI) da += Mathf.PI * 2; a = p0.a + da * al; }
                float r = b.Hx + b.Hy + .3f; if (x + r < vx0 || x - r > vx1 || y + r < vy0 || y - r > vy1) continue; bool shard = (b.Flags & BlockFlags.Shard) != 0, loose = b.Body >= 0 && Site.Bodies[b.Body].InvMass > 0; float hot = (b.Flags & BlockFlags.Hot) != 0 ? 1 : 0; bool lit = (b.Flags & BlockFlags.Lit) != 0;
                if (b.Prop >= 0) { DrawProp(i, ref b, x, y, a, hot, loose); count++; continue; }
                Vector4 t = torn[i];
                if (shard) t = Vector4.one;
                else
                {   // a side is torn when nobody who stood there still holds on
                    for (int s = 0; s < 4; s++) { int had = 0, left = 0; for (int q = 0; q < 3; q++) { int o = beside[i * 12 + s * 3 + q]; if (o < 0) continue; had++; if ((bl[o].Flags & BlockFlags.Gone) == 0 && bl[o].Body == b.Body && looks[o].known) left++; } float want = had == 0 ? 0 : 1 - left / (float)had; if (want > .4f && left == 0) want = 1; t[s] = Mathf.Abs(t[s] - want) < .01f ? want : Mathf.Lerp(t[s], want, ease); } torn[i] = t;
                }
                float any = t.x + t.y + t.z + t.w; var rest = new Vector4(k.origin.x, k.origin.y, b.Damage, b.Stress); var kind = k.kind; kind.w = shard ? .55f : loose ? .22f : 0; if (loose || any > .1f) kind.y = Mathf.Max(kind.y, .022f); Vector4 glow = new Vector4(0, 0, 0, hot);
                if ((b.Flags & BlockFlags.Wet) != 0) kind.w = 0; if (lit) { float g = b.Mat == Mat.Glass ? 1.1f : 3.2f; glow.x = LampColour.linear.r * g; glow.y = LampColour.linear.g * g; glow.z = LampColour.linear.b * g; }
                if (b.Mat == Mat.Glass) { pane.Add(At(x, y, 0, a), k.size, rest, k.tint, t, k.skin, kind, glow); count++; continue; }
                if (!shard) { (any > .05f ? ragged : whole).Add(At(x, y, 0, a), k.size, rest, k.tint, t, k.skin, kind, glow); count++; if (any > 1.2f || t.x > .8f || t.y > .8f) Ends(i, ref b, x, y, a, t, ref k); continue; }
                // rubble: the full depth is several lumps, each turned a little its own way
                float s2 = Mathf.Max(b.Hx, b.Hy), depth = k.size.z; int lumps = Mathf.Clamp(Mathf.RoundToInt(depth / Mathf.Max(.34f, s2 * 1.35f)), 1, thrifty ? 2 : 4); float each = depth / lumps;
                for (int j = 0; j < lumps; j++) { float q = Rnd(b.Seed, j), q2 = Rnd(b.Seed, j + 9), sc = .80f + .30f * q; var sz = k.size; sz.x *= sc; sz.y *= .82f + .30f * q2; sz.z = each * (.74f + .30f * q); var tn = k.tint; tn.w = Mathf.Repeat(tn.w + j * .37f, 1); tn.x *= .86f + .28f * q2; tn.y *= .86f + .28f * q2; tn.z *= .86f + .28f * q2; var rs = rest; rs.x += j * .77f; rs.y += j * 1.31f; float jx = (Rnd(b.Seed, j + 20) - .5f) * s2 * .5f, jy = (Rnd(b.Seed, j + 30) - .5f) * s2 * .22f; rubble.Add(At(x + jx, y + jy, -depth + each * (2 * j + 1) + (q2 - .5f) * each * .5f, a + (q - .5f) * 1.1f), sz, rs, tn, t, k.skin, kind, glow); count++; }
            }
            DrawRooms(vx0, vx1, vy0, vy1, ref count);
            whole.Flush(); ragged.Flush(); rubble.Flush(); bits.Flush(); lining.Flush(); shades.Flush(); pane.Flush(); for (int i = 0; i < propList.Count; i++) propList[i].Flush(); Drawn = count;
        }

        // bars sticking out of torn concrete, splinters out of torn timber
        void Ends(int i, ref Block b, float x, float y, float a, Vector4 t, ref Looks k)
        {
            bool con = b.Mat == Mat.Concrete, tim = b.Mat == Mat.Timber; if (!con && !tim) return; float c = Mathf.Cos(a), s = Mathf.Sin(a); bool lying = b.Hx >= b.Hy; int s0 = lying ? 0 : 2;
            for (int e = 0; e < 2; e++)
            {
                if (t[s0 + e] < .8f) continue; int m = con ? 5 : 6; float dir = e == 0 ? -1 : 1, across = lying ? b.Hy : b.Hx, end = lying ? b.Hx : b.Hy;
                for (int j = 0; j < m; j++)
                {
                    float q = Rnd(b.Seed, 50 + j + e * 20), q2 = Rnd(b.Seed, 70 + j + e * 20), len = con ? .10f + .20f * q : .06f + .14f * q, o = con ? ((j % 2) * 2 - 1) * across * .62f : (q2 * 2 - 1) * across * .8f, z = -1.85f + 3.6f * (j + .5f * q2) / m, bend = (q2 - .5f) * (con ? .9f : .35f); float lx = lying ? dir * (end + len * .5f - .05f) : o, ly = lying ? o : dir * (end + len * .5f - .05f); float ang = a + bend + (lying ? 0 : Mathf.PI / 2);
                    var sz = con ? new Vector4(len, .011f, .011f, Surfaces.SteelRust) : new Vector4(len, .008f + .014f * q2, .03f + .05f * q, Surfaces.TimberRaw); bits.Add(At(x + c * lx - s * ly, y + s * lx + c * ly, z, ang), sz, new Vector4(q * 3, q2 * 3, 0, 0), new Vector4(1, 1, 1, q), Vector4.zero, Vector4.one * sz.w, new Vector4(K_Plain, .009f, 0, .1f), Vector4.zero);
                }
            }
        }

        void DrawProp(int i, ref Block b, float x, float y, float a, float hot, bool loose)
        {
            if (!propAsked[i]) { propAsked[i] = true; propMesh[i] = Models.Get(Props.All[b.Prop].Name); } var mesh = propMesh[i]; float hz = Mathf.Clamp(b.Depth, .05f, .6f); bool lit = (b.Flags & BlockFlags.Lit) != 0; float room = b.Room >= 0 && b.Room < Site.RoomCount && Site.Rooms[b.Room].Health > .05f ? b.Room + 1 : 0; if (room > 0) { ref var r = ref Site.Rooms[b.Room]; if (x < r.X - .3f || x > r.X + r.W + .3f || y < r.Y - .3f || y > r.Y + r.H + .3f) room = 0; }
            var rest = new Vector4(looks[i].rx, looks[i].ry, b.Damage * .6f, b.Stress); float seed = (b.Seed & 0xffff) / 65535f; var kind = new Vector4(K_Plain, .03f, room, loose && b.Damage > .1f ? .3f : .03f); var glow = new Vector4(lit ? 2 : 0, lit ? 1.4f : 0, lit ? .8f : 0, hot);
            if (!mesh) { var sz = new Vector4(b.Hx, b.Hy, Mathf.Min(hz, .4f), Surfaces.TimberVarnish); rest.x = seed * 5; rest.y = seed * 9; whole.Add(At(x, y, .5f, a), sz, rest, new Vector4(.9f, .8f, .7f, seed), Vector4.zero, Vector4.one * (Surfaces.TimberVarnish + 32 * room), kind, glow); return; }
            var ex = mesh.bounds.extents; float z = b.Room >= 0 ? Mathf.Lerp(.35f, Mathf.Max(.35f, 1.72f - ex.z), ex.y > .7f ? 1 : Rnd(b.Seed, 3) * .8f) : 0; if (!props.TryGetValue(mesh, out var batch)) { props[mesh] = batch = new Batch(mesh, Surfaces.Model, true); propList.Add(batch); }
            batch.Add(At(x, y, z, a), Vector4.zero, rest, new Vector4(1, 1, 1, seed), Vector4.zero, Vector4.zero, kind, glow);
        }

        void DrawRooms(float vx0, float vx1, float vy0, float vy1, ref int count)
        {
            for (int i = 0; i < decor.Length; i++)
            {
                ref var r = ref Site.Rooms[i]; if (r.Health <= .005f || r.X > vx1 || r.X + r.W < vx0 || r.Y > vy1 || r.Y + r.H < vy0) continue; var l = decor[i]; float id = i + 1; float w = r.Lit ? flick[i] : 0;
                for (int j = 0; j < l.Length; j++)
                {
                    ref var d = ref l[j]; var tint = d.tint.linear; if (d.mesh == 1) { if (r.Health < .3f) continue; var g = LampColour.linear * (w * 2.6f); shades.Add(At(d.at.x, d.at.y, d.at.z, 0), Vector4.zero, Vector4.zero, new Vector4(tint.r, tint.g, tint.b, .3f), Vector4.zero, Vector4.zero, new Vector4(K_Plain, 0, id, 0), new Vector4(g.r * tint.r, g.g * tint.g, g.b * tint.b, 0)); count++; continue; }
                    float skin = d.layer + 32 * id; var glow = Vector4.zero; if (d.glow.a > 0) { glow.x = WindowLight.r; glow.y = WindowLight.g; glow.z = WindowLight.b; }
                    lining.Add(At(d.at.x, d.at.y, d.at.z, 0), new Vector4(d.half.x, d.half.y, d.half.z, d.layer), new Vector4(d.at.x, d.at.y, 0, 0), new Vector4(tint.r, tint.g, tint.b, .5f), Vector4.zero, Vector4.one * skin, new Vector4(d.kind, d.bevel, id, 0), glow); count++;
                }
            }
        }
        /// <summary>Daylight behind the back windows, linear. The lead moves it with the hour.</summary>
        public Color WindowLight = new Color(1.35f, .95f, .62f);
    }
}
