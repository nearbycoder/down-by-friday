using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace DBF.EditorTools
{
    /// <summary>
    /// Lays the 32 bloodshot surfaces (models/out/tex/&lt;layer&gt;_albedo|_normal|_mask.png) out on three 8 by 4 sheets that Unity imports as texture arrays, compressed for each platform.
    /// Resources/Surfaces/Albedo, Normal, Mask. Every other picture in models/out/tex goes to Resources/Surfaces under its own name.
    /// tools/unity.sh DBF.EditorTools.SurfacePack.All
    /// </summary>
    public static class SurfacePack
    {
        static string Src => Path.GetFullPath(Application.dataPath + "/../../models/out/tex"); const string Dst = "Assets/Resources/Surfaces/"; const int T = 512;
        [MenuItem("Down by Friday/Pack surfaces")]
        public static void All()
        {
            Directory.CreateDirectory(Dst); if (!Directory.Exists(Src)) return; bool force = Array.IndexOf(LabServer.Args, "-force") >= 0;
            foreach (var (kind, file, srgb, flat) in new[] { ("albedo", "Albedo", true, new Color32(150, 146, 140, 255)), ("normal", "Normal", false, new Color32(128, 128, 255, 255)), ("mask", "Mask", false, new Color32(190, 255, 128, 0)) })
            {
                string to = Dst + file + ".png"; var files = DBF.Game.Models.Layers.Select(l => $"{Src}/{l}_{kind}.png").ToArray(); var there = files.Where(File.Exists).ToArray(); if (there.Length == 0) continue;
                if (force || !File.Exists(to) || there.Any(f => File.GetLastWriteTimeUtc(f) > File.GetLastWriteTimeUtc(to)))
                {
                    var sheet = new Texture2D(T * 8, T * 4, TextureFormat.RGBA32, false, !srgb); var fill = new Color32[T * T]; for (int i = 0; i < fill.Length; i++) fill[i] = flat;
                    for (int i = 0; i < 32; i++) { var px = fill; if (File.Exists(files[i])) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, !srgb); t.LoadImage(File.ReadAllBytes(files[i])); if (t.width == T && t.height == T) px = t.GetPixels32(); else Debug.LogWarning($"BUILD {files[i]} is {t.width}x{t.height}"); UnityEngine.Object.DestroyImmediate(t); } sheet.SetPixels32(i % 8 * T, (3 - i / 8) * T, T, T, px); }
                    File.WriteAllBytes(to, sheet.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(sheet); AssetDatabase.ImportAsset(to);
                }
                var im = (TextureImporter)AssetImporter.GetAtPath(to); if (!im) continue; var s = new TextureImporterSettings(); im.ReadTextureSettings(s); s.textureShape = TextureImporterShape.Texture2DArray; s.flipbookColumns = 8; s.flipbookRows = 4; s.sRGBTexture = srgb; s.mipmapEnabled = true; s.wrapMode = TextureWrapMode.Repeat; s.filterMode = FilterMode.Trilinear; s.aniso = 4; s.alphaSource = kind == "albedo" ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput; s.alphaIsTransparency = false; s.npotScale = TextureImporterNPOTScale.None; im.SetTextureSettings(s); im.maxTextureSize = 4096; im.textureCompression = TextureImporterCompression.Compressed;
                void For(string p, TextureImporterFormat f, int max = 4096) { var q = im.GetPlatformTextureSettings(p); q.overridden = true; q.maxTextureSize = max; q.format = f; q.compressionQuality = 60; im.SetPlatformTextureSettings(q); }
                For("Standalone", kind == "albedo" ? TextureImporterFormat.BC7 : TextureImporterFormat.BC7); For("Android", TextureImporterFormat.ASTC_6x6); For("WebGL", TextureImporterFormat.Automatic, kind == "mask" ? 2048 : 4096); im.SaveAndReimport();
            }
            foreach (var f in Directory.GetFiles(Src, "*.png"))
            {
                var n = Path.GetFileNameWithoutExtension(f); if (DBF.Game.Models.Layers.Any(l => n == l + "_albedo" || n == l + "_normal" || n == l + "_mask")) continue; var to = Dst + n + ".png"; if (!force && File.Exists(to) && File.GetLastWriteTimeUtc(to) >= File.GetLastWriteTimeUtc(f)) continue; File.Copy(f, to, true); AssetDatabase.ImportAsset(to);
                var im = (TextureImporter)AssetImporter.GetAtPath(to); im.sRGBTexture = n.StartsWith("sky") || n.StartsWith("spark") || n.StartsWith("smoke"); im.wrapMode = n.StartsWith("dust") || n.StartsWith("smoke") || n.StartsWith("spark") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; im.mipmapEnabled = true; im.alphaIsTransparency = false; im.textureCompression = n.StartsWith("noise") ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; im.SaveAndReimport();
            }
            AssetDatabase.SaveAssets(); Debug.Log("BUILD surfaces packed");
        }
    }
}
