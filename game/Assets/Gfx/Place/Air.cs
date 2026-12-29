// The air pass (fog, shafts, dust in the beams, water light), the mirror under the street and the list of lamps. No renderer asset needs to know: the passes are handed to the camera each frame.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace DBF.Game
{
    /// <summary>Air.Use(camera) once. Quality: 0 low .. 3 ultra. Everything follows the lab switches (_LabA/_LabB/_LabC) by itself.</summary>
    [ExecuteAlways, DefaultExecutionOrder(500)]
    public sealed class Air : MonoBehaviour
    {
        public static Air Main { get; private set; } public Camera Eye;
        static int quality = 2; public static int Quality { get => quality; set { quality = Mathf.Clamp(value, 0, 3); Shader.SetGlobalVector("_DbfVol", new Vector4(Steps, .30f, .62f, .005f)); } }
        public static int Steps => quality >= 3 ? 40 : quality == 2 ? 26 : 14; static int Divide => quality >= 3 ? 2 : quality == 2 ? 2 : 3;
        /// <summary>Clock for everything that moves in the picture. Stops with the game; lab pictures set it by hand.</summary>
        public static float Clock;
        Material mat, plain; Walk pass, mirrorPass; Camera mirror; RenderTexture rt; static bool boundTex;
        static readonly int T = Shader.PropertyToID("_DbfT"), MirP = Shader.PropertyToID("_DbfMirP"), KMirP = Shader.PropertyToID("_KitMirrorP");

        public static Air Use(Camera c)
        {
            var a = c.GetComponent<Air>(); if (!a) a = c.gameObject.AddComponent<Air>(); a.Eye = c; c.allowHDR = true; var u = c.GetUniversalAdditionalCameraData(); u.renderPostProcessing = true; u.renderShadows = true; u.requiresDepthOption = CameraOverrideOption.On; u.dithering = true; c.clearFlags = CameraClearFlags.Skybox; Main = a; Post.Make(); return a;
        }
        void OnEnable() { Bind(); if (!Eye) Eye = GetComponent<Camera>(); Main = this; Boot(); pass = new Walk(); mirrorPass = new Walk { MirrorEye = true }; RenderPipelineManager.beginCameraRendering += Begin; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Begin; Shader.SetGlobalVector(MirP, new Vector4(-9999, 0, 0, 0)); Shader.SetGlobalVector(KMirP, new Vector4(-9999, 0, 0, 0)); Kill(mat); Kill(plain); if (mirror) { mirror.targetTexture = null; Kill(mirror.gameObject); } if (rt) { rt.Release(); Kill(rt); rt = null; } if (Main == this) Main = null; }
        // held here: a texture that only a shader knows is thrown away the next time unused assets are cleared
        static Texture2D Noise; internal static void Bind() { if (!Noise) Noise = Resources.Load<Texture2D>("DbfNoise"); if (Noise) Noise.hideFlags = HideFlags.DontUnloadUnusedAsset; Shader.SetGlobalTexture("_DbfNoise", Noise); }
        static void Kill(Object o) { if (!o) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
        /// <summary>Sensible values for every global, so nothing is black before the first Daylight.Set. Also switches the lab on when nobody has.</summary>
        public static void Boot()
        {
            if (Shader.GetGlobalVector(Lab.A) == Vector4.zero && Shader.GetGlobalVector(Lab.B) == Vector4.zero && Shader.GetGlobalVector(Lab.C) == Vector4.zero) Lab.Push(null); if (!boundTex || !Noise) { Bind(); Shader.SetGlobalTexture("_DbfMirTex", Texture2D.blackTexture); boundTex = true; }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { boundTex = false; Main = null; Clock = 0; Lamps.Clear(); }

        void LateUpdate() { if (!Application.isPlaying) return; Clock += Time.deltaTime; Tick(); Mirror(Eye.pixelWidth, Eye.pixelHeight, false); }
        /// <summary>Hands lamps, dust and time to the shaders. LateUpdate does it in play; lab pictures call it themselves.</summary>
        public void Tick() { if (Quality != (int)global::Kit.Gfx.Tier) Quality = (int)global::Kit.Gfx.Tier; Shader.SetGlobalFloat(T, Clock); Lamps.Push(Eye.transform.position); Post.Tick(Eye); }

        void Begin(ScriptableRenderContext _, Camera c)
        {
            bool eye = c == Eye; if (!eye && c != mirror) return; if (eye) KitFogOff(); if (!mat) { var s = Resources.Load<Shader>("DbfAir"); if (!s) return; mat = new Material(s) { hideFlags = HideFlags.DontSave }; plain = new Material(s) { hideFlags = HideFlags.DontSave }; mat.EnableKeyword("DBF_SHAFTS"); }
            var p = eye ? pass : mirrorPass; p.M = mat; p.Plain = plain; p.Div = Divide; p.Shafts = eye && quality > 0 && Shader.GetGlobalVector(Lab.C).y > .5f; var cau = Shader.GetGlobalVector("_DbfCau"); p.Water = eye && cau.z > .01f && Shader.GetGlobalVector(Lab.B).w > .5f; p.ConfigureInput(ScriptableRenderPassInput.Depth); c.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(p);
        }

        // the kit has its own fog feature on the renderer; ours replaces it
        static RenderPipelineAsset seen; static void KitFogOff() { var a = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (a == seen || !a) return; seen = a; foreach (var d in a.rendererDataList) if (d) foreach (var f in d.rendererFeatures) if (f is global::Kit.VolumetricFog && f.isActive) f.SetActive(false); }

        // ---------- the mirror: an ordinary camera turned over below the street, so winding stays right on every device
        public static float MirrorHeight = 0; public static bool MirrorOn = true; public static LayerMask MirrorMask = ~(1 << 4 | 1 << 5);
        public void Mirror(int w, int h, bool now)
        {
            var e = Eye; float y = MirrorHeight; var wet = Daylight.Wet; bool on = MirrorOn && e && e.transform.position.y > y + .05f && Shader.GetGlobalVector(Lab.B).z > .5f && (wet.y > .01f || wet.x > .05f || Shader.GetGlobalVector("_DbfCau").z > .01f || Place.HasSea);
            if (!on) { if (mirror) mirror.enabled = false; var no = new Vector4(-9999, 0, 0, 0); Shader.SetGlobalVector(MirP, no); Shader.SetGlobalVector(KMirP, no); return; }
            if (!mirror) { var g = new GameObject("Street mirror") { hideFlags = HideFlags.HideAndDontSave }; mirror = g.AddComponent<Camera>(); mirror.enabled = false; mirror.depth = -50; mirror.allowMSAA = false; mirror.allowHDR = true; var u = mirror.GetUniversalAdditionalCameraData(); u.renderPostProcessing = false; u.antialiasing = AntialiasingMode.None; u.requiresColorOption = CameraOverrideOption.Off; if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset ua && ua.rendererDataList.Length > 1) u.SetRenderer(1); }
            int k = quality >= 2 ? 2 : 3; w = Mathf.Max(64, w / k); h = Mathf.Max(64, h / k); if (!rt || rt.width != w || rt.height != h) { if (rt) { rt.Release(); Kill(rt); } rt = new RenderTexture(w, h, 24, SystemInfo.IsFormatSupported(GraphicsFormat.B10G11R11_UFloatPack32, GraphicsFormatUsage.Render) ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGBHalf) { name = "Street mirror", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; mirror.targetTexture = rt; }
            Shader.SetGlobalTexture("_DbfMirTex", rt); Shader.SetGlobalTexture("_KitMirrorTex", rt); var p4 = new Vector4(y, 1, 1f / w, 1f / h); Shader.SetGlobalVector(MirP, p4); Shader.SetGlobalVector(KMirP, p4); mirror.cullingMask = MirrorMask & e.cullingMask; mirror.clearFlags = CameraClearFlags.Skybox; mirror.GetUniversalAdditionalCameraData().renderShadows = quality >= 2;
            Vector3 F(Vector3 v) => new Vector3(v.x, -v.y, v.z); var p = e.transform.position; mirror.transform.SetPositionAndRotation(new Vector3(p.x, 2 * y - p.y, p.z), Quaternion.LookRotation(F(e.transform.forward), F(e.transform.up))); mirror.orthographic = e.orthographic; mirror.orthographicSize = e.orthographicSize; mirror.fieldOfView = e.fieldOfView; mirror.aspect = e.aspect; mirror.nearClipPlane = e.nearClipPlane; mirror.farClipPlane = e.farClipPlane; mirror.usePhysicalProperties = false; mirror.ResetProjectionMatrix(); mirror.lensShift = e.lensShift;
            var m = mirror.worldToCameraMatrix; Vector3 n = m.MultiplyVector(Vector3.up).normalized, o = m.MultiplyPoint(new Vector3(p.x, y + .01f, p.z)); mirror.projectionMatrix = mirror.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(o, n))); mirror.enabled = !now;
            if (now) { var rq = new RenderPipeline.StandardRequest { destination = rt }; if (RenderPipeline.SupportsRenderRequest(mirror, rq)) RenderPipeline.SubmitRenderRequest(mirror, rq); else mirror.Render(); }
        }

        sealed class Walk : ScriptableRenderPass
        {
            public Material M, Plain; public int Div; public bool Shafts, Water, MirrorEye; class Data { public Material M; public TextureHandle Src; public int Pass; } static readonly Vector4 whole = new Vector4(1, 1, 0, 0);
            public Walk() { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents; }
            public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
            {
                var res = f.Get<UniversalResourceData>(); var cam = f.Get<UniversalCameraData>(); if (!res.cameraDepthTexture.IsValid() || !M) return; if (Water) Step(g, "Water light", TextureHandle.nullHandle, res.activeColorTexture, M, 3, res, false);
                if (!Shafts) { Step(g, "Fog", TextureHandle.nullHandle, res.activeColorTexture, Plain, 2, res, false); return; }
                var d = new TextureDesc(Mathf.Max(32, cam.cameraTargetDescriptor.width / Div), Mathf.Max(32, cam.cameraTargetDescriptor.height / Div)) { format = GraphicsFormat.R16G16B16A16_SFloat, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Air" }; var a = g.CreateTexture(d); d.name = "Air soft"; var b = g.CreateTexture(d);
                Step(g, "Air walk", TextureHandle.nullHandle, a, M, 0, res, true); Step(g, "Air soften", a, b, M, 1, res, false); Step(g, "Air lay", b, res.activeColorTexture, M, 2, res, false);
            }
            static void Step(RenderGraph g, string n, TextureHandle src, TextureHandle to, Material m, int p, UniversalResourceData res, bool shadow)
            {
                using var b = g.AddRasterRenderPass<Data>(n, out var d, "Air.cs", 0); d.M = m; d.Src = src; d.Pass = p; if (src.IsValid()) b.UseTexture(src); b.UseTexture(res.cameraDepthTexture); if (shadow && res.mainShadowsTexture.IsValid()) b.UseTexture(res.mainShadowsTexture); b.UseAllGlobalTextures(true); b.SetRenderAttachment(to, 0, p >= 2 ? AccessFlags.ReadWrite : AccessFlags.Write);
                b.SetRenderFunc((Data q, RasterGraphContext x) => { if (q.Src.IsValid()) Blitter.BlitTexture(x.cmd, q.Src, whole, q.M, q.Pass); else Blitter.BlitTexture(x.cmd, whole, q.M, q.Pass); });
            }
        }
    }

    /// <summary>Light the ground, the dust and the air can see. Lamps.Add gives a real point light too when real = true. Brightness follows dusk when night = true.</summary>
    public static class Lamps
    {
        public sealed class One { public Vector3 At; public Color C; public float Reach = 8, Air = 1, Flicker, Power = 1, Seed; public bool NightOnly, On = true; public Light L; public Transform Follow; internal float now; }
        static readonly List<One> all = new List<One>(64); static readonly Vector4[] P = new Vector4[12], K = new Vector4[12]; static readonly int[] pick = new int[12]; static readonly float[] far = new float[12];
        public static int Count => all.Count;
        public static One Add(Vector3 at, Color c, float reach, bool nightOnly = true, bool real = true, Transform parent = null, float flicker = 0, float air = 1)
        {
            var o = new One { At = at, C = c, Reach = reach, NightOnly = nightOnly, Flicker = flicker, Air = air, Seed = at.x * 3.7f + at.z }; if (real) { var g = new GameObject("Lamp"); g.transform.SetParent(parent); g.transform.position = at; o.L = g.AddComponent<Light>(); o.L.type = LightType.Point; o.L.range = reach; o.L.shadows = LightShadows.None; float mx = Mathf.Max(c.maxColorComponent, .01f); o.L.color = new Color(c.r / mx, c.g / mx, c.b / mx).gamma; o.L.intensity = 0; } all.Add(o); return o;
        }
        public static void Remove(One o) { if (o == null) return; all.Remove(o); if (o.L) { if (Application.isPlaying) Object.Destroy(o.L.gameObject); else Object.DestroyImmediate(o.L.gameObject); } }
        public static void Clear() => all.Clear();
        internal static void Push(Vector3 eye)
        {
            int n = 0; for (int i = 0; i < all.Count; i++)
            {
                var o = all[i]; if (o.Follow) o.At = o.Follow.position; float t = Air.Clock; float f = o.Flicker <= 0 ? 1 : 1 - o.Flicker * (Mathf.PerlinNoise(t * 9, o.Seed) > .62f ? .85f : .12f * Mathf.PerlinNoise(t * 21, o.Seed + 9)); float want = o.On ? (o.NightOnly ? Mathf.Clamp01(Daylight.Night * 2.2f - .35f - .25f * Mathf.Repeat(o.Seed * .137f, 1)) : 1) * f * o.Power : 0; o.now = want; if (o.L) { o.L.enabled = want > .01f; o.L.intensity = want * o.C.maxColorComponent * 2.2f; } if (want <= .01f) continue;
                float dx = o.At.x - eye.x, d = dx * dx + Mathf.Max(0, o.At.z) * 30; if (n == 12 && d >= far[11]) continue; int j = n < 12 ? n++ : 11; while (j > 0 && far[j - 1] > d) { far[j] = far[j - 1]; pick[j] = pick[j - 1]; j--; } far[j] = d; pick[j] = i;
            }
            for (int i = 0; i < n; i++) { var o = all[pick[i]]; P[i] = o.At; P[i].w = o.Reach; K[i] = o.C * o.now; K[i].w = o.Air; } Shader.SetGlobalVectorArray("_DbfLampP", P); Shader.SetGlobalVectorArray("_DbfLampC", K); Shader.SetGlobalFloat("_DbfLamps", n);
        }
    }
}
