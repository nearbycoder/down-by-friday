using System.Collections.Generic;
using UnityEngine;

namespace DBF.Game
{
    /// <summary>
    /// The one box every building is made of. Positions are not metres: they are corners of a unit box (-1..1) and the normal is also the direction of the rounding,
    /// so the shader can stretch it to any size (inner * (half - bevel) + normal * bevel) and the edge keeps the same radius.
    /// </summary>
    public static class PieceMesh
    {
        static Mesh plain, broken, chunk, shade;
        /// <summary>Whole pieces: 108 triangles.</summary>
        public static Mesh Plain => plain ? plain : plain = Box("piece", 1, 1, 1);
        /// <summary>Pieces with a torn side: enough points for a ragged outline.</summary>
        public static Mesh Broken => broken ? broken : broken = Box("piece torn", 7, 7, 3);
        /// <summary>Rubble.</summary>
        public static Mesh Chunk => chunk ? chunk : chunk = Box("piece rubble", 3, 3, 2);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { plain = broken = chunk = shade = null; }

        static Mesh Box(string name, int nx, int ny, int nz)
        {
            var p = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); int[] cells = { nx, ny, nz };
            for (int ax = 0; ax < 3; ax++) for (int s = -1; s <= 1; s += 2)
            {
                int ua = (ax + 1) % 3, va = (ax + 2) % 3; var us = Stations(cells[ua]); var vs = Stations(cells[va]); int b = p.Count;
                foreach (var (v, vt) in vs) foreach (var (u, ut) in us)
                {
                    var q = Vector3.zero; q[ax] = s; q[ua] = u; q[va] = v; var d = Vector3.zero; d[ax] = s; d[ua] = ut; d[va] = vt; p.Add(q); n.Add(d.normalized);
                }
                int w = us.Count; for (int j = 0; j + 1 < vs.Count; j++) for (int i = 0; i + 1 < w; i++) { int a = b + j * w + i, c = a + w; if (s > 0) { t.Add(a); t.Add(a + 1); t.Add(c); t.Add(a + 1); t.Add(c + 1); t.Add(c); } else { t.Add(a); t.Add(c); t.Add(a + 1); t.Add(a + 1); t.Add(c); t.Add(c + 1); } }
            }
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave }; m.SetVertices(p); m.SetNormals(n); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 60); m.UploadMeshData(true); return m;
        }
        // along one axis: the 45 degree line, the flat's edge, points between, and the same again
        static List<(float, float)> Stations(int cells) { var l = new List<(float, float)> { (-1, -1) }; for (int i = 0; i <= cells; i++) l.Add((-1 + 2f * i / cells, 0)); l.Add((1, 1)); return l; }

        /// <summary>A pleated paper lampshade with its bulb, 0.44 m wide, hanging from the origin. Vertex data as the model importer writes it.</summary>
        public static Mesh Shade
        {
            get
            {
                if (shade) return shade; var p = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var a = new List<Vector4>(); var b = new List<Vector4>(); var t = new List<int>(); const int R = 28;
                void Turn(Vector2[] prof, float layer, float glow, float through, Vector3 tint, float pleat)
                {
                    int s = p.Count; for (int y = 0; y < prof.Length; y++) for (int x = 0; x <= R; x++) { float q = x / (float)R * Mathf.PI * 2; float r = prof[y].x * (1 + (x % 2) * pleat); p.Add(new Vector3(Mathf.Sin(q) * r, prof[y].y, Mathf.Cos(q) * r)); var e = prof[Mathf.Min(y + 1, prof.Length - 1)] - prof[Mathf.Max(y - 1, 0)]; var d = new Vector3(Mathf.Sin(q) * e.y, -e.x, Mathf.Cos(q) * e.y).normalized; n.Add(d); c.Add(new Color(1, 1, 1, 0)); a.Add(new Vector4(layer, glow, 1, through)); b.Add(tint); }
                    for (int y = 0; y + 1 < prof.Length; y++) for (int x = 0; x < R; x++) { int i = s + y * (R + 1) + x, j = i + R + 1; t.Add(i); t.Add(i + 1); t.Add(j); t.Add(i + 1); t.Add(j + 1); t.Add(j); }
                }
                Turn(new[] { new Vector2(.205f, -.30f), new Vector2(.225f, -.29f), new Vector2(.215f, -.26f), new Vector2(.16f, -.13f), new Vector2(.085f, -.03f), new Vector2(.02f, -.02f), new Vector2(.012f, .02f) }, Surfaces.Paper, 0, 1, new Vector3(1, .86f, .62f), .045f);
                Turn(new[] { new Vector2(.001f, -.33f), new Vector2(.035f, -.315f), new Vector2(.05f, -.28f), new Vector2(.035f, -.24f), new Vector2(.02f, -.20f) }, Surfaces.Paper, -4, 0, new Vector3(1, .93f, .80f), 0);
                shade = new Mesh { name = "lampshade", hideFlags = HideFlags.DontSave }; shade.SetVertices(p); shade.SetNormals(n); shade.SetColors(c); shade.SetUVs(0, a); shade.SetUVs(1, b); shade.SetTriangles(t, 0); shade.RecalculateBounds(); shade.UploadMeshData(true); return shade;
            }
        }
    }
}
