using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kit.EditorTools
{
    /// <summary>Makes what the graphics library stands on: baked noise and surface maps and Resources/KitGfx. Kit.EditorTools.Setup.Run calls it. Safe to run again: tools/unity.sh Kit.EditorTools.GfxSetup.Run</summary>
    public static class GfxSetup
    {
        const string Dir = "Assets/Kit", Tex = Dir + "/Textures";
        [InitializeOnLoadMethod] static void Live() => EditorApplication.delayCall += () => { if (!Application.isPlaying && Resources.Load<GfxRefs>("KitGfx") is { Noise: not null }) Gfx.Bind(); };

        [SetupStep(10), MenuItem("Kit/Graphics/Set up")]
        public static void Run()
        {
            foreach (var d in new[] { Tex, Dir + "/Resources" }) Directory.CreateDirectory(d); Bake(); AssetDatabase.Refresh(); Import(); Refs(); Always(); AssetDatabase.SaveAssets(); Gfx.Bind(); Debug.Log("KIT graphics set up");
        }
        static T Asset<T>(string path, Func<T> make) where T : UnityEngine.Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) { a = make(); AssetDatabase.CreateAsset(a, path); } return a; }

        // ---------- noise that tiles, and eight surfaces cut out of it
        static float H(int x, int y, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777215f; } }
        static int W(int a, int n) => ((a % n) + n) % n;
        static float Val(float u, float v, int n, int s) { float x = u * n, y = v * n; int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); x -= i; y -= j; x = x * x * x * (x * (x * 6 - 15) + 10); y = y * y * y * (y * (y * 6 - 15) + 10); int a = W(i, n), b = W(i + 1, n), c = W(j, n), d = W(j + 1, n); return Mathf.Lerp(Mathf.Lerp(H(a, c, s), H(b, c, s), x), Mathf.Lerp(H(a, d, s), H(b, d, s), x), y); }
        static float Fbm(float u, float v, int n, int s, int oct = 6, float gain = .5f) { float r = 0, a = 1, w = 0; for (int i = 0; i < oct; i++) { r += a * Val(u, v, n, s + i * 17); w += a; a *= gain; n *= 2; } return r / w; }
        static float Ridge(float u, float v, int n, int s, int oct = 5) { float r = 0, a = 1, w = 0; for (int i = 0; i < oct; i++) { r += a * (1 - Mathf.Abs(Val(u, v, n, s + i * 13) * 2 - 1)); w += a; a *= .5f; n *= 2; } return r / w; }
        // distance to the nearest cell, distance to the edge between cells, and which cell
        static Vector3 Cell(float u, float v, int n, int s) { float x = u * n, y = v * n, a = 9, b = 9, id = 0; int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); for (int q = -1; q <= 1; q++) for (int p = -1; p <= 1; p++) { int I = W(i + p, n), J = W(j + q, n); float dx = i + p + H(I, J, s) - x, dy = j + q + H(I, J, s + 5) - y, d = Mathf.Sqrt(dx * dx + dy * dy); if (d < a) { b = a; a = d; id = H(I, J, s + 9); } else if (d < b) b = d; } return new Vector3(a, b - a, id); }
        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        /// <summary>height, roughness 0..1</summary>
        static Vector2 Surf(int k, float u, float v)
        {
            switch (k)
            {
                case 0: { float w = Fbm(u, v, 4, 1) * .12f; var c = Cell(u + w, v + w, 5, 3); var c2 = Cell(u - w, v + w, 13, 8); float h = c.z * .30f + S(0, .10f, c.y) * .22f + S(0, .12f, c2.y) * .08f + Fbm(u, v, 8, 21, 7, .58f) * .55f; return new(h, .72f + .28f * Fbm(u, v, 16, 4)); }
                case 1: { float plank = Mathf.Floor(v * 4), f = v * 4 - plank; float o = H((int)plank, 3, 5); float g = Val(u + o, v, 6, 7) * .5f + Fbm(u + o, v, 3, 31) * .5f; float ring = Mathf.Abs(Mathf.Sin((g * 9 + f * 5) * Mathf.PI)); float fib = Fib(u + o, v); float gap = S(0, .035f, f) * S(1, .965f, f); return new(gap * (.55f + .18f * ring + .30f * fib), .55f + .35f * ring * fib + .2f * (1 - gap)); }
                case 2: { float sc = Fib(u, v); float d = Fbm(u, v, 5, 41); float pit = S(.62f, .72f, Fbm(u, v, 40, 43, 3)); return new(.5f + .05f * sc + .10f * d - .25f * pit * S(.5f, .7f, d), Mathf.Clamp01(.35f + .3f * d + .25f * sc + .5f * pit * S(.5f, .65f, d))); }
                case 3: { float h = Fbm(u, v, 4, 51, 4) * .6f + Fbm(u, v, 64, 53, 3) * .22f; return new(h, .7f + .3f * Fbm(u, v, 90, 55, 2)); }
                case 4: { float row = Mathf.Floor(v * 8), f = v * 8 - row, x = u * 4 + (row % 2) * .5f, col = Mathf.Floor(x), g = x - col; float e = .012f * (Fbm(u, v, 24, 61, 3) - .5f); float m = S(.03f + e, .085f + e, Mathf.Min(f, 1 - f)) * S(.015f + e, .045f + e, Mathf.Min(g, 1 - g)); float id = H(W((int)col, 4), (int)row, 63); return new(m * (.6f + .18f * id + .22f * Fbm(u, v, 24, 65)) + (1 - m) * .12f * Fbm(u, v, 60, 67, 3), .75f + .25f * (1 - m) - .2f * id); }
                case 5: { var c = Cell(u, v, 18, 71); var c2 = Cell(u, v, 41, 73); float st = Mathf.Max(0, 1 - c.x * 2.1f) * S(.55f, .75f, c.z) * .55f, st2 = Mathf.Max(0, 1 - c2.x * 2.2f) * S(.4f, .6f, c2.z) * .25f; return new(Fbm(u, v, 6, 75, 7, .6f) * .5f + st + st2, .95f - .3f * (st > .1f ? 1 : 0)); }
                case 6: { float t = Fbm(u, v, 5, 81, 6, .55f); float cr = S(.0f, .035f, Cell(u + t * .08f, v + t * .06f, 3, 83).y); return new(t * .45f + .4f * Mathf.Lerp(1, cr, S(.45f, .6f, Fbm(u, v, 3, 85))), .85f + .15f * t); }
                default: { float w = Fbm(u, v, 5, 91) * .16f; var c = Cell(u * 1f + w, v + w, 7, 93); var cc = Cell(u + w, (v * .5f + w), 14, 95); float r = S(0, .22f, c.y) * .5f + S(0, .3f, cc.y) * .25f; return new(r + Fbm(u, v, 20, 97) * .25f, .9f); }
            }
        }
        static float Fib(float u, float v) { float s = 0, a = .6f; int nx = 3, ny = 64; for (int i = 0; i < 3; i++) { float x = u * nx, y = v * ny; int p = Mathf.FloorToInt(x), q = Mathf.FloorToInt(y); x -= p; y -= q; x = x * x * (3 - 2 * x); y = y * y * (3 - 2 * y); s += a * Mathf.Lerp(Mathf.Lerp(H(W(p, nx), W(q, ny), 7 + i), H(W(p + 1, nx), W(q, ny), 7 + i), x), Mathf.Lerp(H(W(p, nx), W(q + 1, ny), 7 + i), H(W(p + 1, nx), W(q + 1, ny), 7 + i), x), y); a *= .5f; nx *= 2; ny *= 2; } return s; }
        static void Save(string path, Color32[] p, int n) { var t = new Texture2D(n, n, TextureFormat.RGBA32, false, true); t.SetPixels32(p); File.WriteAllBytes(path, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t); }
        static byte B(float x) => (byte)Mathf.Clamp(Mathf.RoundToInt(x * 255), 0, 255);
        static void Bake()
        {
            const int N = 512; if (!File.Exists(Tex + "/Noise.png")) { var h = new float[N * N]; var g = new float[N * N]; Parallel.For(0, N, y => { for (int x = 0; x < N; x++) { float u = x / (float)N, v = y / (float)N; h[y * N + x] = Mathf.Clamp01((Fbm(u, v, 4, 101, 7, .52f) - .5f) * 1.9f + .5f); g[y * N + x] = Mathf.Clamp01((Ridge(u, v, 10, 151) - .5f) * 1.5f + .45f); } }); var c = new Color32[N * N]; Parallel.For(0, N, y => { for (int x = 0; x < N; x++) { float dx = h[y * N + W(x + 1, N)] - h[y * N + W(x - 1, N)], dy = h[W(y + 1, N) * N + x] - h[W(y - 1, N) * N + x]; c[y * N + x] = new Color32(B(h[y * N + x]), B(g[y * N + x]), B(.5f - dx * 4), B(.5f - dy * 4)); } }); Save(Tex + "/Noise.png", c, N); }
            var bump = new[] { 5f, 4f, 2.2f, 2.6f, 5.5f, 5f, 3f, 6f }; for (int k = 0; k < 8; k++)
            {
                string n = ((GfxRefs.Surface)k).ToString(); if (File.Exists($"{Tex}/{n}_N.png")) continue; var h = new float[N * N]; var r = new float[N * N]; int kk = k; Parallel.For(0, N, y => { for (int x = 0; x < N; x++) { var q = Surf(kk, x / (float)N, y / (float)N); h[y * N + x] = q.x; r[y * N + x] = q.y; } }); float lo = h.Min(), hi = h.Max(); Parallel.For(0, N * N, i => h[i] = (h[i] - lo) / (hi - lo)); var a = Blur(h, N, 5); var b = Blur(h, N, 16); var cn = new Color32[N * N]; var co = new Color32[N * N];
                Parallel.For(0, N, y => { for (int x = 0; x < N; x++) { int i = y * N + x; float dx = (h[y * N + W(x + 1, N)] - h[y * N + W(x - 1, N)]) * bump[kk] * 1.6f, dy = (h[W(y + 1, N) * N + x] - h[W(y - 1, N) * N + x]) * bump[kk] * 1.6f; var v = new Vector3(-dx, -dy, 1).normalized; cn[i] = new Color32(B(v.x * .5f + .5f), B(v.y * .5f + .5f), B(v.z * .5f + .5f), 255); float ao = Mathf.Clamp01(1 - 2.6f * Mathf.Max(0, a[i] - h[i]) - 1.5f * Mathf.Max(0, b[i] - h[i])); co[i] = new Color32(B(ao), B(r[i]), 255, B(h[i])); } }); Save($"{Tex}/{n}_N.png", cn, N); Save($"{Tex}/{n}_ORM.png", co, N);
            }
        }
        static float[] Blur(float[] s, int n, int r) { var a = new float[n * n]; var b = new float[n * n]; Parallel.For(0, n, y => { for (int x = 0; x < n; x++) { float t = 0; for (int k = -r; k <= r; k++) t += s[y * n + W(x + k, n)]; a[y * n + x] = t / (2 * r + 1); } }); Parallel.For(0, n, y => { for (int x = 0; x < n; x++) { float t = 0; for (int k = -r; k <= r; k++) t += a[W(y + k, n) * n + x]; b[y * n + x] = t / (2 * r + 1); } }); return b; }
        static void Import()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Tex })) { var p = AssetDatabase.GUIDToAssetPath(g); var t = (TextureImporter)AssetImporter.GetAtPath(p); bool noise = p.EndsWith("Noise.png"), nm = p.EndsWith("_N.png"); if (t.userData == "kit3") continue; t.userData = "kit3"; t.sRGBTexture = false; t.alphaIsTransparency = false; t.wrapMode = TextureWrapMode.Repeat; t.mipmapEnabled = true; t.filterMode = FilterMode.Trilinear; t.anisoLevel = noise ? 1 : 6; t.maxTextureSize = 512; t.textureCompression = noise ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
                // plain RGB for normals: every shader here reads xy straight from red and green, on every platform
                if (nm) t.alphaSource = TextureImporterAlphaSource.None; if (!noise) foreach (var (n, f) in new[] { ("Standalone", TextureImporterFormat.BC7), ("WebGL", nm ? TextureImporterFormat.DXT1 : TextureImporterFormat.DXT5), ("Android", TextureImporterFormat.ASTC_5x5) }) t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = n, overridden = true, maxTextureSize = 512, format = f, compressionQuality = 80 }); t.SaveAndReimport(); }
        }
        static void Refs()
        {
            var r = Asset(Dir + "/Resources/KitGfx.asset", () => ScriptableObject.CreateInstance<GfxRefs>()); Shader S(string n) => AssetDatabase.LoadAssetAtPath<Shader>($"{Dir}/Shaders/{n}.shader"); Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Tex}/{n}.png");
            r.Noise = T("Noise"); r.Lit = S("KitLit"); r.Skin = S("KitSkin"); r.Glass = S("KitGlass"); r.Water = S("KitWater"); r.Sprite = S("KitSprite"); r.Particle = S("KitParticle"); r.Sky = S("KitSky"); r.Beam = S("KitBeam"); r.Shafts = S("KitShafts"); var n = Enum.GetNames(typeof(GfxRefs.Surface)); r.Normals = n.Select(x => T(x + "_N")).ToArray(); r.ORMs = n.Select(x => T(x + "_ORM")).ToArray(); EditorUtility.SetDirty(r);
        }

        static void Always()
        {
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); var inc = gs.FindProperty("m_AlwaysIncludedShaders"); foreach (var g in AssetDatabase.FindAssets("t:Shader", new[] { Dir + "/Shaders" })) { var s = AssetDatabase.LoadAssetAtPath<Shader>(AssetDatabase.GUIDToAssetPath(g)); bool have = false; for (int i = 0; i < inc.arraySize; i++) have |= inc.GetArrayElementAtIndex(i).objectReferenceValue == s; if (!have) { inc.InsertArrayElementAtIndex(inc.arraySize); inc.GetArrayElementAtIndex(inc.arraySize - 1).objectReferenceValue = s; } } gs.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
