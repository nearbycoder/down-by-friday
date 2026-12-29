using System;
using System.Collections;
using System.Collections.Generic;
using DBF.Rules;
using DBF.Sim;
using Kit.Test;
using UnityEngine;

namespace DBF.Game
{
    /// <summary>
    /// What the kit's autopilot (tools/play.sh, tools/webtest.mjs, ?test=...) can do in this game. Never changes the rules; "own", "money" and "goto" are for pictures and tests.
    /// Steps: start, swing SECONDS, day (play this shift and move on), job (until the building is down), town, all (to the credits), money X, buy, buyall, goto JOB, own a,b,c, hour H, lab N 0|1, quality N, yard, drive, station N, open NAME, ui 0|1, press NAME 0|1, freeze 0|1, knockoff, finale, cards
    /// Values: phase, town, job, day, done, money, down, owned, keeps, bodies, finished
    /// </summary>
    public sealed class Pilot : MonoBehaviour
    {
        public static bool On => Autopilot.On; Game g; public float Hour = -1;
        static float F(string[] a, int i, float d) => i < a.Length && float.TryParse(a[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : d;
        static string S(string[] a, int i) => i < a.Length ? a[i] : "";
        static void Say(string s) => Debug.Log("TEST log " + s);

        public static Pilot Attach(Game g)
        {
            var p = g.gameObject.AddComponent<Pilot>(); p.g = g; var R = (Func<GameRules>)(() => g.R); Autopilot.OnSpeed = n => g.TimeScaleSim = Mathf.Max(.05f, n);
            Autopilot.Watch("ready", () => g.Ready); Autopilot.Watch("phase", () => g.Phase.ToString()); Autopilot.Watch("town", () => R().S.Town); Autopilot.Watch("job", () => R().CurrentJob.Id); Autopilot.Watch("day", () => R().S.Today.ToString()); Autopilot.Watch("shifts", () => R().S.Shifts); Autopilot.Watch("done", () => R().S.JobsDone); Autopilot.Watch("ontime", () => R().S.JobsOnTime);
            Autopilot.Watch("money", () => Math.Round(R().S.Money, 1)); Autopilot.Watch("down", () => Mathf.Round(g.Site.Down * 1000) / 1000); Autopilot.Watch("owned", () => R().S.Owned.Count); Autopilot.Watch("keeps", () => R().S.Keepsakes.Count); Autopilot.Watch("time", () => g.ShiftTime); Autopilot.Watch("bodies", () => g.Site.ActiveBodies); Autopilot.Watch("finished", () => R().S.Finished); Autopilot.Watch("finale", () => R().S.FinalePieces); Autopilot.Watch("ballx", () => g.CraneV.BallAt.x);
            void Do(string n, Action<string[]> f) => Autopilot.Step(n, f); void Run(string n, Func<string[], IEnumerator> f) => Autopilot.Step(n, f);
            Do("start", a => { p.Cards(); g.Start_(); }); Do("cards", a => p.Cards()); Do("money", a => R().S.Money += F(a, 0, 0)); Do("buy", a => p.Shop(1)); Do("buyall", a => p.Shop(999)); Do("own", a => { foreach (var u in S(a, 0).Split(',')) if (R().Def(u) != null && !R().S.Owned.Contains(u)) R().S.Owned.Add(u); g.Site.Crane = R().Crane(); });
            Do("goto", a => { R().JumpTo(S(a, 0)); g.ImportSave(R().Serialize()); p.Cards(); }); Do("hour", a => p.Hour = F(a, 0, -1)); Do("lab", a => { g.Settings.Lab[(int)F(a, 0, 1) - 1] = S(a, 1) != "0"; g.ApplySettings(); }); Do("quality", a => { g.Settings.Quality = (int)F(a, 0, 2); g.ApplySettings(); });
            Do("textsize", a => { g.Settings.TextSize = F(a, 0, 1); g.ApplySettings(); }); Do("knockoff", a => g.EndShift()); Run("yard", p.ToYard); Do("drive", a => { p.Cards(); g.NextShift(); p.Cards(); }); Do("station", a => g.GoTo(F(a, 0, -1) < 0 ? (Station?)null : (Station)(int)F(a, 0, 0))); Do("open", a => g.Screens.Open(S(a, 0))); Do("ui", a => g.Screens.Visible = S(a, 0) != "0"); Do("freeze", a => g.Frozen = S(a, 0) != "0");
            Do("press", a => { bool on = S(a, 1) != "0"; switch (S(a, 0)) { case "thump": g.Thump(); break; case "fuse": g.LightFuse(); break; case "goose": g.SendGoose(); break; case "let": g.ActionHeld = on; break; case "pause": g.Paused = on; break; case "hands": g.PilotDone(); break; } });
            Do("finale", a => { R().JumpTo("finale"); g.ImportSave(R().Serialize()); p.Cards(); g.Start_(); }); Do("aim", a => g.PilotInput(new CraneInput { HasTarget = true, TargetX = F(a, 0, 0), TargetY = F(a, 1, 2) }));
            Run("swing", p.Swing); Run("day", a => p.Day()); Run("job", p.Job); Run("town", p.Town); Run("all", p.All); return p;
        }
        IEnumerator ToYard(string[] a) { if (g.Phase == Phase.Title) g.Start_(); yield return null; if (g.Phase == Phase.Shift) g.EndShift(); yield return null; Cards(); if (g.Phase == Phase.Dusk) g.NextShift(); yield return null; Cards(); }
        IEnumerator Swing(string[] a) { for (float e = 0; e < F(a, 0, 5) && g.Phase == Phase.Shift;) { if (S(a, 1) != "cards") Cards(); Steer(); yield return null; e += Mathf.Min(Time.deltaTime, .1f) * Mathf.Max(1, g.TimeScaleSim); } if (S(a, 1) == "keep") g.Hand = null; else g.PilotDone(); }
        IEnumerator Job(string[] a) { int n = g.R.S.JobsDone, d = 0; while (g.R.S.JobsDone == n && d++ < 400 && !g.R.InFinale) yield return Day(); Say("job done " + State()); }
        IEnumerator Town(string[] a) { int n = g.R.S.Town, d = 0; while (g.R.S.Town == n && d++ < 2000 && !g.R.InFinale && g.Phase != Phase.Credits) yield return Day(); Say("town done " + State()); }
        IEnumerator All(string[] a) { int d = 0, last = -1; while (g.Phase != Phase.Credits && !g.R.S.Finished && d++ < 6000) { yield return Day(); if (g.R.S.JobsDone != last) { last = g.R.S.JobsDone; Say("at " + State()); } } if (g.R.S.Finished) Say("CREDITS " + State()); else Debug.LogError("the autopilot is stuck: " + State()); }
        string State() { var s = g.R.S; return $"{g.Phase} town {s.Town} job {g.R.CurrentJob.Id} {s.Today} shifts {s.Shifts} done {s.JobsDone} on time {s.JobsOnTime} money {s.Money:0} down {g.Site.Down:0.00} owned {s.Owned.Count} keepsakes {s.Keepsakes.Count} kept {s.KeptThings.Count} bodies {g.Site.ActiveBodies}"; }
        void Cards() { for (int i = 0; i < 6 && g.Card != null; i++) g.DismissCard(); }

        /// <summary>The practised hand the game was balanced with: finds the wall that holds up most, and stays on it.</summary>
        void Steer() { var s = g.Site as Site; if (s == null || (g.Hand != null && s == at)) return; at = s; var h = new Hand(true, 1 + g.R.S.Shifts); g.PilotInput(new CraneInput { HasTarget = true, TargetX = s.TipX, TargetY = 2 }); g.Hand = h.Next; }
        Site at;

        IEnumerator Day()
        {
            var R = g.R; Cards(); int guard = 0;
            switch (g.Phase)
            {
                case Phase.Title: g.Start_(); yield return null; break;
                case Phase.Shift: while (g.Phase == Phase.Shift && guard++ < 40000) { Cards(); Steer(); yield return null; } g.PilotDone(); break;
                case Phase.Dusk: g.NextShift(); yield return null; break;
                case Phase.Yard: Shop(99); yield return null; Cards(); g.NextShift(); yield return null; break;
                case Phase.Move: for (int i = 0; i < (int)Station.Count; i++) if (!R.S.Melted.Contains((Station)i)) { g.Move((Station)i); break; } yield return null; break;
                case Phase.Finale: while (g.Phase == Phase.Finale && guard++ < 40000) { Cards(); var p = R.FinaleNext; if (p != null) g.PilotInput(new CraneInput { HasTarget = true, TargetX = p.X, TargetY = p.Y }); yield return null; } g.PilotDone(); break;
                case Phase.Credits: yield return null; break;
            }
        }
        void Shop(int most) { var R = g.R; for (int n = 0; n < most; n++) { UpgradeDef best = null; foreach (var u in R.Upgrades) if (R.CanSee(u) && R.CanBuy(u) && (u.Excludes == "" || !R.Has(u.Excludes)) && (best == null || u.Cost < best.Cost)) best = u; if (best == null || !g.Buy(best.Id)) return; if (most == 1) return; } }
    }
}
