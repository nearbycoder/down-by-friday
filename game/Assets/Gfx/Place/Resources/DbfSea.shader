// The sea behind Saltby: long swells and chop, mirrored front and sky, light through the wave tops, foam, a road of sun on the water.
Shader "DBF/Sea"
{
    Properties { _Deep("Deep", Color) = (.02,.16,.19,1) _Thin("Thin", Color) = (.16,.52,.50,1) _Shore("Shore z", Float) = 16 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+20" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "../Shaders/Air.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Deep, _Thin; float _Shore;
        CBUFFER_END
        float3 Swell(float2 p, out float3 n) { float t = _DbfT; float3 o = 0; n = float3(0, 1, 0); float2 d[4] = { float2(.12, -1), float2(-.35, -.93), float2(.5, -.86), float2(-.75, -.66) }; float4 L = float4(11, 6.3, 3.7, 2.1), A = float4(.24, .13, .07, .035); [unroll] for (int i = 0; i < 4; i++) { float k = 6.283/L[i], w = sqrt(9.81*k)*.55, f = k*dot(d[i], p)-w*t+i*1.7; o.y += A[i]*sin(f); o.xz += d[i]*A[i]*.7*cos(f); n.xz -= d[i]*k*A[i]*cos(f); } n = normalize(n); return o; }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 sp : TEXCOORD1; float2 b : TEXCOORD2; };
            V vert(float4 p : POSITION) { V o; float3 w = TransformObjectToWorld(p.xyz); o.b = w.xz; float3 n; float3 s = Swell(w.xz, n); float calm = saturate((w.z-_Shore)/6); w += s*calm; o.ws = w; o.cs = TransformWorldToHClip(w); o.sp = ComputeScreenPos(o.cs); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 n; float3 s = Swell(i.b, n); float3 v = _WorldSpaceCameraPos-i.ws; float len = length(v); v /= len; float2 u = i.b; float t = _DbfT; float2 r = (N2(u*.11+t*float2(.013, -.021)).ba-.5)*1.1+(N2(u*.37+t*float2(-.03, -.05)).ba-.5)*.9+(N2(u*1.3+t*float2(.06, -.08)).ba-.5)*.5*saturate(1-len/140); n = normalize(n+float3(r.x, 0, r.y)*.55*lerp(.35, 1, _LabA.y)); n = normalize(lerp(n, float3(0, 1, 0), saturate(len/900)*.7));
                Light m = GetMainLight(); float sh = DbfCloudShade(i.ws); float nv = saturate(dot(n, v)), fr = .02+.98*pow(1-max(nv, .06), 5); float3 rf = reflect(-v, n); rf.y = abs(rf.y)+.02; float3 sky = DbfSky(normalize(rf)); float2 suv = i.sp.xy/i.sp.w; float mir = _DbfMirP.y*_LabB.z*saturate(1-len/260); float3 env = lerp(sky, DbfMirror(suv, n.xz*float2(.05, .12), 2.2), mir*.75);
                float crest = saturate(s.y*2.2+.45); float3 body = lerp(_Deep.rgb, _Thin.rgb, crest*.55+saturate(1-(i.b.y-_Shore)/22)*.5)*(m.color*sh*.32+DbfAmbient(float3(0, 1, 0))*.9); body += _Thin.rgb*m.color*sh*pow(saturate(dot(v, -normalize(float3(m.direction.x, 0, m.direction.z)))*.5+.5), 2)*crest*crest*.25*_LabB.y;
                float3 c = lerp(body, env, fr); float3 l2 = normalize(float3(_DbfSkySun.x, max(_DbfSkySun.y, .08), _DbfSkySun.z)); float3 h = normalize(v+l2); float sp = pow(saturate(dot(n, h)), 240)*9+pow(saturate(dot(n, h)), 40)*.35; c += (m.color+_DbfGlow.rgb)*sp*.55*saturate(_DbfSun.w);
                float f = N2(u*.23+t*.02).g*.6+N2(u*.9-t*.03).r*.5; float foam = smoothstep(.78, .98, f+crest*.28-.08); float shore = smoothstep(2.6+sin(t*.6+u.x*.2)*1.1, 0, i.b.y-_Shore-1); foam = saturate(foam*.55+shore*smoothstep(.35, .7, f)); c = lerp(c, .85*(m.color*sh*.7+DbfAmbient(float3(0, 1, 0))), foam*saturate(1-len/420));
                return half4(min(c, 40), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 p : POSITION) : SV_POSITION { float3 w = TransformObjectToWorld(p.xyz); float3 n; w += Swell(w.xz, n)*saturate((w.z-_Shore)/6); return TransformWorldToHClip(w); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 p : POSITION) : SV_POSITION { float3 w = TransformObjectToWorld(p.xyz); float3 n; w += Swell(w.xz, n)*saturate((w.z-_Shore)/6); return TransformWorldToHClip(w); }
            half4 frag() : SV_Target { return half4(0, 1, 0, 0); }
            ENDHLSL
        }
    }
}
