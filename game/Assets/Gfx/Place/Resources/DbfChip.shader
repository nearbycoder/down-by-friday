// Broken bits: small lit lumps, thousands at a time. Glass turns and flashes.
Shader "DBF/Chip"
{
    Properties { _Glass("Glass", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+5" "RenderPipeline"="UniversalPipeline" } Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #pragma multi_compile_instancing
        #include "../Shaders/Air.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Glass;
        CBUFFER_END
        UNITY_INSTANCING_BUFFER_START(DbfChips) UNITY_DEFINE_INSTANCED_PROP(float4, _Col) UNITY_INSTANCING_BUFFER_END(DbfChips)
        struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 op : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A a) { V o; UNITY_SETUP_INSTANCE_ID(a); UNITY_TRANSFER_INSTANCE_ID(a, o); o.ws = TransformObjectToWorld(a.p.xyz); o.n = TransformObjectToWorldNormal(a.n); o.cs = TransformWorldToHClip(o.ws); o.op = a.p.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float4 k = UNITY_ACCESS_INSTANCED_PROP(DbfChips, _Col); float3 v = normalize(_WorldSpaceCameraPos-i.ws), n = normalize(i.n); if (dot(n, v) < 0) n = -n; float3 alb = k.rgb*(.65+.7*N2(i.op.xy*.7+k.a*7).r*_LabA.x+.35*(1-_LabA.x)); float3 c = DbfLit(i.ws, n, v, alb, _Glass > .5 ? .15 : .85, _Glass*.6, 1, i.cs.xy);
                if (_Glass > .5) { Light m = GetMainLight(); float3 r = reflect(-v, n); c = c*.5+DbfSky(normalize(float3(r.x, abs(r.y), r.z)))*(.15+.7*pow(1-saturate(dot(n, v)), 3))+m.color*pow(saturate(dot(r, m.direction)), 60)*14; } return half4(min(c, 40), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A a) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(a); return TransformObjectToHClip(a.p.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A a) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(a); return TransformObjectToHClip(a.p.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
