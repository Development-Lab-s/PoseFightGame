// PoseFight Light Flare (URP 17 / Unity 6)
// Camera-facing additive flare for light fixtures (lens glow / anamorphic streak).
// Use on a Quad (+/-0.5 verts). The quad always faces the camera; its x/y scale sets the flare size.
// The object's +Z is the fixture's aim: the flare is brightest when the camera looks into the light.
Shader "PoseFight/Light Flare"
{
    Properties
    {
        _MainTex ("Flare Texture (grayscale)", 2D) = "white" {}
        [HDR] _Color ("Tint (outer)", Color) = (0.55, 0.75, 1, 1)
        [HDR] _CoreColor ("Core Color (bright parts)", Color) = (1, 1, 1, 1)
        _CorePower ("Core Threshold (power)", Range(0.5, 8)) = 3
        _Intensity ("Intensity", Range(0, 20)) = 2
        _BackFacing ("Brightness From Behind", Range(0, 1)) = 0.25
        _FacingPower ("Facing Falloff", Range(0.1, 8)) = 1.5
        _CameraOffset ("Pull Toward Camera (m)", Float) = 2
        _CameraFade ("Camera Fade Distance", Float) = 6
        _FlickerSpeed ("Shimmer Speed", Float) = 6
        _FlickerAmount ("Shimmer Amount", Range(0, 1)) = 0.08
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+20"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
            "DisableBatching" = "True"
        }

        Pass
        {
            Name "Flare"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex FlareVert
            #pragma fragment FlareFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half4 _CoreColor;
                half _CorePower;
                half _Intensity;
                half _BackFacing;
                half _FacingPower;
                float _CameraOffset;
                float _CameraFade;
                float _FlickerSpeed;
                half _FlickerAmount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half   brightness : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings FlareVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 centerWS = TransformObjectToWorld(float3(0, 0, 0));
                float3 axisX = TransformObjectToWorldDir(float3(1, 0, 0), false);
                float3 axisY = TransformObjectToWorldDir(float3(0, 1, 0), false);
                float3 aimWS = normalize(TransformObjectToWorldDir(float3(0, 0, 1), false));
                float sx = length(axisX);
                float sy = length(axisY);

                float3 camPos = GetCameraPositionWS();
                float3 toCam = camPos - centerWS;
                float camDist = max(length(toCam), 1e-3);
                toCam /= camDist;

                float3 camRight = UNITY_MATRIX_V[0].xyz;
                float3 camUp = UNITY_MATRIX_V[1].xyz;

                float3 positionWS = centerWS
                    + camRight * (input.positionOS.x * sx)
                    + camUp * (input.positionOS.y * sy)
                    + toCam * min(_CameraOffset, camDist * 0.5);

                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);

                half facing = saturate(dot(aimWS, toCam));
                half facingTerm = lerp(_BackFacing, 1.0h, pow(facing, _FacingPower));
                float phase = dot(centerWS, float3(0.37, 0.11, 0.53));
                half shimmer = 1.0h - _FlickerAmount * (0.5h + 0.5h * sin(_Time.y * _FlickerSpeed + phase) * sin(_Time.y * _FlickerSpeed * 0.37 + phase * 2.1));
                half camFade = saturate((camDist - _ProjectionParams.y) / max(_CameraFade, 1e-3));
                output.brightness = _Intensity * facingTerm * shimmer * camFade;
                return output;
            }

            half4 FlareFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).r;
                half core = pow(t, _CorePower);
                half3 color = lerp(_Color.rgb, _CoreColor.rgb, core) * (t * input.brightness);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
