// Things right in front of the lens, out of focus: a card with a soft picture in r light, a cover. Lit through from behind by the sky and the low sun.
Shader "DBF/Fore"
{
    Properties { [NoScaleOffset] _Pic("Picture", 2D) = "black" {} _Tile("Tile", Vector) = (0,0,.5,.5) _Col("Colour", Color) = (.2,.25,.1,1) _Through("Light through", Float) = .5 _Sway("Sway", Float) = .1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+60" "RenderPipeline"="UniversalPipeline" } Blend One OneMinusSrcAlpha, Zero One ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "../Shaders/Air.hlsl"
            TEXTURE2D(_Pic); SAMPLER(sampler_Pic);
            CBUFFER_START(UnityPerMaterial)
            float4 _Tile, _Col; float _Through, _Sway;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float4 p : POSITION, float2 uv : TEXCOORD0) { V o; float3 w = TransformObjectToWorld(p.xyz); w.x += sin(_DbfT*.9+w.x*.3)*_Sway*uv.y*uv.y; o.cs = TransformWorldToHClip(w); o.uv = uv*_Tile.zw+_Tile.xy; return o; }
            half4 frag(V i) : SV_Target { half4 t = SAMPLE_TEXTURE2D(_Pic, sampler_Pic, i.uv); Light m = GetMainLight(); float3 c = _Col.rgb*(DbfAmbient(float3(0, .3, -1))*.7+m.color*t.r*t.r*_Through); return half4(c*t.a, t.a); }
            ENDHLSL
        }
    }
}
