using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kit
{
    /// <summary>
    /// A true mirrored scene for a flat surface at this object's height: water, ice, wet ground, polished floor. One at a time in view; the nearest wins.
    /// It is an ordinary camera turned over below the surface, not a mirrored one, so winding stays right on every API. The picture comes out left to right and the shaders read it backwards.
    /// Put the surface itself on a layer that Mask leaves out (layer 4, Water, by default).
    /// </summary>
    [ExecuteAlways]
    public class PlanarReflection : MonoBehaviour
    {
        [Range(0, 1)] public float Strength = 1; public LayerMask Mask = ~(1 << 4); [Tooltip("Metres from which it fades out")] public float Far = 200; [Tooltip("0 leaves it to the quality tier: half size, a third on Low")] public int Divide; public Camera Eye; public bool Shadows;
        Camera c; RenderTexture rt; float bias; static PlanarReflection now; static readonly int Tex = Shader.PropertyToID("_KitMirrorTex"), P = Shader.PropertyToID("_KitMirrorP"); static readonly Plane[] planes = new Plane[6]; Renderer body;
        public RenderTexture Picture => rt;
        void OnEnable() { body = GetComponent<Renderer>(); RenderPipelineManager.beginCameraRendering += Begin; RenderPipelineManager.endCameraRendering += End; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.endCameraRendering -= End; if (now == this) { now = null; Shader.SetGlobalVector(P, new Vector4(-9999, 0, 0, 0)); } if (c) { c.targetTexture = null; if (Application.isPlaying) Destroy(c.gameObject); else DestroyImmediate(c.gameObject); } if (rt) { rt.Release(); if (Application.isPlaying) Destroy(rt); else DestroyImmediate(rt); rt = null; } }
        void Begin(ScriptableRenderContext _, Camera q) { if (q != c) return; bias = QualitySettings.lodBias; QualitySettings.lodBias = bias * .4f; Gfx.MirrorPass(true); }
        void End(ScriptableRenderContext _, Camera q) { if (q != c) return; QualitySettings.lodBias = bias; Gfx.MirrorPass(false); }
        void LateUpdate() { if (!Application.isPlaying) return; var e = Eye ? Eye : Camera.main; if (e) Frame(e, e.pixelWidth, e.pixelHeight, false); }
        float Away(Vector3 p) => body ? Mathf.Sqrt(body.bounds.SqrDistance(p)) : Mathf.Abs(p.y - transform.position.y);
        /// <summary>Takes the picture for this eye. LateUpdate does it for you; editor captures call it with at once = true.</summary>
        public void Frame(Camera eye, int w, int h, bool atOnce)
        {
            var p = eye.transform.position; float y = transform.position.y, d = Away(p); GeometryUtility.CalculateFrustumPlanes(eye, planes); bool on = Gfx.Is(Technique.Reflection) && Strength > 0 && (eye.orthographic || p.y > y + .02f) && d < Far && (!body || GeometryUtility.TestPlanesAABB(planes, body.bounds)); if (on && now && now != this && now.isActiveAndEnabled && now.c && now.c.enabled && now.Away(p) < d) on = false;
            if (!on) { if (c) c.enabled = false; if (now == this) { now = null; Shader.SetGlobalVector(P, new Vector4(-9999, 0, 0, 0)); } return; } now = this; if (!c) Make();
            int k = Divide > 0 ? Divide : Gfx.Tier == Tier.Low ? 3 : 2; w = Mathf.Max(64, w / k); h = Mathf.Max(64, h / k); if (!rt || rt.width != w || rt.height != h) { if (rt) { rt.Release(); if (Application.isPlaying) Destroy(rt); else DestroyImmediate(rt); } rt = new RenderTexture(w, h, 24, SystemInfo.IsFormatSupported(GraphicsFormat.B10G11R11_UFloatPack32, GraphicsFormatUsage.Render) ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGBHalf) { name = "Kit mirror", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; c.targetTexture = rt; }
            Shader.SetGlobalTexture(Tex, rt); Shader.SetGlobalVector(P, new Vector4(y, Strength * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(Far * .7f, Far, d)), 1f / w, 1f / h)); c.cullingMask = Mask & eye.cullingMask; c.clearFlags = eye.clearFlags; c.backgroundColor = eye.backgroundColor; c.GetUniversalAdditionalCameraData().renderShadows = Shadows || Gfx.Tier == Tier.Ultra;
            Vector3 M(Vector3 v) => new(v.x, -v.y, v.z); c.transform.SetPositionAndRotation(new Vector3(p.x, 2 * y - p.y, p.z), Quaternion.LookRotation(M(eye.transform.forward), M(eye.transform.up))); c.orthographic = eye.orthographic; c.orthographicSize = eye.orthographicSize; c.fieldOfView = eye.fieldOfView; c.aspect = eye.aspect; c.nearClipPlane = eye.nearClipPlane; c.farClipPlane = eye.farClipPlane; c.ResetProjectionMatrix();
            // cut away everything under the surface
            var m = c.worldToCameraMatrix; Vector3 n = m.MultiplyVector(Vector3.up).normalized, o = m.MultiplyPoint(new Vector3(p.x, y - .03f, p.z)); if (!eye.orthographic || Mathf.Abs(n.z) > .05f) c.projectionMatrix = c.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(o, n))); c.enabled = !atOnce;
            if (atOnce) { var rq = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt }; if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(c, rq)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(c, rq); else c.Render(); }
        }
        void Make()
        {
            var g = new GameObject("Kit mirror camera") { hideFlags = HideFlags.HideAndDontSave }; c = g.AddComponent<Camera>(); c.enabled = false; c.depth = -50; c.allowHDR = true; c.allowMSAA = false; var u = c.GetUniversalAdditionalCameraData(); u.renderPostProcessing = false; u.antialiasing = AntialiasingMode.None; u.requiresDepthOption = CameraOverrideOption.Off; u.requiresColorOption = CameraOverrideOption.Off; u.SetRenderer(1);
        }
    }
}
