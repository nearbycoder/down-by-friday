// 2D art lit like 3D: normal, roughness/occlusion and glow maps from bloodshot renders. Works on SpriteRenderer and on plain quads, with an ordinary camera and the ordinary (not 2D) URP renderer.
// Give layers real depth (z) and turn on shadow casting on the renderer (Kit.Gfx.CastShadow) for soft shadows between them.
Shader "Kit/Sprite"
{
    Properties
    {
        [PerRendererData] [MainTexture] _MainTex("Sprite", 2D) = "white" {} [MainColor] _Color("Tint", Color) = (1,1,1,1) [Normal] _NormalMap("Normal map", 2D) = "bump" {} _NormalScale("Normal strength", Range(0,3)) = 1
        _ORMMap("R occlusion, G roughness, B metal", 2D) = "white" {} _AO("Occlusion strength", Range(0,1)) = 1 _Roughness("Roughness", Range(0,1)) = .6 _Metallic("Metal", Range(0,1)) = 0 [HDR] _EmissionColor("Glow", Color) = (0,0,0,1) _EmissionMap("Glow map", 2D) = "white" {}
        _Noise("Noise breakup", Range(0,1)) = .25 _NoiseTile("Metres per noise tile", Float) = 3 _Wrap("Soft wrap", Range(0,1)) = .3 _ThroughColor("Light passing through", Color) = (1,.75,.35,0) _Thickness("How much passes", Range(0,2)) = 1 _ThicknessMap("Thin is white", 2D) = "white" {}
        _Rim("Edge light", Range(0,3)) = .8 _RimWidth("Edge width in texels", Float) = 3 _Cutoff("Shadow cutoff", Range(0,1)) = .5 _Flat("How much of the sun comes from the front", Range(0,1)) = .35 _Mirror("Planar reflection", Range(0,1)) = 0
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1) [HideInInspector] _Flip("Flip", Vector) = (1,1,1,1)
        [Enum(Off,0,On,1)] _ZWrite("Write depth", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" "PreviewType"="Plane" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Kit.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST; half4 _Color, _EmissionColor, _ThroughColor; half _NormalScale, _AO, _Roughness, _Metallic, _Noise, _NoiseTile, _Wrap, _Thickness, _Rim, _RimWidth, _Cutoff, _Flat, _Mirror, _ZWrite;
        CBUFFER_END
        float4 _MainTex_TexelSize; TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        struct A { float3 pos : POSITION; float2 uv : TEXCOORD0; half4 col : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha ZWrite [_ZWrite] Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            TEXTURE2D(_NormalMap); TEXTURE2D(_ORMMap); TEXTURE2D(_EmissionMap); TEXTURE2D(_ThicknessMap);
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; half4 col : COLOR; half3 r : TEXCOORD2; half3 u : TEXCOORD3; };
            V vert(A v) { UNITY_SETUP_INSTANCE_ID(v); V o; o.ws = TransformObjectToWorld(v.pos); o.cs = TransformWorldToHClip(o.ws); o.uv = v.uv*_MainTex_ST.xy+_MainTex_ST.zw; o.col = v.col*_Color; o.r = TransformObjectToWorldDir(half3(1, 0, 0)); o.u = TransformObjectToWorldDir(half3(0, 1, 0)); return o; }
            half4 frag(V i) : SV_Target
            {
                half4 b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv)*i.col; clip(b.a-.003); KitSurf s = (KitSurf)0; s.ws = i.ws; s.v = GetWorldSpaceNormalizeViewDir(i.ws); s.px = i.cs.xy; s.suv = GetNormalizedScreenSpaceUV(i.cs); half3 q = SAMPLE_TEXTURE2D(_NormalMap, sampler_MainTex, i.uv).xyz*2-1; q.xy *= _NormalScale*(1-_KitOffA.y);
                half3 f = normalize(cross(i.u, i.r)); f *= dot(f, s.v) < 0 ? -1 : 1; s.gn = f; s.n = normalize(i.r*q.x+i.u*q.y+f*max(sqrt(saturate(1-dot(q.xy, q.xy))), .05)); half4 orm = SAMPLE_TEXTURE2D(_ORMMap, sampler_MainTex, i.uv); half4 nz = KitN(i.ws.xy/_NoiseTile), nf = KitN(i.ws.xy/_NoiseTile*4.3); half noise = _Noise*(1-_KitOffA.x), rv = 1-_KitOffA.z;
                s.albedo = b.rgb*lerp(1, .6+.55*nz.r+.25*nf.g, noise); s.rough = _Roughness*lerp(1, orm.g, rv)*lerp(1, .7+.6*nf.r, noise*rv); s.metal = _Metallic*orm.b; s.ao = lerp(1, orm.r, _AO); s.wrap = _Wrap; s.through = _ThroughColor.rgb*_ThroughColor.a*_Thickness*SAMPLE_TEXTURE2D(_ThicknessMap, sampler_MainTex, i.uv).r; s.depth = .05; s.mirror = _Mirror; s.rim = 0; s.emission = _EmissionColor.rgb*SAMPLE_TEXTURE2D(_EmissionMap, sampler_MainTex, i.uv).rgb;
                half3 c = KitShade(s);
                // the sun of a side-on scene usually stands behind the stage: let part of it reach the front of the picture
                Light m = GetMainLight(); half sh = KitShadow(i.ws+f*.02, s.px); half3 l = normalize(half3(m.direction.x, m.direction.y, 0)+f*.75); c += _Flat*m.color*sh*lerp(1, s.ao, 1-_KitOffA.w)*(s.albedo*(1-s.metal)*saturate(dot(s.n, l))+KitSpec(s.n, s.v, l, s.rough, lerp(half3(.04, .04, .04), s.albedo, s.metal))*.5);
                // edge light from the outline itself, on the side that faces the sun
                half2 dir = normalize(half2(dot(m.direction, i.r), dot(m.direction, i.u))+1e-3); half2 px = _MainTex_TexelSize.xy*_RimWidth; half out1 = 1-SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv+dir*px).a, out2 = 1-SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv+dir*px*.4).a; half e = saturate(out1*.6+out2*.6)+.5*pow(1-saturate(dot(s.n, s.v)), 3)*step(.001, dot(q.xy, q.xy)); c += e*_Rim*(1-_KitOffC.x)*(m.color*.55*(.3+.7*sh)+_KitHorizon.rgb*.35)*(.35+.65*sqrt(b.rgb));
                return KitOut(c, i.ws, b.a);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half a : TEXCOORD1; };
            V vert(A v) { V o; float3 ws = TransformObjectToWorld(v.pos); o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, _LightDirection, _LightDirection))); o.uv = v.uv; o.a = v.col.a*_Color.a; return o; }
            half4 frag(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a*i.a-_Cutoff); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A v) { V o; o.cs = TransformObjectToHClip(v.pos); o.uv = v.uv; return o; }
            half4 frag(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a-_Cutoff); return i.cs.z; }
            ENDHLSL
        }
    }
}
