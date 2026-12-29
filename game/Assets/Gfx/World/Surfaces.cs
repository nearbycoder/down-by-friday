using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace DBF.Game
{
    /// <summary>The materials on DBF/World, ready to use.</summary>
    public static class WorldMaterial
    {
        /// <summary>For meshes from Models.Get. Per object: _Tint (linear rgb), _Glow (rgb), _Kind.z (room + 1).</summary>
        public static Material Model { get { Surfaces.Bind(); return Surfaces.Model; } }
        /// <summary>For PieceMesh boxes: _Size, _Rest, _Skin4, _Kind as in DBFWorld.hlsl.</summary>
        public static Material Block { get { Surfaces.Bind(); return Surfaces.Block; } }
        public static Material Pane { get { Surfaces.Bind(); return Surfaces.Pane; } }
    }

    /// <summary>The 32 surfaces of the game as three texture arrays, handed to every shader as globals. Resources/Surfaces holds the baked ones; plain stand-ins are drawn in code if they are missing.</summary>
    public static class Surfaces
    {
        public static readonly string[] Names = { "brick_red", "brick_stock", "brick_white", "plaster", "timber_raw", "timber_varnish", "timber_paint", "concrete", "concrete_wet", "steel_paint", "steel_rust", "steel_bare", "iron_cast", "brass", "slate", "tile_clay", "stone", "marble", "enamel", "glass", "fabric", "leather", "rubber", "paper", "wall_floral", "wall_stripe", "wall_damask", "wall_nursery", "wall_tile", "asphalt", "earth", "foliage" };
        public const int BrickRed = 0, BrickStock = 1, BrickWhite = 2, Plaster = 3, TimberRaw = 4, TimberVarnish = 5, TimberPaint = 6, Concrete = 7, ConcreteWet = 8, SteelPaint = 9, SteelRust = 10, SteelBare = 11, IronCast = 12, Brass = 13, Slate = 14, TileClay = 15, Stone = 16, Marble = 17, Enamel = 18, Glass = 19, Fabric = 20, Leather = 21, Rubber = 22, Paper = 23, Floral = 24, Stripe = 25, Damask = 26, Nursery = 27, WallTile = 28, Asphalt = 29, Earth = 30, Foliage = 31;
        public static readonly int A = Shader.PropertyToID("_Albedo"), N = Shader.PropertyToID("_Normal"), M = Shader.PropertyToID("_Mask");
        static Texture2DArray a, n, m; static Shader shader; static Material model, block, panel, glass;
        public static bool Baked { get; private set; }
        public static int Layer(string name) => Mathf.Max(0, Array.IndexOf(Names, name));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { a = n = m = null; model = block = panel = glass = null; shader = null; Baked = false; }

        /// <summary>Loads and binds. Safe to call often. Also switches all twelve techniques on when nobody has said otherwise.</summary>
        public static void Bind()
        {
            if (!a || !n || !m)
            {
                foreach (var t in Resources.LoadAll<Texture2DArray>("Surfaces")) { var s = t.name.ToLowerInvariant(); if (s.Contains("albedo")) a = t; else if (s.Contains("normal")) n = t; else if (s.Contains("mask")) m = t; }
                Baked = a && n && m; if (!Baked) Draw();
            }
            Shader.SetGlobalTexture(A, a); Shader.SetGlobalTexture(N, n); Shader.SetGlobalTexture(M, m);
            if (Shader.GetGlobalVector(Lab.A) == Vector4.zero && Shader.GetGlobalVector(Lab.B) == Vector4.zero && Shader.GetGlobalVector(Lab.C) == Vector4.zero) Lab.Push(null);
        }
        public static void Use(Texture2DArray albedo, Texture2DArray normal, Texture2DArray mask) { a = albedo; n = normal; m = mask; foreach (var t in new[] { a, n, m }) t.hideFlags = HideFlags.HideAndDontSave; Baked = true; Bind(); }

        static Shader World => shader ? shader : shader = Resources.Load<Shader>("DBFWorld");
        static Material Make(string key) { var x = new Material(World) { name = "World " + key, enableInstancing = true, hideFlags = HideFlags.DontSave }; if (key.Length > 0) x.EnableKeyword(key); return x; }
        /// <summary>For meshes from the model importer: crane, props, street, yard. Tint per object with _Tint (rgb), glow with _Glow, room light with _Kind.z.</summary>
        public static Material Model => model ? model : model = Make("");
        public static Material Block => block ? block : block = Make("DBF_BLOCK");
        public static Material Panel { get { if (!panel) { panel = Make("DBF_PANEL"); panel.renderQueue = (int)RenderQueue.AlphaTest; } return panel; } }
        public static Material Pane { get { if (!glass) { glass = Make("DBF_GLASS"); glass.SetFloat("_Src", (float)BlendMode.One); glass.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha); glass.SetFloat("_ZW", 0); glass.renderQueue = (int)RenderQueue.Transparent - 50; glass.SetShaderPassEnabled("ShadowCaster", false); glass.SetShaderPassEnabled("DepthOnly", false); glass.SetShaderPassEnabled("DepthNormals", false); } return glass; } }

        // ---------- stand-ins, only ever seen before the real ones are baked
        static float H(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777215f; } }
        static float Val(float u, float v, int k, int s) { float x = u * k, y = v * k; int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); x -= i; y -= j; x = x * x * (3 - 2 * x); y = y * y * (3 - 2 * y); int W(int q) => ((q % k) + k) % k; return Mathf.Lerp(Mathf.Lerp(H(W(i), W(j), s), H(W(i + 1), W(j), s), x), Mathf.Lerp(H(W(i), W(j + 1), s), H(W(i + 1), W(j + 1), s), x), y); }
        static float Fbm(float u, float v, int k, int s) { float r = 0, g = .5f; for (int i = 0; i < 4; i++) { r += g * Val(u, v, k, s + i); g *= .5f; k *= 2; } return r / .94f; }
        static readonly Color[] tone = { new(.45f,.19f,.12f), new(.58f,.46f,.30f), new(.72f,.69f,.63f), new(.78f,.76f,.72f), new(.47f,.33f,.20f), new(.34f,.18f,.09f), new(.80f,.79f,.76f), new(.50f,.49f,.46f), new(.30f,.30f,.29f), new(.75f,.75f,.75f), new(.33f,.16f,.08f), new(.56f,.57f,.58f), new(.12f,.12f,.13f), new(.78f,.56f,.24f), new(.20f,.23f,.27f), new(.56f,.25f,.14f), new(.60f,.55f,.46f), new(.82f,.80f,.77f), new(.88f,.88f,.86f), new(.30f,.42f,.40f), new(.70f,.68f,.66f), new(.60f,.50f,.42f), new(.10f,.10f,.10f), new(.88f,.85f,.78f), new(.68f,.60f,.48f), new(.62f,.66f,.58f), new(.42f,.20f,.18f), new(.62f,.72f,.76f), new(.80f,.84f,.82f), new(.13f,.13f,.14f), new(.24f,.17f,.11f), new(.20f,.34f,.10f) };
        static void Draw()
        {
            const int S = 128; a = new Texture2DArray(S, S, 32, TextureFormat.RGBA32, true, false); n = new Texture2DArray(S, S, 32, TextureFormat.RGBA32, true, true); m = new Texture2DArray(S, S, 32, TextureFormat.RGBA32, true, true); var ca = new Color32[S * S]; var cn = new Color32[S * S]; var cm = new Color32[S * S]; var h = new float[S * S];
            for (int k = 0; k < 32; k++)
            {
                for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S, v = y / (float)S, f = Fbm(u, v, 5, k * 11), hh = f, t = .8f + .4f * f; var c = tone[k]; float r = .8f;
                    if (k < 3) { float ry = v * 20; int row = (int)ry; float bx = u * 7 + (row & 1) * .5f; int col = (int)bx % 7; float ex = Mathf.Min(bx - (int)bx, 1 - (bx - (int)bx)) * .21f, ey = Mathf.Min(ry - row, 1 - (ry - row)) * .075f; float mort = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.003f, .009f, Mathf.Min(ex, ey))); c = Color.Lerp(new Color(.58f, .54f, .48f), c * (.7f + .6f * H(col, row, k)), mort); hh = mort * .7f + f * .3f; }
                    else if (k is 4 or 5 or 6) { float g = Val(u * 1f, v, 4, 9) * .4f + H(0, (int)(v * 64), 5) * .35f + f * .25f; hh = g; t = .7f + .5f * g; r = k == 5 ? .35f : .75f; }
                    else if (k is 14 or 15) { float ry = v * 8; int row = (int)ry; hh = 1 - (ry - row); t = .6f + .5f * H((int)(u * 6 + (row & 1) * .5f), row, k) * hh + .2f * f; r = .5f; }
                    else if (k is 24 or 26 or 27) { float q = Mathf.Sin(u * 25.13f) * Mathf.Sin(v * 25.13f); t *= q > .35f ? .72f : 1; } else if (k == 25) t *= Mathf.Repeat(u * 8, 1) > .5f ? .80f : 1; else if (k == 28) { float e = Mathf.Min(Mathf.Min(Mathf.Repeat(u * 8, 1), 1 - Mathf.Repeat(u * 8, 1)), Mathf.Min(Mathf.Repeat(v * 8, 1), 1 - Mathf.Repeat(v * 8, 1))); hh = Mathf.Min(e * 12, 1); t = .55f + .45f * hh; r = .15f; }
                    if (k is 9 or 11 or 12 or 13 or 18 or 19) r = .35f + .2f * f; int i = y * S + x; c *= t; c.a = 1; ca[i] = c.gamma; h[i] = hh; cm[i] = new Color(r, Mathf.Clamp01(.55f + .6f * hh), hh, k is >= 10 and <= 13 ? 1 : k is 20 or 23 or 31 ? .6f : 0);
                }
                for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float dx = h[y * S + (x + 1) % S] - h[y * S + (x + S - 1) % S], dy = h[(y + 1) % S * S + x] - h[(y + S - 1) % S * S + x]; var v = new Vector3(-dx * 1.6f, -dy * 1.6f, 1).normalized; cn[y * S + x] = new Color(v.x * .5f + .5f, v.y * .5f + .5f, v.z * .5f + .5f, 1); }
                a.SetPixels32(ca, k); n.SetPixels32(cn, k); m.SetPixels32(cm, k);
            }
            foreach (var t in new[] { a, n, m }) { t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 4; t.Apply(true, true); t.hideFlags = HideFlags.DontSave; }
        }
    }
}
