// Rain, snow of frost and drifting motes: a fixed cloud of quads that falls in the shader and wraps round the eye, so it costs nothing on the processor. _Mode 0 rain 1 frost flecks 2 sunlit motes 3 mist drops.
Shader "DBF/Rain"
{
    Properties { _Mode("Mode", Float) = 0 _Amount("Amount", Float) = 1 _Box("Box", Vector) = (60,30,26,0) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+30" "RenderPipeline"="UniversalPipeline" } Blend One One, Zero One ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "../Shaders/Air.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Mode, _Amount; float4 _Box;
            CBUFFER_END
            float4 _DbfEye; // where the box is centred
            struct A { float3 p : POSITION; float4 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : TEXCOORD1; };
            V vert(A a)
            {
                V o; float3 s = a.p; float r = a.uv.z, r2 = a.uv.w; float t = _DbfT; float3 v = _Mode < .5 ? float3(-2.2, -11-3*r, 0) : _Mode < 1.5 ? float3(-.35+.3*sin(t*.4+r*20), -.35-.35*r, .1) : float3(.10+.12*sin(t*.23+r*31), -.02+.07*sin(t*.31+r2*40), .05*sin(t*.2+r*9));
                float3 p = s*_Box.xyz+v*t; if (_Mode > .5) p += .35*float3(sin(t*.7+r*30), sin(t*.5+r2*30), cos(t*.6+r*17)); float3 c0 = _DbfEye.xyz-_Box.xyz*.5; p = c0+frac((p-c0)/_Box.xyz)*_Box.xyz; float3 fwd = GetViewForwardDir(), rt = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz; float2 q = a.uv.xy*2-1;
                float keep = step(frac(r*7.13+r2*3.7), _Amount); float sz = _Mode < .5 ? .011 : _Mode < 1.5 ? .020+.016*r2 : .011+.014*r2*r2; if (_Mode < .5) { float3 d = normalize(v); float3 sd = normalize(cross(d, fwd)); p += (sd*q.x*sz+d*q.y*(.26+.2*r2)); } else p += (rt*q.x+up*q.y)*sz; p.y = max(p.y, _Mode < .5 ? .02 : -9);
                o.cs = TransformWorldToHClip(p); if (keep < .5) o.cs = float4(0, 0, -9, 1); o.uv = q; Light m = GetMainLight(); float sh = _Mode < .5 ? .6 : DbfTap(p); float3 cc = m.color*sh+DbfAmbient(float3(0, 1, 0))*.45+DbfLampLight(p, float3(0, 0, -1), 2)*2;
                if (_Mode < .5) o.c = half4(cc*.085, 1); else if (_Mode < 1.5) o.c = half4(cc*.55*(.4+.6*saturate(sin(t*3+r*90))), 1); else o.c = half4((m.color*sh*1.1+DbfLampLight(p, float3(0, 0, -1), 2)*2)*(.12+.88*pow(saturate(sin(t*.9+r*77)), 3))*.42, 1); return o;
            }
            half4 frag(V i) : SV_Target { float r = _Mode < .5 ? saturate(1-abs(i.uv.x))*saturate(1-abs(i.uv.y)) : exp(-dot(i.uv, i.uv)*3.5)*saturate(1.2-dot(i.uv, i.uv)); return half4(i.c.rgb*r, 0); }
            ENDHLSL
        }
    }
}
