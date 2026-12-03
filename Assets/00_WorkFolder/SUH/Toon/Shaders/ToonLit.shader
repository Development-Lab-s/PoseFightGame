// PoseFight Toon Lit (URP 17 / Unity 6)
// - Cel-shaded diffuse (main light + Forward+ additional lights) with a tinted shade color
// - Stepped shadows, stylized specular, rim light, emission
// - Inverted-hull outline pass (LightMode = SRPDefaultUnlit). Disable per material with
//   material.SetShaderPassEnabled("SRPDefaultUnlit", false) or set _OutlineWidth to 0.
Shader "PoseFight/Toon Lit"
{
    Properties
    {
        [Header(Base)]
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        [Enum(UV0, 0, UV1, 1)] _UVChannel ("UV Channel", Float) = 0
        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha Clip", Float) = 0
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5

        [Header(Cel Shading)]
        _ShadeColor ("Shade Color (multiplied)", Color) = (0.62, 0.58, 0.78, 1)
        _ShadeThreshold ("Shade Threshold", Range(-1, 1)) = 0.05
        _ShadeSoftness ("Shade Softness", Range(0.001, 0.5)) = 0.03
        _MidToneThreshold ("Mid Tone Threshold", Range(-1, 1)) = 0.55
        _MidToneStrength ("Mid Tone Strength", Range(0, 1)) = 0.15
        _ShadowStepSoftness ("Cast Shadow Softness", Range(0.001, 0.5)) = 0.08
        _LightIntensity ("Light Intensity", Range(0, 3)) = 1
        _MaxLightIntensity ("Max Light Intensity (clamp)", Range(0.1, 4)) = 1.1
        _AmbientStrength ("Ambient Strength", Range(0, 2)) = 1
        _AmbientFlatten ("Ambient Flatten", Range(0, 1)) = 0.7

        [Header(Specular)]
        _SpecularColor ("Specular Color", Color) = (1, 1, 1, 1)
        _SpecularIntensity ("Specular Intensity", Range(0, 2)) = 0
        _SpecularSize ("Specular Size", Range(0, 1)) = 0.12
        _SpecularSoftness ("Specular Softness", Range(0.001, 0.5)) = 0.02

        [Header(Rim)]
        _RimColor ("Rim Color", Color) = (1, 0.95, 0.9, 1)
        _RimIntensity ("Rim Intensity", Range(0, 2)) = 0.35
        _RimWidth ("Rim Width", Range(0, 1)) = 0.3
        _RimSoftness ("Rim Softness", Range(0.001, 0.5)) = 0.03
        _RimLitOnly ("Rim Only On Lit Side", Range(0, 1)) = 0.6

        [Header(Emission)]
        _EmissionMap ("Emission Map", 2D) = "white" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _EmissionFogResist ("Emission Fog Resist (glow through fog)", Range(0, 1)) = 0
        _EmissionThreshold ("Emission Mask Threshold (0 = off)", Range(0, 1)) = 0

        [Header(Outline)]
        _OutlineColor ("Outline Color", Color) = (0.08, 0.06, 0.1, 1)
        _OutlineWidth ("Outline Width (px @1080p)", Range(0, 10)) = 2.5
        _OutlineMaxDistance ("Outline Fade Distance", Float) = 60
        _OutlineAlbedoTint ("Outline Albedo Tint", Range(0, 1)) = 0.25

        [Header(Advanced)]
        [Toggle(_RECEIVE_SHADOWS_OFF)] _ReceiveShadowsOff ("Receive Shadows Off", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Unlit"
            "Queue" = "Geometry"
        }
        LOD 300

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _EmissionMap_ST;
            half4 _BaseColor;
            half _Cutoff;
            half _UVChannel;
            half _MaxLightIntensity;
            half4 _ShadeColor;
            half _ShadeThreshold;
            half _ShadeSoftness;
            half _MidToneThreshold;
            half _MidToneStrength;
            half _ShadowStepSoftness;
            half _LightIntensity;
            half _AmbientStrength;
            half _AmbientFlatten;
            half4 _SpecularColor;
            half _SpecularIntensity;
            half _SpecularSize;
            half _SpecularSoftness;
            half4 _RimColor;
            half _RimIntensity;
            half _RimWidth;
            half _RimSoftness;
            half _RimLitOnly;
            half4 _EmissionColor;
            half _EmissionFogResist;
            half _EmissionThreshold;
            half4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineMaxDistance;
            half _OutlineAlbedoTint;
        CBUFFER_END

        float2 ToonUV(float2 uv0, float2 uv1)
        {
            return TRANSFORM_TEX((_UVChannel > 0.5 ? uv1 : uv0), _BaseMap);
        }
        ENDHLSL

        // ------------------------------------------------------------------
        // Forward toon lighting
        // ------------------------------------------------------------------
        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull [_Cull]
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ToonVert
            #pragma fragment ToonFrag

            #pragma shader_feature_local _ALPHATEST_ON
            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float2 uv1        : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                half   fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings ToonVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normalInputs.normalWS;
                output.uv = ToonUV(input.uv, input.uv1);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            // Cel ramp: two hard-ish bands plus an optional soft mid tone.
            half CelRamp(half ndotl)
            {
                half lit = smoothstep(_ShadeThreshold - _ShadeSoftness, _ShadeThreshold + _ShadeSoftness, ndotl);
                half mid = smoothstep(_MidToneThreshold - _ShadeSoftness, _MidToneThreshold + _ShadeSoftness, ndotl);
                // Lit areas below the mid threshold are slightly darker -> 3-tone look.
                return lit * lerp(1.0 - _MidToneStrength, 1.0, mid);
            }

            half StepShadow(half atten)
            {
                return smoothstep(0.5 - _ShadowStepSoftness, 0.5 + _ShadowStepSoftness, atten);
            }

            void AccumulateLight(Light light, half3 normalWS, half3 viewDirWS, half3 albedo,
                                 inout half3 litColor, inout half3 specColor, inout half rimMask)
            {
                half ndotl = dot(normalWS, light.direction);
                half ramp = CelRamp(ndotl);
                half shadow = StepShadow(light.shadowAttenuation);
                half3 radiance = light.color * light.distanceAttenuation * _LightIntensity;
                half lightAmount = ramp * shadow;

                litColor += radiance * lightAmount;

                half3 h = SafeNormalize(light.direction + viewDirWS);
                half ndoth = saturate(dot(normalWS, h));
                half specEdge = 1.0 - _SpecularSize * _SpecularSize;
                half spec = smoothstep(specEdge - _SpecularSoftness, specEdge + _SpecularSoftness, ndoth);
                specColor += spec * lightAmount * radiance;

                rimMask = max(rimMask, saturate(lightAmount * min(1.0, Luminance(radiance))));
            }

            half4 ToonFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                #if defined(_ALPHATEST_ON)
                    clip(baseSample.a - _Cutoff);
                #endif
                half3 albedo = baseSample.rgb;

                float3 positionWS = input.positionWS;
                half3 normalWS = NormalizeNormalPerPixel(input.normalWS);
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(positionWS);

                InputData inputData = (InputData)0;
                inputData.positionWS = positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDirWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);
                #if !defined(_RECEIVE_SHADOWS_OFF)
                    inputData.shadowCoord = TransformWorldToShadowCoord(positionWS);
                #else
                    inputData.shadowCoord = float4(0, 0, 0, 0);
                #endif

                #if defined(_LIGHT_LAYERS)
                    uint meshRenderingLayers = GetMeshRenderingLayer();
                #endif

                half3 litColor = 0;
                half3 specColor = 0;
                half rimMask = 0;

                // Main light
                Light mainLight = GetMainLight(inputData.shadowCoord, positionWS, inputData.shadowMask);
                #if defined(_RECEIVE_SHADOWS_OFF)
                    mainLight.shadowAttenuation = 1;
                #endif
                #if defined(_LIGHT_LAYERS)
                if (IsMatchingLightLayer(mainLight.layerMask, meshRenderingLayers))
                #endif
                {
                    AccumulateLight(mainLight, normalWS, viewDirWS, albedo, litColor, specColor, rimMask);
                }

                #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount = GetAdditionalLightsCount();

                    #if USE_CLUSTER_LIGHT_LOOP
                    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                    {
                        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                        Light dirLight = GetAdditionalLight(lightIndex, positionWS, inputData.shadowMask);
                        #if defined(_LIGHT_LAYERS)
                        if (IsMatchingLightLayer(dirLight.layerMask, meshRenderingLayers))
                        #endif
                        {
                            AccumulateLight(dirLight, normalWS, viewDirWS, albedo, litColor, specColor, rimMask);
                        }
                    }
                    #endif

                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, positionWS, inputData.shadowMask);
                        #if defined(_LIGHT_LAYERS)
                        if (IsMatchingLightLayer(addLight.layerMask, meshRenderingLayers))
                        #endif
                        {
                            AccumulateLight(addLight, normalWS, viewDirWS, albedo, litColor, specColor, rimMask);
                        }
                    LIGHT_LOOP_END
                #endif

                // Flattened ambient so shading reads as flat color fields.
                half3 ambientNormal = normalize(lerp(normalWS, half3(0, 1, 0), _AmbientFlatten));
                half3 ambient = SampleSH(ambientNormal) * _AmbientStrength;

                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                    ambient *= aoFactor.indirectAmbientOcclusion;
                #endif

                // Clamp accumulated light so very bright spots don't wash out textures (flat cel look).
                half litLum = Luminance(litColor);
                half clampScale = min(1.0, _MaxLightIntensity / max(litLum, 1e-4));
                litColor *= clampScale;
                specColor *= clampScale;

                // Shade side = albedo tinted by shade color, lit side = albedo * light.
                half3 shadeAlbedo = albedo * _ShadeColor.rgb;
                half3 color = shadeAlbedo * ambient + albedo * litColor;

                // Stylized specular
                color += specColor * _SpecularColor.rgb * _SpecularIntensity;

                // Rim light
                half fresnel = 1.0 - saturate(dot(normalWS, viewDirWS));
                half rimEdge = 1.0 - _RimWidth;
                half rim = smoothstep(rimEdge - _RimSoftness, rimEdge + _RimSoftness, fresnel);
                rim *= lerp(1.0, rimMask, _RimLitOnly);
                color += rim * _RimColor.rgb * _RimIntensity * lerp(half3(1, 1, 1), albedo, 0.35);

                // Emission (added after fog so it can punch through it; _EmissionFogResist = 0 keeps the old behaviour)
                half3 emissionTex = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb;
                // Optional mask: only texels brighter than the threshold glow (e.g. a logo on a grey panel).
                half emissionMask = smoothstep(_EmissionThreshold, _EmissionThreshold + 0.1h, max(emissionTex.r, max(emissionTex.g, emissionTex.b)));
                emissionTex *= (_EmissionThreshold > 0.0h) ? emissionMask : 1.0h;
                half3 emission = emissionTex * _EmissionColor.rgb;

                half fogCoord = InitializeInputDataFog(float4(positionWS, 1.0), input.fogFactor);
                // Fog visibility: 1 = no fog, 0 = fully fogged (returns 1 when fog is disabled).
                half fogVisibility = MixFogColor(half3(1, 1, 1), half3(0, 0, 0), fogCoord).r;
                color = MixFog(color, fogCoord);
                color += emission * lerp(fogVisibility, 1.0h, _EmissionFogResist);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Inverted hull outline (rendered by URP's SRPDefaultUnlit pass)
        // ------------------------------------------------------------------
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float2 uv1        : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half   fogFactor  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings OutlineVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(positionWS);

                // Extrude in clip space so the outline keeps a constant pixel width.
                float3 normalCS = mul((float3x3)GetWorldToHClipMatrix(), normalWS);
                float2 dir = normalCS.xy;
                float len = max(length(dir), 1e-5);
                dir /= len;

                float camDist = distance(positionWS, GetCameraPositionWS());
                float fade = saturate(1.0 - camDist / max(_OutlineMaxDistance, 0.01));
                float widthNdc = _OutlineWidth * 2.0 / 1080.0 * fade;
                dir.x *= _ScreenParams.y / _ScreenParams.x;
                positionCS.xy += dir * widthNdc * positionCS.w;

                // Collapse the hull when width is 0 so nothing is drawn.
                if (widthNdc <= 0.0) positionCS = float4(0, 0, -1, 1);

                output.positionCS = positionCS;
                output.positionWS = positionWS;
                output.uv = ToonUV(input.uv, input.uv1);
                output.fogFactor = ComputeFogFactor(positionCS.z);
                return output;
            }

            half4 OutlineFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                #if defined(_ALPHATEST_ON)
                    clip(baseSample.a - _Cutoff);
                #endif
                half3 color = lerp(_OutlineColor.rgb, _OutlineColor.rgb * baseSample.rgb, _OutlineAlbedoTint);
                color = MixFog(color, InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor));
                return half4(color, 1);
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Shadow caster (URP's standard implementation)
        // ------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ToonShadowVert
            #pragma fragment ToonShadowFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float2 uv1        : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ToonShadowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                positionCS = ApplyShadowClamping(positionCS);

                output.positionCS = positionCS;
                output.uv = ToonUV(input.uv, input.uv1);
                return output;
            }

            half4 ToonShadowFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                #if defined(_ALPHATEST_ON)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Depth only
        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float2 uv1        : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = ToonUV(input.uv, input.uv1);
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a - _Cutoff);
                #endif
                return input.positionCS.z;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        // Depth + normals (used by SSAO and the toon post-process outline)
        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float2 uv1        : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = ToonUV(input.uv, input.uv1);
                return output;
            }

            half4 DepthNormalsFrag(Varyings input) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a - _Cutoff);
                #endif
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
