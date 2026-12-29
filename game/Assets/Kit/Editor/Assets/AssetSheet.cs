using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kit.EditorTools
{
    /// <summary>
    /// Photographs imported models with the game's own shaders, four sides each, one row per model.
    ///   tools/models.sh sheet            every .glb in the project          tools/models.sh sheet toad radio     only these          -> build/models/unity.jpg
    /// Prints triangles, corners and levels of detail for each.
    /// </summary>
    public static class AssetSheet
    {
        static string Arg(string k, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
        public static void Run()
        {
            var want = Arg("-names", ""); var outFile = Path.GetFullPath(Arg("-out", "../build/models/unity.png")); int size = int.Parse(Arg("-size", "420")); Directory.CreateDirectory(Path.GetDirectoryName(outFile));
            var paths = Directory.GetFiles("Assets", "*.glb", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).Where(p => want == "" || want.Split(',').Contains(Path.GetFileNameWithoutExtension(p))).OrderBy(p => p).ToArray(); if (paths.Length == 0) { Debug.LogError("KIT assets: no .glb files found"); EditorApplication.Exit(1); return; }
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene); RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.42f, .5f, .62f); RenderSettings.ambientEquatorColor = new Color(.3f, .3f, .32f); RenderSettings.ambientGroundColor = new Color(.16f, .14f, .12f);
            Light L(Vector3 e, Color c, float i, LightShadows s) { var g = new GameObject("light"); g.transform.eulerAngles = e; var l = g.AddComponent<Light>(); l.type = LightType.Directional; l.color = c; l.intensity = i; l.shadows = s; return l; }
            var key = L(new Vector3(42, 150, 0), new Color(1, .93f, .82f), 2.2f, LightShadows.Soft); RenderSettings.sun = key; L(new Vector3(20, -40, 0), new Color(.6f, .75f, 1), .9f, LightShadows.None);
            var cg = new GameObject("camera"); var cam = cg.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.13f, .14f, .16f); cam.fieldOfView = 24; cam.allowHDR = true; cam.nearClipPlane = .01f;
            var sheet = new Texture2D(size * 4, size * paths.Length, TextureFormat.RGB24, false); var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.allowMSAA = true;
            for (int k = 0; k < paths.Length; k++)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(paths[k]); if (pf == null) { Debug.LogError("KIT assets: " + paths[k] + " did not import"); continue; } var go = UnityEngine.Object.Instantiate(pf); var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var ms = go.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh).ToArray(); Debug.Log($"KIT assets: {Path.GetFileNameWithoutExtension(paths[k])}: {rs.Length} parts, {ms.Sum(m => { long n = 0; for (int s = 0; s < m.subMeshCount; s++) n += m.GetIndexCount(s); return n; }) / 3} triangles, {ms.Sum(m => m.vertexCount)} corners, up to {ms.Max(m => m.lodCount)} levels, {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} m, shaders {string.Join(" ", rs.Select(r => r.sharedMaterial.shader.name).Distinct())}");
                float half = b.extents.magnitude * 1.02f, d = half / Mathf.Sin(12 * Mathf.Deg2Rad); cam.farClipPlane = d + half * 4;
                for (int v = 0; v < 4; v++) { float yaw = v == 3 ? 28 : 28 + 90 * v, pitch = v == 3 ? 60 : 14; var q = Quaternion.Euler(pitch, yaw + 180, 0); cg.transform.SetPositionAndRotation(b.center - q * Vector3.forward * d, q); key.transform.rotation = q * Quaternion.Euler(28, 38, 0); cam.Render(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, size, size), v * size, (paths.Length - 1 - k) * size); RenderTexture.active = null; }
                UnityEngine.Object.DestroyImmediate(go);
            }
            sheet.Apply(); File.WriteAllBytes(outFile, sheet.EncodeToPNG()); Debug.Log("KIT assets: wrote " + outFile);
        }
    }
}
