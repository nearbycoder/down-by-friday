// What moves by itself: pigeons and gulls, the bus, the boats, the coal train, the wheel on the pier, neon.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DBF.Game
{
    public sealed partial class Place
    {
        sealed class Flock
        {
            public int N; public Vector3[] P, V, Home; public float[] T, S; public bool Gull; public Matrix4x4[] Sit, Fly; public int NSit, NFly; public Color Tone; float away;
            public void Fright(float x, float s) { if (Gull) return; for (int i = 0; i < N; i++) if (T[i] <= 0 && Mathf.Abs(P[i].x - x) < 14 + 60 * s) { T[i] = Random.Range(7f, 15f); V[i] = new Vector3(Mathf.Sign(P[i].x - x + Random.Range(-2f, 2f)) * Random.Range(2.5f, 5), Random.Range(3.5f, 6.5f), Random.Range(-1.4f, 1.6f)); away = -Random.Range(0, .3f); } }
            public void Go(float dt, float t)
            {
                NSit = NFly = 0; away += dt; for (int i = 0; i < N; i++)
                {
                    ref var p = ref P[i]; ref var v = ref V[i]; if (Gull) { float a = t * S[i] * .35f + i * 2.1f; var c = Home[i]; var q = c + new Vector3(Mathf.Cos(a) * (6 + i % 4 * 2.5f), Mathf.Sin(t * .5f + i) * .8f, Mathf.Sin(a) * 5); v = (q - p) / Mathf.Max(dt, .001f); p = q; if (v.sqrMagnitude > 400) v = Vector3.right; Fly[NFly++] = M(p, v, .85f, Mathf.Sin(a) * 14); continue; }
                    if (T[i] > 0)
                    {   // up, round in a loose ring, and home
                        T[i] -= dt; bool back = T[i] < 3.2f; var to = back ? Home[i] - p : new Vector3(Home[i].x + Mathf.Cos(t * .7f + i * .2f) * 11, 11 + i % 5 * .7f, Home[i].z + 5 + Mathf.Sin(t * .7f + i * .2f) * 6) - p; float d = to.magnitude; if (back && d < .35f) { p = Home[i]; T[i] = 0; v = Vector3.zero; } else { if (back && T[i] < .2f) T[i] = .2f; float sp = back ? Mathf.Clamp(d * 1.4f, 1.6f, 9) : 7.5f; v = Vector3.Lerp(v, to / Mathf.Max(d, .01f) * sp, dt * (back ? 3.2f : 1.5f)); p += v * dt; } Fly[NFly++] = M(p, v, S[i], 0);
                    }
                    else { float peck = Mathf.Repeat(t * .37f * S[i] + i * .618f, 1); float hop = peck > .93f ? Mathf.Sin((peck - .93f) / .07f * 3.14f) * .05f : 0; float dip = peck < .28f && i % 3 != 0 ? Mathf.Abs(Mathf.Sin(peck * 34)) * 38 : 0; float face = i * 137f + Mathf.Floor(t * .37f * S[i] + i * .618f) * 71; Sit[NSit++] = Matrix4x4.TRS(p + Vector3.up * hop, Quaternion.Euler(0, 90 + Mathf.Sin(face) * 70 + (i % 2) * 180, 0) * Quaternion.Euler(dip, 0, 0), Vector3.one * S[i]); }
                }
            }
            static Matrix4x4 M(Vector3 p, Vector3 v, float s, float bank) { var f = v.sqrMagnitude > .01f ? v : Vector3.right; f.y *= .55f; return Matrix4x4.TRS(p, Quaternion.LookRotation(f) * Quaternion.Euler(0, 0, bank), Vector3.one * s); }
        }
        public static bool Quiet; readonly List<Flock> birds = new List<Flock>(); Mesh birdFlyMesh, birdSitMesh;
        void Birds()
        {
            bool sea = Town == 2; Color back = sea ? K(.62f, .64f, .66f) : K(.22f, .24f, .28f), belly = sea ? K(.86f, .86f, .84f) : K(.34f, .36f, .40f), beak = sea ? K(.85f, .55f, .10f) : K(.30f, .22f, .20f), tip = sea ? K(.08f, .08f, .09f) : K(.13f, .14f, .17f), neck = sea ? belly : K(.12f, .24f, .22f);
            void Body(Geo g) { g.Blob(new Vector3(0, .09f, 0), new Vector3(.055f, .062f, .125f), back, 5, 0); g.Blob(new Vector3(0, .075f, .02f), new Vector3(.045f, .052f, .10f), belly, 4, 0); g.Blob(new Vector3(0, .16f, .105f), new Vector3(.034f, .05f, .04f), neck, 4, 0); g.Blob(new Vector3(0, .195f, .125f), new Vector3(.032f, .034f, .042f), sea ? belly : back, 4, 0); g.Tri(new Vector3(-.01f, .195f, .16f), new Vector3(0, .185f, .205f), new Vector3(.01f, .195f, .16f), beak); g.Tri(new Vector3(-.045f, .10f, -.09f), new Vector3(0, .085f, -.24f), new Vector3(.045f, .10f, -.09f), tip); }
            var s = new Geo(1); Body(s); s.Blob(new Vector3(-.05f, .10f, -.02f), new Vector3(.018f, .05f, .12f), Geo.Mul(back, 1.15f), 4, 0); s.Blob(new Vector3(.05f, .10f, -.02f), new Vector3(.018f, .05f, .12f), Geo.Mul(back, 1.15f), 4, 0); s.Tube(new Vector3(-.02f, 0, .01f), new Vector3(-.02f, .05f, 0), .005f, .005f, K(.6f, .2f, .15f), 3); s.Tube(new Vector3(.02f, 0, .01f), new Vector3(.02f, .05f, 0), .005f, .005f, K(.6f, .2f, .15f), 3); birdSitMesh = s.Make("Bird sits"); own.Add(birdSitMesh);
            var f = new Geo(2); Body(f); float w = sea ? .62f : .34f; for (int k = -1; k <= 1; k += 2) { Vector3 a = new Vector3(k * .03f, .11f, .07f), b = new Vector3(k * w * .5f, .115f, .085f), c = new Vector3(k * w * .5f, .11f, -.05f), d = new Vector3(k * .03f, .105f, -.07f), e = new Vector3(k * w, .11f, -.03f), h = new Vector3(k * w * .92f, .11f, -.085f); var wing = Geo.Mul(back, 1.1f); wing.a = .35f; f.Quad(a, b, c, d, wing); f.Quad(b, e, h, c, sea ? Color.Lerp(wing, tip, .7f) : tip); } birdFlyMesh = f.Make("Bird flies"); own.Add(birdFlyMesh);
            Flock Make(int n, bool gull, System.Func<int, Vector3> home) { var q = new Flock { N = n, Gull = gull, P = new Vector3[n], V = new Vector3[n], Home = new Vector3[n], T = new float[n], S = new float[n], Sit = new Matrix4x4[n], Fly = new Matrix4x4[n] }; for (int i = 0; i < n; i++) { q.Home[i] = q.P[i] = home(i); q.S[i] = F(.95f, 1.25f); } birds.Add(q); return q; }
            if (sea) { Make(9, true, i => new Vector3(F(-20, Width + 26), F(7, 14), F(6, 30))); Make(4, false, i => new Vector3(-12 + i * 1.5f + F(-.3f, .3f), 1.14f, Models.Has("prom_rail") ? 12.1f : 10.2f)); }
            else { Make(Town == 4 ? 13 : 9, false, i => new Vector3(-6.2f - F(0, 6), Town == 0 ? 0 : .02f, F(-3.1f, .8f))); Make(8, false, i => new Vector3(Width + 5 + F(0, 9), 0, F(-3, 3.5f))); if (perch.Count > 0) Make(12, false, i => { var b = perch[(i * 5 + 3) % perch.Count]; float t = 1; for (int k = 0; k < perch.Count && Mathf.Abs(b.center.x - Width * .5f) > 26; k++) b = perch[(i * 5 + 3 + k) % perch.Count]; return b.center + new Vector3(b.extents.x * F(-1, 1) * t, .02f, 0); }); }
        }
        sealed class Mov { public Transform T; public Vector3 A; public float Speed, Period, Clock; public int Kind; public bool Bob; public List<Lamps.One> L; } readonly List<Mov> movers = new List<Mov>();
        void Mover(int kind, Vector3 from, float speed, float period)
        {
            var g = new Geo(kind + 40); string model = kind switch { 0 => "tractor", 1 => "bus", 2 => "t2_sail", 3 => "t3_train", 4 => "t4_train", _ => null }; if (kind < 2 && Models.Has(model)) { from.x = Width + Mathf.Abs(from.x); speed = -speed; } switch (kind)
            {
                case 0: g.Box(new Vector3(0, .55f, 0), new Vector3(2.2f, .8f, 1.1f), K(.42f, .10f, .05f)); g.Box(new Vector3(-.7f, 1.3f, 0), new Vector3(1.1f, 1.2f, 1.1f), K(.40f, .10f, .05f), new Vector2(1, 1)); Wheel_(g, -.75f, .75f, .75f); Wheel_(g, .85f, .42f, .7f); g.Box(new Vector3(-3.6f, .7f, 0), new Vector3(3.6f, .3f, 1.7f), K(.30f, .22f, .14f)); g.Blob(new Vector3(-3.6f, 1.3f, 0), new Vector3(1.7f, .9f, .8f), K(.55f, .44f, .18f), 6, .2f); Wheel_(g, -4.2f, .45f, .8f); break;
                case 1: g.Box(new Vector3(0, .5f, 0), new Vector3(8.4f, 1.95f, 2.4f), K(.34f, .05f, .045f), new Vector2(8, 1)); g.Box(new Vector3(0, 2.45f, 0), new Vector3(8.4f, 1.85f, 2.4f), K(.34f, .05f, .045f), new Vector2(8, 1)); g.Box(new Vector3(0, 2.36f, 0), new Vector3(8.46f, .16f, 2.46f), K(.66f, .60f, .46f)); Wheel_(g, -2.6f, .5f, 1.2f); Wheel_(g, 2.8f, .5f, 1.2f); break;
                case 2: g.Blob(new Vector3(0, .5f, 0), new Vector3(3.4f, .8f, 1.1f), K(.62f, .60f, .55f), 6, 0); g.Tube(new Vector3(.3f, .5f, 0), new Vector3(.3f, 10, 0), .1f, .06f, K(.32f, .24f, .16f), 5); g.Tri(new Vector3(.15f, 1.5f, 0), new Vector3(.2f, 9.7f, 0), new Vector3(-3.4f, 1.6f, .3f), K(.80f, .76f, .66f, .6f)); g.Tri(new Vector3(.45f, 1.3f, 0), new Vector3(.4f, 8.8f, 0), new Vector3(3.3f, 1.2f, .2f), from.z > 150 ? K(.62f, .22f, .15f, .6f) : K(.80f, .78f, .70f, .6f)); break;
                case 3: g.Tube(new Vector3(9, 2.0f, 0), new Vector3(14.5f, 2.0f, 0), 1.0f, 1.0f, K(.05f, .05f, .055f), 12); g.Box(new Vector3(8, .9f, 0), new Vector3(2.4f, 2.8f, 2.4f), K(.05f, .05f, .055f), new Vector2(1, 1)); g.Tube(new Vector3(13.6f, 2.8f, 0), new Vector3(13.6f, 4.0f, 0), .28f, .36f, K(.05f, .05f, .055f), 8); for (int i = 0; i < 9; i++) { float x = 4 - i * 5.2f; g.Box(new Vector3(x, .9f, 0), new Vector3(4.6f, 1.6f, 2.2f), K(.19f, .10f, .07f)); g.Blob(new Vector3(x, 2.4f, 0), new Vector3(2.1f, .65f, .9f), K(.03f, .03f, .032f), 4, .2f); Wheel_(g, x - 1.3f, .45f, .9f); Wheel_(g, x + 1.3f, .45f, .9f); } g.Box(new Vector3(-22, .2f, 1.2f), new Vector3(1, .1f, .1f), K(.05f, .05f, .05f)); break;
                case 4: for (int i = 0; i < 5; i++) { g.Box(new Vector3(-i * 11.2f, .5f, 0), new Vector3(10.8f, 2.9f, 2.6f), K(.36f, .37f, .40f), new Vector2(9, 1)); g.Quad(new Vector3(-i * 11.2f - 5, 1.35f, -1.33f), new Vector3(-i * 11.2f - 5, 2.55f, -1.33f), new Vector3(-i * 11.2f + 5, 2.55f, -1.33f), new Vector3(-i * 11.2f + 5, 1.35f, -1.33f), K(.35f, .30f, .20f), default, 1.4f); } break;
            }
            var o = Models.Has(model) ? Model(model, from) : Put(g, "Passing", kind == 2 ? cloth : small); o.transform.localPosition = from; if (kind == 3 && !Models.Has("t3_train")) { var t = new Geo(8); t.Box(new Vector3(Width * .5f, from.y - .9f + .3f, from.z), new Vector3(300, .6f, 4), K(.12f, .10f, .09f)); for (float x = -120; x < Width + 130; x += 9) t.Box(new Vector3(x, 0, from.z), new Vector3(.9f, from.y - .6f, 3), K(.20f, .12f, .09f)); Put(t, "Viaduct", small); }
            movers.Add(new Mov { T = o.transform, A = from, Speed = speed, Period = period, Kind = kind, Clock = kind == 2 ? F(0, 60) : F(3, 16) });
        }
        static void Wheel_(Geo g, float x, float r, float z) { g.Tube(new Vector3(x, r, -z), new Vector3(x, r, z), r, r, K(.03f, .03f, .032f), 12); g.Tube(new Vector3(x, r, -z - .02f), new Vector3(x, r, -z), r * .5f, r * .5f, K(.3f, .28f, .25f), 8); int i0 = g.V(new Vector3(x, r, -z - .02f), Vector3.back, K(.14f, .13f, .13f)); for (int i = 0; i <= 12; i++) { float a = i * 6.28318f / 12; g.V(new Vector3(x + Mathf.Cos(a) * r, r + Mathf.Sin(a) * r, -z - .01f), Vector3.back, K(.04f, .04f, .04f)); } for (int i = 0; i < 12; i++) { g.T.Add(i0); g.T.Add(i0 + 2 + i); g.T.Add(i0 + 1 + i); } }

        void Move(float dt, Vector3 eye, float d)
        {
            float t = Air.Clock; foreach (var b in birds) { b.Go(dt, t); if (Quiet) continue; if (b.NSit > 0) Graphics.RenderMeshInstanced(new RenderParams(birdSit) { camera = Fx.Only, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, worldBounds = new Bounds(eye, Vector3.one * 2000) }, birdSitMesh, 0, b.Sit, b.NSit); if (b.NFly > 0) Graphics.RenderMeshInstanced(new RenderParams(birdFly) { camera = Fx.Only, shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, worldBounds = new Bounds(eye, Vector3.one * 2000) }, birdFlyMesh, 0, b.Fly, b.NFly); }
            foreach (var m in movers)
            {
                m.Clock += dt; if (!m.T) continue; if (m.Kind == 2) { float x = m.A.x + m.Speed * m.Clock; if (m.Speed > 0 && x > 230) m.Clock = 0; if (m.Speed < 0 && x < -230) m.Clock = 0; m.T.localPosition = new Vector3(x, m.A.y + .2f * Mathf.Sin(t * .8f + m.A.x), m.A.z); m.T.localRotation = Quaternion.Euler(3 * Mathf.Sin(t * .6f), m.Speed < 0 ? 180 : 0, 5 * Mathf.Sin(t * .5f + 1) - 5); continue; }
                float len = m.A.x > Width ? 2 * m.A.x - Width : Width + 2 * Mathf.Abs(m.A.x), run = len / Mathf.Abs(m.Speed); float c = Mathf.Repeat(m.Clock, run + m.Period); bool on = c < run; if (m.T.gameObject.activeSelf != on) m.T.gameObject.SetActive(on); if (on) { m.T.localPosition = new Vector3(m.A.x + c * m.Speed, m.A.y + (m.Kind < 2 ? .02f * Mathf.Sin(t * 13) : 0), m.A.z); if (m.Kind == 3 && Fx.Main && Random.value < dt * 5) Fx.Main.Puffer(m.T.position + new Vector3(13.6f, 4.1f, 0), new Vector3(1.5f, 2.4f, 0), new Color(.72f, .68f, .64f), .5f, 3.2f, .4f, 4.5f, false, 0, .3f); }
            }
            if (wheel) wheel.localRotation = Quaternion.Euler(0, 0, -t * 2.4f); foreach (var n in neon) { float k = Mathf.Clamp01(Daylight.Night * 1.6f + .25f); if (n.flick && Mathf.PerlinNoise(t * 7, n.seed) > .66f) k *= .15f; n.m.SetFloat("_Glow", k * 7); }
        }
    }
}
