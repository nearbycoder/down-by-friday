using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kit
{
    /// <summary>The twelve techniques, in the order of BRIEF.md. Technique.Noise is 01.</summary>
    public enum Technique { Noise, Normal, Roughness, Occlusion, Shadows, Subsurface, Reflection, Caustics, Rim, Fog, Bloom, Aces }
    public enum Tier { Low, Medium, High, Ultra }

    /// <summary>One switchboard for how everything looks. Gfx.Set(Technique.Fog, false) turns a technique off at once, in any scene. Gfx.Tier picks the quality.</summary>
    public static class Gfx
    {
        static readonly bool[] off = new bool[12];
        static readonly int A = Shader.PropertyToID("_KitOffA"), B = Shader.PropertyToID("_KitOffB"), C = Shader.PropertyToID("_KitOffC"), Sh = Shader.PropertyToID("_KitShadowP"), Wet = Shader.PropertyToID("_KitWet"), Env = Shader.PropertyToID("_KitEnv"), EnvP = Shader.PropertyToID("_KitEnvP"), WindP = Shader.PropertyToID("_KitWind"), FogP = Shader.PropertyToID("_KitFog"), FogC = Shader.PropertyToID("_KitFogCol"), Vol = Shader.PropertyToID("_KitVol");
        public static readonly string[] Names = { "Procedural noise", "Normal mapping", "Roughness map", "Ambient occlusion", "Soft shadows", "Subsurface scattering", "Planar reflection", "Water caustics", "Fresnel rim light", "Volumetric fog", "Emissive bloom", "ACES filmic tone mapping" };
        /// <summary>Raised after any switch or tier change.</summary>
        public static event Action Changed;
        /// <summary>Width of a shadow's soft edge in metres. Scale it with your world.</summary>
        public static float ShadowSoftness = .06f;
        /// <summary>Marched light shafts: brightness, reach in metres, forward glow 0 to .9.</summary>
        public static float ShaftBrightness = 1, ShaftReach = 90, ShaftForward = .6f;
        public static GfxRefs Refs { get; private set; }
        public static Volume Post { get; private set; }
        static VolumeProfile profile; static Look look = Look.Default; static Tier tier = Tier.High; static bool mirrorPass;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { Array.Clear(off, 0, 12); Post = null; profile = null; Changed = null; look = Look.Default; mirrorPass = false; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { Bind(); Tier = AutoTier(); }

        public static bool Is(Technique t) => !off[(int)t];
        public static void Set(Technique t, bool on) { off[(int)t] = !on; Push(); Apply(); Changed?.Invoke(); }
        public static void SetAll(bool on) { for (int i = 0; i < 12; i++) off[i] = !on; Push(); Apply(); Changed?.Invoke(); }

        /// <summary>Hands the shared noise and sensible daylight to the shaders. Runs by itself at start; editor tools call it before drawing.</summary>
        public static void Bind()
        {
            Refs = Resources.Load<GfxRefs>("KitGfx"); if (Refs && Refs.Noise) Shader.SetGlobalTexture("_KitNoise", Refs.Noise); else Debug.LogError("KIT graphics: Resources/KitGfx is missing, run Kit.EditorTools.GfxSetup.Run");
            Sky.Push(SkyLook.At(15.5f), Quaternion.Euler(38, 35, 0) * Vector3.back); Fog(.004f, 25); Wind(new Vector2(1, .4f), .5f, 0); Shader.SetGlobalVector("_KitMirrorP", new Vector4(-9999, 0, 0, 0)); Shader.SetGlobalVector("_KitWaterA", Vector4.zero); Push();
        }
        static float F(Technique t) => off[(int)t] ? 1 : 0;
        static void Push()
        {
            Shader.SetGlobalVector(A, new Vector4(F(Technique.Noise), F(Technique.Normal), F(Technique.Roughness), F(Technique.Occlusion))); Shader.SetGlobalVector(B, new Vector4(F(Technique.Shadows), F(Technique.Subsurface), F(Technique.Reflection), F(Technique.Caustics)));
            Shader.SetGlobalVector(C, new Vector4(F(Technique.Rim), F(Technique.Fog), 0, tier == Tier.Low || mirrorPass ? 1 : 0)); Shader.SetGlobalVector(Sh, new Vector4(ShadowSoftness, tier switch { Tier.Low => 5, Tier.Medium => 8, Tier.High => 16, _ => 24 }, 0, 0)); Shader.SetGlobalVector(Vol, new Vector4(tier switch { Tier.Ultra => 40, Tier.High => 24, _ => 12 }, ShaftReach, ShaftBrightness, ShaftForward));
        }
        internal static void MirrorPass(bool on) { mirrorPass = on; Push(); }
        /// <summary>Call after changing ShadowSoftness or the shaft numbers.</summary>
        public static void Refresh() { Push(); Apply(); }

        // ---------- quality
        public static Tier Tier { get => tier; set { tier = value; int i = Mathf.Min((int)value, QualitySettings.names.Length - 1); if (QualitySettings.names.Length >= 4 && QualitySettings.GetQualityLevel() != i) QualitySettings.SetQualityLevel(i, true); Push(); Apply(); Changed?.Invoke(); } }
        public static bool Marches => tier >= Tier.Medium && Is(Technique.Fog);
        /// <summary>Phones: Low, or Medium when strong. Web: Medium. Desktop: High, or Ultra with a big graphics card.</summary>
        public static Tier AutoTier()
        {
            bool phone = Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld; int mb = SystemInfo.graphicsMemorySize;
            if (Application.platform == RuntimePlatform.WebGLPlayer) return phone ? Tier.Low : Tier.Medium; if (phone) return SystemInfo.systemMemorySize > 7000 && SystemInfo.graphicsShaderLevel >= 45 ? Tier.Medium : Tier.Low; return mb >= 7000 ? Tier.Ultra : mb >= 1500 ? Tier.High : Tier.Medium;
        }

        // ---------- air, wind, wet, environment
        /// <summary>Density per metre (.002 clear, .02 misty, .08 thick), the height over which it thins out, where it starts, how much it may hide, and a tint (alpha is how much of it).</summary>
        public static void Fog(float density, float falloff = 20, float baseHeight = 0, float most = .96f, Color tint = default) { Shader.SetGlobalVector(FogP, new Vector4(density, falloff, baseHeight, most)); Shader.SetGlobalVector(FogC, tint); }
        public static void Wind(Vector2 direction, float strength, float gust = 0) => Shader.SetGlobalVector(WindP, new Vector4(direction.x, direction.y, strength, gust));
        /// <summary>Rain on everything (0 to 1), and a wet band just above a shore.</summary>
        public static void Wetness(float all, float shoreHeight = 0, float shoreBand = 0) => Shader.SetGlobalVector(Wet, new Vector4(all, shoreHeight, shoreBand, 0));
        /// <summary>For interiors: an environment cube (a bloodshot HDR or a baked probe) instead of the sky in reflections.</summary>
        public static void Environment(Texture cube, float strength = 1) { if (cube) Shader.SetGlobalTexture(Env, cube); Shader.SetGlobalVector(EnvP, new Vector4(cube ? strength : 0, cube ? cube.mipmapCount - 1 : 0, 0, 0)); }
        /// <summary>Lets a SpriteRenderer (or anything) throw and catch soft shadows.</summary>
        public static T CastShadow<T>(T r, bool on = true) where T : Renderer { r.shadowCastingMode = on ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off; r.receiveShadows = true; return r; }

        // ---------- camera and grading
        [Serializable] public struct Look
        {
            public float Exposure, Bloom, BloomThreshold, BloomSpread, Contrast, Saturation, Vignette, Temperature, Grain; public Color Filter;
            /// <summary>ACES darkens and adds contrast, so exposure starts at +.45.</summary>
            public static Look Default => new() { Exposure = .45f, Bloom = .55f, BloomThreshold = 1.15f, BloomSpread = .68f, Contrast = 4, Saturation = 6, Vignette = .22f, Temperature = 0, Grain = 0, Filter = Color.white };
        }
        /// <summary>Grading for a scene or act. Creates the global volume the first time.</summary>
        public static void Grade(Look l) { look = l; Volume(); Apply(); }
        /// <summary>Prepares a camera: HDR, post-processing, depth and opaque textures as the tier allows.</summary>
        public static Camera Use(Camera c) { c.allowHDR = true; var u = c.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.renderShadows = true; u.antialiasing = AntialiasingMode.None; u.SetRenderer(0); u.dithering = true; Volume(); Apply(); return c; }
        static void Volume()
        {
            if (Post) return; var g = new GameObject("Kit grade"); if (Application.isPlaying) UnityEngine.Object.DontDestroyOnLoad(g); Post = g.AddComponent<Volume>(); Post.isGlobal = true; Post.priority = 10; profile = ScriptableObject.CreateInstance<VolumeProfile>(); Post.sharedProfile = profile;
            profile.Add<Bloom>(true); profile.Add<Tonemapping>(true); profile.Add<ColorAdjustments>(true); profile.Add<Vignette>(true); profile.Add<WhiteBalance>(true); profile.Add<FilmGrain>(true);
        }
        static void Apply()
        {
            if (!Post || !profile) return; profile.TryGet(out Bloom b); profile.TryGet(out Tonemapping t); profile.TryGet(out ColorAdjustments c); profile.TryGet(out Vignette v); profile.TryGet(out WhiteBalance w); profile.TryGet(out FilmGrain g);
            b.active = Is(Technique.Bloom); b.intensity.value = look.Bloom; b.threshold.value = look.BloomThreshold; b.scatter.value = look.BloomSpread; b.clamp.value = 40; b.highQualityFiltering.value = tier >= Tier.High; b.maxIterations.value = tier == Tier.Low ? 5 : 7; b.downscale.value = tier == Tier.Low ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half;
            t.mode.value = Is(Technique.Aces) ? TonemappingMode.ACES : TonemappingMode.None; c.postExposure.value = look.Exposure; c.contrast.value = look.Contrast; c.saturation.value = look.Saturation; c.colorFilter.value = look.Filter; v.intensity.value = look.Vignette; v.smoothness.value = .45f; w.temperature.value = look.Temperature; w.active = look.Temperature != 0; g.intensity.value = look.Grain; g.active = look.Grain > 0;
        }
    }
}
