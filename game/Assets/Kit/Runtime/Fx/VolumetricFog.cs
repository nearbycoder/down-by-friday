using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Kit
{
    /// <summary>Light you can see in the air: marches through the shadow map at half size (a third on Medium) and lays the result over the picture along edges. Every tier also has the exact height fog inside the shaders, and Kit/Beam cones for Low.</summary>
    public class VolumetricFog : ScriptableRendererFeature
    {
        public Shader Shade; Material m; Walk pass;
#if UNITY_EDITOR
        /// <summary>Called by Kit.EditorTools.Setup for every tier.</summary>
        public void OnKitSetup(string tier) { Shade = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Kit/Shaders/KitShafts.shader"); SetActive(tier != "Low"); }
#endif
        public override void Create() { pass = new Walk { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing }; }
        protected override void Dispose(bool d) => CoreUtils.Destroy(m);
        public override void AddRenderPasses(ScriptableRenderer r, ref RenderingData d) { if (d.cameraData.cameraType != CameraType.Game || !Shade || !Gfx.Marches || !d.cameraData.postProcessEnabled) return; if (!m) m = CoreUtils.CreateEngineMaterial(Shade); Lamp.Push(d.cameraData.camera); pass.M = m; pass.ConfigureInput(ScriptableRenderPassInput.Depth); r.EnqueuePass(pass); }
        class Walk : ScriptableRenderPass
        {
            public Material M; class Data { public Material M; public TextureHandle Src; public int Pass; } static readonly Vector4 whole = new(1, 1, 0, 0);
            public override void RecordRenderGraph(RenderGraph g, ContextContainer f)
            {
                var res = f.Get<UniversalResourceData>(); var cam = f.Get<UniversalCameraData>(); if (!res.cameraDepthTexture.IsValid()) return; int k = Gfx.Tier >= Tier.High ? 2 : 3; var d = new TextureDesc(cam.cameraTargetDescriptor.width / k, cam.cameraTargetDescriptor.height / k) { format = GraphicsFormat.R16G16B16A16_SFloat, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Kit shafts" }; var a = g.CreateTexture(d); d.name = "Kit shafts soft"; var b = g.CreateTexture(d);
                Step(g, "Kit shafts walk", TextureHandle.nullHandle, a, 0, res, true); Step(g, "Kit shafts soften", a, b, 1, res, false); Step(g, "Kit shafts lay", b, res.activeColorTexture, 2, res, false);
            }
            void Step(RenderGraph g, string n, TextureHandle src, TextureHandle to, int p, UniversalResourceData res, bool shadow)
            {
                using var b = g.AddRasterRenderPass<Data>(n, out var d, "VolumetricFog.cs", 0); d.M = M; d.Src = src; d.Pass = p; if (src.IsValid()) b.UseTexture(src); b.UseTexture(res.cameraDepthTexture); if (shadow && res.mainShadowsTexture.IsValid()) b.UseTexture(res.mainShadowsTexture); b.UseAllGlobalTextures(true); b.SetRenderAttachment(to, 0, p == 2 ? AccessFlags.ReadWrite : AccessFlags.Write);
                b.SetRenderFunc((Data q, RasterGraphContext x) => { if (q.Src.IsValid()) Blitter.BlitTexture(x.cmd, q.Src, whole, q.M, q.Pass); else Blitter.BlitTexture(x.cmd, whole, q.M, q.Pass); });
            }
        }
    }
}
