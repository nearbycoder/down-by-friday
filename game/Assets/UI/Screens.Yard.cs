// Dusk docket, the yard and its six benches, the shelf, and everybody's paper.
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
        Station? station; bool shelfOpen; string awayText, awayA, awayB; bool awayAsked; string lastCard;
        static readonly string[] StationNames = { "THE BALLS", "THE CHAIN", "THE ENGINE", "THE BOOM", "THE HUT", "THE SKIPS" };
        static readonly string[] StationLines = { "What hangs on the end.", "What it hangs from.", "What pulls you about.", "How high, how far.", "Kev's in. So is the goose.", "Sorted rubble pays better." };

        // ---- dusk: the day's docket, counted up
        void BuildDusk()
        {
            var t = game.LastTally ?? new Tally(); var bg = Kit.Box(screenL, true).Fill().Bg(new Color(.06f, .05f, .06f, .3f)); var hold = Scroller(bg).Fill(); hold.contentContainer.Col(Align.Center, Justify.Center).Pad(12); hold.contentContainer.style.minHeight = UH;
            bool wide = Short; var d = new Paper(Sheet.Docket, Ink.Pink, 11) { Lift = 16 }.Pad(wide ? 14 : 22, 24, wide ? 14 : 22, 24).In(hold.contentContainer); d.W(Mathf.Min(UW - 24, wide ? 640 : 430)); var day = R.S.Today; int di = Mathf.Clamp((int)day - 1, 0, 5); if (day == Day.Monday) di = t.JobDone ? 4 : 0;
            Kit.Text("HALLORAN & DAUGHTER", Kit.Head, wide ? 22 : 27, Ink.Blue, TextAnchor.MiddleCenter).In(d); Kit.Text("Demolition. Takings for the day", Kit.Typed, 13, Ink.Blue, TextAnchor.MiddleCenter, true).In(d); Hr(d, Ink.Blue, 8);
            var body = Kit.Box(d); VisualElement right = d; if (wide) { body.Row(Align.Stretch, Justify.SpaceBetween); var a = Kit.Box(body).Grow(1.4f).Mar(0, 20); right = Kit.Box(body).Grow().Col(Align.Center, Justify.Center); body = a; } var job = LastJob(t); if (job != null) Kit.Text(job.Name + ", " + Kit.Tonnes(t.Tonnes) + " down", Kit.Typed, 15, Ink.Blue, TextAnchor.UpperLeft, true).Mar(0, 0, 8).In(body);
            var lines = t.Lines != null && t.Lines.Count > 0 ? t.Lines.ToList() : new List<(string, double)> { ("Rubble", t.Rubble), ("Big falls", t.Combo), ("Sorting", t.Sorting), ("On time", t.OnTime), ("Left standing", t.Keep), ("Found", t.Keepsake) }.Where(x => x.Item2 > .5).ToList(); float w0 = .35f, each = Calm ? .1f : .32f; int k = 0; bool rush = false; var rows = new List<Action>();
            foreach (var (label, amount) in lines) { var r = Kit.Box(body).Row(Align.FlexEnd, Justify.SpaceBetween).Mar(3); Kit.Text(label, Kit.Typed, 16, Ink.Blue, TextAnchor.LowerLeft, true).In(r).style.flexShrink = 1; var dots = new Drawn((m, q) => { for (float x = 6; x < q.width - 4; x += 7) Kit.Disc(m.painter2D, new Vector2(x, q.height - 5), 1, Ink.Blue.A(.5f)); }).H(16).Grow().In(r); dots.style.minWidth = 14; var v = Kit.Text("", Kit.Typed, 16, Ink.Blue, TextAnchor.LowerRight).In(r); double am = amount; rows.Add(() => v.text = Kit.MoneyShort(am)); r.Op(0); Play(each, q => { if (q <= 0) return; r.Op(1); if (!rush) v.text = Kit.MoneyShort(am * Kit.EaseOut(q)); }, () => { v.text = Kit.MoneyShort(am); UiSound?.Invoke("tick"); }, w0 + k * each); k++; }
            if (lines.Count == 0) Kit.Text("Nothing came down. It happens.", Kit.Typed, 16, Ink.Blue, TextAnchor.UpperLeft, true).In(body);
            Hr(body, Ink.Blue, 8); var tot = Kit.Box(body).Row(Align.Center, Justify.SpaceBetween); Kit.Text("TOTAL", Kit.Head, 24, Ink.Blue).In(tot); var total = Kit.Text("£0", Kit.Stencil, 36, Ink.Black, TextAnchor.MiddleRight).In(tot); double sum = t.Total > 0 ? t.Total : lines.Sum(x => x.Item2); float tw = w0 + k * each; Play(Calm ? .2f : .7f, q => total.text = Kit.MoneyShort(sum * Kit.EaseOut(q)), () => { total.text = Kit.MoneyShort(sum); UiSound?.Invoke("coin"); }, tw);
            // the stamps
            var st = Kit.Box(right).Row(Align.Center, Justify.Center, true).Mar(wide ? 0 : 14); st.style.minHeight = wide ? 60 : 66; float sw = tw + (Calm ? .1f : .6f); int si = 0; void S(string s, Color c, string small) { var x = new Stamp(s, c, Narrow ? 24 : 28, small).Mar(5, 7, 5, 7).In(st); float rot = new[] { -7f, 4f, -3f }[si % 3]; x.Op(0).Rot(rot); Play(Calm ? .15f : .2f, q => { if (q <= 0) { x.Op(0); return; } x.Op(.9f * q); if (!Calm) x.Scl(2.1f - 1.1f * q * q); }, () => { UiSound?.Invoke("stamp"); if (!Calm && Set.Shake > 0) Play(.18f, q => d.Off(Mathf.Sin(q * 22) * (1 - q) * 3 * Set.Shake, 0)); }, sw + si * .38f); si++; }
            if (t.JobDone) S(t.OnTimeDone ? "ON TIME" : "DOWN", t.OnTimeDone ? Ink.Green : Ink.Red, t.OnTimeDone ? "Friday, or before" : "overtime"); else S("STILL STANDING", Ink.Red, R.S.JobDown > 0 ? Mathf.FloorToInt(Mathf.Clamp01(R.S.JobDown / DBF.Sim.Tuning.DownGoal) * 100) + "% down" : null); if (t.KeptIt && job != null) S("KEPT", Ink.Teal, string.IsNullOrEmpty(job.KeepNote) ? null : LowerFirst(job.KeepNote)); if (!string.IsNullOrEmpty(t.KeepsakeFound)) S("FOUND", Ink.Blue, Nice(t.KeepsakeFound));
            var go = new Btn(Btn.Look.Enamel, Ink.Yellow, "TO THE YARD", 26).Mar(wide ? 8 : 18).In(wide ? right : d); go.style.alignSelf = Align.Center; go.style.minHeight = 56; go.style.minWidth = 200; go.Click = () => game.NextShift(); first = go; SlideIn(d, 0, 90, -.7f); AfterOpen();
            bg.RegisterCallback<PointerDownEvent>(e => { rush = true; foreach (var a in anims) a.wait = Mathf.Min(a.wait, .02f); });
        }
        JobDef LastJob(Tally t) { var j = R.CurrentJob; if (t.JobDone && R.Jobs != null) { int i = -1; for (int q = 0; q < R.Jobs.Count; q++) if (R.Jobs[q] == j) i = q; if (i > 0) return R.Jobs[i - 1]; } return j; }
        static string Nice(string prop) { string s = (prop ?? "").Replace('_', ' '); return s == "bell brass" ? "brass bell" : s == "ships wheel" ? "ship's wheel" : s; }
        void Hr(VisualElement p, Color c, float m) => new Drawn((g, r) => { Kit.Rect(g.painter2D, new Rect(0, 0, r.width, 1.5f), c.A(.8f)); Kit.Rect(g.painter2D, new Rect(0, 3, r.width, .8f), c.A(.6f)); }).H(5).Fix().Mar(m, 0, m).In(p);

        // ---- the yard
        void ToYard() { shelfOpen = false; if (game.AtStation != null) game.GoTo(null); station = game.AtStation; BuildPhase(); AfterOpen(); }
        void StepStation(int d) { int n = (int)Station.Count; int i = station == null ? (d > 0 ? 0 : n - 1) : ((int)station.Value + d + n) % n; shelfOpen = false; game.GoTo((Station)i); station = game.AtStation; BuildPhase(); AfterOpen(); }
        bool Afford(Station s) { foreach (var u in R.Upgrades) if (u.Station == s && R.CanSee(u) && !R.Has(u.Id) && R.CanBuy(u)) return true; return false; }

        void BuildYard()
        {
            float pad = Narrow || Short ? 10 : 18; var mp = Kit.Box(screenL).Abs(pad, pad).Row().Pad(5, 18, 6, 18); mp.generateVisualContent += m => Plate(m, new Rect(0, 0, mp.layout.width, mp.layout.height), Ink.Cream); var money = Kit.Text(Kit.MoneyShort(R.S.Money), Kit.Stencil, Narrow || Short ? 28 : 38, Ink.Black).In(mp);
            var pause = new Btn(Btn.Look.Enamel, Ink.Teal, null, 20, Icon.Pause, 24, Ink.Cream).Pad(0).Size(48, 48).Abs(null, pad, pad).In(screenL); pause.Click = OpenMenu;
            double shown = R.S.Money; tick = dt => { if (Math.Abs(shown - R.S.Money) > .5) { shown += (R.S.Money - shown) * (1 - Math.Exp(-dt * 9)); if (Math.Abs(shown - R.S.Money) < 1) shown = R.S.Money; money.text = Kit.MoneyShort(shown); } };
            if (shelfOpen) { BuildShelf(pad); return; } if (station != null) { BuildBench(station.Value, pad); return; }
            // swing tickets on the six stations
            var tags = new List<(Btn b, Station s, int i)>(); for (int i = 0; i < (int)Station.Count; i++)
            {
                var s = (Station)i; bool can = Afford(s); int any = R.Upgrades.Count(u => u.Station == s && R.CanSee(u) && !R.Has(u.Id)); var b = new Btn(Btn.Look.Tag, Ink.Buff) { Rad = 3 }.Pad(0).Abs(0, 0).In(screenL); b.style.minHeight = 44; b.style.alignItems = Align.Stretch; var p = new Paper(Sheet.Tag, can ? Ink.Paper : Ink.Buff, i) { Lift = 7 }.NoPick().Row(Align.Center).Pad(7, 12, 7, 30).In(b); if (!Narrow) new Icon(Icon.For(s), 22, Ink.Black, 1.9f).Mar(0, 7).In(p); Kit.Text(StationNames[i], Kit.Head, Narrow ? 16 : 20, Ink.Black, TextAnchor.MiddleLeft).In(p);
                if (can) new Drawn((m, r) => { Kit.Disc(m.painter2D, r.center, 7, Ink.Black); Kit.Disc(m.painter2D, r.center, 5.4f, Ink.Red); Kit.Disc(m.painter2D, r.center - new Vector2(1.6f, 1.6f), 1.6f, Color.white.A(.6f)); }).Size(16, 16).Mar(0, 0, 0, 8).In(p); else if (any == 0) new Icon(Icon.Tick, 16, Ink.Green, 3).Mar(0, 0, 0, 8).In(p);
                b.Click = () => { game.GoTo(s); station = game.AtStation; BuildPhase(); AfterOpen(); }; b.style.transformOrigin = new TransformOrigin(15, Length.Percent(50)); tags.Add((b, s, i)); if (first == null && can) first = b; p.name = "tag";
            }
            // each hangs on a thread from its bench; on a narrow screen they take turns in rows
            var from = new Vector2[tags.Count]; var knot = new Vector2[tags.Count]; var threads = new Drawn((m, r) => { for (int i = 0; i < from.Length; i++) { if (from[i] == Vector2.zero) continue; var d = knot[i] - from[i]; if (d.sqrMagnitude < 60) continue; var mid = (from[i] + knot[i]) / 2 + new Vector2(d.y * .06f, 0); var p = m.painter2D; foreach (var (c, w) in new[] { (Ink.Black.A(.55f), 3f), (Ink.Cream, 1.4f) }) { p.strokeColor = c; p.lineWidth = w; p.BeginPath(); p.MoveTo(from[i]); p.QuadraticCurveTo(mid, knot[i]); p.Stroke(); } Kit.Disc(m.painter2D, from[i], 3.4f, Ink.Black); Kit.Disc(m.painter2D, from[i], 2.2f, Ink.Cream); } }).Fill().In(screenL); threads.SendToBack();
            float sheetH = Short ? 122 : 0; void Place()
            {
                float rowH = Narrow ? 52 : Short ? 48 : 58; int rows = Narrow ? 3 : UW < 1000 ? 2 : 1;
                foreach (var (b, s, i) in tags)
                {
                    float w = float.IsNaN(b.layout.width) ? 120 : b.layout.width, h = float.IsNaN(b.layout.height) ? 44 : b.layout.height; var v = StationScreen?.Invoke(s) ?? YardSpot(s); Vector2 at = v != null ? new Vector2(v.Value.x * W - builtSafe.xMin, v.Value.y * H - builtSafe.yMin) : new Vector2(pad + (UW - 2 * pad) * (i + .5f) / 6, UH * .4f);
                    float y = at.y - h - 14 - (rows > 1 ? (rows == 3 ? new[] { 2, 0, 1, 2, 0, 1 }[i] : i % 2) * rowH : 0); var q = new Vector2(Mathf.Clamp(at.x - w / 2, 6, UW - w - 6), Mathf.Clamp(y, pad + 60, UH - h - 8 - sheetH)); b.Off(q.x, q.y); if (!Calm) b.Rot(Mathf.Sin(time * 1.3f + i * 1.7f) * 1.4f); from[i] = at; knot[i] = q + new Vector2(15, h / 2);
                }
                threads.MarkDirtyRepaint();
            }
            var t0 = tick; tick = dt => { t0(dt); Place(); }; Place();
            // the job sheet, pinned
            bool move = R.CanMove; var job = R.CurrentJob; float jw = Narrow ? UW - 20 : Short ? 440 : 400; var js = new Paper(Sheet.Card, Ink.Cream, 21) { Lift = 12 }.Pad(Short ? 10 : 16, 18, Short ? 10 : 16, 18).In(screenL); js.W(Mathf.Min(jw, UW - 20)).Abs(null, null, Narrow ? 10 : pad, Narrow ? 12 : pad); js.name = "jobsheet";
            new Drawn((m, r) => { var c = r.center; Kit.Disc(m.painter2D, c + new Vector2(1.5f, 3), 6, Ink.Black.A(.35f)); Kit.Disc(m.painter2D, c, 6.5f, Ink.Red); Kit.Disc(m.painter2D, c - new Vector2(2, 2), 2, Color.white.A(.55f)); }).Size(18, 18).Abs(Mathf.Min(jw, UW - 20) / 2 - 9, -6).In(js);
            var town = R.Towns.Count > R.S.Town ? R.Towns[R.S.Town] : null; var textCol = Kit.Box(js); VisualElement btnCol = js; if (Short) { js.Row(Align.Center); textCol.Grow(); btnCol = Kit.Box(js).Mar(0, 0, 0, 14).Fix(); }
            if (move) { var nt = R.Towns.Count > R.S.Town + 1 ? R.Towns[R.S.Town + 1] : null; Kit.Text("THAT'S THIS TOWN DONE", Kit.Head, 22, Ink.Red).In(textCol); if (nt != null) { Kit.Text(nt.Name, Kit.Head, 26, Ink.Black, TextAnchor.UpperLeft, true).In(textCol); Kit.Text(nt.Line, Kit.Body, 16, Ink.Black, TextAnchor.UpperLeft, true).In(textCol); } }
            else if (job != null)
            {
                string dn = R.S.Today == Day.Overtime ? "OVERTIME" : R.S.Today.ToString().ToUpperInvariant(); var hr = Kit.Box(textCol).Row(Align.Center, Justify.SpaceBetween); Kit.Text(dn, Kit.Head, 20, Ink.Red).In(hr); int left = 5 - (int)R.S.Today; Kit.Text(R.S.Today == Day.Overtime ? "until it's down" : left <= 1 ? "last day" : left + " days left", Kit.Typed, 13, Ink.Grey).In(hr);
                Kit.Text(job.Name, Kit.Head, Short ? 22 : 28, Ink.Black, TextAnchor.UpperLeft, true).In(textCol); Kit.Text(job.Address + (town != null && !job.Address.Contains(town.Name) ? ", " + town.Name : ""), Kit.Typed, 13, Ink.Grey, TextAnchor.UpperLeft, true).Mar(0, 0, 4).In(textCol); if (!Short) Kit.Text(job.Brief, Kit.Body, 16, Ink.Black, TextAnchor.UpperLeft, true).Mar(2, 0, 4).In(textCol);
                if (!string.IsNullOrEmpty(R.DayNote) && !Short) { Kit.Text(R.DayNote, Kit.Hand, 16, Ink.Blue, TextAnchor.UpperLeft, true).Mar(2, 0, 2).In(textCol); Kit.Text(R.DayHelp, Kit.Typed, 13, Ink.Red, TextAnchor.UpperLeft, true).Mar(0, 0, 4).In(textCol); } else if (Short && !string.IsNullOrEmpty(R.DayHelp)) Kit.Text(R.DayHelp, Kit.Typed, 13, Ink.Red, TextAnchor.UpperLeft, true).In(textCol);
                var ft = Kit.Box(textCol).Row(Align.Center, Justify.SpaceBetween, true); if (R.S.JobDown > .005f) Kit.Text(Mathf.FloorToInt(Mathf.Clamp01(R.S.JobDown / DBF.Sim.Tuning.DownGoal) * 100) + "% down so far", Kit.Bold, 15, Ink.Teal).In(ft); if (job.Pay > 0 && R.S.Today != Day.Overtime) Kit.Text(Kit.MoneyShort(job.Pay) + " if it's down by Friday", Kit.Bold, 15, Ink.Teal).In(ft); if (!string.IsNullOrEmpty(R.S.MondayTwist) && !Short) Kit.Text(R.S.MondayTwist, Kit.Hand, 16, Ink.Blue, TextAnchor.UpperLeft, true).Mar(4).In(textCol);
            }
            var row = Kit.Box(btnCol).Row(Align.Center, Justify.SpaceBetween).Mar(Short ? 0 : 10); if (Short) row.style.flexDirection = FlexDirection.ColumnReverse; int sc = R.S.Keepsakes.Count; var sh = new Btn(Btn.Look.Paper, Ink.Buff, "Shelf " + sc, 16, Icon.Shelf, 22).In(row); sh.Click = () => { shelfOpen = true; BuildPhase(); AfterOpen(); };
            var go = new Btn(Btn.Look.Enamel, Ink.Yellow, move ? "MOVE ON" : "DRIVE OUT", Short ? 22 : 26).Mar(0, 0, Short ? 6 : 0, Short ? 0 : 10).In(row); if (!Short) go.Grow(); go.style.minHeight = Short ? 48 : 56; go.Click = () => { game.NextShift(); }; if (first == null) first = go; SlideIn(js, 0, 60, .5f);
        }

        YardPlace yardPlace;
        Vector2? YardSpot(Station s) { if (!yardPlace) yardPlace = FindAnyObjectByType<YardPlace>(); var c = Camera.main; if (!yardPlace || !c) return null; var v = c.WorldToViewportPoint(yardPlace.At(s) + new Vector3(0, 3.1f, .5f)); return v.z <= 0 ? (Vector2?)null : new Vector2(v.x, 1 - v.y); }

        // ---- one bench: two or three things, either/or as two halves of one card
        void BuildBench(Station s, float pad)
        {
            bool side = !Tall; float w = Narrow ? UW : Short ? Mathf.Min(520, UW * .64f) : Tall ? UW : 480; var panel = Kit.Box(screenL, true); var pn = new Paper(Sheet.Board, new Color(.33f, .27f, .2f), 2) { Lift = 14 }.In(panel); pn.Fill(); if (side) panel.Abs(null, 0, 0, 0).W(w); else { panel.Abs(0, null, 0, 0); panel.style.maxHeight = UH * .66f; } panel.style.paddingTop = Short ? 8 : 14; panel.style.paddingBottom = Short ? 8 : 14;
            var hd = Kit.Box(panel).Row(Align.Center, Justify.SpaceBetween).Pad(0, side ? (Short ? 64 : 74) : 10, 0, 10).Fix(); var pv = new Btn(Btn.Look.Paper, Ink.Buff, null, 0, Icon.Back, 22).Pad(0).Size(46, 46).In(hd); pv.Click = () => StepStation(-1); var tt = Kit.Box(hd).Grow().Col(Align.Center); Kit.Text(StationNames[(int)s], Kit.Stencil, Narrow || Short ? 27 : 36, Ink.Yellow, TextAnchor.MiddleCenter).In(tt); if (!Short) Kit.Text(StationLines[(int)s], Kit.Body, 15, Ink.Cream.A(.9f), TextAnchor.MiddleCenter).In(tt); var nx = new Btn(Btn.Look.Paper, Ink.Buff, null, 0, Icon.Next, 22).Pad(0).Size(46, 46).In(hd); nx.Click = () => StepStation(1);
            var sc = Scroller(panel).Mar(6); var list = sc.contentContainer.Pad(4, Narrow ? 12 : 18, 12, Narrow ? 12 : 18); var see = R.Upgrades.Where(u => u.Station == s && R.CanSee(u)).ToList(); var done = new HashSet<string>(); var pairs = new List<(UpgradeDef a, UpgradeDef b)>();
            foreach (var u in see) { if (done.Contains(u.Id)) continue; done.Add(u.Id); UpgradeDef o = null; if (u.Excludes != "") { o = see.FirstOrDefault(x => x.Id == u.Excludes && !done.Contains(x.Id)); if (o != null) done.Add(o.Id); } pairs.Add((u, o)); }
            bool Open((UpgradeDef a, UpgradeDef b) q) => !R.Has(q.a.Id) && (q.b == null || !R.Has(q.b.Id)); var buy = pairs.Where(Open).OrderBy(q => Cost(q.a)).ToList(); var own = pairs.Where(q => !Open(q)).ToList(); int n = 0;
            foreach (var q in buy.Take(3)) { var c = q.b == null ? CardFor(q.a, n) : PairFor(q.a, q.b, n); c.Mar(0, 0, 12).In(list); SlideIn(c, 50, 0, (n % 2 == 0 ? -.4f : .35f), n * .05f); n++; } if (buy.Count > 3) Kit.Text(buy.Count - 3 == 1 ? "One more thing after these." : buy.Count - 3 + " more things after these.", Kit.Hand, 16, Ink.Cream, TextAnchor.MiddleCenter, true).Mar(0, 0, 8).In(list);
            if (buy.Count == 0) { var c = new Paper(Sheet.Card, Ink.Buff, 7).Pad(16, 18, 16, 18).Mar(0, 0, 12).In(list); Kit.Text(own.Count == 0 ? "Nothing here yet. Try the next town." : "That's everything for now. It's all on the crane.", Kit.Hand, 19, Ink.Black, TextAnchor.MiddleCenter, true).In(c); }
            if (own.Count > 0) Kit.Text("ON THE CRANE", Kit.Head, 17, Ink.Cream.A(.9f)).Mar(4, 0, 6).In(list); foreach (var q in own) { if (q.b != null || q.a.Excludes != "" && R.Has(q.a.Excludes)) PairFor(q.a, q.b, n).Mar(0, 0, 12).In(list); else Owned(q.a).Mar(0, 0, 8).In(list); n++; }
            var bk = new Btn(Btn.Look.Enamel, Ink.Cream, "BACK TO THE YARD", 20).Fix(); bk.Click = ToYard; if (side) { bk.Mar(4, 18, 0, 18); panel.Add(bk); } else { bk.Mar(4, 12, 6, 12); panel.Add(bk); } if (first == null) first = pv;
        }
        /// What it costs now: nothing when the other half of an either/or is already paid for.
        double Cost(UpgradeDef u) => R is GameRules g ? g.PriceOf(u) : u.Cost;
        void Price(VisualElement p, UpgradeDef u, bool grow)
        {
            bool can = R.CanBuy(u); var b = new Btn(Btn.Look.Enamel, can ? Ink.Yellow : Ink.Buff.Mul(.8f), Cost(u) <= 0 ? "FREE" : Kit.MoneyShort(Cost(u)), 23).In(p); b.style.minHeight = 48; b.style.minWidth = 104; if (grow) b.style.alignSelf = Align.Stretch; if (!can) b.style.opacity = .75f; if (can && first == null) first = b;
            b.Click = () => { if (!R.CanBuy(u)) { UiSound?.Invoke("no"); Play(.3f, k => b.Off(Mathf.Sin(k * 25) * (1 - k) * 5, 0)); if (!string.IsNullOrEmpty(u.Needs) && !R.Has(u.Needs)) Toast("Needs " + (R.Upgrades.FirstOrDefault(x => x.Id == u.Needs)?.Name ?? "something else") + " first."); else Toast(Kit.MoneyShort(Math.Max(1, Cost(u) - R.S.Money)) + " short."); return; } if (game.Buy(u.Id)) { if (LabW == 0) Bought(u); } };
        }
        void Bought(UpgradeDef u) { if (game.Phase == Phase.Yard) BuildPhase(); AfterOpen(); var st = Kit.Box(screenL).Fill().Col(Align.Center, Justify.Center); if (!Tall) st.style.right = UW * .4f; else st.style.bottom = UH * .6f; var x = new Stamp("ON THE CRANE", Ink.Yellow, Narrow ? 28 : 36, u.Name).Rot(-8).In(st); x.Bg(Ink.Black.A(.55f)); UiSound?.Invoke("stamp"); Play(.2f, k => { if (!Calm) x.Scl(1.8f - .8f * k); x.Op(k); }); Play(.3f, k => x.Op(1 - k), () => st.RemoveFromHierarchy(), 1.1f); }
        VisualElement CardFor(UpgradeDef u, int seed)
        {
            var c = new Paper(Sheet.Tag, Ink.Buff, seed + 3).Row(Align.Center).Pad(12, 14, 12, 36); var t = Kit.Box(c).Grow().Mar(0, 12); if (u.ChangesVerb) Kit.Text("NEW TRICK", Kit.Head, 14, Ink.Red).Track(1).In(t); Kit.Text(u.Name, Kit.Head, 23, Ink.Black, TextAnchor.UpperLeft, true).In(t); Kit.Text(u.Line, Kit.Body, 16, Ink.Black, TextAnchor.UpperLeft, true).Mar(2).In(t); Price(c, u, false); return c;
        }
        VisualElement PairFor(UpgradeDef a, UpgradeDef b, int seed)
        {
            b ??= R.Upgrades.FirstOrDefault(x => x.Id == a.Excludes); var c = new Paper(Sheet.Card, Ink.Buff, seed + 3); var hd = Kit.Box(c).Pad(7, 12, 3, 12).Row(Align.Center, Justify.Center); bool any = R.Has(a.Id) || b != null && R.Has(b.Id); Kit.Text(any ? "ONE OR THE OTHER. SWAP FOR NOTHING." : "ONE OR THE OTHER", Kit.Head, 15, Ink.Red).Track(.6f).In(hd);
            var row = Kit.Box(c).Row(Align.Stretch); void Half(UpgradeDef u, bool left) { bool has = R.Has(u.Id), on = R.Active(u.Id); var h = Kit.Box(row).Pad(4, 12, 12, 12).Col(Align.Stretch); h.style.width = Length.Percent(50); if (left) { h.style.borderRightWidth = 1.5f; h.style.borderRightColor = Ink.Black.A(.45f); } if (on) h.Bg(Ink.Yellow.A(.28f)); Kit.Text(u.Name, Kit.Head, Narrow ? 19 : 21, Ink.Black, TextAnchor.UpperLeft, true).In(h); Kit.Text(u.Line, Kit.Body, 15, Ink.Black, TextAnchor.UpperLeft, true).Mar(2, 0, 8).In(h); Kit.Box(h).Grow(); if (!has) Price(h, u, true); else if (on) { new Stamp("FITTED", Ink.Green, 19).Rot(-4).In(h); Refund(h, u); } else { var sw = new Btn(Btn.Look.Enamel, Ink.Teal, "FIT THIS", 19, null, 0, Ink.Cream).In(h); sw.Click = () => { game.Toggle(u.Id); UiSound?.Invoke("click"); BuildPhase(); AfterOpen(); }; } }
            Half(a, true); if (b != null) Half(b, false); return c;
        }
        void Refund(VisualElement p, UpgradeDef u) { if (R is GameRules g && !g.CanRefund(u.Id)) return; var r = new Btn(Btn.Look.Bare, Ink.Buff, "Give back " + Kit.MoneyShort(u.Cost), 14).In(p); r.Click = () => { game.Refund(u.Id); BuildPhase(); AfterOpen(); }; }
        VisualElement Owned(UpgradeDef u) { var c = new Paper(Sheet.Card, Ink.Buff.Mul(.9f), 4) { Lift = 5 }.Row(Align.Center).Pad(5, 6, 5, 14); new Icon(Icon.Tick, 20, Ink.Green, 3).Mar(0, 10).In(c); var t = Kit.Box(c).Grow(); Kit.Text(u.Name, Kit.Head, 18, Ink.Black, TextAnchor.MiddleLeft, true).In(t); Kit.Text(u.Line, Kit.Body, 13.5f, Ink.Black.A(.85f), TextAnchor.UpperLeft, true).In(t); if (u.Cost > 0) Refund(c, u); return c; }

        // ---- the shelf
        void BuildShelf(float pad)
        {
            var back = Kit.Box(screenL, true).Fill().Bg(new Color(.06f, .05f, .05f, .45f)); back.SendToBack(); float w = Mathf.Min(UW - 16, 900); var pn = new Paper(Sheet.Board, new Color(.33f, .27f, .2f), 2) { Lift = 14 }.In(screenL); pn.W(w).Abs((UW - w) / 2, pad + 58, null, 10).Pad(12, 12, 12, 12); Kit.Text("THE SHELF", Kit.Stencil, Narrow || Short ? 28 : 38, Ink.Yellow, TextAnchor.MiddleCenter).In(pn); if (!Short) Kit.Text("One thing out of every building. They all turn up in the end.", Kit.Body, 16, Ink.Cream, TextAnchor.MiddleCenter, true).In(pn);
            var sc = Scroller(pn).Mar(8); var g = sc.contentContainer.Row(Align.Stretch, Justify.Center, true); int i = 0; float cw = Narrow ? (w - 48) / 2 : 158; foreach (var job in R.Jobs)
            {
                if (string.IsNullOrEmpty(job.Keepsake)) continue; bool got = R.S.Keepsakes.Contains(job.Keepsake) || R.S.Keepsakes.Contains(job.Id), kept = R.S.KeptThings.Contains(job.Id); if (!got && (job.Town > R.S.Town)) continue; var c = new Paper(Sheet.Card, got ? Ink.Paper : new Color(.42f, .35f, .27f), i) { Lift = 5 }.Pad(10, 10, 10, 10).Mar(6).Col(Align.Center).In(g); c.W(cw); string shape = KeepIcon(job.Keepsake); new Icon(got ? shape : Icon.Lock, 46, got ? Ink.Teal : Ink.Black.A(.35f), 1.6f).Mar(2, 0, 4).In(c); Kit.Text(got ? Cap(Nice(job.Keepsake)) : "Not found yet", Kit.Head, 18, got ? Ink.Black : Ink.Cream.A(.75f), TextAnchor.MiddleCenter, true).In(c); Kit.Text(got ? "From " + job.Name + "." + (kept ? " And " + LowerFirst(job.KeepNote) + " is still there." : "") : job.Name, Kit.Body, 14, got ? Ink.Black : Ink.Cream.A(.7f), TextAnchor.UpperCenter, true).In(c); i++;
            }
            if (i == 0) Kit.Text("Empty. Knock something down and see what falls out.", Kit.Hand, 20, Ink.Cream, TextAnchor.MiddleCenter, true).In(g); var b = new Btn(Btn.Look.Enamel, Ink.Cream, "BACK TO THE YARD", 20).In(pn); b.style.alignSelf = Align.Center; b.Click = ToYard; first = b;
        }
        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        static string KeepIcon(string k) => k switch
        {
            "piano" => "M3 6 H21 V13 H3 Z M4 13 V21 M20 13 V21 M3 13 H21 M7 10 V13 M11 10 V13 M15 10 V13", "safe" => "M4 4 H20 V20 H4 Z O12 12 4 M12 8 V6 M12 16 V18 M7 20 V22 M17 20 V22", "gnome" => "M12 1 L17 10 H7 Z M8 10 C8 14 16 14 16 10 M7 12 C5 20 8 22 12 22 C16 22 19 20 17 12", "rocking_horse" or "carousel_horse" => "M3 18 C8 23 16 23 21 18 M7 19 L8 13 H15 L17 19 M15 13 L17 5 L21 9 L19 10 L18 9 M8 13 C5 12 4 9 5 7", "grandfather_clock" => "M7 2 H17 V22 H7 Z O12 7 3 M12 12 V17 O12 18.5 1.6 M12 7 V5.5", "gramophone" => "M4 15 H16 V21 H4 Z M10 15 V11 C10 7 14 8 15 5 M12 9 C15 9 18 11 20 13 C22 8 21 4 18 2 C17 4 15 5 13 5",
            "sewing_machine" => "M3 20 H21 M5 20 V17 H19 V20 M17 17 V8 H7 V6 H18 M7 8 V14 O19.5 10 2", "trophy" => "M7 3 H17 V9 C17 14 7 14 7 9 Z M7 5 H3 C3 9 5 10 7.5 10 M17 5 H21 C21 9 19 10 16.5 10 M12 13 V18 M8 21 H16 L15 18 H9 Z", "birdcage" => "M6 21 V10 C6 2 18 2 18 10 V21 Z M12 4 V21 M9 5.5 V21 M15 5.5 V21 M12 4 V1.5", "jukebox" => "M5 22 V9 C5 1 19 1 19 9 V22 Z M8 11 C8 5 16 5 16 11 Z M8 15 H16 M8 18 H16", "ships_wheel" => "O12 12 7 O12 12 2 M12 1 V10 M12 14 V23 M1 12 H10 M14 12 H23 M4 4 L10.6 10.6 M20 20 L13.4 13.4 M20 4 L13.4 10.6 M4 20 L10.6 13.4", "neon_sign" => "M2 7 H22 V17 H2 Z M6 10 V14 M6 12 H9 M9 10 V14 M12 10 V14 M15 14 V10 H18", "chandelier" => "M12 1 V7 M4 13 C4 19 20 19 20 13 M12 7 C8 12 6 12 4 13 M12 7 C16 12 18 12 20 13 M4 13 V9 M20 13 V9 M12 17.5 V20", "time_clock" => "M5 3 H19 V21 H5 Z O12 9 4 M12 9 V7 M12 9 H14 M8 17 H16", "teapot" => "M6 9 H17 C20 14 18 20 15 20 H8 C5 20 3 14 6 9 Z M9 9 C9 6 14 6 14 9 M11.5 6.5 V5 M17.5 12 C22 10 22 17 17.5 17 M5 12 L1.5 9",
            "diving_helmet" => "M5 13 C5 2 19 2 19 13 L21 20 H3 Z O12 11 4 M12 7 V15 M8 11 H16", "telescope" => "M3 9 L17 3 L19 8 L5 13 Z M17 3 L21 2 L22.5 6.5 L19 8 M11 11 L7 22 M12 11 L17 22 M11.5 11 V20", "portrait" => "M4 2 H20 V22 H4 Z M7 5 H17 V19 H7 Z O12 10 2.5 M8 19 C8 13 16 13 16 19", "bell_brass" => "M12 2 V4 M5 18 C8 15 6 5 12 5 C18 5 16 15 19 18 Z D12 20.5 1.8 X", _ => Icon.Shelf
        };

        // ---- everybody's paper
        void OnCard(StoryCard c)
        {
            if (!built || c == null) return; if (menuOpen) return; lastCard = c.Id; string from = c.From ?? "", f = from.ToLowerInvariant(); bool radio = f.Contains("maureen") || f.Contains("radio"), dad = f.Contains("dad"), kev = f.Contains("kev"), council = f.Contains("pell") || f.Contains("council"); bool swing = game.Phase == Phase.Shift || game.Phase == Phase.Finale; bool soft = swing && (radio || kev);
            if (soft) { Radio(c, radio); return; }
            var m = OpenModal("story", soft, () => game.DismissCard()); void Done() { UiSound?.Invoke("paper"); game.DismissCard(); if (game.Card == null || game.Card == c) CloseModal(); }
            if (soft) { m.Col(Tall ? Align.Center : Align.FlexStart, Justify.FlexEnd); m.style.paddingBottom = builtSafe.yMax + (Tall ? 128 : Short ? 70 : 84); if (!Tall) m.style.paddingLeft = builtSafe.xMin + 18; } else { m.Col(Align.Center, Justify.Center); }
            float len = c.Text.Length, w = soft ? Mathf.Min(W - 24, Short ? 420 : 460) : Mathf.Min(W - 28, len > 260 ? 560 : 470); Paper p; float maxH = H - builtSafe.yMin - builtSafe.yMax - (soft ? 150 : 24); VisualElement body; float rot; string ok = "Right.";
            if (radio)
            {
                p = new Paper(Sheet.Lined, Ink.Paper, 3); p.W(w).In(m).Pad(0); var hd = Kit.Box(p).Row(Align.Center).Pad(soft ? 7 : 10, 12, soft ? 7 : 10, 12).Bg(Ink.Teal).Fix(); hd.style.borderBottomWidth = 3; hd.style.borderBottomColor = Ink.Yellow; new Drawn((g, r) => { var q = g.painter2D; Btn.Round(q, r, 4, Ink.Black); Btn.Round(q, new Rect(2, 2, r.width - 4, r.height - 4), 3, Ink.Cream.Mul(.92f)); for (int a = 0; a < 4; a++) Kit.Stroke(q, Ink.Black, 1.8f, new Vector2(7, 8 + a * 4.6f), new Vector2(r.width * .56f, 8 + a * 4.6f)); float ph = Calm ? 0 : Mathf.Sin(time * 9) * 1.2f; Kit.Disc(q, new Vector2(r.width * .78f, r.height * .5f), 5.5f, Ink.Red); Kit.Stroke(q, Ink.Cream, 1.4f, new Vector2(r.width * .78f, r.height * .5f), new Vector2(r.width * .78f + ph, r.height * .5f - 4)); }).Size(48, 30).Mar(0, 12).In(hd); Kit.Text(from.ToUpperInvariant(), Kit.Head, 20, Ink.Cream, TextAnchor.MiddleLeft).Grow().In(hd); Kit.Text("over the radio", Kit.Typed, 12, Ink.Cream.A(.85f)).In(hd);
                body = Kit.Box(p).Pad(soft ? 10 : 16, 18, soft ? 10 : 16, 40); Kit.Text(c.Text, Kit.Bold, soft ? 17 : 19, Ink.Black, TextAnchor.UpperLeft, true).In(body); rot = -.4f; ok = soft ? "Right" : "Right you are";
            }
            else if (dad)
            {
                p = new Paper(Sheet.Slip, Ink.Cream, 8); p.W(Mathf.Min(w, 400)).In(m).Pad(12, 20, 22, 20); Kit.Text("W. TIBBS, TURF ACCOUNTANT", Kit.Head, 17, Ink.Red, TextAnchor.MiddleCenter).Mar(0, 0, 14).In(p); body = Kit.Box(p); Kit.Text(c.Text, Kit.Hand, 21, Ink.Blue, TextAnchor.UpperLeft, true).In(body); Kit.Text("Dad", Kit.Hand, 24, Ink.Blue, TextAnchor.UpperRight).Mar(6).In(p); rot = -2.2f; ok = "Ta, Dad";
            }
            else if (council)
            {
                p = new Paper(Sheet.Memo, new Color(.93f, .93f, .9f), 5); p.W(w).In(m).Pad(18, 24, 20, 24); var hd = Kit.Box(p).Row(Align.Center, Justify.SpaceBetween).Fix(); var cr = new Drawn((g, r) => { var q = g.painter2D; Kit.Poly(q, Ink.Black, new Vector2(2, 2), new Vector2(r.width - 2, 2), new Vector2(r.width - 2, r.height * .55f), new Vector2(r.center.x, r.height - 1), new Vector2(2, r.height * .55f)); Kit.Rect(q, new Rect(5, r.height * .3f, r.width - 10, 3), Ink.Cream); Kit.Disc(q, new Vector2(r.center.x, r.height * .62f), 3.6f, Ink.Cream); }).Size(32, 38).Mar(0, 12).In(hd); var hc = Kit.Box(hd).Grow(); Kit.Text("BOROUGH WORKS DEPARTMENT", Kit.SerifBold, 17, Ink.Black, TextAnchor.UpperLeft, true).In(hc); Kit.Text("Memorandum. From " + from, Kit.Serif, 15, Ink.Black, TextAnchor.UpperLeft, true).In(hc); Hr(p, Ink.Black, 9); body = Kit.Box(p); Kit.Text(c.Text, Kit.Typed, 16, Ink.Black, TextAnchor.UpperLeft, true).In(body); rot = .5f; ok = "Noted";
            }
            else if (kev) { p = new Paper(Sheet.Lined, Ink.Mix(Ink.Paper, Ink.Yellow, .25f), 6); p.W(Mathf.Min(w, 420)).In(m).Pad(12, 18, 16, 42); Kit.Text("KEV", Kit.Hand, 24, Ink.Red).Mar(0, 0, 4).In(p); body = Kit.Box(p); Kit.Text(c.Text, Kit.Hand, 19, Ink.Black, TextAnchor.UpperLeft, true).In(body); rot = 1.6f; ok = "Cheers, Kev"; }
            else { p = new Paper(Sheet.Letter, Ink.Cream, 7); p.W(w).In(m).Pad(24, 28, 24, 28); body = Kit.Box(p); Kit.Text(c.Text, Kit.Serif, 20, Ink.Black, TextAnchor.UpperLeft, true).In(body); if (from != "") Kit.Text(from, Kit.Hand, 22, Ink.Blue, TextAnchor.UpperRight, true).Mar(12).In(p); rot = -.7f; }
            p.style.maxHeight = maxH; body.style.flexShrink = 1; if (len > 420 && Short) { var sc = Scroller(p); p.Insert(p.IndexOf(body), sc); sc.contentContainer.Add(body); }
            var b = new Btn(soft ? Btn.Look.Paper : Btn.Look.Enamel, soft ? Ink.Buff : Ink.Yellow, ok, soft ? 16 : 22); b.style.alignSelf = Align.FlexEnd; if (radio) b.Mar(0, 12, 12, 0); else b.Mar(14); b.style.minWidth = 96; b.Click = Done; p.Add(b); SlideIn(p, soft && !Tall ? -80 : 0, soft ? 20 : 70, rot);
            if (soft) { m.focusable = false; var id = c; Play(.25f, k => { if (k > 0 && modal == m) p.Op(1 - k); }, () => { if (modal == m && game.Card == id) Done(); }, 5 + len * .055f); }
        }

        /// <summary>Somebody on the radio while the crane is out: a slip under the calendar, clear of the crane, the ball and the wall. It goes when it is tapped, when it has been read, or soon after the first swing.</summary>
        void Radio(StoryCard c, bool maureen)
        {
            var m = OpenModal("story", true, () => game.DismissCard()); void Done() { if (game.Card == null || game.Card == c) { game.DismissCard(); CloseModal(); } else game.DismissCard(); }
            m.Col(Align.Center, Justify.FlexStart); m.style.paddingTop = builtSafe.yMin + (Short ? 60 : Tall ? 158 : 122); int len = c.Text.Length; float w = Mathf.Min(UW - 24, Short ? 460 : Tall ? 440 : 600), text = Short ? 14 : 16;
            var p = new Paper(maureen ? Sheet.Lined : Sheet.Slip, maureen ? Ink.Paper : Ink.Mix(Ink.Paper, Ink.Yellow, .25f), 3) { Lift = 5 }; p.W(w).In(m).Pad(0); var row = Kit.Box(p).Row(Align.Stretch); var tab = Kit.Box(row).Col(Align.Center, Justify.Center).Pad(4, Short ? 7 : 10, 4, Short ? 7 : 10).Bg(maureen ? Ink.Teal : Ink.Red).Fix();
            if (!Short || len > 60) new Drawn((g, r) => { var q = g.painter2D; Btn.Round(q, r, 4, Ink.Black); Btn.Round(q, new Rect(2, 2, r.width - 4, r.height - 4), 3, Ink.Cream.Mul(.92f)); for (int a = 0; a < 3; a++) Kit.Stroke(q, Ink.Black, 1.6f, new Vector2(6, 7 + a * 4.2f), new Vector2(r.width * .54f, 7 + a * 4.2f)); float ph = Calm ? 0 : Mathf.Sin(time * 9) * 1.2f; var k = new Vector2(r.width * .77f, r.height * .5f); Kit.Disc(q, k, 4.6f, Ink.Red); Kit.Stroke(q, Ink.Cream, 1.3f, k, k + new Vector2(ph, -3.4f)); }).Size(38, 23).Mar(0, 0, 2).In(tab);
            Kit.Text((c.From ?? "").Split(',')[0].ToUpperInvariant(), Kit.Head, 13, Ink.Cream, TextAnchor.MiddleCenter).In(tab); var body = Kit.Box(row).Col(Align.Stretch, Justify.Center).Pad(Short ? 5 : 9, 14, Short ? 5 : 9, 14); body.style.flexGrow = 1; body.style.flexShrink = 1; body.style.flexBasis = 0; Kit.Text(c.Text, maureen ? Kit.Bold : Kit.Hand, text, Ink.Black, TextAnchor.UpperLeft, true).In(body);
            p.RegisterCallback<PointerDownEvent>(e => Done()); SlideIn(p, 0, -30, maureen ? -.3f : .5f); m.focusable = false;
            float age = 0, swung = 0, from = game.ShiftTime, read = 1.6f + len * .028f, most = 5 + len * .055f; bool going = false; p.schedule.Execute(() => { if (going || modal != m) return; age += .1f; if (game.ShiftTime > from) swung += .1f; if (age > most || swung > 1.5f && age > read) { going = true; Play(.3f, k => { if (modal == m) p.Op(1 - k); }, () => { if (modal == m) Done(); }); } }).Every(100);
        }

        // ---- postcards from towns you finished with
        void CheckAway(Phase p) { if (awayAsked || p != Phase.Yard && p != Phase.Shift) return; awayAsked = true; try { var (t, a, b) = R.Away(DateTimeOffset.UtcNow.ToUnixTimeSeconds()); if (!string.IsNullOrEmpty(t)) { awayText = t; awayA = a; awayB = b; if (game.Card == null && modal == null) root.schedule.Execute(() => { if (awayText != null && modal == null) ShowAway(); }).StartingIn(400); } } catch (Exception e) { Debug.LogException(e); } }
        public void ShowPostcard(string text, string a, string b) { awayText = text; awayA = a; awayB = b; ShowAway(); }
        void ShowAway()
        {
            if (awayText == null || modal != null || menuOpen) return; var m = OpenModal("away", false, null); m.Col(Align.Center, Justify.Center); bool stack = Tall; float w = Mathf.Min(W - 24, stack ? 420 : 720); var p = new Paper(Sheet.Postcard, Ink.Cream, 12) { Lift = 16 }.In(m); p.W(w).Pad(12); var row = Kit.Box(p); if (!stack) row.Row(Align.Stretch); int ti = Mathf.Clamp(R.S.Town - 1, 0, Mathf.Max(0, R.Towns.Count - 1)); var town = R.Towns.Count > 0 ? R.Towns[ti] : null;
            var pic = new Drawn((g, r) => PostcardPicture(g, r, ti)).In(row); if (stack) pic.H(150); else pic.W(w * .42f).style.minHeight = 210; Kit.Text("Greetings from", Kit.Hand, 19, Ink.Cream).Line(1, Ink.Black).Abs(12, 8).In(pic); Kit.Text(town?.Name ?? "", Kit.Head, 28, Ink.Yellow, TextAnchor.UpperLeft, true).Line(1.5f, Ink.Black).Abs(12, 30, 10).In(pic);
            var t = Kit.Box(row).Grow().Pad(stack ? 12 : 4, 8, 4, stack ? 8 : 20); if (R.S.AwayMoney > 0) Kit.Text(Kit.MoneyShort(R.S.AwayMoney), Kit.Stencil, 32, Ink.Red).In(t); Kit.Text(awayText, Kit.Hand, 18, Ink.Blue, TextAnchor.UpperLeft, true).Mar(2, 0, 10).In(t); Kit.Box(t).Grow(); void Pick(bool a) { awayText = null; game.TakeAway(a); UiSound?.Invoke("coin"); CloseModal(); if (game.Phase == Phase.Yard) BuildPhase(); }
            var A = new Btn(Btn.Look.Enamel, Ink.Yellow, string.IsNullOrEmpty(awayA) ? "Lovely" : awayA, 18).Mar(4).In(t); Wrapped(A, w); A.Click = () => Pick(true); if (!string.IsNullOrEmpty(awayB)) { var B = new Btn(Btn.Look.Enamel, Ink.Cream, awayB, 18).Mar(6).In(t); Wrapped(B, w); B.Click = () => Pick(false); } SlideIn(p, 0, 80, -1.2f);
        }
        static void Wrapped(Btn b, float w) { b.Label.style.whiteSpace = WhiteSpace.Normal; b.Label.style.flexShrink = 1; b.style.flexShrink = 0; }
        static void PostcardPicture(MeshGenerationContext m, Rect r, int town)
        {
            var p = m.painter2D; Color[][] c = { new[] { new Color(.95f, .78f, .42f), Ink.Green, Ink.Red }, new[] { new Color(.62f, .7f, .78f), Ink.Red.Mul(.8f), Ink.Black }, new[] { new Color(.6f, .84f, .84f), Ink.Cream, new Color(.86f, .45f, .36f) }, new[] { new Color(.9f, .55f, .3f), Ink.Black, Ink.Grey }, new[] { new Color(.45f, .38f, .58f), Ink.Blue, Ink.Yellow } }; var q = c[Mathf.Clamp(town, 0, 4)]; float g = r.yMax - r.height * .22f; Kit.Rect(p, r, q[0]); Kit.Disc(p, new Vector2(r.x + r.width * .74f, r.y + r.height * .42f), r.height * .14f, Ink.Cream.A(.9f)); for (int i = 0; i < 9; i++) { float w = r.width / 8f, h = r.height * (.14f + .24f * Kit.Hash(i + town * 31)), x = r.x + i * w * .97f - 4; if (x + w > r.xMax) break; Kit.Rect(p, new Rect(x, g - h, w - 2, h), i % 2 == 0 ? q[1] : q[2]); if (town < 3) Kit.Poly(p, Ink.Black.A(.8f), new Vector2(x - 2, g - h), new Vector2(x + w, g - h), new Vector2(x + w / 2, g - h - w * .4f)); for (int k = 0; k < 2; k++) Kit.Rect(p, new Rect(x + w * (.2f + k * .4f), g - h * .7f, w * .18f, h * .25f), Ink.Yellow.A(.9f)); } Kit.Rect(p, new Rect(r.x, g, r.width, r.yMax - g), q[1].Mul(.65f)); Kit.Tiled(m, r, Kit.Tex("grain"), Color.white, 256); Btn.Ring(p, new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), 0, Ink.Cream, 4);
        }
    }
}
