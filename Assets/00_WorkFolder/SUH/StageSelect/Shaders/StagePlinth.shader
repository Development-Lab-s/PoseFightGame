Shader "PoseFight/Stage Select/Pedestal"
{
    Properties
    {
        _Accent ("Metal", Color) = (0.76, 0.83, 0.96, 1)
        _Focus ("Selected", Range(0,1)) = 0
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
            CBUFFER_START(UnityPerMaterial)
                float4 _Accent;
                float _Focus;
            CBUFFER_END

            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float height : TEXCOORD2;
            };

            Varyings Vert(float3 pos : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.clipPos = TransformObjectToHClip(pos);
                o.normal = TransformObjectToWorldNormal(normal);
                o.world = TransformObjectToWorld(pos);
                // Both metal stands share the same local bounds.
                o.height = saturate((pos.y + 10.92) / 13.94);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 normal = normalize(i.normal);
                half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                half rim = pow(1 - saturate(dot(normal, view)), 3);
                half spec = pow(saturate(dot(normal, normalize(half3(-0.45, 0.12, -0.9)))), 12);
                half h = i.height;
                half profile = smoothstep(0.12, 1, h);
                half lip = smoothstep(0.92, 0.975, h);
                half band = smoothstep(0.78, 0.82, h) * (1 - smoothstep(0.84, 0.87, h));
                half strength = lerp(0.13, 1, _Focus);
                half3 base = half3(0.002, 0.002, 0.007);
                half3 metal = _Accent.rgb * (profile * profile * (0.16 + spec * 0.32 + rim * 0.47)
                             + band * 0.115 + lip * (0.64 + 0.9 * rim));
                return half4(base + metal * strength, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Unlit/DepthOnly"
        UsePass "Universal Render Pipeline/Unlit/DepthNormalsOnly"
    }
}
