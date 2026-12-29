using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Kit
{
    public enum Hands { Mouse, Touch, Pad, Keys }

    /// <summary>
    /// The one place that reads input. The verb of every game is a point and a press, so mouse, finger and gamepad all become that: Pos, Down, Held, Up, Vel.
    /// Read it in Update. Positions are screen pixels from the bottom left, like Camera.ScreenPointToRay wants.
    /// </summary>
    public static class Play
    {
        /// <summary>What was used last. Prompts follow it.</summary>
        public static Hands With { get; private set; } = Hands.Mouse; public static event Action<Hands> WithChanged;
        public static Vector2 Pos { get; private set; } public static bool Down { get; private set; } public static bool Held { get; private set; } public static bool Up { get; private set; }
        /// <summary>The press ended because a second finger landed or focus was lost: let go gently, do not fire. Up is true as well.</summary>
        public static bool Cancelled { get; private set; }
        public static Vector2 From { get; private set; } /// <summary>Pixels moved this frame.</summary>
        public static Vector2 Delta { get; private set; } /// <summary>Smoothed pixels per second. At the moment of Up it is the throw.</summary>
        public static Vector2 Vel { get; private set; } /// <summary>The throw in screen heights per second, the same on every screen.</summary>
        public static Vector2 Throw => Vel / Mathf.Max(1, Screen.height); /// <summary>Drag since the press, in screen heights.</summary>
        public static Vector2 Drag => Held || Up ? (Pos - From) / Mathf.Max(1, Screen.height) : default;
        public static float HeldFor { get; private set; } /// <summary>True once the finger has really moved. Before that it is a tap or a hold.</summary>
        public static bool Moved { get; private set; } /// <summary>Let go quickly without moving.</summary>
        public static bool Tap { get; private set; } /// <summary>True for one frame when a still press has lasted 0.45 s.</summary>
        public static bool Long { get; private set; }
        /// <summary>WASD, arrows, left stick. Length at most 1.</summary>
        public static Vector2 Move { get; private set; } /// <summary>Right stick.</summary>
        public static Vector2 Look { get; private set; }
        /// <summary>Zoom this frame: 1 is none, 1.1 is ten percent closer. Pinch, wheel, or the shoulder triggers.</summary>
        public static float Zoom { get; private set; } = 1; public static Vector2 ZoomAt { get; private set; } /// <summary>Two-finger drag in pixels.</summary>
        public static Vector2 Pan { get; private set; }
        public static bool Pause { get; private set; } public static bool Back { get; private set; } public static bool Act2 { get; private set; } public static bool Act3 { get; private set; }
        /// <summary>True lets the left stick move a pointer (aiming, picking). False leaves the stick to Move, and A presses at the middle of the screen or at Aim.</summary>
        public static bool PadPointer = true; public static float PadSpeed = 1.1f; /// <summary>Where a pad press lands when PadPointer is false.</summary>
        public static Func<Vector2> Aim;
        /// <summary>Return true when the pointer is on UI and the world must not feel it. UiRoot fills this in.</summary>
        public static Func<Vector2, bool> OnUi; /// <summary>Set while a menu is open: the world sees no input at all.</summary>
        public static bool Off;
        static Vector2 fake; static bool faking, fakeHeld; static Vector2 fakeMove;
        /// <summary>For the autopilot: act as a player would. Call it every frame; Release gives control back.</summary>
        public static void Drive(Vector2 pos, bool held, Vector2 move = default) { Start(); faking = true; fake = pos; fakeHeld = held; fakeMove = move; } public static void Release() => faking = false;
        static bool on, spoiled; static Vector2 pad, last; static float rumbleEnd, gap; static bool two;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Start() { if (on && started == Host.I) return; on = true; started = Host.I; WithChanged = null; OnUi = null; Aim = null; Off = faking = Held = false; pad = new Vector2(Screen.width, Screen.height) / 2; Host.Tick += Frame; Host.Shown += s => { if (!s) lost = true; }; } static Host started; static bool lost;
        /// <summary>A pointer picture is wanted: a pad is in use and PadPointer is on.</summary>
        public static bool ShowPointer => With == Hands.Pad && PadPointer;
        static void Use(Hands h) { if (With == h) return; With = h; Cursor.visible = h != Hands.Pad; if (h == Hands.Pad) pad = last; WithChanged?.Invoke(h); }
        static float Dead(float v) => Mathf.Sign(v) * Mathf.InverseLerp(.18f, .95f, Mathf.Abs(v));

        static void Frame()
        {
            float dt = Mathf.Max(1e-4f, Time.unscaledDeltaTime); var mouse = Mouse.current; var touch = Touchscreen.current; var kb = Keyboard.current; var gp = Gamepad.current; bool held = false, down = false, tooMany = false; Vector2 pos = last, move = default; Zoom = 1; Pan = Look = default; Pause = Back = Act2 = Act3 = false;
            if (rumbleEnd > 0 && Time.unscaledTime > rumbleEnd) { rumbleEnd = 0; gp?.SetMotorSpeeds(0, 0); }
            if (faking) { pos = fake; held = fakeHeld; move = fakeMove; }
            else
            {
                int fingers = 0; TouchControl a = null, b = null; if (touch != null) foreach (var t in touch.touches) if (t.press.isPressed || t.press.wasPressedThisFrame) { fingers++; if (a == null) a = t; else b ??= t; }
                if (fingers > 0) { Use(Hands.Touch); if (fingers == 1) { pos = a.position.ReadValue(); held = true; down = a.press.wasPressedThisFrame; } else { tooMany = true; Vector2 p = a.position.ReadValue(), q = b.position.ReadValue(); float g = Mathf.Max(20, (p - q).magnitude); Vector2 mid = (p + q) / 2; if (two) { Zoom = Mathf.Clamp(g / gap, .7f, 1.4f); Pan = mid - ZoomAt; } gap = g; ZoomAt = mid; } }
                else if (mouse != null && With != Hands.Touch || mouse != null && mouse.leftButton.wasPressedThisFrame)
                {
                    if (mouse.delta.ReadValue().sqrMagnitude > 4 || mouse.leftButton.wasPressedThisFrame) Use(Hands.Mouse); if (With is Hands.Mouse or Hands.Keys) { pos = mouse.position.ReadValue(); held = mouse.leftButton.isPressed; down = mouse.leftButton.wasPressedThisFrame; ZoomAt = pos; float w = mouse.scroll.ReadValue().y; if (w != 0) Zoom = Mathf.Pow(1.12f, Mathf.Clamp(w, -3, 3)); Act2 = mouse.rightButton.wasPressedThisFrame; if (mouse.middleButton.isPressed) Pan = mouse.delta.ReadValue(); }
                }
                two = fingers > 1;
                if (gp != null)
                {
                    var l = gp.leftStick.ReadValue(); l = new Vector2(Dead(l.x), Dead(l.y)); var r = gp.rightStick.ReadValue(); r = new Vector2(Dead(r.x), Dead(r.y)); if (l != default || r != default || gp.buttonSouth.isPressed || gp.dpad.IsPressed() || gp.startButton.isPressed || gp.buttonEast.isPressed || gp.rightTrigger.isPressed) Use(Hands.Pad);
                    if (With == Hands.Pad) { if (PadPointer) { pad += l * l.magnitude * (PadSpeed * Screen.height * dt); pad = new Vector2(Mathf.Clamp(pad.x, 0, Screen.width - 1), Mathf.Clamp(pad.y, 0, Screen.height - 1)); pos = pad; } else { move = l; pos = Aim?.Invoke() ?? new Vector2(Screen.width, Screen.height) / 2; } ZoomAt = pos; Look = r; held |= gp.buttonSouth.isPressed || gp.rightTrigger.isPressed; down |= gp.buttonSouth.wasPressedThisFrame || gp.rightTrigger.wasPressedThisFrame; Zoom = Mathf.Pow(2, ((gp.rightShoulder.isPressed ? 1 : 0) - (gp.leftShoulder.isPressed ? 1 : 0)) * dt); }
                    Pause |= gp.startButton.wasPressedThisFrame; Back |= gp.buttonEast.wasPressedThisFrame; Act2 |= gp.buttonWest.wasPressedThisFrame; Act3 |= gp.buttonNorth.wasPressedThisFrame;
                }
                if (kb != null)
                {
                    var k = new Vector2((kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0), (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0)); if (k != default) { Use(Hands.Keys); move = k; } if (kb.spaceKey.isPressed || kb.spaceKey.wasPressedThisFrame) { if (With != Hands.Mouse) Use(Hands.Keys); held = true; down |= kb.spaceKey.wasPressedThisFrame; }
                    if (kb.equalsKey.isPressed) Zoom = Mathf.Pow(2, dt); if (kb.minusKey.isPressed) Zoom = Mathf.Pow(.5f, dt); Pause |= kb.pKey.wasPressedThisFrame; Back |= kb.escapeKey.wasPressedThisFrame; Act2 |= kb.eKey.wasPressedThisFrame; Act3 |= kb.qKey.wasPressedThisFrame;
                }
            }
            if (Off) { move = Look = Pan = default; Zoom = 1; Act2 = Act3 = false; }
            // A press belongs to whatever was under it when it began.
            bool was = Held, stop = tooMany || lost || Off; if (!held) spoiled = false; if (stop && held) spoiled = true; if (held && !was && !spoiled && !faking && With != Hands.Pad | PadPointer && OnUi != null && OnUi(pos)) spoiled = true; bool now = held && !spoiled;
            Down = now && !was; Up = was && !now; Cancelled = Up && (stop || held); lost = false; Held = now; Tap = Long = false; Move = Vector2.ClampMagnitude(move, 1);
            Delta = Down ? default : pos - last; if (Down) { From = pos; HeldFor = 0; Moved = false; Vel = default; }
            // Fingers and mice report in bursts, so the throw is an average of about 60 ms, and it dies when the hand stops before letting go.
            if (!Up || pos != last) Vel = Vector2.Lerp(Vel, Delta / dt, 1 - Mathf.Exp(-dt / .03f)); if (now) { float was_ = HeldFor; HeldFor += dt; if ((pos - From).magnitude > Mathf.Max(6, Screen.height * .012f)) Moved = true; Long = !Moved && was_ < .45f && HeldFor >= .45f; } if (Up && !Cancelled && !Moved && HeldFor < .35f) Tap = true; last = Pos = pos;
        }
        internal static void Rumble(float s, float t) { if (With != Hands.Pad || Gamepad.current == null) return; Gamepad.current.SetMotorSpeeds(s * .6f, s); rumbleEnd = Time.unscaledTime + Mathf.Max(t, .05f); }
        /// <summary>The name of the main action for the hands in use, for prompts: "Click", "Tap", "A", "Space".</summary>
        public static string Press => With switch { Hands.Touch => "Tap", Hands.Pad => "A", Hands.Keys => "Space", _ => "Click" };
        /// <summary>Picks the words for the hands in use.</summary>
        public static string Say(string mouse, string touch, string pad, string keys = null) => With switch { Hands.Touch => touch, Hands.Pad => pad, Hands.Keys => keys ?? mouse, _ => mouse };
        /// <summary>The point on a flat ground under the pointer.</summary>
        public static bool Ground(Camera c, float y, out Vector3 at) { var r = c.ScreenPointToRay(Pos); at = default; if (Mathf.Abs(r.direction.y) < 1e-5f) return false; float t = (y - r.origin.y) / r.direction.y; if (t <= 0) return false; at = r.GetPoint(t); return true; }
    }
}
