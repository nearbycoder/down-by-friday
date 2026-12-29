using UnityEngine;

namespace DBF.Game
{
    /// <summary>A long lens across the street. Frames the building, the ball and where it is going; leans after the action, never lurches.</summary>
    public sealed class CameraRig
    {
        public readonly Camera Cam; public float Shake = 1, Motion = 1; float trauma, wide = 1; Vector3 at, vel; Vector3 look, lookVel; Vector2 kick, kickVel; bool placed; float push, pushTo;
        public const float Fov = 22;
        public CameraRig(Camera c) { Cam = c; c.fieldOfView = Fov; c.nearClipPlane = 1; c.farClipPlane = 900; }
        public void Hit(float amount) { if (trauma < .65f) trauma = Mathf.Min(.65f, trauma + amount); }
        public void Kick(Vector2 v) { kickVel += Vector2.ClampMagnitude(v, 1) * 6 * Shake * Motion; }
        public void Push(float k) { pushTo = Mathf.Max(pushTo, k); }
        public void Cut() => placed = false;

        /// <summary>The working view: everything from x0 to x1 and from the ground to top, plus a lean towards the ball.</summary>
        public void Work(float x0, float x1, float top, Vector2 ball, float dt)
        {
            float a = Cam.aspect, tv = Mathf.Tan(Fov * .5f * Mathf.Deg2Rad), th = tv * a, w = x1 - x0, h = top + 1.2f; bool tall = a < .8f;
            if (tall) { float keep = Mathf.Max(13, w * .62f); float c = Mathf.Clamp(ball.x, x0 + keep * .5f, x1 - keep * .5f); x0 = c - keep * .5f; x1 = c + keep * .5f; w = keep; }
            float d = Mathf.Max(w * .5f / th, h * .5f / (tv * (tall ? .62f : .84f))) + 2; float half = d * tv, cx = (x0 + x1) * .5f + Mathf.Clamp(ball.x - (x0 + x1) * .5f, -w * .5f, w * .5f) * .05f;
            // the street takes the bottom sixth of the picture
            float cy = half * (tall ? .50f : .70f) - 1.1f + Mathf.Clamp(ball.y, 0, top) * .03f; Aim(new Vector3(cx, cy + d * .035f + .6f, -d), new Vector3(cx + (ball.x - cx) * .01f, cy, 0), .5f, dt);
        }
        public void Aim(Vector3 eye, Vector3 target, float smooth, float dt)
        {
            if (!placed) { at = eye; look = target; vel = lookVel = default; placed = true; } at = Vector3.SmoothDamp(at, eye, ref vel, smooth, 200, Mathf.Max(dt, 1e-4f)); look = Vector3.SmoothDamp(look, target, ref lookVel, smooth, 200, Mathf.Max(dt, 1e-4f));
            trauma = Mathf.Max(0, trauma - dt * 1.5f); push = Mathf.Lerp(push, pushTo, 1 - Mathf.Exp(-dt * 4)); pushTo = Mathf.Max(0, pushTo - dt * .5f); kickVel += -kick * 160 * dt - kickVel * 14 * dt; kick += kickVel * dt; float t = Time.unscaledTime * 21, s = trauma * trauma * Shake * Motion, scale = Vector3.Distance(at, look) * .012f;
            var off = new Vector3((Mathf.PerlinNoise(t, .3f) - .5f) * 2 * s * scale + kick.x * scale * .4f, (Mathf.PerlinNoise(.7f, t) - .5f) * 2 * s * scale + kick.y * scale * .4f, 0); var e = Vector3.Lerp(at, look, push * .12f * Motion);
            Cam.transform.position = e + off; Cam.transform.rotation = Quaternion.LookRotation(look + off * .6f - e) * Quaternion.Euler(0, 0, (Mathf.PerlinNoise(t * .8f, 5) - .5f) * s * .9f);
        }
    }
}
