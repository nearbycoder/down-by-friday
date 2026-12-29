// The drawing side of the screens: colours, type, paper, enamel, stamps, icons and buttons. Everything is a vector or a small baked texture.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace DBF.Game
{
    public static class Ink
    {
        public static readonly Color Cream = C(0xF3E9D2), Yellow = C(0xE8B021), Red = C(0xA33B24), Black = C(0x1E2322), Teal = C(0x2F5D62), Buff = C(0xDDBF8A), Pink = C(0xE9C4B8), Blue = C(0x2B4A7A), Paper = C(0xEFE6D0), Grey = C(0x6B6A62), Green = C(0x4F6B3A), Clear = new Color(0, 0, 0, 0);
        static Color C(int h) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f, 1);
        public static Color A(this Color c, float a) { c.a = a; return c; }
        public static Color Mul(this Color c, float m) => new Color(Mathf.Clamp01(c.r * m), Mathf.Clamp01(c.g * m), Mathf.Clamp01(c.b * m), c.a);
        public static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);
    }

    public static class Kit
    {
        public static Font Head, Stencil, Body, Bold, Typed, Serif, SerifBold, Hand;
        public static float TextScale = 1f;
        static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
        static readonly Dictionary<Font, FontDefinition> defs = new Dictionary<Font, FontDefinition>();

        public static void Load()
        {
            if (Head) return;
            Font F(string n) => Resources.Load<Font>("DBFUI/" + n);
            Head = F("Head"); Stencil = F("Stencil"); Body = F("Body"); Bold = F("BodyBold"); Typed = F("Typed"); Serif = F("Serif"); SerifBold = F("SerifBold"); Hand = F("Hand");
        }
        public static Texture2D Tex(string n) { if (!tex.TryGetValue(n, out var t) || !t) { t = Resources.Load<Texture2D>("DBFUI/" + n); tex[n] = t; } return t; }
        public static T Font<T>(this T e, Font f) where T : VisualElement { if (f) { if (!defs.TryGetValue(f, out var d)) defs[f] = d = FontDefinition.FromFont(f); e.style.unityFontDefinition = d; } return e; }

        // ---- layout shorthands
        public static T Abs<T>(this T e, float? l = null, float? t = null, float? r = null, float? b = null) where T : VisualElement
        { var s = e.style; s.position = Position.Absolute; if (l != null) s.left = l.Value; if (t != null) s.top = t.Value; if (r != null) s.right = r.Value; if (b != null) s.bottom = b.Value; return e; }
        public static T Fill<T>(this T e) where T : VisualElement => e.Abs(0, 0, 0, 0);
        public static T Size<T>(this T e, float w, float h) where T : VisualElement { e.style.width = w; e.style.height = h; return e; }
        public static T W<T>(this T e, float w) where T : VisualElement { e.style.width = w; return e; }
        public static T H<T>(this T e, float h) where T : VisualElement { e.style.height = h; return e; }
        public static T Pad<T>(this T e, float t, float r, float b, float l) where T : VisualElement { var s = e.style; s.paddingTop = t; s.paddingRight = r; s.paddingBottom = b; s.paddingLeft = l; return e; }
        public static T Pad<T>(this T e, float a) where T : VisualElement => e.Pad(a, a, a, a);
        public static T Mar<T>(this T e, float t = 0, float r = 0, float b = 0, float l = 0) where T : VisualElement { var s = e.style; s.marginTop = t; s.marginRight = r; s.marginBottom = b; s.marginLeft = l; return e; }
        public static T Row<T>(this T e, Align a = Align.Center, Justify j = Justify.FlexStart, bool wrap = false) where T : VisualElement { var s = e.style; s.flexDirection = FlexDirection.Row; s.alignItems = a; s.justifyContent = j; if (wrap) s.flexWrap = Wrap.Wrap; return e; }
        public static T Col<T>(this T e, Align a = Align.Stretch, Justify j = Justify.FlexStart) where T : VisualElement { var s = e.style; s.flexDirection = FlexDirection.Column; s.alignItems = a; s.justifyContent = j; return e; }
        public static T Grow<T>(this T e, float g = 1) where T : VisualElement { e.style.flexGrow = g; e.style.flexShrink = 1; return e; }
        public static T Fix<T>(this T e) where T : VisualElement { e.style.flexShrink = 0; return e; }
        public static T Rot<T>(this T e, float deg) where T : VisualElement { e.style.rotate = new Rotate(Angle.Degrees(deg)); return e; }
        public static T Scl<T>(this T e, float s) where T : VisualElement { e.style.scale = new Scale(new Vector2(s, s)); return e; }
        public static T Off<T>(this T e, float x, float y) where T : VisualElement { e.style.translate = new Translate(x, y); return e; }
        public static T Op<T>(this T e, float o) where T : VisualElement { e.style.opacity = o; return e; }
        public static T Show<T>(this T e, bool on) where T : VisualElement { e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; return e; }
        public static T NoPick<T>(this T e) where T : VisualElement { e.pickingMode = PickingMode.Ignore; return e; }
        public static T In<T>(this T e, VisualElement p) where T : VisualElement { p.Add(e); return e; }
        public static T Bg<T>(this T e, Color c) where T : VisualElement { e.style.backgroundColor = c; return e; }
        public static VisualElement Box(VisualElement p = null, bool pick = false) { var e = new VisualElement { pickingMode = pick ? PickingMode.Position : PickingMode.Ignore }; p?.Add(e); return e; }

        public static Label Text(string s, Font f, float size, Color c, TextAnchor a = TextAnchor.UpperLeft, bool wrap = false)
        {
            var l = new Label(s) { pickingMode = PickingMode.Ignore, enableRichText = false };
            l.Font(f); var st = l.style; st.fontSize = size * TextScale; st.color = c; st.unityTextAlign = a; st.whiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap;
            st.marginLeft = st.marginRight = st.marginTop = st.marginBottom = 0; st.paddingLeft = st.paddingRight = st.paddingTop = st.paddingBottom = 0; return l;
        }
        public static Label Line(this Label l, float width, Color c) { l.style.unityTextOutlineWidth = width; l.style.unityTextOutlineColor = c; return l; }
        public static Label Track(this Label l, float px) { l.style.letterSpacing = px; return l; }

        // ---- numbers
        public static string Money(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) v = 0; bool n = v < 0; v = Math.Abs(v); string s; var ci = CultureInfo.InvariantCulture;
            if (v < 1e6) s = Math.Floor(v + 1e-6).ToString("#,0", ci);
            else { string[] u = { " million", " billion", " trillion", " quadrillion", " quintillion" }; int i = 0; double x = v / 1e6; while (x >= 1000 && i < u.Length - 1) { x /= 1000; i++; } s = x.ToString(x < 10 ? "0.00" : x < 100 ? "0.0" : "0", ci) + u[i]; }
            return (n ? "-£" : "£") + s;
        }
        public static string MoneyShort(double v)
        {
            if (v < 1e5) return Money(v); string[] u = { "k", "m", "bn", "tn", "qd", "qn" }; int i = 0; double x = v / 1e3; while (x >= 1000 && i < u.Length - 1) { x /= 1000; i++; } return "£" + x.ToString(x < 10 ? "0.00" : x < 100 ? "0.0" : "0", CultureInfo.InvariantCulture) + u[i];
        }
        public static string Tonnes(double t) => (t < 10 ? t.ToString("0.0", CultureInfo.InvariantCulture) : t.ToString("#,0", CultureInfo.InvariantCulture)) + (Math.Abs(t - 1) < .05 ? " tonne" : " tonnes");

        // ---- drawing helpers
        public static void Poly(Painter2D p, Color fill, params Vector2[] v) { p.fillColor = fill; p.BeginPath(); p.MoveTo(v[0]); for (int i = 1; i < v.Length; i++) p.LineTo(v[i]); p.ClosePath(); p.Fill(); }
        public static void Rect(Painter2D p, Rect r, Color c) { p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(r.xMin, r.yMin)); p.LineTo(new Vector2(r.xMax, r.yMin)); p.LineTo(new Vector2(r.xMax, r.yMax)); p.LineTo(new Vector2(r.xMin, r.yMax)); p.ClosePath(); p.Fill(); }
        public static void Disc(Painter2D p, Vector2 c, float r, Color col) { p.fillColor = col; p.BeginPath(); p.Arc(c, r, 0, 360); p.ClosePath(); p.Fill(); }
        public static void Stroke(Painter2D p, Color c, float w, params Vector2[] v) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); p.MoveTo(v[0]); for (int i = 1; i < v.Length; i++) p.LineTo(v[i]); p.Stroke(); }
        /// Tiled texture over a rectangle, multiplied by a tint.
        public static void Tiled(MeshGenerationContext m, Rect r, Texture2D t, Color c, float tile)
        {
            if (!t || r.width <= 0 || r.height <= 0) return; var d = m.Allocate(4, 6, t); float u = r.width / tile, v = r.height / tile;
            void V(float x, float y, float a, float b) => d.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = c, uv = new Vector2(a, b) });
            V(r.xMin, r.yMin, 0, v); V(r.xMax, r.yMin, u, v); V(r.xMax, r.yMax, u, 0); V(r.xMin, r.yMax, 0, 0);
            foreach (ushort i in new ushort[] { 0, 1, 2, 0, 2, 3 }) d.SetNextIndex(i);
        }
        /// Soft shadow round a rectangle: a frame of quads fading to nothing.
        public static void Shadow(MeshGenerationContext m, Rect r, float blur, float alpha, Vector2 off)
        {
            r.position += off; int n = 5; var d = m.Allocate(4 * (n + 1), 6 * 4 * n + 6);
            for (int k = 0; k <= n; k++)
            {
                float f = k / (float)n, g = (f - .5f) * blur * 2 + 0; float a = alpha * Mathf.Pow(1 - f, 1.8f); var q = new Rect(r.xMin - g, r.yMin - g, r.width + 2 * g, r.height + 2 * g); var c = new Color(.05f, .04f, .03f, a);
                void V(float x, float y) => d.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = c });
                V(q.xMin, q.yMin); V(q.xMax, q.yMin); V(q.xMax, q.yMax); V(q.xMin, q.yMax);
            }
            void I(int x) => d.SetNextIndex((ushort)x); I(0); I(1); I(2); I(0); I(2); I(3);
            for (int k = 0; k < n; k++) for (int s = 0; s < 4; s++) { int a = k * 4 + s, b = k * 4 + (s + 1) % 4, c = a + 4, e = b + 4; I(a); I(c); I(e); I(a); I(e); I(b); }
        }

        public static void Grad(MeshGenerationContext m, Rect r, Color top, Color bottom) { if (r.width <= 0 || r.height <= 0) return; var d = m.Allocate(4, 6); void V(float x, float y, Color c) => d.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = c }); V(r.xMin, r.yMin, top); V(r.xMax, r.yMin, top); V(r.xMax, r.yMax, bottom); V(r.xMin, r.yMax, bottom); d.SetNextIndex(0); d.SetNextIndex(1); d.SetNextIndex(2); d.SetNextIndex(0); d.SetNextIndex(2); d.SetNextIndex(3); }

        public static float Hash(int i) { uint x = (uint)i * 2654435761u; x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; return (x & 0xFFFFFF) / 16777216f; }
        public static float EaseOut(float t) { t = 1 - Mathf.Clamp01(t); return 1 - t * t * t; }
        public static float Back(float t) { t = Mathf.Clamp01(t) - 1; return 1 + 2.4f * t * t * t + 1.4f * t * t; }
    }

    public enum Sheet { Docket, Tag, Letter, Memo, Slip, Card, Leaf, Lined, Postcard, Board }

    /// A piece of paper: shape, shadow, grain, printed furniture. Children go on top.
    public sealed class Paper : VisualElement
    {
        public Sheet Kind; public Color Tint; public float Lift = 10; public int Seed; public bool Hole = true; public Color Edge = Ink.Clear;
        static readonly List<Vector2> pts = new List<Vector2>();
        public Paper(Sheet k, Color tint, int seed = 1) { Kind = k; Tint = tint; Seed = seed; generateVisualContent += Draw; }

        void Draw(MeshGenerationContext m)
        {
            var r = contentRect; r = new Rect(0, 0, layout.width, layout.height); if (float.IsNaN(r.width) || r.width < 4 || r.height < 4) return;
            Kit.Shadow(m, r, Lift, .34f, new Vector2(Lift * .15f, Lift * .45f)); Kit.Shadow(m, r, 3, .30f, new Vector2(0, 1.5f));
            var p = m.painter2D; Outline(r); void Path() { p.BeginPath(); p.MoveTo(pts[0]); for (int i = 1; i < pts.Count; i++) p.LineTo(pts[i]); p.ClosePath(); }
            p.fillColor = Tint; Path(); if (Kind == Sheet.Tag && Hole) { var h = HolePos(r); p.MoveTo(h + new Vector2(5, 0)); p.Arc(h, 5, 0, 360); p.ClosePath(); p.Fill(FillRule.OddEven); } else p.Fill();
            var g = Kit.Tex(Kind == Sheet.Board ? "board" : "grain"); var inner = new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2); if (Kind == Sheet.Tag) { inner = new Rect(r.x + 14, r.y + 1, r.width - 15, r.height - 2); }
            if (Kind == Sheet.Docket) inner = new Rect(r.x + 1, r.y + 5, r.width - 2, r.height - 10);
            Kit.Tiled(m, inner, g, new Color(1, 1, 1, Kind == Sheet.Board ? 1 : .8f), 256);
            // light along the top edge, shade along the bottom, so it reads as an object
            p.lineWidth = 1; p.strokeColor = new Color(1, 1, 1, .45f); p.BeginPath(); p.MoveTo(new Vector2(r.x + 3, r.y + 1)); p.LineTo(new Vector2(r.xMax - 3, r.y + 1)); p.Stroke();
            p.strokeColor = new Color(.2f, .12f, .05f, .28f); p.BeginPath(); p.MoveTo(new Vector2(r.x + 2, r.yMax - .5f)); p.LineTo(new Vector2(r.xMax - 2, r.yMax - .5f)); p.Stroke();
            switch (Kind)
            {
                case Sheet.Tag:
                    { var h = HolePos(r); p.strokeColor = Ink.Mix(Tint, Ink.Red, .55f); p.lineWidth = 3.5f; p.BeginPath(); p.Arc(h, 8, 0, 360); p.ClosePath(); p.Stroke(); break; }
                case Sheet.Slip:
                    p.strokeColor = Ink.Red.A(.35f); p.lineWidth = 1; for (float y = r.y + 44; y < r.yMax - 10; y += 26) { p.BeginPath(); p.MoveTo(new Vector2(r.x + 12, y)); p.LineTo(new Vector2(r.xMax - 12, y)); p.Stroke(); }
                    break;
                case Sheet.Lined:
                    p.strokeColor = Ink.Blue.A(.22f); p.lineWidth = 1; for (float y = r.y + 40; y < r.yMax - 8; y += 24) { p.BeginPath(); p.MoveTo(new Vector2(r.x + 4, y)); p.LineTo(new Vector2(r.xMax - 4, y)); p.Stroke(); }
                    p.strokeColor = Ink.Red.A(.35f); p.BeginPath(); p.MoveTo(new Vector2(r.x + 30, r.y + 3)); p.LineTo(new Vector2(r.x + 30, r.yMax - 3)); p.Stroke();
                    break;
                case Sheet.Letter:
                    // two folds
                    foreach (float f in new[] { .34f, .67f }) { float y = r.y + r.height * f; p.lineWidth = 1; p.strokeColor = new Color(.3f, .2f, .1f, .12f); p.BeginPath(); p.MoveTo(new Vector2(r.x + 1, y)); p.LineTo(new Vector2(r.xMax - 1, y)); p.Stroke(); p.strokeColor = new Color(1, 1, 1, .35f); p.BeginPath(); p.MoveTo(new Vector2(r.x + 1, y + 1)); p.LineTo(new Vector2(r.xMax - 1, y + 1)); p.Stroke(); }
                    break;
                case Sheet.Board:
                    p.strokeColor = new Color(0, 0, 0, .35f); p.lineWidth = 2; Path(); p.Stroke(); break;
            }
        }
        public static Vector2 HolePos(Rect r) => new Vector2(r.x + 15, r.y + r.height * .5f);
        void Outline(Rect r)
        {
            pts.Clear(); void P(float x, float y) => pts.Add(new Vector2(x, y));
            switch (Kind)
            {
                case Sheet.Tag: { float c = Mathf.Min(14, r.height * .3f); P(r.x + c, r.y); P(r.xMax, r.y); P(r.xMax, r.yMax); P(r.x + c, r.yMax); P(r.x, r.yMax - c); P(r.x, r.y + c); break; }
                case Sheet.Docket:   // perforated top and bottom
                    { int n = Mathf.Max(6, Mathf.RoundToInt(r.width / 9)); float s = r.width / n; for (int i = 0; i <= n; i++) { P(r.x + i * s, r.y + (i % 2 == 0 ? 3.5f : 0)); } for (int i = n; i >= 0; i--) P(r.x + i * s, r.yMax - (i % 2 == 0 ? 3.5f : 0)); break; }
                case Sheet.Slip:     // torn along the bottom
                    { P(r.x, r.y); P(r.xMax, r.y); int n = Mathf.Max(8, Mathf.RoundToInt(r.width / 11)); for (int i = n; i >= 0; i--) P(r.x + r.width * i / n, r.yMax - Kit.Hash(Seed * 97 + i) * 6); break; }
                case Sheet.Leaf: { P(r.x, r.y); P(r.xMax, r.y); P(r.xMax, r.yMax - 5); P(r.xMax - 5, r.yMax); P(r.x, r.yMax); break; }
                case Sheet.Card: { float c = 3; P(r.x + c, r.y); P(r.xMax - c, r.y); P(r.xMax, r.y + c); P(r.xMax, r.yMax - c); P(r.xMax - c, r.yMax); P(r.x + c, r.yMax); P(r.x, r.yMax - c); P(r.x, r.y + c); break; }
                default: P(r.x, r.y); P(r.xMax, r.y); P(r.xMax, r.yMax); P(r.x, r.yMax); break;
            }
        }
    }

    /// Line drawings from small path strings on a 24 grid: M L H V C Q Z and O (circle: cx cy r). Upper case only.
    public sealed class Icon : VisualElement
    {
        public Color Col; public float Weight; public bool Solid; string path;
        public string Path { get => path; set { if (path == value) return; path = value; MarkDirtyRepaint(); } }
        public Icon(string p, float size, Color c, float weight = 2f, bool solid = false) { path = p; Col = c; Weight = weight; Solid = solid; this.Size(size, size).Fix(); pickingMode = PickingMode.Ignore; generateVisualContent += m => Trace(m.painter2D, path, new Rect(0, 0, layout.width, layout.height), Col, Weight, Solid); }
        static readonly Dictionary<string, List<(char c, float[] a)>> cache = new Dictionary<string, List<(char, float[])>>();
        static List<(char c, float[] a)> Parse(string s)
        {
            if (cache.TryGetValue(s, out var l)) return l; l = new List<(char, float[])>(); int i = 0; var n = new List<float>();
            while (i < s.Length)
            {
                char c = s[i++]; if (!char.IsLetter(c)) continue; n.Clear();
                while (i < s.Length && !char.IsLetter(s[i])) { while (i < s.Length && (s[i] == ' ' || s[i] == ',')) i++; int j = i; if (i < s.Length && s[i] == '-') i++; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++; if (i > j) n.Add(float.Parse(s.Substring(j, i - j), CultureInfo.InvariantCulture)); else if (i < s.Length && !char.IsLetter(s[i])) i++; }
                l.Add((c, n.ToArray()));
            }
            cache[s] = l; return l;
        }
        public static void Trace(Painter2D p, string path, Rect r, Color c, float weight, bool solid)
        {
            if (string.IsNullOrEmpty(path) || r.width < 1) return; float k = Mathf.Min(r.width, r.height) / 24f; var o = new Vector2(r.x + (r.width - 24 * k) / 2, r.y + (r.height - 24 * k) / 2); Vector2 V(float x, float y) => o + new Vector2(x, y) * k; float cx = 0, cy = 0;
            p.strokeColor = c; p.fillColor = c; p.lineWidth = weight * k; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.BeginPath(); bool open = false; void Flush() { if (!open) return; if (solid) p.Fill(FillRule.OddEven); p.Stroke(); p.BeginPath(); open = false; }
            foreach (var (cmd, a) in Parse(path))
            {
                switch (cmd)
                {
                    case 'M': cx = a[0]; cy = a[1]; p.MoveTo(V(cx, cy)); open = true; for (int i = 2; i + 1 < a.Length; i += 2) { cx = a[i]; cy = a[i + 1]; p.LineTo(V(cx, cy)); } break;
                    case 'L': for (int i = 0; i + 1 < a.Length; i += 2) { cx = a[i]; cy = a[i + 1]; p.LineTo(V(cx, cy)); } break;
                    case 'H': cx = a[0]; p.LineTo(V(cx, cy)); break;
                    case 'V': cy = a[0]; p.LineTo(V(cx, cy)); break;
                    case 'C': for (int i = 0; i + 5 < a.Length; i += 6) { p.BezierCurveTo(V(a[i], a[i + 1]), V(a[i + 2], a[i + 3]), V(a[i + 4], a[i + 5])); cx = a[i + 4]; cy = a[i + 5]; } break;
                    case 'Q': for (int i = 0; i + 3 < a.Length; i += 4) { p.QuadraticCurveTo(V(a[i], a[i + 1]), V(a[i + 2], a[i + 3])); cx = a[i + 2]; cy = a[i + 3]; } break;
                    case 'Z': p.ClosePath(); break;
                    case 'O': p.MoveTo(V(a[0] + a[2], a[1])); p.Arc(V(a[0], a[1]), a[2] * k, 0, 360); p.ClosePath(); open = true; break;
                    case 'D': Flush(); p.BeginPath(); p.Arc(V(a[0], a[1]), a[2] * k, 0, 360); p.ClosePath(); p.Fill(); p.BeginPath(); break;   // filled dot
                    case 'X': Flush(); break;   // finish this shape, start another
                }
            }
            Flush();
        }

        public const string LetGo = "M12 1 V4 M12 4 L9 7 M12 4 L15 7 X D12 15.5 6 X M3 20 L1 23 M21 20 L23 23 M12 22.5 V23.5",
            Thump = "M12 2 V10 M8 7 L12 11 L16 7 M4 14 H20 V18 H4 Z M2 22 L5 20 M22 22 L19 20 M12 21 V23",
            Dynamite = "M6 9 H10 V21 H6 Z M10 9 H14 V21 H10 Z M14 9 H18 V21 H14 Z M5 13 H19 M5 17 H19 M12 9 C12 5 15 6 16 2",
            Fuse = "M12 22 C6 22 5 16 8 12 C9 14 10 14 10.5 13 C10 8 12 5 14 2 C14 7 19 10 18 16 C17.5 20 15 22 12 22 Z",
            Goose = "M3 15 C5 20 10 22 15 20 C19 18 20 14 18 11 C17 8.5 16.5 6 17.5 4.5 C18.5 3 20.5 3.5 21 5 L23 6 L20.8 6.8 M17.5 4.6 C15 3 13.5 5.5 14 8.5 C14.3 11 13.5 12.5 11 13 C8 13.5 5 13.5 3 15 Z M11 21 V23.5 M14 20.5 V23.5",
            Pause = "M8 5 V19 M16 5 V19", Play = "M8 5 L19 12 L8 19 Z", Back = "M15 5 L8 12 L15 19", Next = "M9 5 L16 12 L9 19", Close = "M6 6 L18 18 M18 6 L6 18", Tick = "M4 13 L9 18.5 L20 5",
            Dusk = "M2 17 H22 M6 17 C6 9 18 9 18 17 M12 4 V7 M4 8 L6.2 10 M20 8 L17.8 10 M7 21 H17", Gear = "O12 12 3.4 M12 2 V5.2 M12 18.8 V22 M2 12 H5.2 M18.8 12 H22 M5 5 L7.2 7.2 M16.8 16.8 L19 19 M19 5 L16.8 7.2 M7.2 16.8 L5 19 O12 12 7",
            Hand = "M9 21 C7 18 5 15.5 4 14 C3.2 12.6 5 11.6 6.2 12.8 L8.5 15 V4.6 C8.5 2.8 11.3 2.8 11.3 4.6 V10.5 C11.6 9.4 14 9.4 14.1 11 C14.6 10 16.8 10.2 16.9 11.8 C17.5 11.1 19.4 11.4 19.4 13 V16 C19.4 19 18 20 17.6 21.5 Z",
            Ball = "M12 1 V6 O12 14 8 M8 11 C9 9 10.5 8.4 12 8.3", Chain = "M12 1.5 C9.5 1.5 9.5 8.5 12 8.5 C14.5 8.5 14.5 1.5 12 1.5 Z M12 6.5 V13 M12 11 C9.5 11 9.5 18 12 18 C14.5 18 14.5 11 12 11 Z M12 16 V22.5",
            Engine = "M4 10 H7 L9 7 H15 L17 10 H20 V18 H7 L4 15 Z M10 7 V4 H14 V7 M2 9 V16 M11 12 L9.5 14.5 H13 L11.5 17", Boom = "M3 22 L19 3 M6 22 L21 5 M19 3 L21 5 M5.6 19 L9 18.6 M8.6 15.5 L12 15 M11.6 12 L15 11.5 M14.6 8.4 L18 8 M20.4 5 V12 M19 12 H22",
            Hut = "M3 11 L12 4 L21 11 M5 10 V21 H19 V10 M10 21 V14 H14 V21", Skip = "M2 9 H22 L19 19 H5 Z M5 9 L8 5 L12 8 L15 4 L19 9 M7 22 H9 M15 22 H17", Shelf = "M2 17 H22 M4 17 V21 M20 17 V21 M5 17 V9 H9 V17 M12 17 L13 7 H16 L17 17", Copy = "M8 8 H20 V21 H8 Z M4 16 V3 H16", Lock = "M6 11 H18 V21 H6 Z M8.5 11 V8 C8.5 3.5 15.5 3.5 15.5 8 V11",
            Radio = "M3 9 H21 V20 H3 Z M7 9 L16 3 O8.5 14.5 3 M14 12.5 H18 M14 16 H18";
        public static string For(DBF.Rules.Station s) => s switch { DBF.Rules.Station.Ball => Ball, DBF.Rules.Station.Chain => Chain, DBF.Rules.Station.Engine => Engine, DBF.Rules.Station.Boom => Boom, DBF.Rules.Station.Crew => Hut, _ => Skip };
    }

    /// Every button in the game. Enamel plates for doing, paper labels for leaving.
    public class Btn : VisualElement
    {
        public enum Look { Enamel, Paper, Bare, Tag }
        public Action Click; public Action<bool> Held; public bool Enabled = true; public Color Plate; public readonly Look Style; public Label Label; public Icon Icon; public bool Pressed; bool focus; float press, target; public static bool ShowFocus; public static Action<string> Sound;
        public float Rad = 5; float downY; bool dragging; ScrollView list;
        public Btn(Look look, Color plate, string text = null, float size = 20, string icon = null, float iconSize = 24, Color? ink = null)
        {
            Style = look; Plate = plate; focusable = true; pickingMode = PickingMode.Position; this.Row(Align.Center, Justify.Center); style.minHeight = 44; style.minWidth = 44; this.Fix();
            var c = ink ?? (Lum(plate) > .45f || look == Look.Bare || look == Look.Tag ? Ink.Black : Ink.Cream); if (look == Look.Enamel) this.Pad(8, 16, 9, 16); else if (look == Look.Paper) this.Pad(8, 14, 8, 14);
            if (icon != null) { Icon = new Icon(icon, iconSize, c, 2.2f); Add(Icon); }
            if (text != null) { Label = Kit.Text(text, look == Look.Enamel ? Kit.Head : Kit.Bold, size, c, TextAnchor.MiddleCenter, false); if (look == Look.Enamel) Label.Track(.5f); if (icon != null) Label.Mar(0, 0, 0, 8); Add(Label); }
            generateVisualContent += Draw;
            RegisterCallback<PointerDownEvent>(e => { if (!Enabled || e.button > 0) return; this.CapturePointer(e.pointerId); downY = e.position.y; dragging = false; Set(true); e.StopPropagation(); });
            RegisterCallback<PointerUpEvent>(e => { if (!Pressed) { if (dragging) { dragging = false; this.ReleasePointer(e.pointerId); } return; } bool over = localBound.width > 0 && ContainsPoint(new Vector2(e.localPosition.x, e.localPosition.y)); Set(false); this.ReleasePointer(e.pointerId); e.StopPropagation(); if (over) Fire(); });
            // a finger that starts on a button can still drag the list under it
            RegisterCallback<PointerMoveEvent>(e => { if (!Pressed && !dragging || !this.HasPointerCapture(e.pointerId)) return; if (!dragging && Mathf.Abs(e.position.y - downY) > 12) { list = GetFirstAncestorOfType<ScrollView>(); if (list == null || list.contentContainer.layout.height <= list.contentViewport.layout.height + 2) return; dragging = true; Set(false); } if (dragging) list.scrollOffset -= new Vector2(0, e.deltaPosition.y); });
            RegisterCallback<PointerCancelEvent>(e => Set(false)); RegisterCallback<PointerCaptureOutEvent>(e => Set(false));
            RegisterCallback<NavigationSubmitEvent>(e => { if (!Enabled) return; e.StopPropagation(); Fire(); });
            RegisterCallback<FocusInEvent>(e => { focus = true; MarkDirtyRepaint(); }); RegisterCallback<FocusOutEvent>(e => { focus = false; MarkDirtyRepaint(); });
            RegisterCallback<PointerEnterEvent>(e => { target = Pressed ? 1 : -.25f; Bump(); }); RegisterCallback<PointerLeaveEvent>(e => { if (!Pressed) { target = 0; Bump(); } });
        }
        static float Lum(Color c) => c.r * .3f + c.g * .59f + c.b * .11f;
        void Bump() { if (panel == null) { press = target; return; } schedule.Execute(() => { press = Mathf.MoveTowards(press, target, .25f); this.Off(0, Mathf.Max(0, press) * 3); MarkDirtyRepaint(); }).Every(16).Until(() => Mathf.Approximately(press, target)); }
        void Set(bool on) { if (Pressed == on) return; Pressed = on; target = on ? 1 : 0; Bump(); if (on) Sound?.Invoke("down"); Held?.Invoke(on); }
        public void Fire() { if (!Enabled) { Sound?.Invoke("no"); return; } Sound?.Invoke("click"); Click?.Invoke(); }
        public Btn SetOn(bool on) { if (Enabled == on) return this; Enabled = on; style.opacity = on ? 1 : .5f; return this; }
        void Draw(MeshGenerationContext m)
        {
            var r = new Rect(0, 0, layout.width, layout.height); if (float.IsNaN(r.width) || r.width < 4) return; var p = m.painter2D; float d = Mathf.Max(0, press), h = Mathf.Max(0, -press);
            if (Style == Look.Enamel)
            {
                Kit.Shadow(m, r, 7 - d * 4, .42f, new Vector2(0, 5 - d * 3)); Round(p, new Rect(r.x, r.y + 3 - d * 2, r.width, r.height), Rad, Plate.Mul(.42f));      // the edge of the plate
                Round(p, r, Rad, Plate.Mul(1 + h * .3f)); var g = Kit.Tex("enamel"); Kit.Tiled(m, new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), g, Color.white, 256); Kit.Grad(m, new Rect(r.x + 2, r.y + 2, r.width - 4, (r.height - 4) * .48f), new Color(1, 1, 1, .30f), new Color(1, 1, 1, .06f)); Kit.Grad(m, new Rect(r.x + 2, r.y + r.height * .62f, r.width - 4, r.height * .38f - 2), new Color(0, 0, 0, 0), new Color(.15f, .05f, 0, .22f));
                Ring(p, new Rect(r.x + .75f, r.y + .75f, r.width - 1.5f, r.height - 1.5f), Rad, new Color(1, 1, 1, .38f), 1.2f); Ring(p, new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8), Rad - 2, (Lum(Plate) > .45f ? Ink.Black : Ink.Cream).A(.55f), 1.4f);
                if (r.width > 70 && r.height > 40) foreach (float x in new[] { r.x + 9.5f, r.xMax - 9.5f }) { var c = new Vector2(x, r.center.y); Kit.Disc(p, c + new Vector2(0, .8f), 2.8f, Ink.Black.A(.5f)); Kit.Disc(p, c, 2.5f, Plate.Mul(.62f)); Kit.Stroke(p, Ink.Black.A(.6f), .9f, c + new Vector2(-1.4f, -1), c + new Vector2(1.4f, 1)); }
            }
            else if (Style == Look.Paper)
            {
                Kit.Shadow(m, r, 5, .3f, new Vector2(0, 2.5f)); Kit.Rect(p, r, Plate.Mul(1 + h * .12f - d * .08f)); Kit.Tiled(m, r, Kit.Tex("grain"), new Color(1, 1, 1, .8f), 256); Ring(p, new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), 0, Ink.Black.A(.35f), 1);
            }
            else if (Style == Look.Bare && (h > 0 || d > 0)) Round(p, r, 4, Ink.Black.A(.08f + d * .08f));
            if (focus && ShowFocus) { Ring(p, new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Rad + 3, Ink.Black, 5.5f); Ring(p, new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Rad + 3, Ink.Yellow, 3); }
        }
        public static void RoundPath(Painter2D p, Rect r, float q) { q = Mathf.Max(0, Mathf.Min(q, r.width / 2, r.height / 2)); p.BeginPath(); p.MoveTo(new Vector2(r.xMin + q, r.yMin)); p.LineTo(new Vector2(r.xMax - q, r.yMin)); if (q > 0) p.ArcTo(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMin + q), q); p.LineTo(new Vector2(r.xMax, r.yMax - q)); if (q > 0) p.ArcTo(new Vector2(r.xMax, r.yMax), new Vector2(r.xMax - q, r.yMax), q); p.LineTo(new Vector2(r.xMin + q, r.yMax)); if (q > 0) p.ArcTo(new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMax - q), q); p.LineTo(new Vector2(r.xMin, r.yMin + q)); if (q > 0) p.ArcTo(new Vector2(r.xMin, r.yMin), new Vector2(r.xMin + q, r.yMin), q); p.ClosePath(); }
        public static void Round(Painter2D p, Rect r, float q, Color c) { p.fillColor = c; RoundPath(p, r, q); p.Fill(); }
        public static void Ring(Painter2D p, Rect r, float q, Color c, float w) { p.strokeColor = c; p.lineWidth = w; p.lineJoin = LineJoin.Round; RoundPath(p, r, q); p.Stroke(); }
    }

    /// A rubber stamp: ring of ink, stencil capitals, uneven pressure.
    public sealed class Stamp : VisualElement
    {
        public Color Col; public Stamp(string text, Color c, float size = 30, string small = null)
        {
            Col = c; pickingMode = PickingMode.Ignore; this.Col(Align.Center).Pad(7, 14, 7, 14).Fix(); style.alignSelf = Align.Center; Add(Kit.Text(text, Kit.Stencil, size, c, TextAnchor.MiddleCenter).Track(1)); if (small != null) Add(Kit.Text(small, Kit.Typed, size * .36f, c, TextAnchor.MiddleCenter)); style.opacity = .88f;
            generateVisualContent += m => { var r = new Rect(1.5f, 1.5f, layout.width - 3, layout.height - 3); if (float.IsNaN(r.width) || r.width < 8) return; Btn.Ring(m.painter2D, r, 3, Col, 3); Btn.Ring(m.painter2D, new Rect(r.x + 4.5f, r.y + 4.5f, r.width - 9, r.height - 9), 1, Col, 1); };
        }
    }

    /// A ruler you slide a brass pointer along.
    public sealed class Rule : VisualElement
    {
        float v; readonly float lo, hi, step; readonly Action<float> set; bool focus;
        public Rule(float lo, float hi, float step, float value, Action<float> set)
        {
            this.lo = lo; this.hi = hi; this.step = step; v = value; this.set = set; focusable = true; this.H(44).Grow(); style.minWidth = 110; generateVisualContent += Draw;
            RegisterCallback<PointerDownEvent>(e => { this.CapturePointer(e.pointerId); To(e.localPosition.x); e.StopPropagation(); }); RegisterCallback<PointerMoveEvent>(e => { if (this.HasPointerCapture(e.pointerId)) To(e.localPosition.x); }); RegisterCallback<PointerUpEvent>(e => this.ReleasePointer(e.pointerId));
            RegisterCallback<NavigationMoveEvent>(e => { int d = e.direction == NavigationMoveEvent.Direction.Left ? -1 : e.direction == NavigationMoveEvent.Direction.Right ? 1 : 0; if (d == 0) return; Put(v + d * step); e.StopPropagation(); focusController?.IgnoreEvent(e); });
            RegisterCallback<FocusInEvent>(e => { focus = true; MarkDirtyRepaint(); }); RegisterCallback<FocusOutEvent>(e => { focus = false; MarkDirtyRepaint(); });
        }
        void To(float x) => Put(lo + (hi - lo) * Mathf.Clamp01((x - 12) / Mathf.Max(1, layout.width - 24)));
        void Put(float x) { x = Mathf.Clamp(Mathf.Round(x / step) * step, lo, hi); if (Mathf.Approximately(x, v)) return; v = x; set(v); MarkDirtyRepaint(); }
        void Draw(MeshGenerationContext m)
        {
            float w = layout.width, h = layout.height; if (float.IsNaN(w) || w < 30) return; var p = m.painter2D; var r = new Rect(4, h / 2 - 5, w - 8, 15); Kit.Shadow(m, r, 3, .3f, new Vector2(0, 1.5f)); Kit.Rect(p, r, Ink.Yellow.Mul(.98f)); Kit.Tiled(m, r, Kit.Tex("grain"), Color.white, 256);
            for (int i = 0; i <= 20; i++) { float x = 12 + (w - 24) * i / 20f; Kit.Stroke(p, Ink.Black.A(.8f), 1, new Vector2(x, r.y + 1), new Vector2(x, r.y + (i % 10 == 0 ? 10 : i % 5 == 0 ? 7.5f : 4.5f))); }
            float k = 12 + (w - 24) * (v - lo) / (hi - lo); Kit.Rect(p, new Rect(4, r.y - 5, k - 4, 3), Ink.Red); var c = new Vector2(k, r.y - 3); Kit.Poly(p, Ink.Black, c + new Vector2(-9, -13), c + new Vector2(9, -13), c + new Vector2(9, -2), c + new Vector2(0, 9), c + new Vector2(-9, -2)); Kit.Poly(p, Ink.Red, c + new Vector2(-6.5f, -10.5f), c + new Vector2(6.5f, -10.5f), c + new Vector2(6.5f, -3), c + new Vector2(0, 5), c + new Vector2(-6.5f, -3));
            if (focus && Btn.ShowFocus) { Btn.Ring(p, new Rect(-2, 0, w + 4, h), 5, Ink.Black, 5); Btn.Ring(p, new Rect(-2, 0, w + 4, h), 5, Ink.Yellow, 3); }
        }
    }

    /// Small paper picture: anything drawn by a callback.
    public sealed class Drawn : VisualElement { public Drawn(Action<MeshGenerationContext, Rect> d) { pickingMode = PickingMode.Ignore; generateVisualContent += m => { if (layout.width > 1 && layout.height > 1) d(m, new Rect(0, 0, layout.width, layout.height)); }; } }
}
