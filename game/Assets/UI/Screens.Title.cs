// Title, move, finale, credits.
using System;
using System.Collections.Generic;
using System.Linq;
using DBF.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace DBF.Game
{
    public sealed partial class Screens
    {
        bool HasSave => R.S.Shifts > 0 || R.S.MoneyEver > 0 || R.S.JobsDone > 0;
        bool leaving;
        void StartPlay() { if (leaving || game.Phase != Phase.Title) return; leaving = true; var t = screenL; if (Calm || LabW > 0) { game.Start_(); leaving = false; return; } Play(.28f, k => t.Off(0, -k * k * 60).Op(1 - k), () => { t.Off(0, 0).Op(1); leaving = false; game.Start_(); }); }

        void BuildTitle()
        {
            // a press anywhere that is not a button starts the first shift
            var all = Kit.Box(screenL, true).Fill(); all.RegisterCallback<PointerUpEvent>(e => { if (e.target == all) StartPlay(); });
            var tx = Kit.Tex("title"); float asp = tx ? (float)tx.width / tx.height : 1.9f; float sw = Mathf.Min(UW - 20, Short ? UH * .56f * asp : Mathf.Min(UH * .44f * asp, 760)); float sh = sw / asp; float top = Short ? 4 : Tall ? UH * .06f : UH * .05f;
            var sign = Kit.Box(screenL).Size(sw, sh).Abs((UW - sw) / 2, top); if (tx) { sign.style.backgroundImage = tx; sign.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain); } else SignText(sign, sw);
            sign.style.transformOrigin = new TransformOrigin(Length.Percent(50), 0);
            // the hint: a hand rocking a ball
            float hs = Short ? 120 : 150; var hint = Kit.Box(screenL).Abs(0, null, 0, Short ? UH * .5f - hs * .5f - 14 : Tall ? 210 : 150).Col(Align.Center);
            if (Short) { hint.style.left = 24; hint.style.right = StyleKeyword.Auto; hint.style.bottom = 12; }
            var pic = new Drawn((m, r) => DrawHint(m, r)).Size(hs * 1.5f, hs * .8f).In(hint); var plate = Kit.Box(hint).Pad(4, 12, 5, 12).Bg(Ink.Black.A(.72f)).Mar(6); Kit.Text(game.TouchDevice ? "Drag from side to side. In time." : game.PadActive ? "Rock the stick. In time." : "Move from side to side. In time.", Kit.Bold, 17, Ink.Cream, TextAnchor.MiddleCenter).In(plate);
            // buttons
            var row = Kit.Box(screenL); if (Short) row.Abs(null, null, 14, 12).Row(Align.Center, Justify.FlexEnd); else if (Tall) row.Abs(20, null, 20, 44).Col(Align.Stretch); else row.Abs(0, null, 0, 50).Row(Align.Center, Justify.Center);
            bool save = HasSave; var go = new Btn(Btn.Look.Enamel, Ink.Yellow, save ? "CARRY ON" : "START WORK", Short ? 26 : 30).Mar(5, 6, 5, 6).In(row); go.Click = StartPlay; go.style.minHeight = 58; go.style.minWidth = 210; first = go;
            var small = Kit.Box(row).Row(Align.Center, Justify.Center).Fix(); if (save) { var n = new Btn(Btn.Look.Paper, Ink.Paper, "New game", 18).Mar(5, 6, 5, 6).In(small); n.Click = () => Confirm("Start again from the first shed? Your crane, your money and the shelf all go.", "Start again", () => { game.ResetSave(); Rebuild(); StartPlay(); }); }
            var st = new Btn(Btn.Look.Paper, Ink.Paper, "Settings", 18, Icon.Gear, 20).Mar(5, 6, 5, 6).In(small); st.Click = () => OpenMenu();
            if (!Short) Kit.Text("Halloran & Daughter, Demolition. Est. 1931.   v" + Version, Kit.Body, 13, Ink.Cream.A(.85f), TextAnchor.LowerCenter).Line(.6f, Ink.Black.A(.6f)).Abs(0, null, 0, 14).In(screenL);
            else Kit.Text("v" + Version, Kit.Body, 12, Ink.Cream.A(.85f)).Abs(null, 6, 8).In(screenL);
            Play(Calm ? .3f : .9f, k => { float q = Kit.Back(k); if (Calm) sign.Op(k); else sign.Off(0, -(1 - q) * (sh + top + 20)).Rot((1 - Mathf.Clamp01(k)) * -4); }); Play(.5f, k => { row.Op(k); hint.Op(k); }, null, .5f);
            tick = dt => { pic.MarkDirtyRepaint(); if (!Calm) sign.Rot(Mathf.Sin(time * .9f) * .35f); };
        }
        void SignText(VisualElement s, float w) { var b = Kit.Box(s).Fill().Bg(Ink.Red).Col(Align.Center, Justify.Center); Kit.Text("DOWN BY", Kit.Head, w * .15f / Kit.TextScale, Ink.Cream).In(b); Kit.Text("FRIDAY", Kit.Head, w * .23f / Kit.TextScale, Ink.Yellow).In(b); }

        void DrawHint(MeshGenerationContext m, Rect r)
        {
            var p = m.painter2D; float t = time * 2.3f, s = Mathf.Sin(t), lag = Mathf.Sin(t - 1.25f); float cx = r.center.x + s * r.width * .22f, y0 = r.y + r.height * .18f; float len = r.height * .52f, a = (lag - s) * .75f; var hook = new Vector2(cx, y0); var ball = hook + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * len;
            void Both(Action<Color, float> d) { d(Ink.Black.A(.75f), 5); d(Ink.Cream, 2.4f); }
            Both((c, w) => { Kit.Stroke(p, c, w, new Vector2(r.x + r.width * .14f, y0), new Vector2(r.xMax - r.width * .14f, y0)); foreach (int q in new[] { -1, 1 }) { float x = r.center.x + q * r.width * .36f; Kit.Stroke(p, c, w, new Vector2(x - q * 7, y0 - 6), new Vector2(x, y0), new Vector2(x - q * 7, y0 + 6)); } });
            Both((c, w) => Kit.Stroke(p, c, w, hook, ball)); Kit.Disc(p, ball, r.height * .15f + 1.8f, Ink.Black.A(.8f)); Kit.Disc(p, ball, r.height * .15f, Ink.Yellow); Kit.Disc(p, ball + new Vector2(-4, -4), r.height * .045f, Ink.Cream.A(.8f));
            var hr = new Rect(cx - 17, y0 - 4, 42, 42); Icon.Trace(p, Icon.Hand, hr, Ink.Black, 3.6f, true); Icon.Trace(p, Icon.Hand, hr, Ink.Cream, .8f, true);
        }

        // ---- moving on: one part of the old crane goes into the new one
        bool movePreview; Station? melt;
        void BuildMove()
        {
            var back = Kit.Box(screenL, true).Fill().Bg(new Color(.07f, .06f, .06f, .62f)); var sc = Scroller(back).Fill(); var col = sc.contentContainer; col.Col(Align.Center).Pad(Short ? 10 : 22, 12, 24, 12);
            int nt = Mathf.Min(R.Towns.Count - 1, R.S.Town + 1); var town = R.Towns.Count > 0 ? R.Towns[Mathf.Max(0, nt)] : null; Kit.Text("BREAKING HER UP", Kit.Stencil, Short ? 30 : Narrow ? 36 : 48, Ink.Yellow, TextAnchor.MiddleCenter).In(col);
            Kit.Text("The old crane goes for scrap. One part of her gets melted into the next one, and stays in it for good." + (town != null ? "  Next stop: " + town.Name + "." : ""), Kit.Body, 18, Ink.Cream, TextAnchor.UpperCenter, true).Mar(4, 0, 12).In(col).style.maxWidth = 640;
            var grid = Kit.Box(col).Row(Align.Stretch, Justify.Center, true); grid.style.maxWidth = 1120; int i = 0; bool one = Narrow; Btn go = null; var cards = new List<(Paper p, Station s, Stamp st)>();
            foreach (var d in R.Melts)
            {
                bool done = R.S.Melted.Contains(d.Part); var hit = new Btn(Btn.Look.Tag, Ink.Buff) { Rad = 2 }.Pad(0).Mar(7).In(grid); hit.style.alignItems = Align.Stretch; var c = new Paper(Sheet.Card, done ? Ink.Buff.Mul(.75f) : Ink.Buff, i + 4).Pad(12, 14, 12, 14).In(hit).NoPick(); float cw = one ? Mathf.Min(UW - 40, 420) : Short ? 200 : Mathf.Min(204, (UW - 100) / 3); c.W(cw);
                if (one) c.Row(Align.Center); else c.Col(Align.Center); var ic = new Icon(Icon.For(d.Part), one ? 44 : 62, Ink.Red, 1.7f).In(c); ic.Mar(2, one ? 14 : 0, one ? 0 : 6); var tcol = Kit.Box(c).Col(one ? Align.FlexStart : Align.Center).Grow(); Kit.Text(d.Name.ToUpperInvariant(), Kit.Head, 22, Ink.Black, one ? TextAnchor.UpperLeft : TextAnchor.UpperCenter, true).In(tcol); Kit.Text(done ? "Already in her." : d.Line, Kit.Body, 16, Ink.Black, one ? TextAnchor.UpperLeft : TextAnchor.UpperCenter, true).Mar(3).In(tcol);
                var stamp = new Stamp("MELT", Ink.Red, 26).Rot(-12).Show(false).In(c); stamp.Abs(null, 8, 8); cards.Add((c, d.Part, stamp)); var part = d.Part; if (done) hit.SetOn(false);
                hit.Click = () => { melt = part; UiSound?.Invoke("stamp"); foreach (var q in cards) { q.st.Show(q.s == part); q.p.Tint = q.s == part ? Ink.Cream : R.S.Melted.Contains(q.s) ? Ink.Buff.Mul(.75f) : Ink.Buff; q.p.MarkDirtyRepaint(); } go.SetOn(true); go.Focus(); }; if (first == null && !done) first = hit; SlideIn(c, 0, 40, (i % 2 == 0 ? -1 : 1) * .6f, i * .06f); i++;
            }
            var row = Kit.Box(col).Row(Align.Center, Justify.Center).Mar(14); if (movePreview && game.Phase != Phase.Move) { var b = new Btn(Btn.Look.Paper, Ink.Paper, "Not yet", 18).Mar(0, 12).In(row); b.Click = () => { movePreview = false; BuildPhase(); }; }
            go = new Btn(Btn.Look.Enamel, Ink.Yellow, "INTO THE FURNACE", 26).In(row); go.style.minHeight = 58; go.SetOn(melt != null); go.Click = () => { if (melt == null) return; var x = melt.Value; melt = null; movePreview = false; game.Move(x); if (game.Phase == Phase.Yard) BuildPhase(); };
        }

        // ---- the last job: it has to be up by Friday
        void BuildFinale()
        {
            int n = R.S.FinalePieces, tot = Mathf.Max(1, R.FinaleTotal); float w = Mathf.Min(UW - 24, 430); var c = new Paper(Sheet.Card, Ink.Cream, 9).Pad(12, 18, 12, 18).In(screenL); c.W(w).Abs((UW - w) / 2, Tall ? 92 : null, null, Tall ? null : 16).Col(Align.Center); c.name = "finale";
            Kit.Text("IT HAS TO BE UP BY FRIDAY", Kit.Head, 21, Ink.Red, TextAnchor.MiddleCenter).In(c); var name = Kit.Text("", Kit.Head, 28, Ink.Black, TextAnchor.MiddleCenter, true).In(c); var line = Kit.Text("", Kit.Body, 17, Ink.Black, TextAnchor.UpperCenter, true).In(c);
            var wall = new Drawn((m, r) => { var p = m.painter2D; int per = Mathf.Max(8, Mathf.CeilToInt(tot / 2f)), k = 0; float bw = r.width / (per + .5f), bh = r.height / Mathf.Ceil(tot / (float)per); for (int row = 0; k < tot; row++) for (int x = 0; x < per && k < tot; x++, k++) { var q = new Rect(r.x + (x + (row % 2) * .5f) * bw + 1, r.yMax - (row + 1) * bh + 1, bw - 2, bh - 2); if (k < R.S.FinalePieces) Kit.Rect(p, q, Ink.Mix(Ink.Red, Ink.Yellow, Kit.Hash(k) * .25f)); else Btn.Ring(p, q, 0, Ink.Black.A(.4f), 1); } }).H(26).Mar(9).In(c); wall.style.alignSelf = Align.Stretch;
            void Fresh() { var q = R.FinaleNext; n = R.S.FinalePieces; name.text = q != null ? q.Name : "That's it, then."; line.text = q != null ? q.Line : "Have a look at it."; wall.MarkDirtyRepaint(); }
            Fresh(); SlideIn(c, 0, 40); var prev = tick; tick = dt => { prev?.Invoke(dt); if (n != R.S.FinalePieces) { Fresh(); if (!Calm) Play(.3f, k => c.Scl(1 + .05f * Mathf.Sin(k * Mathf.PI))); } };

        }

        // ---- credits
        static readonly string[] Roll = { "#DOWN BY FRIDAY", "Halloran & Daughter, Demolition", "", "#ON THE JOB", "Maureen, in the office, on the radio", "Kev, on the broom, then the levers", "Barbara, unpaid", "Mr Pell, for the council", "Dad, who drew the first one on a betting slip", "", "#MADE WITH", "Code, models, textures, music and sound", "written by Claude for nearbycoder", "Models, renders and textures: bloodshot", "Engine: Unity 7", "", "#LETTERING", "Fira Sans, by Carrois and Edenspiekermann", "Halloran Stencil, cut from Fira Sans", "Permanent Marker, by Font Diner", "Liberation Mono and Serif, by Ascender", "", "#NOT HARMED", "One bench, one tree, one cat's window", "", "Nothing was left standing", "that should have come down.", "", "Something was put up." };
        void BuildCredits()
        {
            var bg = Kit.Box(screenL, true).Fill().Bg(new Color(.05f, .05f, .05f, .45f)); bg.style.overflow = Overflow.Hidden; float w = Mathf.Min(UW, 620); var col = Kit.Box(bg).W(w).Abs((UW - w) / 2, UH).Col(Align.Center); var s = R.S;
            foreach (var l in Roll) { if (l == "") Kit.Box(col).H(30); else if (l[0] == '#') Kit.Text(l.Substring(1), Kit.Stencil, l.Contains("FRIDAY") ? (Narrow ? 44 : 62) : 28, Ink.Yellow, TextAnchor.MiddleCenter).Line(1, Ink.Black).Mar(6, 0, 4).In(col); else Kit.Text(l, Kit.Body, 20, Ink.Cream, TextAnchor.MiddleCenter, true).Line(.6f, Ink.Black).Mar(3).In(col); }
            Kit.Box(col).H(40); var d = new Paper(Sheet.Docket, Ink.Pink, 5).Pad(18, 20, 18, 20).In(col); d.W(Mathf.Min(w - 30, 380)); Kit.Text("FINAL ACCOUNT", Kit.Head, 24, Ink.Black, TextAnchor.MiddleCenter).Mar(0, 0, 8).In(d);
            void L(string a, string b) { var r = Kit.Box(d).Row(Align.Center, Justify.SpaceBetween).Mar(3); Kit.Text(a, Kit.Typed, 15, Ink.Blue).In(r); Kit.Text(b, Kit.Typed, 15, Ink.Blue).In(r); }
            L("Brought down", Kit.Tonnes(s.TonnesEver)); L("Buildings", s.JobsDone.ToString()); L("Down by Friday", s.JobsOnTime.ToString()); L("Left standing", s.KeptThings.Count.ToString()); L("On the shelf", s.Keepsakes.Count.ToString()); L("Biggest fall", Kit.Tonnes(s.BiggestFall)); L("Took home", Kit.MoneyShort(s.MoneyEver));
            float y = 0, sp = Calm ? 40 : 46; bool fast = false; bg.RegisterCallback<PointerDownEvent>(e => fast = true); bg.RegisterCallback<PointerUpEvent>(e => fast = false);
            var over = new Btn(Btn.Look.Enamel, Ink.Yellow, "OVERTIME", 28).Show(false).In(screenL); over.W(Mathf.Min(UW - 40, 260)).H(60).Abs((UW - Mathf.Min(UW - 40, 260)) / 2, null, null, 24); over.Click = () => game.NextShift(); first = over; var skip = new Btn(Btn.Look.Paper, Ink.Paper, "Skip", 16).Abs(null, null, 14, 14).In(screenL); skip.Click = () => y = 99999;
            tick = dt => { float hh = col.layout.height; if (float.IsNaN(hh) || hh < 10) return; float end = UH + hh - Mathf.Max(0, (UH - 110 - d.layout.height) / 2) - 110; y = Mathf.Min(y + dt * sp * (fast ? 5 : 1), end); col.Off(0, -y); if (y >= end && over.style.display == DisplayStyle.None) { over.Show(true); skip.Show(false); SlideIn(over, 0, 60); AfterOpen(); } };
        }

        ScrollView Scroller(VisualElement p)
        {
            var s = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic, mouseWheelScrollSize = 200 }; s.focusable = false; p.Add(s); s.Grow(); s.contentContainer.style.flexShrink = 0;
            s.RegisterCallback<FocusInEvent>(e => { if (Btn.ShowFocus && e.target is VisualElement v && v != s) s.ScrollTo(v); });
            return s;
        }
    }
}
