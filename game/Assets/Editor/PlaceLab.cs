// Pictures of every town without the rest of the game: a stand-in building, morning, noon and dusk.
//   tools/lab.sh DBF.EditorTools.PlaceLab.Shots -t 0,1 -h 8,13,18.4 [-w 5] [-fx 1] [-q 2] [-out dir]
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using DBF.Game;
using DBF.Rules;
using DBF.Sim;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DBF.EditorTools
{
    public static class PlaceLab
    {
        static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
        static float Num(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static string Dir => Directory.CreateDirectory(Arg("-out", Path.GetFullPath("shots"))).FullName;
        static readonly byte[] usual = { 0, 2, 0, 5, 6, 2, 0 };
        public static void Compile() => Debug.Log("KIT place compiles");

        static Camera Stage(int town, float width)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Models.Forget(); Lamps.Clear(); try { Surfaces.Bind(); } catch (Exception e) { Debug.LogWarning(e.Message); } Kit.Gfx.Bind(); int q = int.Parse(Arg("-q", "3")); QualitySettings.SetQualityLevel(q, true); Kit.Gfx.Tier = (Kit.Tier)q; Lab.Push(null); var off = Arg("-off", ""); if (off != "") { var l = Enumerable.Repeat(true, 12).ToArray(); foreach (var s in off.Split(',')) l[int.Parse(s)] = false; Lab.Push(l); }
            var c = new GameObject("Eye") { tag = "MainCamera" }.AddComponent<Camera>(); c.fieldOfView = 22; c.nearClipPlane = 1; c.farClipPlane = 900; c.aspect = 16 / 9f; Air.Use(c); float x0 = -6.5f, x1 = width + 3.5f, d = Mathf.Max((x1 - x0) * .5f / (Mathf.Tan(11 * Mathf.Deg2Rad) * c.aspect), 5.4f / Mathf.Tan(11 * Mathf.Deg2Rad)) + 2, half = d * Mathf.Tan(11 * Mathf.Deg2Rad), cy = half * .70f - 1.1f; c.transform.position = new Vector3((x0 + x1) * .5f, cy + d * .035f + .6f, -d); c.transform.LookAt(new Vector3((x0 + x1) * .5f, cy, 0)); return c;
        }
        // rooms open to the street, a pitched roof with a hole in it, so that beams and shadows have something to do
        static void StandIn(float w)
        {
            var g = new Geo(3); Color b = new Color(.33f, .15f, .10f), p = new Color(.52f, .44f, .30f), p2 = new Color(.26f, .38f, .36f), fl = new Color(.30f, .19f, .11f); float h = 2.9f; int nx = Mathf.Max(2, Mathf.RoundToInt(w / 4)); float rw = w / nx; for (int f = 0; f < 2; f++) { for (int i = 0; i < nx; i++) g.Box(new Vector3(rw * (i + .5f), f * h, 1.9f), new Vector3(rw, h, .2f), (i + f) % 2 == 0 ? p : p2); for (int i = 0; i <= nx; i++) g.Box(new Vector3(rw * i, f * h, 0), new Vector3(.3f, h, 4), b); if (f == 1) for (int i = 0; i < nx; i++) g.Box(new Vector3(rw * (i + .5f), h - .1f, 0), new Vector3(rw, .22f, 4), fl); } for (int i = 0; i < nx; i++) if (i != 1) g.Box(new Vector3(rw * (i + .5f), 2 * h - .1f, 0), new Vector3(rw, .22f, 4), fl); for (int i = 0; i < 12; i++) { float t = i / 12f; if (i == 4 || i == 5) continue; g.Box(new Vector3(w * t + w / 24, 2 * h + .1f + 1.7f * (1 - Mathf.Abs(t + .04f - .5f) * 2), 0), new Vector3(w / 12 + .05f, .16f, 4.4f), new Color(.12f, .13f, .16f)); }
            g.Box(new Vector3(-1.2f, 0, -7), new Vector3(3, 2.4f, 2.2f), new Color(.55f, .30f, .05f)); g.Tube(new Vector3(-1, 2, -6), new Vector3(3.6f, 9.5f, -1), .16f, .1f, new Color(.55f, .30f, .05f)); g.Blob(new Vector3(-1.6f, 3, 0), Vector3.one * .55f, new Color(.05f, .05f, .055f), 10, 0); var o = new GameObject("Stand-in"); o.AddComponent<MeshFilter>().sharedMesh = g.Make("Stand-in"); var r = o.AddComponent<MeshRenderer>(); var m = new Material(Resources.Load<Shader>("DbfSmall")); m.SetFloat("_Cull", 0); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.TwoSided;
        }
        public static void Save(Camera c, string path, int w = 1600, int h = 900)
        {
            c.aspect = w / (float)h; var a = Air.Main; a.Tick(); a.Mirror(w, h, true); var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create(); var rq = new RenderPipeline.StandardRequest { destination = rt }; if (RenderPipeline.SupportsRenderRequest(c, rq)) RenderPipeline.SubmitRenderRequest(c, rq); else { c.targetTexture = rt; c.Render(); c.targetTexture = null; }
            var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old; File.WriteAllBytes(path, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); Debug.Log("SHOT " + path);
        }
        public static void Shots()
        {
            try
            {
                var towns = Arg("-t", "0,1,2,3,4,6").Split(',').Select(int.Parse); var hours = Arg("-h", "8.5,18.4").Split(',').Select(Num).ToArray(); bool boom = Arg("-fx", "0") != "0"; float width = Num(Arg("-w", "10")); string wx = Arg("-wx", "");
                foreach (int t in towns)
                {
                    byte we = wx == "" ? usual[t] : byte.Parse(wx); var job = new JobDef { Town = t, Weather = we, Index = 0 }; foreach (float h in hours)
                    {
                        // a fresh stage each time: draws queued for an earlier picture belong to an earlier camera
                        var c = Stage(t, width); Fx.Only = c; StandIn(width); Fx.Make().Clear(); var place = new GameObject("Place").AddComponent<Place>();
                        Air.Clock = 20; Daylight.Apply(h, t, we); if (place.Town != t || place.transform.childCount == 0) place.Build(t, job, width); var fx = Fx.Main; fx.Clear(); for (int i = 0; i < 240; i++) { Air.Clock += 1 / 30f; Daylight.Apply(h, t, we); fx.Step(1 / 30f); Place.Quiet = i < 239; place.Tick(1 / 30f, null, c); if (boom && i == 195) { fx.On(new SimEvent { Kind = Ev.Thud, Mat = Mat.Brick, X = 5, Y = 0, Mag = 60, Ny = 1 }); fx.On(new SimEvent { Kind = Ev.Break, Mat = Mat.Brick, X = 4, Y = 4, Mag = 4, Nx = 1 }); } if (boom && i == 228) { fx.On(new SimEvent { Kind = Ev.Hit, Mat = Mat.Steel, X = 9.5f, Y = 5, Mag = 12, Nx = 1 }); fx.On(new SimEvent { Kind = Ev.Glass, Mat = Mat.Glass, X = 1, Y = 5, Mag = 2, Nx = -1 }); } if (Arg("-main", "") != "" && i == 30) Place.Burst(8, 0); }
                        fx.Draw(c); Save(c, $"{Dir}/t{t}_{h.ToString("0.0", CultureInfo.InvariantCulture)}{(boom ? "_fx" : "")}{Arg("-tag", "")}.png");
                    }
                }
            }
            catch (Exception e) { Debug.LogError("KIT place lab failed: " + e); }
        }
    }
}
