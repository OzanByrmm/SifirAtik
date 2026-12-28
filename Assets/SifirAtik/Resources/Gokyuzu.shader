Shader "SifirAtik/Gokyuzu"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Hava.hlsl"
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 v : POSITION) { V o; o.p = TransformObjectToHClip(v.xyz); o.d = v.xyz; return o; }

            float Tepeler(float a, float k, float s) { return (SaNoise(float2(cos(a), sin(a)) * k + s) * .7 + SaNoise(float2(cos(a), sin(a)) * k * 3.1 + s) * .3); }

            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d), s = normalize(_SaGunes.xyz); float up = d.y; float3 ufuk = SaUfukRenk(d);
                if (up <= 0) return half4(ufuk, 1);
                float3 c = lerp(ufuk, _SaTepe.rgb, pow(saturate(up * 1.7), .6));
                float cover = _SaHava.x, t = _SaHava.z;

                // yıldızlar ve ay
                float2 sp = d.xz / (up + .35) * 42, si = floor(sp); float h = SaHash(si); float2 so = float2(SaHash(si + 3.7), SaHash(si + 9.1)) * .7 + .15;
                float star = step(.9, h) * smoothstep(.09 * h, 0, length(frac(sp) - so)) * (.65 + .35 * sin(t * 2 + h * 900));
                float ay = dot(d, normalize(_SaAy.xyz)); float disk = smoothstep(.99925, .9994, ay);
                float leke = SaNoise(d.xy * 60) * .18; float3 gece = star * .9 + disk * (float3(.95, .96, 1) - leke) * 1.5 + pow(saturate(ay), 260) * .22 * float3(.6, .7, 1);

                // güneş
                float gu = dot(d, s), gun = smoothstep(.99915, .9994, gu) * smoothstep(-.03, .0, s.y);
                float hale = pow(saturate(gu), 420) * .55 + pow(saturate(gu), 24) * .22;

                // iki katlı bulut
                float2 cp = d.xz / (up + .16), w = _SaRuzgar.xz * t;
                float n = SaFbm(cp * 1.15 + w * .012), n2 = SaFbm(cp * 2.6 + w * .02 + 31);
                float yog = n * .72 + n2 * .28, bas = lerp(.68, .16, cover); float bulut = smoothstep(bas, bas + lerp(.2, .3, cover), yog) * smoothstep(.01, lerp(.16, .05, cover), up);
                float kalin = smoothstep(bas + .08, bas + .5, yog); float3 br = lerp(_SaBulutAcik.rgb, _SaBulutKoyu.rgb, saturate(kalin * .8 + (1 - n2) * .3));
                br += _SaGunesRenk.rgb * pow(saturate(gu), 6) * (1 - kalin) * .35 * (1 - cover * .8) + _SaHava.w * (.6 + kalin);
                float acik = 1 - bulut * .96;
                c += gece * _SaHava.y * acik * smoothstep(.02, .12, up);
                c += _SaGunesRenk.rgb * (gun * 6 + hale) * acik * (1 - cover * .75);
                c = lerp(c, br, bulut * lerp(.82, .97, cover));

                // ufukta puslu tepeler
                float a = atan2(d.z, d.x), t1 = .035 + .075 * Tepeler(a, 2.1, 4), t2 = .012 + .055 * Tepeler(a, 3.4, 19);
                float3 koyu = lerp(_SaTepe.rgb, _SaBulutKoyu.rgb, .5) * .8;
                c = lerp(c, lerp(ufuk, koyu, .30 * smoothstep(0, .06, up)), smoothstep(t1, t1 - .004, up));
                c = lerp(c, lerp(ufuk, koyu, .48 * smoothstep(0, .05, up)), smoothstep(t2, t2 - .003, up));
                c = lerp(c, ufuk, smoothstep(.16, 0, up) * saturate(.15 + _SaSis.z)); // alçak pus
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
