using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace DBF.EditorTools
{
    /// <summary>
    /// The last step for a model on its way from the bloodshot workshop into the game: how much sky every corner can see is measured with rays and kept, and it is packed small.
    /// tools/unity.sh DBF.EditorTools.ModelBake.All [-names piano,safe]     Only models newer than their packed file are done, unless -force.
    /// </summary>
    public static class ModelBake
    {
        class Part { public int Layer; public float Glow, Through; public uint Tint; public Vector3[] P, N; public uint[] D; public int[] I; public float[] A; }
        static string Src => Path.GetFullPath(Application.dataPath + "/../../models/out"); static string Dst => Application.dataPath + "/Resources/Models/";
        static string Arg(string n) { var a = LabServer.Args; int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

        [MenuItem("Down by Friday/Bake models")]
        public static void All()
        {
            Directory.CreateDirectory(Dst); var want = Arg("-names")?.Split(','); bool force = Array.IndexOf(LabServer.Args, "-force") >= 0; int n = 0; long kb = 0;
            if (!Directory.Exists(Src)) { Debug.Log("BUILD no models in " + Src); return; }
            foreach (var f in Directory.GetFiles(Src, "*.bsm").OrderBy(x => x, StringComparer.Ordinal))
            {
                var name = Path.GetFileNameWithoutExtension(f); var to = Dst + name + ".bytes"; if (want != null && !want.Contains(name)) continue; if (want == null && !force && File.Exists(to) && File.GetLastWriteTimeUtc(to) > File.GetLastWriteTimeUtc(f)) continue;
                try { One(f, name, to); n++; } catch (Exception e) { Debug.LogError("BUILD model " + name + " failed: " + e.Message); }
            }
            if (want == null) foreach (var f in Directory.GetFiles(Dst, "*.bytes")) if (!File.Exists(Path.Combine(Src, Path.GetFileNameWithoutExtension(f) + ".bsm"))) { File.Delete(f); File.Delete(f + ".meta"); }
            // packed for the download; checked, because a wrong corner would show in every town
            foreach (var f in Directory.GetFiles(Dst, "*.bytes")) { var plain = File.ReadAllBytes(f); var small = DBF.Game.Models.Pack(plain); if (ReferenceEquals(small, plain)) continue; var back = DBF.Game.Models.Unpack(small); if (!back.Skip(4).SequenceEqual(plain.Skip(4))) { Debug.LogError("BUILD packing spoils " + f); continue; } var when = File.GetLastWriteTimeUtc(f); File.WriteAllBytes(f, small); File.SetLastWriteTimeUtc(f, when.AddSeconds(1)); }
            foreach (var f in Directory.GetFiles(Dst, "*.bytes")) kb += new FileInfo(f).Length / 1024; AssetDatabase.Refresh(); Debug.Log($"BUILD {n} models baked, {kb} KB in all");
        }

        static void One(string file, string name, string to)
        {
            var b = File.ReadAllBytes(file); int o = 0; int U() { int v = BitConverter.ToInt32(b, o); o += 4; return v; } float F() { float v = BitConverter.ToSingle(b, o); o += 4; return v; } string S() { int n = U(); var s = System.Text.Encoding.UTF8.GetString(b, o, n); o += n; return s; }
            var magic = S(); if (magic != "BSM2") throw new Exception("not BSM2: " + magic); int np = U(); var parts = new List<Part>();
            for (int k = 0; k < np; k++)
            {
                S(); var p = new Part(); Material(S(), p, name); int n = U(); var P = new Vector3[n]; var N = new Vector3[n]; var D = new uint[n];
                // bloodshot looks along -Z, Unity along +Z: the front (+Z) becomes -Z, which is towards the game's camera
                for (int i = 0; i < n; i++) { float x = F(), y = F(), z = F(); P[i] = new Vector3(x, y, -z); x = F(); y = F(); z = F(); N[i] = new Vector3(x, y, -z).normalized; D[i] = (uint)U(); }
                n = U(); var I = new List<int>(); for (int i = 0; i < n; i += 3) { int a = U(), c = U(), d = U(); if (a == c || c == d || a == d) continue; if (Vector3.Cross(P[c] - P[a], P[d] - P[a]).sqrMagnitude < 1e-16f) continue; I.Add(a); I.Add(d); I.Add(c); }
                var map = new Dictionary<(Vector3Int, Vector3Int, uint), int>(); var keep = new List<int>(); for (int i = 0; i < I.Count; i++) { int v = I[i]; var key = (Vector3Int.RoundToInt(P[v] * 10000), Vector3Int.RoundToInt(N[v] * 60), D[v]); if (!map.TryGetValue(key, out int w)) { map[key] = w = keep.Count; keep.Add(v); } I[i] = w; }
                p.P = keep.Select(v => P[v]).ToArray(); p.N = keep.Select(v => N[v]).ToArray(); p.D = keep.Select(v => D[v]).ToArray(); p.I = I.ToArray(); p.A = new float[p.P.Length]; if (p.I.Length > 0) parts.Add(p);
            }
            if (parts.Count == 0) throw new Exception("empty"); int total = parts.Sum(p => p.P.Length); if (total < 90000) Shade(parts);
            // parts with the same surface become one
            var all = new Bounds(parts[0].P[0], Vector3.zero); foreach (var p in parts) foreach (var v in p.P) all.Encapsulate(v); var lo = all.min; var sz = all.size;
            using var w2 = new BinaryWriter(File.Create(to)); w2.Write(0x314D4244); w2.Write(parts.Count); w2.Write(total); w2.Write(parts.Sum(p => p.I.Length)); for (int i = 0; i < 3; i++) w2.Write(lo[i]); for (int i = 0; i < 3; i++) w2.Write(sz[i]);
            foreach (var p in parts) { w2.Write(p.P.Length); w2.Write(p.Layer); w2.Write(p.Glow); w2.Write(p.Through); w2.Write(p.Tint); }
            foreach (var p in parts) for (int i = 0; i < p.P.Length; i++)
            {
                for (int j = 0; j < 3; j++) w2.Write((ushort)(sz[j] < 1e-9f ? 0 : Mathf.RoundToInt((p.P[i][j] - lo[j]) / sz[j] * 65535))); for (int j = 0; j < 3; j++) w2.Write((sbyte)Mathf.RoundToInt(p.N[i][j] * 127)); w2.Write((byte)Mathf.RoundToInt(Mathf.Clamp01(p.A[i]) * 255));
                uint d = p.D[i]; w2.Write((byte)(d >> 16)); w2.Write((byte)(d >> 8)); w2.Write((byte)d); w2.Write((byte)(d >> 24));
            }
            int off = 0; bool wide = total > 65535; foreach (var p in parts) { foreach (int i in p.I) if (wide) w2.Write(i + off); else w2.Write((ushort)(i + off)); off += p.P.Length; }
        }

        /// <summary>"steel_paint#D9A21B+2.5"</summary>
        static void Material(string s, Part p, string model)
        {
            string layer = s, tint = "FFFFFF"; p.Glow = 0; int plus = s.LastIndexOf('+'), hash = s.IndexOf('#');
            if (plus > 0) { float.TryParse(s.Substring(plus + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out p.Glow); s = s.Substring(0, plus); } if (hash > 0) { layer = s.Substring(0, hash); tint = s.Substring(hash + 1); } else layer = s;
            p.Layer = Array.IndexOf(DBF.Game.Models.Layers, layer); if (p.Layer < 0) { Debug.LogWarning($"BUILD {model}: no surface called {layer}"); p.Layer = 9; } uint c = uint.TryParse(tint, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var q) ? q : 0xFFFFFF; p.Tint = (c >> 16 & 255) | (c & 0xFF00) | (c & 255) << 16 | 0xFF000000;
            p.Through = layer switch { "fabric" => .75f, "paper" => .7f, "foliage" => .8f, "glass" => .5f, _ => 0 };
        }

        static readonly Vector3[] Fan = Enumerable.Range(0, 48).Select(i => { float r = Mathf.Sqrt((i + .5f) / 48), a = i * 2.39996f; return new Vector3(r * Mathf.Cos(a), Mathf.Sqrt(1 - r * r), r * Mathf.Sin(a)); }).ToArray();
        static void Shade(List<Part> parts)
        {
            var made = new List<UnityEngine.Object>(); var bb = new Bounds(parts[0].P[0], Vector3.zero); foreach (var p in parts) foreach (var v in p.P) bb.Encapsulate(v); float size = Mathf.Max(bb.size.x, Mathf.Max(bb.size.y, bb.size.z)), reach = Mathf.Clamp(size * .4f, .04f, 1.4f), k = size < 1 ? 1 / size : 1;
            foreach (var p in parts) { if (p.Layer == 19) continue; var g = new GameObject("t"); var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = p.P.Select(v => v * k).ToArray(), triangles = p.I }; var c = g.AddComponent<MeshCollider>(); c.cookingOptions = MeshColliderCookingOptions.None; c.sharedMesh = m; made.Add(g); made.Add(m); }
            Physics.SyncTransforms(); var qp = new QueryParameters(~0, false, QueryTriggerInteraction.Ignore, true); float L = reach * k;
            foreach (var p in parts)
            {
                int n = p.P.Length; var cm = new NativeArray<RaycastCommand>(n * 48, Allocator.TempJob); var hit = new NativeArray<RaycastHit>(n * 48, Allocator.TempJob); var mid = new Vector3[n]; var many = new int[n];
                for (int i = 0; i < p.I.Length; i += 3) { var c = (p.P[p.I[i]] + p.P[p.I[i + 1]] + p.P[p.I[i + 2]]) / 3; for (int a = 0; a < 3; a++) { mid[p.I[i + a]] += c; many[p.I[i + a]]++; } }
                for (int i = 0; i < n; i++) { var nn = p.N[i]; var q = Quaternion.FromToRotation(Vector3.up, nn) * Quaternion.Euler(0, i * 137.5f % 360, 0); var from = many[i] > 0 ? Vector3.Lerp(p.P[i], mid[i] / many[i], .4f) : p.P[i]; from += nn * Mathf.Max(0, Vector3.Dot(p.P[i] - from, nn)); var at = from * k + nn * .0025f; for (int j = 0; j < 48; j++) cm[i * 48 + j] = new RaycastCommand(Physics.defaultPhysicsScene, at, q * Fan[j], qp, L); }
                RaycastCommand.ScheduleBatch(cm, hit, 512).Complete(); var bad = new bool[n]; for (int i = 0; i < n; i++) { float s = 0; int back = 0; for (int j = 0; j < 48; j++) { var h = hit[i * 48 + j]; if (h.normal == Vector3.zero) continue; float d = 1 - h.distance / L; s += d * d; if (Vector3.Dot(h.normal, cm[i * 48 + j].direction) > 0) back++; } p.A[i] = Mathf.Pow(s / 48, .8f); bad[i] = back > 20; } cm.Dispose(); hit.Dispose();
                for (int pass = 0; pass < 3; pass++) { var sum = new float[n]; var cnt = new int[n]; for (int i = 0; i < p.I.Length; i += 3) for (int a = 0; a < 3; a++) { int u = p.I[i + a]; if (!bad[u]) continue; for (int c = 1; c < 3; c++) { int v = p.I[i + (a + c) % 3]; if (!bad[v]) { sum[u] += p.A[v]; cnt[u]++; } } } bool any = false; for (int i = 0; i < n; i++) if (cnt[i] > 0) { p.A[i] = Mathf.Lerp(sum[i] / cnt[i], 1, .25f); bad[i] = false; any = true; } if (!any) break; }
            }
            foreach (var x in made) UnityEngine.Object.DestroyImmediate(x);
        }
    }
}
