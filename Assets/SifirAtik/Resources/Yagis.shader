Shader "SifirAtik/Yagis"
{   // Yağmur, kar, sıçrama halkası ve savrulan yaprak: hareketin tamamı ekran kartında yapılır.
    Properties { _Tur ("0 yağmur 1 kar 2 halka 3 yaprak", Float) = 0  _Miktar ("Miktar", Range(0,1)) = 0  _Boy ("Yükseklik", Float) = 34 }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Hava.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Tur, _Miktar, _Boy;
            CBUFFER_END
            struct A { float4 v : POSITION; float4 k : TEXCOORD0; float2 r : TEXCOORD1; }; // v.y evre, k.xy köşe
            struct V { float4 p : SV_POSITION; float2 k : TEXCOORD0; float4 c : COLOR; float e : TEXCOORD1; };
            V vert(A i)
            {
                V o; float t = _SaHava.z, r1 = i.r.x, r2 = i.r.y; float3 b = float3(i.v.x, 0, i.v.z), p = b, rz = _SaRuzgar.xyz; float2 k = i.k.xy; float al = 1; float3 renk = _SaIsik.rgb; o.e = 0;
                if (_Tur < .5)
                {
                    float y = _Boy * (1 - frac(i.v.y + t * (1.05 + r2 * .25))); float3 yon = normalize(float3(rz.x * .055, -1, rz.z * .055)); p = b - yon * y / max(-yon.y, .3);
                    float3 bak = normalize(_WorldSpaceCameraPos - p), yan = normalize(cross(yon, bak)); float uz = distance(_WorldSpaceCameraPos, p);
                    p += yan * k.x * (.012 + uz * .00028) + yon * k.y * (.55 + r2 * .35); al = .34; renk *= float3(.86, .95, 1.05);
                }
                else if (_Tur < 1.5)
                {
                    float f = frac(i.v.y + t * (.075 + r2 * .045)), y = _Boy * (1 - f); p = b + float3(-rz.x, 0, -rz.z) * y * .09; p.y = y;
                    p.xz += float2(sin(t * .8 + r1 * 40), cos(t * .7 + r2 * 40)) * .7; float s = .055 + .06 * r2; p += (UNITY_MATRIX_V[0].xyz * k.x + UNITY_MATRIX_V[1].xyz * k.y) * s; al = .92; renk *= 1.15;
                }
                else if (_Tur < 2.5)
                {
                    float f = frac(i.v.y + t * (1.1 + r2 * .5)); p.y = .085; p.xz += k * (.06 + f * .3); al = (1 - f) * .42; o.e = 1; renk *= 1.1;
                }
                else
                {
                    float hiz = .10 + length(rz) * .016, f = frac(i.v.y + t * hiz * (.7 + r2 * .6)); float3 dy = normalize(rz + float3(1e-3, 0, 0));
                    p += dy * (f - .5) * (9 + length(rz) * 1.6); p.y = .25 + (sin(f * 3.1416) * (1 + r1 * 5) + sin(t * 1.7 + r2 * 30) * .35 + .35) * saturate(length(rz) * .12 + .25);
                    p.xz += float2(sin(t * 2.1 + r1 * 60), cos(t * 1.8 + r2 * 60)) * .6; float a1 = t * (2 + r1 * 4) + r2 * 6, a2 = t * (1.5 + r2 * 3) + r1 * 6;
                    float3 u = float3(cos(a1), sin(a1) * sin(a2), sin(a1) * cos(a2)), w = normalize(cross(u, float3(sin(a2), cos(a2), .3))); p += (u * k.x * .13 + w * k.y * .2);
                    float3 y1 = lerp(float3(.80, .45, .12), float3(.62, .22, .10), r2); renk = _SaIsik.rgb * lerp(y1, float3(.93, .92, .88), step(.8, r1)); al = smoothstep(0, .1, f) * smoothstep(1, .88, f); o.e = 2;
                }
                float var_ = step(frac(r1 * 7.31 + r2 * 3.17), _Miktar); o.k = k; o.c = float4(renk, al); o.p = TransformWorldToHClip(p) * var_; if (var_ < .5) o.p = float4(2, 2, 2, 1); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float a = i.c.a, r = length(i.k);
                if (i.e > 1.5) a *= step(abs(i.k.x) + abs(i.k.y) * .75, 1); else if (i.e > .5) a *= smoothstep(.62, .8, r) * smoothstep(1, .86, r);
                else if (_Tur > .5) a *= smoothstep(1, .45, r); else a *= (1 - abs(i.k.x)) * smoothstep(1, .3, abs(i.k.y));
                return half4(i.c.rgb, a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
