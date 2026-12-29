using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DBF.Game
{
    /// <summary>
    /// Every bloodshot model as one mesh. Resources/Models/&lt;name&gt;.bytes, written by DBF.EditorTools.ModelBake from models/out/&lt;name&gt;.bsm.
    /// Vertex data: position, normal, color = dye (sRGB) with its amount in a, uv0 = (surface layer, glow, baked ambient occlusion, translucency), uv1.rgb = tint (sRGB).
    /// </summary>
    public static class Models
    {
        static readonly Dictionary<string, Mesh> had = new Dictionary<string, Mesh>();
        public static readonly string[] Layers = { "brick_red", "brick_stock", "brick_white", "plaster", "timber_raw", "timber_varnish", "timber_paint", "concrete", "concrete_wet", "steel_paint", "steel_rust", "steel_bare", "iron_cast", "brass", "slate", "tile_clay", "stone", "marble", "enamel", "glass", "fabric", "leather", "rubber", "paper", "wall_floral", "wall_stripe", "wall_damask", "wall_nursery", "wall_tile", "asphalt", "earth", "foliage" };
        /// <summary>Null when there is no such model.</summary>
        public static Mesh Get(string name)
        {
            if (string.IsNullOrEmpty(name)) return null; if (had.TryGetValue(name, out var m) && (m || ReferenceEquals(m, null))) return m;
            var t = Resources.Load<TextAsset>("Models/" + name); if (!t) { had[name] = null; return null; }
            m = Read(t.bytes, name); Resources.UnloadAsset(t); had[name] = m; return m;
        }
        public static bool Has(string name) => Get(name) != null;
        public static void Forget() => had.Clear();

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct V { public Vector3 P; public uint N; public uint Dye; public Vector4 A; public uint Tint; }
        static readonly VertexAttributeDescriptor[] layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4),
        };
        const int Plain = 0x314D4244, Packed = 0x324D4244; const int Head = 40, PerPart = 20, PerVertex = 14;
        /// <summary>The same model, laid out so that zip can halve it again: one stream per byte of a corner, each as the difference to the corner before, and triangles as steps back from the newest corner.</summary>
        public static byte[] Pack(byte[] b)
        {
            if (BitConverter.ToInt32(b, 0) != Plain) return b; int parts = BitConverter.ToInt32(b, 4), nv = BitConverter.ToInt32(b, 8), ni = BitConverter.ToInt32(b, 12), v = Head + parts * PerPart, x = v + nv * PerVertex; bool wide = nv > 65535; int each = wide ? 3 : 2; var r = new byte[x + ni * each]; Buffer.BlockCopy(b, 0, r, 0, v); BitConverter.GetBytes(Packed).CopyTo(r, 0);
            for (int a = 0; a < 3; a++) { int was = 0; for (int i = 0; i < nv; i++) { int now = BitConverter.ToUInt16(b, v + i * PerVertex + a * 2), d = now - was; was = now; r[v + nv * (a * 2) + i] = (byte)d; r[v + nv * (a * 2 + 1) + i] = (byte)(d >> 8); } }
            for (int a = 6; a < PerVertex; a++) { int was = 0; for (int i = 0; i < nv; i++) { int now = b[v + i * PerVertex + a]; r[v + nv * a + i] = (byte)(now - was); was = now; } }
            int top = 0; for (int i = 0; i < ni; i++) { int k = wide ? BitConverter.ToInt32(b, x + i * 4) : BitConverter.ToUInt16(b, x + i * 2), d = top - k; if (k >= top) top = k + 1; uint z = (uint)((d << 1) ^ (d >> 31)); for (int j = 0; j < each; j++) r[x + ni * j + i] = (byte)(z >> (8 * j)); }
            return r;
        }
        public static byte[] Unpack(byte[] r)
        {
            int parts = BitConverter.ToInt32(r, 4), nv = BitConverter.ToInt32(r, 8), ni = BitConverter.ToInt32(r, 12), v = Head + parts * PerPart, x = v + nv * PerVertex; bool wide = nv > 65535; int each = wide ? 3 : 2, step = wide ? 4 : 2; var b = new byte[x + ni * step]; Buffer.BlockCopy(r, 0, b, 0, v);
            for (int a = 0; a < 3; a++) { int now = 0, lo = v + nv * (a * 2), hi = lo + nv, w = v + a * 2; for (int i = 0; i < nv; i++, w += PerVertex) { now += r[lo + i] | r[hi + i] << 8; b[w] = (byte)now; b[w + 1] = (byte)(now >> 8); } }
            for (int a = 6; a < PerVertex; a++) { int now = 0, s = v + nv * a, w = v + a; for (int i = 0; i < nv; i++, w += PerVertex) { now += r[s + i]; b[w] = (byte)now; } }
            int top = 0; for (int i = 0, w = x; i < ni; i++, w += step) { uint z = 0; for (int j = 0; j < each; j++) z |= (uint)r[x + ni * j + i] << (8 * j); int d = (int)(z >> 1) ^ -(int)(z & 1), k = top - d; if (k >= top) top = k + 1; b[w] = (byte)k; b[w + 1] = (byte)(k >> 8); if (wide) { b[w + 2] = (byte)(k >> 16); b[w + 3] = 0; } }
            return b;
        }
        static Mesh Read(byte[] b, string name)
        {
            int o = 0; int I() { int v = BitConverter.ToInt32(b, o); o += 4; return v; } float F() { float v = BitConverter.ToSingle(b, o); o += 4; return v; } ushort S() { ushort v = BitConverter.ToUInt16(b, o); o += 2; return v; }
            int kind = I(); if (kind == Packed) { b = Unpack(b); o = 4; } else if (kind != Plain) { Debug.LogError("not a model: " + name); return null; }
            int parts = I(), nv = I(), ni = I(); var lo = new Vector3(F(), F(), F()); var sz = new Vector3(F(), F(), F()); var pv = new int[parts]; var pa = new Vector4[parts]; var pt = new uint[parts];
            for (int i = 0; i < parts; i++) { pv[i] = I(); pa[i] = new Vector4(I(), F(), 1, F()); pt[i] = (uint)I(); }
            var v = new V[nv]; int p = 0, left = parts > 0 ? pv[0] : 0;
            for (int i = 0; i < nv; i++)
            {
                while (left == 0) left = pv[++p]; left--;
                var a = pa[p]; float x = S() / 65535f, y = S() / 65535f, z = S() / 65535f; uint n = (uint)(b[o] | b[o + 1] << 8 | b[o + 2] << 16); a.z = 1 - b[o + 3] / 255f; o += 4; uint d = (uint)I();
                v[i] = new V { P = new Vector3(lo.x + sz.x * x, lo.y + sz.y * y, lo.z + sz.z * z), N = n, Dye = d, A = a, Tint = pt[p] };
            }
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave }; m.SetVertexBufferParams(nv, layout); m.SetVertexBufferData(v, 0, 0, nv);
            if (nv > 65535) { var ix = new int[ni]; Buffer.BlockCopy(b, o, ix, 0, ni * 4); m.SetIndexBufferParams(ni, IndexFormat.UInt32); m.SetIndexBufferData(ix, 0, 0, ni); }
            else { var ix = new ushort[ni]; Buffer.BlockCopy(b, o, ix, 0, ni * 2); m.SetIndexBufferParams(ni, IndexFormat.UInt16); m.SetIndexBufferData(ix, 0, 0, ni); }
            m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, ni)); m.bounds = new Bounds(lo + sz * .5f, sz); m.UploadMeshData(true); return m;
        }
    }
}
