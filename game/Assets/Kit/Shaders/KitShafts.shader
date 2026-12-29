// Sunlight and lamplight you can see: walks from the eye through the air at low resolution, asks the shadow map at every step, and lays the answer over the picture along the edges of things.
Shader "Hidden/Kit/Shafts"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #include "Kit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float4 _KitVol;  // steps, reach in metres, brightness, forward glow g
        float4 _KitLampP[8], _KitLampC[8]; float _KitLamps; // xyz range, rgb: glowing air round lamps
        void Ray(float2 uv, out float3 eye, out float3 d, out float len)
        {
            float raw = SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
            raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
            #endif
            float3 end = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP); eye = ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP); d = end-eye; len = length(d); d /= max(len, 1e-3);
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
                float3 eye, d; float len; Ray(i.texcoord, eye, d, len); float reach = min(len, _KitVol.y), jit = InterleavedGradientNoise(i.positionCS.xy, 0), sum = 0; int N = (int)_KitVol.x; float k1 = 1/max(_KitFog.y, .01); bool ortho = unity_OrthoParams.w > .5;
                [loop] for (int k = 0; k < N; k++)
                {   // short steps near the eye, long ones far away
                    float q = (k+jit)/N, at = ortho ? reach*q : reach*q*q, wide = ortho ? reach/N : reach*2*q/N; float3 p = eye+d*at; float lit = KitShadowTap(p); float n = KitN0(p.xz*.021+p.y*.017+_Time.y*float2(.006, .004)).r; sum += lit*wide*(.3+1.4*n*n)*exp(-clamp((p.y-_KitFog.z)*k1, -1, 40));
                }
                float g = _KitVol.w, c = dot(d, _KitSunDir.xyz), ph = ortho ? .55 : min((1-g*g)/pow(max(1+g*g-2*g*c, .02), 1.5)*.25, 1.35)+.05; float3 o = _MainLightColor.rgb*sum*_KitFog.x*ph*_KitVol.z;
                // glow of the air round each lamp, worked out exactly along the ray
                [loop] for (int l = 0; l < (int)_KitLamps; l++) { float3 w = _KitLampP[l].xyz-eye; float b = dot(w, d), h2 = max(dot(w, w)-b*b, .0004), h = sqrt(h2), R = _KitLampP[l].w; float x = (atan((len-b)/h)+atan(b/h))/h; o += _KitLampC[l].rgb*x*.02*saturate(1-h/R)*saturate(1-h/R); }
                return float4(o, len);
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
                for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) { float4 q = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_LinearClamp, i.texcoord+px*float2(x, y), 0); float k = exp(-abs(q.a-m.a)/(.06*m.a+.15)); s += q.rgb*k; w += k; } return float4(s/w, m.a);
            }
            ENDHLSL
        }
        Pass
        {
            Blend One One ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target
            {
                float3 eye, d; float len; Ray(i.texcoord, eye, d, len); float3 s = 0; float w = 0; float2 px = _BlitTexture_TexelSize.xy, f = i.texcoord*_BlitTexture_TexelSize.zw-.5, b = floor(f); f -= b;
                for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) { float4 q = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, (b+float2(x, y)+.5)*px, 0); float k = (x ? f.x : 1-f.x)*(y ? f.y : 1-f.y)*exp(-abs(q.a-len)/(.05*len+.2))+1e-4; s += q.rgb*k; w += k; }
                return half4(s/w, 0);
            }
            ENDHLSL
        }
    }
}
