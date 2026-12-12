Shader "PoseFight/Stage Select/Tunnel Shadow"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Start ("Shadow height", Range(0.05, 1)) = 0.49
        _BlackBelow ("Full shadow below", Range(0, 0.5)) = 0.17
        _EdgeLift ("Side falloff", Range(0, 0.2)) = 0.055
        _Density ("Density", Range(0, 1)) = 1
        _Tint ("Tunnel tint", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest [unity_GUIZTestMode]
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Start;
                float _BlackBelow;
                float _EdgeLift;
                float _Density;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half alpha : COLOR;
            };

            Varyings Vert(float3 pos : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.position = TransformObjectToHClip(pos);
                o.uv = uv;
                o.alpha = color.a;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float x = i.uv.x * 2 - 1;
                float height = _Start + _EdgeLift * x * x;
                float light = smoothstep(_BlackBelow, max(_BlackBelow + 0.001, height), i.uv.y);
                float shadow = 1 - light * light;
                return half4(_Tint.rgb, i.alpha * shadow * _Density * _Tint.a);
            }
            ENDHLSL
        }
    }
}
