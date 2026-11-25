// PoseFight Fog Particle (URP 17 / Unity 6)
// Texture-free particle shader: procedural wispy puff (fog / haze) or round glow dot (dust).
// Output is premultiplied: fog uses Blend One OneMinusSrcAlpha, dust uses Blend One One (_Additive = 1).
// Optional per-particle seed: add the StableRandom.x custom vertex stream (lands in TEXCOORD0.z).
Shader "PoseFight/Fog Particle"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.6, 0.65, 0.75, 0.3)
        _Softness ("Radial Softness (power)", Range(0.2, 6)) = 1.5
        _NoiseScale ("Noise Scale", Float) = 2.2
        _NoiseSpeed ("Noise Drift", Float) = 0.04
        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.7
        _DepthFade ("Surface Fade Distance", Float) = 1.5
        _CameraFade ("Camera Fade Distance", Float) = 3
        [Toggle] _Additive ("Additive (dust)", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 10
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Name "FogParticle"
            Tags { "LightMode" = "UniversalForward" }

            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FogVert
            #pragma fragment FogFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "ArenaFXNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Softness;
                float _NoiseScale;
                float _NoiseSpeed;
                half _NoiseStrength;
                float _DepthFade;
                float _CameraFade;
                half _Additive;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4  color      : COLOR;
                float3 uv         : TEXCOORD0; // xy = quad uv, z = optional stable random
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float3 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float4 screenPos  : TEXCOORD2;
                float  eyeDepth   : TEXCOORD3;
                half   fogFactor  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings FogVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.color = input.color;
                output.uv = input.uv;
                output.screenPos = ComputeScreenPos(pos.positionCS);
                output.eyeDepth = -pos.positionVS.z;
                output.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return output;
            }

            half4 FogFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 c = input.uv.xy * 2.0 - 1.0;
                half radial = pow(saturate(1.0 - length(c)), _Softness);

                float seed = input.uv.z * 37.0;
                float n = ArenaFbm2D(input.uv.xy * _NoiseScale + seed + _Time.y * _NoiseSpeed);
                half shape = saturate(radial * lerp(1.0, n * 1.9, _NoiseStrength));

                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                half soft = saturate((sceneDepth - input.eyeDepth) / max(_DepthFade, 1e-3));
                half camFade = saturate((input.eyeDepth - _ProjectionParams.y) / max(_CameraFade, 1e-3));

                half alpha = saturate(shape * input.color.a * _Color.a * soft * camFade);
                half3 rgb = input.color.rgb * _Color.rgb * alpha; // premultiplied

                half fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                rgb = MixFogColor(rgb, unity_FogColor.rgb * alpha * (1.0 - _Additive), fogCoord);
                return half4(rgb, alpha * (1.0 - _Additive));
            }
            ENDHLSL
        }
    }

    FallBack Off
}
