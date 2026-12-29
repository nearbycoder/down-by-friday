using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Kit.EditorTools
{
    /// <summary>
    /// Reads what tools/sprites.sh packs: name.katlas next to name_color.png, name_lit.png and the data sheets. Gives one Sprite per entry whose secondary textures are the matching normal, ORM, glow and thickness sheets, plus a ready material.
    /// Sprites named "x" are unlit colour, for live lighting with Kit/Sprite; "x_lit" carry the path-traced light and need no lights at all.
    /// </summary>
    [ScriptedImporter(2, "katlas", 1000)]
    public class AtlasImporter : ScriptedImporter
    {
        [Tooltip("0 uses the scale the atlas was rendered at: one metre is one unit")] public float pixelsPerUnit = 0; public bool litSprites = true; [Min(0)] public float glow = 3;
        [Serializable] class Item { public string name; public float x, y, w, h, pivotX, pivotY; }
        [Serializable] class Doc { public float ppu; public bool glow; public Item[] sprites; }
        static readonly string[] Kinds = { "color", "lit", "normal", "orm", "glow", "thickness" };
        static string[] GatherDependenciesFromSourceFile(string path) { var l = new List<string>(); foreach (var k in Kinds) { var p = path[..^7] + "_" + k + ".png"; if (File.Exists(p)) l.Add(p); } return l.ToArray(); }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            var doc = JsonUtility.FromJson<Doc>(File.ReadAllText(ctx.assetPath)); var b = ctx.assetPath[..^7];
            Texture2D T(string k) { var p = b + "_" + k + ".png"; if (!File.Exists(p)) return null; ctx.DependsOnArtifact(p); return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
            Texture2D color = T("color"), lit = T("lit"), normal = T("normal"), orm = T("orm"), glowMap = T("glow"), thin = T("thickness"); if (color == null) { ctx.LogImportError("Missing " + b + "_color.png"); return; }
            var set = new List<SecondarySpriteTexture>(); void S(string n, Texture2D t) { if (t != null) set.Add(new SecondarySpriteTexture { name = n, texture = t }); }
            S("_NormalMap", normal); S("_ORMMap", orm); S("_EmissionMap", glowMap); S("_ThicknessMap", thin); var more = set.ToArray(); float ppu = pixelsPerUnit > 0 ? pixelsPerUnit : doc.ppu;
            var bank = ScriptableObject.CreateInstance<SpriteBank>(); bank.name = Path.GetFileName(b); var all = new List<Sprite>(); ctx.AddObjectToAsset("bank", bank); ctx.SetMainObject(bank);
            foreach (var s in doc.sprites) foreach (var l in new[] { false, true })
            {
                var t = l ? lit : color; if (t == null || l && !litSprites) continue; var r = new Rect(s.x, s.y, s.w, s.h); var pv = new Vector2(s.pivotX, s.pivotY);
                var sp = l ? Sprite.Create(t, r, pv, ppu, 1, SpriteMeshType.FullRect) : Sprite.Create(t, r, pv, ppu, 1, SpriteMeshType.FullRect, Vector4.zero, false, more); sp.name = s.name + (l ? "_lit" : ""); ctx.AddObjectToAsset(sp.name, sp); all.Add(sp);
            }
            ctx.DependsOnSourceAsset("Assets/Kit/Shaders/KitSprite.shader"); var sh = Shader.Find("Kit/Sprite"); if (sh == null) sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default"); if (sh == null) sh = Shader.Find("Sprites/Default");
            var m = new Material(sh) { name = bank.name + "_material" }; void M(string p, Texture t) { if (t != null && m.HasProperty(p)) m.SetTexture(p, t); } void F(string p, float v) { if (m.HasProperty(p)) m.SetFloat(p, v); }
            M("_NormalMap", normal); M("_ORMMap", orm); M("_EmissionMap", glowMap); M("_ThicknessMap", thin); F("_Roughness", 1); F("_Metallic", 1); F("_Noise", .05f); if (doc.glow && m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.white * glow);
            ctx.AddObjectToAsset("material", m); bank.sprites = all.ToArray(); bank.material = m;
        }
    }

    /// <summary>Import settings by name: *_normal, *_orm, *_height, *_thickness and sheets in Assets/Textures and Assets/Sprites, *.hdr in Assets/Skies. Only the first time, so your own changes stay.</summary>
    class MapSettings : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var i = (TextureImporter)assetImporter; if (!i.importSettingsMissing) return; var p = assetPath;
            if (p.StartsWith("Assets/Skies/") && p.EndsWith(".hdr")) { i.textureShape = TextureImporterShape.TextureCube; i.generateCubemap = TextureImporterGenerateCubemap.Cylindrical; i.maxTextureSize = 1024; i.mipmapEnabled = true; return; }
            bool sheet = p.Contains("/Sprites/"), tile = p.Contains("/Textures/"); if (!sheet && !tile) return; var n = Path.GetFileNameWithoutExtension(p); bool normal = n.EndsWith("_normal"), data = n.EndsWith("_orm") || n.EndsWith("_height") || n.EndsWith("_thickness");
            i.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; i.sRGBTexture = !normal && !data; i.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; i.mipmapEnabled = true; i.anisoLevel = tile ? 8 : 1; i.filterMode = FilterMode.Trilinear;
            i.alphaIsTransparency = n.EndsWith("_color") || n.EndsWith("_lit"); i.maxTextureSize = sheet ? 4096 : 2048; if (sheet) i.npotScale = TextureImporterNPOTScale.None;
            var a = i.GetPlatformTextureSettings("Android"); a.overridden = true; a.format = normal ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6; a.maxTextureSize = sheet ? 4096 : 1024; i.SetPlatformTextureSettings(a);
        }
    }
}
