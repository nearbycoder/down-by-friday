#ifndef DBF_AIR_HLSL
#define DBF_AIR_HLSL
// What the air, the sky, the water and the lamps have in common. Globals are written by Daylight, Air, Lamps and Mirror.
// Opaque shaders need nothing from here: fog, light shafts and caustic light are laid over the whole picture from the depth texture. Transparent ones call DbfFog themselves.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
float4 _LabA, _LabB, _LabC;
float4 _DbfSun;      // towards the sun, w brightness 0..1 (day 1, night 0)
float4 _DbfSkySun;   // where the sky shows it, w size of the glow
float4 _DbfZen, _DbfHor, _DbfGlow, _DbfGnd, _DbfCloudL, _DbfCloudD;
float4 _DbfAmbU, _DbfAmbS; // light of the open sky from above and from the side: cooler than the horizon, so that shade is never the colour of the sun
float4 _DbfSkyP;     // stars, cumulus 0..1, high cloud 0..1, drift
float4 _DbfFog;      // density per metre, height falloff, base height, most it may hide
float4 _DbfMist;     // tint, how much of it
float4 _DbfWet;      // damp 0..1, puddles 0..1, rain 0..1, frost 0..1
float4 _DbfMirP;     // height, strength, 1/w, 1/h
float4 _DbfCau;      // centre x, half width, strength, reach up
float4 _DbfCloud;    // moving cloud shadows: strength, scale, drift, 0
float4 _DbfLampP[12], _DbfLampC[12]; float _DbfLamps;
float _DbfT;
TEXTURE2D(_DbfNoise); SAMPLER(sampler_DbfNoise);
TEXTURE2D(_DbfMirTex); SAMPLER(sampler_DbfMirTex);
half4 N2(float2 u) { return SAMPLE_TEXTURE2D(_DbfNoise, sampler_DbfNoise, u); }
half4 N0(float2 u) { return SAMPLE_TEXTURE2D_LOD(_DbfNoise, sampler_DbfNoise, u, 0); }
float Hash2(float2 p) { float3 q = frac(p.xyx*.1031); q += dot(q, q.yzx+33.33); return frac((q.x+q.y)*q.z); }

// ---------- sky and fog
float3 DbfSky(float3 d)
{
    float h = saturate(d.y); float3 c = lerp(_DbfHor.rgb, _DbfZen.rgb, pow(h*1.6/(1+h*.6), .62)); float s = saturate(dot(d, _DbfSkySun.xyz)), low = exp(-abs(d.y)*6);
    c += _DbfGlow.rgb*(pow(s, 3)*.55*(.3+.7*low)+pow(s, 24)*.8); return lerp(c, _DbfGnd.rgb+_DbfHor.rgb*.4, smoothstep(0, -.3, d.y));
}
float3 DbfFogCol(float3 d) { return lerp(DbfSky(normalize(float3(d.x, max(d.y*.4, .015), d.z))), _DbfMist.rgb, _DbfMist.a); }
float DbfFogAmount(float3 ws)
{
    float3 v = ws-_WorldSpaceCameraPos; float len = length(v); float k = 1/max(_DbfFog.y, .01), y0 = (_WorldSpaceCameraPos.y-_DbfFog.z)*k, dy = v.y*k;
    float back = v.z > .01 ? len*saturate((ws.z-8)/v.z) : max(len-40, 0); // the air between us and the building is clear: haze begins behind it
    float od = _DbfFog.x*back*exp(-clamp(y0, -2, 60))*(abs(dy) > .001 ? (1-exp(-clamp(dy, -20, 60)))/dy : 1); return (1-exp(-max(od, 0)))*_DbfFog.w*_LabC.y;
}
float3 DbfFog(float3 col, float3 ws) { return lerp(col, DbfFogCol(normalize(ws-_WorldSpaceCameraPos)), DbfFogAmount(ws)); }
float3 DbfAmbient(float3 n)
{
    float3 up = _DbfAmbU.rgb, side = _DbfAmbS.rgb, dn = _DbfGnd.rgb;
    return n.y > 0 ? lerp(side, up, n.y) : lerp(side, dn, -n.y);
}
float DbfCloudShade(float3 ws) { return 1-_DbfCloud.x*smoothstep(.45, .7, N0((ws.xz+ws.y*.6)*_DbfCloud.y+_DbfT*_DbfCloud.z).r); }

// ---------- sun shadow
half DbfTap(float3 ws)
{
    #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    float4 c = TransformWorldToShadowCoord(ws); half s = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, c.xyz); return (c.z <= 0 || c.z >= 1) ? 1 : lerp(1, s, _MainLightShadowParams.x*_LabB.x);
    #else
    return 1;
    #endif
}
half DbfSoft(float3 ws, float2 px)
{
    #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    #ifdef _MAIN_LIGHT_SHADOWS_CASCADE
    half k = ComputeCascadeIndex(ws);
    #else
    half k = 0;
    #endif
    float4 c = mul(_MainLightWorldToShadow[k], float4(ws, 1)); if (c.z <= 0 || c.z >= 1) return 1; float r = clamp(.10*length(_MainLightWorldToShadow[k][0].xyz), 1.2*_MainLightShadowmapSize.x, 6*_MainLightShadowmapSize.x);
    float s = 0, a0 = InterleavedGradientNoise(px, 0)*6.2831; [unroll] for (int i = 0; i < 9; i++) { float a = i*2.39996+a0, q = sqrt((i+.5)/9.)*r; s += SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, float3(c.xy+q*float2(cos(a), sin(a)), c.z)); }
    return lerp(1, s/9, _MainLightShadowParams.x*_LabB.x);
    #else
    return 1;
    #endif
}
// ---------- lamps the ground, the dust and the air know about
float3 DbfLampLight(float3 ws, float3 n, float wrap)
{
    float3 c = 0; [loop] for (int i = 0; i < (int)_DbfLamps; i++) { float3 l = _DbfLampP[i].xyz-ws; float d2 = dot(l, l), r = _DbfLampP[i].w; float f = saturate(1-d2/(r*r)); c += _DbfLampC[i].rgb*f*f/(1+d2*.35)*saturate((dot(n, l*rsqrt(max(d2, .01)))+wrap)/(1+wrap)); } return c;
}
// ---------- the mirrored scene. It is taken by a camera turned over below the ground, so it reads right to left
float3 DbfMirror(float2 suv, float2 bend, float blur) { suv.x = 1-suv.x; suv += bend; return SAMPLE_TEXTURE2D_LOD(_DbfMirTex, sampler_DbfMirTex, saturate(suv), blur).rgb; }
// ---------- light thrown by moving water
float DbfThreads(float2 p, float t)
{
    p = frac(p*.36)*6.2831853-250; float2 i = p; float c = 1; [unroll] for (int n = 0; n < 4; n++) { float q = t*(1-3.5/(n+1)); i = p+float2(cos(q-i.x)+sin(q+i.y), sin(q-i.y)+cos(q+i.x)); c += 1/length(float2(p.x*.005/sin(i.x+q), p.y*.005/cos(i.y+q))); }
    c = 1.17-pow(abs(c*.25), 1.4); c = abs(c); c *= c; c *= c; return min(c*c, 3);
}
// ---------- one small lighting model: sun, sky, lamps, light through thin things, rim
float3 DbfLit(float3 ws, float3 n, float3 v, float3 alb, float rough, float through, float ao, float2 px)
{
    Light m = GetMainLight(); float nl = dot(n, m.direction), sh = DbfSoft(ws+n*.03, px)*DbfCloudShade(ws); ao = lerp(1, ao, _LabA.w); rough = lerp(.7, rough, _LabA.z);
    float3 c = alb*(m.color*sh*(saturate(nl)*(1-through*.4)+through*_LabB.y*saturate(-nl*.8+.25))+DbfAmbient(n)*ao+DbfLampLight(ws, n, .3));
    float3 h = normalize(v+m.direction); float a = rough*rough, nh = saturate(dot(n, h)), d = (nh*a*a-nh)*nh+1; c += m.color*sh*min(a*a/(d*d+1e-5)*.25, 20)*.04*saturate(nl);
    float e = pow(1-saturate(dot(n, v)), 4)*_LabC.x; return c+e*(DbfFogCol(reflect(-v, n))*.35+m.color*sh*.12)*ao*(1-rough*.6);
}
#endif
