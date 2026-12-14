Shader "PoseFight/Light Beam"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 0.95, 0.85, 1)
        _Intensity ("Intensity", Range(0, 5)) = 0.5
        _EdgePower ("Edge Softness (power)", Range(0.1, 8)) = 2
        _StartFade ("Source Fade", Range(0.001, 1)) = 0.06
        _EndFade ("End Fade", Range(0.001, 1)) = 0.45
        _DepthFade ("Surface Fade Distance", Float) = 2
        _CameraFade ("Camera Fade Distance", Float) = 4
        _NoiseScale ("Dust Noise Scale", Float) = 0.3
        _NoiseSpeed ("Dust Noise Speed (xyz)", Vector) = (0.08, -0.2, 0.05, 0)
        _NoiseStrength ("Dust Noise Strength", Range(0, 1)) = 0.5
        _Bands ("Toon Bands (0 = smooth)", Range(0, 8)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Beam"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex BeamVert
            #pragma fragment BeamFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "ArenaFXNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _EdgePower;
                half _StartFade;
                half _EndFade;
                float _DepthFade;
                float _CameraFade;
                float _NoiseScale;
                float4 _NoiseSpeed;
                half _NoiseStrength;
                half _Bands;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float4 screenPos  : TEXCOORD3;
                float  eyeDepth   : TEXCOORD4;
                half   fogFactor  : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings BeamVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.screenPos = ComputeScreenPos(pos.positionCS);
                output.eyeDepth = -pos.positionVS.z;
                output.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return output;
            }

            half4 BeamFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 viewDir = normalize(GetCameraPositionWS() - input.positionWS);
                float3 normalWS = normalize(input.normalWS);

                half edge = pow(saturate(abs(dot(normalWS, viewDir))), _EdgePower);

                half along = input.uv.y;
                half lengthFade = smoothstep(0.0, _StartFade, along) * (1.0 - smoothstep(1.0 - _EndFade, 1.0, along));

                float3 np = input.positionWS * _NoiseScale + _Time.y * _NoiseSpeed.xyz;
                half n = ArenaValueNoise3D(np) * 0.65 + ArenaValueNoise3D(np * 2.7 + 13.1) * 0.35;
                half dust = lerp(1.0, saturate(n * 1.6 - 0.15), _NoiseStrength);

                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                half soft = saturate((sceneDepth - input.eyeDepth) / max(_DepthFade, 1e-3));
                half camFade = saturate((input.eyeDepth - _ProjectionParams.y) / max(_CameraFade, 1e-3));

                half a = edge * lengthFade * dust * soft * camFade;
                if (_Bands > 0.5)
                    a = floor(a * _Bands + 0.5) / _Bands;

                half3 color = _Color.rgb * (a * _Intensity);
                color = MixFogColor(color, half3(0, 0, 0), InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor));
                return half4(color, 1);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
