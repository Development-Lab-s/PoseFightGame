Shader "PoseFight/UI/SoftDanger"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Color", Color) = (1, 0.73, 0.18, 1)
        _Blur ("Blur", Range(0.002, 0.04)) = 0.012
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 local : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            fixed4 _Color;
            float _Blur;
            float4 _ClipRect;
            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.local = input.vertex;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.color = input.color * _Color;
                output.uv = input.uv;
                return output;
            }
            float SegmentDistance(float2 p, float2 a, float2 b)
            {
                float2 ab = b - a;
                return length(p - a - ab * saturate(dot(p - a, ab) / dot(ab, ab)));
            }
            fixed4 frag(v2f input) : SV_Target
            {
                float2 p = input.uv;
                float2 a = float2(0.5, 0.82), b = float2(0.17, 0.23), c = float2(0.83, 0.23);
                float edge = min(SegmentDistance(p, a, b), min(SegmentDistance(p, b, c), SegmentDistance(p, c, a))) - 0.009;
                float2 stemPoint = abs(p - float2(0.5, 0.492)) - float2(0.013, 0.087);
                float stem = length(max(stemPoint, 0)) + min(max(stemPoint.x, stemPoint.y), 0) - 0.007;
                float dotShape = length(p - float2(0.5, 0.326)) - 0.021;
                float distance = max(min(edge, min(stem, dotShape)), 0);
                // Gaussian falloff softens the symbol itself, with a faint wider blur around it.
                float alpha = 0.82 * exp(-0.5 * distance * distance / (_Blur * _Blur));
                alpha += 0.15 * exp(-0.5 * distance * distance / (9 * _Blur * _Blur));
                fixed4 result = fixed4(input.color.rgb, input.color.a * saturate(alpha));
                #ifdef UNITY_UI_CLIP_RECT
                result.a *= UnityGet2DClipping(input.local.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a - 0.001);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
