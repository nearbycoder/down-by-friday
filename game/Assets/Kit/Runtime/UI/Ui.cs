using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using PointerType = UnityEngine.UIElements.PointerType;

namespace Kit
{
    /// <summary>
    /// The one UI panel of the game. Ui.Root is the whole screen, Ui.Safe stays clear of notches: put menus and counters there. Sizes are in "points" that look the same on a phone, a laptop and an ultrawide.
    /// Classes on the root to style by: kit-phone, kit-desk, kit-tall, kit-wide, kit-narrow (under 480 points), kit-keys (keyboard or gamepad in use).
    /// </summary>
    public static class Ui
    {
        public static VisualElement Root { get { Ready(); return root; } } public static VisualElement Safe { get { Ready(); return safe; } } public static VisualElement Top { get { Ready(); return top; } }
        static VisualElement root, safe, top, toasts, tip; static UIDocument doc; static PanelSettings panel; static Label tipText; static Pointer_ pointer; static Vector2 seen; static float seenText; static Rect seenSafe; static readonly List<Modal> open = new();
        /// <summary>Points on the screen now.</summary>
        public static Vector2 Size { get; private set; } public static float Scale { get; private set; } = 1; public static bool Phone { get; private set; } public static bool Tall => Size.y > Size.x; public static event Action Resized;
        /// <summary>Played by buttons. Set to null for silence, or point it at your own sounds: name is press, move, back.</summary>
        public static Action<string> Sound;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Reset() { root = null; doc = null; open.Clear(); Resized = null; seen = default; Sound = null; tipFor = null; }

        static void Ready()
        {
            if (doc) return; var g = new GameObject("Ui"); g.transform.SetParent(Host.I.transform, false); g.SetActive(false); doc = g.AddComponent<UIDocument>(); var asset = Resources.Load<PanelSettings>("Kit/KitPanel"); panel = asset ? UnityEngine.Object.Instantiate(asset) : ScriptableObject.CreateInstance<PanelSettings>(); if (!panel.themeStyleSheet) panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("Kit/KitTheme"); panel.scaleMode = PanelScaleMode.ConstantPixelSize; panel.sortingOrder = 10; doc.panelSettings = panel; g.SetActive(true);
            var r = doc.rootVisualElement; r.pickingMode = PickingMode.Ignore; r.style.flexGrow = 1; root = new VisualElement { name = "root", pickingMode = PickingMode.Ignore }; root.AddToClassList("kit-root"); root.Fill(); var mine = Resources.Load<StyleSheet>("Theme"); if (mine) root.styleSheets.Add(mine); r.Add(root); safe = Layer("safe"); top = Layer("top"); toasts = new VisualElement { pickingMode = PickingMode.Ignore }; toasts.AddToClassList("kit-toasts"); top.Add(toasts);
            tip = new Card { pickingMode = PickingMode.Ignore }; tip.AddToClassList("kit-tip"); tipText = new Label(); tipText.AddToClassList("kit-wrap"); tip.Add(tipText); tip.See(false); top.Add(tip); pointer = new Pointer_(); top.Add(pointer); Fit(); Host.Tick += Frame; Settings.Changed += () => seen = default; Play.OnUi = OverUi; Play.WithChanged += h => Keys(); Keys(); root.RegisterCallback<NavigationMoveEvent>(Wake, TrickleDown.TrickleDown); root.RegisterCallback<NavigationCancelEvent>(_ => Back()); root.RegisterCallback<PointerDownEvent>(_ => { if (tipFor != null) HideTip(); }, TrickleDown.TrickleDown);
            VisualElement Layer(string n) { var e = new VisualElement { name = n, pickingMode = PickingMode.Ignore }.Fill(); root.Add(e); return e; }
        }
        static void Keys() => root?.EnableInClassList("kit-root--keys", Play.With is Hands.Pad or Hands.Keys);
        static void Frame() { if (seen != new Vector2(Screen.width, Screen.height) || seenText != Settings.Now.TextSize || seenSafe != Screen.safeArea) Fit(); pointer.Follow(); if (open.Count > 0 && Play.Back && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true) Back(); TipFrame(); }

        /// <summary>
        /// Picks one scale for text and buttons. A phone gets a scale from its real pixel density, so a button is a thumb wide however sharp the screen; a computer gets one that fills the window; and nothing goes under what can be read.
        /// </summary>
        static void Fit()
        {
            seen = new Vector2(Screen.width, Screen.height); seenText = Settings.Now.TextSize; seenSafe = Screen.safeArea; float w = Mathf.Max(1, Screen.width), h = Mathf.Max(1, Screen.height), d = Mathf.Max(.5f, Host.Dpr), dip = Mathf.Min(w, h) / d; Phone = dip < 600 || Application.isMobilePlatform; float s = Phone ? d * Mathf.Clamp(dip / 390, .88f, 1.5f) : Mathf.Max(Mathf.Min(w / 1280, h / 760), d * .82f);
            // Large text must still leave room for a menu 330 points wide.
            s = Mathf.Min(s * seenText, Mathf.Max(s * .85f, Mathf.Min(w, h * 1.6f) / 330)); Scale = s; panel.scale = s; Size = new Vector2(w, h) / s; var a = seenSafe; safe.style.left = a.xMin / s; safe.style.right = (w - a.xMax) / s; safe.style.top = (h - a.yMax) / s; safe.style.bottom = a.yMin / s; toasts.style.top = 14 + (h - a.yMax) / s;
            root.EnableInClassList("kit-phone", Phone); root.EnableInClassList("kit-desk", !Phone); root.EnableInClassList("kit-tall", Tall); root.EnableInClassList("kit-wide", !Tall); root.EnableInClassList("kit-narrow", Size.x < 480); Resized?.Invoke();
        }
        /// <summary>Screen pixels (Play.Pos, WorldToScreenPoint) to points in Root.</summary>
        public static Vector2 FromScreen(Vector2 p) => new(p.x / Scale, (Screen.height - p.y) / Scale);
        static bool OverUi(Vector2 p) => open.Count > 0 || root.panel?.Pick(FromScreen(p)) is { } e && e != root && e.pickingMode == PickingMode.Position;

        // ------------------------------------------------------------------ focus
        static void Wake(NavigationMoveEvent e) { if (root.focusController?.focusedElement is VisualElement f && f.panel != null) { Sound?.Invoke("move"); return; } var first = First(open.Count > 0 ? open[^1] : root); if (first != null) { first.Focus(); e.StopPropagation(); } }
        internal static VisualElement First(VisualElement r) => r.Query<VisualElement>(className: "kit-focus").Where(x => x.canGrabFocus && x.enabledInHierarchy && x.resolvedStyle.display != DisplayStyle.None && x.worldBound.height > 0).First();

        // ------------------------------------------------------------------ windows
        /// <summary>Opens a panel over the game with a shade behind it. While one is open the world gets no input (Play.Off) and Escape or B closes it.</summary>
        public static Modal Open(VisualElement content, bool canClose = true, Action closed = null) { Ready(); var m = new Modal(content, canClose, closed); open.Add(m); root.Insert(root.IndexOf(top), m); Play.Off = true; HideTip(); m.schedule.Execute(() => { if (Play.With is Hands.Pad or Hands.Keys) First(m)?.Focus(); }).ExecuteLater(30); return m; }
        public static bool AnyOpen => open.Count > 0; static float backAt;
        public static bool Back() { if (open.Count == 0 || !open[^1].CanClose || Time.unscaledTime - backAt < .1f) return false; backAt = Time.unscaledTime; Sound?.Invoke("back"); open[^1].Close(); return true; }
        public class Modal : VisualElement
        {
            public readonly bool CanClose; readonly Action closed; readonly VisualElement was; internal Modal(VisualElement c, bool can, Action done) { CanClose = can; closed = done; was = root.focusController?.focusedElement as VisualElement; AddToClassList("kit-shade"); Add(c); var a = Screen.safeArea; style.paddingTop = 10 + (Screen.height - a.yMax) / Scale; style.paddingBottom = 10 + a.yMin / Scale; style.paddingLeft = 10 + a.xMin / Scale; style.paddingRight = 10 + (Screen.width - a.xMax) / Scale; RegisterCallback<PointerDownEvent>(e => { if (e.target == this && CanClose) Back(); }); }
            public void Close() { if (!open.Remove(this)) return; RemoveFromHierarchy(); if (open.Count == 0) Play.Off = false; if (Play.With is Hands.Pad or Hands.Keys && was?.panel != null) was.Focus(); closed?.Invoke(); }
        }
        /// <summary>A question with buttons. The first is the safe one and has the focus.</summary>
        public static Modal Ask(string title, string text, params (string name, string look, Action go)[] choices)
        {
            var c = Card(title); c.style.maxWidth = 460; if (!string.IsNullOrEmpty(text)) c.Add(Text(text, "kit-wrap")); var row = new VisualElement(); row.AddToClassList("kit-row"); row.style.flexWrap = Wrap.Wrap; row.style.justifyContent = Justify.FlexEnd; row.style.marginTop = 16; Modal m = null; foreach (var (n, look, go) in choices) row.Add(new Btn(n, () => { m.Close(); go?.Invoke(); }, look)); c.Add(row); return m = Open(c);
        }

        // ------------------------------------------------------------------ small parts
        public static Label Text(string s, params string[] classes) { var l = new Label(s) { pickingMode = PickingMode.Ignore }; foreach (var c in classes) l.AddToClassList(c); return l; }
        public static Card Card(string title = null) { var c = new Card(); c.AddToClassList("kit-card"); if (title != null) c.Add(Text(title, "kit-title")); return c; }
        public static VisualElement Row(params VisualElement[] kids) { var r = new VisualElement { pickingMode = PickingMode.Ignore }; r.AddToClassList("kit-row"); foreach (var k in kids) r.Add(k); return r; }
        public static T Fill<T>(this T e) where T : VisualElement { e.style.position = Position.Absolute; e.style.left = e.style.right = e.style.top = e.style.bottom = 0; return e; }
        public static T At<T>(this T e, float? left = null, float? top = null, float? right = null, float? bottom = null) where T : VisualElement { e.style.position = Position.Absolute; if (left != null) e.style.left = left.Value; if (top != null) e.style.top = top.Value; if (right != null) e.style.right = right.Value; if (bottom != null) e.style.bottom = bottom.Value; return e; }
        public static T Class<T>(this T e, params string[] c) where T : VisualElement { foreach (var x in c) e.AddToClassList(x); return e; }
        public static T See<T>(this T e, bool on) where T : VisualElement { e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; return e; }

        // ------------------------------------------------------------------ toasts
        static readonly Dictionary<string, (Label l, int n, IVisualElementScheduledItem end)> said = new();
        /// <summary>A line at the top that leaves by itself. The same words again count up instead of piling up; more than three push the oldest out.</summary>
        public static void Toast(string text, float seconds = 3)
        {
            Ready(); if (said.TryGetValue(text, out var s) && s.l.panel != null) { s.n++; s.l.text = $"{text}  x{s.n}"; s.end.ExecuteLater((long)(seconds * 1000)); said[text] = s; return; } var c = new Card { pickingMode = PickingMode.Ignore }; c.Class("kit-toast", "kit-toast--off"); var l = Text(text, "kit-wrap"); c.Add(l); toasts.Add(c); while (toasts.childCount > 3) toasts.RemoveAt(0); c.schedule.Execute(() => c.RemoveFromClassList("kit-toast--off")).ExecuteLater(20);
            var end = c.schedule.Execute(() => { c.AddToClassList("kit-toast--off"); said.Remove(text); c.schedule.Execute(() => c.RemoveFromHierarchy()).ExecuteLater(260); }); end.ExecuteLater((long)(seconds * 1000)); said[text] = (l, 1, end);
        }

        // ------------------------------------------------------------------ tooltips
        static VisualElement tipFor; static Func<string> tipSay; static float tipAt; static bool tipShown;
        /// <summary>Explains something: on hover with a mouse, on a long press with a finger, on focus with a gamepad or keys. Rich text works.</summary>
        public static T Tip<T>(this T e, Func<string> say) where T : VisualElement
        {
            e.RegisterCallback<PointerEnterEvent>(v => { if (v.pointerType == PointerType.mouse) Want(e, say, .3f); }); e.RegisterCallback<PointerLeaveEvent>(_ => Unwant(e)); e.RegisterCallback<PointerDownEvent>(v => { if (v.pointerType != PointerType.mouse) Want(e, say, .42f); }); e.RegisterCallback<PointerUpEvent>(v => { if (v.pointerType != PointerType.mouse) Unwant(e); }); e.RegisterCallback<FocusInEvent>(_ => { if (Play.With is Hands.Pad or Hands.Keys) Want(e, say, .25f); }); e.RegisterCallback<FocusOutEvent>(_ => Unwant(e)); e.RegisterCallback<DetachFromPanelEvent>(_ => Unwant(e)); return e;
        }
        public static T Tip<T>(this T e, string say) where T : VisualElement => Tip(e, () => say);
        /// <summary>True while a long press has opened a tooltip, so that letting go does not also buy the thing.</summary>
        public static bool TipHeld => tipShown && Play.With == Hands.Touch;
        static void Want(VisualElement e, Func<string> say, float wait) { HideTip(); tipFor = e; tipSay = say; tipAt = Time.unscaledTime + wait; } static void Unwant(VisualElement e) { if (tipFor == e) HideTip(); } static void HideTip() { tipFor = null; tipShown = false; tip?.See(false); }
        static void TipFrame()
        {
            if (tipFor == null || Time.unscaledTime < tipAt) return; var t = tipSay(); if (string.IsNullOrEmpty(t)) { tip.See(false); return; } tipText.text = t; if (!tipShown) { tipShown = true; tip.See(true); tip.style.opacity = 0; } var b = tipFor.worldBound; float w = tip.layout.width, h = tip.layout.height; if (float.IsNaN(w) || w < 1) return;
            // Above the thing, so that a finger does not cover it; below when there is no room.
            float x = Mathf.Clamp(b.center.x - w / 2, 8, Mathf.Max(8, Size.x - w - 8)), y = b.yMin - h - 10; if (y < 8) y = Mathf.Min(b.yMax + 10, Size.y - h - 8); tip.style.left = x; tip.style.top = y; tip.style.opacity = 1;
        }

        /// <summary>The pointer that the left stick moves.</summary>
        class Pointer_ : VisualElement { public Pointer_() { pickingMode = PickingMode.Ignore; AddToClassList("kit-pointer"); generateVisualContent += c => { var p = c.painter2D; var m = contentRect.center; void Ring(Color k, float w, float r) { p.strokeColor = k; p.lineWidth = w; p.BeginPath(); p.Arc(m, r, 0, 360); p.Stroke(); } Ring(new Color(0, 0, 0, .55f), 6, 11); Ring(Color.white, 3, 11); p.fillColor = Color.white; p.BeginPath(); p.Arc(m, 2.6f, 0, 360); p.Fill(); }; } public void Follow() { bool on = Play.ShowPointer && open.Count == 0; if (on != (resolvedStyle.display == DisplayStyle.Flex)) this.See(on); if (on) { var p = FromScreen(Play.Pos); style.translate = new Translate(p.x, p.y); style.scale = new Scale(Vector3.one * (Play.Held ? .8f : 1)); } } }
    }

    /// <summary>
    /// A plate with a soft shadow, a gradient and a lit edge, drawn as a mesh so it is sharp at any size. USS variables: --card-top, --card-bottom, --card-edge, --card-round, --card-shadow (0 to 1),
    /// --card-shape (0 round, 1 cut corners, 2 hand-cut paper). For something of your own set Outline.
    /// </summary>
    public class Card : VisualElement
    {
        static readonly CustomStyleProperty<Color> PTop = new("--card-top"), PBottom = new("--card-bottom"), PEdge = new("--card-edge"); static readonly CustomStyleProperty<float> PRound = new("--card-round"), PShadow = new("--card-shadow"), PShape = new("--card-shape"); Color ctop = new(.2f, .18f, .16f, .96f), cbottom = new(.12f, .1f, .1f, .97f), edge = new(1, 1, 1, .2f); float round = 14, shadow = .5f; int shape;
        /// <summary>Your own silhouette: gives the points clockwise from the top left for a size.</summary>
        public Func<Vector2, List<Vector2>> Outline;
        public Card() { generateVisualContent += Draw; RegisterCallback<CustomStyleResolvedEvent>(e => { var s = e.customStyle; if (s.TryGetValue(PTop, out var a)) ctop = a; if (s.TryGetValue(PBottom, out var b)) cbottom = b; if (s.TryGetValue(PEdge, out var c)) edge = c; if (s.TryGetValue(PRound, out float r)) round = r; if (s.TryGetValue(PShadow, out float d)) shadow = d; if (s.TryGetValue(PShape, out float k)) shape = Mathf.RoundToInt(k); MarkDirtyRepaint(); }); }
        List<Vector2> Points(float w, float h)
        {
            if (Outline != null) return Outline(new Vector2(w, h)); var l = new List<Vector2>(); float r = Mathf.Min(round, w / 2, h / 2); if (shape == 1) { l.AddRange(new Vector2[] { new(r, 0), new(w - r * .35f, 0), new(w, r * .35f), new(w, h - r), new(w - r, h), new(r * .35f, h), new(0, h - r * .35f), new(0, r) }); return l; }
            void Corner(float x, float y, float from) { for (int i = 0; i <= 7; i++) { float a = (from + i * 90 / 7f) * Mathf.Deg2Rad; l.Add(new(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r)); } } Corner(r, r, 180); Corner(w - r, r, 270); Corner(w - r, h - r, 0); Corner(r, h - r, 90); if (shape != 2) return l;
            // Paper cut by hand: a few extra points along each side, a point or so off the line.
            var p = new List<Vector2>(); for (int i = 0; i < l.Count; i++) { Vector2 a = l[i], b = l[(i + 1) % l.Count]; p.Add(a); float d = (b - a).magnitude; if (d < 40) continue; var n = new Vector2(b.y - a.y, a.x - b.x) / d; int k = Mathf.Min(24, (int)(d / 26)); for (int j = 1; j < k; j++) { float t = (float)j / k; p.Add(Vector2.Lerp(a, b, t) + n * (Mathf.PerlinNoise(t * d * .031f + i * 7.7f, w * .01f) - .5f) * 5); } } return p;
        }
        void Draw(MeshGenerationContext c)
        {
            float w = layout.width, h = layout.height; if (!(w > 2) || !(h > 2)) return; var o = Points(w, h); var mid = new Vector2(w / 2, h / 2); int n = o.Count;
            if (shadow > .01f) { const int R = 4; var m = c.Allocate(n * (R + 1) + 1, n * 3 + n * R * 6); var v = new List<Vertex>(); void V(Vector2 p, float a) => v.Add(new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = new Color(0, 0, 0, a) }); float reach = 6 + shadow * 16; V(mid + new Vector2(0, reach * .35f), shadow * .7f); for (int r = 0; r <= R; r++) { float k = (float)r / R; for (int i = 0; i < n; i++) V(o[i] + (Out(o, i) * k + new Vector2(0, .35f)) * reach, shadow * .7f * (1 - k) * (1 - k)); } m.SetAllVertices(v.ToArray()); var t = new List<ushort>(); for (int i = 0; i < n; i++) { int j = (i + 1) % n; t.Add(0); t.Add((ushort)(1 + i)); t.Add((ushort)(1 + j)); for (int r = 0; r < R; r++) { int a = 1 + r * n + i, b = 1 + r * n + j, d = a + n, e = b + n; t.Add((ushort)a); t.Add((ushort)d); t.Add((ushort)b); t.Add((ushort)b); t.Add((ushort)d); t.Add((ushort)e); } } m.SetAllIndices(t.ToArray()); }
            var f = c.Allocate(n + 1, n * 3); Vertex F(Vector2 p) => new() { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = Color.Lerp(ctop, cbottom, Mathf.Clamp01(p.y / h)) }; var q = new Vertex[n + 1]; q[0] = F(mid); for (int i = 0; i < n; i++) q[i + 1] = F(o[i]); f.SetAllVertices(q); var ix = new ushort[n * 3]; for (int i = 0; i < n; i++) { ix[i * 3] = 0; ix[i * 3 + 1] = (ushort)(1 + i); ix[i * 3 + 2] = (ushort)(1 + (i + 1) % n); } f.SetAllIndices(ix);
            if (edge.a > .01f) { var p = c.painter2D; void Line(Color k, float lw, float inset) { p.strokeColor = k; p.lineWidth = lw; p.lineJoin = LineJoin.Round; p.BeginPath(); for (int i = 0; i < n; i++) { var s = o[i] - Out(o, i) * inset; if (i == 0) p.MoveTo(s); else p.LineTo(s); } p.ClosePath(); p.Stroke(); } Line(new Color(0, 0, 0, .35f * edge.a + .12f), 1, 0); Line(edge, 1.4f, 1.6f); }
        }
        static Vector2 Out(List<Vector2> o, int i) { int n = o.Count; var d = (o[(i + 1) % n] - o[(i + n - 1) % n]).normalized; return new Vector2(d.y, -d.x); }
    }

    /// <summary>A button. look: "main", "bad", "quiet" or nothing.</summary>
    public class Btn : Card
    {
        public readonly Label Label; public Action Go; public Btn(string text, Action go, string look = null) { Go = go; focusable = true; pickingMode = PickingMode.Position; this.Class("kit-btn", "kit-focus"); if (!string.IsNullOrEmpty(look)) AddToClassList("kit-btn--" + look); if (text != null) { Label = Ui.Text(text); Add(Label); } this.AddManipulator(new Clickable(Fire)); RegisterCallback<NavigationSubmitEvent>(e => { Fire(); e.StopPropagation(); }); }
        void Fire() { if (!enabledInHierarchy || Ui.TipHeld) return; Ui.Sound?.Invoke("press"); Settings.Buzz(.25f, .012f); Go?.Invoke(); }
        public string Text { set { if (Label.text != value) Label.text = value; } }
    }
}
