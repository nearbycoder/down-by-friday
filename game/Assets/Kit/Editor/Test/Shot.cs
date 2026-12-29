using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Kit.Test;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kit
{
    /// <summary>Pictures from the editor without a window. Use tools/shot.sh, which explains the options.</summary>
    public static class Shot
    {
        static string Arg(string n, string d = null) => Autopilot.Arg(n, d);
        static bool Start()
        {
            var s = Arg("-size", "1920x1080").Split('x'); Capture.Width = int.Parse(s[0]); Capture.Height = int.Parse(s[1]); Debug.Log($"SHOT gpu {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName}");
            if (SystemInfo.graphicsDeviceName.ToLowerInvariant().Contains("llvmpipe") && Arg("-soft") == null) { Debug.Log("SHOT FAIL this is a software renderer, not the graphics card (SOFT=1 to allow it)"); EditorApplication.Exit(3); return false; }
            string scene = Arg("-scene"); if (scene == null) scene = EditorBuildSettings.scenes.FirstOrDefault(x => x.enabled)?.path; if (!string.IsNullOrEmpty(scene)) EditorSceneManager.OpenScene(scene, OpenSceneMode.Single); int q = Array.IndexOf(QualitySettings.names, Arg("-quality", "")); if (q >= 0) QualitySettings.SetQualityLevel(q, true); return true;
        }
        /// <summary>Calls "Namespace.Class.Method" (static, no arguments or one string), wherever it is.</summary>
        static void Call(string what)
        {
            string arg = null; int c = what.IndexOf(':'); if (c > 0) { arg = what[(c + 1)..]; what = what[..c]; } int i = what.LastIndexOf('.'); foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) { var m = a.GetType(what[..i])?.GetMethod(what[(i + 1)..], BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); if (m == null) continue; m.Invoke(null, m.GetParameters().Length == 0 ? null : new object[] { arg ?? "" }); return; } throw new Exception("SHOT FAIL no static method " + what);
        }
        /// <summary>Photographs one or more cameras of a scene as it lies in the editor. -executeMethod Kit.Shot.Run</summary>
        public static void Run()
        {
            if (!Start()) return; string call = Arg("-call"); if (call != null) foreach (var x in call.Split(',')) Call(x); string want = Arg("-camera"), o = Path.GetFullPath(Arg("-out", "shot.png")); var all = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).OrderBy(x => x.name).ToArray();
            var use = want == "all" ? all : want == null ? new[] { Camera.main ? Camera.main : all.FirstOrDefault() } : want.Split(',').Select(n => all.FirstOrDefault(x => x.name == n)).ToArray(); if (use.Length == 0 || use.Any(x => x == null)) { Debug.Log("SHOT FAIL no such camera. There are: " + string.Join(", ", all.Select(x => x.name))); EditorApplication.Exit(1); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(o)); foreach (var c in use)
            {
                bool on = c.gameObject.activeSelf; c.gameObject.SetActive(true); for (int i = 0; i < 3; i++) UnityEngine.Object.DestroyImmediate(Capture.One(c, Capture.Width, Capture.Height));      // the first pictures warm up shaders, shadows and anything that uses the last frame
                while (ShaderUtil.anythingCompiling) System.Threading.Thread.Sleep(50); var t = Capture.One(c, Capture.Width, Capture.Height); c.gameObject.SetActive(on); string f = use.Length == 1 ? o : Path.Combine(Path.GetDirectoryName(o), Path.GetFileNameWithoutExtension(o) + "_" + c.name + ".png"); File.WriteAllBytes(f, f.EndsWith(".jpg") ? t.EncodeToJPG(92) : t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t); Debug.Log("SHOT " + f);
            }
        }
        /// <summary>Plays the scene in the editor with an autopilot script (-test). -executeMethod Kit.Shot.Play, without -quit.</summary>
        public static void Play()
        {
            if (!Start()) return; EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload; ShaderUtil.allowAsyncCompilation = false; Autopilot.OutDir = Path.GetFullPath(Arg("-testout", "shots")); Autopilot.Finished += c => { Debug.Log("SHOT play ended with " + c); EditorApplication.Exit(c); }; EditorApplication.EnterPlaymode();
        }
    }
}
