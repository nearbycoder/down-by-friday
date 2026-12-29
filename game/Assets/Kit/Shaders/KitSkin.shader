// Things light gets into: leaves, wings, wax, skin, snow, petals, cloth. Two-sided and cut out by alpha.
Shader "Kit/Skin"
{
    Properties
    {
        [Header(Colour)] [MainTexture] _BaseMap("Base map", 2D) = "white" {} [MainColor] _BaseColor("Colour", Color) = (1,1,1,1) _BaseColor2("Second colour, mixed in by noise", Color) = (.8,.8,.7,1)
        _VertexColor("Use vertex colour", Range(0,1)) = 0 _Vary("Brightness differs per object", Range(0,1)) = 0 _Cutoff("Cutoff", Range(0,1)) = .4
        [Header(Maps)] [Normal] _NormalMap("Normal map", 2D) = "bump" {} _NormalScale("Normal strength", Range(0,3)) = 1
        _ORMMap("R occlusion, G roughness, B metal", 2D) = "white" {} _AO("Occlusion strength", Range(0,1)) = 1 _Roughness("Roughness", Range(0,1)) = .55 _Metallic("Metal", Range(0,1)) = 0
        [HDR] _EmissionColor("Glow", Color) = (0,0,0,1) _EmissionMap("Glow map", 2D) = "white" {}
        [Enum(UV,0,World,1,Object,2)] _Triplanar("Map from", Float) = 0 _Tile("Metres per tile", Float) = 2
        [Header(Noise)] _Noise("Noise breakup", Range(0,1)) = .6 _NoiseTile("Metres per noise tile", Float) = 3 _NoiseBump("Noise bumps", Range(0,3)) = .3
        [Header(Weather)] _Wetness("Wetness", Range(0,1)) = 0 _CoverAmount("Snow or moss", Range(0,1)) = 0 _CoverColor("Cover colour", Color) = (.86,.9,.97,1) _CoverRough("Cover roughness", Range(0,1)) = .55 _Sparkle("Sparkle", Range(0,3)) = 0
        [Header(Light)] _Wrap("Soft wrap", Range(0,1)) = .35 _ThroughColor("Light passing through", Color) = (1,.75,.35,1) _Thickness("How much passes", Range(0,2)) = 1 _ThicknessMap("Thin is white", 2D) = "white" {} _Depth("Metres of body it crosses", Float) = .12
        _Rim("Edge light", Range(0,3)) = .6 _Mirror("Planar reflection", Range(0,1)) = 0
        [Header(Motion)] _Wind("Sway in metres", Float) = 0 _WindScale("Sway per metre of height", Float) = .5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex KitVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "KitSurface.hlsl"
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target { UNITY_SETUP_INSTANCE_ID(i); half alpha; KitSurf s = KitBuild(i, front, alpha); clip(alpha-_Cutoff); return KitOut(KitShade(s), i.ws, 1); }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "KitSurface.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            V vert(A v) { V o = KitVert(v); o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.ws, o.n, _LightDirection))); return o; }
            half4 frag(V i) : SV_Target { UNITY_SETUP_INSTANCE_ID(i); clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a*_BaseColor.a-_Cutoff); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex KitVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "KitSurface.hlsl"
            half4 frag(V i) : SV_Target { UNITY_SETUP_INSTANCE_ID(i); clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a*_BaseColor.a-_Cutoff); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex KitVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "KitSurface.hlsl"
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target { UNITY_SETUP_INSTANCE_ID(i); clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a*_BaseColor.a-_Cutoff); return half4(normalize(i.n)*(front ? 1 : -1), 0); }
            ENDHLSL
        }
    }
}
