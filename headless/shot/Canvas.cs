using System;
using System.IO;
using System.IO.Compression;

namespace DBF.Shot
{
    /// Just enough of a painter: convex polygons, discs and thick lines, 2x2 supersampled on save.
    public sealed class Canvas
    {
        public readonly int W, H; readonly float[] p;
        public Canvas(int w, int h) { W = w; H = h; p = new float[w * h * 3]; }
        public void Put(int x, int y, float r, float g, float b, float a) { if ((uint)x >= (uint)W || (uint)y >= (uint)H) return; int i = (y * W + x) * 3; p[i] += (r - p[i]) * a; p[i + 1] += (g - p[i + 1]) * a; p[i + 2] += (b - p[i + 2]) * a; }
        public void Rect(int x0, int y0, int x1, int y1, float r, float g, float b, float a = 1) { for (int y = Math.Max(0, y0); y < Math.Min(H, y1); y++) for (int x = Math.Max(0, x0); x < Math.Min(W, x1); x++) Put(x, y, r, g, b, a); }
        public void Poly(ReadOnlySpan<float> q, float r, float g, float b, float a, int cx0, int cy0, int cx1, int cy1)
        {
            int n = q.Length / 2; float y0 = 1e9f, y1 = -1e9f; for (int i = 0; i < n; i++) { y0 = Math.Min(y0, q[i * 2 + 1]); y1 = Math.Max(y1, q[i * 2 + 1]); }
            for (int y = Math.Max(cy0, (int)y0); y <= Math.Min(cy1 - 1, (int)y1); y++)
            {
                float yc = y + .5f, l = 1e9f, h = -1e9f;
                for (int i = 0; i < n; i++)
                {
                    float ax = q[i * 2], ay = q[i * 2 + 1], bx = q[(i + 1) % n * 2], by = q[(i + 1) % n * 2 + 1];
                    if ((ay <= yc) == (by <= yc)) continue; float x = ax + (yc - ay) / (by - ay) * (bx - ax); l = Math.Min(l, x); h = Math.Max(h, x);
                }
                for (int x = Math.Max(cx0, (int)MathF.Ceiling(l - .5f)); x <= Math.Min(cx1 - 1, (int)MathF.Floor(h - .5f)); x++) Put(x, y, r, g, b, a);
            }
        }
        public void Disc(float cx, float cy, float rad, float r, float g, float b, int cx0, int cy0, int cx1, int cy1)
        {
            for (int y = Math.Max(cy0, (int)(cy - rad)); y <= Math.Min(cy1 - 1, (int)(cy + rad)); y++) for (int x = Math.Max(cx0, (int)(cx - rad)); x <= Math.Min(cx1 - 1, (int)(cx + rad)); x++)
                { float dx = x + .5f - cx, dy = y + .5f - cy, d = dx * dx + dy * dy; if (d > rad * rad) continue; float k = 1 - .5f * MathF.Sqrt(((dx + rad * .3f) * (dx + rad * .3f) + (dy + rad * .3f) * (dy + rad * .3f)) / (rad * rad * 1.7f)); Put(x, y, r * k * 1.4f, g * k * 1.4f, b * k * 1.4f, 1); }
        }
        public void Line(float x0, float y0, float x1, float y1, float w, float r, float g, float b, int cx0, int cy0, int cx1, int cy1)
        {
            float dx = x1 - x0, dy = y1 - y0, l = MathF.Sqrt(dx * dx + dy * dy); if (l < .01f) return; float nx = -dy / l * w / 2, ny = dx / l * w / 2;
            Poly(stackalloc float[] { x0 + nx, y0 + ny, x1 + nx, y1 + ny, x1 - nx, y1 - ny, x0 - nx, y0 - ny }, r, g, b, 1, cx0, cy0, cx1, cy1);
        }
        public void Save(string path)
        {
            int w = W / 2, h = H / 2; var raw = new byte[(w * 3 + 1) * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) for (int c = 0; c < 3; c++)
                    { float v = (p[((y * 2) * W + x * 2) * 3 + c] + p[((y * 2) * W + x * 2 + 1) * 3 + c] + p[((y * 2 + 1) * W + x * 2) * 3 + c] + p[((y * 2 + 1) * W + x * 2 + 1) * 3 + c]) / 4; raw[y * (w * 3 + 1) + 1 + x * 3 + c] = (byte)Math.Clamp(v * 255 + .5f, 0, 255); }
            using var f = File.Create(path); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var hd = new byte[13]; BE(hd, 0, w); BE(hd, 4, h); hd[8] = 8; hd[9] = 2; Chunk(f, "IHDR", hd);
            using (var ms = new MemoryStream()) { using (var z = new ZLibStream(ms, CompressionLevel.Fastest, true)) z.Write(raw); Chunk(f, "IDAT", ms.ToArray()); }
            Chunk(f, "IEND", Array.Empty<byte>());
        }
        static void BE(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }
        static uint[] tab;
        static void Chunk(Stream f, string t, byte[] d)
        {
            if (tab == null) { tab = new uint[256]; for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; tab[i] = c; } }
            var b = new byte[d.Length + 12]; BE(b, 0, d.Length); for (int i = 0; i < 4; i++) b[4 + i] = (byte)t[i]; d.CopyTo(b, 8);
            uint r = 0xffffffff; for (int i = 4; i < d.Length + 8; i++) r = tab[(r ^ b[i]) & 255] ^ (r >> 8); BE(b, d.Length + 8, (int)~r); f.Write(b);
        }
    }
}
