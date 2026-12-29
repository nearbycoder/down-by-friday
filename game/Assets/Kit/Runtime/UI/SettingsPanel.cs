using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kit
{
    /// <summary>One line of a settings page: a name on the left and something to change on the right. All of them work with mouse, finger, keys and gamepad.</summary>
    public abstract class Line : VisualElement
    {
        protected readonly VisualElement Side = new(); public readonly Label Name; protected Line(string name) { focusable = true; this.Class("kit-line", "kit-focus"); Name = Ui.Text(name, "kit-line__name"); Add(Name); Side.AddToClassList("kit-line__side"); Add(Side); RegisterCallback<NavigationMoveEvent>(e => { int d = e.direction == NavigationMoveEvent.Direction.Left ? -1 : e.direction == NavigationMoveEvent.Direction.Right ? 1 : 0; if (d == 0) return; Nudge(d); e.StopPropagation(); focusController?.IgnoreEvent(e); }); RegisterCallback<NavigationSubmitEvent>(e => { Press(); e.StopPropagation(); }); RegisterCallback<FocusInEvent>(_ => GetFirstAncestorOfType<ScrollView>()?.ScrollTo(this)); }
        protected abstract void Nudge(int d); protected virtual void Press() => Nudge(1); public abstract void Refresh();
    }
    public class Slide : Line
    {
        readonly Func<float> get; readonly Action<float> set; readonly float lo, hi, step; readonly Func<float, string> say; readonly VisualElement bar = new(), fill = new(), knob = new(); readonly Label value = Ui.Text("", "kit-line__value");
        public Slide(string name, Func<float> get, Action<float> set, float lo = 0, float hi = 1, float step = .05f, Func<float, string> say = null) : base(name)
        {
            this.get = get; this.set = set; this.lo = lo; this.hi = hi; this.step = step; this.say = say ?? (v => Mathf.RoundToInt(v * 100) + "%"); bar.AddToClassList("kit-slide"); var track = new VisualElement { pickingMode = PickingMode.Ignore }.Class("kit-slide__track"); fill.AddToClassList("kit-slide__fill"); fill.pickingMode = knob.pickingMode = PickingMode.Ignore; knob.AddToClassList("kit-slide__knob"); track.Add(fill); bar.Add(track); bar.Add(knob); Side.Add(bar); Side.Add(value); bar.RegisterCallback<PointerDownEvent>(e => { bar.CapturePointer(e.pointerId); To(e.localPosition.x); e.StopPropagation(); }); bar.RegisterCallback<PointerMoveEvent>(e => { if (bar.HasPointerCapture(e.pointerId)) To(e.localPosition.x); }); bar.RegisterCallback<PointerUpEvent>(e => bar.ReleasePointer(e.pointerId)); Refresh();
        }
        void To(float x) => Put(Mathf.Lerp(lo, hi, Mathf.Clamp01(x / Mathf.Max(1, bar.layout.width)))); void Put(float v) { v = Mathf.Clamp(Mathf.Round(v / step) * step, lo, hi); if (Mathf.Approximately(v, get())) return; set(v); Refresh(); }
        protected override void Nudge(int d) => Put(get() + d * step); protected override void Press() { } public override void Refresh() { float k = Mathf.InverseLerp(lo, hi, get()); fill.style.width = knob.style.left = Length.Percent(k * 100); value.text = say(get()); }
    }
    public class Switch : Line
    {
        readonly Func<bool> get; readonly Action<bool> set; readonly VisualElement box = new() { pickingMode = PickingMode.Ignore }; public Switch(string name, Func<bool> get, Action<bool> set) : base(name) { this.get = get; this.set = set; box.AddToClassList("kit-switch"); box.Add(new VisualElement { pickingMode = PickingMode.Ignore }.Class("kit-switch__knob")); Side.Add(box); this.AddManipulator(new Clickable(Press)); Refresh(); }
        protected override void Nudge(int d) { if (d > 0 != get()) Press(); } protected override void Press() { set(!get()); Ui.Sound?.Invoke("press"); Refresh(); } public override void Refresh() => box.EnableInClassList("kit-switch--on", get());
    }
    public class Pick : Line
    {
        readonly string[] names; readonly Func<int> get; readonly Action<int> set; readonly Label value = Ui.Text("", "kit-pick__value");
        public Pick(string name, string[] names, Func<int> get, Action<int> set) : base(name) { this.names = names; this.get = get; this.set = set; Label Arrow(string s, int d) { var a = new Label(s).Class("kit-pick__arrow"); a.AddManipulator(new Clickable(() => { Ui.Sound?.Invoke("press"); Nudge(d); })); return a; } Side.Add(Arrow("<", -1)); Side.Add(value); Side.Add(Arrow(">", 1)); Refresh(); }
        protected override void Nudge(int d) { set((get() + d + names.Length) % names.Length); Refresh(); } public override void Refresh() => value.text = names[Mathf.Clamp(get(), 0, names.Length - 1)];
    }

    /// <summary>
    /// The settings page every game needs: sound, picture, comfort, saves, controls. Open it with SettingsPanel.Show(...). Fill in the hooks you have; a hook you leave empty hides its line.
    /// </summary>
    public class SettingsPanel : Card
    {
        public class Hooks
        {
            /// <summary>Text of the save, for example () => store.Export(state).</summary>
            public Func<string> Export; /// <summary>Takes pasted text. Return what went wrong, or null when it is loaded.</summary>
            public Func<string, string> Import; /// <summary>Start over. The panel asks twice before calling it.</summary>
            public Action Reset; /// <summary>Pairs of what it does and how, for the hands in use. Called again when they change.</summary>
            public Func<IEnumerable<(string what, string how)>> Controls; /// <summary>Your own sections, such as the graphics lab: a heading and the lines under it.</summary>
            public List<(string head, Func<IEnumerable<VisualElement>> lines)> More = new(); public Action Quit; public string Version = Application.version;
        }
        readonly ScrollView list = new(ScrollViewMode.Vertical); readonly Hooks hooks;
        public static Ui.Modal Show(Hooks h = null, Action closed = null) { var p = new SettingsPanel(h ?? new Hooks()); return p.window = Ui.Open(p, true, closed); }
        Ui.Modal window;
        public SettingsPanel(Hooks h)
        {
            hooks = h; AddToClassList("kit-card"); style.width = Length.Percent(100); style.maxWidth = 620; style.maxHeight = Length.Percent(100); Add(Ui.Text("Settings", "kit-title")); list.style.flexGrow = 1; list.style.flexShrink = 1; list.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped; list.horizontalScrollerVisibility = ScrollerVisibility.Hidden; Add(list); var foot = Ui.Row(); foot.style.justifyContent = Justify.FlexEnd; foot.style.marginTop = 10; if (h.Quit != null) foot.Add(new Btn("Quit", h.Quit, "quiet")); foot.Add(new Btn("Done", () => { if (window != null) window.Close(); }, "main")); Add(foot); Build(); Action<Hands> again = _ => Build(); RegisterCallback<AttachToPanelEvent>(_ => Play.WithChanged += again); RegisterCallback<DetachFromPanelEvent>(_ => Play.WithChanged -= again);
        }
        void Head(string s) => list.Add(Ui.Text(s.ToUpperInvariant(), "kit-head"));
        void Vol(string n, Func<SettingsData, float> g, Action<SettingsData, float> s) => list.Add(new Slide(n, () => g(Settings.Now), v => Settings.Set(d => s(d, v)))); void Flag(string n, Func<SettingsData, bool> g, Action<SettingsData, bool> s, string tip = null) { var l = new Switch(n, () => g(Settings.Now), v => Settings.Set(d => s(d, v))); if (tip != null) l.Tip(tip); list.Add(l); }
        void Build()
        {
            var at = list.scrollOffset; int had = -1; var f = focusController?.focusedElement as VisualElement; if (f != null) had = list.IndexOf(f); list.Clear(); Head("Sound"); Vol("Everything", d => d.Master, (d, v) => d.Master = v); Vol("Music", d => d.Music, (d, v) => d.Music = v); Vol("Effects", d => d.Sfx, (d, v) => d.Sfx = v); Vol("Surroundings", d => d.Ambience, (d, v) => d.Ambience = v);
            Head("Picture"); list.Add(new Pick("Quality", new[] { "Automatic", "Low", "Medium", "High", "Ultra" }, () => Settings.Now.Quality + 1, v => Settings.Set(d => d.Quality = v - 1))); if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer) list.Add(new Switch("Full screen", () => Screen.fullScreen, v => Screen.fullScreen = v)); list.Add(new Pick("Large numbers", new[] { "1.23M", "1.23e6", "12.3e6", "1.23aa" }, () => Settings.Now.Numbers, v => Settings.Set(d => d.Numbers = v)));
            Head("Comfort"); list.Add(new Slide("Text size", () => Settings.Now.TextSize, v => Settings.Set(d => d.TextSize = v), .8f, 1.6f, .1f)); Vol("Screen shake", d => d.Shake, (d, v) => d.Shake = v); Flag("Reduced motion", d => d.ReducedMotion, (d, v) => d.ReducedMotion = v, "Calms camera moves, swoops and flashes."); Flag("Bright flashes", d => d.Flashes, (d, v) => d.Flashes = v); Flag("Symbols as well as colours", d => d.Symbols, (d, v) => d.Symbols = v, "Adds shapes wherever a colour means something."); if (Application.isMobilePlatform || Play.With is Hands.Pad or Hands.Touch) Flag("Vibration", d => d.Haptics, (d, v) => d.Haptics = v);
            foreach (var (head, lines) in hooks.More) { Head(head); foreach (var l in lines()) list.Add(l); }
            if (hooks.Controls != null) { Head("Controls"); foreach (var (what, how) in hooks.Controls()) { var r = new VisualElement { pickingMode = PickingMode.Ignore }.Class("kit-line"); r.Add(Ui.Text(what, "kit-line__name")); var l = Ui.Text(how, "kit-dim"); l.style.unityTextAlign = TextAnchor.MiddleRight; l.style.flexShrink = 1; r.Add(l); list.Add(r); } }
            if (hooks.Export != null || hooks.Import != null || hooks.Reset != null)
            {
                Head("Your save"); var row = Ui.Row(); row.style.flexWrap = Wrap.Wrap; if (hooks.Export != null) row.Add(new Btn("Copy save", () => { Saves.Copy(hooks.Export()); Ui.Toast("Save copied. Paste it somewhere safe."); })); if (hooks.Import != null) row.Add(new Btn("Load a save", Paste)); if (hooks.Reset != null) row.Add(new Btn("Start over", () => Ui.Ask("Start over?", "Everything in this game goes back to the beginning. Copy your save first if you may want it back.", ("Keep playing", "main", null), ("Start over", "bad", () => Ui.Ask("Really?", "This cannot be undone.", ("No, keep it", "main", null), ("Yes, start over", "bad", () => { window?.Close(); hooks.Reset(); })))), "quiet")); list.Add(row);
            }
            var v = Ui.Text("Version " + hooks.Version, "kit-dim"); v.style.marginTop = 14; list.Add(v); schedule.Execute(() => { list.scrollOffset = at; if (had >= 0 && had < list.childCount) list[had].Focus(); });
        }
        void Paste()
        {
            var c = Ui.Card("Load a save"); c.style.width = 460; c.style.maxWidth = Length.Percent(100); c.Add(Ui.Text("Paste the text you copied. It replaces the game you have now.", "kit-dim")); var f = new TextField { multiline = true }.Class("kit-field", "kit-focus"); c.Add(f); var wrong = Ui.Text("", "kit-wrap"); wrong.style.color = new Color(1, .55f, .4f); c.Add(wrong); Ui.Modal m = null; var row = Ui.Row(new Btn("Cancel", () => m.Close(), "quiet"), new Btn("Load", () => { var why = hooks.Import(f.value); if (why == null) { m.Close(); window?.Close(); Ui.Toast("Save loaded."); } else wrong.text = why; }, "main")); row.style.justifyContent = Justify.FlexEnd; c.Add(row); m = Ui.Open(c);
        }
    }
}
