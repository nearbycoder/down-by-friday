// Pause, settings, the graphics lab, saves.
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace DBF.Game
{
    public sealed partial class Screens
    {
        string page = ""; bool wasPaused;
        public void OpenMenu() { if (menuOpen) return; wasPaused = game.Paused; menuOpen = true; page = ""; game.Paused = true; Live(hudL, false); Live(screenL, false); Live(modalL, false); BuildMenu(); }
        public void OpenMenu(string p) { if (!menuOpen) OpenMenu(); page = p; BuildMenu(); }
        void CloseMenu() { menuOpen = false; page = ""; menuL.Clear(); game.Paused = wasPaused; Live(screenL, true); Live(modalL, true); if (game.Phase == Phase.Title) BuildPhase(); if (game.Card != null && modal == null) OnCard(game.Card); }
        static readonly (string id, string name)[] Pages = { ("sound", "Sound"), ("picture", "Picture"), ("comfort", "Comfort"), ("controls", "Controls"), ("save", "Your save"), ("lab", "Graphics lab") };

        void BuildMenu()
        {
            menuL.Clear(); var bg = Kit.Box(menuL, true).Fill().Bg(new Color(.06f, .05f, .05f, .55f)); bg.Pad(builtSafe.yMin + 8, builtSafe.xMax + 8, builtSafe.yMax + 8, builtSafe.xMin + 8).Col(Align.Center, Justify.Center); bool two = !Narrow && !Short || Short && W > 700; float w = Mathf.Min(W - 16, two ? 860 : 460), h = Mathf.Min(H - 16, two ? 620 : 700);
            var p = new Paper(Sheet.Board, new Color(.33f, .27f, .2f), 2) { Lift = 18 }.In(bg); p.W(w).H(h).Pad(Short ? 10 : 16); bool side = two; if (side) p.Row(Align.Stretch);
            if (side || page == "")
            {
                var l = Kit.Box(p).Col(); if (side) l.W(Short ? 200 : 236).Fix().Mar(0, 14); else l.Grow(); Kit.Text(game.Phase == Phase.Title ? "SETTINGS" : "TEA BREAK", Kit.Stencil, Short ? 26 : 36, Ink.Yellow, TextAnchor.MiddleCenter).Mar(0, 0, Short ? 4 : 10).In(l); var sc = Scroller(l); var ll = sc.contentContainer;
                foreach (var (id, name) in Pages) { bool on = page == id || side && page == "" && id == "sound"; var b = new Btn(Btn.Look.Paper, on ? Ink.Yellow : Ink.Buff, name, 18).Mar(0, 4, 8, 4).In(ll); b.style.minHeight = 46; b.style.justifyContent = Justify.FlexStart; b.name = "page-" + id; b.Click = () => { page = id; BuildMenu(); if (Btn.ShowFocus) root.schedule.Execute(() => menuL.Q("page-" + id)?.Focus()).StartingIn(50); }; }
                if (game.Phase != Phase.Title) { var go = new Btn(Btn.Look.Enamel, Ink.Yellow, "BACK TO WORK", 22).Mar(6, 4, 4, 4).In(l); go.Click = CloseMenu; } else { var go = new Btn(Btn.Look.Enamel, Ink.Yellow, "DONE", 22).Mar(6, 4, 4, 4).In(l); go.Click = CloseMenu; }
            }
            if (side || page != "") { var c = new Paper(Sheet.Card, Ink.Paper, 5).In(p); c.Grow().Pad(Short ? 10 : 18, Narrow ? 12 : 20, Short ? 8 : 14, Narrow ? 12 : 20); c.style.minWidth = 0; string id = page == "" ? "sound" : page; var hd = Kit.Box(c).Row(Align.Center, Justify.SpaceBetween).Fix(); if (!side) { var b = new Btn(Btn.Look.Bare, Ink.Paper, null, 0, Icon.Back, 24).In(hd); b.Click = () => { page = ""; BuildMenu(); }; } foreach (var (i, n) in Pages) if (i == id) Kit.Text(n.ToUpperInvariant(), Kit.Head, Short ? 23 : 28, Ink.Red).Grow().In(hd); var sc = Scroller(c).Mar(4); BuildPage(id, sc.contentContainer); }
            AfterOpen();
        }
        void Changed() => game.ApplySettings();
        VisualElement Row(VisualElement p, string label, string note = null, bool stack = false) { var r = Kit.Box(p).Row(Align.Center, Justify.SpaceBetween, stack).Pad(3, 6, 3, 2).Fix(); r.style.minHeight = 48; r.style.borderBottomWidth = 1; r.style.borderBottomColor = Ink.Black.A(.16f); var t = Kit.Box(r).Mar(0, 10); t.style.flexShrink = 1; if (stack) t.style.minWidth = Length.Percent(100); else { t.style.minWidth = Narrow ? 96 : 130; } Kit.Text(label, Kit.Bold, 17, Ink.Black, TextAnchor.MiddleLeft, true).In(t); if (note != null) Kit.Text(note, Kit.Body, 14, Ink.Black.A(.75f), TextAnchor.UpperLeft, true).In(t); return r; }
        void Slide(VisualElement p, string label, float lo, float hi, float step, float v, Func<float, string> show, Action<float> set) { var r = Row(p, label); var val = Kit.Text(show(v), Kit.Stencil, 18, Ink.Black, TextAnchor.MiddleRight).W(56 * Mathf.Max(1, Kit.TextScale)); new Rule(lo, hi, step, v, x => { set(x); val.text = show(x); Changed(); }).In(r); r.Add(val); }
        void Tick_(VisualElement p, string label, string note, bool v, Action<bool> set) { var r = Row(p, label, note); r.Add(Check(v, set)); }
        Btn Check(bool v, Action<bool> set) { var b = new Btn(Btn.Look.Bare, Ink.Paper).Size(48, 44); var d = new Drawn((m, q) => { var o = new Rect(q.center.x - 13, q.center.y - 13, 26, 26); Kit.Rect(m.painter2D, o, Color.white.A(.5f)); Btn.Ring(m.painter2D, o, 0, Ink.Black, 2.4f); if (v) Icon.Trace(m.painter2D, Icon.Tick, new Rect(o.x - 1, o.y - 7, 34, 34), Ink.Red, 3.6f, false); }).Fill().In(b); b.Click = () => { v = !v; d.MarkDirtyRepaint(); set(v); Changed(); }; b.name = v ? "on" : "off"; return b; }
        void Choose(VisualElement p, string label, string[] names, int at, Action<int> set) { var r = Row(p, label, null, true); var box = Kit.Box(r).Row(Align.Center, Justify.FlexStart, true); var bs = new Btn[names.Length]; for (int i = 0; i < names.Length; i++) { int k = i; var b = bs[i] = new Btn(Btn.Look.Paper, i == at ? Ink.Yellow : Ink.Cream, names[i], 16).Mar(2, 6, 6, 0).In(box); b.Click = () => { for (int j = 0; j < bs.Length; j++) { bs[j].Plate = j == k ? Ink.Yellow : Ink.Cream; bs[j].MarkDirtyRepaint(); } set(k); Changed(); }; } }
        static string Pct(float v) => Mathf.RoundToInt(v * 100) + "%";

        void BuildPage(string id, VisualElement c)
        {
            var s = Set; switch (id)
            {
                case "sound": Slide(c, "Everything", 0, 1, .05f, s.Master, Pct, v => s.Master = v); Slide(c, "Music", 0, 1, .05f, s.Music, Pct, v => s.Music = v); Slide(c, "Bangs", 0, 1, .05f, s.Effects, Pct, v => s.Effects = v); Slide(c, "Street", 0, 1, .05f, s.Ambience, Pct, v => s.Ambience = v); Tick_(c, "Sounds in words", "When the sound is off, the ones that matter are written down.", s.Captions, v => s.Captions = v); break;
                case "picture": Choose(c, "Quality", new[] { "Auto", "Low", "Medium", "High", "Ultra" }, s.Quality + 1, i => s.Quality = i - 1); Slide(c, "Shake", 0, 1, .1f, s.Shake, Pct, v => s.Shake = v); Tick_(c, "Frame counter", null, s.Fps, v => s.Fps = v); { var r = Row(c, "The twelve techniques", "Switch any of them off and see what it was doing."); var b = new Btn(Btn.Look.Paper, Ink.Buff, "Graphics lab", 16).In(r); b.Click = () => { page = "lab"; BuildMenu(); }; } break;
                case "comfort": Choose(c, "Text size", new[] { "Small", "Normal", "Large", "Largest" }, s.TextSize < .95f ? 0 : s.TextSize < 1.1f ? 1 : s.TextSize < 1.35f ? 2 : 3, i => s.TextSize = new[] { .85f, 1f, 1.2f, 1.5f }[i]); Tick_(c, "Less movement", "Papers and signs stop swinging about.", s.ReducedMotion, v => s.ReducedMotion = v); Tick_(c, "Fewer flashes", "Dynamite and sparks are dimmer.", s.LowFlashes, v => s.LowFlashes = v); Tick_(c, "Shapes as well as colours", "Marks what matters with hatching, not just red or yellow.", s.ColourCues, v => s.ColourCues = v); Tick_(c, "Left handed", "Tools on the left.", s.LeftHanded, v => s.LeftHanded = v); Tick_(c, "Hold to swing", "Hold anywhere and the crane rocks in time for you.", s.HoldToSwing, v => s.HoldToSwing = v); break;
                case "controls":
                    Keys_(c, "Swing", "Move, or drag", "A and D, or arrows", "Left stick"); Keys_(c, "Winch up, down", "Move up and down", "W and S", "Left stick"); Keys_(c, "Let go", "Hold the button", "Space", "A or RT"); Keys_(c, "Thump", "Button", "E", "X"); Keys_(c, "Dynamite", "Button, then tap", "Q", "Y"); Keys_(c, "Light it", "Button", "F", "Y again"); Keys_(c, "Barbara", "Button, then tap", "G", "RB"); Keys_(c, "Next bench", "Arrows", "Q and E", "LB and RB"); Keys_(c, "Tea break", "Button", "Esc", "Start"); break;
                case "save":
                    {
                        Kit.Text("Your week is saved as you go. This is a copy you can keep or carry to another machine.", Kit.Body, 16, Ink.Black, TextAnchor.UpperLeft, true).Mar(2, 0, 8).In(c); var f = new TextField { multiline = true, maxLength = -1 }; f.Font(Kit.Typed); f.style.height = Short ? 70 : 120; f.style.fontSize = 13; f.style.color = Ink.Black; f.style.marginLeft = f.style.marginRight = 0; f.style.whiteSpace = WhiteSpace.Normal; var inp = f.Q(className: "unity-base-text-field__input"); if (inp != null) { inp.Bg(Color.white.A(.6f)); inp.style.color = Ink.Black; inp.style.borderTopWidth = inp.style.borderBottomWidth = inp.style.borderLeftWidth = inp.style.borderRightWidth = 1.5f; inp.style.borderTopColor = inp.style.borderBottomColor = inp.style.borderLeftColor = inp.style.borderRightColor = Ink.Black; inp.style.borderTopLeftRadius = inp.style.borderTopRightRadius = inp.style.borderBottomLeftRadius = inp.style.borderBottomRightRadius = 0; inp.Pad(6); inp.style.unityTextAlign = TextAnchor.UpperLeft; } c.Add(f); var r = Kit.Box(c).Row(Align.Center, Justify.FlexStart, true).Mar(8);
                        var a = new Btn(Btn.Look.Paper, Ink.Buff, "Copy my save", 16, Icon.Copy, 18).Mar(0, 8, 8).In(r); a.Click = () => { var t = game.ExportSave(); f.value = t; GUIUtility.systemCopyBuffer = t; Toast("Copied. Keep it somewhere dry."); }; var b = new Btn(Btn.Look.Paper, Ink.Buff, "Use this one", 16).Mar(0, 8, 8).In(r); b.Click = () => { var t = (f.value ?? "").Trim(); if (t == "") { Toast("Paste a save in the box first."); return; } Confirm("Swap your week for the one in the box?", "Swap", () => { if (game.ImportSave(t)) { CloseMenu(); Rebuild(); Toast("That's yours now."); } else Toast("Can't read that one. Nothing has changed."); }); };
                        var rr = Row(c, "Start again", "Everything goes. Ask yourself twice."); rr.style.marginTop = 8; var x = new Btn(Btn.Look.Enamel, Ink.Red, "WIPE IT", 18).In(rr); x.Click = () => Confirm("Wipe the lot? Crane, money, shelf, all of it. There's no getting it back.", "Wipe it", () => { game.ResetSave(); CloseMenu(); Rebuild(); }); break;
                    }
                case "lab":
                    {
                        Kit.Text("Twelve things are going on in every picture. Switch one off and look at the street.", Kit.Body, 15, Ink.Black, TextAnchor.UpperLeft, true).Mar(0, 0, 6).In(c); if (s.Lab == null || s.Lab.Length < 12) { s.Lab = new bool[12]; for (int i = 0; i < 12; i++) s.Lab[i] = true; } var g = Kit.Box(c).Row(Align.Stretch, Justify.SpaceBetween, true); bool cols = W > 760; for (int i = 0; i < Lab.Names.Length; i++) { int k = i; var r = Row(g, (i + 1).ToString("00") + "  " + Lab.Names[i]); r.style.width = Length.Percent(cols ? 48.5f : 100); r.Add(Check(s.Lab[k], v => s.Lab[k] = v)); }
                        var a = Kit.Box(c).Row(Align.Center, Justify.FlexStart, true).Mar(10); void All(bool on, string t) { var b = new Btn(Btn.Look.Paper, Ink.Buff, t, 16).Mar(0, 8).In(a); b.Click = () => { for (int i = 0; i < 12; i++) s.Lab[i] = on; Changed(); BuildMenu(); }; } All(true, "All on"); All(false, "All off"); var pk = new Btn(Btn.Look.Paper, Ink.Yellow, "Hold to look", 16).In(a); pk.Held = on => menuL.Op(on ? .04f : 1); break;
                    }
            }
        }
        void Keys_(VisualElement p, string what, string mouse, string key, string pad) { var r = Row(p, what); var v = Kit.Box(r).Row(Align.Center, Justify.FlexEnd, true).Grow(); void K(string s, Color c, Color ink) { var b = Kit.Box(v).Pad(3, 8, 4, 8).Mar(2, 0, 2, 6).Bg(c); Kit.Text(s, Kit.Bold, 14, ink).In(b); } K(mouse, Ink.Buff, Ink.Black); K(key, Ink.Black, Ink.Cream); K(pad, Ink.Teal, Ink.Cream); }
    }
}
