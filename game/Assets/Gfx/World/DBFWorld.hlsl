#ifndef DBF_WORLD
#define DBF_WORLD
// The one surface of the game. Models, building blocks, room linings and window glass all come through here.
// Sky, air, soft shadows, mirror and caustics are the kit's; everything about how a building is made, breaks, ages and gets wet is here.
#include "Assets/Kit/Shaders/Kit.hlsl"

// ---------- globals. The Lab vectors are 1 = on (GameApi.cs, Lab)
float4 _LabA, _LabB, _LabC;
float _Wet;                    // rain on everything, 0..1
float _DbfSpotter;             // 1 when the spotter works for you: stress shows
float4 _DbfDustCol;            // colour of settled dust, a = how much lies everywhere
float4 _DbfRoomsP;             // 1 / rooms, rooms, warmth of lamps now 0..1, 0
TEXTURE2D_ARRAY(_Albedo); SAMPLER(sampler_DbfTrilinearRepeatAniso8); TEXTURE2D_ARRAY(_Normal); TEXTURE2D_ARRAY(_Mask);
TEXTURE2D_FLOAT(_DbfRooms);    // one column per room: lamp xyz + reach, box x0 y0 x1 y1, light rgb + how closed in, paint rgb + health

// ---------- one instance = one piece
UNITY_INSTANCING_BUFFER_START(DbfProps)
UNITY_DEFINE_INSTANCED_PROP(float4, _Size)    // half size xyz, layer
UNITY_DEFINE_INSTANCED_PROP(float4, _Rest)    // where the drawing put it (texture origin), damage, stress
UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)    // rgb, seed
UNITY_DEFINE_INSTANCED_PROP(float4, _Torn)    // left right bottom top: 1 = this side was ripped off its neighbour
UNITY_DEFINE_INSTANCED_PROP(float4, _Skin4)   // left right bottom top: layer + 32 * (room + 1)
UNITY_DEFINE_INSTANCED_PROP(float4, _Kind)    // how it is built, bevel, room + 1 of the whole piece, dust
UNITY_DEFINE_INSTANCED_PROP(float4, _Glow)    // rgb light it gives off, hot 0..1
UNITY_INSTANCING_BUFFER_END(DbfProps)
#define DP(n) UNITY_ACCESS_INSTANCED_PROP(DbfProps, n)

#define K_PLAIN 0
#define K_BRICK 1
#define K_PLASTER 2
#define K_TIMBER 3
#define K_CONCRETE 4
#define K_FLOORTIMBER 5
#define K_FLOORCONCRETE 6
#define K_ROOF 7
#define K_STONE 8
#define K_STEEL 9
#define K_GLASS 10
#define K_LINING 11
#define K_PLEAT 12

static const float kPer[32] = { .6667,.6667,.6667,.6667, .6667,.6667,.6667,.6667, .6667,.6667,.6667,.6667, .6667,.6667,.6667,.6667, .6667,.6667,.6667,.6667, .6667,.6667,.6667,.6667, .8333,.8333,.8333,.8333, .8333,.5,.5,.5 };
static const float kRim[32] = { .10,.10,.12,.10, .10,.35,.22,.08, .30,.40,.12,.50, .30,.55,.22,.14, .12,.35,.45,.6, .55,.35,.25,.20, .06,.06,.06,.06, .2,.08,.06,.6 };

struct A { float3 pos : POSITION; float3 nor : NORMAL; float4 col : COLOR; float4 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 lp : TEXCOORD1; half3 n : TEXCOORD2; half3 ln : TEXCOORD3; half4 col : TEXCOORD4; float4 uv : TEXCOORD5; half4 tint : TEXCOORD6; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

// The surface of a break: signed, and a function of the place in the drawing only, so both halves of a crack fit together.
float DbfJag(float edge, float a, float z) { float2 n = KitN0(float2(a*.47+edge*.713, z*.31+edge*.377)).rg; float f = KitN0(float2(a*1.63-edge*.31, z*1.21+.37)).r; return (n.r-.5)*1.5+(f-.5)*.9; }

V DbfVert(A v)
{
    V o = (V)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); float3 lp = v.pos;
#if defined(DBF_BLOCK) || defined(DBF_PANEL) || defined(DBF_GLASS)
    float4 sz = DP(_Size), rest = DP(_Rest), torn = DP(_Torn), kind = DP(_Kind); float seed = DP(_Tint).w; float3 inner = v.pos; float bev = min(kind.y, .45*min(sz.x, min(sz.y, sz.z)));
    lp = inner*(sz.xyz-bev)+v.nor*bev; float3 q = float3(lp.xy+rest.xy, lp.z);
    if (dot(torn, 1) > .01)
    {
        float4 w = torn*smoothstep(.15, 1, float4(-inner.x, inner.x, -inner.y, inner.y)); float amp = min(.17, .42*min(sz.x, sz.y));
        lp.x += amp*(DbfJag(rest.x-sz.x, q.y, q.z)*w.x+DbfJag(rest.x+sz.x, q.y, q.z)*w.y); lp.y += amp*(DbfJag(rest.y-sz.y, q.x+3.1, q.z)*w.z+DbfJag(rest.y+sz.y, q.x+3.1, q.z)*w.w);
        // corners torn on both sides are knocked off
        float c = (w.x+w.y)*(w.z+w.w), r = KitHash(float2(inner.x > 0 ? 7.1 : 1.3, inner.y > 0 ? 3.7 : 9.2)+seed*57); lp.xy *= 1-c*(.08+.34*r); lp.z *= 1-max(max(w.x, w.y), max(w.z, w.w))*.10*KitHash(float2(q.x*3.1+inner.x, q.y*2.3+inner.y+seed));
    }
    o.uv = 0; o.col = half4(1, 1, 1, 0); o.tint = half4(DP(_Tint).rgb, 1);
#else
    o.uv = v.uv0; o.col = half4(v.col.rgb*v.col.rgb*(v.col.rgb*.305+.695), v.col.a); o.tint = half4(v.uv1.rgb*v.uv1.rgb*(v.uv1.rgb*.305+.695), 1);   // both are written as sRGB
#endif
    o.lp = lp; o.ws = TransformObjectToWorld(lp); o.ln = v.nor; o.n = TransformObjectToWorldNormal(v.nor); o.cs = TransformWorldToHClip(o.ws); return o;
}

// ---------- rooms
struct DbfRoom { float4 lamp, box, light, paint; };
DbfRoom DbfGetRoom(float id) { DbfRoom r; int x = (int)(id+.5); r.lamp = LOAD_TEXTURE2D(_DbfRooms, int2(x, 0)); r.box = LOAD_TEXTURE2D(_DbfRooms, int2(x, 1)); r.light = LOAD_TEXTURE2D(_DbfRooms, int2(x, 2)); r.paint = LOAD_TEXTURE2D(_DbfRooms, int2(x, 3)); return r; }
// how much of a room's lining is left at a place in the drawing: below 0 it has fallen
float DbfTear(float2 p, float4 box, float health)
{
    float2 u = p-box.xy, s = box.zw-box.xy; float e = min(min(u.x, s.x-u.x), min(u.y, s.y-u.y)); float n = KitN(p*.21+.17).r*.55+KitN(p*.93).r*.30+KitN(p*2.9+.4).r*.15;
    float hold = n+.10*saturate(1-e*1.2); return hold-(1-health)*1.12+.13;   // corners hang on longest
}

// ---------- cracks: cell borders pushed about by noise. x = open crack, y = lit lip
float DbfCell(float2 p, float seed, out float id)
{
    float2 i = floor(p), f = p-i; float a = 9, b = 9; id = 0;
    [unroll] for (int y = -1; y <= 1; y++) [unroll] for (int x = -1; x <= 1; x++) { float2 g = float2(x, y), h = float2(KitHash(i+g+seed), KitHash(i+g+seed+31.7)); float2 r = g+h-f; float d = dot(r, r); if (d < a) { b = a; a = d; id = h.x; } else if (d < b) b = d; }
    return sqrt(b)-sqrt(a);
}
half2 DbfCracks(float2 p, half dmg, half3 vl, float seed)
{
    half3 n = KitN(p*.61).rba; float2 w = p*1.35+(KitN(p*.23+seed).r-.5)*1.6+(n.yz-.5)*.16; float id; float e = DbfCell(w, seed*17, id); float open = saturate(dmg*1.7-id*.9)*.075+.0; float e2 = 1, id2;
    if (dmg > .35) e2 = DbfCell(w*2.7+4.3, seed*5, id2); float fine = saturate(dmg*1.5-.55-id*.4)*.07; float aa = fwidth(e)*1.2+.004; half c = 1-smoothstep(open-aa*.5, open+aa, e); c = max(c*step(.002, open), (1-smoothstep(fine-aa, fine+aa*2, e2))*.75*step(.002, fine));
    float lipW = open*2.2+.015; half lip = (1-smoothstep(open, lipW, e))*step(.002, open); return half2(c, lip*(1-c));
}

float3 DbfRipple(float2 p, float t)
{
    float2 r = 0; [unroll] for (int k = 0; k < 2; k++) { float2 q = p*(2.1+k*1.3)+k*7.3, i = floor(q), f = q-i-.5; float h = KitHash(i), a = frac(t*(.9+.3*h)+h*7); float2 c = f-(float2(KitHash(i+3), KitHash(i+9))-.5)*.5; float d = length(c); r += c/max(d, .01)*sin((d-a*.45)*48)*exp(-abs(d-a*.45)*22)*(1-a)*.5; } return float3(r, 0);
}

struct Tex { half4 a, m; half2 n; };
Tex DbfTex(float layer, float2 uv, float2 dx, float2 dy)
{
    Tex t; float k = kPer[(int)layer]; uv *= k; dx *= k; dy *= k; t.a = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Albedo, sampler_DbfTrilinearRepeatAniso8, uv, layer, dx, dy); t.m = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Mask, sampler_DbfTrilinearRepeatAniso8, uv, layer, dx, dy); t.n = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Normal, sampler_DbfTrilinearRepeatAniso8, uv, layer, dx, dy).xy*2-1; return t;
}
half3 DbfAxis(half3 n) { half3 w = abs(n); w *= w; w *= w; w = saturate(w/(w.x+w.y+w.z)-.04); return w/(w.x+w.y+w.z); }
bool DbfMetal(float l) { return l > 8.5 && l < 13.5; }

// ---------- everything known about a pixel
struct Surf { KitSurf k; half indoor, corner; float room; half alpha; half3 lampTint; half stress; };

Surf DbfBuild(V i, bool front)
{
    Surf o = (Surf)0; KitSurf s = (KitSurf)0; s.ws = i.ws; s.v = GetWorldSpaceNormalizeViewDir(i.ws); s.px = i.cs.xy; s.suv = GetNormalizedScreenSpaceUV(i.cs); half3 gn = normalize(i.n)*(front ? 1 : -1), ln = normalize(i.ln)*(front ? 1 : -1); half nk = _LabA.y*(1-_KitOffA.y), nz = _LabA.x*(1-_KitOffA.x), rk = _LabA.z*(1-_KitOffA.z), sss = _LabB.y;
    float4 rest = DP(_Rest), kind = DP(_Kind), glow = DP(_Glow), tint4 = DP(_Tint); half dmg = rest.z; float seed = tint4.w; o.alpha = 1; half3 bend = 0; half through = 0, dye = 0, tearCore = 0; half3 thinCol = 1;
#if defined(DBF_BLOCK) || defined(DBF_PANEL) || defined(DBF_GLASS)
    float4 sz = DP(_Size), torn = DP(_Torn), sk = DP(_Skin4); float3 q = float3(i.lp.xy+rest.xy, i.lp.z); int kd = (int)(kind.x+.5); half slope = 1; if (kd == 13) { kd = K_ROOF; slope = -1; }   // 13: a roof falling to the right
    half3 al = abs(ln); int side = al.z >= al.x && al.z >= al.y ? 4 : al.x > al.y ? (ln.x < 0 ? 0 : 1) : (ln.y < 0 ? 2 : 3);
    float skin = side == 4 ? sz.w+32*kind.z : sk[side]; o.room = floor(skin/32)-1; float layer = skin-32*(o.room+1); half ripped = side == 4 ? 0 : torn[side]; half3 tint = side == 4 || abs(layer-sz.w) < .5 ? i.tint.rgb : 1;
    float2 uv = side == 4 ? q.xy : side < 2 ? q.zy : q.xz, dx = ddx(uv), dy = ddy(uv); half3 U = side == 4 ? half3(1, 0, 0) : side < 2 ? half3(0, 0, 1) : half3(1, 0, 0), W = side == 4 || side < 2 ? half3(0, 1, 0) : half3(0, 0, 1);
    DbfRoom rm = (DbfRoom)0; [branch] if (o.room > -.5) { rm = DbfGetRoom(o.room); o.indoor = saturate(rm.light.w); if (abs(layer-3) < .5 && (kd == K_LINING || (side < 2 && kd != K_PLAIN))) tint = rm.paint.rgb; else if (abs(layer-3) < .5 && side == 2 && kd != K_PLAIN) tint = half3(.86, .82, .74); }
    // slates lie across the slope and climb it; boards and floor finishes run along the piece
    if (side == 3 && kd == K_ROOF) { uv = float2(q.z, q.x*slope); dx = float2(ddx(q.z), ddx(q.x)*slope); dy = float2(ddy(q.z), ddy(q.x)*slope); U = half3(0, 0, 1); W = half3(slope, 0, 0); }
    if (side == 3 && (abs(layer-5) < .5 || abs(layer-4) < .5)) { uv = uv.yx; dx = dx.yx; dy = dy.yx; half3 t = U; U = W; W = t; }
    Tex t = DbfTex(layer, uv, dx, dy); half3 alb = t.a.rgb*tint; half rough = t.m.r, ao = t.m.g, metal = DbfMetal(layer) ? t.m.a : 0; bend = (U*t.n.x+W*t.n.y)*nk; if (!DbfMetal(layer) && (abs(layer-20) < .5 || abs(layer-23) < .5 || abs(layer-31) < .5)) through = t.m.a;
    if (side == 3 && abs(layer-5) < .5) { float bx = q.x/.128, bi = floor(bx), bf = abs(frac(bx)-.5)*.128, bz = abs(frac(q.z/1.7+KitHash(bi)*3)-.5)*1.7; half gp = 1-smoothstep(.0015, .0035+fwidth(q.x)*.5, .064-bf); gp = max(gp, 1-smoothstep(.002, .006, .85-bz)); alb *= (.74+.5*KitHash(bi+.3))*(1-.75*gp); ao *= 1-.5*gp; rough = saturate(rough*.75+.3*gp); }
    float4 toEdge = float4(i.lp.x+sz.x, sz.x-i.lp.x, i.lp.y+sz.y, sz.y-i.lp.y);
    half4 big = KitN(uv*.11+seed*.0), mid = KitN(uv*.57+.31), fine = KitN(uv*2.3); 
    // ---- the cut face: what the wall and the floor are made of
    #if !defined(DBF_PANEL)
    [branch] if (side == 4)
    {
        half4 room4 = step(31.5, sk); float2 l = i.lp.xy;
        if (kd == K_FLOORTIMBER)
        {
            float jx = (frac(q.x/.42)-.5)*.42, jw = .046; half joist = 1-smoothstep(jw-.004, jw+.004, abs(jx)); half inside = smoothstep(.030, .034, toEdge.z)*smoothstep(.044, .050, toEdge.w); float jid = floor(q.x/.42);
            float2 jr = float2(jx, l.y)+float2(KitHash(jid)-.5, KitHash(jid+7)-.5)*.10; half ring = sin(length(jr*float2(1, .8))*230+mid.r*9)*.5+.5; half3 jc = half3(.50, .33, .19)*(.72+.30*ring)*(.8+.4*KitHash(jid+3));
            half3 vc = half3(.030, .022, .017)*(1+2*mid.r); half shade = saturate((sz.y-.045-l.y)*9)*.75+.25; half3 jo = lerp(vc, jc*lerp(.55, 1, shade), joist); alb = lerp(alb, jo, inside); ao *= lerp(1, lerp(.25, shade, joist), inside); rough = lerp(rough, .88, inside); bend *= 1-inside*.8; bend.x += inside*joist*jx*6*nk;
            half board = 1-smoothstep(.044, .050, toEdge.w); half gap = 1-smoothstep(.0, .006, abs(frac(q.x/.145)-.5)*.145); alb = lerp(alb, half3(.42, .25, .13)*(.75+.5*KitHash(floor(q.x/.145+.5)))*(1-.7*gap)*(.7+.6*fine.r), board); 
            half pl = (1-smoothstep(.030, .034, toEdge.z)); alb = lerp(alb, half3(.80, .76, .68)*(.8+.3*fine.r), pl); rough = lerp(rough, .9, pl);
        }
        else if (kd == K_FLOORCONCRETE)
        {
            float2 c = float2((frac(q.x/.30)-.5)*.30, toEdge.z-.065); float d = length(c); half bar = 1-smoothstep(.013, .017, d), halo = 1-smoothstep(.017, .05, d); alb = lerp(alb, alb*half3(.72, .55, .42), halo*.6); alb = lerp(alb, half3(.26, .11, .05), bar); rough = lerp(rough, .55, bar);
            half screed = 1-smoothstep(.055, .060, toEdge.w); alb = lerp(alb, half3(.62, .59, .53)*(.8+.3*fine.r), screed*room4.w); half line_ = 1-smoothstep(.0, .008, abs(toEdge.w-.06)); alb *= 1-.5*line_*room4.w; half pl = (1-smoothstep(.026, .030, toEdge.z))*room4.z; alb = lerp(alb, half3(.82, .79, .72)*(.85+.25*fine.r), pl);
        }
        else if (kd == K_ROOF)
        {
            float cx = frac(q.x/.24), lap = smoothstep(0, .10, cx); float cl = toEdge.w+(cx-.5)*.035; half slate = 1-smoothstep(.045, .052, cl); half batten = (1-smoothstep(.0, .006, max(abs(frac(q.x/.30+.2)-.5)*.30-.022, abs(cl-.074)-.02))); half deck = smoothstep(.10, .106, cl);
            half3 wood = half3(.40, .27, .16)*(.7+.6*KitN(float2(q.y*3, q.x*.3)).r); half3 r = lerp(half3(.03, .025, .02), wood, max(batten, deck*.9)); alb = lerp(r, alb*(.55+.45*lap), slate); ao *= lerp(1, .5, (1-slate)*(1-deck)); rough = lerp(.85, rough, slate); bend *= slate;
        }
        // plaster where the wall meets a room, and its shadow line
        if (kd != K_FLOORTIMBER && kd != K_FLOORCONCRETE && kd != K_GLASS && kd != K_STEEL && kd != K_LINING) { half4 d = 1-smoothstep(.024, .029, toEdge); half pl = max(max(d.x*room4.x, d.y*room4.y), max(d.z*room4.z, d.w*room4.w)); half4 d2 = 1-smoothstep(.0, .010, abs(toEdge-.031)); half sh = max(max(d2.x*room4.x, d2.y*room4.y), max(d2.z*room4.z, d2.w*room4.w)); alb *= 1-.55*sh; alb = lerp(alb, half3(.83, .79, .71)*(.82+.28*fine.r), pl); rough = lerp(rough, .92, pl); bend *= 1-pl*.8; metal *= 1-pl; }
    }
    #endif
    // ---- room linings: skirting and rails are pieces of their own, here only the paper, its seams and its age
    if (o.room > -.5 && (side != 4 || kd == K_LINING) && layer > 2.5 && layer != 5)
    {
        half seam = 1-smoothstep(.0, .004+fwidth(uv.x), abs(frac(uv.x/.53)-.5)*.53); alb *= 1-.10*seam*step(23.5, layer); float2 rel = q.xy-rm.box.xy; half stain = smoothstep(.58, .80, big.r*.75+mid.r*.35)*nz; alb = lerp(alb, alb*half3(.80, .68, .50), stain*.55); alb *= lerp(1, .84+.3*mid.r, nz);
    }
    if (kd == K_PLEAT) { float fx = i.lp.x*62+KitN(float2(q.x*.7, q.y*.25)).r*5; bend.x += cos(fx)*.75*nk*step(3.5, side); alb *= .80+.24*sin(fx); ao *= .75+.25*sin(fx); }
    // ---- where it was ripped: the inside of the material
    {
        half nn = mid.r*.09+fine.r*.045; half4 near = 1-smoothstep(nn+.015, nn+.035, toEdge); half4 b4 = near*step(.3, torn); half brk = side == 4 ? max(max(b4.x, b4.y), max(b4.z, b4.w)) : ripped; 
        #if defined(DBF_PANEL)
        float left = DbfTear(q.xy, rm.box, rm.paint.w); clip(left); brk = rm.paint.w < .999 ? 1-smoothstep(.02, .045, left) : 0; half lath = kd == K_LINING ? 1 : 0; tearCore = brk*lath;
        #endif
        [branch] if (brk > .003)
        {
            half3 cc; half cr = .93, ca = 1; float2 cb; float cid; float ce = DbfCell(uv*(kd == K_CONCRETE || kd == K_FLOORCONCRETE || kd == K_STONE ? 17 : 8)+3, 3, cid);
            if (kd == K_TIMBER || kd == K_FLOORTIMBER) { half fib = KitN(float2(uv.y*7.3, uv.x*.7)).r, f2 = KitN(float2(uv.y*19, uv.x*1.9)).g; cc = half3(.72, .49, .27)*(.45+.55*fib+.35*f2); cb = float2(0, (fib-.5)*3.4); }
            else if (kd == K_CONCRETE || kd == K_FLOORCONCRETE) { half peb = smoothstep(.10, .28, ce); cc = lerp(half3(.50, .48, .44), lerp(half3(.36, .32, .29), half3(.66, .60, .51), cid), peb)*(.75+.4*fine.r); cb = (fine.ba-.5)*3+(mid.ba-.5)*2; ca = .55+.45*peb; }
            else if (kd == K_BRICK) { float2 bq = float2(uv.x*4.65+.5*fmod(abs(floor(uv.y*13.33)), 2), uv.y*13.33); float2 bf = abs(frac(bq)-.5); half mort = smoothstep(.40, .46, max(bf.y, bf.x*1.0+.03)); half3 red = t.a.rgb*i.tint.rgb; red = lerp(red, half3(.58, .24, .13), .45)*(.65+.7*KitHash(floor(bq)+.5))*(.8+.45*fine.r); cc = lerp(red, half3(.60, .56, .50)*(.7+.5*fine.r), mort); cb = (mid.ba-.5)*3.5+(fine.ba-.5)*2.6; ca = 1-.35*mort; }
            else if (kd == K_PLASTER || kd == K_LINING) { float ly = frac(q.y/.052); half lathe = smoothstep(.10, .16, ly)*smoothstep(.98, .92, ly); half3 w = half3(.47, .34, .22)*(.6+.7*KitN(float2(q.x*.8, floor(q.y/.052)*.37)).r); half3 keys = half3(.70, .66, .59)*(.75+.3*fine.r); cc = lerp(half3(.05, .042, .035), w, lathe); if (side != 4 || kd == K_PLASTER) cc = lerp(cc, keys, .55*step(.45, mid.r)); cb = float2(0, (ly-.55)*1.6*lathe); ca = lerp(.35, 1, lathe); }
            else if (kd == K_ROOF) { cc = alb*.75*(.7+.6*fine.r); cb = (fine.ba-.5)*4; }
            else { cc = lerp(alb, dot(alb, .33), .4)*(.75+.5*fine.r)*1.1; cb = (mid.ba-.5)*3.2+(fine.ba-.5)*2; }
            alb = lerp(alb, cc, brk); rough = lerp(rough, cr, brk); ao *= lerp(1, ca, brk); metal *= 1-brk*step(kind.x, 8.5); bend = lerp(bend, (U*cb.x+W*cb.y)*nk, brk); through *= 1-brk;
            half lipE = brk*(1-brk)*4; alb *= 1-.35*lipE;
        }
        // broken faces are faceted: take the normal from the triangle itself
        if (ripped > .5) { half3 fn = normalize(cross(ddy(i.ws), ddx(i.ws))); fn *= dot(fn, gn) < 0 ? -1 : 1; gn = normalize(lerp(gn, fn, .85)); }
    }
#else
    // ---- a model: layer, light, shade and translucency come with the vertices
    float layer = floor(i.uv.x+.5); half3 w = DbfAxis(ln); float3 q = i.lp; Tex t; t.a = 0; t.m = 0; half3 b = 0; float3 dx3 = ddx(q), dy3 = ddy(q); int side = 5; int kd = 0; float2 uv = w.z > .5 ? q.xy : w.x > .5 ? q.zy : q.xz;
    [branch] if (w.z > 0) { Tex a = DbfTex(layer, q.xy, dx3.xy, dy3.xy); t.a += w.z*a.a; t.m += w.z*a.m; b += w.z*half3(a.n, 0); }
    [branch] if (w.x > 0) { Tex a = DbfTex(layer, q.zy, dx3.zy, dy3.zy); t.a += w.x*a.a; t.m += w.x*a.m; b += w.x*half3(0, a.n.y, a.n.x); }
    [branch] if (w.y > 0) { Tex a = DbfTex(layer, q.xz, dx3.xz, dy3.xz); t.a += w.y*a.a; t.m += w.y*a.m; b += w.y*half3(a.n.x, 0, a.n.y); }
    half3 alb = t.a.rgb*i.tint.rgb*tint4.rgb; alb = lerp(alb, i.col.rgb*(.72+.36*t.m.b)*tint4.rgb, saturate(i.col.a)); half rough = t.m.r, ao = t.m.g*i.uv.z, metal = DbfMetal(layer) ? t.m.a : 0; bend = b*nk; through = i.uv.w*(DbfMetal(layer) ? 1 : lerp(.6, 1, t.m.a)); s.emission = alb*(max(i.uv.y, 0)+glow.rgb*(1+max(-i.uv.y, 0)));   // below 0: how much brighter it is than the rest when switched on
    half4 big = KitN(uv*.13+seed), mid = KitN(uv*.61+seed), fine = KitN(uv*2.7); half brk = 0; o.room = kind.z-1; DbfRoom rm = (DbfRoom)0; [branch] if (o.room > -.5) { rm = DbfGetRoom(o.room); o.indoor = saturate(rm.light.w); }
#endif
    half up = gn.y; float3 rp = float3(i.lp.xy+rest.xy, i.lp.z);
#if !(defined(DBF_BLOCK) || defined(DBF_PANEL) || defined(DBF_GLASS))
    rp = i.ws;
#endif
    // ---- 01: nothing is evenly coloured. Broad weather, small wear, streaks of rain under every ledge, soot high up, damp low down
    half var = (big.r-.5)*.34+(mid.r-.5)*.22+(fine.r-.5)*.10; alb *= 1+var*nz*(o.room > -.5 ? .7 : 1); rough = saturate(rough*(1+(mid.r-.5)*.45*nz*rk)); 
    half outside = o.room < -.5 ? 1 : 0;
    #if !defined(DBF_PANEL) && !defined(DBF_GLASS)
    {
        half st = KitN(float2(rp.x*.83+rp.z*.61, rp.y*.055)).r, st2 = KitN(float2(rp.x*2.9+rp.z*2.1, rp.y*.11+.4)).r; half streak = smoothstep(.50, .78, st*.62+st2*.42)*(1-abs(up)); alb *= 1-.30*streak*outside*nz;
        #if defined(DBF_BLOCK)
        half damp = saturate(1-(rp.y-.15-(big.r-.4)*1.5)/1.1)*outside*nz; alb = lerp(alb, alb*half3(.52, .56, .46), damp*.8); rough = lerp(rough, rough*.72, damp*.6); half moss = damp*smoothstep(.55, .72, mid.r*.6+fine.r*.5); alb = lerp(alb, half3(.10, .15, .045)*(.6+.9*fine.r), moss*.7); 
        #endif
    }
    #endif
    // ---- cracks
    [branch] if (dmg > .03) { half3 vl = half3(dot(s.v, 1), 0, 0); half2 c = DbfCracks(uv, dmg, vl, 1+floor(seed*7)*.0); 
        #if defined(DBF_GLASS)
        alb = lerp(alb, .85, c.x*.8); o.alpha = max(o.alpha, c.x);
        #else
        alb *= lerp(1, .10, c.x); ao *= lerp(1, .25, c.x); alb *= 1+.35*c.y; bend *= 1-c.x; half2 g = (KitN(uv*.61).ba-.5); s.rough = 0; rough = lerp(rough, .95, c.x+c.y*.5);
        #endif
    }
    // ---- dust lies where a surface looks up; much of it after a fall
    half3 n = normalize(gn+TransformObjectToWorldDir(bend, false)*1.45); half dustA = saturate(kind.w+_DbfDustCol.a); half ds = saturate(smoothstep(.25, .8, up)*(.25+1.1*mid.r)*dustA*1.4+dustA*.22*(.4+mid.r)); ds *= nz*.8+.2; alb = lerp(alb, _DbfDustCol.rgb*(.82+.3*fine.r), ds*.8); rough = lerp(rough, .95, ds); metal *= 1-ds;
    // ---- wet: darker, glossier, and rings where the drops land
    half wet = max(_Wet, _KitWet.x)*(o.room > -.5 ? 1-o.indoor : 1); [branch] if (wet > .01) { half ww = wet*saturate(up*.6+.62+(mid.r-.5)*.8); alb *= lerp(1, .52, ww*(1-metal)); half pool = ww*smoothstep(.40, .60, big.r*.6+mid.r*.45)*saturate(up*4-3); rough = lerp(rough, .24, ww*.75*rk); rough = lerp(rough, .04, pool); float3 rp2 = 0; if (up > .7) rp2 = DbfRipple(i.ws.xz, _Time.y).xyz; n = normalize(lerp(n, gn+half3(rp2.x, 0, rp2.y)*.5*nk, pool*.95+ww*.15)); s.mirror = pool; }
    // ---- fire
    half hot = glow.w; [branch] if (hot > .01) { half fl = KitN(uv*.7+float2(_Time.y*.02, -_Time.y*.05)).r*.6+KitN(uv*2.1-_Time.y*.04).g*.5; half em = smoothstep(.52, .80, fl)*hot; alb = lerp(alb, half3(.03, .025, .022), hot*.75); s.emission += half3(5.5, 1.35, .18)*em*em+half3(.5, .07, .01)*hot; rough = lerp(rough, .95, hot*.5); }
#if defined(DBF_BLOCK) || defined(DBF_PANEL)
    s.emission += glow.rgb*alb*(side == 4 || kd == K_PLAIN ? 1 : .4);
#endif
    s.albedo = saturate(alb); s.rough = clamp(lerp(.62, rough, rk), .05, 1); s.metal = metal; s.ao = ao; s.n = n; s.gn = gn; s.rim = kRim[(int)layer]*(1-ds*.7); s.wrap = (layer > 19.5 && layer < 21.5) || layer > 30.5 || abs(layer-23) < .5 ? .5 : layer < 16.5 ? .06 : .1; s.wrap *= sss; s.depth = .05;
    s.through = through*sss*s.albedo*half3(1.35, 1.0, .62)*2.5;
    // corners of a room hold the dark
    if (o.room > -.5)
    {
        float3 d = float3(min(i.ws.x-rm.box.x, rm.box.z-i.ws.x), min(i.ws.y-rm.box.y, rm.box.w-i.ws.y), 1.9-i.ws.z); half3 k = 1-half3(.42, .42, .5)*exp(-max(d, 0)/half3(.34, .34, .40)); half3 an = abs(gn); k = lerp(k, 1, saturate(an*1.2)); o.corner = lerp(1, k.x*k.y*k.z, o.indoor); half top = saturate((rm.box.w-i.ws.y)/1.1); o.corner *= lerp(1, .72+.28*top, o.indoor*(1-an.y));
        o.indoor *= smoothstep(-2.6, -.4, i.ws.z);
    }
    else o.corner = 1;
    o.stress = rest.w*_DbfSpotter; o.k = s; return o;
}

// ---------- light. The kit's model for sun, sky and rim, plus one honest lamp per room that never leaks through a floor
half3 DbfShade(Surf o)
{
    KitSurf s = o.k; half ssao = 1, sdir = 1, aoOn = _LabA.w*(1-_KitOffA.w);
    #if defined(_SCREEN_SPACE_OCCLUSION)
    { AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(s.suv); half k = aoOn*(1-_KitOffC.z); ssao = lerp(1, f.indirectAmbientOcclusion, k); sdir = lerp(1, f.directAmbientOcclusion, k); }
    #endif
    half occ = lerp(1, s.ao*o.corner, aoOn)*ssao; half3 dif = s.albedo*(1-s.metal), f0 = lerp(half3(.04, .04, .04), s.albedo, s.metal); half nv = saturate(dot(s.n, s.v)); Light m = GetMainLight();
    half shOn = _LabB.x, sh = lerp(1, KitShadow(s.ws+s.gn*.035, s.px), shOn)*sdir*lerp(1, occ, .35), back = any(s.through > 0) ? lerp(1, KitShadowTap(s.ws+m.direction*max(s.depth, .12)), shOn) : 0;
    half3 c = KitOneLight(s, dif, f0, m.direction, m.color, sh, back); c += dif*m.color*KitCaustic(s.ws, s.gn)*_LabB.w*lerp(.25, 1, sh)*1.4;
    half open = 1-o.indoor*.80; half3 amb = KitAmbient(s.n)*open; c += amb*(dif+s.through*.22)*occ;
    float3 r = reflect(-s.v, s.n); half fr = pow(1-nv, 5)*(1-s.rough*.85); half3 env = KitEnvLight(r, s.rough)*lerp(1, .35, o.indoor); half mir = s.mirror*KitMirrorOn(s.ws)*_LabB.z; if (mir > 0) env = lerp(env, KitMirror(s.suv, (s.n.xz-s.gn.xz)*float2(.10, .25), s.rough*7), mir); half3 spec = env*(f0+(1-f0)*fr*.8)*lerp(occ, 1, mir)*(mir > 0 ? 1 : lerp(.55, 1, 1-s.rough)); c += spec;
    // the lamp of this room: direct, and once more off the walls
    [branch] if (o.room > -.5)
    {
        DbfRoom rm = DbfGetRoom(o.room); float3 L = rm.lamp.xyz-s.ws; float d2 = dot(L, L), d = sqrt(d2); float2 e = max(rm.box.xy-s.ws.xy, s.ws.xy-rm.box.zw); half inside = 1-smoothstep(.12, .45, max(e.x, e.y)); half at = inside/(d2+.30)*pow(saturate(1-pow(d/rm.lamp.w, 4)), 2); half3 lc = rm.light.rgb;
        c += KitOneLight(s, dif, f0, L/max(d, .01), lc, at*lerp(1, occ, .6), at); half3 bounce = lc*inside*.115/(1+.10*d2); c += bounce*(dif*(.75+.25*s.n.y*-1)+s.through*.3)*occ; half pool = 0;
    }
    #if defined(_ADDITIONAL_LIGHTS)
    uint count = GetAdditionalLightsCount(); for (uint i = 0u; i < count; i++) { Light a = GetAdditionalLight(i, s.ws, half4(1, 1, 1, 1)); half at = a.distanceAttenuation*a.shadowAttenuation*lerp(1, occ, .5); c += KitOneLight(s, dif, f0, a.direction, a.color, at, at); }
    #endif
    half e = 1.9*pow(1-nv, 3)*s.rim*_LabC.x*(1-_KitOffC.x)*open; c += e*(m.color*(.25+.75*sh)*saturate(dot(s.n, m.direction)*.6+.5)*.45+_KitHorizon.rgb*.35+_KitZenith.rgb*.25)*(.3+.7*sqrt(max(s.albedo, 1e-4)))*occ;
    c += s.emission; [branch] if (o.stress > .05) { half p = .72+.28*sin(_Time.y*(3+5*o.stress)+s.ws.x*1.3+s.ws.y); half k = smoothstep(.35, 1, o.stress); c = lerp(c, c*half3(1.25, .82, .62), k*.5); c += lerp(half3(1.0, .42, .05), half3(1.5, .10, .03), k)*k*p*(.10+.5*pow(1-nv, 2)); }
    return c;
}
half4 DbfOut(half3 c, float3 ws, half a) { half3 f = KitFog(c, ws); return half4(min(max(lerp(c, f, _LabC.y), 0), 90), a); }
void DbfClip(V i)
{
#if defined(DBF_PANEL)
    float room = DP(_Kind).z-1; if (room > -.5) { DbfRoom rm = DbfGetRoom(room); clip(DbfTear(i.lp.xy+DP(_Rest).xy, rm.box, rm.paint.w)); }
#endif
}
#endif
