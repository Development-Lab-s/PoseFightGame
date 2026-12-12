Shader "PoseFight/Stage Select/Floor Shadow"
{
    Properties { _Focus ("Selected", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Focus;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 local : TEXCOORD0;
            };

            Varyings Vert(float3 pos : POSITION)
            {
                Varyings o;
                o.local = pos.xy * 2;
                o.position = TransformObjectToHClip(pos);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float r = length(i.local);
                clip(1 - r);
                float edge = max(0.003, fwidth(r));
                float shadow = 1 - smoothstep(0.54, 1, r);
                float ring = 1 - smoothstep(0.006, 0.006 + edge, abs(r - 0.697));
                float glow = exp2(-38 * abs(r - 0.697));
                half3 light = half3(1, 0.68, 0.27) * (ring * 1.7 + glow * 0.55) * _Focus;
                return half4(half3(0.002, 0.002, 0.008) + light, shadow);
            }
            ENDHLSL
        }
    }
}
