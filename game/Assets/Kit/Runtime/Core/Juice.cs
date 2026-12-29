using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kit
{
    /// <summary>Screen shake, hit-stop and slow motion. Everything is clamped and follows the settings, so a hundred hits at once look like one good hit.</summary>
    public static class Juice
    {
        static float trauma, seed = 7.3f; static readonly Dictionary<object, float> stops = new(); static float slowTo = 1, slowLeft, slowBack; static Vector3 kick, kickV;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Start() { trauma = 0; stops.Clear(); slowTo = 1; slowLeft = 0; kick = kickV = default; Host.Wake(); Host.Tick += Frame; }
        /// <summary>0.1 a tap, 0.3 a good hit, 0.6 something fell down, 1 the end of the world. It adds up but never passes `most`.</summary>
        public static void Shake(float amount, float most = .7f) { if (trauma < most) trauma = Mathf.Min(most, trauma + Mathf.Max(0, amount)); }
        /// <summary>A push of the camera in one direction that springs back. Metres.</summary>
        public static void Kick(Vector3 dir) => kickV += Vector3.ClampMagnitude(dir, 2) * 18;
        public static float Trauma => trauma;
        /// <summary>Add this to the camera after you have placed it. `reach` is the most it moves, `turn` the most it rolls in degrees.</summary>
        public static void ApplyTo(Transform cam, float reach = .5f, float turn = 2)
        {
            float s = trauma * trauma * Settings.Now.Shake * Settings.Motion, t = Time.unscaledTime * 17; float N(float k) => Mathf.PerlinNoise(seed + k, t) * 2 - 1; cam.position += cam.rotation * (new Vector3(N(0), N(11), 0) * (reach * s)) + kick * (Settings.Now.Shake * Settings.Motion); cam.rotation *= Quaternion.Euler(N(23) * turn * s * .5f, N(37) * turn * s * .5f, N(51) * turn * s);
        }
        /// <summary>Freezes one thing for a moment, not the world. Multiply that thing's own dt by Pace(it).</summary>
        public static void Stop(object who, float seconds) { if (who == null) return; float u = Time.unscaledTime + Mathf.Min(seconds, .25f); if (!stops.TryGetValue(who, out float w) || u > w) stops[who] = u; }
        public static float Pace(object who) => stops.Count > 0 && stops.TryGetValue(who, out float u) && Time.unscaledTime < u ? 0 : 1;
        /// <summary>The whole world slows down, then eases back. For rare, large moments. Rules should not run on Time.timeScale.</summary>
        public static void Slow(float scale = .2f, float seconds = .35f) { slowTo = Mathf.Clamp(scale, .02f, 1); slowLeft = seconds; slowBack = 0; }
        static readonly List<object> gone = new();
        static void Frame()
        {
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime); trauma = Mathf.Max(0, trauma - dt * 1.1f); kickV += (-260 * kick - 24 * kickV) * dt; kick += kickV * dt; if (stops.Count > 0) { gone.Clear(); foreach (var p in stops) if (Time.unscaledTime >= p.Value) gone.Add(p.Key); foreach (var g in gone) stops.Remove(g); }
            if (slowLeft > 0) { slowLeft -= dt; Time.timeScale = slowTo; } else if (slowTo < 1) { slowBack += dt / .25f; Time.timeScale = Mathf.Lerp(slowTo, 1, slowBack * slowBack * (3 - 2 * slowBack)); if (slowBack >= 1) { slowTo = 1; Time.timeScale = 1; } }
        }
    }

    /// <summary>A number on a spring. Hz is how lively it is, Damp 1 has no overshoot, 0.3 wobbles. Stable at any frame rate.</summary>
    [Serializable]
    public struct Spring
    {
        public float Pos, Vel, Goal, Hz, Damp; public Spring(float at, float hz = 4, float damp = .45f) { Pos = Goal = at; Vel = 0; Hz = hz; Damp = damp; }
        public float Go(float dt)
        {
            if (!(dt > 0)) return Pos; dt = Mathf.Min(dt, .25f); float w = 2 * Mathf.PI * Hz, z = Mathf.Max(0, Damp), x = Pos - Goal, e = Mathf.Exp(-z * w * dt); if (z < .999f) { float d = w * Mathf.Sqrt(1 - z * z), c = Mathf.Cos(d * dt), s = Mathf.Sin(d * dt), b = (Vel + z * w * x) / d; Pos = Goal + e * (x * c + b * s); Vel = -z * w * (Pos - Goal) + e * d * (-x * s + b * c); }
            else { w *= z; e = Mathf.Exp(-w * dt); float b = Vel + w * x; Pos = Goal + e * (x + b * dt); Vel = e * (Vel - w * b * dt); } if (float.IsNaN(Pos) || float.IsInfinity(Pos)) { Pos = Goal; Vel = 0; } return Pos;
        }
        public void Punch(float v) => Vel += v * Hz * 6;
        public static implicit operator float(Spring s) => s.Pos;
    }
    public struct Spring3
    {
        public Spring X, Y, Z; public Spring3(Vector3 at, float hz = 4, float damp = .45f) { X = new(at.x, hz, damp); Y = new(at.y, hz, damp); Z = new(at.z, hz, damp); } public Vector3 Goal { set { X.Goal = value.x; Y.Goal = value.y; Z.Goal = value.z; } } public Vector3 Pos => new(X.Pos, Y.Pos, Z.Pos); public Vector3 Go(float dt) => new(X.Go(dt), Y.Go(dt), Z.Go(dt)); public void Punch(Vector3 v) { X.Punch(v.x); Y.Punch(v.y); Z.Punch(v.z); }
    }

    /// <summary>Squash and stretch that keeps the volume. Put it on the model, not on the thing with the collider, and call Hit.</summary>
    public class Squash : MonoBehaviour
    {
        public float Hz = 5, Damp = .3f, Most = .45f; /// <summary>The axis that gets squashed, in local space.</summary>
        public Vector3 Axis = Vector3.up; Spring s; Vector3 rest; bool ready;
        void Awake() { rest = transform.localScale; s = new Spring(0, Hz, Damp); ready = true; }
        /// <summary>Positive squashes, negative stretches. 0.2 is a tap.</summary>
        public void Hit(float k = .2f) { if (!ready) Awake(); s.Hz = Hz; s.Damp = Damp; s.Punch(-k); enabled = true; }
        /// <summary>From nothing to full size with a bounce.</summary>
        public void PopIn() { if (!ready) Awake(); s.Pos = -.9f; s.Vel = 0; Most = .95f; enabled = true; }
        void LateUpdate() { float k = Mathf.Clamp(s.Go(Time.deltaTime), -Most, Most); float side = 1 / Mathf.Sqrt(Mathf.Max(.2f, 1 + k)); Vector3 a = new(Mathf.Abs(Axis.x), Mathf.Abs(Axis.y), Mathf.Abs(Axis.z)); if (Most > .9f) side = 1 + k; transform.localScale = Vector3.Scale(rest, Vector3.one * side + a * (1 + k - side)); if (Mathf.Abs(s.Pos) < .001f && Mathf.Abs(s.Vel) < .01f) { transform.localScale = rest; Most = Mathf.Min(Most, .45f); enabled = false; } }
    }

    public static class Ease
    {
        public static float Out(float k) { k = 1 - Mathf.Clamp01(k); return 1 - k * k * k; } public static float In(float k) { k = Mathf.Clamp01(k); return k * k * k; } public static float InOut(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); } public static float Back(float k) { k = Mathf.Clamp01(k) - 1; return 1 + k * k * (2.7f * k + 1.7f); }
        /// <summary>Smooth following that does not depend on the frame rate. `half` is the time to get half way.</summary>
        public static float Toward(float a, float b, float half, float dt) => Mathf.Lerp(b, a, Mathf.Pow(2, -dt / Mathf.Max(1e-4f, half))); public static Vector3 Toward(Vector3 a, Vector3 b, float half, float dt) => Vector3.Lerp(b, a, Mathf.Pow(2, -dt / Mathf.Max(1e-4f, half)));
    }
}
