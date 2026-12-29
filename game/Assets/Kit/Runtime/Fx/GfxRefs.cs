using UnityEngine;

namespace Kit
{
    /// <summary>What the graphics library needs at run time. Lives in Resources/KitGfx.asset, written by Kit.EditorTools.GfxSetup.</summary>
    public class GfxRefs : ScriptableObject
    {
        public Texture2D Noise; public Shader Lit, Skin, Glass, Water, Sprite, Particle, Sky, Beam, Shafts;
        [Tooltip("Rock, Wood, Metal, Snow, Brick, Ground, Plaster, Bark, in this order: normal and occlusion/roughness/metal maps that tile")] public Texture2D[] Normals, ORMs;
        public enum Surface { Rock, Wood, Metal, Snow, Brick, Ground, Plaster, Bark }
    }

    /// <summary>Quick materials from code. Everything stays an ordinary Material you can edit further.</summary>
    public static class Mats
    {
        static readonly int Base = Shader.PropertyToID("_BaseColor");
        public static Material Lit(GfxRefs.Surface s, Color a, Color b, float tile = 2, float rough = .8f, float metal = 0)
        {
            var m = new Material(Gfx.Refs.Lit) { name = s.ToString(), enableInstancing = true }; m.SetTexture("_NormalMap", Gfx.Refs.Normals[(int)s]); m.SetTexture("_ORMMap", Gfx.Refs.ORMs[(int)s]); m.SetColor(Base, a); m.SetColor("_BaseColor2", b); m.SetFloat("_Tile", tile); m.SetFloat("_Roughness", rough); m.SetFloat("_Metallic", metal); return m;
        }
        public static Material Skin(Color c, Color through, float depth = .12f) { var m = new Material(Gfx.Refs.Skin) { name = "Skin", enableInstancing = true }; m.SetColor(Base, c); m.SetColor("_BaseColor2", c * .8f); m.SetColor("_ThroughColor", through); m.SetFloat("_Depth", depth); return m; }
        public static Material Glass(Color c, float absorb = 1.6f, float rough = .04f) { var m = new Material(Gfx.Refs.Glass) { name = "Glass" }; m.SetColor(Base, c); m.SetFloat("_Absorb", absorb); m.SetFloat("_Roughness", rough); m.SetColor("_ThroughColor", Color.Lerp(c, Color.white, .3f)); return m; }
        public static Material Glow(Color c, float strength) { var m = new Material(Gfx.Refs.Lit) { name = "Glow", enableInstancing = true }; m.SetColor(Base, c); m.SetColor("_BaseColor2", c); m.SetColor("_EmissionColor", c * strength); return m; }
        public static Material With(this Material m, string name, float v) { m.SetFloat(name, v); return m; }
        public static Material With(this Material m, string name, Color v) { m.SetColor(name, v); return m; }
    }
}
