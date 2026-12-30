Shader "SifirAtik/Katman"
{
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1, -1
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.c = half4(pow(max(i.c.rgb, 0), 2.2), i.c.a); return o; }
            half4 frag(V i) : SV_Target { return i.c; }
            ENDHLSL
        }
    }
    Fallback Off
}
