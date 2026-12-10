// 3D version of PAP/UI/ComicDissolve for drawings on meshes (words wrapped around the enemy, ink rings).
// Texture alpha holds an erosion map; _Life 1 = whole shape, falling _Life eats it from the lowest values.
// Texture and _Life come per renderer from a MaterialPropertyBlock.
Shader "PAP/ComicDissolve3D"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Life ("Life", Range(0, 1)) = 1
        // Overall opacity: the word / ring fades out over a few frames at the end instead of being cut
        _Fade ("Fade", Range(0, 1)) = 1
        _Softness ("Edge Softness", Range(0.001, 0.2)) = 0.04
        _Intensity ("Glow (HDR, >1.2 blooms)", Range(1, 4)) = 1
        // Always = shows through the enemy and the ring (words); LessEqual = the body hides it (ink ring's back half)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest [_ZTest]
        Cull Off

        Pass
        {
            Name "Unlit"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half _Life;
            half _Fade;
            half _Softness;
            half _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                half cut = 1.0 - _Life;
                half alpha = smoothstep(cut, cut + _Softness, tex.a) * step(0.004, tex.a);
                return half4(tex.rgb * _Intensity, alpha * _Fade);
            }
            ENDHLSL
        }
    }
}
