// Full-screen toon pass driven by the "PoseFight/Toon" volume override.
// - Depth + normal edge detection outline (constant pixel width, fades with distance)
// - Luminance posterize (keeps hue, bands brightness) + saturation boost
Shader "Hidden/PoseFight/ToonPostProcess"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off

        Pass
        {
            Name "ToonPostProcess"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment ToonPostFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            float4 _ToonOutlineParams;   // x: thickness (px @1080p), y: depth threshold, z: normal threshold, w: fade distance
            float4 _ToonOutlineColor;    // rgb: color, a: opacity
            float4 _ToonColorParams;     // x: color steps, y: posterize blend, z: saturation, w: intensity
            float4 _ToonTexel;           // xy: 1 / target size, zw: target size
            float _ToonPosterizeMode;    // 0: round (keeps blacks), 1: legacy band-center (lifts darks)

            bool IsSky(float rawDepth)
            {
                #if UNITY_REVERSED_Z
                    return rawDepth <= 1e-5;
                #else
                    return rawDepth >= 1.0 - 1e-5;
                #endif
            }

            float EyeDepth(float2 uv)
            {
                return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
            }

            half EdgeAt(float2 uv, float centerRaw)
            {
                if (IsSky(centerRaw)) return 0;

                float centerDepth = LinearEyeDepth(centerRaw, _ZBufferParams);
                float thickness = _ToonOutlineParams.x * (_ToonTexel.w / 1080.0);
                // Thinner lines in the distance keep the crowd/seats from turning into noise.
                float distFade = saturate(1.0 - centerDepth / max(_ToonOutlineParams.w, 0.01));
                thickness = max(thickness * lerp(0.5, 1.0, distFade), 0.5);
                float2 o = _ToonTexel.xy * thickness;

                float2 uv0 = uv + float2(-o.x, -o.y);
                float2 uv1 = uv + float2( o.x,  o.y);
                float2 uv2 = uv + float2( o.x, -o.y);
                float2 uv3 = uv + float2(-o.x,  o.y);

                // Depth (Roberts cross on linear depth, relative to center distance)
                float d0 = EyeDepth(uv0), d1 = EyeDepth(uv1), d2 = EyeDepth(uv2), d3 = EyeDepth(uv3);
                float dA = d1 - d0, dB = d3 - d2;
                float depthDiff = sqrt(dA * dA + dB * dB) / max(centerDepth, 1e-3);

                // Grazing angles (floors seen from far) produce big depth gradients; raise threshold there.
                float3 nC = SampleSceneNormals(uv);
                float3 viewDir = normalize(mul((float3x3)UNITY_MATRIX_V, nC));
                float ndv = saturate(abs(viewDir.z));
                float depthThreshold = _ToonOutlineParams.y * lerp(6.0, 1.0, ndv);
                half depthEdge = step(depthThreshold, depthDiff);

                // Normals
                float3 n0 = SampleSceneNormals(uv0), n1 = SampleSceneNormals(uv1);
                float3 n2 = SampleSceneNormals(uv2), n3 = SampleSceneNormals(uv3);
                float normalDiff = sqrt(dot(n1 - n0, n1 - n0) + dot(n3 - n2, n3 - n2));
                half normalEdge = step(_ToonOutlineParams.z, normalDiff);

                return saturate(max(depthEdge, normalEdge)) * lerp(0.35, 1.0, distFade);
            }

            half3 Posterize(half3 color, half steps)
            {
                if (steps < 1.5) return color;
                half lum = max(Luminance(color), 1e-4);
                // Compress HDR -> [0,1), quantize, expand back.
                // Round to the nearest band so the darkest band is pure black: the old
                // band-center quantize lifted near-black pixels ~18x, turning shadows into
                // bright saturated color (flat "plastic" look, no darkness).
                half c = lum / (1.0 + lum);
                half q = (_ToonPosterizeMode > 0.5)
                    ? (floor(c * steps) + 0.5) / steps
                    : floor(c * steps + 0.5) / steps;
                q = min(q, 0.995);
                half newLum = q / (1.0 - q);
                return color * (newLum / lum);
            }

            half4 ToonPostFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;

                half4 src = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);
                half3 color = src.rgb;
                half intensity = _ToonColorParams.w;

                // Color shaping
                half3 poster = Posterize(color, _ToonColorParams.x);
                color = lerp(color, poster, _ToonColorParams.y);
                half lum = Luminance(color);
                color = max(0, lerp(lum.xxx, color, _ToonColorParams.z));

                // Outline
                float raw = SampleSceneDepth(uv);
                half edge = (_ToonOutlineParams.x > 0) ? EdgeAt(uv, raw) : 0;
                color = lerp(color, _ToonOutlineColor.rgb, edge * _ToonOutlineColor.a);

                return half4(lerp(src.rgb, color, intensity), src.a);
            }
            ENDHLSL
        }
    }
}
