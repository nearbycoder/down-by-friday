// Every solid thing in the game. Keywords: none = a model, DBF_BLOCK = a piece of building, DBF_PANEL = a room lining that tears, DBF_GLASS = a pane.
Shader "DBF/World"
{
    Properties
    {
        _Size("Half size, layer", Vector) = (.5,.5,.5,3) _Rest("Rest xy, damage, stress", Vector) = (0,0,0,0) _Tint("Tint rgb, seed", Vector) = (1,1,1,0) _Torn("Torn sides", Vector) = (0,0,0,0)
        _Skin4("Side layers", Vector) = (3,3,3,3) _Kind("Kind, bevel, room+1, dust", Vector) = (0,.03,0,0) _Glow("Glow rgb, hot", Vector) = (0,0,0,0)
        [HideInInspector] _Src("Src", Float) = 1 [HideInInspector] _Dst("Dst", Float) = 0 [HideInInspector] _ZW("ZWrite", Float) = 1 [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #pragma target 3.5
        #pragma multi_compile_instancing
        #pragma instancing_options assumeuniformscaling
        #pragma multi_compile_local _ DBF_BLOCK DBF_PANEL DBF_GLASS
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull] Blend [_Src] [_Dst] ZWrite [_ZW]
            HLSLPROGRAM
            #pragma vertex DbfVert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "../DBFWorld.hlsl"
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); Surf s = DbfBuild(i, front);
            #if defined(DBF_GLASS)
                // a timber frame round every pane, putty, and sky in the glass
                float4 sz = DP(_Size); float4 torn = DP(_Torn); float2 l = i.lp.xy, e = sz.xy-abs(l); half whole = 1-saturate(dot(torn, 1)); half face = step(.5, abs(i.ln.z)); float fr = min(e.x, e.y), bar = min(abs(l.x), abs(l.y)); if (sz.x < .35) bar = abs(l.y); if (sz.y < .35) bar = min(bar, abs(l.x));
                half frame = max(1-smoothstep(.052, .056, fr), 1-smoothstep(.014, .017, bar))*whole*face; half putty = max(1-smoothstep(0, .02, abs(fr-.06)), 1-smoothstep(0, .02, abs(bar-.022)))*whole*face;
                half nv = saturate(dot(s.k.n, s.k.v)); half fres = .05+.95*pow(1-nv, 5); half3 tint = DP(_Tint).rgb; half3 lit; half a;
                KitSurf g = s.k; g.albedo = tint; g.metal = 0; g.rough = .62; g.through = 0; g.emission = 0; s.k = g; half3 wood = DbfShade(s);
                float3 r = reflect(-s.k.v, normalize(s.k.gn+half3((KitN(i.ws.xy*.35).ba-.5)*.18, 0))); half3 sky = KitEnvLight(r, .02)*1.25; Light m = GetMainLight(); half3 sun = KitSpec(s.k.gn, s.k.v, m.direction, .12, .05)*m.color; half streak = smoothstep(.50, .62, KitN(float2((l.x+l.y*.6)*.23+DP(_Tint).w*3, .3)).r);
                half dirt = KitN((l+DP(_Rest).xy)*.45).r*.5+.5*saturate(1-e.y*3); half3 glow = DP(_Glow).rgb; a = saturate(.24+.20*dirt+fres+.10*streak)*lerp(1, 1.5, 1-whole); lit = sky*(fres+.10+.13*streak)*1.6+sun+half3(.35, .55, .50)*.10*KitAmbient(s.k.gn)+glow*(.55+.45*dirt); a = saturate(a+dot(glow, .3));
                if (whole < .5) { half edge = 1-smoothstep(0, .05, fr); lit += half3(.35, .75, .62)*edge*.35; a = max(a, edge*.8); }
                half ck = s.alpha; lit = lerp(lit, wood*(1-.5*putty), max(frame, putty*.6)); a = max(a, frame); if (DP(_Rest).z > .03) { half2 c = DbfCracks(i.lp.xy*1.6+DP(_Rest).xy, DP(_Rest).z, 0, 1); lit += c.x*KitAmbient(half3(0, 0, -1))*.9; a = max(a, c.x*.8); }
                half4 o = DbfOut(lit, i.ws, a); return half4(o.rgb*a, a);
            #else
                return DbfOut(DbfShade(s), i.ws, 1);
            #endif
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "../DBFWorld.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            V vert(A v) { V o = DbfVert(v); o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.ws, o.n, _LightDirection))); return o; }
            half4 frag(V i) : SV_Target { UNITY_SETUP_INSTANCE_ID(i); DbfClip(i); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex DbfVert
            #pragma fragment frag
            #include "../DBFWorld.hlsl"
            half4 frag(V i) : SV_Target { UNITY_SETUP_INSTANCE_ID(i); DbfClip(i); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex DbfVert
            #pragma fragment frag
            #include "../DBFWorld.hlsl"
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target { UNITY_SETUP_INSTANCE_ID(i); DbfClip(i); return half4(normalize(i.n)*(front ? 1 : -1), 0); }
            ENDHLSL
        }
    }
}
