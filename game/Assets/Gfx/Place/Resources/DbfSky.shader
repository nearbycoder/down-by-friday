// The sky: gradient, glow, stars and two decks of cloud that were marched in bloodshot's sister tool and are lit from the sun's side here.
Shader "DBF/Sky"
{
    Properties { [NoScaleOffset] _A("Cloud light A", 2D) = "black" {} [NoScaleOffset] _B("Cloud light B", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "../Shaders/Air.hlsl"
            TEXTURE2D(_A); SAMPLER(sampler_A); TEXTURE2D(_B); SAMPLER(sampler_B);
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float4 Deck(float2 u, float2 dx, float2 dy, float3 l, float s, float thin)
            {
                float4 a = SAMPLE_TEXTURE2D_GRAD(_A, sampler_A, u, dx, dy); if (a.a < .004) return 0; float3 b = SAMPLE_TEXTURE2D_GRAD(_B, sampler_B, u, dx, dy).rgb; float3 q = l*l; float lit = q.x*(l.x > 0 ? a.r : b.r)+q.y*(l.y > 0 ? a.g : b.g)+q.z*(l.z > 0 ? b.b : a.b);
                float3 c = lerp(_DbfCloudD.rgb*(.55+.75*a.g), _DbfCloudL.rgb, saturate(lit*1.35))+_DbfGlow.rgb*a.b*a.b*pow(s, 4)*1.6; return float4(c, saturate(a.a*thin));
            }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float3 c = DbfSky(d); float s = saturate(dot(d, _DbfSkySun.xyz)); float az = atan2(d.x, d.z), el = d.y/max(length(d.xz), .05);
                if (_DbfSkyP.x > .01 && d.y > 0) { float2 q = float2(az, el)*64; float2 f = floor(q); float h = Hash2(f), h2 = Hash2(f+71); float2 o = float2(h2, Hash2(f+31))*.7+.15; float st = smoothstep(.86, 1, h)*smoothstep(.09+.05*h2, 0, length(frac(q)-o)); c += st*_DbfSkyP.x*(1.1+.7*sin(_DbfT*2.6+h*900))*saturate(el*7)*lerp(float3(1, .85, .7), float3(.75, .88, 1.2), h2)*2; }
                float3 l = normalize(float3(_DbfSkySun.x, _DbfSkySun.y+.12, -.35)); float drift = _DbfT*_DbfSkyP.w; float2 au = float2(az, el), adx = ddx(au), ady = ddy(au); if (abs(adx.x) > 3) adx.x = 0; if (abs(ady.x) > 3) ady.x = 0;
                // high streaks
                float2 w = float2(az*.55+drift*.35, el*1.9)+N0(float2(az*.25, el*.6)).ba*.12; float ci = smoothstep(.42, .85, N2(w*float2(.5, 1.1)).r*.65+N2(w*float2(1.1, 3.4)+.3).g*.4)*_DbfSkyP.z*smoothstep(.02, .25, el); c = lerp(c, lerp(_DbfCloudD.rgb, _DbfCloudL.rgb, .7)+_DbfGlow.rgb*pow(s, 5)*.8, ci*.55);
                // a far low bank and a nearer, bigger one
                float2 sc = float2(.42, 2.6); float2 u = float2(az*sc.x+drift*.6+.37, (el+.045)*sc.y); if (u.y > 0 && u.y < 1) { float4 k = Deck(u, adx*sc, ady*sc, l, s, _DbfSkyP.y*1.1); k.rgb = lerp(k.rgb, DbfFogCol(d), .55); c = lerp(c, k.rgb, k.a*saturate(el*40+.5)); }
                sc = float2(.215, 1.25); u = float2(az*sc.x+drift+.12, (el-.03)*sc.y); if (u.y > 0 && u.y < 1) { float4 k = Deck(u, adx*sc, ady*sc, l, s, saturate(_DbfSkyP.y*2-.35)); k.rgb = lerp(k.rgb, DbfFogCol(d), .22); c = lerp(c, k.rgb, k.a); }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
