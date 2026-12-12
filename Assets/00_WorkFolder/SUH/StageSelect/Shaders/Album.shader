Shader "PoseFight/Album"
{
    Properties
    {
        _Cover ("Front cover", 2D) = "white" {}
        _Exposure ("Stage brightness", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Cover);
            SAMPLER(sampler_Cover);
            CBUFFER_START(UnityPerMaterial)
                float _Exposure;
            CBUFFER_END
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
                half4 tint : COLOR;
            };

            Varyings Vert(float3 pos : POSITION, float3 normal : NORMAL, half4 color : COLOR, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.worldPos = TransformObjectToWorld(pos);
                o.position = TransformWorldToHClip(o.worldPos);
                o.normal = TransformObjectToWorldNormal(normal);
                o.uv = uv;
                o.tint = color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Vertex alpha marks the print (0), optical surface (0.5) or solid trim (1).
                half3 n = normalize(i.normal);
                half3 v = GetWorldSpaceNormalizeViewDir(i.worldPos);
                half3 r = reflect(-v, n);
                half strip = pow(saturate(1 - abs(r.x + 0.35 * r.y - 0.26)), 14);
                half rim = pow(1 - saturate(dot(n, v)), 3);
                half3 color = i.tint.rgb;
                if (i.tint.a < 0.25)
                    color = SAMPLE_TEXTURE2D(_Cover, sampler_Cover, i.uv).rgb * 1.1 + strip * 0.07;
                else if (i.tint.a < 0.75)
                    color *= 0.95 + 1.4 * strip;
                else
                    color *= 0.72 + 0.32 * saturate(dot(n, half3(-0.4, 0.6, -0.7))) + strip * 0.6;
                return half4((color + rim * half3(0.21, 0.19, 0.31)) * _Exposure, 1);
            }
            ENDHLSL
        }

        // The arena's outline pass samples both depth and camera normals.
        Pass
        {
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 Vert(float3 pos : POSITION, float3 normal : NORMAL, out half3 n : TEXCOORD0) : SV_POSITION
            {
                n = TransformObjectToWorldNormal(normal);
                return TransformObjectToHClip(pos);
            }

            half4 Frag(half3 n : TEXCOORD0) : SV_Target
            {
                return half4(normalize(n), 0);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Unlit/DepthOnly"
    }
}
