// Smoke, dust, spray, embers. Lit by sun, sky and lamps as if every puff were a ball; fades where it meets the world. Without a texture it draws its own soft puff.
Shader "Kit/Particle"
{
    Properties
    {
        [MainTexture] _BaseMap("Sprite", 2D) = "white" {} [HDR] _BaseColor("Colour", Color) = (1,1,1,1) _Lit("Lit by the scene", Range(0,1)) = 1 _Glow("Glow (times vertex colour)", Range(0,40)) = 0 _Soft("Metres of soft edge", Float) = .4 _Puff("Draw own puff", Range(0,1)) = 1 _Ragged("Ragged edge", Range(0,1)) = .6 _Through("Light from behind", Range(0,2)) = .8
        [Enum(Alpha,10,Add,1)] _Dst("Blend", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Blend SrcAlpha [_Dst] ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_vertex _ _ADDITIONAL_LIGHTS
            #include "Kit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half _Lit, _Glow, _Soft, _Puff, _Ragged, _Through, _Dst;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct A { float3 pos : POSITION; float2 uv : TEXCOORD0; half4 col : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; half4 col : COLOR; half3 lamp : TEXCOORD2; float seed : TEXCOORD3; };
            V vert(A v)
            {
                UNITY_SETUP_INSTANCE_ID(v); V o; o.ws = TransformObjectToWorld(v.pos); o.cs = TransformWorldToHClip(o.ws); o.uv = v.uv; o.col = v.col*_BaseColor; o.lamp = 0; o.seed = v.col.a*7.3;
                #if defined(_ADDITIONAL_LIGHTS)
                uint n = min(GetAdditionalLightsCount(), 4u); for (uint k = 0u; k < n; k++) { Light l = GetAdditionalLight(k, o.ws, half4(1, 1, 1, 1)); o.lamp += l.color*l.distanceAttenuation*.5; }
                #endif
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                float2 q = i.uv*2-1; half r2 = dot(q, q); half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half4 nz = KitN0(i.uv*.31+i.seed+i.ws.xz*.03); half puff = saturate(1-r2); puff *= puff; puff = saturate(puff*(1+_Ragged*(nz.r-.5)*3)-_Ragged*.12*r2); half a = t.a*lerp(1, puff, _Puff)*i.col.a;
                if (!KIT_LOW && _Soft > 0) { float raw = SampleSceneDepth(GetNormalizedScreenSpaceUV(i.cs)); float d = unity_OrthoParams.w > .5 ? 99 : LinearEyeDepth(raw, _ZBufferParams)+TransformWorldToView(i.ws).z; a *= saturate(d/_Soft); } a *= saturate(length(_WorldSpaceCameraPos-i.ws)*.8-.2); clip(a-.002);
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws); half3 up = UNITY_MATRIX_V[1].xyz, right = UNITY_MATRIX_V[0].xyz; half3 n = normalize(right*(q.x+(nz.b-.5)*2)+up*(q.y+(nz.a-.5)*2)+v*sqrt(saturate(1-r2)+.05)); Light m = GetMainLight(); half sh = KitShadowTap(i.ws); half3 alb = t.rgb*i.col.rgb;
                half3 lit = alb*(m.color*sh*(saturate(dot(n, m.direction)*.6+.4)*.8+_Through*(1-_KitOffB.y)*pow(saturate(dot(-v, m.direction)), 4)*(1-a*.6)*1.5)+KitAmbient(n)*.9+i.lamp); half3 c = lerp(alb, lit, _Lit)+alb*_Glow; if (_Dst < 2) return half4(max(c, 0)*(1-saturate(_KitFog.x*length(_WorldSpaceCameraPos-i.ws)*.6)), a); return KitOut(c, i.ws, a);
            }
            ENDHLSL
        }
    }
}
