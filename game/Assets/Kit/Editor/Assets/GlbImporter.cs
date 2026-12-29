using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kit.EditorTools
{
    /// <summary>
    /// Imports the .glb files bloodshot writes (tools/models.sh) as a prefab: meshes with baked soft shading and built-in levels of detail, compressed textures, and materials on the kit's shaders.
    /// Drop a file in Assets and drag it into a scene. Settings are in the inspector. To use your own material for a part, put one called &lt;part name&gt;.mat in a Materials folder next to the .glb.
    /// Not a general glTF importer: no skins, no animation, no sparse accessors, no Draco.
    /// </summary>
    [ScriptedImporter(6, "glb")]
    public class GlbImporter : ScriptedImporter
    {
        public float scale = 1;
        [Tooltip("How much of the baked sky light goes into the vertex colour. 0 leaves it out.")] [Range(0, 1)] public float occlusion = .8f;
        [Tooltip("Rays per corner for the baked shading")] public int rays = 96;
        [Tooltip("How far the shading reaches, as a part of the model's size")] [Range(.02f, 1)] public float reach = .35f;
        [Tooltip("The model stands on something, so its underside is dark")] public bool onGround = true;
        [Tooltip("Unity's own mesh LOD: it picks a level by size on screen, with no LOD Group")] public bool meshLods = true;
        public int maxTexture = 2048; public bool compressTextures = true; public bool addColliders = false; public bool readable = false; public bool castShadows = true;

        [StructLayout(LayoutKind.Sequential)] struct Vtx { public Vector3 p; public Half4 n, t, c; public Vector2 uv; }
        [StructLayout(LayoutKind.Sequential)] struct Half4 : IEquatable<Half4> { public ushort x, y, z, w; public Half4(float a, float b, float c, float d) { x = Mathf.FloatToHalf(a); y = Mathf.FloatToHalf(b); z = Mathf.FloatToHalf(c); w = Mathf.FloatToHalf(d); } public bool Equals(Half4 o) => x == o.x && y == o.y && z == o.z && w == o.w; public override int GetHashCode() => (x | y << 16) * 31 + (z | w << 16); }
        class Geo { public Vector3[] p, n; public Vector2[] uv; public Color[] c; public int[] i; public int mat; }
        class Node { public string name; public Matrix4x4 m; public int mesh; }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            var file = File.ReadAllBytes(ctx.assetPath); if (file.Length < 20 || BitConverter.ToUInt32(file, 0) != 0x46546C67) { ctx.LogImportError("Not a GLB file"); return; }
            int jl = BitConverter.ToInt32(file, 12); var root = (Dictionary<string, object>)MiniJson.Parse(Encoding.UTF8.GetString(file, 20, jl)); int bin = 20 + jl + 8;
            List<object> L(string k) => root.TryGetValue(k, out var o) ? (List<object>)o : new List<object>();
            var views = L("bufferViews"); var accs = L("accessors"); var images = L("images"); var textures = L("textures"); var mats = L("materials"); var meshes = L("meshes"); var nodes = L("nodes");
            float[] Floats(int a, out int width)
            {
                var acc = (Dictionary<string, object>)accs[a]; int n = I(acc, "count"); width = (string)acc["type"] switch { "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, _ => 4 }; var bv = (Dictionary<string, object>)views[I(acc, "bufferView")]; int o = bin + I(bv, "byteOffset") + I(acc, "byteOffset"), ty = I(acc, "componentType"), size = ty == 5126 ? 4 : ty == 5123 ? 2 : 1, st = I(bv, "byteStride"); if (st == 0) st = size * width; var r = new float[n * width];
                for (int i = 0; i < n; i++) for (int j = 0; j < width; j++) { int q = o + i * st + j * size; r[i * width + j] = ty == 5126 ? BitConverter.ToSingle(file, q) : ty == 5123 ? BitConverter.ToUInt16(file, q) / 65535f : file[q] / 255f; } return r;
            }
            int[] Ints(int a) { var acc = (Dictionary<string, object>)accs[a]; int n = I(acc, "count"); var bv = (Dictionary<string, object>)views[I(acc, "bufferView")]; int o = bin + I(bv, "byteOffset") + I(acc, "byteOffset"), ty = I(acc, "componentType"); var r = new int[n]; for (int i = 0; i < n; i++) r[i] = ty == 5125 ? BitConverter.ToInt32(file, o + i * 4) : ty == 5123 ? BitConverter.ToUInt16(file, o + i * 2) : file[o + i]; return r; }

            // Nodes. glTF is right-handed with +Z forward: X is mirrored, so a model's front (+Z) stays the front.
            var list = new List<Node>();
            void Walk(int id, Matrix4x4 up) { var nd = (Dictionary<string, object>)nodes[id]; var m = up * Local(nd); if (nd.ContainsKey("mesh")) list.Add(new Node { name = nd.TryGetValue("name", out var s) ? (string)s : "part" + id, m = m, mesh = I(nd, "mesh") }); if (nd.TryGetValue("children", out var ch)) foreach (var c in (List<object>)ch) Walk(Convert.ToInt32(c), m); }
            var scenes = L("scenes"); if (scenes.Count > 0) foreach (var r in (List<object>)((Dictionary<string, object>)scenes[0])["nodes"]) Walk(Convert.ToInt32(r), Matrix4x4.identity);

            // Geometry, in model space.
            var geos = new List<(Node node, Geo geo)>(); var mirror = Matrix4x4.Scale(new Vector3(-1, 1, 1));
            foreach (var nd in list) foreach (var po in (List<object>)((Dictionary<string, object>)meshes[nd.mesh])["primitives"])
            {
                var prim = (Dictionary<string, object>)po; var at = (Dictionary<string, object>)prim["attributes"]; var g = new Geo { mat = prim.ContainsKey("material") ? I(prim, "material") : -1 }; var m = mirror * nd.m; var nm = m.inverse.transpose; bool flip = m.determinant < 0;
                var P = Floats(I(at, "POSITION"), out _); int n = P.Length / 3; g.p = new Vector3[n]; for (int i = 0; i < n; i++) g.p[i] = m.MultiplyPoint3x4(new Vector3(P[i * 3], P[i * 3 + 1], P[i * 3 + 2])) * scale;
                g.i = prim.ContainsKey("indices") ? Ints(I(prim, "indices")) : Enumerable.Range(0, n).ToArray(); if (flip) for (int i = 0; i + 2 < g.i.Length; i += 3) (g.i[i + 1], g.i[i + 2]) = (g.i[i + 2], g.i[i + 1]);
                g.n = new Vector3[n]; if (at.ContainsKey("NORMAL")) { var N = Floats(I(at, "NORMAL"), out _); for (int i = 0; i < n; i++) g.n[i] = nm.MultiplyVector(new Vector3(N[i * 3], N[i * 3 + 1], N[i * 3 + 2])).normalized; }
                g.uv = new Vector2[n]; if (at.ContainsKey("TEXCOORD_0")) { var U = Floats(I(at, "TEXCOORD_0"), out _); for (int i = 0; i < n; i++) g.uv[i] = new Vector2(U[i * 2], 1 - U[i * 2 + 1]); }
                g.c = new Color[n]; if (at.ContainsKey("COLOR_0")) { var C = Floats(I(at, "COLOR_0"), out int w); for (int i = 0; i < n; i++) g.c[i] = new Color(C[i * w], C[i * w + 1], C[i * w + 2], 1); } else Array.Fill(g.c, Color.white);
                geos.Add((nd, g));
            }
            if (geos.Count == 0) { ctx.LogImportError("No meshes in " + ctx.assetPath); return; }

            var info = mats.Select(o => new Mat((Dictionary<string, object>)o)).ToArray(); if (occlusion > 0 && rays > 0) Shade(geos.Select(x => x.geo).ToList(), info);

            // Textures: each one once, only the ones a material uses, ready for the platform being built.
            var made = new Dictionary<string, Texture2D>();
            Texture2D Tex(int t, bool srgb, bool normal, string label)
            {
                if (t < 0) return null; int im = I((Dictionary<string, object>)textures[t], "source"); var key = im + (srgb ? "s" : normal ? "n" : "l"); if (made.TryGetValue(key, out var have)) return have; var bv = (Dictionary<string, object>)views[I((Dictionary<string, object>)images[im], "bufferView")]; int o = bin + I(bv, "byteOffset"), n = I(bv, "byteLength");
                var src = new Texture2D(2, 2, TextureFormat.RGBA32, false, !srgb); src.LoadImage(file.AsSpan(o, n).ToArray(), false); int w = Mathf.Max(4, Mathf.Min(maxTexture, src.width) & ~3), h = Mathf.Max(4, Mathf.Min(maxTexture, src.height) & ~3); var tex = new Texture2D(w, h, TextureFormat.RGBA32, true, !srgb);
                var px = src.GetPixels(); int sw = src.width, sh = src.height; bool alpha = false; var q = new Color32[w * h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var c = px[y * sh / h * sw + x * sw / w]; if (normal) { c.a = 1; } else if (c.a < .99f) alpha = true; q[y * w + x] = c; }
                tex.SetPixels32(q); tex.Apply(true); tex.name = label; tex.wrapMode = TextureWrapMode.Repeat; tex.filterMode = FilterMode.Trilinear; tex.anisoLevel = 8;
                if (compressTextures) EditorUtility.CompressTexture(tex, Format(ctx.selectedBuildTarget, alpha, normal), TextureCompressionQuality.Normal);
                tex.Apply(false, !readable); DestroyImmediate(src); made[key] = tex; ctx.AddObjectToAsset("tex_" + key, tex); return tex;
            }

            var top = new GameObject(Path.GetFileNameWithoutExtension(ctx.assetPath)); ctx.AddObjectToAsset("root", top); ctx.SetMainObject(top); var cache = new Dictionary<(int, bool), Material>(); var used = new HashSet<string>(); int tris = 0;
            foreach (var (nd, g) in geos)
            {
                var name = nd.name; for (int k = 2; !used.Add(name); k++) name = nd.name + "_" + k; var go = new GameObject(name); go.transform.SetParent(top.transform, false); var mesh = Build(g, name); tris += g.i.Length / 3;
                if (meshLods && g.i.Length > 900) try { MeshLodUtility.GenerateMeshLods(mesh); } catch (Exception e) { ctx.LogImportWarning("No LODs for " + name + ": " + e.Message); }
                mesh.UploadMeshData(!readable && !addColliders); ctx.AddObjectToAsset("mesh_" + name, mesh); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); bool painted = true;
                var own = Path.GetDirectoryName(ctx.assetPath).Replace('\\', '/') + "/Materials/" + nd.name + ".mat"; ctx.DependsOnSourceAsset(own); var mine = AssetDatabase.LoadAssetAtPath<Material>(own);
                if (mine != null) r.sharedMaterial = mine; else { if (!cache.TryGetValue((g.mat, painted), out var mt)) { mt = Make(ctx, g.mat < 0 ? new Mat(new Dictionary<string, object>()) : info[g.mat], nd.name, Tex); cache[(g.mat, painted)] = mt; ctx.AddObjectToAsset("mat_" + g.mat, mt); } r.sharedMaterial = mt; }
                bool glass = g.mat >= 0 && info[g.mat].transmission > .5f; r.shadowCastingMode = castShadows && !glass && !nd.name.Contains("glow") ? ShadowCastingMode.On : ShadowCastingMode.Off; if (addColliders) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }

        // ------------------------------------------------------------ materials
        class Mat
        {
            public Color color = Color.white, emission = Color.black, absorb = Color.white; public float rough = 1, metal = 1, transmission, sheen, coat, normalScale = 1, cutoff = .5f; public bool cut, through; public int baseTex = -1, orm = -1, normal = -1, ao = -1, glow = -1;
            public Mat(Dictionary<string, object> m)
            {
                Dictionary<string, object> D(Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var o) ? o as Dictionary<string, object> : null; float F(Dictionary<string, object> d, string k, float v) => d != null && d.TryGetValue(k, out var o) ? Convert.ToSingle(o) : v; int T(Dictionary<string, object> d, string k) => D(d, k) is { } t ? I(t, "index") : -1;
                Color C(Dictionary<string, object> d, string k, Color v) { if (d == null || !d.TryGetValue(k, out var o)) return v; var l = (List<object>)o; return new Color(Convert.ToSingle(l[0]), Convert.ToSingle(l[1]), Convert.ToSingle(l[2]), l.Count > 3 ? Convert.ToSingle(l[3]) : 1); }
                var p = D(m, "pbrMetallicRoughness"); color = C(p, "baseColorFactor", Color.white); rough = F(p, "roughnessFactor", 1); metal = F(p, "metallicFactor", 1); baseTex = T(p, "baseColorTexture"); orm = T(p, "metallicRoughnessTexture"); normal = T(m, "normalTexture"); normalScale = F(D(m, "normalTexture"), "scale", 1); ao = T(m, "occlusionTexture"); glow = T(m, "emissiveTexture"); emission = C(m, "emissiveFactor", Color.black);
                if (p == null) metal = 0; var x = D(m, "extensions"); emission *= F(D(x, "KHR_materials_emissive_strength"), "emissiveStrength", 1); transmission = F(D(x, "KHR_materials_transmission"), "transmissionFactor", 0); absorb = C(D(x, "KHR_materials_volume"), "attenuationColor", Color.white); coat = F(D(x, "KHR_materials_clearcoat"), "clearcoatFactor", 0);
                if (m.TryGetValue("alphaMode", out var a)) { cut = (string)a != "OPAQUE"; cutoff = F(m, "alphaCutoff", .5f); }
            }
        }
        static bool Leafy(string n) { n = n.ToLowerInvariant(); return n.Contains("leaf") || n.Contains("leaves") || n.Contains("petal") || n.Contains("grass") || n.Contains("frond"); }
        static bool Fleshy(string n) { n = n.ToLowerInvariant(); return n.Contains("skin") || n.Contains("wax") || n.Contains("wing") || n.Contains("flesh") || n.Contains("snow"); }
        static Material Make(AssetImportContext ctx, Mat m, string name, Func<int, bool, bool, string, Texture2D> tex)
        {
            Shader Find(params string[] names) { foreach (var n in names) { var s = Shader.Find(n); if (s != null) return s; } return Shader.Find("Universal Render Pipeline/Lit"); }
            foreach (var s in new[] { "KitLit", "KitGlass", "KitSkin" }) ctx.DependsOnSourceAsset("Assets/Kit/Shaders/" + s + ".shader");
            bool glass = m.transmission > .5f, leaf = Leafy(name), flesh = Fleshy(name); var mat = new Material(glass ? Find("Kit/Glass") : leaf || flesh ? Find("Kit/Skin", "Kit/Lit") : Find("Kit/Lit")) { name = name, enableInstancing = true }; bool kit = mat.shader.name.StartsWith("Kit/");
            void T(string p, Texture2D t) { if (t != null && mat.HasProperty(p)) mat.SetTexture(p, t); } void F(string p, float v) { if (mat.HasProperty(p)) mat.SetFloat(p, v); } void C(string p, Color c) { if (mat.HasProperty(p)) mat.SetColor(p, c); }
            C("_BaseColor", glass ? (m.absorb == Color.white ? new Color(.93f, .97f, .96f, 1) : m.absorb.gamma) : m.color.gamma); T("_BaseMap", tex(m.baseTex, true, false, name + "_albedo")); F("_VertexColor", 1); F("_Triplanar", 0); F("_Metallic", m.metal); F("_Roughness", Mathf.Max(.02f, m.rough));
            var nrm = tex(m.normal, false, true, name + "_normal"); T("_NormalMap", nrm); F("_NormalScale", m.normalScale); T("_BumpMap", nrm); if (nrm != null && !kit) mat.EnableKeyword("_NORMALMAP");
            T("_ORMMap", tex(m.orm >= 0 ? m.orm : m.ao, false, false, name + "_orm")); if (m.orm >= 0 && m.ao != m.orm) F("_AO", 0);
            if (m.emission.maxColorComponent > 0) { C("_EmissionColor", m.emission); T("_EmissionMap", tex(m.glow, true, false, name + "_glow")); if (!kit) mat.EnableKeyword("_EMISSION"); mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
            // The bake already has its noise and wear; the kit's own noise only takes the last flatness off.
            F("_Noise", nrm != null ? .12f : .3f); F("_NoiseBump", nrm != null ? .05f : .2f); F("_NoiseTile", .8f);
            if (leaf) { C("_ThroughColor", new Color(.75f, .95f, .25f, .8f)); F("_Thickness", 1); F("_Depth", .02f); F("_Wrap", .4f); F("_Cull", 0); F("_Wind", .06f); F("_WindScale", .25f); F("_Cutoff", m.cut ? m.cutoff : 0); }
            else if (flesh) { C("_ThroughColor", new Color(1, .45f, .25f, .7f)); F("_Depth", .06f); F("_Wrap", .35f); F("_Cull", 2); F("_Cutoff", 0); }
            else if (m.cut) { F("_Cull", 0); F("_Cutoff", m.cutoff); if (!kit) { F("_AlphaClip", 1); mat.EnableKeyword("_ALPHATEST_ON"); } } else F("_Cutoff", 0);
            if (!kit) { F("_Smoothness", 1 - m.rough); if (glass) { F("_Surface", 1); mat.renderQueue = 3000; C("_BaseColor", new Color(.9f, .95f, .95f, .25f)); mat.SetInt("_SrcBlend", 5); mat.SetInt("_DstBlend", 10); mat.SetInt("_ZWrite", 0); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); } }
            return mat;
        }
        static TextureFormat Format(BuildTarget t, bool alpha, bool normal) => t switch { BuildTarget.Android or BuildTarget.iOS => normal ? TextureFormat.ASTC_5x5 : TextureFormat.ASTC_6x6, BuildTarget.WebGL => alpha || normal ? TextureFormat.DXT5 : TextureFormat.DXT1, _ => TextureFormat.BC7 };

        // ------------------------------------------------------------ meshes
        static Mesh Build(Geo g, string name)
        {
            // Tangents first (MikkTSpace wants the corners), then equal corners are joined and packed to 44 bytes.
            var tmp = new Mesh { indexFormat = IndexFormat.UInt32 }; tmp.SetVertices(g.p); tmp.SetNormals(g.n); tmp.SetUVs(0, g.uv); tmp.SetTriangles(g.i, 0); if (g.n.Length > 0 && g.n[0] == Vector3.zero) { tmp.RecalculateNormals(); g.n = tmp.normals; } tmp.RecalculateTangents(); var tan = tmp.tangents; DestroyImmediate(tmp);
            var map = new Dictionary<Vtx, int>(g.p.Length); var v = new List<Vtx>(g.p.Length); var idx = new List<int>(g.i.Length); var to = new int[g.p.Length]; Array.Fill(to, -1); bool flat = g.uv.All(u => u == g.uv[0]);
            foreach (var i in g.i) { if (to[i] < 0) { var n = g.n[i]; var t = flat ? new Vector4(1, 0, 0, 1) : tan[i]; var c = g.c[i]; var x = new Vtx { p = g.p[i], n = new Half4(n.x, n.y, n.z, 0), t = new Half4(Mathf.Round(t.x * 32) / 32, Mathf.Round(t.y * 32) / 32, Mathf.Round(t.z * 32) / 32, t.w < 0 ? -1 : 1), c = new Half4(c.r, c.g, c.b, c.a), uv = g.uv[i] }; if (!map.TryGetValue(x, out int k)) { k = v.Count; v.Add(x); map[x] = k; } to[i] = k; } idx.Add(to[i]); }
            var clean = new List<int>(idx.Count); for (int i = 0; i + 2 < idx.Count; i += 3) if (idx[i] != idx[i + 1] && idx[i + 1] != idx[i + 2] && idx[i] != idx[i + 2]) { clean.Add(idx[i]); clean.Add(idx[i + 1]); clean.Add(idx[i + 2]); }
            var m = new Mesh { name = name, indexFormat = v.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertexBufferParams(v.Count, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float16, 4), new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.Float16, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float16, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            m.SetVertexBufferData(v, 0, 0, v.Count); m.SetTriangles(clean, 0); m.RecalculateBounds(); m.Optimize(); return m;
        }

        // ------------------------------------------------------------ baked shading
        /// <summary>How much sky every corner sees: rays against the whole model (glass and glowing parts do not block), straight into the vertex colour.</summary>
        void Shade(List<Geo> all, Mat[] info)
        {
            var solid = all.Where(g => g.mat < 0 || info[g.mat].transmission < .5f && info[g.mat].emission.maxColorComponent <= 0).ToList(); if (solid.Count == 0) return; var b = new Bounds(all[0].p[0], Vector3.zero); foreach (var g in all) foreach (var q in g.p) b.Encapsulate(q); float far = b.size.magnitude * reach, eps = b.size.magnitude * .0015f, floor = b.min.y;
            var bvh = new Bvh(solid); var dirs = new Vector3[rays]; for (int i = 0; i < rays; i++) { float z = 1 - (i + .5f) / rays, r = Mathf.Sqrt(1 - z * z), a = i * 2.399963f; dirs[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z); }
            foreach (var g in all)
            {
                if (g.mat >= 0 && (info[g.mat].transmission > .5f || info[g.mat].emission.maxColorComponent > 0)) continue; var seen = new Dictionary<(Vector3, Vector3), int>(); var first = new int[g.p.Length]; var todo = new List<int>(); for (int i = 0; i < g.p.Length; i++) { if (!seen.TryGetValue((g.p[i], g.n[i]), out int k)) { seen[(g.p[i], g.n[i])] = k = i; todo.Add(i); } first[i] = k; } var ao = new float[g.p.Length];
                Parallel.ForEach(todo, i =>
                {
                    var n = g.n[i]; var u = Vector3.Cross(Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right, n).normalized; var w = Vector3.Cross(n, u); var o = g.p[i] + n * eps; float got = 0, sum = 0;
                    foreach (var d in dirs) { var r = u * d.x + w * d.y + n * d.z; sum += d.z; float hit = bvh.Hit(o, r, far); if (onGround && r.y < -.001f) { float t = (o.y - floor) / -r.y; if (t < far) hit = Mathf.Min(hit, t + far * .15f); } got += d.z * Mathf.Clamp01(hit / far); } ao[i] = sum > 0 ? got / sum : 1;
                });
                for (int i = 0; i < g.p.Length; i++) { float a = Mathf.Lerp(1, Mathf.Clamp01(.06f + 1.02f * ao[first[i]]), occlusion); var c = g.c[i]; g.c[i] = new Color(c.r * a, c.g * a, c.b * a, 1); }
            }
        }
        class Bvh
        {
            readonly Vector3[] a, e1, e2; readonly int[] order; struct N { public Vector3 lo, hi; public int left, start, count; } readonly List<N> nodes = new();
            public Bvh(List<Geo> gs) { int n = gs.Sum(g => g.i.Length / 3); a = new Vector3[n]; e1 = new Vector3[n]; e2 = new Vector3[n]; order = new int[n]; var c = new Vector3[n]; int k = 0; foreach (var g in gs) for (int i = 0; i + 2 < g.i.Length; i += 3) { var p = g.p[g.i[i]]; var q = g.p[g.i[i + 1]]; var r = g.p[g.i[i + 2]]; a[k] = p; e1[k] = q - p; e2[k] = r - p; c[k] = (p + q + r) / 3; order[k] = k; k++; } nodes.Add(default); Split(0, 0, n, c); }
            void Split(int id, int s, int n, Vector3[] c)
            {
                Vector3 lo = Vector3.one * 1e9f, hi = -lo, cl = lo, ch = hi; for (int i = s; i < s + n; i++) { int t = order[i]; foreach (var p in new[] { a[t], a[t] + e1[t], a[t] + e2[t] }) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } cl = Vector3.Min(cl, c[t]); ch = Vector3.Max(ch, c[t]); }
                if (n <= 6) { nodes[id] = new N { lo = lo, hi = hi, start = s, count = n, left = -1 }; return; } var d = ch - cl; int ax = d.x > d.y && d.x > d.z ? 0 : d.y > d.z ? 1 : 2; Array.Sort(order, s, n, Comparer<int>.Create((x, y) => c[x][ax].CompareTo(c[y][ax]))); int left = nodes.Count; nodes.Add(default); nodes.Add(default); nodes[id] = new N { lo = lo, hi = hi, left = left }; Split(left, s, n / 2, c); Split(left + 1, s + n / 2, n - n / 2, c);
            }
            public float Hit(Vector3 o, Vector3 d, float far)
            {
                var inv = new Vector3(1 / (Mathf.Abs(d.x) < 1e-9f ? 1e-9f : d.x), 1 / (Mathf.Abs(d.y) < 1e-9f ? 1e-9f : d.y), 1 / (Mathf.Abs(d.z) < 1e-9f ? 1e-9f : d.z)); Span<int> st = stackalloc int[64]; int sp = 0; st[sp++] = 0; float best = far;
                while (sp > 0) { var n = nodes[st[--sp]]; float x0 = (n.lo.x - o.x) * inv.x, x1 = (n.hi.x - o.x) * inv.x, y0 = (n.lo.y - o.y) * inv.y, y1 = (n.hi.y - o.y) * inv.y, z0 = (n.lo.z - o.z) * inv.z, z1 = (n.hi.z - o.z) * inv.z; float tn = Mathf.Max(Mathf.Max(Mathf.Min(x0, x1), Mathf.Min(y0, y1)), Mathf.Min(z0, z1)), tf = Mathf.Min(Mathf.Min(Mathf.Max(x0, x1), Mathf.Max(y0, y1)), Mathf.Max(z0, z1)); if (tf < 0 || tn > tf || tn > best) continue; if (n.left >= 0) { st[sp++] = n.left; st[sp++] = n.left + 1; continue; }
                    for (int i = n.start; i < n.start + n.count; i++) { int k = order[i]; var p = Vector3.Cross(d, e2[k]); float det = Vector3.Dot(e1[k], p); if (det > -1e-12f && det < 1e-12f) continue; float f = 1 / det; var s = o - a[k]; float u = f * Vector3.Dot(s, p); if (u < 0 || u > 1) continue; var q = Vector3.Cross(s, e1[k]); float v = f * Vector3.Dot(d, q); if (v < 0 || u + v > 1) continue; float t = f * Vector3.Dot(e2[k], q); if (t > 0 && t < best) best = t; } }
                return best;
            }
        }

        static int I(Dictionary<string, object> d, string k) => d.TryGetValue(k, out var o) ? Convert.ToInt32(o) : 0;
        static Matrix4x4 Local(Dictionary<string, object> n)
        {
            float[] A(string k) => n.TryGetValue(k, out var o) ? ((List<object>)o).Select(Convert.ToSingle).ToArray() : null; var m = A("matrix"); if (m != null) { var r = new Matrix4x4(); for (int i = 0; i < 16; i++) r[i] = m[i]; return r; } var t = A("translation"); var q = A("rotation"); var s = A("scale");
            return Matrix4x4.TRS(t == null ? Vector3.zero : new Vector3(t[0], t[1], t[2]), q == null ? Quaternion.identity : new Quaternion(q[0], q[1], q[2], q[3]), s == null ? Vector3.one : new Vector3(s[0], s[1], s[2]));
        }
    }

    /// <summary>Just enough JSON: objects are Dictionary, arrays List, numbers double.</summary>
    public static class MiniJson
    {
        public static object Parse(string s) { int i = 0; return Val(s, ref i); }
        static void Ws(string s, ref int i) { while (i < s.Length && s[i] <= ' ') i++; }
        static object Val(string s, ref int i)
        {
            Ws(s, ref i); char c = s[i];
            if (c == '{') { var d = new Dictionary<string, object>(); i++; for (Ws(s, ref i); s[i] != '}'; Ws(s, ref i)) { if (s[i] == ',') { i++; continue; } var k = Str(s, ref i); Ws(s, ref i); i++; d[k] = Val(s, ref i); } i++; return d; }
            if (c == '[') { var l = new List<object>(); i++; for (Ws(s, ref i); s[i] != ']'; Ws(s, ref i)) { if (s[i] == ',') { i++; continue; } l.Add(Val(s, ref i)); } i++; return l; }
            if (c == '"') return Str(s, ref i); if (c == 't') { i += 4; return true; } if (c == 'f') { i += 5; return false; } if (c == 'n') { i += 4; return null; }
            int a = i; while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++; return double.Parse(s.Substring(a, i - a), System.Globalization.CultureInfo.InvariantCulture);
        }
        static string Str(string s, ref int i) { var b = new StringBuilder(); for (i++; s[i] != '"'; i++) if (s[i] == '\\') { i++; b.Append(s[i] switch { 'n' => '\n', 't' => '\t', 'u' => (char)Convert.ToInt32(s.Substring((i += 4) - 3, 4), 16), var c => c }); } else b.Append(s[i]); i++; return b.ToString(); }
    }
}
