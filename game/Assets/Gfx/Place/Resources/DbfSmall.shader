// Everything small or far that has no baked surface: skyline, grass, leaves, washing, birds, bunting. Vertex colour is paint, its alpha is how much light goes through. uv.x wind, uv.y glow at night, uv2 window grid.
Shader "DBF/Small"
{
    Properties { _Wind("Wind", Float) = 0 _Glow("Night glow", Float) = 0 _GlowCol("Glow colour", Color) = (1,.62,.28,1) _Bird("Wing beat", Float) = 0 _Rough("Roughness", Range(0,1)) = .8 [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0 _Detail("Detail noise", Float) = .35 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" } Cull [_Cull]
        HLSLINCLUDE
        #pragma target 3.5
        #pragma multi_compile_instancing
        #include "../Shaders/Air.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _GlowCol; float _Wind, _Glow, _Bird, _Rough, _Detail;
        CBUFFER_END
        float4 _DbfWind; // x push, y gust, z blast x, w blast strength
        struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; float2 win : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float3 Move(A a, out float3 n)
        {
            float3 p = a.p.xyz; if (_Bird > 0) { float ph = UNITY_MATRIX_M._m03*3.1+UNITY_MATRIX_M._m23*1.7; float f = sin(_DbfT*_Bird+ph); p.y += abs(p.x)*f*.75; p.x *= 1-abs(f)*.18; }
            float3 w = TransformObjectToWorld(p); n = TransformObjectToWorldNormal(a.n); if (_Wind > 0 && a.uv.x > 0) { float g = N0(w.xz*.035-_DbfT*float2(.09, .03)).r; float s = (_DbfWind.x+_DbfWind.y*g)*(1+.35*sin(_DbfT*3.1+w.x*2.3+w.z)); float bl = _DbfWind.w*exp(-abs(w.x-_DbfWind.z)*.09)*sign(w.x-_DbfWind.z+.01); float k = a.uv.x*_Wind; w.x += (s+bl)*k; w.z += sin(_DbfT*2.3+w.x*1.7)*k*.25*(.3+g); w.y -= abs(s+bl)*k*.25; n.x -= (s+bl)*k*.2; } return w;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : TEXCOORD2; float4 uv : TEXCOORD3; };
            V vert(A a) { V o; UNITY_SETUP_INSTANCE_ID(a); o.ws = Move(a, o.n); o.cs = TransformWorldToHClip(o.ws); o.c = a.c; o.uv = float4(a.uv, a.win); return o; }
            half4 frag(V i, half face : VFACE) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos-i.ws), n = normalize(i.n); if (dot(n, v) < 0) n = -n; float3 alb = i.c.rgb; float2 q = abs(n.x) > .6 ? i.ws.zy : i.ws.xy; float d = N2(q*.23).r*.6+N2(q*1.1).g*.4; alb *= lerp(1, .6+.8*d, _Detail*_LabA.x); float3 em = 0;
                // windows of the far town
                if (i.uv.z > 0) { float2 g = i.uv.zw, f = frac(g), id = floor(g); float pane = step(.22, f.x)*step(f.x, .78)*step(.18, f.y)*step(f.y, .80); float bar = step(.03, abs(f.x-.5))*step(.03, abs(f.y-.52)); float lit = step(.52, Hash2(id+3)); float night = saturate(_Glow*2-Hash2(id)*1.0); alb = lerp(alb, float3(.05, .07, .09), pane*.85); em = pane*bar*lit*night*_GlowCol.rgb*(.5+Hash2(id+9))*1.6; float3 r = DbfSky(normalize(float3(v.x*-1+Hash2(id)*.2, .25, -abs(v.z)))); alb += pane*bar*(1-lit*night)*r*.12; }
                float3 c = DbfLit(i.ws, n, v, alb, _Rough, i.c.a, 1, i.cs.xy)+em+i.uv.y*_Glow*_GlowCol.rgb; return half4(min(c, 40), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float3 _LightDirection;
            float4 vert(A a) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(a); float3 n; float3 w = Move(a, n); float4 c = TransformWorldToHClip(w+_LightDirection*.03);
                #if UNITY_REVERSED_Z
                c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
                #else
                c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return c; }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A a) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(a); float3 n; return TransformWorldToHClip(Move(a, n)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A a) { V o; UNITY_SETUP_INSTANCE_ID(a); o.cs = TransformWorldToHClip(Move(a, o.n)); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
