#ifndef KIT_HLSL
#define KIT_HLSL
// The shared half of every Kit shader: switches, noise, sky, fog, caustics, shadows and one lighting model.
// Globals are written by Kit.Gfx and Kit.Sky. Every switch is stored as "off", so an unset global means the technique is on.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
float4 _KitOffA; // 01 noise, 02 normal, 03 roughness, 04 ambient occlusion
float4 _KitOffB; // 05 shadow, 06 subsurface, 07 reflection, 08 caustics
float4 _KitOffC; // 09 rim, 10 fog, screen-space AO, low tier
float4 _KitSunDir, _KitSunCol, _KitZenith, _KitHorizon, _KitGlow, _KitGround, _KitCloudCol, _KitCloudDark, _KitSkyP; // _KitSkyP: stars, cloud cover, cloud speed, ambient scale
float4 _KitFog, _KitFogCol;   // density, height falloff in metres, base height, most it may cover; tint, how much tint over sky colour
float4 _KitWaterA, _KitWaterB, _KitWaterBox; // height, reach down, reach up, strength; pattern scale, speed, everywhere (glass), 0; min xz, max xz
float4 _KitMirrorP;           // height the reflection was taken for, strength, 1/width, 1/height
float4 _KitWet;               // global wetness 0..1, shore height, shore band in metres
float4 _KitShadowP;           // softness in metres, taps on this tier
float4 _KitEnvP;              // strength of the environment cube over the sky, its mip count
float4 _KitWind;              // direction xz, strength, gust speed
TEXTURE2D(_KitNoise); SAMPLER(sampler_KitNoise);   // r soft noise, g fine ridges, ba slope of r
TEXTURE2D(_KitMirrorTex); SAMPLER(sampler_KitMirrorTex);
TEXTURECUBE(_KitEnv); SAMPLER(sampler_KitEnv);
#define KIT_LOW (_KitOffC.w > .5)
half4 KitN(float2 u) { return SAMPLE_TEXTURE2D(_KitNoise, sampler_KitNoise, u); }
half4 KitN0(float2 u) { return SAMPLE_TEXTURE2D_LOD(_KitNoise, sampler_KitNoise, u, 0); }
float KitHash(float2 p) { float3 q = frac(p.xyx*.1031); q += dot(q, q.yzx+33.33); return frac((q.x+q.y)*q.z); }

// ---------- sky and air
float3 KitSkyBase(float3 d)
{
    float h = saturate(d.y); float3 c = lerp(_KitHorizon.rgb, _KitZenith.rgb, pow(h, .45)); float s = saturate(dot(d, _KitSunDir.xyz)), low = exp(-abs(d.y)*5);
    c += _KitGlow.rgb*(pow(s, 5)*.5*(.35+.65*low)+pow(s, 42)*.7); return lerp(c, _KitGround.rgb, smoothstep(0, -.25, d.y));
}
float3 KitEnvLight(float3 r, half rough)
{
    float3 c = lerp(KitSkyBase(r), lerp(_KitGround.rgb*.8, _KitZenith.rgb*.6+_KitHorizon.rgb*.5, saturate(r.y*.5+.5)), saturate(rough*1.3));
    // a soft bright band and a few cloud shapes, so that shiny things have something to show
    c *= .8+.5*KitN0(float2(atan2(r.x, r.z)*.32, r.y*.5)).r*(1-rough);
    if (_KitEnvP.x > 0) c = lerp(c, SAMPLE_TEXTURECUBE_LOD(_KitEnv, sampler_KitEnv, r, rough*(1.7-.7*rough)*_KitEnvP.y).rgb, _KitEnvP.x); return c;
}
float3 KitAmbient(float3 n)
{
    float3 up = _KitZenith.rgb*.95+_KitHorizon.rgb*.25, side = _KitHorizon.rgb*.62+_KitGlow.rgb*.14*saturate(dot(n.xz, _KitSunDir.xz)*.5+.5), dn = _KitGround.rgb*.75+_KitSunCol.rgb*.05;
    return (n.y > 0 ? lerp(side, up, n.y) : lerp(side, dn, -n.y))*(_KitSkyP.w > 0 ? _KitSkyP.w : 1);
}
// Exact height fog between the eye and a point. It takes the colour of the sky behind it and glows towards the sun.
float3 KitFog(float3 col, float3 ws)
{
    float3 v = ws-_WorldSpaceCameraPos; float3 fwd = -UNITY_MATRIX_V[2].xyz; if (unity_OrthoParams.w > .5) v = fwd*dot(v, fwd); float len = length(v); float3 d = v/max(len, .001);
    float k = 1/max(_KitFog.y, .01), y0 = (ws.y-v.y-_KitFog.z)*k, dy = v.y*k; float od = _KitFog.x*len*exp(-clamp(y0, -2, 60))*(abs(dy) > .001 ? (1-exp(-clamp(dy, -20, 60)))/dy : 1);
    float f = (1-exp(-max(od, 0)))*_KitFog.w*(1-_KitOffC.y); float3 fc = KitSkyBase(normalize(float3(d.x, max(d.y*.35, .02), d.z))); return lerp(col, lerp(fc, _KitFogCol.rgb, _KitFogCol.a), f);
}

// ---------- light through moving water (or thrown by glass)
float KitThreads(float2 p, float t)
{
    p = frac(p*.36)*6.2831853-250; float2 i = p; float c = 1; [unroll] for (int n = 0; n < 4; n++) { float q = t*(1-3.5/(n+1)); i = p+float2(cos(q-i.x)+sin(q+i.y), sin(q-i.y)+cos(q+i.x)); c += 1/length(float2(p.x*.005/sin(i.x+q), p.y*.005/cos(i.y+q))); }
    c = 1.17-pow(abs(c*.25), 1.4); c = abs(c); c *= c; c *= c; return min(c*c, 3);
}
half KitCaustic(float3 p, half3 n)
{
    float a = _KitWaterA.w*(1-_KitOffB.w); float2 o = max(_KitWaterBox.xy-p.xz, p.xz-_KitWaterBox.zw); float edge = 1-saturate(max(o.x, o.y)/max(_KitWaterA.z, .01)); float under = _KitWaterA.x-p.y;
    [branch] if (a <= 0 || edge <= 0 || under > _KitWaterA.y || under < -_KitWaterA.z) return 0; float t = _Time.y*_KitWaterB.y; float2 q = p.xz+_KitSunDir.xz/max(_KitSunDir.y, .3)*under;
    // under the surface it lies on the bottom; above it, it is thrown up onto walls and undersides
    if (under > 0 || _KitWaterB.z > .5) return KitThreads(q*_KitWaterB.x, t)*saturate(n.y*.8+.35)*(_KitWaterB.z > .5 ? 1 : exp(-under/_KitWaterA.y*1.5)*saturate(under*6))*a*edge;
    float up = saturate(1+under/_KitWaterA.z); return KitThreads((q+(1-abs(n.y))*p.y*float2(1, .8))*_KitWaterB.x*.6, t*.8)*up*up*saturate(.45-n.y*.6)*.55*a*edge;
}

// ---------- soft shadow: a disc of filtered taps whose size is given in metres, so it stays the same width in every cascade
half KitShadowTap(float3 ws)
{
    #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    float4 c = TransformWorldToShadowCoord(ws); half s = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, c.xyz); return (c.z <= 0 || c.z >= 1) ? 1 : lerp(1, s, _MainLightShadowParams.x*(1-_KitOffB.x));
    #else
    return 1;
    #endif
}
half KitShadow(float3 ws, float2 px)
{
    #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    #ifdef _MAIN_LIGHT_SHADOWS_CASCADE
    half k = ComputeCascadeIndex(ws);
    #else
    half k = 0;
    #endif
    float4 c = mul(_MainLightWorldToShadow[k], float4(ws, 1)); if (c.z <= 0 || c.z >= 1) return 1; float r = clamp(_KitShadowP.x*length(_MainLightWorldToShadow[k][0].xyz), 1.2*_MainLightShadowmapSize.x, 7*_MainLightShadowmapSize.x);
    float n = max(_KitShadowP.y, 5), s = 0, a0 = InterleavedGradientNoise(px, 0)*6.2831; [loop] for (int i = 0; i < (int)n; i++) { float a = i*2.39996+a0, q = sqrt((i+.5)/n)*r; s += SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, float3(c.xy+q*float2(cos(a), sin(a)), c.z)); }
    s /= n; return lerp(lerp(1, s, _MainLightShadowParams.x*(1-_KitOffB.x)), 1, GetMainLightShadowFade(ws));
    #else
    return 1;
    #endif
}

// ---------- the mirrored scene, blurred by roughness
float3 KitMirror(float2 suv, float2 bend, float blur) { suv.x = 1-suv.x; return SAMPLE_TEXTURE2D_LOD(_KitMirrorTex, sampler_KitMirrorTex, saturate(suv+bend), blur).rgb; }
float KitMirrorOn(float3 ws) { return abs(ws.y-_KitMirrorP.x) < .35 ? _KitMirrorP.y*(1-_KitOffB.z) : 0; }

// ---------- one lighting model for everything solid
struct KitSurf { float3 ws; half3 n, gn, v; float2 suv, px; half3 albedo, emission, through; half rough, metal, ao, wrap, depth, rim, mirror; };
half3 KitSpec(half3 n, half3 v, half3 l, half rough, half3 f0) { half a = max(rough*rough, .003); half3 h = normalize(v+l); half nh = saturate(dot(n, h)), lh = saturate(dot(l, h)); float d = (nh*a*a-nh)*nh+1; return min(a*a/(d*d+1e-6)*.25/max(lh*lh*(a+.5)*1.2, .06), 60)*f0; }
half3 KitOneLight(KitSurf s, half3 dif, half3 f0, half3 l, half3 c, half sh, half back)
{
    half nl = dot(s.n, l), sss = 1-_KitOffB.y, w = s.wrap*sss; half3 wrapped = saturate((nl+half3(w, w*.55, w*.4))/(1+w)); half3 r = c*sh*(dif*wrapped+KitSpec(s.n, s.v, l, s.rough, f0)*saturate(nl));
    // light that went in on the far side and came out here
    half t = pow(saturate(dot(-s.v, normalize(l+s.n*.35))), 4)*1.6+.35*saturate(.45-nl*.6); return r+s.through*c*back*t*sss*(.4+.6*sqrt(dif));
}
half3 KitShade(KitSurf s)
{
    half ssao = 1, sdir = 1;
    #if defined(_SCREEN_SPACE_OCCLUSION)
    { AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(s.suv); half k = (1-_KitOffA.w)*(1-_KitOffC.z); ssao = lerp(1, f.indirectAmbientOcclusion, k); sdir = lerp(1, f.directAmbientOcclusion, k); }
    #endif
    half occ = lerp(1, s.ao, 1-_KitOffA.w)*ssao; half3 dif = s.albedo*(1-s.metal), f0 = lerp(half3(.04, .04, .04), s.albedo, s.metal); half nv = saturate(dot(s.n, s.v)); Light m = GetMainLight();
    half sh = KitShadow(s.ws+s.gn*.02, s.px)*sdir*lerp(1, occ, .35), back = any(s.through > 0) ? KitShadowTap(s.ws+m.direction*s.depth) : 0;
    half3 c = KitOneLight(s, dif, f0, m.direction, m.color, sh, back); c += dif*m.color*KitCaustic(s.ws, s.gn)*lerp(.25, 1, sh)*1.4;
    half3 amb = KitAmbient(s.n); c += amb*(dif+s.through*.22*(1-_KitOffB.y))*occ;
    float3 r = reflect(-s.v, s.n); half fr = pow(1-nv, 5)*(1-s.rough*.85); half3 env = KitEnvLight(r, s.rough); half mir = s.mirror*KitMirrorOn(s.ws); if (mir > 0) env = lerp(env, KitMirror(s.suv, (s.n.xz-s.gn.xz)*float2(.10, .25), s.rough*7), mir); c += env*(f0+(1-f0)*fr*.8)*lerp(occ, 1, mir)*(mir > 0 ? 1 : lerp(.55, 1, 1-s.rough));
    #if defined(_ADDITIONAL_LIGHTS)
    uint count = GetAdditionalLightsCount(); for (uint i = 0u; i < count; i++) { Light a = GetAdditionalLight(i, s.ws, half4(1, 1, 1, 1)); half at = a.distanceAttenuation*a.shadowAttenuation*lerp(1, occ, .5); c += KitOneLight(s, dif, f0, a.direction, a.color, at, at); }
    #endif
    // edge light: strongest where the surface turns away, coloured by what is behind and above it
    half e = pow(1-nv, 3)*s.rim*(1-_KitOffC.x); c += e*(m.color*(.25+.75*sh)*saturate(dot(s.n, m.direction)*.6+.5)*.45+_KitHorizon.rgb*.35+_KitZenith.rgb*.25)*(.3+.7*sqrt(max(s.albedo, 1e-4)))*occ;
    return c+s.emission;
}
half4 KitOut(half3 c, float3 ws, half a) { return half4(min(max(KitFog(c, ws), 0), 90), a); }
#endif
