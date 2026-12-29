// Every screen of the game, built in code on one UI Toolkit panel. This file: the panel, scaling, input focus, phases, small animations.
// Public hooks for the game: PointerOverUi, Blocking, GooseArmed, StationScreen, WorldToView, UiSound.
using System;
using System.Collections.Generic;
using DBF.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace DBF.Game
{
    [DefaultExecutionOrder(-50)]
    public sealed partial class Screens : MonoBehaviour
    {
        // ---- what the game may use
        /// True while something is on screen that the crane must not react to (menu, papers, dusk card, yard bench).
        public bool Blocking => menuOpen || (modal != null && !modalSoft) || confirm != null;
        /// The goose button was pressed: the next tap on the site is where she goes. The game clears it.
        public bool GooseArmed { get => gooseArmed; set { gooseArmed = value; } }
        /// Where a yard station is on screen (0..1, origin top left). Without it the six labels hang in a row.
        public Func<Station, Vector2?> StationScreen;
        /// World metres to screen 0..1, origin top left. Default: the main camera at depth 0.
        public Func<Vector2, Vector2> WorldToView;
        /// "down", "click", "no", "stamp", "tick", "paper", "coin" for the sound people.
        public event Action<string> UiSound;
        public PanelSettings Panel => settings;
        public VisualElement Root => root;
        public string Version = "";
        /// Is this screen point (pixels, origin bottom left, as Input System gives it) on a button or a paper?
        public bool PointerOverUi(Vector2 screen)
        {
            if (doc == null || root?.panel == null) return false; var p = new Vector2(screen.x / Mathf.Max(1, ScreenW) * W, (1 - screen.y / Mathf.Max(1, ScreenH)) * H); var e = root.panel.Pick(p); return e != null && e != root && e.name != "pass" && e.pickingMode == PickingMode.Position;
        }

        public bool Over(Vector2 screen) => PointerOverUi(screen);
        public bool WantsInput => Blocking;
        /// Everything off the screen, for clean pictures.
        public bool Visible { get => root == null || root.style.display != DisplayStyle.None; set { if (root != null) root.style.display = value ? DisplayStyle.Flex : DisplayStyle.None; hidden = !value; } }
        bool hidden;
        /// For the autopilot: "settings", "pause", "lab", "controls", "sound", "picture", "comfort", "save", "shelf", "credits"; "" closes.
        public void Open(string name)
        {
            switch (name ?? "")
            {
                case "": CloseConfirm(); if (menuOpen) CloseMenu(); if (shelfOpen) ToYard(); if (rollPreview) { rollPreview = false; BuildPhase(); } break;
                case "settings": OpenMenu("sound"); break; case "pause": OpenMenu(); break;
                case "shelf": shelfOpen = true; BuildPhase(); break; case "credits": rollPreview = true; hudL.Clear(); screenL.Clear(); hud = null; BuildCredits(); break;
                default: OpenMenu(name); break;
            }
        }
        bool rollPreview;

        // ---- state
        IGame game; IRules R => game.Rules; Settings Set => game.Settings;
        UIDocument doc; PanelSettings settings; VisualElement root, safe, worldL, hudL, screenL, modalL, menuL, topL;
        VisualElement modal, confirm; bool modalSoft, menuOpen, gooseArmed, built; float W = 1280, H = 720, scale = 1; int builtW, builtH; float builtText; Rect builtSafe; bool builtLeft; float resizeWait;
        bool Tall => W < H; bool Narrow => W < 620; bool Short => H < 480;
        float time; Btn first; bool navUsed;
        public int LabW, LabH; public float LabScale;                 // the editor lab sets these to draw at a chosen size
        int ScreenW => LabW > 0 ? LabW : Screen.width; int ScreenH => LabH > 0 ? LabH : Screen.height;

        public void Init(IGame g)
        {
            game = g; Kit.Load(); Version = Application.version;
            settings = Resources.Load<PanelSettings>("DBFUI/Panel"); settings = settings ? UnityEngine.Object.Instantiate(settings) : ScriptableObject.CreateInstance<PanelSettings>();
            settings.scaleMode = PanelScaleMode.ConstantPixelSize; settings.sortingOrder = 10;
            doc = gameObject.GetComponent<UIDocument>(); if (!doc) doc = gameObject.AddComponent<UIDocument>(); doc.panelSettings = settings;
            Btn.Sound = s => UiSound?.Invoke(s);
            g.PhaseChanged += OnPhase; g.Earned += OnEarned; g.CardShown += OnCard; g.Toast += Toast; g.Bought += OnBought; g.SimEvent += OnSim; g.FallEnded += OnFall;
            Rebuild();
        }
        void OnDestroy()
        {
            if (game == null) return; game.PhaseChanged -= OnPhase; game.Earned -= OnEarned; game.CardShown -= OnCard; game.Toast -= Toast; game.Bought -= OnBought; game.SimEvent -= OnSim; game.FallEnded -= OnFall;
        }

        // ---- size
        void Measure()
        {
            float w = ScreenW, h = ScreenH, s = Mathf.Min(w, h), dpi = Screen.dpi;
#if UNITY_ANDROID || UNITY_IOS
            float css = dpi > 0 ? dpi / 160f : s / 380f;
#else
            float css = dpi > 0 ? dpi / 96f : 1f;
#endif
            float big = Mathf.Min(h / 860f, w / 1100f);
#if UNITY_STANDALONE || UNITY_EDITOR
            css = Mathf.Min(css, big * 1.2f);   // a small window on a very fine screen: the layout comes first
#endif
            scale = Mathf.Min(Mathf.Max(css, big), s / 340f); if (LabScale > 0) scale = LabScale; scale = Mathf.Max(.5f, scale);
            settings.scale = scale; W = w / scale; H = h / scale;
        }
        Rect Safe() { if (LabW > 0) return new Rect(0, 0, 0, 0); var a = Screen.safeArea; float w = Screen.width, h = Screen.height; return Rect.MinMaxRect(a.xMin / scale, (h - a.yMax) / scale, (w - a.xMax) / scale, a.yMin / scale); }

        public void Rebuild()
        {
            Measure(); builtW = ScreenW; builtH = ScreenH; builtText = Set.TextSize; builtLeft = Set.LeftHanded; builtSafe = Safe(); Kit.TextScale = Mathf.Clamp(Set.TextSize, .8f, 1.6f); anims.Clear(); pops.Clear();
            root = doc.rootVisualElement; root.Clear(); root.pickingMode = PickingMode.Ignore; root.Font(Kit.Body); root.style.color = Ink.Black; root.style.flexGrow = 1; root.Fill();
            worldL = Kit.Box(root).Fill(); safe = Kit.Box(root).Abs(builtSafe.xMin, builtSafe.yMin, builtSafe.width < 0 ? 0 : builtSafe.xMax, builtSafe.yMax);
            hudL = Kit.Box(safe).Fill(); screenL = Kit.Box(safe).Fill(); modalL = Kit.Box(root).Fill(); menuL = Kit.Box(root).Fill(); topL = Kit.Box(safe).Fill();
            modal = null; confirm = null; built = true; BuildPhase(); if (menuOpen) BuildMenu(); else if (game.Card != null) OnCard(game.Card); else if (awayText != null) ShowAway(); if (hidden) root.style.display = DisplayStyle.None;
        }
        // usable size inside the safe area
        float UW => W - builtSafe.xMin - Mathf.Max(0, builtSafe.xMax); float UH => H - builtSafe.yMin - builtSafe.yMax;

        void OnPhase(Phase p) { station = game.AtStation; shelfOpen = false; gooseArmed = false; if (built) { CheckAway(p); BuildPhase(); } }
        void BuildPhase()
        {
            hudL.Clear(); screenL.Clear(); worldL.Clear(); pops.Clear(); hud = null; first = null; tick = null; station = game.AtStation; timber = null; keepMark = null;
            switch (game.Phase)
            {
                case Phase.Title: BuildTitle(); break;
                case Phase.Shift: BuildHud(); break;
                case Phase.Dusk: BuildDusk(); break;
                case Phase.Yard: BuildYard(); break;
                case Phase.Move: BuildMove(); break;
                case Phase.Finale: BuildHud(); BuildFinale(); break;
                case Phase.Credits: BuildCredits(); break;
            }
        }

        // ---- every frame
        Action<float> tick;
        void Update() { if (game != null && built) Tick(Time.unscaledDeltaTime); }
        public void Tick(float dt)
        {
            dt = Mathf.Min(dt, .1f); time += dt;
            if (builtW != ScreenW || builtH != ScreenH || builtText != Set.TextSize || builtLeft != Set.LeftHanded || builtSafe != Safe()) { resizeWait += dt; if (resizeWait > .12f) { resizeWait = 0; Rebuild(); } } else resizeWait = 0;
            if (LabW == 0) Keys();
            if (station != game.AtStation && game.Phase == Phase.Yard) BuildPhase();
            if (game.Card == null && modal != null && modal.name == "story") CloseModal();
            for (int i = 0; i < anims.Count; i++) { var a = anims[i]; if (a.wait > 0) { a.wait -= dt; continue; } a.t += dt; float k = a.dur <= 0 ? 1 : Mathf.Clamp01(a.t / a.dur); a.f(k); if (k >= 1) { anims.RemoveAt(i--); a.done?.Invoke(); if (i >= anims.Count) break; } }
            tick?.Invoke(dt); TickHud(dt); TickPops(dt);
        }
        sealed class Anim { public float t, dur, wait; public Action<float> f; public Action done; }
        readonly List<Anim> anims = new List<Anim>();
        void Play(float dur, Action<float> f, Action done = null, float wait = 0) { if (wait > 0 || dur > 0) f(0); anims.Add(new Anim { dur = dur, f = f, done = done, wait = wait }); }
        bool Calm => Set.ReducedMotion;
        void SlideIn(VisualElement e, float dx, float dy, float rot = 0, float wait = 0) { if (Calm) { Play(.18f, k => e.Op(k), null, wait); return; } Play(.42f, k => { float q = Kit.EaseOut(k); e.Off(dx * (1 - q), dy * (1 - q)).Rot(rot * (1 + (1 - q) * 3)).Op(Mathf.Clamp01(k * 4)); }, null, wait); }

        // ---- keyboard and pad
        void Keys()
        {
            var k = Keyboard.current; var g = Gamepad.current; var m = Mouse.current; bool nav = false, any = false, esc = false, back = false, start = false; int step = 0;
            if (k != null) { nav |= k.tabKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame; any |= k.anyKey.wasPressedThisFrame; esc = k.escapeKey.wasPressedThisFrame; if (k.qKey.wasPressedThisFrame) step = -1; if (k.eKey.wasPressedThisFrame) step = 1; if (k.gKey.wasPressedThisFrame) Barbara(); }
            if (g != null) { var s = g.leftStick.ReadValue(); nav |= g.dpad.up.wasPressedThisFrame || g.dpad.down.wasPressedThisFrame || g.dpad.left.wasPressedThisFrame || g.dpad.right.wasPressedThisFrame || s.sqrMagnitude > .3f || g.buttonSouth.wasPressedThisFrame; any |= g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame; start = g.startButton.wasPressedThisFrame; back = g.buttonEast.wasPressedThisFrame; if (g.leftShoulder.wasPressedThisFrame) step = -1; if (g.rightShoulder.wasPressedThisFrame) { step = 1; Barbara(); } }
            if (m != null && (m.leftButton.wasPressedThisFrame || m.delta.ReadValue().sqrMagnitude > 9) || Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) { if (Btn.ShowFocus) { Btn.ShowFocus = false; Focused()?.MarkDirtyRepaint(); } }
            if (game.Phase == Phase.Title && !menuOpen && confirm == null && modal == null && Focused() == null && (g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame) || k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))) { StartPlay(); return; }
            bool swinging = (game.Phase == Phase.Shift || game.Phase == Phase.Finale) && !Blocking && modal == null;
            if (nav && !swinging) { if (!Btn.ShowFocus) { Btn.ShowFocus = true; Focused()?.MarkDirtyRepaint(); } if (Focused() == null) FocusFirst(); }
            if (esc || start || back) { if (Back(esc || start)) return; }
            if (game.Phase == Phase.Yard && !Blocking && step != 0) StepStation(step);
            if (game.Phase == Phase.Title && any && !esc && !menuOpen && confirm == null && !nav && !start) { if (k != null && (k.leftArrowKey.isPressed || k.rightArrowKey.isPressed || k.tabKey.isPressed || k.enterKey.isPressed)) return; StartPlay(); }
        }
        /// The goose goes where the crane is pointing (keyboard and pad have no second pointer).
        void Barbara() { if (game.Phase == Phase.Shift && !Blocking && game.Site?.Crane != null && game.Site.Crane.Goose) (game as Game)?.SendGoose(); }
        VisualElement Focused() => root?.focusController?.focusedElement as VisualElement;
        void FocusFirst() { var f = (VisualElement)null; var scope = confirm ?? (menuOpen ? menuL : modal ?? screenL); if (scope == screenL && first != null && first.panel != null) f = first; else scope.Query<VisualElement>().ForEach(e => { if (f == null && e.focusable && e.canGrabFocus && (e is Btn || e is Rule)) f = e; }); f?.Focus(); }
        void AfterOpen() { if (Btn.ShowFocus && LabW == 0) root.schedule.Execute(() => { Focused()?.Blur(); FocusFirst(); }).StartingIn(30); }
        /// Esc, Start or B: the topmost thing goes away; with nothing open, Esc and Start open the menu.
        bool Back(bool menuKey)
        {
            if (confirm != null) { CloseConfirm(); return true; }
            if (menuOpen) { if (page != "") { page = ""; BuildMenu(); } else CloseMenu(); return true; }
            if (modal != null && !modalSoft && modalClose != null) { modalClose(); return true; }
            if (game.Phase == Phase.Yard && !menuKey && (station != null || shelfOpen)) { ToYard(); return true; }
            if (menuKey) { OpenMenu(); return true; }
            return false;
        }

        // ---- layers that take over
        void Live(VisualElement layer, bool on) { layer.Query<VisualElement>().ForEach(e => { if (e is Btn || e is Rule) e.focusable = on; }); }
        Action modalClose;
        VisualElement OpenModal(string name, bool soft, Action close)
        {
            modalL.Clear(); modalSoft = soft; modalClose = close; modal = Kit.Box(modalL, !soft).Fill(); modal.name = name; if (!soft) { modal.Bg(Ink.Black.A(.0f)); var m = modal; Play(.2f, k => m.Bg(new Color(.06f, .05f, .05f, .5f * k))); Live(screenL, false); Live(hudL, false); }
            modal.Pad(builtSafe.yMin + 10, builtSafe.xMax + 10, builtSafe.yMax + 10, builtSafe.xMin + 10); UiSound?.Invoke("paper"); AfterOpen(); return modal;
        }
        void CloseModal() { if (modal == null) return; modalL.Clear(); modal = null; modalClose = null; Live(screenL, true); Live(hudL, true); AfterOpen(); if (game.Card != null && game.Card.Id != lastCard) OnCard(game.Card); else if (awayText != null) ShowAway(); }

        void Confirm(string text, string yes, Action act)
        {
            CloseConfirm(); confirm = Kit.Box(root, true).Fill().Bg(new Color(.06f, .05f, .05f, .6f)).Col(Align.Center, Justify.Center); Live(menuL, false); Live(screenL, false);
            var p = new Paper(Sheet.Card, Ink.Buff, 3).Pad(22, 22, 18, 22).In(confirm); p.W(Mathf.Min(W - 32, 420)); Kit.Text(text, Kit.Bold, 19, Ink.Black, TextAnchor.UpperCenter, true).In(p); var row = Kit.Box(p).Row(Align.Center, Justify.Center, true).Mar(18);
            var no = new Btn(Btn.Look.Paper, Ink.Paper, "Leave it", 18).Mar(4, 6, 4, 6).In(row); no.Click = CloseConfirm; var y = new Btn(Btn.Look.Enamel, Ink.Red, yes, 20).Mar(4, 6, 4, 6).In(row); y.Click = () => { CloseConfirm(); act(); }; SlideIn(p, 0, 30, -1); AfterOpen();
        }
        void CloseConfirm() { confirm?.RemoveFromHierarchy(); confirm = null; if (menuL != null) { Live(menuL, true); Live(screenL, true); } AfterOpen(); }

        // ---- the pencilled notices
        readonly Queue<string> toasts = new Queue<string>(); bool toasting;
        public void Toast(string s) { if (string.IsNullOrEmpty(s) || toasts.Count > 4) return; toasts.Enqueue(s); if (!toasting && built) NextToast(); }
        void NextToast()
        {
            if (toasts.Count == 0) { toasting = false; return; } toasting = true; var s = toasts.Dequeue(); var hold = Kit.Box(topL).Abs(0, null, 0, Short ? 14 : game.Phase == Phase.Shift && Tall ? 170 : 34).Row(Align.Center, Justify.Center);
            var p = new Paper(Sheet.Tag, Ink.Buff, s.Length) { Lift = 6 }.NoPick().Pad(9, 16, 9, 32).In(hold); p.style.maxWidth = Mathf.Min(W - 24, 460); Kit.Text(s, Kit.Bold, 17, Ink.Black, TextAnchor.MiddleLeft, true).In(p);
            SlideIn(p, 0, 26, -.8f); Play(.25f, k => p.Op(1 - k), () => { hold.RemoveFromHierarchy(); NextToast(); }, 2.2f + s.Length * .035f);
        }
        void OnBought(UpgradeDef u) { UiSound?.Invoke("coin"); if (game.Phase == Phase.Yard) BuildPhase(); }
    }
}
