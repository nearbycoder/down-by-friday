using System;
using System.IO;
using System.Linq;
using DBF.Game;
using DBF.Sim;
using Kit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DBF.EditorTools
{
    /// <summary>Pictures of buildings without playing the game. tools/lab.sh DBF.EditorTools.GfxLab.Shots -out dir [-id endhouse] [-hour 17.6] [-steps 0,200] [-near x,y,height] [-wet 1] [-pairs 1] [-tier 3] [-w 1600 -h 900]</summary>
    public static class GfxLab
    {
        static string[] line = new string[0];
        static string Arg(string n, string d = null) { int k = Array.IndexOf(line, n); if (k >= 0 && k + 1 < line.Length) return line[k + 1]; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
        static float Num(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        static string Repo => Directory.Exists(Application.dataPath + "/../../models") ? Path.GetFullPath(Application.dataPath + "/../..") : Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(Arg("-out", "."))));

        /// <summary>One run, many pictures: every line of plan.txt beside the output folder is another set of arguments.</summary>
        public static void Shots() { var plan = Path.GetFullPath(Arg("-out", "gfxlab")) + "/../plan.txt"; if (!File.Exists(plan)) { One(); return; } foreach (var l in File.ReadAllLines(plan)) { if (l.Trim().Length == 0 || l[0] == '#') continue; line = l.Split(' ', StringSplitOptions.RemoveEmptyEntries); try { One(); } catch (Exception e) { Debug.LogException(e); } } line = new string[0]; }
        static void One()
        {
            string dir = Path.GetFullPath(Arg("-out", "gfxlab")); Directory.CreateDirectory(dir); int w = int.Parse(Arg("-w", "1600")), h = int.Parse(Arg("-h", "900")); float hour = Num(Arg("-hour", "17.3")); Textures(Arg("-tex"));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Gfx.Bind(); QualitySettings.SetQualityLevel(int.Parse(Arg("-tier", "3")), true); Gfx.Tier = (Tier)QualitySettings.GetQualityLevel(); Lab.Push(null); Surfaces.Bind(); foreach (var s in new[] { Resources.Load<Shader>("DBFWorld") }) if (ShaderUtil.ShaderHasError(s)) foreach (var m in ShaderUtil.GetShaderMessages(s)) Debug.LogError($"SHADER {m.severity} {m.file}:{m.line} {m.message}");
            foreach (var id in Arg("-id", "tower").Split(','))
            {
                var bp = id == "tower" ? Tower() : Blueprints.Build(id, 3); var site = new Site(bp, new CraneSpec { TipHeight = Mathf.Max(8, bp.Height + 3), ChainMax = 9, BallRadius = .8f, BallMass = 4 }, 3); var root = new GameObject("lab " + id); var view = new GameObject("site").AddComponent<SiteView>(); view.transform.SetParent(root.transform); view.Bind(site);
                var sky = Sky.Make(hour, 205 - 50); sky.transform.SetParent(root.transform); sky.Yaw = Num(Arg("-yaw", "215")); sky.Noon = 50; sky.Apply(); Gfx.Fog(.0035f, 18, 0, .9f); Gfx.ShadowSoftness = .09f; Shader.SetGlobalFloat("_Wet", Num(Arg("-wet", "0"))); view.Spotter = Arg("-spot") != null;
                foreach (var (n, over) in VolumeManager.instance == null ? new (string, bool)[0] : new[] { ("shadow", true) }) Shadows(root.transform);
                Ground(root.transform, float.Parse(Arg("-wet", "0")) > 0); var cam = new GameObject("eye").AddComponent<Camera>(); cam.transform.SetParent(root.transform); cam.fieldOfView = CameraRig.Fov; cam.nearClipPlane = 1; cam.farClipPlane = 900; cam.clearFlags = CameraClearFlags.Skybox; Gfx.Use(cam); Gfx.Grade(Gfx.Look.Default); cam.aspect = w / (float)h;
                float top = bp.Height, half = Mathf.Max(top * .5f / .80f, (bp.Width * .5f + 3) / cam.aspect), d = half / Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad); Vector3 at = new Vector3(bp.Width * .5f, half * .80f, 0); var near = Arg("-near"); if (near != null) { var q = near.Split(',').Select(Num).ToArray(); at = new Vector3(q[0], q[1], 0); half = q[2] * .5f; d = half / Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad); }
                cam.transform.position = at + new Vector3(0, d * .035f + .4f, -d - 2); cam.transform.LookAt(at); int done = 0; var hit = Arg("-hit", "0.5"); 
                foreach (var st in Arg("-steps", "0").Split(','))
                {
                    int to = int.Parse(st); while (done < to) { var c = new CraneInput { HasTarget = true, TargetX = bp.Width * Num(hit) + Mathf.Sin(done * .034f) * (bp.Width * .5f + 5), TargetY = 0 }; view.Before(); site.Step(c); site.ClearEvents(); done++; }
                    view.Eye = cam; view.Draw(1f); var file = $"{dir}/{id}-{to}{Arg("-tag", "")}.png"; if (Arg("-pairs") != null) Pairs(cam, view, dir, w, h); else Save(cam, file, w, h); Debug.Log($"LAB {file} pieces {view.Drawn} blocks {site.BlockCount} rooms {site.RoomCount} down {site.Down:0.00} baked surfaces {Surfaces.Baked}");
                }
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
        static void Pairs(Camera cam, SiteView view, string dir, int w, int h) { for (int i = 0; i < 12; i++) { var l = Enumerable.Repeat(true, 12).ToArray(); if (i == 0) { Lab.Push(l); view.Draw(1f); Save(cam, dir + "/all-on.jpg", w, h); } l[i] = false; Lab.Push(l); Gfx.Set((Technique)i, false); view.Draw(1f); Save(cam, $"{dir}/{i + 1:00}-off.jpg", w, h); Gfx.Set((Technique)i, true); } Lab.Push(null); }

        static void Save(Camera c, string path, int w, int h)
        {
            c.aspect = w / (float)h; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create(); var rq = new RenderPipeline.StandardRequest { destination = rt }; if (RenderPipeline.SupportsRenderRequest(c, rq)) RenderPipeline.SubmitRenderRequest(c, rq); else { c.targetTexture = rt; c.Render(); c.targetTexture = null; }
            var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old; File.WriteAllBytes(path, path.EndsWith(".jpg") ? t.EncodeToJPG(92) : t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); Debug.Log("SHOT " + path);
        }
        static void Shadows(Transform under)
        {
            var g = new GameObject("shadow range"); g.transform.SetParent(under); var v = g.AddComponent<Volume>(); v.isGlobal = true; v.priority = 50; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p; var s = p.Add<ShadowsVolumeOverride>(true); s.maxShadowDistance.Override(140); s.cascadeCount.Override(2); s.cascadeSplit0.Override(.5f); s.lastCascadeBorder.Override(.1f);
        }
        static void Ground(Transform under, bool wet)
        {
            var m = new Material(Surfaces.Block) { enableInstancing = true }; void Slab(Vector3 at, Vector3 half, int layer, Color c, int kind = 0) { var g = new GameObject("slab"); g.transform.SetParent(under); g.transform.position = at; g.AddComponent<MeshFilter>().sharedMesh = PieceMesh.Plain; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; var b = new MaterialPropertyBlock(); b.SetVector("_Size", new Vector4(half.x, half.y, half.z, layer)); b.SetVector("_Rest", new Vector4(at.x, at.y + 2.4f, 0, 0)); b.SetVector("_Tint", new Vector4(c.r, c.g, c.b, .3f)); b.SetVector("_Skin4", Vector4.one * layer); b.SetVector("_Kind", new Vector4(kind, .03f, 0, .1f)); r.SetPropertyBlock(b); r.shadowCastingMode = ShadowCastingMode.On; }
            Slab(new Vector3(10, -.5f, 0), new Vector3(150, .5f, 4.5f), Surfaces.Earth, Color.white); Slab(new Vector3(10, -.62f, -20), new Vector3(150, .5f, 15.5f), Surfaces.Asphalt, Color.white); Slab(new Vector3(10, -.52f, -4.65f), new Vector3(150, .5f, .15f), Surfaces.Stone, Color.white); Slab(new Vector3(10, -.52f, 60), new Vector3(150, .5f, 56), Surfaces.Foliage, Color.white);
            for (int i = 0; i < 14; i++) { float hh = 4 + 5 * Mathf.PerlinNoise(i * .7f, 3), x = -60 + i * 10.5f; Slab(new Vector3(x, hh * .5f, 34 + 6 * Mathf.PerlinNoise(i, 9)), new Vector3(4.6f, hh * .5f, 4), i % 3, new Color(.8f, .8f, .85f)); }
        }

        /// <summary>The surface pictures straight from the workshop, when they have not been packed yet.</summary>
        static bool packed; static void Textures(string from)
        {
            Surfaces.Bind(); if (Surfaces.Baked || packed || from == null || !Directory.Exists(from) || !File.Exists(from + "/brick_red_albedo.png")) return; Texture2DArray Pack(string kind, bool linear) { Texture2DArray a = null; for (int i = 0; i < 32; i++) { var f = $"{from}/{Surfaces.Names[i]}_{kind}.png"; if (!File.Exists(f)) f = $"{from}/brick_red_{kind}.png"; var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, linear); t.LoadImage(File.ReadAllBytes(f)); a ??= new Texture2DArray(t.width, t.height, 32, TextureFormat.RGBA32, true, linear) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 6 }; a.SetPixels32(t.GetPixels32(), i); UnityEngine.Object.DestroyImmediate(t); } a.Apply(true, true); return a; }
            packed = true; Surfaces.Use(Pack("albedo", false), Pack("normal", true), Pack("mask", true));
        }

        /// <summary>Two rooms wide, four floors, slate roof: everything a building can be, by hand.</summary>
        static Blueprint Tower()
        {
            var p = new Blueprint { Id = "tower", Width = 11.45f, Height = 15 }; uint seed = 7; void B(Mat m, float x0, float y0, float x1, float y1, BlockFlags f = 0, byte skin = 0, float depth = 2, float ang = 0) { seed = seed * 1664525 + 1013904223; float cx = (x0 + x1) / 2, cy = (y0 + y1) / 2; if (y0 < .01f && ang == 0) f |= BlockFlags.Anchor; p.Blocks.Add(new Block { Mat = m, Flags = f, Skin = skin, Prop = -1, Hx = (x1 - x0) / 2, Hy = (y1 - y0) / 2, Depth = depth, RestX = cx, RestY = cy, Lx = cx, Ly = cy, La = ang, Room = -1, Mass = Tuning.Density[(int)m] * (x1 - x0) * (y1 - y0), Seed = seed }); }
            void Wall(Mat m, float x, float w, float y0, float y1, byte skin = 0) { int n = Mathf.RoundToInt((y1 - y0) / .8f); for (int i = 0; i < n; i++) B(m, x, y0 + (y1 - y0) * i / n, x + w, y0 + (y1 - y0) * (i + 1) / n, 0, skin); }
            byte[] skins = { Skins.Stripe, Skins.BathTile, Skins.Floral, Skins.Damask, Skins.Nursery, Skins.Paint2, Skins.Paint3, Skins.Office }; string[][] stuff = { new[] { "sofa", "floor_lamp" }, new[] { "bathtub", "sink" }, new[] { "piano", "chair" }, new[] { "grandfather_clock", "table" }, new[] { "bed", "rocking_horse" }, new[] { "armchair", "bookcase" }, new[] { "desk", "chair" }, new[] { "safe", "gramophone" } };
            for (int f = 0; f < 4; f++)
            {
                float y = f * 3.2f, t = y + 3.2f; Wall(Mat.Brick, 0, .45f, y, t - .3f); Wall(Mat.Brick, 11, .45f, y, t - .3f); Wall(Mat.Plaster, 5.9f, .15f, y, t - .3f); for (int i = 0; i < 8; i++) B(f == 1 ? Mat.Concrete : Mat.Timber, 11.45f * i / 8, t - .3f, 11.45f * (i + 1) / 8, t, BlockFlags.Floor);
                for (int k = 0; k < 2; k++) { float x0 = k == 0 ? .45f : 6.05f, x1 = k == 0 ? 5.9f : 11f; int id = f * 2 + k; p.Rooms.Add(new Room { X = x0, Y = y, W = x1 - x0, H = 2.9f, Skin = skins[id], Lit = id != 5, LampX = (x0 + x1) / 2, LampY = y + 2.35f, Health = id == 6 ? .55f : 1 }); float px = x0 + .9f; foreach (var s in stuff[id]) { int q = Props.Find(s); var df = Props.All[q]; seed++; p.Blocks.Add(new Block { Mat = Mat.Prop, Flags = BlockFlags.Loose, Prop = (short)q, Hx = df.W / 2, Hy = df.H / 2, Depth = .4f, RestX = px + df.W / 2, RestY = y + df.H / 2 + .001f, Lx = px + df.W / 2, Ly = y + df.H / 2 + .001f, Room = id, Mass = df.Mass, Seed = seed }); px += df.W + .8f; } }
            }
            for (int k = 0; k < 2; k++) for (int i = 0; i < 5; i++) { float s = k == 0 ? 1 : -1, L = 6.6f / 5, a = Mathf.Atan2(3.2f, 5.75f), x = 5.725f + s * -(5.75f - (i + .5f) * L * Mathf.Cos(a)), y = 12.95f + (i + .5f) * L * Mathf.Sin(a); B(Mat.Tile, x - L / 2, y - .11f, x + L / 2, y + .11f, 0, 1, 2, s * a); }
            return p;
        }
    }
}
