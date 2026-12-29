// Dust, chips, splinters, glass, sparks, spray, embers and feathers. Everything lives in fixed arrays and two meshes that are rewritten each frame: nothing is allocated while you play.
using System.Runtime.InteropServices;
using DBF.Sim;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace DBF.Game
{
    /// <summary>Fx.Make() once; Fx.Main.On(e) for every simulation event. Also Dust(), Sparks(), Splash(), Feathers(), Embers() by hand. Fx.LowFlashes and Fx.Quality from the settings.</summary>
    [DefaultExecutionOrder(400)]
    public sealed class Fx : MonoBehaviour
    {
        public static Fx Main { get; private set; } /// <summary>Pictures only: draw for this camera and no other.</summary>
        public static Camera Only; public bool LowFlashes { get; set; } int quality = 2; public int Quality { get => quality; set => quality = Mathf.Clamp(value, 0, 3); }
        /// <summary>Set by the game each frame if it likes: height of the rubble at x, so that dust rolls over the pile and chips land on it.</summary>
        public System.Func<float, float> Ground;
        /// <summary>Raised when something heavy lands: x and size 0..1. Birds, washing and the camera listen.</summary>
        public static event System.Action<float, float> Big;

        // ---------- dust
        const int MaxP = 900; struct Puff { public Vector3 P, V; public Color C; public float Age, Life, R0, R1, A, Spin, Rot, Heat, Rise, Drag, Seed; public byte Cell; public bool Roll; }
        readonly Puff[] puff = new Puff[MaxP]; int np; readonly int[] order = new int[MaxP]; readonly float[] key = new float[MaxP];
        [StructLayout(LayoutKind.Sequential)] struct DV { public Vector3 P; public Color32 C; public Vector4 U, K; }
        [StructLayout(LayoutKind.Sequential)] struct SV { public Vector3 P; public Color32 C; public Vector4 U; }
        NativeArray<DV> dv; NativeArray<SV> sv; Mesh dm, sm; Material dustMat, sparkMat;
        // ---------- sparks, drops, feathers
        const int MaxS = 1400; struct Bit { public Vector3 P, V; public Color C; public float Age, Life, Size, Glow, Len, G, Drag; public byte Kind; public bool Bounce; } readonly Bit[] bit = new Bit[MaxS]; int ns;
        // ---------- chips
        const int MaxC = 1536, Batch = 256; struct Chip { public Vector3 P, V, W; public Quaternion Q; public Vector3 S; public float Age, Life; public Vector4 C; public byte Kind; public bool Rest; } readonly Chip[] chip = new Chip[MaxC]; int nc, ring; Mesh[] lumps; Material chipMat, glassMat; readonly Matrix4x4[] mats = new Matrix4x4[Batch]; readonly Vector4[] cols = new Vector4[Batch]; MaterialPropertyBlock mpb;
        // ---------- dust that hangs in the beams (read by the air pass)
        struct Hang { public Vector3 P; public float R, K, Age, Life; } readonly Hang[] hang = new Hang[16]; readonly Vector4[] hp = new Vector4[16], hk = new Vector4[16];
        uint rng = 2463534242; float R() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xffffff) / 16777216f; } float R(float a, float b) => a + (b - a) * R();
        static readonly int Puffs = Shader.PropertyToID("_DbfPuffs"), PuffP = Shader.PropertyToID("_DbfPuff"), PuffK = Shader.PropertyToID("_DbfPuffK"), PuffC = Shader.PropertyToID("_DbfPuffCol"), ColId = Shader.PropertyToID("_Col");

        static readonly Color[] dustOf =
        {
            new Color(.50f, .27f, .18f), new Color(.72f, .68f, .62f), new Color(.50f, .38f, .25f), new Color(.55f, .53f, .50f), new Color(.34f, .29f, .26f), new Color(.70f, .74f, .76f),
            new Color(.36f, .36f, .39f), new Color(.60f, .55f, .46f), new Color(.52f, .44f, .36f), new Color(.30f, .22f, .18f), new Color(.74f, .71f, .68f), Color.gray,
        };
        static readonly Color[] chipOf =
        {
            new Color(.42f, .15f, .09f), new Color(.66f, .62f, .55f), new Color(.46f, .29f, .15f), new Color(.40f, .39f, .37f), new Color(.20f, .19f, .19f), new Color(.65f, .80f, .82f),
            new Color(.17f, .18f, .21f), new Color(.48f, .43f, .34f), new Color(.34f, .22f, .13f), new Color(.11f, .10f, .10f), new Color(.72f, .70f, .67f), Color.gray,
        };
        static readonly float[] dusty = { 1f, 1.35f, .45f, 1.1f, .18f, .10f, .7f, .95f, .35f, .2f, .8f, 0 };

        public static Fx Make(Transform parent = null) { if (Main) return Main; var g = new GameObject("Fx"); if (parent) g.transform.SetParent(parent, false); return g.AddComponent<Fx>().Init(); }
        Fx Init()
        {
            Main = this; if (dv.IsCreated) return this; dv = new NativeArray<DV>(MaxP * 4, Allocator.Persistent); sv = new NativeArray<SV>(MaxS * 4, Allocator.Persistent); dm = Quads(MaxP, true); sm = Quads(MaxS, false); mpb = new MaterialPropertyBlock();
            dustMat = new Material(Resources.Load<Shader>("DbfDust")) { hideFlags = HideFlags.DontSave }; dustMat.SetTexture("_A", Resources.Load<Texture2D>("DbfSmokeA")); dustMat.SetTexture("_B", Resources.Load<Texture2D>("DbfSmokeB")); sparkMat = new Material(Resources.Load<Shader>("DbfSpark")) { hideFlags = HideFlags.DontSave };
            chipMat = new Material(Resources.Load<Shader>("DbfChip")) { enableInstancing = true, hideFlags = HideFlags.DontSave }; glassMat = new Material(chipMat) { enableInstancing = true, hideFlags = HideFlags.DontSave }; glassMat.SetFloat("_Glass", 1); lumps = new[] { Lump(3), Lump(11), Splinter(), Sliver() }; return this;
        }
        void Awake() => Init();
        void OnDestroy() { if (dv.IsCreated) dv.Dispose(); if (sv.IsCreated) sv.Dispose(); foreach (var o in new Object[] { dm, sm, dustMat, sparkMat, chipMat, glassMat }) if (o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); } if (Main == this) Main = null; Shader.SetGlobalFloat(Puffs, 0); }
        static Mesh Quads(int n, bool two)
        {
            var m = new Mesh { hideFlags = HideFlags.DontSave }; m.MarkDynamic(); if (two) m.SetVertexBufferParams(n * 4, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4)); else m.SetVertexBufferParams(n * 4, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4));
            var ix = new ushort[n * 6]; for (int i = 0; i < n; i++) { int o = i * 6; int v = i * 4; ix[o] = (ushort)v; ix[o + 1] = (ushort)(v + 1); ix[o + 2] = (ushort)(v + 2); ix[o + 3] = (ushort)v; ix[o + 4] = (ushort)(v + 2); ix[o + 5] = (ushort)(v + 3); } m.SetIndexBufferParams(n * 6, IndexFormat.UInt16); m.SetIndexBufferData(ix, 0, 0, n * 6); m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000); return m;
        }
        static Mesh Lump(int seed)
        {
            var r = new System.Random(seed); var c = new Vector3[8]; for (int i = 0; i < 8; i++) c[i] = new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1) * .5f * (float)(.55 + .5 * r.NextDouble()); return Flat(c, new[] { 0, 2, 3, 1, 4, 5, 7, 6, 0, 4, 6, 2, 1, 3, 7, 5, 0, 1, 5, 4, 2, 6, 7, 3 });
        }
        static Mesh Splinter() { var c = new Vector3[8]; for (int i = 0; i < 8; i++) { float y = (i >> 1 & 1) * 2 - 1; float w = y > 0 ? .35f : 1; c[i] = new Vector3(((i & 1) * 2 - 1) * .5f * w, y * .5f + ((i & 1) == 0 ? .12f : -.05f) * y, ((i >> 2 & 1) * 2 - 1) * .5f * w); } return Flat(c, new[] { 0, 2, 3, 1, 4, 5, 7, 6, 0, 4, 6, 2, 1, 3, 7, 5, 0, 1, 5, 4, 2, 6, 7, 3 }); }
        static Mesh Sliver() { var m = new Mesh { hideFlags = HideFlags.DontSave }; m.vertices = new[] { new Vector3(-.5f, -.4f, 0), new Vector3(.45f, -.5f, 0), new Vector3(.1f, .55f, 0) }; m.normals = new[] { new Vector3(-.06f, 0, -1).normalized, new Vector3(.06f, 0, -1).normalized, new Vector3(0, .05f, -1).normalized }; m.triangles = new[] { 0, 2, 1 }; m.bounds = new Bounds(Vector3.zero, Vector3.one * 2); return m; }
        static Mesh Flat(Vector3[] c, int[] q) { var v = new Vector3[24]; var n = new Vector3[24]; var t = new int[36]; for (int f = 0; f < 6; f++) { for (int k = 0; k < 4; k++) v[f * 4 + k] = c[q[f * 4 + k]]; var a = Vector3.Cross(v[f * 4 + 1] - v[f * 4], v[f * 4 + 2] - v[f * 4]).normalized; for (int k = 0; k < 4; k++) n[f * 4 + k] = a; int o = f * 6, b = f * 4; t[o] = b; t[o + 1] = b + 1; t[o + 2] = b + 2; t[o + 3] = b; t[o + 4] = b + 2; t[o + 5] = b + 3; } return new Mesh { hideFlags = HideFlags.DontSave, vertices = v, normals = n, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 3) }; }

        // ---------- what the simulation says
        public void On(in SimEvent e)
        {
            int m = Mathf.Clamp((int)e.Mat, 0, 10); var p = new Vector3(e.X, e.Y, R(-1.2f, 1.2f)); var dir = new Vector3(e.Nx, e.Ny, 0);
            switch (e.Kind)
            {
                case Ev.Hit: { float s = Mathf.Clamp01(e.Mag / 12f); if (s < .03f) break; Dust(p, dustOf[m], (.6f + 2.2f * s) * dusty[m], .35f + .9f * s, dir * (1 + 3 * s), 2 + (int)(9 * s)); Chips(p, m, (int)(3 + 16 * s), 2 + 6 * s, dir); if (m == (int)Mat.Steel || m == (int)Mat.Iron) Sparks(p, 6 + (int)(26 * s), 4 + 7 * s, dir); break; }
                case Ev.Break: { float s = Mathf.Clamp01(Mathf.Sqrt(e.Mag) * .7f); Dust(p, dustOf[m], (.7f + 2.4f * s) * dusty[m], .4f + .9f * s, dir * .8f, 2 + (int)(8 * s)); Chips(p, m, 5 + (int)(18 * s), 2.2f + 3.5f * s, dir); if (e.Prop >= 0 || m == (int)Mat.Timber) Chips(p, (int)Mat.Timber, 5, 3, dir); break; }
                case Ev.Release: { float s = Mathf.Clamp01(Mathf.Log10(1 + e.Mag) / 2.2f); Dust(p, dustOf[m], (1 + 3 * s) * dusty[m], .6f + 1.4f * s, Vector3.down * .4f, 3 + (int)(12 * s), 1.2f + 4 * s); break; }
                case Ev.Creak: { int k = e.Mag > .6f ? 2 : R() < e.Mag ? 1 : 0; for (int i = 0; i < k; i++) Trickle(p + new Vector3(R(-.4f, .4f), 0, 0), dustOf[m]); break; }
                case Ev.Thud: { float s = Mathf.Clamp01(Mathf.Log10(1 + e.Mag) / 2.4f); if (s < .12f) break; Plume(e.X, e.Y, s, dustOf[m], dusty[m]); if (s > .35f) Chips(new Vector3(e.X, e.Y + .2f, -1.5f), m, (int)(26 * s), 3 + 5 * s, Vector3.up); break; }
                case Ev.Glass: Glass(p, 12 + (int)Mathf.Min(34, e.Mag * 16), dir); break;
                case Ev.PropBroken: Dust(p, dustOf[2], .8f, .5f, dir, 4); Chips(p, (int)Mat.Timber, 14, 3.6f, dir + Vector3.up); break;
                case Ev.PropFound: for (int i = 0; i < 26; i++) { float a = R(0, 6.283f); Spark(p + new Vector3(Mathf.Cos(a), Mathf.Sin(a), -2) * R(.2f, .7f), new Vector3(Mathf.Cos(a) * .7f, Mathf.Sin(a) * .7f + .5f, 0) * R(.3f, 1), new Color(1, .82f, .42f), R(.05f, .11f), 3.4f, R(.8f, 1.7f), -.15f, 1.6f, 0); } break;
                case Ev.Boom: { float s = Mathf.Clamp01(e.Mag / 7); Boom(p, Mathf.Max(1.5f, e.Mag), s); break; }
                case Ev.Thump: { for (int i = 0; i < 22; i++) { float x = R(-1, 1) * e.Mag; Puffer(new Vector3(e.X + x * .4f, .15f, R(-4, 2)), new Vector3(x * 1.8f, R(.2f, .8f), 0), dustOf[3], R(.3f, .5f), R(1.1f, 2), .5f, R(1.2f, 2.2f), true); } Big?.Invoke(e.X, .5f); break; }
                case Ev.Spark: Sparks(p, 14 + (int)Mathf.Min(40, e.Mag * 8), 5 + Mathf.Min(6, e.Mag), dir); break;
                case Ev.Catch: Dust(p, dustOf[4], .5f, .3f, Vector3.zero, 2); break;
                case Ev.PipeBurst: Place.Burst(e.X, Mathf.Max(e.Y, 0)); Splash(p, 40, 6); break;
                case Ev.RoomGone: Dust(p, dustOf[1], 2.2f, 1.1f, Vector3.down, 8, 2); Paper(p, 10); break;
                case Ev.Down: Big?.Invoke(e.X, 1); break;
                case Ev.Honk: Feathers(p, 7); break;
                case Ev.Fuse: Sparks(p, 3, 1.6f, Vector3.up); break;
                case Ev.Bell: Puffer(p, Vector3.zero, new Color(.7f, .65f, .5f), .6f, 3.2f, .12f, .8f, false); break;
            }
        }

        // ---------- by hand
        /// <summary>A burst of dust: how much (0..4), how big one puff starts, a push, how many, over how wide.</summary>
        public void Dust(Vector3 p, Color c, float amount, float size, Vector3 push, int n, float wide = .3f)
        {
            n = Scale(n); float a = Mathf.Clamp(amount * .30f, .04f, .85f); for (int i = 0; i < n; i++) { var o = new Vector3(R(-1, 1) * wide, R(-.5f, .5f) * wide, R(-1.3f, .9f)); var v = new Vector3(R(-1, 1), R(-.3f, .9f), R(-.7f, .3f)) * (.7f + size) + push * R(.3f, 1); Puffer(p + o, v, Vary(c), size * R(.45f, .8f), size * R(1.6f, 3), a * R(.6f, 1), R(1.6f, 3.6f) + size, false); }
        }
        /// <summary>Something big has landed. size 0 a puff .. 1 the street is gone for ten seconds.</summary>
        public void Plume(float x, float y, float size, Color c, float dust = 1)
        {
            float s = size, d = Mathf.Clamp(dust, .25f, 1.3f); int n = Scale((int)(5 + 60 * s * s * d)); float g = Ground != null ? Ground(x) : 0; y = Mathf.Max(y, g);
            for (int i = 0; i < n; i++)
            {
                float side = R(-1, 1), at = side * (.6f + 5 * s), z = R(-3.2f, 2.2f); var v = new Vector3(side * (1.5f + 8.5f * s) * R(.5f, 1.1f), R(.2f, 1) * (.8f + 3.6f * s) * (1 - Mathf.Abs(side) * .7f), -R(-.2f, 1) * (.3f + 4.2f * s * s)); Puffer(new Vector3(x + at * .5f, y + R(0, .4f + s), z), v, Vary(c), (.4f + 1.1f * s) * R(.6f, 1), (1.1f + 3.6f * s) * R(.8f, 1.35f), (.16f + .50f * Mathf.Sqrt(s)) * Mathf.Min(1, d + .2f) * R(.7f, 1), (1.8f + 6.5f * s) * R(.7f, 1.2f), true);
            }
            // a slow column that stands over the place
            int m = Scale((int)(18 * s * s * d)); for (int i = 0; i < m; i++) Puffer(new Vector3(x + R(-2, 2) * (1 + 2 * s), y + R(.3f, 2.5f) * s * 2, R(-1.5f, 2.5f)), new Vector3(R(-.6f, .6f), R(1.2f, 3.8f) * s, R(-.3f, .3f)), Vary(c), 1.2f * s + .3f, R(3, 5.5f) * s, .30f * R(.6f, 1), R(5, 9) * (.5f + s * .5f), false);
            if (s > .25f) Linger(new Vector3(x, y + 1 + 2.5f * s, -.5f), 4 + 11 * s, .035f + .09f * s * d, 7 + 14 * s, c); if (s > .3f) Big?.Invoke(x, s);
        }
        public void Boom(Vector3 p, float radius, float s)
        {
            float f = LowFlashes ? .25f : 1; Spark(p + Vector3.back * 2, Vector3.zero, new Color(1, .66f, .30f), radius * .9f, 9 * f, LowFlashes ? .30f : .12f, 0, 0, 0); for (int i = 0; i < Scale(18); i++) { var v = Ball() * radius * R(1.2f, 3.4f); Puffer(p + v * .06f, v, new Color(.16f, .14f, .13f), radius * .22f, radius * R(.5f, .9f), .75f, R(1.4f, 3), false, R(.6f, 1.5f) * f, 1.2f); }
            Sparks(p, 50, 9 + radius, Vector3.up * .4f); Plume(p.x, p.y, .35f + .35f * s, new Color(.42f, .38f, .34f), 1);
        }
        public void Trickle(Vector3 p, Color c) { Puffer(p, new Vector3(R(-.05f, .05f), -.7f, 0), Vary(c), .07f, .34f, .30f, 1.5f, false, 0, -.5f); Chips(p, 1, 1, .5f, Vector3.down); }
        public void Sparks(Vector3 p, int n, float speed, Vector3 dir) { n = Scale(n); for (int i = 0; i < n; i++) { var v = (Ball() + dir * .8f) * speed * R(.3f, 1); v.z = v.z * .5f - speed * .15f; float h = R(); Spark(p + Vector3.back * .9f, v, new Color(1, .50f + .3f * h, .16f + .3f * h * h), R(.018f, .035f), LowFlashes ? 3 : 8, R(.35f, 1.1f), 9.8f, .7f, .045f, true); } }
        public void Embers(Vector3 p, int n) { n = Scale(n); for (int i = 0; i < n; i++) Spark(p + Ball() * .5f, new Vector3(R(-.6f, .6f), R(.3f, 1.8f), R(-.5f, .2f)), new Color(1, .36f, .08f), R(.02f, .045f), 5, R(.8f, 2.4f), -1.1f, 1.4f, .01f); if (R() < .5f) Puffer(p, new Vector3(R(-.3f, .3f), 1.2f, 0), new Color(.10f, .09f, .085f), .25f, R(.8f, 1.5f), .28f, R(1.2f, 2.2f), false, .5f, 1); }
        public void Splash(Vector3 p, int n, float speed) { n = Scale(n); for (int i = 0; i < n; i++) Drop(p, new Vector3(R(-.4f, .4f), R(.5f, 1), R(-.35f, .1f)) * speed * R(.6f, 1), R(.025f, .07f)); for (int i = 0; i < n / 6; i++) Puffer(p, new Vector3(R(-.7f, .7f), R(.3f, 1) * speed * .4f, -.2f), new Color(.8f, .86f, .9f), .2f, R(.7f, 1.3f), .22f, R(.5f, 1.1f), false); }
        public void Feathers(Vector3 p, int n) { for (int i = 0; i < n; i++) Leaf(p + Ball() * .3f, new Vector3(R(-1.4f, 1.4f), R(.5f, 2.2f), R(-.8f, .1f)), new Color(.92f, .91f, .88f), R(.09f, .16f), 2, R(2.5f, 4.5f)); }
        public void Paper(Vector3 p, int n) { for (int i = 0; i < n; i++) Leaf(p + new Vector3(R(-1, 1), R(-.6f, .8f), R(-1, .5f)), new Vector3(R(-1, 1), R(0, 1.6f), R(-.8f, .1f)), Color.Lerp(new Color(.75f, .70f, .55f), new Color(.45f, .55f, .45f), R()), R(.07f, .14f), 3, R(2, 4)); }
        /// <summary>One leaf or feather that flutters down. kind 2 feather, 3 leaf.</summary>
        public void Leaf(Vector3 p, Vector3 v, Color c, float size, byte kind, float life) { if (ns >= MaxS) return; ref var b = ref bit[ns++]; b = new Bit { P = p, V = v, C = c, Size = size, Life = life, Kind = kind, G = 1.1f, Drag = 1.8f, Glow = R(0, 6.28f), Len = 0 }; }
        public void Glass(Vector3 p, int n, Vector3 dir) { n = Scale(n); for (int i = 0; i < n; i++) Add(p + new Vector3(R(-.5f, .5f), R(-.6f, .6f), R(-.6f, .4f)), (Ball() * 1.8f + dir * 1.5f + Vector3.back * R(0, 1.6f)) * R(.5f, 1.4f), Vector3.one * R(.05f, .17f), 3, new Vector4(.55f, .72f, .74f, R()), R(4, 9)); }
        public void Chips(Vector3 p, int mat, int n, float speed, Vector3 dir)
        {
            if (mat == (int)Mat.Glass) { Glass(p, n, dir); return; } n = Scale(n); var c = chipOf[Mathf.Clamp(mat, 0, 10)]; bool wood = mat == (int)Mat.Timber || mat == (int)Mat.Prop; for (int i = 0; i < n; i++) { float s = R() * R(); float z = .035f + .13f * s; var k = c * R(.65f, 1.25f); if (mat == 0 && R() < .25f) k = new Color(.52f, .49f, .44f); Add(p + Ball() * .25f, (Ball() + dir * .7f + Vector3.up * .3f + Vector3.back * .25f) * speed * R(.3f, 1), wood ? new Vector3(z * .35f, z * R(2, 5), z * .3f) : new Vector3(z * R(.7f, 1.4f), z * R(.6f, 1), z), (byte)(wood ? 2 : R() < .5f ? 0 : 1), new Vector4(k.r, k.g, k.b, R()), R(5, 14)); }
        }
        /// <summary>Haze that hangs and shows the light beams for a while.</summary>
        public void Linger(Vector3 p, float r, float k, float life, Color c) { int w = 0; float least = 9e9f; for (int i = 0; i < 16; i++) { float v = hang[i].Life <= 0 ? -1 : hang[i].K * (1 - hang[i].Age / hang[i].Life); if (v < least) { least = v; w = i; } } hang[w] = new Hang { P = p, R = r, K = k, Life = life }; Shader.SetGlobalVector(PuffC, Color.Lerp(c, new Color(.75f, .70f, .62f), .45f)); }
        /// <summary>Drops of the burst main and of anything thrown into water.</summary>
        public void Drop(Vector3 p, Vector3 v, float size) { if (ns >= MaxS) return; bit[ns++] = new Bit { P = p, V = v, C = new Color(.86f, .95f, 1, .8f), Size = size, Life = R(.7f, 1.6f), Kind = 1, G = 9.8f, Drag = .25f, Len = .035f, Glow = 1 }; }
        public void Clear() { np = ns = nc = 0; for (int i = 0; i < 16; i++) hang[i].Life = 0; }

        int Scale(int n) { float f = quality switch { 0 => .4f, 1 => .65f, 2 => 1, _ => 1.35f }; return Mathf.Max(1, Mathf.RoundToInt(n * f)); }
        Vector3 Ball() { float a = R(0, 6.2832f), u = R(-1, 1), s = Mathf.Sqrt(1 - u * u); return new Vector3(Mathf.Cos(a) * s, u, Mathf.Sin(a) * s); } Color Vary(Color c) { float k = R(.86f, 1.12f); return new Color(c.r * k, c.g * k, c.b * k); }
        public void Puffer(Vector3 p, Vector3 v, Color c, float r0, float r1, float a, float life, bool roll, float heat = 0, float rise = .12f)
        {
            int cap = quality == 0 ? 220 : quality == 1 ? 420 : MaxP; int i; if (np < cap) i = np++; else { i = (int)(R() * cap); if (puff[i].Age < puff[i].Life * .5f && a < .4f) return; } puff[i] = new Puff { P = p, V = v, C = c, R0 = r0, R1 = r1, A = a, Life = life, Rot = R(-.7f, .7f), Spin = R(-.35f, .35f), Heat = heat, Rise = rise, Drag = roll ? .85f : 1.7f, Cell = (byte)(R() * (a < .2f ? 16 : 12)), Seed = R(0, 10), Roll = roll };
        }
        void Spark(Vector3 p, Vector3 v, Color c, float size, float glow, float life, float g, float drag, float len, bool bounce = false) { if (ns >= MaxS) return; bit[ns++] = new Bit { P = p, V = v, C = c, Size = size, Glow = glow, Life = life, G = g, Drag = drag, Len = len, Bounce = bounce }; }
        void Add(Vector3 p, Vector3 v, Vector3 s, byte kind, Vector4 c, float life) { int cap = quality == 0 ? 256 : quality == 1 ? 640 : MaxC; int i = nc < cap ? nc++ : ring++ % cap; chip[i] = new Chip { P = p, V = v, W = Ball() * R(4, 16), Q = Quaternion.Euler(R(0, 360), R(0, 360), 0), S = s, Kind = kind, C = c, Life = life }; }

        // ---------- moving on
        /// <summary>One frame: move on and draw.</summary>
        public void Tick(float dt, Camera eye) { Step(dt); Draw(eye); }
        float Floor(float x) => Ground != null ? Mathf.Max(0, Ground(x)) : 0;
        public void Step(float dt)
        {
            dt = Mathf.Min(dt, .05f); if (dt <= 0) return; float wind = .25f + .5f * Shader.GetGlobalVector("_DbfWind").x;
            for (int i = 0; i < np; i++)
            {
                ref var p = ref puff[i]; p.Age += dt; if (p.Age >= p.Life) { puff[i] = puff[--np]; i--; continue; } float t = p.Age / p.Life, r = Rad(p, t); float k = Mathf.Exp(-p.Drag * dt); p.V.x = p.V.x * k + wind * dt * .35f; p.V.z *= k; p.V.y = p.V.y * k + (p.Rise - (p.Roll ? .35f * (1 - t) : 0)) * dt; p.P += p.V * dt; float f = Floor(p.P.x) + r * (p.Roll ? .32f : .22f); if (p.P.y < f) { p.P.y = Mathf.Lerp(p.P.y, f, Mathf.Min(1, dt * 8)); if (p.V.y < 0) { p.V.x += Mathf.Sign(p.V.x) * -p.V.y * .4f; p.V.y *= -.08f; } } p.Rot += p.Spin * dt * (1 - t); if (p.P.z < -15) p.V.z *= k;
            }
            for (int i = 0; i < ns; i++)
            {
                ref var b = ref bit[i]; b.Age += dt; if (b.Age >= b.Life) { bit[i] = bit[--ns]; i--; continue; } float k = Mathf.Exp(-b.Drag * dt); b.V *= k; b.V.y -= b.G * dt; if (b.Kind >= 2) { b.V.x += Mathf.Sin(b.Age * 4 + b.Glow) * 1.6f * dt + wind * dt; b.Len += dt * (2.2f + Mathf.Sin(b.Glow)); } b.P += b.V * dt; float f = Floor(b.P.x) + .03f; if (b.P.y < f) { if (b.Bounce) { b.P.y = f; b.V.y = Mathf.Abs(b.V.y) * .42f; b.V.x *= .7f; } else if (b.Kind == 1) { b.Life = 0; if (R() < .12f) Puffer(new Vector3(b.P.x, f + .05f, b.P.z), new Vector3(0, .3f, 0), new Color(.8f, .86f, .9f), .05f, .25f, .22f, .35f, false); } else if (b.Kind >= 2) { b.P.y = f; b.V = Vector3.zero; } }
            }
            for (int i = 0; i < nc; i++)
            {
                ref var c = ref chip[i]; c.Age += dt; if (c.Age >= c.Life) { chip[i] = chip[--nc]; i--; continue; } if (c.Rest) continue; c.V.y -= 9.81f * dt; c.P += c.V * dt; float w = c.W.magnitude; if (w > .01f) c.Q = Quaternion.AngleAxis(w * dt * 57.3f, c.W / w) * c.Q; float f = Floor(c.P.x) + c.S.y * .3f; if (c.P.y < f) { c.P.y = f; if (c.V.y < -.6f) { c.V.y *= -R(.16f, .38f); c.V.x *= .62f; c.V.z *= .62f; c.W *= .55f; } else { c.Rest = true; } }
            }
            int h = 0; for (int i = 0; i < 16; i++) { ref var q = ref hang[i]; if (q.Life <= 0) continue; q.Age += dt; if (q.Age >= q.Life) { q.Life = 0; continue; } float t = q.Age / q.Life; q.P.y += dt * .12f; q.P.x += wind * dt * .3f; hp[h] = q.P; hp[h].w = q.R * (.55f + .6f * Mathf.Sqrt(t)); hk[h].x = q.K * Mathf.Min(1, t * 9) * (1 - t) * (1 - t); h++; } Shader.SetGlobalVectorArray(PuffP, hp); Shader.SetGlobalVectorArray(PuffK, hk); Shader.SetGlobalFloat(Puffs, Mathf.Min(h, quality == 0 ? 0 : quality == 1 ? 5 : 16));
        }
        static float Rad(in Puff p, float t) => Mathf.Lerp(p.R0, p.R1, 1 - (1 - t) * (1 - t) * (1 - t));
        static Color32 Pack(Color c, float a) => new Color32((byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255), (byte)(Mathf.Clamp01(a) * 255));
        public void Draw(Camera eye)
        {
            if (!eye) return; var et = eye.transform; Vector3 right = et.right, up = et.up, at = et.position, fwd = et.forward; const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontResetBoneBounds | MeshUpdateFlags.DontNotifyMeshUsers;
            if (np > 0)
            {
                for (int i = 0; i < np; i++) { order[i] = i; key[i] = -Vector3.Dot(puff[i].P - at, fwd); } System.Array.Sort(key, order, 0, np);
                for (int j = 0; j < np; j++)
                {
                    ref var p = ref puff[order[j]]; float t = p.Age / p.Life, r = Rad(p, t) * 1.25f, c = Mathf.Cos(p.Rot), s = Mathf.Sin(p.Rot), a = p.A * Mathf.Min(1, p.Age * 9) * Mathf.Pow(1 - t, 1.15f); Vector3 x = (right * c + up * s) * r, y = (up * c - right * s) * r; float u = (p.Cell % 4) * .25f, v = 1 - (p.Cell / 4 + 1) * .25f; var q = Pack(p.C, a); var kk = new Vector4(r, p.Heat * Mathf.Clamp01(1 - t * 3.2f), t * t * .75f, p.Seed); int o = j * 4;
                    dv[o] = new DV { P = p.P - x - y, C = q, U = new Vector4(u, v, c, s), K = kk }; dv[o + 1] = new DV { P = p.P - x + y, C = q, U = new Vector4(u, v + .25f, c, s), K = kk }; dv[o + 2] = new DV { P = p.P + x + y, C = q, U = new Vector4(u + .25f, v + .25f, c, s), K = kk }; dv[o + 3] = new DV { P = p.P + x - y, C = q, U = new Vector4(u + .25f, v, c, s), K = kk };
                }
                dm.SetVertexBufferData(dv, 0, 0, np * 4, 0, quiet); dm.SetSubMesh(0, new SubMeshDescriptor(0, np * 6), quiet); Graphics.RenderMesh(new RenderParams(dustMat) { camera = Only, worldBounds = new Bounds(at, Vector3.one * 4000), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = 0 }, dm, 0, Matrix4x4.identity);
            }
            if (ns > 0)
            {
                for (int j = 0; j < ns; j++)
                {
                    ref var b = ref bit[j]; float t = b.Age / b.Life; Vector3 x, y; float size = b.Size; if (b.Kind >= 2) { float f = b.Len; Vector3 a1 = right * Mathf.Cos(f) + up * Mathf.Sin(f * .7f) * .6f, a2 = Vector3.Cross(a1.normalized, fwd); x = a1.normalized * size; y = a2 * size * Mathf.Lerp(.35f, 1, Mathf.Abs(Mathf.Sin(f * 1.3f))); } else if (b.Len > 0) { var v = b.V - fwd * Vector3.Dot(b.V, fwd); float sp = v.magnitude; x = sp > .01f ? v / sp : up; y = Vector3.Cross(x, fwd) * size; x *= size + sp * b.Len * .5f; } else { x = right * size; y = up * size; }
                    float fade = b.Kind == 0 ? (1 - t) * (1 - t) : Mathf.Min(1, (1 - t) * 4); var q = Pack(b.C, b.Kind == 0 ? 0 : b.C.a * fade); int o = j * 4; float g = b.Kind == 0 ? b.Glow * fade : 1; sv[o] = new SV { P = b.P - x - y, C = q, U = new Vector4(0, 0, b.Kind, g) }; sv[o + 1] = new SV { P = b.P - x + y, C = q, U = new Vector4(0, 1, b.Kind, g) }; sv[o + 2] = new SV { P = b.P + x + y, C = q, U = new Vector4(1, 1, b.Kind, g) }; sv[o + 3] = new SV { P = b.P + x - y, C = q, U = new Vector4(1, 0, b.Kind, g) };
                }
                sm.SetVertexBufferData(sv, 0, 0, ns * 4, 0, quiet); sm.SetSubMesh(0, new SubMeshDescriptor(0, ns * 6), quiet); Graphics.RenderMesh(new RenderParams(sparkMat) { camera = Only, worldBounds = new Bounds(at, Vector3.one * 4000), shadowCastingMode = ShadowCastingMode.Off, layer = 0 }, sm, 0, Matrix4x4.identity);
            }
            for (int k = 0; k < 4; k++)
            {
                int n = 0; for (int i = 0; i < nc; i++) { ref var c = ref chip[i]; if (c.Kind != k) continue; float f = Mathf.Clamp01((c.Life - c.Age) * 1.5f); mats[n] = Matrix4x4.TRS(c.P, c.Q, c.S * f); cols[n] = c.C; if (++n == Batch) { Flush(k, n, at); n = 0; } } if (n > 0) Flush(k, n, at);
            }
        }
        void Flush(int k, int n, Vector3 at) { mpb.Clear(); mpb.SetVectorArray(ColId, cols); Graphics.RenderMeshInstanced(new RenderParams(k == 3 ? glassMat : chipMat) { camera = Only, matProps = mpb, worldBounds = new Bounds(at, Vector3.one * 4000), shadowCastingMode = k == 3 || quality < 2 ? ShadowCastingMode.Off : ShadowCastingMode.On, receiveShadows = true, layer = 0 }, lumps[k], 0, mats, n); }
        /// <summary>Living puffs, bits and chips, for the profiler page and tests.</summary>
        public (int, int, int) Alive => (np, ns, nc);
    }
}
