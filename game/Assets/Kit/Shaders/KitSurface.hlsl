#ifndef KIT_SURFACE
#define KIT_SURFACE
// Material inputs, vertex motion and the surface builder shared by Kit/Lit and Kit/Skin.
#include "Kit.hlsl"
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST; half4 _BaseColor, _BaseColor2, _EmissionColor, _CoverColor, _ThroughColor;
half _Metallic, _Roughness, _NormalScale, _AO, _VertexColor, _Triplanar, _Tile, _Cutoff;
half _Noise, _NoiseTile, _NoiseBump, _Vary, _Wetness, _CoverAmount, _CoverRough, _Sparkle;
half _Wrap, _Thickness, _Depth, _Rim, _Mirror, _Wind, _WindScale, _Cull;
CBUFFER_END
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap); TEXTURE2D(_ORMMap); TEXTURE2D(_EmissionMap); TEXTURE2D(_ThicknessMap);
struct A { float3 pos : POSITION; half3 nor : NORMAL; half4 tan : TANGENT; float2 uv : TEXCOORD0; half4 col : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 os : TEXCOORD1; half3 n : TEXCOORD2; half3 on : TEXCOORD3; half4 t : TEXCOORD4; float2 uv : TEXCOORD5; half4 col : TEXCOORD6; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
float3 KitSway(float3 ws, float3 os, half4 col)
{
    if (_Wind <= 0) return ws; float t = _Time.y*(1+_KitWind.w), a = _Wind*(.35+_KitWind.z)*saturate(os.y*_WindScale)*lerp(1, col.a, _VertexColor); float2 d = normalize(_KitWind.xy+float2(.001, .7)); float g = sin(t*.9+dot(ws.xz, d)*.35)*.5+.6;
    ws.xz += a*g*(d*.6+.4*float2(sin(t*2.1+ws.z*1.7+ws.y), cos(t*1.7+ws.x*1.9))); ws.y += a*.25*sin(t*3.1+ws.x*2.3+ws.z*1.7); return ws;
}
V KitVert(A v)
{
    V o = (V)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.os = v.pos; o.ws = KitSway(TransformObjectToWorld(v.pos), v.pos, v.col); o.cs = TransformWorldToHClip(o.ws); o.on = v.nor; o.n = TransformObjectToWorldNormal(v.nor);
    o.t = half4(TransformObjectToWorldDir(v.tan.xyz), v.tan.w*GetOddNegativeScale()); o.uv = v.uv*_BaseMap_ST.xy+_BaseMap_ST.zw; o.col = v.col; return o;
}
half3 KitUn(half4 q) { half3 n; n.xy = q.xy*2-1; n.z = sqrt(saturate(1-dot(n.xy, n.xy))); return n; }
// Up to three looks at a map, one along each axis; on a flat wall only one of them is taken.
half3 KitAxis(half3 n) { half3 w = abs(n); w *= w; w *= w; w = saturate(w/(w.x+w.y+w.z)-.04); return w/(w.x+w.y+w.z); }
half4 KitTriN(float3 p, half3 w) { float3 dx = ddx(p), dy = ddy(p); half4 q = 0; [branch] if (w.x > 0) q += w.x*SAMPLE_TEXTURE2D_GRAD(_KitNoise, sampler_KitNoise, p.zy, dx.zy, dy.zy); [branch] if (w.y > 0) q += w.y*SAMPLE_TEXTURE2D_GRAD(_KitNoise, sampler_KitNoise, p.xz, dx.xz, dy.xz); [branch] if (w.z > 0) q += w.z*SAMPLE_TEXTURE2D_GRAD(_KitNoise, sampler_KitNoise, p.xy, dx.xy, dy.xy); return q; }
half4 KitTint(half3 c, half4 v) { return half4(c*lerp(half3(1, 1, 1), v.rgb, _VertexColor), 1); }
KitSurf KitBuild(V i, bool front, out half alpha)
{
    KitSurf s = (KitSurf)0; s.ws = i.ws; s.v = GetWorldSpaceNormalizeViewDir(i.ws); s.px = i.cs.xy; s.suv = GetNormalizedScreenSpaceUV(i.cs); half3 gn = normalize(i.n), on = normalize(i.on); half flip = front ? 1 : -1; gn *= flip; on *= flip; s.gn = gn;
    bool world = _Triplanar > .5 && _Triplanar < 1.5; float3 p = world ? i.ws : i.os; half3 pn = world ? gn : on, w = KitAxis(pn); half4 b, orm; half3 n = gn, bend = 0; half nk = _NormalScale*(1-_KitOffA.y);
    [branch] if (_Triplanar > .5)
    {
        float3 u = p/max(_Tile, .01), dx = ddx(u), dy = ddy(u); b = 0; orm = 0;
        #define KIT_AXIS(W, SW, VEC) [branch] if (W > 0) { b += W*SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, u.SW, dx.SW, dy.SW); orm += W*SAMPLE_TEXTURE2D_GRAD(_ORMMap, sampler_BaseMap, u.SW, dx.SW, dy.SW); half2 q = SAMPLE_TEXTURE2D_GRAD(_NormalMap, sampler_NormalMap, u.SW, dx.SW, dy.SW).xy*2-1; bend += W*VEC; }
        KIT_AXIS(w.x, zy, half3(0, q.y, q.x)) KIT_AXIS(w.y, xz, half3(q.x, 0, q.y)) KIT_AXIS(w.z, xy, half3(q.x, q.y, 0))
    }
    else
    {
        b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); orm = SAMPLE_TEXTURE2D(_ORMMap, sampler_BaseMap, i.uv); half3 q = KitUn(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv)); half3 tg = i.t.xyz; if (dot(tg, tg) > .01) { half3 bt = cross(i.n, tg)*i.t.w; n = normalize(gn*q.z+(tg*q.x+bt*q.y)*nk); }
    }
    alpha = b.a*_BaseColor.a; half4 big = 0, fine = 0; half noise = _Noise*(1-_KitOffA.x); float k = 1/max(_NoiseTile, .01); float3 seed = world ? 0 : frac(UNITY_MATRIX_M._m03_m13_m23*.137)*7; half4 nz = KitTriN(p*k+seed, w), nf = KitTriN(p*k*4.7+seed.zxy, w);
    half mask = saturate(nz.r*1.4-.2+(nf.g-.5)*.5); s.albedo = b.rgb*lerp(_BaseColor.rgb, lerp(_BaseColor.rgb, _BaseColor2.rgb, mask), noise)*lerp(half3(1, 1, 1), i.col.rgb, _VertexColor); s.albedo *= lerp(1, .55+.9*(nz.r*.5+nf.g*.5), noise*.8); s.albedo *= 1+_Vary*(KitHash(UNITY_MATRIX_M._m03_m23)-.5);
    { half2 q = ((nz.ba*2-1)+(nf.ba*2-1)*.8)*_NoiseBump*nk*(1-_KitOffA.x); bend += w.x*half3(0, q.y, q.x)+w.y*half3(q.x, 0, q.y)+w.z*half3(q.x, q.y, 0); }
    n = normalize(n+(world ? bend : TransformObjectToWorldDir(bend, false))*(_Triplanar > .5 ? nk : 1)*.9);
    half rv = 1-_KitOffA.z; s.rough = _Roughness*lerp(1, orm.g, rv)*lerp(1, .72+.6*nf.r*nz.r*2, noise*.7*rv); s.metal = _Metallic*orm.b; s.ao = lerp(1, orm.r, _AO)*lerp(1, .6+.5*nz.r+.2*nf.g, noise*.5*_AO);
    s.through = _ThroughColor.rgb*_ThroughColor.a*lerp(1, SAMPLE_TEXTURE2D(_ThicknessMap, sampler_BaseMap, i.uv).r, step(.5, 1-_Triplanar))*_Thickness; s.wrap = _Wrap; s.depth = _Depth; s.rim = _Rim; s.mirror = _Mirror;
    // snow, moss or dust settles where the surface looks up, held back by the noise so its edge is ragged
    [branch] if (_CoverAmount > 0)
    {
        half c = smoothstep(.02, .22, gn.y*.75+n.y*.25+(nz.r-.5)*.7*(1-_KitOffA.x)+(nf.r-.5)*.25-(1.15-_CoverAmount*1.3)); s.albedo = lerp(s.albedo, _CoverColor.rgb*(.86+.2*nf.r), c); s.rough = lerp(s.rough, _CoverRough, c); s.metal *= 1-c; s.ao = lerp(s.ao, 1, c*.6); s.wrap = lerp(s.wrap, .6, c); s.through = lerp(s.through, _CoverColor.rgb*half3(.35, .6, 1)*.18*_CoverColor.a, c); s.depth = lerp(s.depth, .3, c); n = normalize(lerp(n, gn+bend*.35, c));
        float2 g = floor(p.xz*140); half gl = step(.985, KitHash(g))*pow(saturate(dot(normalize(gn+(half3(KitHash(g+3), KitHash(g+5), KitHash(g+9))-.5)*1.3), normalize(s.v+_MainLightPosition.xyz))), 40); s.emission += _Sparkle*gl*c*_MainLightColor.rgb*6*saturate(1.5-length(fwidth(p.xz*140)));
    }
    // wet: darker, smoother, flatter
    half wet = saturate(max(_Wetness, _KitWet.x)*saturate(n.y*1.2+.2+(nz.r-.5))+(_KitWet.z > 0 ? 1-smoothstep(0, _KitWet.z, i.ws.y-_KitWet.y+(nz.r-.5)*_KitWet.z) : 0)); s.albedo *= lerp(1, .55, wet*(1-s.metal)); half pud = wet*smoothstep(.42, .62, nz.r)*saturate(gn.y*4-3)*step(.5, _Wetness); s.rough = lerp(s.rough, .22, wet*.8*rv); s.rough = lerp(s.rough, .03, pud); n = normalize(lerp(n, gn, pud*.95+wet*.2)); 
    s.n = n; s.emission += _EmissionColor.rgb*SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, i.uv).rgb; return s;
}
#endif
