// Glass, ice, gems, bottles. Bends what is behind it, soaks up colour with thickness, splits light a little at the edge.
Shader "Kit/Glass"
{
    Properties
    {
        [MainColor] _BaseColor("Colour of thick glass", Color) = (.55,.85,.8,1) _Absorb("Absorption", Range(0,6)) = 1.6 _Roughness("Roughness", Range(0,1)) = .04 _Bend("Refraction", Range(0,1)) = .35 _Split("Dispersion", Range(0,1)) = .3
        [Normal] _NormalMap("Normal map", 2D) = "bump" {} _NormalScale("Normal strength", Range(0,3)) = 1 _NoiseBump("Waviness", Range(0,3)) = .25 _NoiseTile("Metres per noise tile", Float) = 1.5
        _Rim("Edge light", Range(0,3)) = 1 _ThroughColor("Glow with light behind", Color) = (.6,1,.9,1) [HDR] _EmissionColor("Glow", Color) = (0,0,0,1) _Alpha("Opacity on the low tier", Range(0,1)) = .45 _Mirror("Planar reflection", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Kit.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _NormalMap_ST; half4 _BaseColor, _ThroughColor, _EmissionColor; half _Absorb, _Roughness, _Bend, _Split, _NormalScale, _NoiseBump, _NoiseTile, _Rim, _Alpha, _Mirror, _Cull;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            struct A { float3 pos : POSITION; half3 nor : NORMAL; half4 tan : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; float3 os : TEXCOORD2; float2 uv : TEXCOORD3; half4 t : TEXCOORD4; };
            V vert(A v) { UNITY_SETUP_INSTANCE_ID(v); V o; o.ws = TransformObjectToWorld(v.pos); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.nor); o.os = v.pos; o.uv = v.uv*_NormalMap_ST.xy+_NormalMap_ST.zw; o.t = half4(TransformObjectToWorldDir(v.tan.xyz), v.tan.w*GetOddNegativeScale()); return o; }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                KitSurf s = (KitSurf)0; s.ws = i.ws; s.v = GetWorldSpaceNormalizeViewDir(i.ws); s.gn = normalize(i.n)*(front ? 1 : -1); s.px = i.cs.xy; s.suv = GetNormalizedScreenSpaceUV(i.cs); half nk = 1-_KitOffA.y;
                half4 nz = KitN((i.os.xy+i.os.zz*.7)/_NoiseTile); half3 q; q.xy = (SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv).xy*2-1)*_NormalScale*nk; half3 tg = i.t.xyz, n = s.gn; if (dot(tg, tg) > .01) n += tg*q.x+cross(s.gn, tg)*i.t.w*q.y; n = normalize(n+(half3(nz.b, nz.g, nz.a)-.5)*_NoiseBump*nk*(1-_KitOffA.x)); s.n = n; s.rough = max(_Roughness, .02)*lerp(1, .5+nz.r, 1-_KitOffA.z);
                half nv = saturate(dot(n, s.v)); half thick = lerp(1, .25, nv); half3 sigma = -log(max(_BaseColor.rgb, .02)); half3 absorb = exp(-sigma*thick*_Absorb); half3 vn = TransformWorldToViewDir(n);
                half3 c; half a = 1; 
                if (KIT_LOW) { c = KitEnvLight(refract(-s.v, n, .75), .2)*absorb; a = lerp(_Alpha, 1, 1-nv); }
                else
                {
                    float2 off = -vn.xy*_Bend*.16*(1.1-nv*.6)*float2(1/max(_ScreenParams.x/_ScreenParams.y, .5), 1); half k = _Split*.35; float2 u = s.suv; half blur = s.rough*4;
                    c.r = SampleSceneColor(saturate(u+off*(1-k))).r; c.g = SampleSceneColor(saturate(u+off)).g; c.b = SampleSceneColor(saturate(u+off*(1+k))).b; c *= absorb;
                }
                Light m = GetMainLight(); half sh = KitShadow(i.ws, s.px), back = pow(saturate(dot(-s.v, normalize(m.direction+n*.5))), 3); half3 f0 = .04; half fr = .04+.96*pow(1-nv, 5);
                float3 r = reflect(-s.v, n); half3 env = KitEnvLight(r, s.rough); half mir = _Mirror*KitMirrorOn(i.ws); if (mir > 0) env = lerp(env, KitMirror(s.suv, (n.xz-s.gn.xz)*float2(.1, .25), s.rough*6), mir); c = lerp(c, env, fr); 
                c += KitSpec(n, s.v, m.direction, s.rough, f0)*m.color*sh*saturate(dot(n, m.direction))*1.5; c += _ThroughColor.rgb*_ThroughColor.a*absorb*m.color*(1-_KitOffB.y)*(back*.55+.10*(1-nv)*(1-nv)); c += pow(1-nv, 3)*_Rim*(1-_KitOffC.x)*(_KitHorizon.rgb*.35+m.color*.12*(.4+.6*sh))*lerp(half3(1, 1, 1), absorb, .5);
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount(); for (uint l = 0u; l < count; l++) { Light x = GetAdditionalLight(l, i.ws, half4(1, 1, 1, 1)); half at = x.distanceAttenuation; c += x.color*at*(KitSpec(n, s.v, x.direction, s.rough, f0)*saturate(dot(n, x.direction))*1.5+_ThroughColor.rgb*_ThroughColor.a*absorb*(1-_KitOffB.y)*(.12+pow(saturate(dot(-s.v, normalize(x.direction+n*.5))), 3))); }
                #endif
                return KitOut(c+_EmissionColor.rgb, i.ws, a);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; struct V { float4 cs : SV_POSITION; float nl : TEXCOORD0; };
            V vert(float3 p : POSITION, float3 n : NORMAL) { V o; float3 ws = TransformObjectToWorld(p), wn = TransformObjectToWorldNormal(n); o.nl = abs(dot(wn, _LightDirection)); o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, wn, _LightDirection))); return o; }
            // a light shadow: dense at the edges of the glass, thin in the middle
            half4 frag(V i) : SV_Target { clip(1-i.nl-.35-.4*InterleavedGradientNoise(i.cs.xy, 0)); return 0; }
            ENDHLSL
        }
    }
}
