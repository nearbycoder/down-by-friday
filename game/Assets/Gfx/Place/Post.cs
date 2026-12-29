// Lens and print: bloom, ACES, a grade for each town, vignette, a breath of grain, focus. Follows the lab switches live.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DBF.Game
{
    /// <summary>Post.Make() once (Air.Use does it). Daylight chooses the look; Post.Quality, Post.ReducedMotion and Post.Focus are for the game.</summary>
    public static class Post
    {
        static Volume vol; static VolumeProfile prof; static Bloom bloom; static Tonemapping tone; static ColorAdjustments col; static Vignette vig; static WhiteBalance wb; static FilmGrain grain; static LiftGammaGain lgg; static SplitToning split; static DepthOfField dof; static ShadowsVolumeOverride shad;
        /// <summary>Depth of field on High and Ultra: only what is far behind and right at the lens goes soft.</summary>
        public static bool AllowFocus = true;
        /// <summary>Added stops, for a flash or a fade to black (-10).</summary>
        public static float ExtraEv;
        static float ev;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { vol = null; prof = null; ExtraEv = 0; }
        public static void Make()
        {
            if (vol && prof) return; var old = GameObject.Find("Grade"); if (old) { if (Application.isPlaying) Object.Destroy(old); else Object.DestroyImmediate(old); } var g = new GameObject("Grade"); if (Application.isPlaying) Object.DontDestroyOnLoad(g); vol = g.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 50; prof = ScriptableObject.CreateInstance<VolumeProfile>(); prof.hideFlags = HideFlags.DontSave; vol.sharedProfile = prof;
            bloom = prof.Add<Bloom>(true); tone = prof.Add<Tonemapping>(true); col = prof.Add<ColorAdjustments>(true); vig = prof.Add<Vignette>(true); wb = prof.Add<WhiteBalance>(true); grain = prof.Add<FilmGrain>(true); lgg = prof.Add<LiftGammaGain>(true); split = prof.Add<SplitToning>(true); dof = prof.Add<DepthOfField>(true); shad = prof.Add<ShadowsVolumeOverride>(false);
            bloom.threshold.value = 1.05f; bloom.scatter.value = .66f; bloom.clamp.value = 30; bloom.tint.value = Color.white; vig.smoothness.value = .5f; grain.type.value = FilmGrainLookup.Thin1; grain.response.value = .85f; dof.mode.value = DepthOfFieldMode.Off; Look(0, 0, 0, 0);
        }
        // town: shadows tint, highlights tint, balance, contrast, saturation, warmth, bloom
        static readonly (Color s, Color h, float bal, float con, float sat, float warm, float bloom)[] grade =
        {
            (new Color(.43f, .49f, .54f), new Color(.59f, .52f, .42f), 10, 17, 12, 0, .44f), (new Color(.40f, .47f, .60f), new Color(.58f, .52f, .45f), -5, 19, 2, -4, .46f), (new Color(.42f, .54f, .56f), new Color(.60f, .51f, .45f), 5, 14, 10, 2, .48f),
            (new Color(.39f, .45f, .55f), new Color(.60f, .51f, .42f), 0, 20, 8, -2, .55f), (new Color(.44f, .42f, .62f), new Color(.62f, .50f, .44f), -5, 22, 8, -5, .62f), (new Color(.38f, .52f, .56f), new Color(.64f, .52f, .38f), 0, 17, 6, -2, .58f), (new Color(.42f, .50f, .56f), new Color(.64f, .53f, .38f), 8, 16, 14, 5, .50f),
        };
        public static void Look(int town, byte weather, float exposure, float night)
        {
            if (!prof) return; var k = grade[Mathf.Clamp(town, 0, 6)]; split.shadows.value = k.s; split.highlights.value = k.h; split.balance.value = k.bal; col.contrast.value = k.con - (weather == 4 || weather == 1 ? 5 : 0); col.saturation.value = k.sat - (weather == 3 ? 10 : weather == 5 ? 6 : 0); wb.temperature.value = k.warm - (weather == 5 ? 8 : 0); bloom.intensity.value = k.bloom * (1 + night * .5f); ev = exposure + (town == 2 ? .16f : .36f); col.postExposure.value = ev + ExtraEv; vig.intensity.value = .20f + .10f * night; vig.color.value = Color.black; grain.intensity.value = .10f + .08f * night;
            lgg.lift.value = new Vector4(1, 1, 1, .004f); lgg.gamma.value = new Vector4(1, 1, 1, .02f); lgg.gain.value = new Vector4(1, 1, 1, 0);
        }
        internal static void Tick(Camera eye)
        {
            if (!prof || !eye) return; var c = Shader.GetGlobalVector(Lab.C); int q = Air.Quality; bloom.active = c.z > .5f; tone.mode.value = c.w > .5f ? TonemappingMode.ACES : TonemappingMode.None; col.postExposure.value = ev + ExtraEv - (c.w > .5f ? 0 : .35f); bloom.highQualityFiltering.value = q >= 2; bloom.maxIterations.value = q == 0 ? 5 : 7; bloom.downscale.value = q == 0 ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half; grain.active = q > 0; float d = Mathf.Max(4, -eye.transform.position.z);
            // the first cascade ends just behind the building, the second takes in the street behind it
            float reach = d + (q == 0 ? 14 : 34); shad.maxShadowDistance.Override(reach); shad.cascadeCount.Override(2); shad.cascadeSplit0.Override(Mathf.Clamp((d + 5) / reach, .2f, .95f)); shad.lastCascadeBorder.Override(.12f);
            bool f = AllowFocus && q >= 2; dof.active = f; if (f) { dof.mode.value = DepthOfFieldMode.Gaussian; dof.gaussianStart.value = d + 26; dof.gaussianEnd.value = d + 150; dof.gaussianMaxRadius.value = .85f; dof.highQualitySampling.value = q >= 3; }
        }
    }
}
