// Air you can see: sunlight marched through the shadow map near the building, exact height fog behind it, clouds of dust, glow round lamps, and water light on walls. All read from the depth texture, so every opaque thing gets it.
Shader "Hidden/DBF/Air"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #include "../Shaders/Air.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float4 _DbfVol;                // steps, brightness, forward glow, haze in the slab
        float4 _DbfPuff[16]; float _DbfPuffs; float4 _DbfPuffCol; // xyz radius
        float4 _DbfPuffK[16];          // density
        float Raw(float2 uv) { float raw = SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
            raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
            #endif
            return raw; }
        bool Far(float raw) {
            #if UNITY_REVERSED_Z
            return raw < 1e-6;
            #else
            return raw > .999999;
            #endif
        }
        void Ray(float2 uv, out float3 eye, out float3 d, out float len, out bool sky)
        {
            float raw = Raw(uv); sky = Far(raw); float3 end = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP); eye = ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP); d = end-eye; len = length(d); d /= max(len, 1e-3);
        }
        ENDHLSL
        Pass
        {   // rgb: light scattered towards the eye, a: how far the pixel is
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            float4 frag(Varyings i) : SV_Target
            {
                float3 eye, d; float len; bool sky; Ray(i.texcoord, eye, d, len, sky); int N = (int)_DbfVol.x; float jit = InterleavedGradientNoise(i.positionCS.xy, 0);
                // only the slab of street and building is walked: all the steps go where the beams are
                float dz = abs(d.z) < .05 ? .05 : d.z; float t0 = clamp((-17-eye.z)/dz, 0, len), t1 = clamp((24-eye.z)/dz, 0, len); if (dz < 0) { float q = t0; t0 = t1; t1 = q; } float wide = (t1-t0)/N, sum = 0; float3 dust = 0; float hid = 1; float k1 = 1/max(_DbfFog.y, .01);
                float g = _DbfVol.z, cs = dot(d, normalize(_DbfSkySun.xyz)), ph = min((1-g*g)/pow(max(1+g*g-2*g*cs, .02), 1.5)*.3, 1.6)+.25; float3 sun = _MainLightColor.rgb*ph;
                [loop] for (int k = 0; k < N; k++)
                {
                    float3 p = eye+d*(t0+(k+jit)*wide); float lit = DbfTap(p); float n = N0(p.xy*.027+p.z*.013+_DbfT*float2(.006, .003)).r; float den = _DbfVol.w*(.35+1.3*n)*exp(-clamp((p.y-_DbfFog.z)*k1, -1, 40));
                    float dd = 0; [loop] for (int c = 0; c < (int)_DbfPuffs; c++) { float3 w = p-_DbfPuff[c].xyz; w.y *= 1.5; float q = saturate(1-dot(w, w)/(_DbfPuff[c].w*_DbfPuff[c].w)); dd += q*q*_DbfPuffK[c].x; } dd *= .5+1.1*n;
                    sum += lit*wide*den; if (dd > 0) { float a = 1-exp(-dd*wide); dust += hid*a*_DbfPuffCol.rgb*(sun*lit*.55+_DbfHor.rgb*.5+_DbfZen.rgb*.3); hid *= 1-a; }
                }
                float3 o = (sun*sum*_DbfVol.y)*hid+dust;
                [loop] for (int l = 0; l < (int)_DbfLamps; l++) { float3 w = _DbfLampP[l].xyz-eye; float b = dot(w, d), h2 = max(dot(w, w)-b*b, .02), h = sqrt(h2), R = _DbfLampP[l].w*.55; if (h > R) continue; float x = (atan((min(len, 1e4)-b)/h)+atan(b/h))/h, e = saturate(1-h/R); o += _DbfLampC[l].rgb*x*.0065*e*e*_DbfLampC[l].w; }
                return float4(o*_LabC.y, sky ? 9999 : len);
            }
            ENDHLSL
        }
        Pass
        {   // rubs out the grain without rubbing over edges
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            float4 frag(Varyings i) : SV_Target
            {
                float2 px = _BlitTexture_TexelSize.xy; float4 m = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, i.texcoord, 0); float3 s = 0; float w = 0;
                for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) { float4 q = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, i.texcoord+px*float2(x, y), 0); float k = exp(-abs(q.a-m.a)/(.015*m.a+.15)); s += q.rgb*k; w += k; } return float4(s/w, m.a);
            }
            ENDHLSL
        }
        Pass
        {   // fog over the picture, shafts on top
            Blend One SrcAlpha, Zero One ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile_local_fragment _ DBF_SHAFTS
            float4 frag(Varyings i) : SV_Target
            {
                float3 eye, d; float len; bool sky; Ray(i.texcoord, eye, d, len, sky); float3 ws = eye+d*len; float f = sky ? 0 : DbfFogAmount(ws); float3 c = DbfFogCol(d)*f;
                #ifdef DBF_SHAFTS
                float3 s = 0; float w = 0; float2 px = _BlitTexture_TexelSize.xy, q = i.texcoord*_BlitTexture_TexelSize.zw-.5, b = floor(q); q -= b; float L = sky ? 9999 : len;
                for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) { float4 t = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, (b+float2(x, y)+.5)*px, 0); float k = (x ? q.x : 1-q.x)*(y ? q.y : 1-q.y)*exp(-abs(t.a-L)/(.012*L+.2))+1e-4; s += t.rgb*k; w += k; } s /= w; c += s; f = saturate(f+(1-exp(-dot(s, .2)))*.35);
                #endif
                return float4(c, 1-f);
            }
            ENDHLSL
        }
        Pass
        {   // light thrown up by moving water: brightens what is there
            Blend DstColor One ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            float4 frag(Varyings i) : SV_Target
            {
                float raw = Raw(i.texcoord); if (Far(raw)) return 0; float3 p = ComputeWorldSpacePosition(i.texcoord, raw, UNITY_MATRIX_I_VP); float dx = abs(p.x-_DbfCau.x)/max(_DbfCau.y, .1); if (dx > 1 || p.y > _DbfCau.w || p.y < -.3 || p.z > 9 || p.z < -9) return 0;
                float3 n = normalize(cross(ddy(p), ddx(p))+1e-6); float2 q = float2(p.x+p.y*.35, p.y*.9+p.z*(.55+.45*abs(n.y)))*1.15; float t = _DbfT*.8; float k = DbfThreads(q, t)*.75+DbfThreads(q*1.7+3.1, t*1.2)*.35; float up = 1-saturate(p.y/_DbfCau.w);
                k *= _DbfCau.z*(1-dx*dx)*up*up*(n.y > .6 ? .5 : 1)*_LabB.w; return float4(k*float3(1.25, 1.55, 1.6), 0);
            }
            ENDHLSL
        }
    }
}
