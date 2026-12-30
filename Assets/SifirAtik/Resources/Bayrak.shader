// Türk bayrağı: ay ve yıldız dokusuz, formülle çizilir; kumaş rüzgârın gücüne göre tepe noktalarında dalgalanır.
Shader "SifirAtik/Bayrak"
{
    Properties { _Guc("Rüzgâr", Range(0, 1)) = .4 _Faz("Faz", Float) = 0 _Boy("Boy", Float) = 1.42 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float _Guc, _Faz, _Boy;
        CBUFFER_END
        float3 Kumas(float2 uv)
        {
            float x = uv.x, y = uv.y, tut = x * (.35 + .65 * x), w = _Guc; float3 p;
            float z = (sin(x * 7.5 - _Faz + y * 1.3) * .115 + sin(x * 13 - _Faz * 1.7 + y * 3.1) * .035) * tut * lerp(.55, 1.25, w);
            float sark = tut * (1 - w) * (1 - w); p.x = x * _Boy * 1.5 * lerp(.72, .97, saturate(w * 1.6)); p.y = y * _Boy - sark * _Boy * .75 + sin(x * 6 - _Faz * .9) * .02 * tut; p.z = z * _Boy; return p;
        }
        float3 Normal(float2 uv) { float e = .012; float3 dx = Kumas(uv + float2(e, 0)) - Kumas(uv - float2(e, 0)), dy = Kumas(uv + float2(0, e)) - Kumas(uv - float2(0, e)); return normalize(cross(dy, dx)); }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(Kumas(i.uv)); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(Normal(i.uv)); o.uv = i.uv; return o; }
            float Yildiz(float2 p, float r)
            {   // Beş köşeli yıldız uzaklığı, bir ucu hilale bakar
                p = float2(p.y, -p.x); const float2 k1 = float2(.809016994, -.587785252), k2 = float2(-.809016994, -.587785252);
                p.x = abs(p.x); p -= 2 * max(dot(k1, p), 0) * k1; p -= 2 * max(dot(k2, p), 0) * k2; p.x = abs(p.x); p.y -= r;
                float2 ba = .381966 * float2(-k1.y, k1.x) - float2(0, 1); float h = clamp(dot(p, ba) / dot(ba, ba), 0, r); return length(p - ba * h) * sign(p.y * ba.x - p.x * ba.y);
            }
            half4 frag(V i, bool on : SV_IsFrontFace) : SV_Target
            {
                float2 p = float2(i.uv.x * 1.5, i.uv.y); float a = max(length(p - float2(.5, .5)) - .25, .2 - length(p - float2(.5625, .5))), s = Yildiz(p - float2(.8208, .5), .125), d = min(a, s), aa = max(fwidth(d), 1e-4);
                float3 c = lerp(float3(.766, .003, .0086), float3(.93, .93, .93), 1 - smoothstep(-aa, aa, d));
                float3 n = normalize(i.n) * (on ? 1 : -1); Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); float nl = dot(n, l.direction);
                float3 isik = l.color * l.shadowAttenuation * (saturate(nl) + saturate(-nl) * .35) + SampleSH(n); return half4(c * isik, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(float4 p : POSITION, float2 uv : TEXCOORD0) : SV_POSITION { float3 w = TransformObjectToWorld(Kumas(uv)); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(Normal(uv)), _LightDirection))); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 p : POSITION, float2 uv : TEXCOORD0) : SV_POSITION { return TransformObjectToHClip(Kumas(uv)); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(float4 p : POSITION, float2 uv : TEXCOORD0) { V o; o.p = TransformObjectToHClip(Kumas(uv)); o.n = TransformObjectToWorldNormal(Normal(uv)); return o; }
            half4 frag(V i, bool on : SV_IsFrontFace) : SV_Target { return half4(normalize(i.n) * (on ? 1 : -1), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
