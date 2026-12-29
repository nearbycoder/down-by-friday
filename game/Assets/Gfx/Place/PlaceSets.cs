// The five towns and the last evening, set with bloodshot models: layers from near to far, and the small things people leave about.
using System.Collections.Generic;
using UnityEngine;

namespace DBF.Game
{
    public sealed partial class Place
    {
        static readonly string[] More = { "", "_b", "_c", "_d", "_e" };
        /// <summary>A name and its variants, those that exist.</summary>
        static List<string> Kinds(params string[] names) { var l = new List<string>(); foreach (var n in names) foreach (var m in More) if (Models.Has(n + m)) l.Add(n + m); return l; }
        bool Outside(float x, float half, float z) => z > 5.6f || x + half < -3f || x - half > Width + 3f;

        readonly List<(string Name, float X)> placed = new List<(string, float)>();
        /// <summary>One layer of the backdrop: the variants in turn, side by side, starting with another one on every job.</summary>
        bool Layer(string name, float z, float x0, float x1, float gap = 0, float y = 0, float push = 0, float clear = -1)
        {
            var k = Kinds(name); if (k.Count == 0) return false; int i = rnd.Next(k.Count); float x = x0; for (int n = 0; x < x1 && n < 24; n++, i++)
            {
                string m = k[i % k.Count]; if (k.Count > 1 && (m == "t0_mid_c" || m == "t5_mid" || m == "t3_mid") && placed.Exists(p => p.Name == m)) continue; /* one church to a parish, one power station to a works */ var b = Models.Get(m).bounds; float w = b.size.x, c = x + w * .5f; if (clear >= 0 && c + w * .5f > -clear && c - w * .5f < Width + clear) { x = Mathf.Max(x + .5f, c - w * .5f < -clear ? Width + clear : x + .5f); if (x + w * .5f < Width + clear) x = Width + clear; i--; continue; }
                Model(m, new Vector3(c - b.center.x, y, z + push * F(-1, 1)), 0, 1, z < 60); placed.Add((m, c)); x += w + gap * F(.55f, 1.45f);
            }
            return true;
        }
        /// <summary>Things along a line, picked at random from a list; nothing inside the plot.</summary>
        void Along(string names, float z, float x0, float x1, float step, float turn = 0, float wobble = 8, float chance = 1, float deep = .15f, float y = 0, float big = 1)
        {
            var k = Kinds(names.Split(' ')); if (k.Count == 0) return; int last = -1; for (float x = x0 + step * F(.1f, .6f); x < x1; x += step * F(.75f, 1.3f)) { if (F() > chance) continue; int i = rnd.Next(k.Count); if (i == last && k.Count > 1) i = (i + 1) % k.Count; last = i; var b = Models.Get(k[i]).bounds; if (!Outside(x, b.extents.x, z)) continue; Model(k[i], new Vector3(x, y, z + deep * F(-1, 1)), Face(k[i], turn + wobble * F(-1, 1)), big * F(.92f, 1.08f)); }
        }
        /// <summary>Panels that join: fences, rails, hedges, walls.</summary>
        internal void Run(string names, float z, float x0, float x1, float y = 0, float lean = 0) { var k = Kinds(names.Split(' ')); if (k.Count == 0) return; float x = x0; for (int n = 0; x < x1 && n < 90; n++) { string m = k[F() < .72f ? 0 : rnd.Next(k.Count)]; var b = Models.Get(m).bounds; float w = b.size.x * .985f; if (x + w > x1 + w * .5f) break; Model(m, new Vector3(x + w * .5f - b.center.x, y, z), F(-1, 1) * lean, 1); x += w; } }
        internal void One(string name, float x, float z, float turn = 0, float y = 0, float s = 1) { if (Models.Has(name)) Model(name, new Vector3(x, y, z), Face(name, turn), s); }
        /// <summary>Trees and bushes carry their leaves on the side towards the street, so they only turn a little.</summary>
        static float Face(string name, float turn) => (name.StartsWith("tree_") && name != "tree_bare") || name.StartsWith("bush") || name == "t0_oak" ? Mathf.DeltaAngle(0, turn) * .16f : turn;
        void Wires(float x0, float x1, float step, float z, float y) { if (!Models.Has("telegraph_pole")) return; var g = new Geo(6); float h = Models.Get("telegraph_pole").bounds.max.y - .45f; for (float x = x0; x < x1; x += step) { One("telegraph_pole", x, z, F(-2, 2), y); if (x + step < x1) for (int w = 0; w < 3; w++) g.Wire(new Vector3(x - .55f + w * .55f, h, z), new Vector3(x + step - .55f + w * .55f, h, z), .5f + .05f * w, .012f, K(.05f, .05f, .05f), 10); perch.Add(new Bounds(new Vector3(x + step * .5f, h - .52f, z), new Vector3(step * .35f, 0, 0))); } Put(g, "Wires", small); }

        // ---------- 0 Nether Wallop Lane: allotments, hedges, honey light
        bool LaneSet(Geo g, Geo v)
        {
            if (!Models.Has("t0_near") || !Models.Has("t0_mid")) return false; float W = Width; Color green = K(.20f, .30f, .06f, .6f), gold = K(.52f, .44f, .12f, .6f);
            v.Grass(new Vector3(-24, 0, Kerb + .1f), new Vector3(W + 30, 0, 7), 15000, .30f, green, K(.34f, .38f, .10f, .7f), InPlot); v.Grass(new Vector3(-30, 0, 7), new Vector3(W + 36, 0, 24), 9000, .46f, green, gold); v.Grass(new Vector3(-24, .1f, -15.4f), new Vector3(W + 24, .1f, -14), 2600, .36f, green, gold);
            Along("lawn_daisies dandelions grass_tall", -19, -26, W + 30, 2.6f, 0, 180, .8f, 2.6f);  Run("fence_garden fence_picket", 6.3f, -30, -3.6f, 0, 1); Run("fence_garden", 6.3f, W + 3.6f, W + 34, 0, 1); Run("fence_garden", 7.2f, -3.4f, W + 3.6f, 0, 1); Run("hedge", 8.4f, -32, W + 36);
            Along("cabbage_row bean_row", 10.0f, -26, W + 32, 3.5f, 0, 2, .9f, .1f); Along("bean_row sunflowers rhubarb hollyhocks", 11.7f, -26, W + 32, 3.3f, 0, 4, .9f, .2f); Along("water_butt wheel_planter scarecrow beehive bird_table flower_pots barrow", 9.2f, -24, W + 30, 7, 0, 20, .8f, .3f);
            Layer("t0_near", 15, -34, W + 40, 2.5f, 0, .6f); Along("tree_oak tree_birch", 23, -40, W + 48, 11, 0, 180, .9f, 3.5f, 0, 1.05f); Along("bush bush_flower", 19, -36, W + 42, 5.5f, 0, 180, .8f, 1.5f, 0, 1.3f);
            Layer("t0_mid", 36, -66, W + 72, 7, 0, 2.5f); Along("tree_poplar tree_oak t0_haystack", 48, -70, W + 76, 13, 0, 180, .85f, 5, 0, 1.15f); if (!Layer("t0_far", 100, -150, W + 160, -6, -1)) Hills(g, 120, 15, -1, K(.22f, .28f, .08f), .012f, 3.1f, .55f, K(.11f, .17f, .05f));
            Hills(g, 210, 36, 0, K(.24f, .29f, .13f), .0065f, 8.4f, .4f, K(.13f, .19f, .08f)); Hills(g, 380, 74, 0, K(.26f, .31f, .22f), .0035f, 5.2f);
            One("t0_oak", -15.5f, 3.5f, 20); One("bench_street", -8.8f, .6f, 6); One("dog_terrier", -7.4f, -.4f, -30); One("hedgehog", W + 6.4f, -2.6f, 50); One("robin", -5.1f, 6.3f, -40, 1.22f); One("crow", W + 7.8f, 6.3f, 20, 1.22f); One("nettles", W + 4.6f, 4.6f); One("dandelions", -4.6f, -1.2f); One("lawn_daisies", -7, -1.8f); One("lawn_daisies", W + 6.5f, -.8f, 40); One("noticeboard", -11.6f, -2.2f, 8);
            Along("nettles grass_tall bush_flower", 5.7f, -28, W + 32, 3.4f, 0, 180, .75f, .3f); Washing(W + 5, W + 12, 9.3f, 2.0f); Mover(0, new Vector3(-60, 0, 29), 5.5f, 26); return true;
        }
        // ---------- 1 Tanner's Row: wet slate, back yards, the town climbing the hill
        bool RowSet(Geo g, Geo v)
        {
            if (!Models.Has("t1_near") || !Models.Has("t1_mid")) return false; float W = Width;
            Layer("t1_near", 14.5f, -46, W + 50, .15f); Layer("t1_mid", 44, -80, W + 88, 3, 0, 2); Layer("t1_mid", 74, -104, W + 110, 5, 5, 2); if (!Layer("t1_far", 132, -190, W + 200, -8, 0)) Hills(g, 190, 40, 4, K(.13f, .15f, .13f), .006f, 2.2f, .3f, K(.08f, .10f, .08f)); Hills(g, 330, 84, 0, K(.16f, .19f, .21f), .0036f, 7.7f);
            v.Grass(new Vector3(-20, 0, 8.0f), new Vector3(W + 20, 0, 8.4f), 700, .26f, K(.13f, .20f, .05f, .6f), K(.28f, .29f, .10f, .6f)); v.Grass(new Vector3(-2.6f, 0, 4.4f), new Vector3(W + 2.6f, 0, 5.4f), 900, .4f, K(.13f, .20f, .05f, .6f), K(.30f, .29f, .11f, .6f));
            Run("wall_low", 7.6f, -34, -3.4f); Run("wall_low", 7.6f, W + 3.4f, W + 36); One("broken_wall", -4.2f, 6.2f, 6); One("broken_wall", W + 4.4f, 6.4f, 176); Wires(-34, W + 40, 17, 9.4f, 0); One("car_saloon", -13.5f, -5.3f); One("car_mini", W + 21.5f, -5.4f); One("tree_street", -17.5f, -.2f, 40); One("tree_street", W + 19, .3f, 200); One("bench_street", -9.4f, 1.0f, 4);
            One("dog_terrier", -11.2f, -2.9f, 25); One("milk_float", -26, -5.4f); Along("bin crate_stack oil_drum", 6.9f, -26, W + 30, 7.5f, 0, 60, .7f, .2f); Washing(-14, -5, 8.6f, 2.7f); Washing(W + 6, W + 15, 8.6f, 2.7f); One("ivy_patch", W + 9, 7.45f); Mover(1, new Vector3(-70, 0, 29.5f), 7, 24); return true;
        }
        // ---------- 2 Saltby-on-Sea: promenade, bulbs, the pier
        bool CoastSet(Geo g, Geo v)
        {
            if (!Models.Has("t2_near") || !Models.Has("prom_rail")) return false; float W = Width; const float rail = 12.1f; Run("prom_rail", rail, -48, W + 52);
            var bulbs = new[] { K(1, .35f, .22f), K(1, .78f, .30f), K(.35f, .85f, .75f), K(1, .92f, .72f) }; float px = float.NaN, top = Models.Has("prom_lamp") ? Models.Get("prom_lamp").bounds.max.y - .5f : 4; for (float x = -40; x < W + 48; x += 9.5f) { One("prom_lamp", x, rail - .5f); if (!float.IsNaN(px)) { Vector3 a = new Vector3(px, top, rail - .5f), b = new Vector3(x, top, rail - .5f); g.Wire(a, b, .8f, .010f, K(.08f, .08f, .08f)); for (int i = 1; i < 17; i++) { float t = i / 17f; g.Blob(Vector3.Lerp(a, b, t) + Vector3.down * (.8f * 4 * t * (1 - t) + .09f), new Vector3(.05f, .072f, .05f), bulbs[i % 4], 3, 0, 0, 5); } } px = x; }
            lamps.Add(Lamps.Add(new Vector3(-7, 4.4f, 10), new Color(1.8f, 1.1f, .6f), 12, true, true, root)); lamps.Add(Lamps.Add(new Vector3(W + 8, 4.4f, 10), new Color(1.8f, 1.1f, .6f), 12, true, true, root));
            Layer("t2_near", 8.6f, -44, W + 48, 3.5f, 0, .2f, 5.5f); Along("deckchair", 10.4f, -34, W + 40, 2.6f, 10, 24, .5f, .5f); One("donkey_sign", -5.6f, 4.6f, 10); One("bench_street", W + 5.6f, 10.6f); One("tree_pine_wind", -20, 2.4f, 0); One("tree_pine_wind", W + 24, 3, 25); One("car_saloon", W + 21.5f, -5.4f); One("gull", -4.4f, rail, -30, 1.12f); One("gull", -9.2f, 0, 40); One("gull", W + 4.1f, rail, 60, 1.12f);
            if (Models.Has("t2_mid")) { var b = Models.Get("t2_mid").bounds; Model("t2_mid", new Vector3(W * .5f + 9 + b.extents.x - b.center.x, -.55f, 58), 0, 1, true); } Along("t2_boat t2_buoy", 27, -46, W + 60, 24, 0, 30, .9f, 7, -.6f); Layer("t2_far", 230, -330, W + 330, -12, -.8f);
            v.Grass(new Vector3(-2.6f, 0, 4.6f), new Vector3(W + 2.6f, 0, 5.6f), 500, .4f, K(.30f, .34f, .14f, .6f), K(.55f, .50f, .25f, .6f)); Bunting(-6, W + 7, 7.0f, 6.4f); Mover(2, new Vector3(-150, -.4f, 120), 1.6f, 6); Mover(2, new Vector3(20, -.4f, 210), -1.1f, 5); return true;
        }
        // ---------- 3 Cold Ash Works: pipes, coal, steam
        bool WorksSet(Geo g, Geo v)
        {
            if (!Models.Has("t3_near") || !Models.Has("t3_mid")) return false; float W = Width; Color steel = K(.095f, .080f, .075f), conc = K(.36f, .32f, .28f);
            for (float x = -40; x < W + 44; x += 3) { g.Tube(new Vector3(x, 0, 7.6f), new Vector3(x, 2.5f, 7.6f), .05f, .05f, conc, 5); g.Tube(new Vector3(x, 2.5f, 7.6f), new Vector3(x, 2.85f, 7.25f), .05f, .05f, conc, 5); } for (int i = 0; i < 3; i++) g.Tube(new Vector3(-40, 2.55f + i * .12f, 7.55f - i * .11f), new Vector3(W + 44, 2.55f + i * .12f, 7.55f - i * .11f), .010f, .010f, steel, 4); for (float y = .2f; y < 2.5f; y += .29f) g.Tube(new Vector3(-40, y, 7.6f), new Vector3(W + 44, y, 7.6f), .006f, .006f, conc, 3);
            Layer("t3_near", 14, -46, W + 50, 1.5f, 0, .4f); Layer("t3_mid", 48, -96, W + 100, 5, 0, 3); Layer("t3_far", 155, -170, W + 180, 10, 0, 12); Hills(g, 280, 26, 0, K(.14f, .10f, .08f), .006f, 1.3f); foreach (var p in placed) if (p.Name == "t3_far") { smoke.Add(new Vector4(p.X - 17, 60, 155, 13)); smoke.Add(new Vector4(p.X + 17, 59, 155, 13)); } else if (p.Name == "t3_far_b") smoke.Add(new Vector4(p.X - 17, 87, 155, 6));
            Along("tree_bare", 5, -30, W + 34, 19, 0, 180, .9f, .8f); Along("oil_drum tyre_stack rubble_heap crate_stack gas_bottles pallet", 6.4f, -28, W + 32, 5.5f, 0, 60, .75f, .4f); Along("nettles", 7.0f, -30, W + 34, 4, 0, 180, .5f, .3f); One("crow", -7.6f, 7.4f, 30, 2.86f); One("crow", W + 9.4f, 7.4f, -40, 2.86f); One("fox_sit", -9.5f, 2.2f, 20);
            v.Grass(new Vector3(-30, 0, 5), new Vector3(W + 32, 0, 12), 5200, .46f, K(.20f, .15f, .07f, .6f), K(.42f, .29f, .14f, .6f), InPlot); lamps.Add(Lamps.Add(new Vector3(-9, 6.5f, 11), Sodium, 14, true, true, root)); lamps.Add(Lamps.Add(new Vector3(W + 9, 6.5f, 11), Sodium, 14, true, true, root)); if (Models.Has("t3_train")) Mover(3, new Vector3(-120, 6, 34), 4.5f, 30); return true;
        }
        // ---------- 4 The City: neon, lit desks, the last train
        bool CitySet(Geo g, Geo v)
        {
            if (!Models.Has("t4_near") || !Models.Has("t4_mid")) return false; float W = Width;
            Layer("t4_near", 18, -58, W + 62, .4f); Layer("t4_mid", 54, -112, W + 116, 5, 0, 5); Layer("t4_far", 140, -260, W + 270, -10); if (Models.Has("t4_line")) { Run("t4_line", 34, -100, W + 104); } if (Models.Has("t4_train")) Mover(4, new Vector3(-110, 8, 34), 15, 11);
            One("news_kiosk", -10.2f, 2.0f, 10); One("traffic_light", -6.0f, -3.9f, 0, .1f); One("traffic_light", W + 10.4f, -3.9f, 0, .1f); One("city_taxi", W + 20.5f, -5.4f); One("city_taxi", -17, -5.3f); One("tree_street", -15.2f, .4f, 70); One("tree_street", W + 21, 1.2f, 190); One("bench_street", -13, 1.6f, 4); Along("city_lamp", 11.4f, -40, W + 44, 15, 0, 0, 1, 0, .1f); One("steam_vent", -8.4f, -7.4f); One("steam_vent", W + 8.8f, 9.4f); vents.Add(new Vector3(-8.4f, .2f, -7.4f)); vents.Add(new Vector3(W + 8.8f, .2f, 9.4f)); Along("bin crate_stack", 7.0f, -24, W + 28, 8, 0, 60, .7f, .4f);
            lamps.Add(Lamps.Add(new Vector3(W + 14, 6.5f, 12.5f), new Color(2.2f, .28f, .62f), 13, true, true, root, .7f)); lamps.Add(Lamps.Add(new Vector3(-12, 4.4f, 12.6f), new Color(.25f, 1.6f, 1.9f), 10, true, true, root)); return true;
        }
        readonly List<Vector3> vents = new List<Vector3>();
        // ---------- 5, 6 the yard and the last evening
        bool EveningSet(Geo g, Geo v)
        {
            if (!Models.Has("t5_near") || !Models.Has("t5_mid")) return false; float W = Width; Color green = K(.18f, .27f, .06f, .6f), gold = K(.50f, .42f, .13f, .6f);
            if (Town == 5) { v.Grass(new Vector3(-30, 0, 6.6f), new Vector3(W + 32, 0, 7.5f), 2600, .4f, green, gold); v.Grass(new Vector3(-30, 0, -3), new Vector3(W + 32, 0, 6), 900, .22f, green, gold); } else v.Grass(new Vector3(-26, 0, -14), new Vector3(W + 28, 0, 9), 15000, .34f, green, gold, (x, z) => z > Kerb - 1 && z < 3 && x > -3 && x < W + 3 || z < -5.5f && z > -9.5f); v.Grass(new Vector3(-40, 0, 9), new Vector3(W + 42, 0, 30), 9000, .5f, green, gold);
            Run("finale_fence fence_picket", 9.6f, -34, W + 36); Along("bush bush_flower hollyhocks sunflowers", 10.6f, -32, W + 36, 4.2f, 0, 180, .8f, .4f); Along("tree_oak tree_birch tree_poplar", 17.5f, -42, W + 48, 12, 0, 180, .9f, 2.5f); Layer("t5_near", 26, -70, W + 76, 5, 0, 1.5f); Along("tree_oak tree_poplar", 38, -60, W + 66, 14, 0, 180, .9f, 4, 0, 1.1f); Layer("t5_mid", 58, -100, W + 106, 4, 0, 3); Layer("t5_far", 150, -260, W + 270, -10, -1); Hills(g, 240, 16, 0, K(.19f, .23f, .14f), .006f, 6.1f); Hills(g, 400, 66, 0, K(.22f, .26f, .23f), .0036f, 9.3f); return true;
        }
    }
}
