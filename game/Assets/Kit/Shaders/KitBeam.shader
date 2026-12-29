// A light shaft without ray marching, for the low tier and web phones: a cone or a strip whose edges, ends and meeting with the world all fade out.
Shader "Kit/Beam"
{
    Properties { [HDR] _BaseColor("Colour", Color) = (1,.85,.6,.35) _Fall("Fade along it", Range(.2,4)) = 1.2 _Edge("Edge softness", Range(.5,6)) = 2.2 _Dust("Dust", Range(0,1)) = .5 _Strip("Flat strip instead of cone", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One One ZWrite Off Cull Off ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Kit.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor; half _Fall, _Edge, _Dust, _Strip;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            V vert(float3 p : POSITION, half3 n : NORMAL, float2 uv : TEXCOORD0) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(n); o.uv = uv; return o; }
            half4 frag(V i) : SV_Target { float3 v = GetWorldSpaceNormalizeViewDir(i.ws); half e = _Strip > .5 ? pow(saturate(1-abs(i.uv.x*2-1)), _Edge) : pow(abs(dot(normalize(i.n), v)), _Edge); half a = e*pow(saturate(1-i.uv.y), _Fall)*saturate(i.uv.y*12); a *= lerp(1, KitN(i.ws.xy*.11+i.ws.zz*.07+_Time.y*.01).r*1.6, _Dust)*(1-_KitOffC.y)*saturate(length(_WorldSpaceCameraPos-i.ws)*.5); return half4(_BaseColor.rgb*_BaseColor.a*a, 0); }
            ENDHLSL
        }
    }
}
