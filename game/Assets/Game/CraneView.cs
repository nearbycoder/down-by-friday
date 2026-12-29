using System.Collections.Generic;
using DBF.Rules;
using DBF.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace DBF.Game
{
    /// <summary>The machine as you have built it: tracks, house, lattice boom, chain and whatever hangs from it. Follows the simulation; owns no rules.</summary>
    public sealed class CraneView : MonoBehaviour
    {
        const float Z = -5.6f, Pivot = 2.35f, Lean = 60f; Material mat; Transform root, tracks, house, boom, weights, thumper, flywheel; readonly List<Transform> sections = new List<Transform>(); readonly List<Transform> balls = new List<Transform>(); readonly List<Transform> spikes = new List<Transform>(); Transform wing1, wing2, goose, head; Light cab;
        Mesh link; readonly Matrix4x4[] links = new Matrix4x4[1023]; int nLinks; float boomLen, track, lastX, houseTilt, houseVel, ballSpin; BallKind kind = (BallKind)255; RenderParams rp; float flapping;
        public float Speed { get; private set; }

        public static Transform Part(string model, Transform parent, Material m, Vector3 at = default, float scale = 1)
        {
            var g = new GameObject(model); var t = g.transform; t.SetParent(parent, false); t.localPosition = at; t.localScale = Vector3.one * scale; var mesh = Models.Get(model); if (mesh) { g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.On; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; } return t;
        }
        public void Build(Material m)
        {
            mat = m; root = transform; tracks = Part("crane_tracks", root, m); house = new GameObject("house").transform; house.SetParent(root, false); Part("crane_house", house, m, new Vector3(0, 1.1f, 0)); weights = Part("crane_counterweight", house, m, new Vector3(0, 1.1f, 0)); thumper = Part("thumper", root, m, new Vector3(2.6f, 0, 0)); flywheel = Part("flywheel", house, m, new Vector3(-1.2f, 2.2f, -1.5f));
            boom = new GameObject("boom").transform; boom.SetParent(root, false); link = Models.Get("chain_link"); rp = new RenderParams(m) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, worldBounds = new Bounds(Vector3.zero, Vector3.one * 500) };
            var l = new GameObject("cab light"); l.transform.SetParent(house, false); l.transform.localPosition = new Vector3(1.3f, 2.5f, -1.2f); cab = l.AddComponent<Light>(); cab.type = LightType.Point; cab.color = new Color(1, .74f, .42f); cab.range = 4; cab.intensity = 2; cab.shadows = LightShadows.None;
            goose = Part("goose_body", root.parent ? root.parent : root, m); wing1 = Part("goose_wing", goose, m, new Vector3(0, .12f, -.12f)); wing2 = Part("goose_wing", goose, m, new Vector3(0, .12f, .12f)); wing2.localScale = new Vector3(1, 1, -1); head = Part("goose_head", goose, m, new Vector3(.22f, .16f, 0));
        }
        void Boom(float height)
        {
            float len = (height - Pivot) / Mathf.Sin(Lean * Mathf.Deg2Rad); if (Mathf.Abs(len - boomLen) < .05f && sections.Count > 0) return; boomLen = len; foreach (var s in sections) Destroy(s.gameObject); sections.Clear(); int mids = Mathf.Max(0, Mathf.RoundToInt((len - 6) / 3)); float k = len / ((mids + 2) * 3f);
            for (int i = 0; i < mids + 2; i++) { var s = Part(i == 0 ? "boom_base" : i == mids + 1 ? "boom_tip" : "boom_mid", boom, mat, new Vector3(i * 3f * k, 0, 0)); s.localScale = new Vector3(k, 1 + Mathf.Min(.8f, len * .015f), 1 + Mathf.Min(.8f, len * .015f)); sections.Add(s); }
        }
        void Balls(int n, BallKind k, bool spiked)
        {
            if (k != kind || balls.Count != n || spikes.Count > 0 != (spiked && k == BallKind.Iron)) { foreach (var b in balls) Destroy(b.gameObject); balls.Clear(); spikes.Clear(); kind = k; for (int i = 0; i < n; i++) { var b = Part(i > 0 ? "ball_iron" : k switch { BallKind.Piano => "ball_piano", BallKind.Bell => "ball_bell", BallKind.Furnace => "ball_furnace", BallKind.Magnet => "ball_magnet", _ => "ball_iron" }, root.parent, mat); balls.Add(b); if (spiked && k == BallKind.Iron) spikes.Add(Part("ball_spikes", b, mat)); } }
        }
        /// <summary>Everything between the last two ticks of the simulation; a is how far along.</summary>
        public void Draw(ISite s, GameRules rules, in Pose was, in Pose now, float a, float dt, float lift)
        {
            float tx = Mathf.Lerp(was.TipX, now.TipX, a), ty = Mathf.Lerp(was.TipY, now.TipY, a); Boom(ty - lift); float run = boomLen * Mathf.Cos(Lean * Mathf.Deg2Rad), x = tx - run - 1.2f; if (dt > 0) Speed = Mathf.Lerp(Speed, (x - lastX) / dt, 1 - Mathf.Exp(-dt * 14)); lastX = x; root.position = new Vector3(x, lift, Z);
            // the house rocks back when it pulls, and the boom reaches over to the ball's plane
            houseVel += (-houseTilt * 90 - houseVel * 9 - Mathf.Clamp(s.TipVx, -12, 12) * 1.1f) * dt; houseTilt += houseVel * dt; houseTilt = Mathf.Clamp(houseTilt, -2.2f, 2.2f); var hinge = new Vector3(x + 1.2f, lift + Pivot, Z); var tip = new Vector3(tx, ty, 0); var d = tip - hinge; float yaw = Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg; house.localRotation = Quaternion.Euler(0, yaw, houseTilt); boom.position = hinge; boom.rotation = Quaternion.LookRotation(Vector3.Cross(d, Vector3.up).normalized * 1f, Vector3.Cross(Vector3.Cross(d, Vector3.up), d).normalized); boom.localScale = new Vector3(d.magnitude / Mathf.Max(.1f, boomLen), 1, 1);
            var c = s.Crane; weights.gameObject.SetActive(c.BallMass > 2.2f); thumper.gameObject.SetActive(c.Thumper); flywheel.gameObject.SetActive(c.Flywheel > 0); if (c.Flywheel > 0) flywheel.Rotate(0, 0, -(200 + 500 * s.Rhythm) * dt, Space.Self);
            // chain and balls
            Balls(s.BallCount, c.Ball, c.Spikes); nLinks = 0; var from = new Vector3(tx, ty, 0); float len = s.ChainLength;
            for (int i = 0; i < balls.Count; i++) { var p = Vector3.Lerp(was.Ball(i), now.Ball(i), a); float ang = Mathf.LerpAngle(was.Ang(i) * Mathf.Rad2Deg, now.Ang(i) * Mathf.Rad2Deg, a), r = now.R(i); var at = new Vector3(p.x, p.y, 0); balls[i].position = at; balls[i].localScale = Vector3.one * r; var up = from - at; balls[i].rotation = s.Slipped && i == 0 ? Quaternion.Euler(0, 0, ang) : Quaternion.LookRotation(Vector3.forward, up.sqrMagnitude > .01f ? up : Vector3.up); if (!(s.Slipped && i == 0)) Chain(from, at + up.normalized * r * 1.05f, i == 0 ? len - r : up.magnitude - r, c.Chain); from = at - up.normalized * r * .9f; }
            if (link && nLinks > 0) for (int i = 0; i < nLinks; i += 200) Graphics.RenderMeshInstanced(rp, link, 0, links, Mathf.Min(200, nLinks - i), i);
            // Barbara
            s.GoosePose(out bool there, out float gx, out float gy, out bool carrying, out float face); if (goose.gameObject.activeSelf != there) goose.gameObject.SetActive(there); if (there) { goose.position = new Vector3(gx, gy, -.6f); goose.localScale = new Vector3(face < 0 ? -1.3f : 1.3f, 1.3f, 1.3f); flapping += dt * 13; float w = Mathf.Sin(flapping) * 48; wing1.localRotation = Quaternion.Euler(w, 0, 0); wing2.localRotation = Quaternion.Euler(-w, 0, 0); head.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(flapping * .5f) * 6); }
        }
        void Chain(Vector3 a, Vector3 b, float len, ChainKind kind)
        {
            float d = Vector3.Distance(a, b); if (kind == ChainKind.Bar) len = d; float slack = Mathf.Max(0, len - d), sag = Mathf.Sqrt(slack * Mathf.Max(d, .5f) * .375f), pitch = .19f; int n = Mathf.Min(400, Mathf.CeilToInt(Mathf.Max(d, len * .6f) / pitch)); var prev = a;
            for (int i = 0; i < n && nLinks < links.Length; i++) { float t = (i + 1f) / n; var q = Vector3.Lerp(a, b, t); q.y -= sag * 4 * t * (1 - t); q.x += Mathf.Sin(t * 9) * slack * .05f; var dir = q - prev; if (dir.sqrMagnitude > 1e-7f) links[nLinks++] = Matrix4x4.TRS((q + prev) * .5f, Quaternion.LookRotation(Vector3.forward, dir) * Quaternion.Euler(0, i % 2 * 90 + 45, 0), new Vector3(1, dir.magnitude / pitch * (kind == ChainKind.Bungee ? 1.1f : 1), 1)); prev = q; }
        }
        public Vector3 BallAt => balls.Count > 0 ? balls[0].position : root.position;
        public void Show(bool on) { root.gameObject.SetActive(on); foreach (var b in balls) b.gameObject.SetActive(on); if (!on) goose.gameObject.SetActive(false); }

        /// <summary>Where the crane was at one tick.</summary>
        public struct Pose { public float TipX, TipY; Vector3 b0, b1, b2, b3, r0; Vector4 ang; public Vector3 Ball(int i) => i == 0 ? b0 : i == 1 ? b1 : i == 2 ? b2 : b3; public float Ang(int i) => ang[Mathf.Min(i, 3)]; public float R(int i) => i == 0 ? r0.x : i == 1 ? r0.y : r0.z;
            public static Pose Of(ISite s) { var p = new Pose { TipX = s.TipX, TipY = s.TipY }; for (int i = 0; i < Mathf.Min(4, s.BallCount); i++) { s.BallPose(i, out float x, out float y, out float a, out float r); var v = new Vector3(x, y, 0); if (i == 0) p.b0 = v; else if (i == 1) p.b1 = v; else if (i == 2) p.b2 = v; else p.b3 = v; p.ang[i] = a; if (i < 3) p.r0[i] = r; } return p; } }
    }
}
