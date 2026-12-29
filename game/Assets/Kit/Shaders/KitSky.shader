// The sky: gradient, sun or moon, stars, aurora, two decks of cloud lit from the sun's side. Colours come from Kit.Sky.
Shader "Kit/Sky"
{
    Properties { _Aurora("Aurora", Range(0,1)) = 0 _CloudScale("Cloud size", Float) = 1 _Disc("Sun disc", Range(0,4)) = 1 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Kit.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Aurora, _CloudScale, _Disc;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            // smooth between texels with no corners, because at this size the texels would show
            float2 Cub(float2 u) { u = u*512-.5; float2 i = floor(u), f = u-i, g = 1-f; float2 w0 = g*g*g/6, w1 = (4-6*f*f+3*f*f*f)/6, w3 = f*f*f/6, w2 = 1-w0-w1-w3, a = w0+w1, b = w2+w3, p = (i-.5+w1/a)/512, q = (i+1.5+w3/b)/512; return a.y*(a.x*KitN0(float2(p.x, p.y)).rg+b.x*KitN0(float2(q.x, p.y)).rg)+b.y*(a.x*KitN0(float2(p.x, q.y)).rg+b.x*KitN0(float2(q.x, q.y)).rg); }
            float Fbm(float2 u, float f)
            {
                float t = _Time.y*.0016*_KitSkyP.z; float2 v = float2(u.x*.80-u.y*.60, u.x*.60+u.y*.80), w = float2(u.x*.31+u.y*.95, -u.x*.95+u.y*.31); v += (Cub(w*1.6+t*.7)-.5)*.055;
                float a = Cub(v+t).r, b = lerp(Cub(w*3.1-t*1.4).r, .5, smoothstep(.7, 2.2, f*3.1)), c = lerp(Cub((v+w)*5.2+t*2).g, .5, smoothstep(.35, 1.3, f*7.3)); b = 1-abs(b*2-1); return a*.60+b*.24+c*.16;
            }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float3 c = KitSkyBase(d); float s = saturate(dot(d, _KitSunDir.xyz));
                if (_KitSkyP.x > .01 && d.y > 0) { float3 q = d*170, f = floor(q); float h = KitHash(f.xy+f.z*17.3); float2 o = float2(KitHash(f.yx+3.1), KitHash(f.xz+7.7)); float st = smoothstep(.978, 1, h)*smoothstep(.32, 0, length(frac(q).xy-.3-o*.4)); c += st*_KitSkyP.x*(1.2+.8*sin(_Time.y*3+h*900))*saturate(d.y*4)*lerp(float3(1, .85, .7), float3(.75, .88, 1.2), o.x)*1.5; }
                if (_Aurora > 0 && d.y > .03) { float2 u = d.xz/(d.y+.25); float band = KitN0(u*.06+_Time.y*.002).r, cur = KitN0(float2(u.x*.35+band*.6, u.y*.03+_Time.y*.004)).r; float x = smoothstep(.12, 0, abs(band-.5))*(.35+cur*1.3)*smoothstep(.03, .3, d.y)*smoothstep(1, .5, d.y); c += _Aurora*x*lerp(float3(.08, .9, .45), float3(.45, .15, .9), saturate(d.y*1.5))*.9; }
                c += _KitSunCol.rgb*smoothstep(.99955, .99985, s)*7*_Disc*saturate(_KitSunDir.y*14+.8);
                if (d.y > .012)
                {
                    float2 u = d.xz/(d.y+.21)*.115/_CloudScale, du = fwidth(u)*512; float fw = max(du.x, du.y), k = Fbm(u, fw), cover = 1-_KitSkyP.y, a = smoothstep(cover*.62+.12, cover*.62+.32, k), k2 = Fbm(u+_KitSunDir.xz*.020, fw), lit = saturate((k-k2)*4.2+.52), fade = smoothstep(.012, .16, d.y);
                    float3 cc = lerp(_KitCloudDark.rgb, _KitCloudCol.rgb, lit)+_KitGlow.rgb*pow(s, 9)*1.5*(1-a*.6); c = lerp(c, cc, a*fade*.94); float2 w = d.xz/(d.y+.22)*float2(.05, .16), dw = fwidth(w)*512; float ci = smoothstep(.50, .80, Fbm(w+4.3, max(dw.x, dw.y)))*.42*fade*(1-a)*saturate(_KitSkyP.y*3); c = lerp(c, _KitCloudCol.rgb*1.05, ci);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
