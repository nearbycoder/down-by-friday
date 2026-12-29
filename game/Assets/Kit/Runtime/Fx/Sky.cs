using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kit
{
    /// <summary>All the colours of one moment. Use SkyLook.At(hour), or write your own for an act and blend with SkyLook.Mix.</summary>
    [Serializable] public struct SkyLook
    {
        [ColorUsage(false, true)] public Color Zenith, Horizon, Glow, Ground, Sun, Cloud, CloudDark; public float Stars, Cover;
        static Color C(float r, float g, float b) => new(r, g, b, 1);
        static readonly (float h, SkyLook k)[] day =
        {
            (0, new SkyLook { Zenith = C(.010f,.020f,.055f), Horizon = C(.030f,.055f,.11f), Glow = C(.06f,.09f,.15f), Ground = C(.010f,.014f,.022f), Sun = C(.34f,.48f,.80f), Cloud = C(.07f,.10f,.17f), CloudDark = C(.012f,.018f,.036f), Stars = 1, Cover = .4f }),
            (5, new SkyLook { Zenith = C(.016f,.030f,.085f), Horizon = C(.09f,.09f,.16f), Glow = C(.12f,.10f,.14f), Ground = C(.014f,.017f,.026f), Sun = C(.34f,.44f,.72f), Cloud = C(.10f,.11f,.17f), CloudDark = C(.020f,.024f,.045f), Stars = .7f, Cover = .45f }),
            (6.4f, new SkyLook { Zenith = C(.10f,.17f,.36f), Horizon = C(.85f,.46f,.33f), Glow = C(1.3f,.55f,.24f), Ground = C(.10f,.08f,.08f), Sun = C(2.3f,1.15f,.60f), Cloud = C(1.1f,.66f,.52f), CloudDark = C(.25f,.20f,.30f), Stars = .1f, Cover = .5f }),
            (8.5f, new SkyLook { Zenith = C(.15f,.33f,.68f), Horizon = C(.74f,.76f,.78f), Glow = C(.70f,.50f,.30f), Ground = C(.16f,.15f,.12f), Sun = C(3.0f,2.45f,1.75f), Cloud = C(1.2f,1.1f,1.0f), CloudDark = C(.42f,.47f,.58f), Cover = .42f }),
            (13, new SkyLook { Zenith = C(.10f,.30f,.76f), Horizon = C(.56f,.73f,.90f), Glow = C(.30f,.30f,.28f), Ground = C(.20f,.19f,.15f), Sun = C(3.5f,3.25f,2.85f), Cloud = C(1.35f,1.33f,1.30f), CloudDark = C(.48f,.55f,.66f), Cover = .40f }),
            (16.5f, new SkyLook { Zenith = C(.13f,.28f,.62f), Horizon = C(.82f,.70f,.54f), Glow = C(1.0f,.62f,.30f), Ground = C(.18f,.14f,.10f), Sun = C(3.6f,2.5f,1.45f), Cloud = C(1.45f,1.15f,.85f), CloudDark = C(.42f,.40f,.48f), Cover = .44f }),
            (18, new SkyLook { Zenith = C(.12f,.20f,.44f), Horizon = C(1.0f,.58f,.32f), Glow = C(1.7f,.75f,.26f), Ground = C(.15f,.10f,.07f), Sun = C(3.6f,1.75f,.75f), Cloud = C(1.6f,.90f,.55f), CloudDark = C(.36f,.26f,.34f), Cover = .5f }),
            (19.5f, new SkyLook { Zenith = C(.045f,.070f,.20f), Horizon = C(.55f,.24f,.23f), Glow = C(.90f,.30f,.16f), Ground = C(.05f,.04f,.05f), Sun = C(1.0f,.45f,.34f), Cloud = C(.75f,.34f,.33f), CloudDark = C(.10f,.08f,.15f), Stars = .35f, Cover = .5f }),
            (21, new SkyLook { Zenith = C(.012f,.024f,.065f), Horizon = C(.045f,.065f,.13f), Glow = C(.07f,.09f,.15f), Ground = C(.012f,.015f,.024f), Sun = C(.34f,.47f,.78f), Cloud = C(.08f,.11f,.18f), CloudDark = C(.014f,.02f,.04f), Stars = 1, Cover = .42f }),
        };
        public static SkyLook Mix(SkyLook a, SkyLook b, float t) => new() { Zenith = Color.Lerp(a.Zenith, b.Zenith, t), Horizon = Color.Lerp(a.Horizon, b.Horizon, t), Glow = Color.Lerp(a.Glow, b.Glow, t), Ground = Color.Lerp(a.Ground, b.Ground, t), Sun = Color.Lerp(a.Sun, b.Sun, t), Cloud = Color.Lerp(a.Cloud, b.Cloud, t), CloudDark = Color.Lerp(a.CloudDark, b.CloudDark, t), Stars = Mathf.Lerp(a.Stars, b.Stars, t), Cover = Mathf.Lerp(a.Cover, b.Cover, t) };
        public static SkyLook At(float hour) { hour = Mathf.Repeat(hour, 24); for (int i = 0; i < day.Length; i++) { var a = day[i]; var b = i + 1 < day.Length ? day[i + 1] : (24, day[0].k); if (hour <= b.Item1) return Mix(a.k, b.Item2, Mathf.InverseLerp(a.h, b.Item1, hour)); } return day[0].k; }
    }

    /// <summary>Time of day. Drives the sun (or moon) light, the sky, ambient light and fog colour. Put one in the scene, or call Sky.Make().</summary>
    [ExecuteAlways]
    public class Sky : MonoBehaviour
    {
        [Range(0, 24)] public float Hour = 16.5f; [Tooltip("Compass direction the light comes from")] public float Yaw = 35; [Tooltip("Height of the noon sun in degrees")] public float Noon = 58; public float LowestSun = 9;
        [Tooltip("Cloud cover 0 to 1; below 0 leaves it to the hour")] public float Cover = -1; [Range(0, 1)] public float Aurora; public float CloudSpeed = 1, AmbientScale = 1, SunScale = 1; public bool UseCustom; public SkyLook Custom; public Light Sun; Material mat;
        public static Sky Make(float hour = 16.5f, float yaw = 35) { var g = new GameObject("Kit sky"); g.SetActive(false); var s = g.AddComponent<Sky>(); s.Hour = hour; s.Yaw = yaw; g.SetActive(true); s.Apply(); return s; }
        void OnEnable() => Apply(); void Update() => Apply(); void OnValidate() { if (isActiveAndEnabled) Apply(); }
        public void Apply()
        {
            if (!Gfx.Refs) Gfx.Bind(); if (!Gfx.Refs) return; if (!Sun) { var g = new GameObject("Sun"); g.transform.SetParent(transform); Sun = g.AddComponent<Light>(); Sun.type = LightType.Directional; Sun.shadows = LightShadows.Soft; Sun.shadowBias = .6f; Sun.shadowNormalBias = .5f; } if (!mat) { mat = new Material(Gfx.Refs.Sky) { name = "Kit sky", hideFlags = HideFlags.DontSave }; }
            float el = Mathf.Sin((Hour - 6) / 12 * Mathf.PI) * Noon; bool night = Hour < 5.4f || Hour > 19.6f; if (night) el = 38; el = Mathf.Max(el, LowestSun); Vector3 to = Quaternion.Euler(-el, Yaw, 0) * Vector3.forward; var k = UseCustom ? Custom : SkyLook.At(Hour); if (Cover >= 0) k.Cover = Cover;
            Sun.transform.rotation = Quaternion.LookRotation(-to); float mx = Mathf.Max(k.Sun.maxColorComponent, .001f); Sun.color = new Color(k.Sun.r / mx, k.Sun.g / mx, k.Sun.b / mx).gamma; Sun.intensity = mx * SunScale; mat.SetFloat("_Aurora", Aurora); if (RenderSettings.skybox != mat) RenderSettings.skybox = mat; RenderSettings.sun = Sun; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = k.Zenith.gamma; RenderSettings.ambientEquatorColor = (k.Horizon * .6f).gamma; RenderSettings.ambientGroundColor = k.Ground.gamma; RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; Push(k, to, CloudSpeed, AmbientScale);
        }
        static readonly int D = Shader.PropertyToID("_KitSunDir"), S = Shader.PropertyToID("_KitSunCol"), Z = Shader.PropertyToID("_KitZenith"), H = Shader.PropertyToID("_KitHorizon"), G = Shader.PropertyToID("_KitGlow"), R = Shader.PropertyToID("_KitGround"), C1 = Shader.PropertyToID("_KitCloudCol"), C2 = Shader.PropertyToID("_KitCloudDark"), P = Shader.PropertyToID("_KitSkyP");
        public static void Push(SkyLook k, Vector3 toSun, float cloudSpeed = 1, float ambient = 1) { Shader.SetGlobalVector(D, toSun); Shader.SetGlobalVector(S, k.Sun); Shader.SetGlobalVector(Z, k.Zenith); Shader.SetGlobalVector(H, k.Horizon); Shader.SetGlobalVector(G, k.Glow); Shader.SetGlobalVector(R, k.Ground); Shader.SetGlobalVector(C1, k.Cloud); Shader.SetGlobalVector(C2, k.CloudDark); Shader.SetGlobalVector(P, new Vector4(k.Stars, k.Cover, cloudSpeed, ambient)); }
    }
}
