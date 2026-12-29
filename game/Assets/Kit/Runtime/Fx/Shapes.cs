using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kit
{
    /// <summary>Meshes from code for grounds, water, cards and stand-ins: turned profiles, noisy boulders, terrain, leaves. All have normals, tangents and UVs.</summary>
    public static class Shapes
    {
        public static float Fbm(Vector3 p, int oct = 5) { float s = 0, a = .5f; for (int i = 0; i < oct; i++) { s += a * (Mathf.PerlinNoise(p.x + 31.7f, p.y + p.z * .73f + 11.3f) + Mathf.PerlinNoise(p.y + 71.1f, p.z - p.x * .61f + 47.9f) + Mathf.PerlinNoise(p.z + 13.3f, p.x + p.y * .57f + 91.7f) - 1.5f) * .67f; a *= .5f; p = p * 2.03f + new Vector3(5.1f, 2.7f, 8.3f); } return s; }
        static Mesh Done(string n, List<Vector3> v, List<Vector2> uv, List<int> t, List<Color> c = null) { var m = new Mesh { name = n, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetUVs(0, uv); if (c != null) m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m; }
        static void Grid(List<int> t, int w, int h, bool flip = false) { for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int a = y * (w + 1) + x, b = a + 1, c = a + w + 1, d = c + 1; if (flip) t.AddRange(new[] { a, b, c, b, d, c }); else t.AddRange(new[] { a, c, b, b, c, d }); } }
        /// <summary>A flat sheet, facing up.</summary>
        public static Mesh Sheet(Vector2 size, int cells = 1) => Ground(size, cells, null, "Sheet");
        /// <summary>Ground from a height function of world x and z.</summary>
        public static Mesh Ground(Vector2 size, int cells, Func<float, float, float> h, string name = "Ground") { var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); for (int z = 0; z <= cells; z++) for (int x = 0; x <= cells; x++) { float X = (x / (float)cells - .5f) * size.x, Z = (z / (float)cells - .5f) * size.y; v.Add(new Vector3(X, h?.Invoke(X, Z) ?? 0, Z)); uv.Add(new Vector2(x / (float)cells, z / (float)cells)); } Grid(t, cells, cells); return Done(name, v, uv, t); }
        /// <summary>A card facing -z, for sprites, side-on water and backdrops.</summary>
        public static Mesh Card(float w, float h, Vector2 pivot) { var v = new List<Vector3> { new(-w * pivot.x, -h * pivot.y), new(w * (1 - pivot.x), -h * pivot.y), new(-w * pivot.x, h * (1 - pivot.y)), new(w * (1 - pivot.x), h * (1 - pivot.y)) }; var m = Done("Card", v, new List<Vector2> { new(0, 0), new(1, 0), new(0, 1), new(1, 1) }, new List<int> { 0, 2, 1, 1, 2, 3 }); m.SetColors(new[] { Color.white, Color.white, Color.white, Color.white }); return m; }
        /// <summary>Turned on a lathe: points are (radius, height), from bottom to top. Points are rounded with a smooth curve.</summary>
        public static Mesh Lathe(IList<Vector2> p, int around = 48, int smooth = 6, bool inside = false) => Lathe(p, around, smooth, inside, null);
        public static Mesh Lathe(IList<Vector2> p, int around, int smooth, bool inside, Func<Vector3, Vector3> bend)
        {
            var q = new List<Vector2>(); for (int i = 0; i < p.Count - 1; i++) for (int k = 0; k < smooth; k++) { float s = k / (float)smooth; Vector2 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Count - 1)]; q.Add(.5f * (2 * b + (c - a) * s + (2 * a - 5 * b + 4 * c - d) * s * s + (3 * b - a - 3 * c + d) * s * s * s)); } q.Add(p[^1]);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); for (int y = 0; y < q.Count; y++) for (int x = 0; x <= around; x++) { float a = x / (float)around * Mathf.PI * 2; var o = new Vector3(Mathf.Sin(a) * Mathf.Max(q[y].x, 0), q[y].y, Mathf.Cos(a) * Mathf.Max(q[y].x, 0)); v.Add(bend == null ? o : bend(o)); uv.Add(new Vector2(x / (float)around, y / (float)(q.Count - 1))); } Grid(t, around, q.Count - 1, !inside); var m = Done("Lathe", v, uv, t); Weld(m, around + 1); return m;
        }
        // the first and last column of a turned thing are the same edge: give them one normal
        static void Weld(Mesh m, int w) { var n = m.normals; for (int i = 0; i + w - 1 < n.Length; i += w) n[i] = n[i + w - 1] = (n[i] + n[i + w - 1]).normalized; m.normals = n; }
        /// <summary>A boulder, a cloud of leaves, a lump of snow: a sphere pushed about by noise. Flat cuts give broken stone.</summary>
        public static Mesh Rock(int seed, float rough = .35f, float freq = 1.3f, int cuts = 7, int detail = 40)
        {
            var r = new System.Random(seed); var o = new Vector3(seed * 3.7f % 50, seed * 1.9f % 50, seed * 7.1f % 50); var pn = new Vector4[cuts]; for (int i = 0; i < cuts; i++) { var n = new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1).normalized; pn[i] = new Vector4(n.x, n.y, n.z, .62f + .3f * (float)r.NextDouble()); }
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); int w = detail * 2; for (int y = 0; y <= detail; y++) for (int x = 0; x <= w; x++) { float a = x / (float)w * Mathf.PI * 2, b = y / (float)detail * Mathf.PI; if (x == w) a = 0; var d = new Vector3(Mathf.Sin(b) * Mathf.Sin(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Cos(a)); float R = 1; foreach (var c in pn) { float k = Vector3.Dot(d, c); if (k > .01f) R = Mathf.Min(R, Mathf.Lerp(c.w / k, R, .08f)); } R *= 1 + rough * Fbm(d * freq + o); v.Add(d * R); uv.Add(new Vector2(x / (float)w, y / (float)detail)); }
            Grid(t, w, detail, true); var m = Done("Rock", v, uv, t); Weld(m, w + 1); return m;
        }
        /// <summary>Many leaves in a crown round the origin; each leaf is a bent card with its own turn. Normals lean outwards so the crown shades as one body.</summary>
        public static Mesh Leaves(int seed, int count, float radius, float size, Func<Vector3, bool> where = null)
        {
            var r = new System.Random(seed); float F() => (float)r.NextDouble(); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            for (int i = 0, guard = 0; i < count && guard < count * 20; guard++) { var d = new Vector3(F() * 2 - 1, F() * 2 - 1, F() * 2 - 1); if (d.sqrMagnitude > 1 || d.sqrMagnitude < .25f || (where != null && !where(d))) continue; i++; var at = d * radius; var q = Quaternion.LookRotation((d.normalized + new Vector3(F() - .5f, F() * .8f - .1f, F() - .5f)).normalized, UnityEngine.Random.onUnitSphere) * Quaternion.Euler(F() * 50 - 25, F() * 50 - 25, F() * 360); float s = size * (.7f + .6f * F()); int b = v.Count; float tone = .75f + .5f * F(); for (int k = 0; k < 5; k++) for (int j = -1; j <= 1; j++) { float y = k / 4f, wd = .42f * Mathf.Sin(Mathf.PI * Mathf.Pow(y, .75f)) + .01f; var l = new Vector3(j * wd, y - .5f, -.12f * j * j - .25f * (y - .5f) * (y - .5f)) * s; v.Add(at + q * l); n.Add((q * Vector3.forward * .55f + d.normalized * .8f).normalized); uv.Add(new Vector2(j * .5f + .5f, y)); c.Add(new Color(tone, tone * (.95f + .1f * F()), tone * .8f, d.magnitude)); } for (int k = 0; k < 4; k++) for (int j = 0; j < 2; j++) { int a = b + k * 3 + j; t.AddRange(new[] { a, a + 3, a + 1, a + 1, a + 3, a + 4 }); } }
            var m = new Mesh { name = "Leaves", indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
        /// <summary>Grass, reeds or fur: bent blades wherever place() says so. place gets a random point -.5 to .5 and returns the foot (w is the blade height, 0 for none).</summary>
        public static Mesh Grass(int seed, int count, float width, Func<Vector2, Vector4> place)
        {
            var r = new System.Random(seed); float F() => (float)r.NextDouble(); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            for (int i = 0; i < count; i++) { var p = place(new Vector2(F() - .5f, F() - .5f)); if (p.w <= 0) continue; float a = F() * 6.283f, h = p.w * (.6f + .7f * F()), lean = (.2f + .5f * F()) * h; var side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var fwd = new Vector3(-side.z, 0, side.x); int b = v.Count; float tone = .7f + .5f * F(); for (int k = 0; k <= 3; k++) { float y = k / 3f, w = width * (1 - y * y) * (.7f + .6f * F()) + .001f; var q = new Vector3(p.x, p.y, p.z) + Vector3.up * (h * y * (1 - .15f * y)) + fwd * (lean * y * y); for (int j = -1; j <= 1; j += 2) { v.Add(q + side * (w * j * .5f)); n.Add((Vector3.up + fwd * (.5f - y) + side * (j * .4f)).normalized); uv.Add(new Vector2(j * .5f + .5f, y)); c.Add(new Color(tone * (.55f + .45f * y), tone * (.55f + .45f * y), tone * (.45f + .4f * y), y)); } } for (int k = 0; k < 3; k++) { int d = b + k * 2; t.AddRange(new[] { d, d + 2, d + 1, d + 1, d + 2, d + 3 }); } }
            var m = new Mesh { name = "Grass", indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
        /// <summary>A light cone for Kit/Beam: tip at the origin, opening along -y.</summary>
        public static Mesh Beam(float tip, float end, float length, int around = 32) { var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); for (int y = 0; y <= 8; y++) for (int x = 0; x <= around; x++) { float a = x / (float)around * Mathf.PI * 2, k = y / 8f, r = Mathf.Lerp(tip, end, k); v.Add(new Vector3(Mathf.Sin(a) * r, -k * length, Mathf.Cos(a) * r)); uv.Add(new Vector2(x / (float)around, k)); } Grid(t, around, 8); var m = Done("Beam", v, uv, t); Weld(m, around + 1); return m; }
        public static GameObject Put(string name, Mesh m, Material mat, Vector3 at, Quaternion? turn = null, Vector3? scale = null, Transform under = null) { var g = new GameObject(name); if (under) g.transform.SetParent(under, false); g.transform.localPosition = at; g.transform.localRotation = turn ?? Quaternion.identity; g.transform.localScale = scale ?? Vector3.one; g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat; return g; }
    }
}
