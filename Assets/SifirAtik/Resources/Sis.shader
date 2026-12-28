Shader "SifirAtik/Sis"
{   // Opak sahnenin üstüne tek dörtgen: derinlikten dünya konumunu bulur, harita kenarını ufuk rengine eritir, bulut gölgesi düşürür.
    SubShader
    {
        Tags { "Queue"="Transparent-60" "RenderType"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Hava.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct V { float4 p : SV_POSITION; };
            V vert(float4 v : POSITION) { V o; o.p = float4(v.xy * 2, UNITY_NEAR_CLIP_VALUE, 1); return o; }
            half4 frag(V i) : SV_Target
            {
                float2 uv = i.p.xy / _ScaledScreenParams.xy;
                #if UNITY_REVERSED_Z
                    float z = LoadSceneDepth(uint2(i.p.xy)); if (z <= 0) return 0;
                #else
                    float z = lerp(UNITY_NEAR_CLIP_VALUE, 1, LoadSceneDepth(uint2(i.p.xy))); if (z >= 1) return 0;
                #endif
                float3 w = ComputeWorldSpacePosition(uv, z, UNITY_MATRIX_I_VP), v = w - _WorldSpaceCameraPos; float dist = length(v);
                float dalga = (SaFbm(w.xz * .018 + _SaRuzgar.xz * _SaHava.z * .006) - .48) * 46, yuk = saturate(w.y / 24);
                float r = length(w.xz * float2(1, 1.04) - float2(0, 4)) + dalga;
                float kenar = smoothstep(_SaSis.x, _SaSis.y, r); kenar = 1 - pow(1 - kenar, 1.6); kenar *= 1 - yuk * .22 * (1 - kenar);
                kenar = max(kenar, smoothstep(188, 206, length(w.xz)));
                float genel = _SaSis.z * (1 - exp(-max(dist - max(_WorldSpaceCameraPos.y, 0) * .8, 0) * .013)) * (.62 + .38 * saturate(1 - w.y / 16)) * saturate(.85 + dalga * .012);
                float f = 1 - (1 - kenar) * (1 - saturate(genel));
                float2 gp = w.xz - _SaGunes.xz / max(_SaGunes.y, .25) * w.y; float g = smoothstep(.46, .66, SaFbm(gp * .017 + _SaRuzgar.xz * _SaHava.z * .016)) * _SaSis.w;
                float a = 1 - (1 - f) * (1 - g);
                return half4(SaUfukRenk(v / max(dist, .01)) * f, a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
