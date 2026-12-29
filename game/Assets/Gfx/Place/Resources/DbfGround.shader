// The ground in one piece: building plot, kerb, road, far side. Four reliefs, damp that darkens, puddles that mirror the real scene, rings from rain, frost, tyre marks.
Shader "DBF/Ground"
{
    Properties
    {
        [NoScaleOffset] _Relief("Relief", 2D) = "gray" {}
        _KindA("Plot, road, back, walk", Vector) = (3,0,2,0)      // 0 asphalt 1 setts 2 grass 3 earth 4 slabs 5 sand
        _ColPlot("Plot", Color) = (.33,.27,.21,1) _ColRoad("Road", Color) = (.16,.16,.17,1) _ColBack("Back", Color) = (.2,.28,.1,1) _ColWalk("Walk", Color) = (.4,.39,.37,1)
        _Zones("plot x0, plot x1, plot front z, plot back z", Vector) = (-4,16,-3.4,6)
        _Zones2("road near z, line z, line kind, walk back z", Vector) = (-14,-8.7,1,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "../Shaders/Air.hlsl"
        TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
        CBUFFER_START(UnityPerMaterial)
        float4 _KindA, _ColPlot, _ColRoad, _ColBack, _ColWalk, _Zones, _Zones2;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define _MAIN_LIGHT_SHADOWS_CASCADE
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 sp : TEXCOORD2; };
            V vert(A a) { V o; o.ws = TransformObjectToWorld(a.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(a.n); o.sp = ComputeScreenPos(o.cs); return o; }
            float4 Sel(float k) { return k < .5 ? float4(1, 0, 0, 0) : k < 1.5 ? float4(0, 1, 0, 0) : k < 2.5 ? float4(0, 0, 1, 0) : float4(0, 0, 0, 1); }
            float Tile(float k) { return k < .5 ? .55 : k < 1.5 ? .42 : k < 2.5 ? .28 : k < 3.5 ? .33 : .2; }
            float Slab(float2 p, out float id) { p.x += floor(p.y/.62)*.31; float2 q = p/float2(.92, .62), f = abs(frac(q)-.5)*2; id = Hash2(floor(q)); return smoothstep(1, .965, max(f.x, 1-(1-f.y)*.67)); }
            // height 0..1 and a tint
            float2 Relief(float2 p, float k)
            {
                if (k > 3.5 && k < 4.5) { float id; float s = Slab(p, id); float g = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, p*.8).a; return float2(s*(.75+.25*id)+g*.15, .82+.3*id-.35*(1-s)); }
                if (k > 4.5) { float2 r = N2(p*float2(.21, .5)).rg; float w = N2(p*.03).r; float rip = .5+.5*sin((p.y*5.5+r.x*6+w*9)); return float2(rip*.35+r.y*.3+SAMPLE_TEXTURE2D(_Relief, sampler_Relief, p*.5).a*.3, .92+.16*r.x); }
                float4 t = SAMPLE_TEXTURE2D(_Relief, sampler_Relief, p*Tile(k)); float h = dot(t, Sel(k)); return float2(h, k < .5 ? .75+.5*h : k < 1.5 ? .55+.65*h : k < 2.5 ? .5+.85*h : .7+.55*h);
            }
            float3 Rings(float2 p, float rain)
            {
                float2 s = 0; [unroll] for (int l = 0; l < 2; l++) { float2 q = p*(1.7+l*1.1)+l*7.3, f = floor(q); float t = _DbfT*(1.15+l*.2)+Hash2(f+l*13)*9; float age = frac(t); float2 o = float2(Hash2(f+floor(t)*3.1), Hash2(f.yx+floor(t)*5.7))*.5+.25-frac(q); float r = length(o); s += o/max(r, .01)*sin((r-age*.42)*62)*smoothstep(.07, 0, abs(r-age*.42))*(1-age)*(1-age); } return float3(s*rain, 0);
            }
            half4 frag(V i, half face : VFACE) : SV_Target
            {
                float3 ws = i.ws, gn = normalize(i.n), v = normalize(_WorldSpaceCameraPos-ws); float2 px = i.cs.xy; float2 p = gn.y > .5 ? ws.xz : abs(gn.x) > .5 ? ws.zy : ws.xy; float4 big = N2(ws.xz*.017), mid = N2(ws.xz*.11+.3);
                float edge = (mid.r-.5)*.7; float plot = step(_Zones.x+edge, ws.x)*step(ws.x, _Zones.y+edge)*step(_Zones.z, ws.z)*step(ws.z, _Zones.w+edge), road = step(ws.z, _Zones.z-.01)*step(_Zones2.x, ws.z), walk = step(ws.z, _Zones2.x)+(1-plot)*step(_Zones.z, ws.z)*step(ws.z, _Zones2.w);
                float kind = plot > .5 ? _KindA.x : road > .5 ? _KindA.y : walk > .5 ? _KindA.w : _KindA.z; float3 col = (plot > .5 ? _ColPlot : road > .5 ? _ColRoad : walk > .5 ? _ColWalk : _ColBack).rgb; float2 q = p; if (gn.y < .5) { kind = 4; col = _ColWalk.rgb*1.05; q = float2(p.x, .3); }
                float2 r = Relief(q, kind); float e = .025; float hx = Relief(q+float2(e, 0), kind).x, hy = Relief(q+float2(0, e), kind).x; float farK = saturate(1-fwidth(q.y)*3.5); float bump = (kind < .5 ? .35 : kind < 1.5 ? 1.1 : kind < 2.5 ? 1.2 : kind < 3.5 ? .9 : .6)*_LabA.y*(.25+.75*farK); float3 n = gn; n.xz += float2(r.x-hx, r.x-hy)*bump*step(.5, gn.y); 
                float3 alb = col*lerp(1, r.y*(.78+.44*big.r)*(.86+.28*mid.r), _LabA.x);
                // life: patches, cracks, oil, tyre tracks, dust carried out of the plot
                if (road > .5 && gn.y > .5) { float patch = step(.62, Hash2(floor((ws.xz+float2(3, 1))/float2(5.7, 2.3))))*(kind < .5); alb *= 1-.22*patch*_LabA.x; float cw = N2(ws.xz*.047+.17).r+(N2(ws.xz*.41).r-.5)*.10; float crack = smoothstep(.010, .002, abs(cw-.5))*smoothstep(.48, .62, mid.b+.06)*(kind < .5)*.8; alb *= 1-.55*crack; r.x -= crack*.5; float tr = exp(-pow((ws.z+6.1+edge*.5)*2.2, 2))+exp(-pow((ws.z+9.9+edge*.4)*2.2, 2)); alb = lerp(alb, alb*.72, tr*.5*mid.g); float dusty = smoothstep(_Zones.z-3.2, _Zones.z, ws.z)*smoothstep(.35, .75, mid.r+big.g*.35); alb = lerp(alb, _ColPlot.rgb*.95, dusty*.55*(1-_DbfWet.x*.5));
                    if (_Zones2.z > .5) { float ln = smoothstep(.075, .06, abs(ws.z-(_Zones.z-.45)))+smoothstep(.075, .06, abs(ws.z-(_Zones.z-.72))); float dash = smoothstep(.07, .055, abs(ws.z-_Zones2.y))*step(frac(ws.x/6), .5); float wear = smoothstep(.25, .6, mid.g+r.x*.35); alb = lerp(alb, float3(.72, .52, .10), saturate(ln)*wear*.8*step(1.5, _Zones2.z)); alb = lerp(alb, float3(.7, .69, .65), dash*wear*.75); } }
                if (plot > .5) { float d = smoothstep(.4, .7, big.g*.5+mid.r*.6); alb = lerp(alb, alb*float3(.72, .66, .62), d); }
                if (kind > 1.5 && kind < 2.5) alb = lerp(alb, alb*float3(1.35, 1.12, .7), smoothstep(.45, .8, mid.r));
                // damp, then standing water where the ground is low
                float low = N2(ws.xz*float2(.071, .127)+.41).r*.72+mid.r*.20+(.5-r.x)*.12+.05; float lvl = lerp(.14, .52, _DbfWet.y)-.05*plot; float pud = smoothstep(lvl+.03, lvl-.075, low)*step(.5, gn.y)*step(.002, _DbfWet.y)*(kind > 1.5 && kind < 2.5 ? .0 : 1); pud *= lerp(1, .22, smoothstep(70, 230, length(_WorldSpaceCameraPos-ws))); float burstW = _DbfCau.z > 0 && _DbfCau.y < 12 ? smoothstep(1, .92, length(float2((ws.x-_DbfCau.x)/max(_DbfCau.y*.8, .1), (ws.z+2.2)/max(_DbfCau.y*.42, .1)))+(mid.r-.5)*.5) : 0; pud = saturate(max(pud, burstW)); float damp = saturate(max(_DbfWet.x, smoothstep(lvl+.1, lvl, low)*step(.002, _DbfWet.y))); float rough = lerp(lerp(.82, .95, mid.r)-.12*r.y, .32+.25*(1-r.x), damp*.8);
                alb *= lerp(1, .70, damp*(kind == 3 ? .9 : .8)); float3 wn = float3(0, 1, 0);
                if (pud > .01) { float2 u = ws.xz; wn.xz += (N2(u*.35+_DbfT*float2(.03, .02)).ba-.5)*.035+(N2(u*1.1-_DbfT*float2(.05, .04)).ba-.5)*.02*(1+burstW*4); if (_DbfWet.z > .01) wn += Rings(u, _DbfWet.z).xzy*.16; wn = normalize(wn); n = lerp(n, wn, pud); rough = lerp(rough, .03, pud); alb = lerp(alb, alb*.62, pud); }
                float frost = _DbfWet.w*smoothstep(.35, .75, mid.g*.6+r.x*.55)*(1-pud); alb = lerp(alb, float3(.60, .65, .72), frost*.42); rough = lerp(rough, .6, frost);
                n = normalize(n); rough = lerp(.75, rough, _LabA.z); float ao = lerp(1, saturate(.45+.75*r.x), (1-pud)*_LabA.w*.8); if (gn.y > .5) ao *= 1-.35*smoothstep(.5, 0, abs(ws.z-(_Zones.z-.05)));
                Light m = GetMainLight(); float sh = DbfSoft(ws+gn*.02, px)*DbfCloudShade(ws); float nl = saturate(dot(n, m.direction)); float3 c = alb*(m.color*sh*nl*(1-pud*.8)+DbfAmbient(n)*ao+DbfLampLight(ws, n, .25)*(1-pud*.6));
                // what it mirrors: the true scene in water, a smear of it in a damp road
                float nv = saturate(dot(n, v)), fr = .02+.98*pow(1-nv, 5); fr = lerp(fr, fr*.55, saturate(rough*1.2)); float2 suv = i.sp.xy/i.sp.w; float3 rf = reflect(-v, n); rf.y = abs(rf.y); float3 sky = DbfSky(normalize(rf)); float mir = _DbfMirP.y*_LabB.z*step(.5, gn.y)*step(abs(ws.y-_DbfMirP.x), .3);
                float2 bend = (n.xz-gn.xz)*float2(.10, .30)*(pud > .01 ? 1 : .45); float3 env = lerp(sky, DbfMirror(suv, bend, rough*6.5), mir); float gloss = max(pud, damp*.8*(1-rough)); c = lerp(c, env, min(saturate(fr*gloss*1.25), .58)*(gn.y > .5));
                float3 h = normalize(v+m.direction); float a = max(rough*rough, .004), nh = saturate(dot(n, h)), d = (nh*a*a-nh)*nh+1; c += m.color*sh*min(a*a/(d*d+1e-6)*.25, 30)*lerp(.03, .06, damp)*nl*(1-frost*.3); c += frost*m.color*sh*step(.985, Hash2(floor(ws.xz*70)))*pow(saturate(frac(Hash2(floor(ws.xz*70)+3)*7+dot(v, 9))), 9)*1.5;
                return half4(min(c, 60), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p : POSITION; float3 n : NORMAL; }; struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A a) { V o; o.cs = TransformObjectToHClip(a.p.xyz); o.n = TransformObjectToWorldNormal(a.n); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
