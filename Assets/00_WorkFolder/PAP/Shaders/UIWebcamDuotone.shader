// 웹캠을 덴샤어택 타이틀 기차 그림처럼 검은 선화로 (윤곽선 + 아주 어두운 곳만 검정, 나머지는 투명)
// 투명한 곳으로 뒤의 노란 배경이 보임. RawImage 머티리얼로 씀. RectMask2D 잘라내기 지원
Shader "PAP/UI Webcam Duotone"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Dark ("Ink", Color) = (0.04,0.04,0.05,1)
        _Threshold ("Dark Fill", Range(0,1)) = 0.12
        _Edge ("Edge", Range(0,1)) = 0.25
        _LineWidth ("Line Width", Range(0.5,4)) = 1.5
        _Softness ("Softness", Range(0,0.5)) = 0.05

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }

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
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 local : TEXCOORD1;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;
            fixed4 _Color, _Dark;
            float _Threshold, _Edge, _LineWidth, _Softness;
            float4 _ClipRect;

            v2f vert (appdata v)
            {
                v2f o;
                o.local = v.vertex;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.color = v.color * _Color;
                return o;
            }

            float Bright (float2 uv)
            {
                return dot(tex2D(_MainTex, uv).rgb, float3(0.299, 0.587, 0.114));
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 위아래좌우 밝기 차이가 크면 윤곽선
                float2 d = _MainTex_TexelSize.xy * _LineWidth;
                float dx = Bright(i.uv + float2(d.x, 0)) - Bright(i.uv - float2(d.x, 0));
                float dy = Bright(i.uv + float2(0, d.y)) - Bright(i.uv - float2(0, d.y));
                float outline = smoothstep(_Edge - _Softness, _Edge + _Softness, length(float2(dx, dy)));

                // 아주 어두운 곳은 검게 칠함
                float fill = 1 - smoothstep(_Threshold - _Softness, _Threshold + _Softness, Bright(i.uv));

                fixed4 col = _Dark;
                col.a = max(outline, fill) * i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(i.local.xy, _ClipRect);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
