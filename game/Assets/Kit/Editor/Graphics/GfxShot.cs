using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kit.EditorTools
{
    /// <summary>Pictures from the editor without a window. GfxShot.Save(camera, "x.png") draws any scene with reflections and grading; GfxShot.Pairs draws each technique on and off.</summary>
    public static class GfxShot
    {
        public static string Arg(string n, string d = null) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
        public static void Save(Camera c, string path, int w = 1920, int h = 1080)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))); Gfx.Use(c); c.aspect = w / (float)h; var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 }; rt.Create();
            foreach (var m in UnityEngine.Object.FindObjectsByType<PlanarReflection>(FindObjectsInactive.Exclude)) m.Frame(c, w, h, true); foreach (var k in UnityEngine.Object.FindObjectsByType<Caustics>(FindObjectsInactive.Exclude)) k.Apply();
            var rq = new RenderPipeline.StandardRequest { destination = rt }; if (RenderPipeline.SupportsRenderRequest(c, rq)) RenderPipeline.SubmitRenderRequest(c, rq); else { c.targetTexture = rt; c.Render(); c.targetTexture = null; }
            var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = old; File.WriteAllBytes(path, path.EndsWith(".jpg") ? t.EncodeToJPG(90) : t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); Debug.Log("SHOT " + path);
        }
        /// <summary>For every technique, 01-noise-on.jpg and 01-noise-off.jpg from one camera. Pass your own camera per technique, or null to use c for all.</summary>
        public static void Pairs(Camera c, string dir, Func<Technique, Camera> which = null, int w = 1600, int h = 900) { for (int i = 0; i < 12; i++) { var t = (Technique)i; var cam = which?.Invoke(t) ?? c; string n = $"{dir}/{i + 1:00}-{t.ToString().ToLower()}"; Gfx.SetAll(true); Save(cam, n + "-on.jpg", w, h); Gfx.Set(t, false); Save(cam, n + "-off.jpg", w, h); Gfx.Set(t, true); } }

        /// <summary>tools/unity.sh Kit.EditorTools.GfxShot.Showroom -out dir [-view hero|water|glass|leaf|all] [-pairs 1] [-tier 0..3] [-hour 16.5]</summary>
        public static void Showroom()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); Gfx.Bind(); QualitySettings.SetQualityLevel(int.Parse(Arg("-tier", "3")), true); Gfx.Tier = (Tier)QualitySettings.GetQualityLevel(); var s = new GameObject("Showroom").AddComponent<Showroom>(); s.Build(); var hour = Arg("-hour"); if (hour != null) { s.Air.Hour = float.Parse(hour, System.Globalization.CultureInfo.InvariantCulture); s.Air.Apply(); }
            string dir = Arg("-out", "docs/graphics"), v = Arg("-view", "hero"); if (Arg("-pairs") != null) { Pairs(s.Eye, dir, t => { s.Look(Kit.Showroom.ViewOf(t)); return s.Eye; }); return; }
            foreach (var n in v == "all" ? Kit.Showroom.Views : v.Split(',')) { s.Look(n); Save(s.Eye, $"{dir}/{n}.jpg", 1600, 900); }
        }
        /// <summary>Writes Assets/Kit/Scenes/Showroom.unity: an empty scene whose one object builds the rest when it starts.</summary>
        public static void MakeScene() { Directory.CreateDirectory("Assets/Kit/Scenes"); var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Showroom").AddComponent<Showroom>(); EditorSceneManager.SaveScene(s, "Assets/Kit/Scenes/Showroom.unity"); Debug.Log("KIT Showroom.unity written"); }
    }
}
