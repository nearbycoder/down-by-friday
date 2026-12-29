// Points and streaks of light, drops of water, feathers and motes. shape: 0 soft point, 1 drop of water, 2 feather, 3 leaf. Colour alpha is how much it covers (0 adds light only).
Shader "DBF/Spark"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+40" "RenderPipeline"="UniversalPipeline" } Blend One OneMinusSrcAlpha, Zero One ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "../Shaders/Air.hlsl"
            struct A { float3 p : POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; half4 c : TEXCOORD0; float4 uv : TEXCOORD1; float3 ws : TEXCOORD2; };
            V vert(A a) { V o; o.ws = a.p; o.cs = TransformWorldToHClip(a.p); o.c = a.c; o.uv = a.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float2 q = i.uv.xy*2-1; float s = i.uv.z; Light m = GetMainLight();
                if (s < .5) { float r = dot(q, q); float g = exp(-r*7)+.25*saturate(1-r)*exp(-r*2); return half4(i.c.rgb*i.uv.w*g, 0); }
                if (s < 1.5) { float r = saturate(1-dot(q, q)); float rim = pow(1-r, 2); float3 c = (DbfFogCol(float3(0, .4, 1))*(.35+.6*rim)+m.color*.30*smoothstep(.5, .9, dot(normalize(q+1e-4), normalize(m.direction.xy+1e-4))*(1-r)+.35))*i.c.rgb; float a = saturate(r*3)*i.c.a; return half4(c*a, a*.55); }
                float w = s < 2.5 ? .30*sqrt(saturate(1-q.x*q.x))*(1-.35*q.x) : .5*(1-q.x*q.x)*(1+.3*q.x); float e = smoothstep(.06, -.04, abs(q.y)-w-.05*sin(q.x*31)*(s < 2.5)); float vein = smoothstep(.05, .0, abs(q.y)); float3 c = i.c.rgb*(m.color*(.55+.25*q.y)+DbfAmbient(float3(0, 1, 0))*.8+vein*.1); float a = e*i.c.a; return half4(c*a, a);
            }
            ENDHLSL
        }
    }
}
