Shader "PoseFight/UI/SoftDanger"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Badge red", Color) = (0.82, 0.22, 0.15, 1)
        _Accent ("Mark and border", Color) = (1, 0.94, 0.86, 1)
        _Ink ("Outer border", Color) = (0.095, 0.064, 0.061, 1)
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
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 local : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            fixed4 _Color;
            fixed4 _Accent;
            fixed4 _Ink;
            float4 _ClipRect;
            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.local = input.vertex;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }
            float Coverage(float distanceToEdge)
            {
                float halfPixel = max(0.5 * fwidth(distanceToEdge), 0.0001);
                return 1 - smoothstep(-halfPixel, halfPixel, distanceToEdge);
            }
            fixed4 frag(v2f input) : SV_Target
            {
                float2 p = input.uv;
                float x = abs(p.x - .5);
                // Distances to the base and the two equal sides of the triangle.
                float triangleDistance = max(.15 - p.y, dot(float2(x, p.y - .85), float2(.877, .48)));
                float outline = Coverage(triangleDistance - .022);
                float rim = Coverage(triangleDistance);
                float face = Coverage(triangleDistance + .032);

                float stemWidth = lerp(.028, .044, saturate((p.y - .40) / .21));
                float stem = max(x - stemWidth, max(.40 - p.y, p.y - .61));
                float dotDistance = length(p - float2(.5, .31)) - .037;
                float mark = Coverage(min(stem, dotDistance));

                float3 rgb = lerp(_Ink.rgb, _Accent.rgb, rim);
                rgb = lerp(rgb, _Color.rgb, face);
                rgb = lerp(rgb, _Accent.rgb, mark);
                float alpha = input.color.a * _Color.a * outline;
                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(input.local.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(alpha - .001);
                #endif
                return fixed4(rgb * input.color.rgb * alpha, alpha);
            }
            ENDCG
        }
    }
}
