// Flipbook crowd card: each quad plays a baked sprite-sheet animation of a seated audience member.
// Per-card data from the mesh: UV0 = frame-local uv (0..1), UV1.x = phase (0..1), UV1.y = speed multiplier, UV1.z = variant index,
// UV2 = card pivot (xyz, object space) + original facing angle (w, radians around Y), vertex color = per-card tint.
// UV2 is written by "Tools/Audience/Bake Crowd Card Pivots"; without it the cards stay as authored (no billboard).
// Atlas layout: _Cols x _Rows frames, variant V / clip N occupies frames [(V*_ClipCount + N)*_FramesPerClip, ...).
// Baked by Tools/Audience/Audience Optimizer.
//
// The cards turn around their vertical axis toward the camera (so they don't look like paper from the side)
// and are lit by the main light, ambient and every additional light (spots / sweep lights), like the 3D audience.
Shader "PoseFight/CrowdCard"
{
    Properties
    {
        _MainTex ("Atlas", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Exposure ("Brightness", Range(0, 4)) = 1.6
        _Cols ("Columns", Float) = 8
        _Rows ("Rows", Float) = 4
        _FramesPerClip ("Frames Per Clip", Float) = 16
        _ClipLength ("Seconds Per Clip Loop", Float) = 3
        _Clip ("Clip (index into the baked clip list)", Float) = 0
        _ClipCount ("Clips Per Variant", Float) = 2
        _Variants ("Variant Count", Float) = 1
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5

        [Header(Billboard)]
        _Billboard ("Turn Toward Camera", Range(0, 1)) = 1
        _MaxAngle ("Max Turn Angle (deg)", Range(0, 180)) = 70

        [Header(Lighting)]
        _Wrap ("Light Wrap (soft falloff)", Range(0, 1)) = 0.35
        _NormalUp ("Normal Tilt Up", Range(0, 2)) = 0.35
        _AmbientScale ("Ambient Scale", Range(0, 4)) = 1
    }

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _Color;
            half _Exposure;
            float _Cols, _Rows, _FramesPerClip, _ClipLength, _Clip, _ClipCount, _Variants, _Cutoff;
            float _Billboard, _MaxAngle;
            half _Wrap, _NormalUp, _AmbientScale;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;
            float3 anim : TEXCOORD1;
            float4 pivot : TEXCOORD2;
            half4 color : COLOR;
        };

        float2 AtlasUV(float2 uv, float3 anim)
        {
            float t = frac(_Time.y * anim.y / max(_ClipLength, 0.01) + anim.x);
            float frame = min(floor(t * _FramesPerClip), _FramesPerClip - 1);
            float variant = min(round(anim.z), max(_Variants, 1) - 1);
            float idx = frame + (variant * max(_ClipCount, 1) + round(_Clip)) * _FramesPerClip;
            float col = fmod(idx, _Cols);
            float row = floor(idx / _Cols);
            return float2((col + uv.x) / _Cols, 1.0 - (row + 1.0 - uv.y) / _Rows);
        }

        // Rotates the card around the vertical axis through its pivot so it faces the camera.
        // Rotating (instead of rebuilding the quad) keeps each card's size and its mirrored/unmirrored look.
        float3 BillboardOS(float3 positionOS, float4 pivot, out float3 facingOS)
        {
            float2 n0 = float2(sin(pivot.w), cos(pivot.w)); // original facing (xz)
            facingOS = float3(n0.x, 0, n0.y);
            if (all(pivot == 0)) return positionOS; // mesh has no pivot data

            float3 camOS = TransformWorldToObject(GetCameraPositionWS());
            float2 d = camOS.xz - pivot.xz;
            float len = length(d);
            d = len > 1e-4 ? d / len : n0;

            float ang = atan2(n0.y * d.x - n0.x * d.y, dot(n0, d)) * _Billboard;
            float maxRad = radians(_MaxAngle);
            ang = clamp(ang, -maxRad, maxRad);
            float s, c;
            sincos(ang, s, c);

            float3 o = positionOS - pivot.xyz;
            float3 r = float3(o.x * c + o.z * s, o.y, -o.x * s + o.z * c);
            facingOS = float3(n0.x * c + n0.y * s, 0, -n0.x * s + n0.y * c);
            return pivot.xyz + r;
        }

        half3 CardNormalWS(float3 facingOS)
        {
            half3 n = TransformObjectToWorldDir(facingOS);
            return normalize(n + half3(0, _NormalUp, 0));
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 facingOS;
                float3 posOS = BillboardOS(i.positionOS.xyz, i.pivot, facingOS);
                o.positionWS = TransformObjectToWorld(posOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = CardNormalWS(facingOS);
                o.uv = AtlasUV(i.uv, i.anim);
                o.color = i.color * _Color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half Wrap(half ndl) { return saturate((ndl + _Wrap) / (1.0 + _Wrap)); }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(c.a - _Cutoff);
                half3 albedo = c.rgb * i.color.rgb * _Exposure;
                half3 n = normalize(i.normalWS);

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);

                half3 lighting = SampleSH(n) * _AmbientScale;

                Light mainLight = GetMainLight();
                lighting += mainLight.color * (mainLight.distanceAttenuation * Wrap(dot(n, mainLight.direction)));

                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light l = GetAdditionalLight(lightIndex, i.positionWS);
                    lighting += l.color * (l.distanceAttenuation * Wrap(dot(n, l.direction)));
                LIGHT_LOOP_END
                #endif

                half3 col = MixFog(albedo * lighting, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 facingOS;
                o.positionCS = TransformObjectToHClip(BillboardOS(i.positionOS.xyz, i.pivot, facingOS));
                o.uv = AtlasUV(i.uv, i.anim);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 facingOS;
                o.positionCS = TransformObjectToHClip(BillboardOS(i.positionOS.xyz, i.pivot, facingOS));
                o.normalWS = CardNormalWS(facingOS);
                o.uv = AtlasUV(i.uv, i.anim);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff);
                float3 n = normalize(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n) * 0.5 + 0.5;
                    return half4(PackFloat2To888(oct), 0);
                #else
                    return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
}
