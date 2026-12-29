// The working day: money, the week, what is left of the building, the tools you own, what each fall paid.
using System;
using System.Collections.Generic;
using DBF.Rules;
using DBF.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace DBF.Game
{
    public sealed partial class Screens
    {
        sealed class Hud
        {
            public Label money, down, tnt; public Drawn week, elev; public double shown; public float pulse, elevWait; public Btn letGo, thump, dyn, fuse, goose, off; public VisualElement tools; public bool armed, gooseOn; public int left = -1; public float lastTime = -1;
            public readonly List<(Rect r, byte s)> bricks = new List<(Rect, byte)>(); public float bw = 1, bh = 1, downNow; public string sig = "";
        }
        Hud hud; VisualElement timber, keepMark; float keepShow;

        void BuildHud()
        {
            var h = hud = new Hud(); h.shown = R.S.Money; bool tall = Tall, left = Set.LeftHanded; keepShow = 6; keepAt = 0; keepLook = 0; bool finale = game.Phase == Phase.Finale; float pad = Narrow || Short ? 10 : 18;
            // money: a cream enamel plate with stencilled figures
            var mp = Kit.Box(hudL).Abs(pad, pad).Row().Pad(5, 18, 6, 18); mp.generateVisualContent += m => Plate(m, new Rect(0, 0, mp.layout.width, mp.layout.height), Ink.Cream); h.money = Kit.Text(Kit.MoneyShort(h.shown), Kit.Stencil, Narrow || Short ? 28 : 38, Ink.Black, TextAnchor.MiddleLeft).In(mp); mp.style.transformOrigin = new TransformOrigin(0, 0); h.money.name = "money"; mp.name = "moneyPlate";
            // menu
            var pause = new Btn(Btn.Look.Enamel, Ink.Teal, null, 20, Icon.Pause, 24, Ink.Cream).Pad(0).Size(48, 48).Abs(null, pad, pad).In(hudL); pause.Click = OpenMenu; pause.focusable = false; pause.tooltip = "Menu";
            // the week
            if (!finale)
            {
                float ww = tall ? Mathf.Min(UW - 2 * pad - 92, 236) : Short ? 230 : 300, wh = tall ? 74 : Short ? 66 : 88; h.week = new Drawn((m, r) => DrawWeek(m, r)).Size(ww, wh).In(hudL); if (tall) h.week.Abs(pad, pad + 58); else h.week.Abs((UW - ww) / 2, Short ? 4 : 8);
                // what is left of it
                float ew = tall ? 78 : Short ? 84 : 128, eh = tall ? 74 : Short ? 62 : 104; var ep = Kit.Box(hudL).Col(Align.Center).Pad(6, 6, 5, 6); if (tall) ep.Abs(null, pad + 58, pad); else ep.Abs(null, pad, pad + 58);
                ep.generateVisualContent += m => { var r = new Rect(0, 0, ep.layout.width, ep.layout.height); Kit.Shadow(m, r, 5, .3f, new Vector2(0, 3)); Kit.Rect(m.painter2D, r, Ink.Mix(Ink.Teal, Ink.Blue, .35f).Mul(.92f)); Kit.Tiled(m, r, Kit.Tex("grain"), new Color(1, 1, 1, .9f), 256); Btn.Ring(m.painter2D, new Rect(3, 3, r.width - 6, r.height - 6), 0, Ink.Cream.A(.5f), 1); };
                h.elev = new Drawn(DrawElevation).Size(ew, eh - 22).In(ep); h.down = Kit.Text("0% down", Kit.Bold, Narrow || Short ? 14 : 17, Ink.Cream, TextAnchor.MiddleCenter).In(ep);
            }
            // tools, by the thumb
            h.tools = Kit.Box(hudL); h.tools.Abs(left ? pad : null, null, left ? null : pad, Short ? 10 : tall ? 22 : 22); h.tools.Row(Align.FlexEnd, Justify.FlexEnd, true); h.tools.style.flexDirection = left ? FlexDirection.Row : FlexDirection.RowReverse; h.tools.style.flexWrap = Wrap.WrapReverse; h.tools.style.maxWidth = tall ? UW - 2 * pad - 118 : UW * .62f;
            // knock off early
            if (!finale) { h.off = new Btn(Btn.Look.Paper, Ink.Buff, Narrow ? "Knock off" : "Knock off early", 15, Icon.Dusk, 22).In(hudL); h.off.focusable = false; if (tall) h.off.Abs(left ? null : pad, null, left ? pad : null, 22); else if (left) h.off.Abs(null, null, pad, Short ? 10 : 22); else h.off.Abs(pad, null, null, Short ? 10 : 22); h.off.Click = () => { if (game.ShiftTime < .5f && game.Site != null && !game.Site.IsDown) Confirm("Knock off already? The day's not half gone.", "Knock off", () => game.EndShift()); else game.EndShift(); }; }
            Tools(); keepMark = Kit.Box(hudL).Show(false); BuildKeep(); SampleSite(); SlideIn(mp, -30, 0); SlideIn(h.tools, left ? -40 : 40, 0);
        }
        static void Plate(MeshGenerationContext m, Rect r, Color c)
        {
            if (r.width < 10) return; var p = m.painter2D; Kit.Shadow(m, r, 7, .4f, new Vector2(0, 4)); Btn.Round(p, new Rect(r.x, r.y + 2.5f, r.width, r.height), 5, c.Mul(.45f)); Btn.Round(p, r, 5, c); Kit.Tiled(m, new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), Kit.Tex("enamel"), Color.white, 256); Kit.Grad(m, new Rect(r.x + 2, r.y + 2, r.width - 4, (r.height - 4) * .48f), new Color(1, 1, 1, .34f), new Color(1, 1, 1, .05f)); Kit.Grad(m, new Rect(r.x + 2, r.y + r.height * .62f, r.width - 4, r.height * .38f - 2), new Color(0, 0, 0, 0), new Color(.15f, .05f, 0, .2f)); Btn.Ring(p, new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8), 3, Ink.Black.A(.7f), 1.5f);
            foreach (float x in new[] { r.x + 10, r.xMax - 10 }) { var o = new Vector2(x, r.center.y); Kit.Disc(p, o + new Vector2(0, .8f), 2.6f, Ink.Black.A(.5f)); Kit.Disc(p, o, 2.3f, c.Mul(.6f)); Kit.Stroke(p, Ink.Black.A(.6f), .9f, o + new Vector2(-1.3f, 1), o + new Vector2(1.3f, -1)); }
        }
        // which tools: only what is owned
        void Tools()
        {
            var h = hud; var c = R.Crane(); var site = game.Site; string sig = $"{c.CanSlip}{c.Thumper}{c.Dynamite > 0}{c.Goose}{game.TouchDevice}{game.PadActive}"; if (h.sig == sig) return; h.sig = sig; h.tools.Clear(); h.letGo = h.thump = h.dyn = h.fuse = h.goose = null; float big = Short ? 72 : Narrow ? 78 : 86, small = Short ? 60 : Narrow ? 62 : 72;
            Btn T(string label, string icon, Color plate, float sz, string key)
            {
                var b = new Btn(Btn.Look.Enamel, plate, null, 0, icon, sz * .46f).Pad(4, 4, 4, 4).Size(sz, sz).Mar(4, 4, 4, 4).In(h.tools); b.Rad = 8; b.Col(Align.Center, Justify.Center); b.focusable = false; Kit.Text(label, Kit.Head, sz > 74 ? 16 : 14, b.Icon.Col, TextAnchor.MiddleCenter).Mar(1).In(b);
                if (!game.TouchDevice && key != "") { var k = Kit.Box(b).Abs(null, -5, -5).Pad(1, 5, 1, 5).Bg(Ink.Black); Kit.Text(key, Kit.Bold, 12, Ink.Cream, TextAnchor.MiddleCenter).In(k); }
                return b;
            }
            bool pad = game.PadActive;
            if (game.Phase == Phase.Finale) return;
            if (c.CanSlip) { h.letGo = T("LET GO", Icon.LetGo, Ink.Yellow, big, pad ? "A" : "Space"); h.letGo.Held = on => game.ActionHeld = on; }
            if (c.Thumper) { h.thump = T("THUMP", Icon.Thump, Ink.Red, small, pad ? "X" : "E"); h.thump.Click = () => { game.Thump(); if (!Calm) Play(.25f, k => h.thump.Off(0, Mathf.Sin(k * Mathf.PI) * 8)); }; }
            if (c.Dynamite > 0)
            {
                h.fuse = T("LIGHT IT", Icon.Fuse, Ink.Red, small, pad ? "Y" : "F"); h.fuse.Click = () => game.LightFuse(); h.fuse.Show(false);
                h.dyn = T("STICKS", Icon.Dynamite, Ink.Cream, small, pad ? "Y" : "Q"); h.tnt = Kit.Text("", Kit.Stencil, 20, Ink.Red).Abs(6, 2).In(h.dyn); h.dyn.Click = () => { game.ArmDynamite(!game.DynamiteArmed); if (game.DynamiteArmed) { gooseArmed = false; Toast("Tap the building where you want it."); } };
            }
            if (c.Goose) { h.goose = T("BARBARA", Icon.Goose, Ink.Teal, small, pad ? "RB" : "G"); h.goose.Click = () => { gooseArmed = !gooseArmed; if (gooseArmed) { game.ArmDynamite(false); Toast("Tap where Barbara should go. She may even go there."); } }; }
        }

        float sinceSample;
        void TickHud(float dt)
        {
            var h = hud; if (h == null || h.money == null) return; double target = R.S.Money; if (Math.Abs(target - h.shown) > .5) { double step = (target - h.shown) * (1 - Math.Exp(-dt * 7)); if (Math.Abs(step) < 1) step = Math.Sign(target - h.shown) * Math.Min(1, Math.Abs(target - h.shown)); h.shown += step; if (Math.Abs(target - h.shown) < .5) h.shown = target; h.money.text = Kit.MoneyShort(h.shown); }
            if (h.pulse > 0) { h.pulse = Mathf.Max(0, h.pulse - dt * 3.2f); h.money.parent.Scl(1 + (Calm ? 0 : .09f) * h.pulse); }
            if (h.week != null && Mathf.Abs(h.lastTime - game.ShiftTime) > .002f) { h.lastTime = game.ShiftTime; h.week.MarkDirtyRepaint(); }
            sinceSample += dt; if (sinceSample > .3f) { sinceSample = 0; SampleSite(); Tools(); }
            if (h.dyn != null && game.Site != null)
            {
                int n = game.Site.DynamiteLeft; if (n != h.left) { h.left = n; h.tnt.text = n.ToString(); h.dyn.SetOn(n > 0 || game.DynamiteArmed); }
                bool any = game.Site.Sticks != null && game.Site.Sticks.Count > 0; if ((h.fuse.style.display == DisplayStyle.Flex) != any) h.fuse.Show(any);
                if (h.armed != game.DynamiteArmed) { h.armed = game.DynamiteArmed; h.dyn.Plate = h.armed ? Ink.Yellow : Ink.Cream; h.dyn.MarkDirtyRepaint(); }
            }
            if (h.goose != null && h.gooseOn != gooseArmed) { h.gooseOn = gooseArmed; h.goose.Plate = gooseArmed ? Ink.Yellow : Ink.Teal; h.goose.Icon.Col = gooseArmed ? Ink.Black : Ink.Cream; h.goose.Icon.MarkDirtyRepaint(); h.goose.MarkDirtyRepaint(); }
            TickKeep(dt);
        }

        // ---- five leaves and the sun over them
        static readonly string[] Days = { "MON", "TUE", "WED", "THU", "FRI" };
        void DrawWeek(MeshGenerationContext m, Rect r)
        {
            var p = m.painter2D; int today = (int)R.S.Today; float t = Mathf.Clamp01(game.ShiftTime); int n = 5; float gap = 4, lw = (r.width - gap * (n - 1)) / n, lh = Mathf.Min(r.height * .46f, lw * .86f), top = r.yMax - lh - 4; float ah = top - 10 - r.y;
            // the sky: an arc, travelled part solid
            Vector2 At(float k) { float a = Mathf.PI * (1 - k); return new Vector2(r.center.x + Mathf.Cos(a) * (r.width * .5f - 13), top - 2 - Mathf.Sin(a) * (ah - 1)); }
            void Arc(Color c, float w, float a, float b) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(At(a)); int q = 24; for (int i = 1; i <= q; i++) p.LineTo(At(Mathf.Lerp(a, b, i / (float)q))); p.Stroke(); }
            Arc(Ink.Black.A(.55f), 5, 0, 1); Arc(Ink.Cream.A(.6f), 2, 0, 1); Arc(Ink.Yellow, 3, 0, Mathf.Max(.002f, t));
            for (int i = 0; i < n; i++)
            {
                var q = new Rect(r.x + i * (lw + gap), top, lw, lh); bool past = i < today, now = i == today || today > 4 && i == 4; if (past && !(today > 4 && i == 4)) { float th = lh * .34f; Kit.Rect(p, new Rect(q.x, q.y, q.width, th), Ink.Buff.Mul(.86f)); for (int k = 0; k < 6; k++) Kit.Poly(p, Ink.Buff.Mul(.86f), new Vector2(q.x + q.width * k / 6, q.y + th - .5f), new Vector2(q.x + q.width * (k + 1) / 6, q.y + th - .5f), new Vector2(q.x + q.width * (k + .5f) / 6, q.y + th + 2 + Kit.Hash(i * 9 + k) * 4)); Kit.Rect(p, new Rect(q.x, q.y, q.width, 3), Ink.Red.Mul(.8f)); continue; }
                if (now) { q.y -= 3; q.height += 4; q.x -= 1.5f; q.width += 3; } Kit.Shadow(m, q, 4, .35f, new Vector2(0, 2)); Kit.Rect(p, q, now ? Ink.Paper : Ink.Buff); Kit.Rect(p, new Rect(q.x, q.y, q.width, q.height * .27f), now ? Ink.Red : Ink.Red.Mul(.75f)); foreach (float f in new[] { .25f, .75f }) Kit.Disc(p, new Vector2(q.x + q.width * f, q.y + q.height * .13f), 1.5f, Ink.Black);
                m.DrawText(today > 4 && i == 4 ? "LATE" : Days[i], new Vector2(q.x + (q.width - DayW(i, today, lh)) / 2, q.y + q.height * .32f), lh * .44f, now ? Ink.Black : Ink.Black.A(.7f), DayFont());
            }
            var sun = At(t); var sc = t > .8f ? Ink.Mix(Ink.Yellow, new Color(.95f, .42f, .16f), (t - .8f) * 5) : Ink.Yellow; Kit.Disc(p, sun, 9.5f, Ink.Black.A(.5f)); Kit.Disc(p, sun, 8, sc); Kit.Disc(p, sun + new Vector2(-2, -2), 3, Color.white.A(.35f)); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + t * 3; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); Kit.Stroke(p, sc, 2, sun + d * 10.5f, sun + d * 13); }
        }
        UnityEngine.TextCore.Text.FontAsset dayFont; UnityEngine.TextCore.Text.FontAsset DayFont() { if (!dayFont) dayFont = UnityEngine.TextCore.Text.FontAsset.CreateFontAsset(Kit.Head); return dayFont; }
        float DayW(int i, int today, float lh) { string s = today > 4 && i == 4 ? "LATE" : Days[i]; float w = 0; foreach (char c in s) w += c == 'M' || c == 'W' ? .62f : c == 'I' ? .25f : c == 'E' || c == 'F' || c == 'L' ? .39f : .47f; return w * lh * .44f; }

        // ---- the elevation: every piece still up, drawn; every piece down, gone
        void SampleSite()
        {
            var h = hud; var s = game.Site; if (h?.elev == null || s == null || s.Blocks == null) return; h.bricks.Clear(); int n = s.BlockCount; int stride = Mathf.Max(1, n / 1400); float w = 1, t = 1, minx = 1e9f; var B = s.Blocks; var bodies = s.Bodies;
            for (int i = 0; i < n; i += stride) { ref var b = ref B[i]; if (b.Prop >= 0 || (b.Flags & (BlockFlags.Shard | BlockFlags.Loose | BlockFlags.Keep)) != 0) continue; minx = Mathf.Min(minx, b.RestX - b.Hx); w = Mathf.Max(w, b.RestX + b.Hx); t = Mathf.Max(t, b.RestY + b.Hy); bool up = (b.Flags & (BlockFlags.Gone | BlockFlags.Baked)) == 0 && b.Body >= 0 && bodies != null && b.Body < bodies.Length && bodies[b.Body].InvMass == 0; h.bricks.Add((new Rect(b.RestX - b.Hx, b.RestY - b.Hy, b.Hx * 2, b.Hy * 2), (byte)(up ? b.Mat == Mat.Glass ? 2 : 1 : 0))); }
            if (minx > 1e8f) minx = 0; for (int i = 0; i < h.bricks.Count; i++) { var q = h.bricks[i]; q.r.x -= minx; h.bricks[i] = q; } h.bw = Mathf.Max(1, w - minx); h.bh = t; h.downNow = Mathf.Clamp01(s.Down / Tuning.DownGoal); h.down.text = s.IsDown ? "It's down" : Mathf.FloorToInt(h.downNow * 100) + "% down"; h.elev.MarkDirtyRepaint();
        }
        void DrawElevation(MeshGenerationContext m, Rect r)
        {
            var h = hud; if (h == null || h.bricks.Count == 0) return; var p = m.painter2D; float line = 16; var a = new Rect(r.x + 3, r.y + 3, r.width - line - 4, r.height - 6); float k = Mathf.Min(a.width / h.bw, a.height / h.bh), ox = a.x + (a.width - h.bw * k) / 2, oy = a.yMax; int n = Mathf.Min(h.bricks.Count, 1600); var d = m.Allocate(n * 4, n * 6);
            for (int i = 0; i < n; i++)
            {
                var (q, s) = h.bricks[i]; var c = s == 1 ? Ink.Cream : s == 2 ? new Color(.95f, .8f, .4f, .75f) : Ink.Cream.A(.13f); float x0 = ox + q.xMin * k, x1 = ox + q.xMax * k, y1 = oy - q.yMin * k, y0 = oy - q.yMax * k; float g = Mathf.Min(.35f, (x1 - x0) * .12f); x0 += g; x1 -= g; y0 += g; y1 -= g; void V(float x, float y) => d.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = c }); V(x0, y0); V(x1, y0); V(x1, y1); V(x0, y1);
            }
            for (int i = 0; i < n; i++) { int b = i * 4; d.SetNextIndex((ushort)b); d.SetNextIndex((ushort)(b + 1)); d.SetNextIndex((ushort)(b + 2)); d.SetNextIndex((ushort)b); d.SetNextIndex((ushort)(b + 2)); d.SetNextIndex((ushort)(b + 3)); }
            Kit.Stroke(p, Ink.Cream.A(.8f), 1.5f, new Vector2(r.x + 2, oy + 1), new Vector2(r.xMax - 2, oy + 1));
            // plumb line
            float px = r.xMax - 8, y = Mathf.Lerp(r.y + 5, oy - 7, h.downNow); Kit.Stroke(p, Ink.Yellow, 1.2f, new Vector2(px, r.y + 1), new Vector2(px, y)); Kit.Poly(p, Ink.Yellow, new Vector2(px - 3.6f, y - 3), new Vector2(px + 3.6f, y - 3), new Vector2(px + 2.6f, y + 2), new Vector2(px, y + 7), new Vector2(px - 2.6f, y + 2));
        }

        // ---- the thing to leave standing
        VisualElement keepArrow; Label keepText; int keepAt; float keepLook;
        void BuildKeep() { var job = R.CurrentJob; string s = job?.KeepNote; keepMark.Clear(); if (string.IsNullOrEmpty(s) || game.Phase == Phase.Finale) return; keepMark.Abs(0, 0); keepMark.Row(Align.Center); var tag = Kit.Box(keepMark).Row().Pad(4, 9, 5, 9); tag.generateVisualContent += m => { var r = new Rect(0, 0, tag.layout.width, tag.layout.height); Kit.Shadow(m, r, 4, .35f, new Vector2(0, 2)); Kit.Rect(m.painter2D, r, Ink.Yellow); Kit.Tiled(m, r, Kit.Tex("grain"), Color.white, 256); Btn.Ring(m.painter2D, new Rect(2.5f, 2.5f, r.width - 5, r.height - 5), 0, Ink.Black.A(.7f), 1.2f); }; keepText = Kit.Text("Leave " + LowerFirst(s), Kit.Bold, 14, Ink.Black).In(tag); keepText.style.maxWidth = 190; keepText.style.overflow = Overflow.Hidden; keepText.style.textOverflow = TextOverflow.Ellipsis; keepArrow = new Drawn((m, r) => { var c = r.center; void T(float q, Color col) => Kit.Poly(m.painter2D, col, c + new Vector2(9 + q, 0), c + new Vector2(-6 - q, -8 - q), c + new Vector2(-6 - q, 8 + q)); T(2, Ink.Black); T(0, Ink.Yellow); }).Size(26, 26).In(keepMark); }
        static string LowerFirst(string s) => string.IsNullOrEmpty(s) ? "" : s.Length > 1 && char.IsUpper(s[1]) ? s : char.ToLowerInvariant(s[0]) + s.Substring(1);
        void TickKeep(float dt)
        {
            var s = game.Site; if (keepMark == null || keepArrow == null || s == null || s.Blocks == null) return; int f = keepAt < s.BlockCount && (s.Blocks[keepAt].Flags & BlockFlags.Keep) != 0 && (s.Blocks[keepAt].Flags & BlockFlags.Gone) == 0 ? keepAt : -1; float bx = 0, by = 0, ba; if (f < 0 && time > keepLook) for (int i = 0; i < s.BlockCount; i++) if ((s.Blocks[i].Flags & BlockFlags.Keep) != 0 && (s.Blocks[i].Flags & BlockFlags.Gone) == 0) { f = keepAt = i; break; }
            if (f < 0 && time > keepLook) keepLook = time + 1;
            if (f < 0 || !s.KeepIntact || modal != null && !modalSoft) { keepMark.Show(false); return; } s.WorldPose(f, out bx, out by, out ba); var v = ToView(new Vector2(bx, by + s.Blocks[f].Hy + .3f)); bool on = v.x > .03f && v.x < .97f && v.y > .05f && v.y < .97f; keepShow -= dt; bool show = !on || keepShow > 0; keepMark.Show(show); if (!show) return;
            float w = float.IsNaN(keepMark.layout.width) ? 160 : keepMark.layout.width, hh = 34; var at = new Vector2(v.x * W - builtSafe.xMin, v.y * H - builtSafe.yMin); if (on) { keepMark.style.flexDirection = FlexDirection.Column; keepArrow.Rot(90); keepMark.Off(Mathf.Clamp(at.x - w / 2, 8, UW - w - 8), at.y - 64 + (Calm ? 0 : Mathf.Sin(time * 4) * 4)).Op(Mathf.Clamp01(keepShow)); }
            else { bool right = v.x > .5f; keepMark.style.flexDirection = right ? FlexDirection.Row : FlexDirection.RowReverse; float ang = Mathf.Atan2(at.y - Mathf.Clamp(at.y, 120, UH - 150), at.x - (right ? UW : 0)) * Mathf.Rad2Deg; keepArrow.Rot(ang); keepMark.Op(1).Off(right ? UW - w - 8 : 8, Mathf.Clamp(at.y - hh / 2, Tall ? 160 : 120, UH - 150)); }
        }

        Vector2 ToView(Vector2 world) { if (WorldToView != null) return WorldToView(world); var c = Camera.main; if (!c) return new Vector2(.5f + world.x * .02f, .8f - world.y * .04f); var v = c.WorldToViewportPoint(new Vector3(world.x, world.y, 0)); return new Vector2(v.x, 1 - v.y); }

        // ---- what a fall paid
        sealed class Pop { public Label l; public double amount; public Vector2 world; public float t, life, size; }
        readonly List<Pop> pops = new List<Pop>();
        void OnEarned(double amount, Vector2 at, float size)
        {
            if (!built || hud == null || amount < .5) return; hud.pulse = 1; foreach (var q in pops) if (q.t < .35f && (q.world - at).sqrMagnitude < 9) { q.amount += amount; q.size = Mathf.Max(q.size, size); q.l.text = "+" + Kit.MoneyShort(q.amount); Style(q); return; }
            if (pops.Count > 14) { pops[0].l.RemoveFromHierarchy(); pops.RemoveAt(0); }
            var p = new Pop { amount = amount, world = at, size = size, life = 1.15f + size * .9f, l = Kit.Text("+" + Kit.MoneyShort(amount), Kit.Stencil, 24, Ink.Cream, TextAnchor.MiddleCenter) }; p.l.Abs(0, 0).In(worldL); Style(p); pops.Add(p); TickPops(0);
        }
        void Style(Pop p) { p.l.style.fontSize = (Narrow || Short ? 18 : 22) * (1 + p.size * 1.5f) * Mathf.Min(1.25f, Kit.TextScale); p.l.style.color = p.size > .66f ? Ink.Yellow : Ink.Cream; p.l.Line(p.size > .5f ? 2.4f : 1.6f, Ink.Black); }
        void TickPops(float dt)
        {
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i]; p.t += dt; if (p.t > p.life) { p.l.RemoveFromHierarchy(); pops.RemoveAt(i); continue; } var v = ToView(p.world); float w = float.IsNaN(p.l.layout.width) ? 60 : p.l.layout.width, h = float.IsNaN(p.l.layout.height) ? 30 : p.l.layout.height; float rise = Calm ? 20 : 20 + 46 * Kit.EaseOut(p.t / p.life);
                p.l.Off(Mathf.Clamp(v.x * W - w / 2, 6, W - w - 6), Mathf.Clamp(v.y * H - h - rise, 70, H - h - 90)).Op(Mathf.Clamp01((p.life - p.t) * 3)); if (!Calm) p.l.Scl(p.t < .16f ? .5f + .7f * p.t / .16f : Mathf.Lerp(1.2f, 1, Mathf.Clamp01((p.t - .16f) * 8)));
            }
        }

        // ---- a big one
        void OnFall(float tonnes)
        {
            if (!built || hud == null || game.Phase != Phase.Shift || game.Site == null) return; float share = tonnes / Mathf.Max(1, game.Site.TotalMass); int lvl = share > .5f && tonnes > 6 ? 4 : share > .3f && tonnes > 4 ? 3 : share > .17f && tonnes > 2.5f ? 2 : share > .09f && tonnes > 1.5f ? 1 : 0; if (lvl == 0) return;
            string[][] w = { null, new[] { "THAT'LL DO", "GOOD LUMP", "NICELY" }, new[] { "TIMBER", "MIND YOUR HEADS", "STAND CLEAR" }, new[] { "THAT'S HER BACK BROKEN", "LOOK OUT BELOW", "THE WHOLE SIDE" }, new[] { "DOWN SHE COMES", "THAT'S THE LOT", "GOODNIGHT, VIENNA" } }; Callout(w[lvl][Mathf.FloorToInt(Kit.Hash((int)(tonnes * 100)) * 2.999f)], Kit.Tonnes(tonnes) + " in one go", lvl);
        }
        void Callout(string big, string small, int lvl)
        {
            timber?.RemoveFromHierarchy(); var b = timber = Kit.Box(worldL).Abs(0, H * (Tall ? .27f : Short ? .24f : .2f), 0).Col(Align.Center); float sz = (Narrow ? 30 : Short ? 34 : 46) + lvl * (Narrow ? 5 : 9); sz = Mathf.Min(sz, (W - 40) / (big.Length * .47f)) / Kit.TextScale; var col = lvl >= 3 ? Ink.Yellow : Ink.Cream; var l = Kit.Text(big, Kit.Stencil, sz, col, TextAnchor.MiddleCenter).Line(lvl >= 3 ? 3 : 2.2f, Ink.Black).In(b); var s = Kit.Text(small, Kit.Bold, Narrow ? 16 : 19, Ink.Cream, TextAnchor.MiddleCenter).Line(1.2f, Ink.Black).In(b);
            if (Calm) Play(.2f, k => b.Op(k)); else Play(.22f, k => b.Scl(1.7f - .7f * Kit.EaseOut(k)).Rot(-3).Op(k)); Play(.4f, k => b.Op(1 - k), () => b.RemoveFromHierarchy(), 1.2f + lvl * .3f);
        }

        // ---- sounds in words, for those who play with the sound off
        float capWait; VisualElement cap;
        void OnSim(SimEvent e)
        {
            if (!built || hud == null) return; if (e.Kind == Ev.KeepLost) { keepMark?.Show(false); return; } if (e.Kind == Ev.PropFound && e.Prop >= 0) return;
            if (!Set.Captions || Set.Master > .01f && Set.Effects > .01f || time < capWait) return; string s = e.Kind switch { Ev.Creak when e.Mag > .6f => "[something creaks]", Ev.Honk => "[goose]", Ev.PipeBurst => "[a pipe goes]", Ev.Fuse => "[fuse fizzing]", Ev.Bell => "[the bell rings]", Ev.Glass => "[glass]", _ => null }; if (s == null) return; capWait = time + 1.6f;
            cap?.RemoveFromHierarchy(); cap = Kit.Box(topL).Abs(0, null, 0, Tall ? 128 : 12).Row(Align.Center, Justify.Center); var q = Kit.Box(cap).Bg(Ink.Black.A(.75f)).Pad(3, 10, 4, 10); Kit.Text(s, Kit.Body, 16, Ink.Cream).In(q); var c = cap; Play(.3f, k => c.Op(1 - k), () => c.RemoveFromHierarchy(), 1.3f);
        }
    }
}
