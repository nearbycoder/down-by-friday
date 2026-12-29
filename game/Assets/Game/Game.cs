using System;
using System.Collections.Generic;
using DBF.Rules;
using DBF.Sim;
using Kit;
using UnityEngine;

namespace DBF.Game
{
    /// <summary>Runs the show: one building on screen, one machine, one day at a time. Everything else asks this through IGame.</summary>
    public sealed class Game : MonoBehaviour, IGame
    {
        public static Game I;
        // ---- what the rest may see
        public Phase Phase { get; private set; } = Phase.Title;
        public IRules Rules => rules; public GameRules R => rules; public ISite Site => site; public Settings Settings { get; private set; } = new Settings();
        public float ShiftTime { get; private set; } public float Hour { get; private set; } = 8;
        public bool Paused { get => paused; set { paused = value; if (value) SaveNow(); } }
        public bool TouchDevice => controls.Touch || Application.isMobilePlatform && !controls.Pad; public bool PadActive => controls.Pad;
        public Tally LastTally { get; private set; } public StoryCard Card { get; private set; } public bool ActionHeld { get; set; } public Station? AtStation { get; private set; } public bool DynamiteArmed { get; private set; }
        public event Action<Phase> PhaseChanged; public event Action<double, Vector2, float> Earned; public event Action<StoryCard> CardShown; public event Action<string> Toast; public event Action<UpgradeDef> Bought; public event Action<SimEvent> SimEvent; public event Action<float> FallEnded;

        GameRules rules; Site site; readonly Controls controls = new Controls(); CameraRig rig; CraneView crane; SiteView view; Daylight day; Place place; Fx fx; YardPlace yard; FinalePlace finale; Screens screens; Sound sound; SaveStore<Box> saves, prefs; Pilot pilot; bool paused, ready; public bool Ready => ready;
        [Serializable] public class Box { public string Text = ""; } 
        CraneView.Pose was, now; float acc, hitStop, sinceSave, fallMass, fallQuiet, popX, popY, popWait, downFor, endHold, slow = 1; double pop; int popN; string siteKey = ""; readonly Queue<StoryCard> cards = new Queue<StoryCard>(); bool pressThump, pressLight, goose, firstSwing; float cardWait; Vector2 dynAt, gooseAt; bool placeDyn; float finaleX, finaleY, finaleV, finaleHold;
        public CameraRig Rig => rig; public Controls Controls => controls; public Screens Screens => screens; public Place Place => place; public float Slow { get => slow; set => slow = value; } public bool Frozen; public float TimeScaleSim = 1; public CraneView CraneV => crane; public SiteView View => view; public Daylight Day => day;

        void Awake()
        {
            I = this; Application.targetFrameRate = Application.isMobilePlatform ? 60 : -1; Saves.Game = "down-by-friday"; saves = Saves.Open<Box>("save"); prefs = Saves.Open<Box>("settings"); try { var p = prefs.Load(); if (p != null && !string.IsNullOrEmpty(p.Text)) JsonUtility.FromJsonOverwrite(p.Text, Settings); } catch (Exception e) { Debug.LogWarning("settings: " + e.Message); }
            rules = new GameRules(); try { var b = saves.Load(); if (b != null && !string.IsNullOrEmpty(b.Text)) if (!rules.Deserialize(b.Text)) { Debug.LogWarning("the save could not be read; starting fresh"); rules = new GameRules(); } } catch (Exception e) { Debug.LogWarning("save: " + e.Message); rules = new GameRules(); }
            var cam = Camera.main; if (!cam) { var g = new GameObject("Camera") { tag = "MainCamera" }; cam = g.AddComponent<Camera>(); g.AddComponent<AudioListener>(); } Gfx.Use(cam); rig = new CameraRig(cam);
            var root = new GameObject("World").transform; view = new GameObject("Building").AddComponent<SiteView>(); view.transform.SetParent(root); var cg = new GameObject("Crane"); cg.transform.SetParent(root); crane = cg.AddComponent<CraneView>(); crane.Build(Surfaces.Model);
            day = gameObject.AddComponent<Daylight>(); place = new GameObject("Place").AddComponent<Place>(); fx = new GameObject("Fx").AddComponent<Fx>(); screens = new GameObject("Screens").AddComponent<Screens>(); sound = new GameObject("Sound").AddComponent<Sound>();
            LoadSite(); ApplySettings(); screens.Init(this); sound.Init(this); screens.UiSound += Sound.Ui; Saves.Leaving += SaveNow; Host.Shown += OnShown; controls.OverUi = p => screens.PointerOverUi(p); ready = true; pilot = Pilot.Attach(this); SetPhase(Phase.Title); Tell("title"); Resources.UnloadUnusedAssets();
        }
        void OnDestroy() { Saves.Leaving -= SaveNow; Host.Shown -= OnShown; }
        void OnShown(bool on) { if (!on && Phase == Phase.Shift && !Pilot.On) paused = true; }

        // ------------------------------------------------------------------ the building
        void LoadSite()
        {
            var j = rules.CurrentJob; var key = j.Id; var bp = rules.S.OvertimeLevel > 0 && rules.S.Finished ? Blueprints.Overtime(rules.S.OvertimeLevel, rules.S.Seed + rules.S.OvertimeLevel) : Blueprints.Build(j.Blueprint, rules.S.Seed); site = new Site(bp, rules.Crane(), rules.S.Seed * 31 + j.Index);
            if (!string.IsNullOrEmpty(rules.S.SiteSave)) try { site.Load(Convert.FromBase64String(rules.S.SiteSave)); } catch (Exception e) { Debug.LogWarning("site: " + e.Message); }
            site.ClearEvents(); view.Bind(site); if (siteKey != key || !place) { siteKey = key; place.Build(rules.S.Town, j, bp.Width); } was = now = CraneView.Pose.Of(site); acc = 0; downFor = 0; fallMass = 0; rig.Cut(); fx.Clear();
        }
        public Blueprint Plan => site.Plan;
        float Lift => rules.CraneLift;

        // ------------------------------------------------------------------ phases
        void SetPhase(Phase p) { Phase = p; ActionHeld = false; DynamiteArmed = false; bool street = p is Phase.Title or Phase.Shift or Phase.Dusk; view.gameObject.SetActive(street); crane.Show(street); place.gameObject.SetActive(street); if (yard) yard.gameObject.SetActive(p is Phase.Yard or Phase.Move); if (finale) finale.gameObject.SetActive(p is Phase.Finale or Phase.Credits); rig.Cut(); PhaseChanged?.Invoke(p); }
        void Tell(string moment) { for (int i = 0; i < 3; i++) { var c = rules.NextStory(moment); if (c == null || string.IsNullOrEmpty(c.Text)) return; cards.Enqueue(c); } }
        public void DismissCard() { Card = null; cardWait = .35f; }

        public void Start_()
        {
            if (Phase != Phase.Title) return; if (rules.S.Finished && rules.S.OvertimeLevel == 0) { rules.StartOvertime(); LoadSite(); } var s = rules.S;
            if (s.Shifts > 0 || s.JobsDone > 0) { var a = rules.Away(DateTimeOffset.UtcNow.ToUnixTimeSeconds()); if (rules.InFinale) { OpenFinale(); return; } if (!string.IsNullOrEmpty(a.text) || rules.CanMove) { OpenYard(); return; } } BeginShift();
        }
        void BeginShift() { rules.BeginShift(); site.Crane = rules.Crane(); ShiftTime = 0; endHold = 0; firstSwing = false; SetPhase(Phase.Shift); Tell("start"); if (rules.S.Today == DBF.Rules.Day.Overtime) Tell("late"); if (!string.IsNullOrEmpty(rules.DayNote)) Toast?.Invoke(rules.DayNote); SaveNow(); }
        public void EndShift() { if (Phase != Phase.Shift) return; FlushPop(); LastTally = rules.EndShift(site); if (LastTally.JobDone) rules.S.SiteSave = ""; else { site.ClearRubble(); rules.S.SiteSave = Convert.ToBase64String(site.Save()); } SetPhase(Phase.Dusk); Tell("dusk"); SaveNow(); }
        public void NextShift()
        {
            if (Phase == Phase.Dusk) { if (rules.InFinale) OpenFinale(); else OpenYard(); return; } if (Phase is not (Phase.Yard or Phase.Move)) return; if (rules.CanMove) { SetPhase(Phase.Move); return; } if (rules.InFinale) { OpenFinale(); return; } if (LastTally == null || LastTally.JobDone || siteKey != rules.CurrentJob.Id) LoadSite(); LastTally = null; BeginShift();
        }
        void OpenYard() { if (!yard) { yard = new GameObject("Yard").AddComponent<YardPlace>(); yard.Build(this); } SetPhase(Phase.Yard); AtStation = null; yard.Refresh(); if (rules.CanMove) Tell("move"); else Tell("yard"); }
        void OpenFinale() { if (!finale) { finale = new GameObject("Finale").AddComponent<FinalePlace>(); finale.Build(this); } SetPhase(Phase.Finale); finaleX = 2; finaleHold = 0; Tell("finale"); }
        public void GoTo(Station? s) { AtStation = s; }
        public bool Buy(string id) { if (!rules.Buy(id)) return false; foreach (var u in rules.Upgrades) if (u.Id == id) Bought?.Invoke(u); site.Crane = rules.Crane(); yard?.Refresh(); SaveNow(); return true; }
        public void Toggle(string id) { rules.Toggle(id); site.Crane = rules.Crane(); yard?.Refresh(); SaveNow(); }
        public void Refund(string id) { rules.Refund(id); site.Crane = rules.Crane(); yard?.Refresh(); SaveNow(); }
        public void Move(Station m) { if (!rules.CanMove) return; rules.Move(m); LastTally = null; LoadSite(); SaveNow(); yard?.Refresh(); BeginShift(); }
        public void TakeAway(bool a) { double got = rules.TakeAway(a); if (got > 0) Toast?.Invoke(Money.Text(got) + " from the old town."); SaveNow(); }
        public void Thump() { if (Phase == Phase.Shift) pressThump = true; } public void LightFuse() { if (Phase == Phase.Shift) pressLight = true; } public void ArmDynamite(bool on) { DynamiteArmed = on && Phase == Phase.Shift && site.DynamiteLeft > 0; }
        public void SendGoose() { gooseAt = controls.World; if (gooseAt.x < 0) gooseAt = new Vector2(1, site.Plan.Height * .4f); goose = true; }

        // ------------------------------------------------------------------ the save
        public void SaveNow() { if (rules == null || !ready) return; try { if (Phase == Phase.Shift && !site.IsDown) rules.S.SiteSave = Convert.ToBase64String(site.Save()); rules.S.LastSeenUtc = Math.Max(rules.S.LastSeenUtc, DateTimeOffset.UtcNow.ToUnixTimeSeconds()); saves.Save(new Box { Text = rules.Serialize() }); sinceSave = 0; } catch (Exception e) { Debug.LogWarning("save: " + e.Message); } }
        public string ExportSave() { SaveNow(); return rules.Serialize(); }
        public bool ImportSave(string text) { var r = new GameRules(); if (!r.Deserialize(text ?? "")) return false; rules = r; LastTally = null; Card = null; cards.Clear(); LoadSite(); SetPhase(Phase.Title); SaveNow(); return true; }
        public void ResetSave() { rules = new GameRules(); LastTally = null; Card = null; cards.Clear(); LoadSite(); SetPhase(Phase.Title); Tell("title"); SaveNow(); }
        public void ApplySettings()
        {
            var s = Settings; rig.Shake = s.Shake; rig.Motion = s.ReducedMotion ? .15f : 1; Lab.Push(s.Lab); for (int i = 0; i < 12; i++) if (Gfx.Is((Technique)i) != s.Lab[i]) Gfx.Set((Technique)i, s.Lab[i]); var t = s.Quality < 0 ? Gfx.AutoTier() : (Tier)s.Quality; if (Gfx.Tier != t) Gfx.Tier = t; fx.Quality = (int)t; fx.LowFlashes = s.LowFlashes; if (ready) prefs.Save(new Box { Text = JsonUtility.ToJson(s) });
        }

        // ------------------------------------------------------------------ every frame
        void Update()
        {
            if (!ready) return; float dt = Mathf.Min(Time.unscaledDeltaTime, .1f); rules.S.PlaySeconds += dt; if (cardWait > 0) cardWait -= dt; else if (Card == null && cards.Count > 0 && CanShowCard) { Card = cards.Dequeue(); CardShown?.Invoke(Card); }
            switch (Phase)
            {
                case Phase.Title: case Phase.Shift: case Phase.Dusk: Street(dt); break;
                case Phase.Yard: case Phase.Move: Yard(dt); break;
                case Phase.Finale: case Phase.Credits: Finale(dt); break;
            }
            sinceSave += dt; if (sinceSave > 15 && Phase == Phase.Shift) SaveNow();
        }
        bool CanShowCard => Phase != Phase.Shift || !paused;

        void Street(float dt)
        {
            bool live = Phase == Phase.Shift && !paused; var job = rules.CurrentJob; var cam = rig.Cam; var input = controls.Read(cam, this, dt);
            if (Phase == Phase.Title) { Hour = Mathf.Lerp(job.Hour0, job.Hour1, .72f); if (screens.Blocking) input = new CraneInput { Idle = true }; else if (controls.Any && !Pilot.On && controls.IdleFor == 0 && input.HasTarget) { } if (input.Idle) { float t = Time.time * 1.5f; input = new CraneInput { HasTarget = true, TargetX = -3.2f + Mathf.Sin(t) * 1.3f, TargetY = site.Plan.Height * .4f }; } }
            else if (Phase == Phase.Dusk) { Hour = Mathf.MoveTowards(Hour, job.Hour1 + 1.6f, dt * .5f); input = new CraneInput { Drive = 0 }; }
            else Hour = Mathf.Lerp(job.Hour0, job.Hour1, ShiftTime);
            if (live)
            {
                if (controls.Tapped && DynamiteArmed) { placeDyn = true; dynAt = controls.TapWorld; } else if (controls.Tapped && site.Crane.Goose && screens.GooseArmed) { gooseAt = controls.TapWorld; goose = true; screens.GooseArmed = false; }
                if (pressThump) input.Thump = true; if (pressLight) input.LightFuse = true; if (placeDyn) { input.PlaceDynamite = true; input.DynX = dynAt.x; input.DynY = dynAt.y; } if (goose) { input.SendGoose = true; input.GooseX = gooseAt.x; input.GooseY = gooseAt.y; }
                if (Mathf.Abs(site.TipVx) > 1) firstSwing = true;
            }
            if (pilot.Hour >= 0) Hour = pilot.Hour; if (screens.Blocking && !Pilot.On) input.Action = false; float pace = Frozen ? 0 : hitStop > 0 ? .04f : slow; hitStop -= dt; slow = Mathf.MoveTowards(slow, 1, dt * 1.6f); if (!paused || Phase != Phase.Shift) acc += dt * pace * TimeScaleSim; int steps = 0, most = TimeScaleSim > 1 ? 400 : 5;
            while (acc >= Tuning.Dt && steps < most)
            {
                acc -= Tuning.Dt; steps++; was = now; if (Hand != null) { var h = Hand(site); h.Thump |= input.Thump; h.LightFuse |= input.LightFuse; h.Action |= input.Action; if (input.SendGoose) { h.SendGoose = true; h.GooseX = input.GooseX; h.GooseY = input.GooseY; } input = h; } site.Step(input); view.Stepped(); rules.Tick(Tuning.Dt, site); now = CraneView.Pose.Of(site); if (steps == 1) { input.Thump = input.LightFuse = input.PlaceDynamite = input.SendGoose = false; if (live) { pressThump = pressLight = placeDyn = goose = false; } } Events(live); if (live) Clock(Tuning.Dt);
                if (Phase != Phase.Shift && live) break;
            }
            if (acc > Tuning.Dt * 2) acc = 0; float a = Mathf.Clamp01(acc / Tuning.Dt); if (DynamiteArmed && site.DynamiteLeft <= 0) DynamiteArmed = false; Popup(dt, live); Falls(dt);
            day.Set(Hour, rules.S.Town, job.Weather); view.SelfDraw = false; view.Spotter = site.Crane.Spotter; view.Alpha = a; view.Draw(cam); crane.Draw(site, rules, was, now, a, paused && live ? 0 : dt, Lift); var ball = crane.BallAt; float top = Mathf.Max(site.Plan.Height, site.TipY + 1.2f), lo = 0; if (Lift > 0) { lo = Lift; }
            float x0 = Mathf.Min(site.Plan.CraneMinX + 2.5f, -6.5f), x1 = site.Plan.Width + 3.5f; if (Lift <= 0) rig.Work(x0, x1, top, new Vector2(ball.x, ball.y), dt); else { float h = 26; float d = Mathf.Max(h, (x1 - x0) / rig.Cam.aspect) / (2 * Mathf.Tan(CameraRig.Fov * .5f * Mathf.Deg2Rad)) + 4; float cy = Mathf.Lerp(Lift + 9, site.Plan.Height * .5f, site.IsDown ? 1 : 0); if (site.IsDown) d *= 2.2f; rig.Aim(new Vector3((x0 + x1) * .5f, cy + 3, -d), new Vector3((x0 + x1) * .5f, cy, 0), .8f, dt); }
            place.Tick(dt, site, rig.Cam); fx.Tick(dt, rig.Cam);
        }

        void Clock(float dt)
        {
            if (Card == null || firstSwing) ShiftTime += dt / Mathf.Max(20, rules.ShiftSeconds); if (site.IsDown) { downFor += dt; if (downFor > 4.5f && site.FallingMass < .5f || downFor > 9) { EndShift(); return; } }
            if (ShiftTime >= 1) { ShiftTime = 1; endHold += dt; if (site.FallingMass < .6f || endHold > 7) EndShift(); }
        }

        void Events(bool live)
        {
            var ev = site.Events; if (ev.Count == 0) return; float big = 0;
            for (int i = 0; i < ev.Count; i++)
            {
                var e = ev[i]; fx.On(e); SimEvent?.Invoke(e); if (Phase == Phase.Shift) { double got = rules.OnEvent(e, site); if (got > 0) { pop += got; popX += e.X; popY += e.Y; popN++; popWait = .12f; } }
                switch (e.Kind)
                {
                    case Ev.Hit: { float k = Mathf.Clamp01(e.Mag / 14f); if (k > .18f && hitStop < -.12f) hitStop = Mathf.Lerp(.012f, .055f, k); rig.Hit(k * .28f); if (k > .2f) rig.Kick(new Vector2(e.Nx, e.Ny) * -k); break; }
                    case Ev.Thud: rig.Hit(Mathf.Clamp(e.Mag * .012f, 0, .22f)); break;
                    case Ev.Release: big = Mathf.Max(big, e.Mag); break;
                    case Ev.Boom: rig.Hit(.5f); hitStop = .05f; break; case Ev.Thump: rig.Hit(.35f); break;
                    case Ev.KeepLost: Toast?.Invoke("That was " + (string.IsNullOrEmpty(rules.CurrentJob.KeepNote) ? "the one thing to leave" : rules.CurrentJob.KeepNote) + "."); break;
                    case Ev.PropFound: Toast?.Invoke(rules.FoundLine(e.Prop)); break;
                    case Ev.Down: Toast?.Invoke("It's down."); slow = Settings.ReducedMotion ? 1 : .35f; rig.Push(1); break;
                }
            }
            if (big > 12 && live && !Settings.ReducedMotion && TimeScaleSim <= 1) { slow = Mathf.Min(slow, big > 60 ? .3f : .55f); rig.Push(Mathf.Clamp01(big / 80)); } ev.Clear(); site.ClearEvents();
        }
        void Popup(float dt, bool live) { if (popN == 0) return; popWait -= dt; if (popWait <= 0 || pop > rules.CurrentJob.Rate * 40) FlushPop(); }
        void FlushPop() { if (popN == 0) return; Earned?.Invoke(pop, new Vector2(popX / popN, popY / popN), Mathf.Clamp01((float)(pop / Math.Max(1, rules.CurrentJob.Rate * 20)))); pop = 0; popX = popY = 0; popN = 0; }
        void Falls(float dt) { float f = site.FallingMass; if (f > 1) { fallMass = Mathf.Max(fallMass, f); fallQuiet = 0; } else if (fallMass > 0) { fallQuiet += dt; if (fallQuiet > .5f) { if (fallMass > 3 && Phase == Phase.Shift) FallEnded?.Invoke(fallMass); fallMass = 0; } } }

        void Yard(float dt) { Hour = 18.6f; controls.Read(rig.Cam, this, dt); day.SetYard(Hour); var eye = yard.StationCam(AtStation); var look = yard.StationLook(AtStation); rig.Aim(eye, look, .45f, dt); yard.Tick(dt, rig.Cam); fx.Tick(dt, rig.Cam); }

        // ------------------------------------------------------------------ putting something up
        void Finale(float dt)
        {
            Hour = 18.2f; var input = controls.Read(rig.Cam, this, dt); day.SetFinale(Phase == Phase.Credits ? 1 : (float)rules.S.FinalePieces / Mathf.Max(1, rules.FinaleTotal)); if (paused) dt = 0;
            var p = rules.FinaleNext; if (Phase == Phase.Finale && p != null && Card == null)
            {
                float want = input.HasTarget ? Mathf.Clamp(input.TargetX, -8, 14) : finaleX + input.Drive * 8 * dt * 12; if (input.Idle && Settings.HoldToSwing) want = p.X; finaleV += ((want - finaleX) * 14 - finaleV * 5.5f) * dt; finaleX = Mathf.Clamp(finaleX + finaleV * dt, -8, 14); bool over = Mathf.Abs(finaleX - p.X) < .75f && Mathf.Abs(finaleV) < 5; finaleHold = Mathf.MoveTowards(finaleHold, over ? 1 : 0, dt * (over ? .75f : 1.4f));
                if (finaleHold >= 1) { finale.Placed(p); rules.FinalePlaced(); rig.Hit(.12f); finaleHold = 0; if (!string.IsNullOrEmpty(p.Line)) Toast?.Invoke(p.Line); SimEvent?.Invoke(new SimEvent { Kind = Ev.Thud, X = p.X, Y = p.Y, Mag = 4, Prop = -1, Mat = Mat.Brick }); SaveNow(); if (rules.FinaleNext == null) { rules.S.Finished = true; SaveNow(); Tell("credits"); SetPhase(Phase.Credits); } }
            }
            finale.Tick(dt, rig.Cam, p, finaleX, finaleV, finaleHold); rig.Aim(finale.Eye(rig.Cam.aspect), finale.Look, 1.2f, dt); fx.Tick(dt, rig.Cam);
        }
        public void FinishCredits() { rules.StartOvertime(); LastTally = null; LoadSite(); SetPhase(Phase.Title); SaveNow(); }
        /// <summary>For the autopilot: everything at once, without a hand on the lever.</summary>
        /// <summary>The autopilot's hand on the lever, asked once for every step of the simulation.</summary>
        internal System.Func<Site, CraneInput> Hand;
        public void PilotInput(in CraneInput i) { controls.Fake = true; controls.FakeInput = i; } public void PilotDone() { controls.Fake = false; Hand = null; }
    }

    public static class Money
    {
        static readonly string[] big = { "", "k", "m", "bn", "tn", "qd", "qn" };
        public static string Text(double v) { if (double.IsNaN(v) || double.IsInfinity(v)) return "£0"; if (v < 1000) return "£" + Math.Floor(v).ToString("0", System.Globalization.CultureInfo.InvariantCulture); int i = 0; while (v >= 1000 && i < big.Length - 1) { v /= 1000; i++; } return "£" + v.ToString(v < 10 ? "0.00" : v < 100 ? "0.0" : "0", System.Globalization.CultureInfo.InvariantCulture) + big[i]; }
    }
}
