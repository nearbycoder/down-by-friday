// Lakes, sea, ponds, puddles and (with Side on) water seen from the side in a 2D game. The mirrored scene comes from PlanarReflection.
Shader "Kit/Water"
{
    Properties
    {
        _Deep("Deep", Color) = (.012,.075,.095,1) _Shallow("Shallow", Color) = (.10,.36,.33,1) _Clear("Metres you can see down", Float) = 2.5 _Wave("Ripples", Range(0,2)) = .6 _WaveTile("Metres per ripple tile", Float) = 6 _Flow("Flow xz", Vector) = (.03,.02,0,0) _Swell("Swell height", Float) = 0
        _Foam("Foam", Range(0,2)) = .8 _FoamWidth("Foam width in metres", Float) = .35 _Glitter("Sun glitter", Range(0,3)) = 1 _Reflect("Reflection", Range(0,1)) = 1 [Toggle] _Side("Seen from the side", Float) = 0 _Bend("Refraction", Range(0,1)) = .3 _RippleA("Ring: x z radius strength", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite On Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Kit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Deep, _Shallow; float4 _Flow, _RippleA; float _Clear, _Wave, _WaveTile, _Swell, _Foam, _FoamWidth, _Glitter, _Reflect, _Side, _Bend;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half4 col : TEXCOORD1; };
            float4 _KitRipples[16]; // x, z, age 0..1, strength: written by Kit.Water.Splash
            V vert(float3 p : POSITION, half4 c : COLOR) { V o; o.ws = TransformObjectToWorld(p); if (_Swell > 0) { float t = _Time.y; o.ws.y += _Swell*(sin(o.ws.x*.35+t*1.1)*.5+sin(o.ws.z*.52+o.ws.x*.21+t*.8)*.5); } o.cs = TransformWorldToHClip(o.ws); o.col = c; return o; }
            float KitEye(float raw, float2 suv) { if (unity_OrthoParams.w > .5) { 
                #if UNITY_REVERSED_Z
                raw = 1-raw;
                #endif
                return lerp(_ProjectionParams.y, _ProjectionParams.z, raw); } return LinearEyeDepth(raw, _ZBufferParams); }
            half4 frag(V i) : SV_Target
            {
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws); float dist = length(_WorldSpaceCameraPos-i.ws), t = _Time.y, f = exp(-dist*.012); float2 suv = GetNormalizedScreenSpaceUV(i.cs); bool side = _Side > .5; float2 p = (side ? i.ws.xy*float2(1, 3) : i.ws.xz)/_WaveTile;
                half4 a = KitN(p*.31+t*_Flow.xy*.4), b = KitN(p*.83-t*(_Flow.yx+.011)), e = KitN(p*2.3+t*(_Flow.xy+.023)); float2 g = ((a.ba-.5)*1.0+(b.ba-.5)*.9+(e.ba-.5)*.7*f)*_Wave*(1-_KitOffA.y)*(1-.0*_KitOffA.x);
                // rings from things that touched the water
                [loop] for (int k = 0; k < 16; k++) { float4 w = _KitRipples[k]; if (w.w > 0) { float2 d = (side ? i.ws.xx-w.xx : i.ws.xz-w.xy); float r = length(d)+.001, ring = w.z*3; g += d/r*sin((r-ring)*14)*exp(-abs(r-ring)*4)*(1-w.z)*w.w; } }
                float3 n = side ? normalize(float3(g.x, g.y+.35, -1)) : normalize(float3(g.x, 1.3, g.y)); if (!side && dot(n, v) < 0 && v.y > 0) n = float3(0, 1, 0); half nv = saturate(dot(n, v)); half fr = side ? .55 : .02+.98*pow(1-nv, 5); Light m = GetMainLight(); half sh = KitShadow(i.ws, i.cs.xy);
                float depth = 3; half3 c; half alpha = 1; half3 lit = m.color*.30*(.35+.65*sh)+_KitZenith.rgb*.55+_KitHorizon.rgb*.25; float2 bend = g*_Bend*.12*saturate(4/(dist+2));
                if (KIT_LOW) { depth = lerp(3, .1, i.col.r < .999 ? i.col.r : 0); half s = exp(-depth/_Clear*1.6); c = lerp(_Deep.rgb, _Shallow.rgb, s)*lit; alpha = saturate(1-s*.6+fr); }
                else
                {
                    float eye = -TransformWorldToView(i.ws).z, d0 = KitEye(SampleSceneDepth(suv), suv)-eye, d1 = KitEye(SampleSceneDepth(suv+bend), suv)-eye; float2 bu = d1 > 0 ? suv+bend : suv; float th = max(d1 > 0 ? d1 : d0, 0); depth = max(d0, 0)*lerp(1, saturate(v.y+.15), .8); half3 T = exp(-th/_Clear*half3(1.9, .75, .62)); half3 under = SampleSceneColor(bu); c = under*T+lerp(_Shallow.rgb, _Deep.rgb, saturate(th/_Clear*.5))*lit*(1-T);
                }
                float3 r = reflect(-v, n); r.y = abs(r.y)+.01; half3 sky = KitEnvLight(normalize(r), .05); half mir = KitMirrorOn(i.ws)*_Reflect; if (side) mir = _KitMirrorP.y*(1-_KitOffB.z)*_Reflect; if (mir > 0) sky = lerp(sky, KitMirror(suv, side ? g*float2(.05, .02) : g*float2(.07, .22)*saturate(6/(dist+4)+.12), .6+1.5*(1-f)), mir); c = lerp(c, sky, fr);
                // glitter: many small mirrors instead of one smooth lobe
                float s = saturate(dot(normalize(v+m.direction), normalize(n+float3(e.b-.5, 0, e.a-.5)*.25))); c += m.color*sh*_Glitter*(pow(s, 700)*14*smoothstep(.35, .75, e.g+b.g*.4)+pow(s, 120)*.45);
                half foam = saturate(1-depth/max(_FoamWidth, .01)); foam = smoothstep(.45, .75, foam*.8+(KitN(p*2.1+t*.02).g-.5)*.9*foam+.25*foam*sin(depth/_FoamWidth*9-t*1.6)); if (side) foam = 0; c = lerp(c, (m.color*.5*(.4+.6*sh)+KitAmbient(float3(0, 1, 0)))*.75, foam*saturate(_Foam)); return KitOut(c, i.ws, saturate(alpha+foam));
            }
            ENDHLSL
        }
    }
}
