// Dust, smoke, spray and steam: puffs marched from a noise volume and stored lit from six sides, so the sun, the sky and the lamps each light the right part. Soft where they meet things, shadowed by the building.
Shader "DBF/Dust"
{
    Properties { [NoScaleOffset] _A("Light A", 2D) = "black" {} [NoScaleOffset] _B("Light B", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" } Blend One OneMinusSrcAlpha, Zero One ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "../Shaders/Air.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_A); SAMPLER(sampler_A); TEXTURE2D(_B); SAMPLER(sampler_B);
            struct A { float3 p : POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; float4 k : TEXCOORD1; }; // uv, cos, sin; size, heat, erode, seed
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half4 c : TEXCOORD1; float4 uv : TEXCOORD2; float4 k : TEXCOORD3; float4 sp : TEXCOORD4; half3 lamp : TEXCOORD5; half4 amb : TEXCOORD6; };
            V vert(A a) { V o; o.ws = a.p; o.cs = TransformWorldToHClip(a.p); o.c = a.c; o.uv = a.uv; o.k = a.k; o.sp = ComputeScreenPos(o.cs); o.sp.z = -TransformWorldToView(a.p).z; o.lamp = DbfLampLight(a.p, float3(0, 0, -1), 1.6); o.amb.rgb = DbfFogCol(normalize(a.p-_WorldSpaceCameraPos)); o.amb.a = DbfFogAmount(a.p); return o; }
            half4 frag(V i) : SV_Target
            {
                float2 uv = i.uv.xy, cell = floor(uv*4)/4; float2 wob = (N2(uv*1.4+i.k.w+_DbfT*float2(.021, -.017)).ba-.5)*.035; uv = clamp(uv+wob, cell+.004, cell+.246);
                half4 a = SAMPLE_TEXTURE2D(_A, sampler_A, uv); half3 b = SAMPLE_TEXTURE2D(_B, sampler_B, uv).rgb; float grain = N2(uv*2.3+i.k.w*.37).r*.6+N2(uv*5.1-i.k.w).g*.4; float al = saturate(a.a*1.05-i.k.z*(.35+1.0*grain))/max(1-i.k.z*.5, .3); al = saturate(al)*i.c.a;
                float2 suv = i.sp.xy/i.sp.w; float scene = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams); al *= saturate((scene-i.sp.z)/(i.k.x*.45+.05)+.08); al *= saturate((i.sp.z-2)*.2); clip(al-.003);
                Light m = GetMainLight(); float3 lv = mul((float3x3)UNITY_MATRIX_V, m.direction); float2 r = float2(lv.x*i.uv.z+lv.y*i.uv.w, -lv.x*i.uv.w+lv.y*i.uv.z); float3 l = float3(r, lv.z), q = l*l;
                float lit = q.x*(l.x > 0 ? a.r : b.r)+q.y*(l.y > 0 ? a.g : b.g)+q.z*(l.z > 0 ? b.b : a.b); float2 up2 = float2(i.uv.w, i.uv.z); float up = max(up2.y, 0)*a.g+max(-up2.y, 0)*b.g+max(up2.x, 0)*a.r+max(-up2.x, 0)*b.r; up = saturate(up);
                float sh = DbfTap(i.ws-GetViewForwardDir()*i.k.x*.25)*DbfCloudShade(i.ws); float3 c = i.c.rgb*(m.color*lit*(.18+.82*sh)*.95+DbfAmbient(float3(0, 1, 0))*up*.62+DbfAmbient(float3(0, 0, -1))*b.b*.5+DbfAmbient(float3(0, -1, 0))*b.g*.25+i.lamp*(.3+.7*b.b));
                float3 hot = float3(3.2, .85, .14)*i.k.y*pow(1-b.b, 1.5)*3; c += hot; c = lerp(c, i.amb.rgb, i.amb.a); return half4(min(c, 40)*al, al);
            }
            ENDHLSL
        }
    }
}
