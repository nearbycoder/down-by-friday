// The street, the sea, the sky line and everything alive in it. One Place per job.
using System.Collections.Generic;
using DBF.Rules;
using DBF.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace DBF.Game
{
    public sealed partial class Place : MonoBehaviour
    {
        public static Place Main { get; private set; } bool sea; public static bool HasSea => Main && Main.sea;
        public int Town { get; private set; } public float Width { get; private set; } = 10; public byte Weather { get; private set; }
        /// <summary>The main street line: things nearer than Kerb are on the road.</summary>
        public const float Kerb = -3.4f, RoadNear = -14f;
        internal Material small; Material ground, grassMat, cloth, birdFly, birdSit, rainMat, moteMat, foreMat; readonly List<Object> own = new List<Object>(); Transform root; System.Random rnd; readonly List<Vector4> smoke = new List<Vector4>(); // xyz, size
        readonly List<Bounds> perch = new List<Bounds>();
        float burstX, burst; Vector4 wind = new Vector4(.18f, .35f, 0, 0);
        public static readonly Color Sodium = new Color(2.6f, 1.15f, .30f), Warm = new Color(2.4f, 1.35f, .58f), Cool = new Color(1.3f, 1.7f, 2.1f);
        void OnDestroy() { Clean(); if (Main == this) Main = null; } void OnEnable() { Main = this; Fx.Big += OnBig; foreach (var l in lamps) l.On = true; } void OnDisable() { Fx.Big -= OnBig; foreach (var l in lamps) l.On = false; Shader.SetGlobalVector("_DbfCau", Vector4.zero); Daylight.Flash = 0; if (Main == this) Main = null; }
        float F() => (float)rnd.NextDouble(); float F(float a, float b) => a + (b - a) * F();
        static void Kill(Object o) { if (!o) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
        void Clean() { foreach (var l in lamps) Lamps.Remove(l); lamps.Clear(); if (root) Kill(root.gameObject); foreach (var o in own) Kill(o); own.Clear(); smoke.Clear(); perch.Clear(); birds.Clear(); movers.Clear(); burst = 0; Shader.SetGlobalVector("_DbfCau", Vector4.zero); sea = false; neon.Clear(); vents.Clear(); wheel = null; }
        readonly List<Lamps.One> lamps = new List<Lamps.One>();
        public static Material Mat(string shader, string name, List<Object> own) { var m = new Material(Resources.Load<Shader>(shader)) { name = name, hideFlags = HideFlags.DontSave, enableInstancing = true }; own?.Add(m); return m; }

        /// <summary>Builds the whole surroundings. width is the building's.</summary>
        public void Build(int town, JobDef job, float width)
        {
            Main = this; Clean(); Town = Mathf.Clamp(town, 0, 6); Width = width; Weather = job != null ? job.Weather : (byte)0; rnd = new System.Random(town * 977 + (job != null ? job.Index * 131 : 5)); root = new GameObject("Set").transform; root.SetParent(transform, false); sea = town == 2;
            small = Mat("DbfSmall", "Small", own); grassMat = Mat("DbfSmall", "Grass", own); grassMat.SetFloat("_Wind", 1); grassMat.SetFloat("_Rough", .6f); cloth = Mat("DbfSmall", "Cloth", own); cloth.SetFloat("_Wind", 1); cloth.SetFloat("_Detail", .12f); birdSit = Mat("DbfSmall", "Bird", own); birdFly = Mat("DbfSmall", "Bird flying", own); birdFly.SetFloat("_Bird", town == 2 ? 5.5f : 17); small.SetFloat("_Wind", 1);
            Ground_(); var g = new Geo(town * 31 + 7); var veg = new Geo(town * 17 + 3); switch (Town) { case 0: if (!LaneSet(g, veg)) Lane(g, veg); break; case 1: if (!RowSet(g, veg)) Row(g, veg); break; case 2: if (!CoastSet(g, veg)) Coast(g, veg); break; case 3: if (!WorksSet(g, veg)) Works(g, veg); break; case 4: if (!CitySet(g, veg)) City(g, veg); break; default: if (!EveningSet(g, veg)) Evening(g, veg); break; }
            Put(g, "Skyline", small); Put(veg, "Green", grassMat); Street(); Weather_(); Fore(); Birds(); own.TrimExcess();
        }
        internal GameObject Put(Geo g, string name, Material m, bool shadow = true) { if (g.P.Count == 0) return null; var me = g.Make(name); own.Add(me); return Put(me, name, m, Vector3.zero, 0, 1, shadow); }
        internal GameObject Put(Mesh me, string name, Material m, Vector3 at, float turn, float scale, bool shadow = true) { var o = new GameObject(name); o.transform.SetParent(root, false); o.transform.localPosition = at; o.transform.localRotation = Quaternion.Euler(0, turn, 0); o.transform.localScale = Vector3.one * scale; o.AddComponent<MeshFilter>().sharedMesh = me; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadow ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; return o; }
        /// <summary>One bloodshot model on the set. Null when it has not been built.</summary>
        public GameObject Model(string name, Vector3 at, float turn = 0, float scale = 1, bool shadow = true) { var me = Models.Get(name); if (!me) return null; return Put(me, name, Surfaces.Model, at, turn, scale, shadow); }

        // ---------- ground
        void Ground_()
        {
            ground = Mat("DbfGround", "Ground", own); ground.SetTexture("_Relief", Resources.Load<Texture2D>("DbfGround")); Color C(float r, float g, float b) => new Color(r, g, b);
            //                      plot road back walk
            var (kinds, plot, road, back, walk, z2) = Town switch
            {
                0 => (new Vector4(3, 0, 2, 2), C(.34f, .26f, .17f), C(.23f, .22f, .20f), C(.17f, .25f, .07f), C(.17f, .24f, .07f), new Vector4(RoadNear, -8.7f, 0, 0)),
                1 => (new Vector4(3, 1, 4, 4), C(.25f, .19f, .16f), C(.21f, .22f, .245f), C(.26f, .25f, .24f), C(.32f, .315f, .30f), new Vector4(RoadNear, -8.7f, 0, 9)),
                2 => (new Vector4(3, 0, 5, 4), C(.46f, .38f, .27f), C(.24f, .245f, .245f), C(.62f, .50f, .34f), C(.55f, .47f, .40f), new Vector4(RoadNear, -8.7f, 1, 9.6f)),
                3 => (new Vector4(3, 0, 3, 3), C(.19f, .145f, .115f), C(.15f, .14f, .14f), C(.13f, .105f, .09f), C(.17f, .13f, .11f), new Vector4(RoadNear, -8.7f, 0, 0)),
                4 => (new Vector4(3, 0, 4, 4), C(.24f, .21f, .19f), C(.125f, .125f, .14f), C(.25f, .245f, .26f), C(.30f, .295f, .31f), new Vector4(RoadNear, -8.7f, 2, 12)),
                5 => (new Vector4(3, 3, 2, 3), C(.27f, .215f, .165f), C(.27f, .22f, .175f), C(.17f, .24f, .08f), C(.25f, .205f, .165f), new Vector4(RoadNear, -8.7f, 0, 9)),
                _ => (new Vector4(2, 3, 2, 2), C(.17f, .24f, .08f), C(.30f, .24f, .17f), C(.17f, .24f, .08f), C(.17f, .24f, .08f), new Vector4(RoadNear, -8.7f, 0, 0)),
            };
            ground.SetVector("_KindA", kinds); ground.SetColor("_ColPlot", plot.gamma); ground.SetColor("_ColRoad", road.gamma); ground.SetColor("_ColBack", back.gamma); ground.SetColor("_ColWalk", walk.gamma); ground.SetVector("_Zones", new Vector4(-2.6f, Width + 2.6f, Kerb, 5.2f)); ground.SetVector("_Zones2", z2);
            float back1 = sea ? 15.5f : 420; var g = new Geo(); void Flat(float z0, float z1, float y0, float y1, int nx) { float x0 = -260, x1 = 300; int i0 = g.P.Count; for (int i = 0; i <= nx; i++) { float x = Mathf.Lerp(x0, x1, i / (float)nx); g.V(new Vector3(x, y0, z0), Vector3.up, Color.white); g.V(new Vector3(x, y1, z1), Vector3.up, Color.white); } for (int i = 0; i < nx; i++) { int k = i0 + i * 2; g.T.Add(k); g.T.Add(k + 1); g.T.Add(k + 3); g.T.Add(k); g.T.Add(k + 3); g.T.Add(k + 2); } }
            Flat(-320, RoadNear, .11f, .11f, 8); Flat(RoadNear, Kerb, 0, 0, 8); Flat(Kerb, 24 < back1 ? 24 : back1 - 3, 0, 0, 8); if (sea) Flat(back1 - 3, back1 + 6, 0, -1.5f, 8); else Flat(24, back1, 0, 0, 8); var o = Put(g, "Ground", ground, false); o.layer = 4;
            // kerbs with a face to catch the light
            if (Town != 0 && Town != 3 && Town < 5) { var k = new Geo(); foreach (float z in new[] { Kerb, RoadNear }) for (int i = 0; i < 260; i++) { float x = -120 + i * .92f; if (x > -2.2f && x < Width + 2 && z > -5) continue; k.Box(new Vector3(x + .46f, -.02f + .004f * F(), z), new Vector3(.905f, z > -5 ? .115f : .135f, .17f), Color.white); } Put(k, "Kerb", ground, true); }
            if (sea) { var m = Mat("DbfSea", "Sea", own); m.SetFloat("_Shore", 16); var s = new Geo(); int nx = 90, nz = 70; for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++) { float t = j / (float)nz, z = 15 + 780 * t * t * t + 30 * t, w = 90 + z * .85f; s.V(new Vector3(Width * .5f + (i / (float)nx * 2 - 1) * w, -.55f, z), Vector3.up, Color.white); } for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { int a = j * (nx + 1) + i; s.T.Add(a); s.T.Add(a + nx + 1); s.T.Add(a + nx + 2); s.T.Add(a); s.T.Add(a + nx + 2); s.T.Add(a + 1); } var so = Put(s, "Sea", m, false); so.layer = 4; }
        }

        // ---------- what stands about: bloodshot street furniture
        void Street()
        {
            float l = -7, r = Width + 5; void Lamp(float x, float z, Color c, float reach, float flick = 0) { string n = Town == 4 || Town == 3 ? "streetlamp_new" : "streetlamp_old"; var o = Model(n, new Vector3(x, .1f, z)) ?? Model("streetlamp_old", new Vector3(x, .1f, z)); float h = o ? o.GetComponent<MeshFilter>().sharedMesh.bounds.max.y * .93f : 4; if (!o) { var p = new Geo(); p.Tube(new Vector3(x, 0, z), new Vector3(x, 4, z), .06f, .04f, Geo.Rgb(.05f, .06f, .06f)); p.Blob(new Vector3(x, 4.1f, z), new Vector3(.16f, .2f, .16f), Geo.Rgb(.8f, .7f, .5f), 4, 0, 0, 3); Put(p, "Lamp post", small); } bool arm = o && o.name.StartsWith("streetlamp_new"); lamps.Add(Lamps.Add(new Vector3(x + (arm ? 1.1f : 0), arm ? 7.9f : h, z - .15f), c, reach, true, true, root, flick, 1.4f)); }
            var lc = Town == 3 || Town == 4 ? Sodium : Warm; Lamp(l - 3.5f, -4.1f, lc, 12); Lamp(r + 3, -4.1f, lc, 12, Town == 1 || Town == 4 ? .8f : 0); Lamp(r + 17, -4.1f, lc, 11); Lamp(l - 18, -4.1f, lc, 11); if (Town == 4 || Town == 1) { Lamp(Width * .5f + 1, 11, lc, 12); }
            // the site: hoarding behind, sign, skip and lorry to the right, cones along the kerb
            for (int i = 0; i < 5; i++) { string h = i % 3 == 1 ? "hoarding_b" : i % 3 == 2 ? "hoarding_c" : "hoarding"; if (!Model(Models.Has(h) ? h : "hoarding", new Vector3(r + 1.2f + i * 2.45f, 0, 2.6f - i * .03f), 0)) break; } Model("site_sign", new Vector3(r - .8f, 0, -2.6f), -6); Model("skip", new Vector3(r + 3.8f, 0, -1.2f), 4); Model("lorry", new Vector3(r + 13, 0, -6.4f), 0); Model("cone", new Vector3(r - 1.6f, 0, -3.9f)); Model("cone", new Vector3(r + .9f, 0, -4.2f), 40); Model("cone", new Vector3(l + 1.2f, 0, -3.9f), 80); Model("cone", new Vector3(l - .6f, 0, -4.3f), 10);
            Model("portaloo", new Vector3(r + 6.6f, 0, 1.2f)); Model("bin", new Vector3(l - 5, .1f, -3.7f)); if (Town == 1 || Town == 2) { Model("postbox", new Vector3(l - 8, .1f, -3.8f)); Model("bollard", new Vector3(r + 6, .1f, -3.8f)); Model("bollard", new Vector3(r + 7.6f, .1f, -3.8f)); } Model("pallet", new Vector3(r + 1.4f, 0, .4f), 12); Model("barrow", new Vector3(l + 2.8f, 0, -1.6f), 30); Model("hivis", new Vector3(r + .5f, 0, -2.5f)); Model("mug", new Vector3(r + 1.2f, .16f, .1f));
        }

        // ---------- weather in front of the lens
        void Weather_()
        {
            var g = new Geo(77); int n = 2600; var p = new Vector3[n * 4]; var u = new List<Vector4>(n * 4); var t = new int[n * 6]; for (int i = 0; i < n; i++) { var c = new Vector3(g.F(), g.F(), g.F()); float a = g.F(), b = g.F(); for (int k = 0; k < 4; k++) { p[i * 4 + k] = c; u.Add(new Vector4(k == 0 || k == 1 ? 0 : 1, k == 0 || k == 3 ? 0 : 1, a, b)); } int o = i * 6, v = i * 4; t[o] = v; t[o + 1] = v + 1; t[o + 2] = v + 2; t[o + 3] = v; t[o + 4] = v + 2; t[o + 5] = v + 3; }
            var m = new Mesh { name = "Weather", hideFlags = HideFlags.DontSave }; m.vertices = p; m.SetUVs(0, u); m.triangles = t; m.bounds = new Bounds(Vector3.zero, Vector3.one * 5000); own.Add(m); moteMat = Mat("DbfRain", "Motes", own); moteMat.SetFloat("_Mode", Weather == 5 ? 1 : 2); moteMat.SetFloat("_Amount", Weather == 5 ? .8f : Weather == 3 ? .1f : .42f); moteMat.SetVector("_Box", new Vector4(46, 22, 20, 0)); Put(m, "Motes", moteMat, Vector3.zero, 0, 1, false); if (Weather == 3) { rainMat = Mat("DbfRain", "Rain", own); rainMat.SetVector("_Box", new Vector4(60, 32, 30, 0)); Put(m, "Rain", rainMat, Vector3.zero, 0, 1, false); }
        }

        // ---------- right at the lens, out of focus
        struct Card { public Transform T; public float Side, Up, W, H, Z; } readonly List<Card> cards = new List<Card>(); float foreX = float.NaN;
        void Fore()
        {
            cards.Clear(); var pic = Resources.Load<Texture2D>("DbfFore"); if (!pic) return; var q = new Geo(); q.V(new Vector3(-.5f, 0, 0), Vector3.back, Color.white, new Vector2(0, 0)); q.V(new Vector3(-.5f, 1, 0), Vector3.back, Color.white, new Vector2(0, 1)); q.V(new Vector3(.5f, 1, 0), Vector3.back, Color.white, new Vector2(1, 1)); q.V(new Vector3(.5f, 0, 0), Vector3.back, Color.white, new Vector2(1, 0)); q.T.AddRange(new[] { 0, 1, 2, 0, 2, 3 }); var me = q.Make("Card"); me.bounds = new Bounds(Vector3.zero, Vector3.one * 500); own.Add(me);
            void A(int tile, float side, float up, float w, float h, float z, Color c, float thr, float sway) { var m = Mat("DbfFore", "Fore", own); m.SetTexture("_Pic", pic); m.SetVector("_Tile", new Vector4(side < 0 ? (tile % 2) * .5f : (tile % 2) * .5f + .5f, (tile / 2) * .5f, side < 0 ? .5f : -.5f, .5f)); m.SetColor("_Col", c.gamma); m.SetFloat("_Through", thr); m.SetFloat("_Sway", sway); var o = Put(me, "Fore", m, Vector3.zero, 0, 1, false); o.layer = 4; cards.Add(new Card { T = o.transform, Side = side, Up = up, W = w, H = h, Z = z }); }
            // tile 0 leaves hanging, 1 grasses, 2 railing, 3 scaffold pole and net
            switch (Town) { case 0: A(0, -1, 1, 1.9f, 1.25f, 8, new Color(.16f, .24f, .06f), .9f, .03f); A(1, 1, -1, 2.0f, .75f, 7, new Color(.22f, .24f, .09f), .8f, .05f); break; case 1: A(2, -1, -1, 2.1f, .62f, 8, new Color(.035f, .037f, .045f), .15f, 0); break; case 2: A(2, 1, -1, 2.2f, .62f, 8, new Color(.22f, .34f, .34f), .3f, 0); break; case 3: A(1, -1, -1, 2.0f, .7f, 7, new Color(.10f, .075f, .04f), .7f, .05f); break; case 4: A(2, 1, -1, 2.1f, .62f, 8, new Color(.045f, .045f, .06f), .2f, 0); break; default: A(1, -1, -1, 2.0f, .8f, 7, new Color(.2f, .24f, .09f), .9f, .05f); A(0, 1, 1, 1.9f, 1.2f, 8, new Color(.16f, .24f, .06f), .9f, .03f); break; }
        }

        // ---------- a frame
        public void Tick(float dt, ISite site, Camera cam)
        {
            if (!root || !cam) return; var e = cam.transform.position; float d = Mathf.Max(6, -e.z); Shader.SetGlobalVector("_DbfEye", new Vector4(e.x, 9, -4, 0)); wind.w = Mathf.Max(0, wind.w - dt * 1.4f); wind.x = Weather == 6 ? .42f : Weather == 3 ? .34f : Town == 2 ? .30f : .16f; Shader.SetGlobalVector("_DbfWind", wind); float night = Daylight.Night; small.SetFloat("_Glow", night); birdSit.SetFloat("_Glow", 0); small.SetColor("_GlowCol", Town == 4 ? new Color(1, .70f, .42f) : new Color(1, .60f, .26f));
            if (cards.Count > 0) { if (float.IsNaN(foreX)) foreX = e.x; foreX = Mathf.Lerp(foreX, e.x, dt * .3f); foreach (var c in cards) { float h = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * c.Z, w = h * cam.aspect; float cx = c.Side * (w - c.W * .28f) - (e.x - foreX) * .25f, cy = c.Up > 0 ? h - c.H * .52f : c.Up < 0 ? -h - c.H * .18f : -h - .1f; c.T.SetPositionAndRotation(cam.transform.TransformPoint(new Vector3(cx, cy, c.Z)), cam.transform.rotation); c.T.localScale = new Vector3(c.W, c.H * (c.Up == 0 ? h / 1.55f : 1), 1); } }
            var fx = Fx.Main; if (fx)
            {
                foreach (var s in smoke) if (fx.isActiveAndEnabled && Random.value < dt * (s.w > 3 ? 1.1f : .75f)) fx.Puffer(new Vector3(s.x, s.y, s.z), new Vector3(.25f * s.w * .3f, .45f * Mathf.Sqrt(s.w), 0), s.w > 3 ? new Color(.78f, .76f, .74f) : new Color(.34f, .33f, .34f), .30f * s.w, 1.5f * s.w, s.w > 3 ? .34f : .20f, s.w > 3 ? 13 : 7, false, 0, .10f);
                foreach (var q in vents) if (Random.value < dt * 5) fx.Puffer(q + new Vector3(Random.Range(-.2f, .2f), 0, 0), new Vector3(.15f, 1.3f, 0), new Color(.62f, .60f, .66f), .25f, 1.7f, .20f, 3.5f, false, 0, .2f);
                if (Weather == 0 && Town == 0 && Random.value < dt * .5f) fx.Leaf(new Vector3(e.x + Random.Range(-14f, 14f), Random.Range(5f, 9f), Random.Range(-5f, 4f)), new Vector3(.8f, -.2f, 0), new Color(.35f, .38f, .10f), .07f, 3, 7);
                // the sea throws its light on whatever stands along the front, all day
                if (sea && burst <= 0) Shader.SetGlobalVector("_DbfCau", new Vector4(Width * .5f, Width * .5f + 16, 1.25f * (1 - night), 5.5f));
                if (burst > 0) { burst += dt; float k = Mathf.Min(1, burst * 1.5f); int n = Mathf.Min(14, Mathf.CeilToInt(dt * 420 * (fx.Quality + 1) * .4f)); for (int i = 0; i < n; i++) { float a = Random.Range(-1f, 1f); fx.Drop(new Vector3(burstX + a * .08f, .1f, -.8f + Random.Range(-.1f, .1f)), new Vector3(a * 1.7f + .4f, Random.Range(7.5f, 10.5f) * k, Random.Range(-1.6f, .2f)), Random.Range(.02f, .06f)); } if (Random.value < dt * 16) fx.Puffer(new Vector3(burstX + Random.Range(-.3f, .3f), Random.Range(.5f, 4.4f), -.9f), new Vector3(Random.Range(-.5f, .9f), Random.Range(-1f, .8f), -.3f), new Color(.82f, .88f, .92f), .35f, 1.5f, .20f, 1.5f, false, 0, -.6f); Shader.SetGlobalVector("_DbfCau", new Vector4(burstX, Mathf.Min(8.5f, 1.2f + burst * .55f), .95f * k, 5.2f)); }
            }
            if (Weather == 6 && Town == 4 || Weather == 3 && Town >= 3) { bolt -= dt; if (bolt < -9 - 8 * Random.value) bolt = .55f; float f = bolt > 0 ? Mathf.Clamp01(Mathf.Sin(bolt * 34) * bolt * 2.4f) : 0; Daylight.Flash = fx && fx.LowFlashes ? f * .15f : f * .8f; } else Daylight.Flash = 0;
            Move(dt, e, d);
        }
        float bolt = -3;
        /// <summary>A water main has opened at x. Lasts until the next Build.</summary>
        public static void Burst(float x, float y) { if (!Main || Main.burst > 0) return; Main.burstX = x; Main.burst = .01f; }
        void OnBig(float x, float s) { wind.z = x; wind.w = Mathf.Max(wind.w, 1.6f * s); foreach (var b in birds) b.Fright(x, s); }
    }
}
