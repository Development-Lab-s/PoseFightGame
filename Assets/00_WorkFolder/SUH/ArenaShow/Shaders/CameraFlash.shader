// PoseFight Camera Flash (URP 17 / Unity 6)
// 관중석 카메라 플래시용 파티클 셰이더. Additive, 파티클 버텍스 컬러(알파 = 밝기)를 곱한다.
// 관중 카드(손 든 실루엣)가 깊이를 써서 뒷줄 플래시가 다 가려지므로,
// 일반 깊이 테스트 대신 씬 깊이와 비교해 "허용 거리" 안쪽이면 앞사람 너머로도 보이게 한다 (벽 너머는 가려짐).
// CrowdCameraFlashes 가 만드는 ParticleSystem 에서 사용. URP 에셋의 Depth Texture 가 켜져 있어야 함.
Shader "PoseFight/Camera Flash"
{
    Properties
    {
        _MainTex ("Flash Texture", 2D) = "white" {}
        [HDR] _Color ("Tint", Color) = (1, 1, 1, 1)
        _Intensity ("Intensity", Range(0, 30)) = 6
        _CameraOffset ("Pull Toward Camera (m)", Float) = 0.3
        _DepthTolerance ("Peek Over Occluders (m)", Range(0, 5)) = 1.0
        _DepthSoftness ("Occlusion Softness (m)", Range(0.01, 3)) = 0.4
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+30"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Pass
        {
            Name "Flash"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Intensity;
                float _CameraOffset;
                float _DepthTolerance;
                float _DepthSoftness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color       : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color       : COLOR;
                float2 uv         : TEXCOORD0;
                float eyeDepth    : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                // 파티클은 월드 공간 빌보드로 들어온다. 카메라 쪽으로 살짝 당김
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 toCam = GetCameraPositionWS() - positionWS;
                float dist = max(length(toCam), 1e-3);
                positionWS += (toCam / dist) * min(_CameraOffset, dist * 0.5);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.eyeDepth = -TransformWorldToView(positionWS).z;
                o.uv = TRANSFORM_TEX(input.uv, _MainTex);
                o.color = input.color;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float sceneEye = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                // 가리는 물체가 플래시보다 _DepthTolerance 이상 앞에 있으면 가려짐
                half visible = saturate((sceneEye - input.eyeDepth + _DepthTolerance) / _DepthSoftness);

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half3 rgb = tex.rgb * _Color.rgb * input.color.rgb * (input.color.a * _Intensity * visible);
                return half4(rgb, 1);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
