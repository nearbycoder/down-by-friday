using DBF.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace DBF.Game
{
    /// <summary>Mouse, touch, keys and pad become one CraneInput. Moving is enough: nothing has to be clicked fast, and holding always works.</summary>
    public sealed class Controls
    {
        public bool Touch, Pad, Any; public Vector2 World; public float IdleFor; public bool Tapped; public Vector2 TapWorld;
        /// <summary>True when the point is over a button or a panel.</summary>
        public System.Func<Vector2, bool> OverUi = _ => false;
        Vector2 last; bool steer; float padX, padY; int finger = -1; bool wasDown; Vector2 downAt; float downFor; bool downUi;
        // tests and the autopilot write here
        public bool Fake; public CraneInput FakeInput;

        static Vector2 ToWorld(Camera c, Vector2 p) { var r = c.ScreenPointToRay(p); float t = Mathf.Abs(r.direction.z) < 1e-4f ? 0 : -r.origin.z / r.direction.z; var q = r.GetPoint(t); return new Vector2(q.x, q.y); }

        public CraneInput Read(Camera cam, IGame g, float dt)
        {
            var o = new CraneInput(); Tapped = false; if (Fake) { IdleFor = 0; return FakeInput; }
            bool act = false; var kb = Keyboard.current; var ms = Mouse.current; var ts = Touchscreen.current; var gp = Gamepad.current; bool moved = false;

            // ---- keys
            float kx = 0, ky = 0; if (kb != null) { if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kx--; if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kx++; if (kb.wKey.isPressed || kb.upArrowKey.isPressed) ky++; if (kb.sKey.isPressed || kb.downArrowKey.isPressed) ky--; if (kb.spaceKey.isPressed) act = true; if (kb.eKey.wasPressedThisFrame) g.Thump(); if (kb.fKey.wasPressedThisFrame) g.LightFuse(); if (kb.qKey.wasPressedThisFrame) g.ArmDynamite(!g.DynamiteArmed); }
            // ---- pad
            if (gp != null)
            {
                var l = gp.leftStick.ReadValue() + gp.dpad.ReadValue(); var r = gp.rightStick.ReadValue(); if (Mathf.Abs(l.x) > .15f) { kx = l.x; Pad = true; Touch = false; } float y = Mathf.Abs(r.y) > .2f ? r.y : l.y; if (Mathf.Abs(y) > .3f) { ky = y; Pad = true; }
                if (gp.buttonSouth.isPressed || gp.rightTrigger.ReadValue() > .4f) { act = true; Pad = true; } if (gp.buttonWest.wasPressedThisFrame) { g.Thump(); Pad = true; } if (gp.buttonNorth.wasPressedThisFrame) { if (g.Site != null && g.Site.Sticks.Count > 0) g.LightFuse(); else g.ArmDynamite(true); Pad = true; }
            }
            if (kx != 0 || ky != 0) { steer = false; o.Drive = Mathf.Clamp(kx, -1, 1); o.Hoist = Mathf.Clamp(ky, -1, 1); moved = true; }

            // ---- fingers: the first one that lands off the buttons steers, any other one is "let go"
            bool down = false; Vector2 at = last; int fingers = 0;
            if (ts != null)
            {
                bool mine = false;
                foreach (TouchControl t in ts.touches)
                {
                    if (!t.press.isPressed) continue; int id = t.touchId.ReadValue(); var p = t.position.ReadValue(); Touch = true; Pad = false;
                    if (finger < 0 && t.press.wasPressedThisFrame && !OverUi(p)) finger = id; if (id == finger) { at = p; down = mine = true; steer = true; moved = true; } else if (!OverUi(p)) fingers++;
                }
                if (!mine) { if (finger >= 0) steer = false; finger = -1; } if (fingers > 0 && down) act = true;
            }
            // ---- mouse: the crane goes where the pointer is
            if (ms != null && !down && !(Touch && ts != null && ts.primaryTouch.press.isPressed))
            {
                var p = ms.position.ReadValue(); if ((p - last).sqrMagnitude > 1f && p.x >= 0 && p.y >= 0 && p.x <= Screen.width && p.y <= Screen.height) { if (!Touch || ms.delta.ReadValue().sqrMagnitude > 0) { steer = !OverUi(p) || steer; moved = true; Pad = false; if (ms.delta.ReadValue().sqrMagnitude > 4) Touch = false; } } at = p; down = ms.leftButton.isPressed; if (ms.rightButton.isPressed) act = true;
            }
            if (down && !wasDown) { downAt = at; downFor = 0; downUi = OverUi(at); } if (down) downFor += dt; if (!down && wasDown && !downUi && downFor < .35f && (at - downAt).magnitude < Screen.height * .03f) { Tapped = true; TapWorld = ToWorld(cam, downAt); }
            if (down && !Touch && !downUi && !g.DynamiteArmed) act = true; wasDown = down; last = at;
            if (steer) { World = ToWorld(cam, at); o.HasTarget = true; o.TargetX = World.x; o.TargetY = World.y; }
            if (g.ActionHeld) act = true; o.Action = act; Any = moved || down || act; IdleFor = Any ? 0 : IdleFor + dt; o.Idle = IdleFor > 3.5f || (Touch && !down && o.Drive == 0 && IdleFor > 2); return o;
        }
    }
}
