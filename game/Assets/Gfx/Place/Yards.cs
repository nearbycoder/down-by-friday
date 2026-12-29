// The yard at dusk, and the plot where the last building goes up.
using System.Collections.Generic;
using DBF.Rules;
using DBF.Sim;
using UnityEngine;

namespace DBF.Game
{
    /// <summary>Six places to spend money, in a row under one warm lamp. StationCam/StationLook are for the camera; Refresh after a purchase.</summary>
    public sealed class YardPlace : MonoBehaviour
    {
        IGame game; Place set; Transform root, stock; readonly List<Lamps.One> lamps = new List<Lamps.One>(); Transform goose, gooseHead; float t; Lamps.One reading; Station? near;
        // left to right as in Station: ball, chain, engine, boom, crew, sorting
        static readonly float[] X = { -15.4f, -10.4f, -5.7f, .2f, 6.6f, 19.6f }, W = { 5.2f, 4.4f, 4.6f, 6.4f, 5.4f, 6.4f }; const float Shelf = 12.9f, Mid = 2.3f;
        public Vector3 At(Station s) => new Vector3(X[(int)s], 0, 0);
        public Vector3 StationCam(Station? s) { near = s; if (s == null) return new Vector3(Mid, 6.0f, -58 * Wide()); int i = (int)s.Value; return new Vector3(X[i] - .7f, 2.7f, -(W[i] * 2.45f + 3.4f) * Mathf.Lerp(1, Wide(), .8f)); }
        public Vector3 StationLook(Station? s) { if (s == null) return new Vector3(Mid, 3.9f, 0); int i = (int)s.Value; return new Vector3(X[i], 1.35f, .4f); }
        static float Wide() { var c = Camera.main; float a = c ? c.aspect : 1.78f; return a >= 1.6f ? 1 : Mathf.Min(2.1f, 1.6f / a); }
        void OnEnable() { foreach (var l in lamps) l.On = true; if (stock) Refresh(); } void OnDisable() { foreach (var l in lamps) l.On = false; }
        void OnDestroy() { foreach (var l in lamps) Lamps.Remove(l); }
        static Color K(float r, float g, float b, float a = 0) => new Color(r, g, b, a);

        public void Build(IGame g)
        {
            game = g; set = new GameObject("Yard set").AddComponent<Place>(); set.transform.SetParent(transform, false); set.Build(5, new JobDef { Town = 5, Weather = 2 }, 6); root = new GameObject("Yard").transform; root.SetParent(transform, false); stock = new GameObject("Stock").transform; stock.SetParent(root, false);
            bool real = Models.Has("yard_rack") && Models.Has("crew_hut") && Models.Has("yard_wall"); if (real) Furnish(); else Rough();
            void L(Vector3 p, Color c, float reach, float air = 1, float flick = 0) { var l = Lamps.Add(p, c, reach, false, true, root, flick, air); l.Air = air; lamps.Add(l); }
            L(new Vector3(real ? 3.0f : .3f, real ? 4.9f : 5.2f, .9f), new Color(3.2f, 1.75f, .72f), 16, 2.2f); L(new Vector3(X[4] + .3f, 1.9f, .9f), new Color(2.1f, 1.1f, .42f), 7); L(new Vector3(X[0], 3.6f, -.6f), new Color(1.5f, .85f, .38f), 7); L(new Vector3(X[5], 3.0f, .4f), new Color(1.6f, .95f, .46f), 8); L(new Vector3(Shelf, 2.7f, .2f), new Color(1.7f, 1.0f, .5f), 7); L(new Vector3(X[2], 3.3f, -.4f), new Color(1.3f, .75f, .34f), 6);
            // the crane, home for the night: in front, engine ticking as it cools, the boom let down
            var crane = new Vector3(-6.6f, .11f, -19.5f); set.Model("crane_tracks", crane); set.Model("crane_house", crane + Vector3.up * 1.1f); set.Model("crane_counterweight", crane + Vector3.up * 1.1f); for (int i = 0; i < 5; i++) set.Model(i == 0 ? "boom_base" : i == 4 ? "boom_tip" : "boom_mid", crane + new Vector3(1.2f, 2.0f, 0) + Quaternion.Euler(0, 0, 2.2f) * new Vector3(i * 3, 0, 0), 0).transform.localRotation = Quaternion.Euler(0, 0, 2.2f);
            L(new Vector3(-3.2f, 4.6f, -23), new Color(2.6f, 1.45f, .62f), 13, .8f); set.One("cone", -10.4f, -20.5f, 20, .11f); set.One("cone", 1.0f, -21.5f, 50, .11f); set.One("oil_drum", -10.9f, -17.5f, 10, .11f);  if (!real) set.Model("skip", new Vector3(X[5] - 1.7f, 0, .9f), 8); else set.One("skip", 24.6f, -1.6f, 8); set.Model("lorry", new Vector3(31.5f, 0, 2), 0); set.Model("radio", new Vector3(X[2] + 1.6f, .98f, .3f), -14); set.Model("mug", new Vector3(X[1] + 1.4f, .98f, .1f), 40); set.Model("tea_urn", new Vector3(X[4] + 2.7f, .1f, .9f)); set.Model("hivis_peg", new Vector3(X[4] - .8f, 1.5f, 1.6f)); set.Model("cat_sit", new Vector3(X[5] + 2.7f, 0, -1.2f), 20); goose = Goose(new Vector3(X[4] + 1.0f, 0, -1.3f)); Refresh();
        }
        // everything that stands about in the yard for good
        void Furnish()
        {
            set.Run("yard_wall", 7.6f, -26, -2.4f); set.Run("yard_wall", 7.6f, 4.6f, 32); set.One("yard_gate", 1.1f, 7.5f); set.One("yard_office", -21.2f, 4.6f); set.One("yard_rack", X[0], .7f); set.One("yard_spool", X[1], .8f); set.One("yard_bench", X[2], .8f); set.One("yard_trestle", X[3], .8f); set.One("crew_hut", X[4], 2.8f); set.One("yard_shelf", Shelf, 1.9f); set.One("yard_sorting", X[5], 2.4f);
            set.One("yard_lamp", 3.4f, 2.4f); set.One("yard_brazier", 9.9f, -1.5f); set.One("dog_kennel_goose", 9.6f, .9f, -8); set.One("tea_table", X[4] + 1.4f, -.9f, 6); set.One("scrap_heap", 25.4f, 2.6f); set.One("old_crane_boom", -21, 1.0f, 4); set.One("tyre_stack", -12.9f, 3.4f); set.One("oil_drum", -12.2f, 2.5f, 40); set.One("gas_bottles", -3.1f, 2.3f, 12); set.One("ladder_lean", -16.8f, 7.1f); set.One("crate_stack", -8.1f, 3.6f, 20); set.One("plank_pile", -7.2f, 5.6f); set.One("brick_pile", 15.7f, 3.4f, 14); set.One("tool_chest", -3.4f, .2f, -16); set.One("workbench_small", -13.6f, 5.6f); set.One("washing_line_hivis", X[4] - .4f, 6.2f); set.One("bench_street", X[4] - 1.6f, -.5f, -6); set.One("flower_pots", X[4] - 2.5f, .9f); set.One("pallet_empty", 23, -.8f, 24); set.One("nettles", -19.2f, 6.6f); set.One("nettles", 28, 6.8f, 60); set.One("ivy_patch", 21, 7.35f); set.One("sunflowers", 15.4f, 6.6f); set.One("van_halloran", -27, -.6f, 6); set.One("noticeboard", 4.2f, .9f, -10);
        }
        // the same yard from plain shapes, until the models are there
        void Rough()
        {
            var geo = new Geo(21); Color wood = K(.20f, .145f, .10f), tin = K(.15f, .20f, .21f), brick = K(.27f, .125f, .085f), iron = K(.07f, .075f, .08f);
            // the shed along the back: brick to the waist, tin above, a sawtooth roof, one big door open
            geo.Box(new Vector3(-6, 0, 6.4f), new Vector3(27, 1.3f, .4f), brick); for (int i = 0; i < 90; i++) geo.Box(new Vector3(-19.4f + i * .3f, 1.3f, 6.35f + (i % 2) * .05f), new Vector3(.29f, 3.5f, .08f), Geo.Mul(tin, geo.F(.8f, 1.15f))); for (int i = 0; i < 6; i++) { float x = -17.2f + i * 4.5f; geo.Quad(new Vector3(x - 2.25f, 4.8f, 4.9f), new Vector3(x - 2.25f, 6.3f, 9.5f), new Vector3(x + 2.25f, 6.3f, 9.5f), new Vector3(x + 2.25f, 4.8f, 4.9f), Geo.Mul(K(.13f, .14f, .16f), geo.F(.8f, 1.2f))); geo.Box(new Vector3(x + 2.25f, 0, 6.1f), new Vector3(.22f, 4.8f, .22f), wood); if (i % 2 == 1) geo.Box(new Vector3(x, 2.3f, 6.22f), new Vector3(2.4f, 1.3f, .06f), wood, new Vector2(4, 1)); }
            // benches, a rack for the balls, the hut
            geo.Box(new Vector3(X[0], .55f, .6f), new Vector3(5.2f, .16f, 1.3f), wood); geo.Box(new Vector3(X[0], 2.05f, 1.1f), new Vector3(5.2f, .14f, .5f), wood); foreach (float o in new[] { -2.5f, 0, 2.5f }) geo.Box(new Vector3(X[0] + o, 0, 1.1f), new Vector3(.18f, 2.9f, .2f), wood); Bench(geo, X[1], 3.6f, wood); Bench(geo, X[2], 3.8f, wood); foreach (float o in new[] { -2.3f, 0, 2.3f }) { geo.Box(new Vector3(X[3] + o, 0, .7f), new Vector3(.3f, .5f, 1.5f), wood); }
            if (!set.Model("crew_hut", new Vector3(X[4] + .5f, 0, 2.6f))) { float x = X[4] + .5f; geo.Box(new Vector3(x, .25f, 2.9f), new Vector3(5, 2.6f, 2.4f), K(.16f, .27f, .23f), new Vector2(3, 1)); geo.Roof(new Vector3(x, 2.85f, 2.9f), 5, 2.4f, .7f, K(.12f, .12f, .13f), K(.16f, .27f, .23f), .25f); geo.Box(new Vector3(x + 1.5f, .25f, 1.66f), new Vector3(.9f, 2.0f, .06f), K(.42f, .30f, .12f)); geo.Box(new Vector3(x + 1.5f, 0, 1.3f), new Vector3(1.1f, .22f, .6f), wood); geo.Tube(new Vector3(x - 1.8f, 3.2f, 2.9f), new Vector3(x - 1.8f, 4.3f, 2.9f), .09f, .09f, iron, 8); }
            // the shelf of what was found
            for (int r = 0; r < 3; r++) geo.Box(new Vector3(Shelf, .55f + r * 1.15f, 1.5f), new Vector3(2.6f, .09f, .75f), wood); foreach (float o in new[] { -1.3f, 1.3f }) geo.Box(new Vector3(Shelf + o, 0, 1.6f), new Vector3(.1f, 3.6f, .7f), wood); geo.Box(new Vector3(Shelf, 0, 1.95f), new Vector3(2.7f, 3.6f, .06f), Geo.Mul(wood, .6f));
            // the sorting shed
            geo.Box(new Vector3(X[5], 0, 3.2f), new Vector3(7, 3.4f, .2f), Geo.Mul(tin, .8f)); geo.Quad(new Vector3(X[5] - 3.8f, 3.3f, -.3f), new Vector3(X[5] - 3.8f, 4.1f, 3.5f), new Vector3(X[5] + 3.8f, 4.1f, 3.5f), new Vector3(X[5] + 3.8f, 3.3f, -.3f), tin); foreach (float o in new[] { -3.5f, 3.5f }) geo.Box(new Vector3(X[5] + o, 0, -.1f), new Vector3(.18f, 3.3f, .18f), wood);
            // the lamp post everything gathers round
            geo.Tube(new Vector3(1.2f, 0, 2.6f), new Vector3(1.2f, 5.6f, 2.6f), .10f, .07f, iron, 8); geo.Tube(new Vector3(1.2f, 5.5f, 2.6f), new Vector3(.3f, 5.9f, 1.4f), .05f, .04f, iron, 6); geo.Tube(new Vector3(.3f, 5.55f, 1.4f), new Vector3(.3f, 5.9f, 1.4f), .42f, .07f, K(.16f, .25f, .22f), 12); geo.Blob(new Vector3(.3f, 5.5f, 1.4f), Vector3.one * .14f, K(1, .85f, .6f), 4, 0, 0, 12); geo.Wire(new Vector3(1.2f, 5.4f, 2.6f), new Vector3(X[4] - 1.8f, 3.4f, 2.5f), .7f, .014f, iron); set.Put(geo, "Yard sheds", set.small);
        }
        static void Bench(Geo g, float x, float w, Color c) { g.Box(new Vector3(x, .86f, .4f), new Vector3(w, .12f, 1.1f), c); foreach (float o in new[] { -w * .46f, w * .46f }) { g.Box(new Vector3(x + o, 0, .05f), new Vector3(.14f, .86f, .14f), c); g.Box(new Vector3(x + o, 0, .8f), new Vector3(.14f, .86f, .14f), c); } g.Box(new Vector3(x, .28f, .45f), new Vector3(w * .9f, .07f, .8f), Geo.Mul(c, .8f)); g.Box(new Vector3(x, 1.5f, .95f), new Vector3(w, 1.1f, .06f), Geo.Mul(c, .75f)); }
        Transform Goose(Vector3 at) { if (Models.Has("goose_body")) { var o = set.Model("goose_body", at + Vector3.up * .45f, 0, 1.3f); if (Models.Has("goose_head")) { var h = set.Model("goose_head", at, 0, 1); h.transform.SetParent(o.transform, false); h.transform.localPosition = new Vector3(.22f, .16f, 0); h.transform.localScale = Vector3.one; gooseHead = h.transform; } return o.transform; } var a = set.Model("goose_all", at, 0, 1.3f); return a ? a.transform : null; }
        // the shop names things in its own way; these are the nearest models that exist
        static readonly Dictionary<string, string[]> alias = new Dictionary<string, string[]> { ["ball_spiked"] = new[] { "ball_spikes", "ball_iron" }, ["ball_two"] = new[] { "ball_iron" }, ["chain_spool"] = new[] { "winch_drum", "chain_link" }, ["winch"] = new[] { "winch_drum" }, ["slip_hook"] = new[] { "hook" }, ["bungee"] = new[] { "winch_drum" }, ["bar"] = new[] { "shackle" }, ["chain_saw"] = new[] { "shackle" }, ["chain_anchor"] = new[] { "shackle" }, ["tracks"] = new[] { "crane_tracks" }, ["engine"] = new[] { "flywheel" }, ["boom_section"] = new[] { "boom_mid" }, ["floodlight"] = new[] { "floodlight" }, ["hi_vis"] = new[] { "hivis_peg" }, ["binoculars"] = new[] { "camera_tripod" }, ["camera"] = new[] { "camera_tripod" }, ["dynamite_box"] = new[] { "dynamite", "crate" }, ["brick_stack"] = new[] { "pallet" }, ["road_sweeper"] = new[] { "broom" } };
        static string Find(string icon) { if (Models.Has(icon)) return icon; if (alias.TryGetValue(icon ?? "", out var a)) foreach (var n in a) if (Models.Has(n)) return n; return null; }
        /// <summary>Puts out what is owned and what is for sale (a little further back, unlit), and the shelf.</summary>
        public void Refresh()
        {
            if (game == null || !stock) return; for (int i = stock.childCount - 1; i >= 0; i--) { if (Application.isPlaying) Destroy(stock.GetChild(i).gameObject); else DestroyImmediate(stock.GetChild(i).gameObject); } var r = game.Rules; var n = new int[6]; var had = new HashSet<string>();
            foreach (var u in r.Upgrades) { bool owned = r.Has(u.Id); if (!owned && !r.CanSee(u)) continue; int s = (int)u.Station; if (s > 5 || n[s] >= 6) continue; string m = Find(u.Icon); if (m == null || !had.Add(s + m + (owned ? "" : "+"))) continue; int k = n[s]++; Show(m, s, k); }
            bool wide = Models.Has("yard_shelf"); int j = 0; foreach (var k in r.S.Keepsakes) { var me = Models.Get(k); if (!me || j >= (wide ? 24 : 12)) continue; var b = me.bounds; float f = wide ? Mathf.Min(.82f / Mathf.Max(b.size.x, .01f), .56f / Mathf.Max(b.size.y, .01f), 1) : Mathf.Min(.72f / Mathf.Max(b.size.x, .01f), .95f / Mathf.Max(b.size.y, .01f), 1); var at = wide ? new Vector3(Shelf - 2.55f + j % 6 * 1.02f, new[] { 1.05f, 1.75f, .35f, 2.45f }[j / 6], 1.75f) : new Vector3(Shelf - .9f + j % 4 * .62f, .64f + j / 4 * 1.15f, 1.35f); var o = set.Model(k, at, wide ? j * 37 % 24 - 12 : 0, f); if (!o) continue; o.transform.SetParent(stock, true); o.transform.position = at + Vector3.up * (-b.min.y * f); j++; }
        }
        void Show(string model, int s, int k)
        {
            var b = Models.Get(model).bounds; float room = s == 3 ? 5.6f : s == 5 ? 1.7f : 1.25f; float f = Mathf.Min(room / Mathf.Max(b.size.x, .01f), (s == 0 ? 1.15f : 1.35f) / Mathf.Max(b.size.y, .01f), model.StartsWith("ball") ? .62f : 1); Vector3 at = s switch { 0 => new Vector3(X[0] - 1.65f + k % 3 * 1.65f, k < 3 ? .68f : 1.58f, .55f + (k < 3 ? 0 : .5f)), 3 => new Vector3(X[3] - (b.center.x * f), .5f + k * .62f, .6f), 4 => new Vector3(X[4] - 1.6f + k * 1.15f, 0, -.7f - k % 2 * .5f), 5 => new Vector3(X[5] - 2.4f + k * 1.25f, 0, -1.4f - k % 2 * .4f), _ => new Vector3(X[s] - 1.45f + k % 3 * 1.4f, k < 3 ? .98f : .35f, .35f) }; var o = set.Model(model, at, s == 3 ? 0 : -12 + k * 9, f); if (!o) return; o.transform.SetParent(stock, true); o.transform.position = at + Vector3.up * (-b.min.y * f);
        }
        public void Tick(float dt, Camera cam)
        {
            if (!set) return; t += dt; set.Tick(dt, null, cam); if (goose) { goose.localRotation = Quaternion.Euler(0, Mathf.Sin(t * .23f) > .3f ? 180 : 0, Mathf.Sin(t * 1.3f) * 1.5f); if (gooseHead) gooseHead.localRotation = Quaternion.Euler(0, Mathf.Round(Mathf.PerlinNoise(t * .35f, 2) * 4) * 18 - 36, Mathf.Sin(t * .9f) * 6); }
            if (Fx.Main && Random.value < dt * 1.3f) Fx.Main.Puffer(new Vector3(X[4] - 1.3f, 4.4f, 2.9f), new Vector3(.2f, .7f, 0), new Color(.45f, .44f, .44f), .12f, .9f, .22f, 5, false, 0, .1f);
        }
    }

    /// <summary>Open ground on the clearest evening of the year. The crane carries a hook now, and the house goes up a piece at a time.</summary>
    public sealed class FinalePlace : MonoBehaviour
    {
        IGame game; Place set; Transform root, load, hook, crane, boom; Material mat; readonly List<Lamps.One> lamps = new List<Lamps.One>(); float t, glow; int shown; string loaded = ""; Mesh link; readonly Matrix4x4[] links = new Matrix4x4[200]; Vector3 drop; float settle; Transform last; Vector3 lastAt;
        public Vector3 Look => new Vector3(3.4f, 4.1f, 0);
        public Vector3 Eye(float aspect) { float half = Mathf.Max(6.6f, 11.6f / Mathf.Max(aspect, .4f)); return new Vector3(3.4f, 5.3f, -half / Mathf.Tan(11 * Mathf.Deg2Rad)); }
        void OnEnable() { foreach (var l in lamps) l.On = true; } void OnDisable() { foreach (var l in lamps) l.On = false; } void OnDestroy() { foreach (var l in lamps) Lamps.Remove(l); }
        public void Build(IGame g)
        {
            game = g; mat = Surfaces.Model; set = new GameObject("Evening").AddComponent<Place>(); set.transform.SetParent(transform, false); set.Build(6, new JobDef { Town = 6, Weather = 0 }, 7); root = new GameObject("House").transform; root.SetParent(transform, false); link = Models.Get("chain_link");
            crane = new GameObject("Crane").transform; crane.SetParent(transform, false); CraneView.Part("crane_tracks", crane, mat); CraneView.Part("crane_house", crane, mat, new Vector3(0, 1.1f, 0)); boom = new GameObject("Boom").transform; boom.SetParent(crane, false); boom.localPosition = new Vector3(1.2f, 2.0f, 0); for (int i = 0; i < 5; i++) CraneView.Part(i == 0 ? "boom_base" : i == 4 ? "boom_tip" : "boom_mid", boom, mat, new Vector3(i * 3, 0, 0)); hook = CraneView.Part("hook", transform, mat); load = new GameObject("Load").transform; load.SetParent(transform, false);
            if (g is { Rules: GameRules r }) for (int i = 0; i < r.S.FinalePieces && i < r.FinaleTotal; i++) Stand(r.FinaleAt(i));
        }
        Transform Piece(FinalePiece p, Transform parent)
        {
            string m = p.Prop; var me = Models.Get(m); if (me) { var o = CraneView.Part(m, parent, mat); if (p.AlsoProp != "" && Models.Has(p.AlsoProp)) CraneView.Part(p.AlsoProp, o, mat, new Vector3(p.AlsoX - p.X, p.AlsoY - p.Y, p.AlsoZ - p.Z)); return o; }
            // nothing modelled: a plain honest box of the right stuff, so that the evening still works
            var g = new Geo(p.Id.Length); Color c = p.Id switch { "roof" => new Color(.13f, .14f, .17f), "tree" => new Color(.16f, .25f, .06f), "floor" => new Color(.36f, .24f, .13f), "door" => new Color(.10f, .27f, .24f), "foundation" => new Color(.30f, .28f, .26f), _ => new Color(.36f, .165f, .10f) }; if (p.Id == "roof") g.Roof(new Vector3(0, -p.H * .5f, 0), p.W, 4.2f, p.H, c, c); else if (p.Id == "tree") g.Tree(new Vector3(0, -p.H * .5f, 0), p.H, c, 420); else if (p.Id == "walls") { g.Box(new Vector3(0, -p.H * .5f, 1.9f), new Vector3(p.W, p.H, .25f), new Color(.52f, .44f, .30f)); foreach (float s in new[] { -1f, 1f }) g.Box(new Vector3(s * (p.W * .5f - .15f), -p.H * .5f, 0), new Vector3(.3f, p.H, 4), c); } else g.Box(new Vector3(0, -p.H * .5f, 0), new Vector3(p.W, p.H, p.Id is "foundation" or "floor" ? 4 : .4f), c); var q = set.Put(g, p.Id, set.small); q.transform.SetParent(parent, false); q.transform.localPosition = Vector3.zero; return q.transform;
        }
        void Stand(FinalePiece p) { if (p == null) return; var o = Piece(p, root); o.localPosition = lastAt = new Vector3(p.X, p.Y, p.Z); last = o; settle = 1; shown++; if (p.Id == "lamp") { lamps.Add(Lamps.Add(new Vector3(p.X, p.Y, p.Z - .5f), new Color(3f, 1.7f, .75f), 8, false, true, transform, 0, 1.5f)); } if (p.Id == "chimney") smoking = new Vector3(p.X, p.Y + p.H * .5f + .1f, 0); }
        Vector3 smoking;
        /// <summary>The piece on the hook has been set down.</summary>
        public void Placed(FinalePiece p) { Stand(p); for (int i = load.childCount - 1; i >= 0; i--) Destroy(load.GetChild(i).gameObject); loaded = ""; if (Fx.Main && p != null) { Fx.Main.Dust(new Vector3(p.X, p.Y - p.H * .5f, -1), new Color(.62f, .52f, .40f), 1.1f, .5f, Vector3.zero, 10, p.W * .4f); if (p.Id == "tree") Fx.Main.Paper(new Vector3(p.X, p.Y + 1, 0), 8); } }
        public void Tick(float dt, Camera cam, FinalePiece next, float x, float v, float hold01)
        {
            if (!set) return; t += dt; set.Tick(dt, null, cam); if (settle > 0 && last) { settle = Mathf.Max(0, settle - dt * 2.2f); last.localPosition = lastAt + Vector3.up * (.10f * settle * Mathf.Abs(Mathf.Sin(settle * 9))); } if (smoking.y > 0 && Fx.Main && smoking.y > 0 && Random.value < dt * 1.6f) Fx.Main.Puffer(smoking, new Vector3(.25f, .8f, 0), new Color(.62f, .60f, .60f), .14f, 1.3f, .22f, 6, false, 0, .1f);
            bool on = next != null; hook.gameObject.SetActive(on); if (on && loaded != next.Id) { for (int i = load.childCount - 1; i >= 0; i--) Destroy(load.GetChild(i).gameObject); Piece(next, load); loaded = next.Id; } float top = 13.2f, px = on ? x : 10; float hangY = on ? Mathf.Lerp(next.Y + 3.1f, next.Y, Mathf.SmoothStep(0, 1, hold01)) : 9; float sw = Mathf.Clamp(-v * 1.7f, -16, 16) * (1 - hold01 * .8f); float hy = hangY + (on ? next.H * .5f + .55f : 0);
            var tip = new Vector3(px + Mathf.Clamp(v * .1f, -1, 1), top, 0); var at = new Vector3(px, hy, 0); hook.SetPositionAndRotation(at, Quaternion.Euler(0, 0, sw)); load.SetPositionAndRotation(at + Quaternion.Euler(0, 0, sw) * new Vector3(0, hangY - hy, 0), Quaternion.Euler(0, 0, sw * .7f)); if (link) { var prev = tip; int n = Mathf.Min(190, Mathf.CeilToInt((top - hy) / .19f)); for (int i = 0; i < n; i++) { var q = Vector3.Lerp(tip, at, (i + 1f) / n); links[i] = Matrix4x4.TRS((q + prev) * .5f, Quaternion.LookRotation(Vector3.forward, prev - q) * Quaternion.Euler(0, i % 2 * 90 + 45, 0), Vector3.one); prev = q; } if (n > 0) Graphics.RenderMeshInstanced(new RenderParams(mat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true, worldBounds = new Bounds(Vector3.zero, Vector3.one * 500) }, link, 0, links, n); }
            // the crane stands behind and to the left and reaches over
            crane.position = new Vector3(Mathf.Clamp(px - 9.5f, -16, 4), 0, 6.5f); var hinge = crane.position + new Vector3(1.2f, 2.0f, 0); var d = tip - hinge; boom.position = hinge; boom.rotation = Quaternion.LookRotation(Vector3.Cross(d, Vector3.up).normalized, Vector3.Cross(Vector3.Cross(d, Vector3.up), d).normalized); boom.localScale = new Vector3(d.magnitude / 15, 1, 1);
        }
    }
}
