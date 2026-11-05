Shader "PoseFight/UI/SoftDanger"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Warning color", Color) = (1, 0.22, 0.28, 1)
        _Accent ("Signal ghost", Color) = (0.28, 0.92, 0.95, 1)
        _Blur ("Edge softness", Range(0.001, 0.012)) = 0.002
        _Glitch ("Signal distortion", Range(0, 1)) = 0.65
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
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 local : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            fixed4 _Color;
            fixed4 _Accent;
            float _Blur;
            float _Glitch;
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
            float BoxDistance(float2 p, float2 center, float2 halfSize)
            {
                float2 q = abs(p - center) - halfSize;
                return length(max(q, 0)) + min(max(q.x, q.y), 0);
            }
            float TriangleWire(float2 p)
            {
                // Clipped corners and deliberate breaks give the symbol a manufactured HUD silhouette.
                float d = SegmentDistance(p, float2(.472,.833), float2(.163,.277));
                d = min(d, SegmentDistance(p, float2(.187,.233), float2(.224,.166)));
                d = min(d, SegmentDistance(p, float2(.224,.166), float2(.554,.166)));
                d = min(d, SegmentDistance(p, float2(.598,.166), float2(.776,.166)));
                d = min(d, SegmentDistance(p, float2(.776,.166), float2(.837,.277)));
                d = min(d, SegmentDistance(p, float2(.816,.315), float2(.650,.614)));
                d = min(d, SegmentDistance(p, float2(.630,.650), float2(.528,.833)));
                d = min(d, SegmentDistance(p, float2(.472,.833), float2(.528,.833)));
                return d;
            }
            float Symbol(float2 p)
            {
                float lineMask = 1 - smoothstep(.004, .004 + _Blur, TriangleWire(p));
                // The exclamation is a tapered slab, with a small cut separating its square dot.
                float stem = max(abs(p.x - .5) - lerp(.024,.039,saturate((p.y-.39)/.24)), max(.39-p.y,p.y-.63));
                float mark = 1 - smoothstep(0, _Blur, min(stem, BoxDistance(p,float2(.5,.309),float2(.027,.025))));
                return max(lineMask,mark);
            }
            fixed4 frag(v2f input) : SV_Target
            {
                float2 p = input.uv;
                // Unity's shader time is scaled time, so the signal freezes with a paused battle.
                float time = _Time.y;
                float burst = step(.92, frac(time * 1.7)) * _Glitch;
                float strip = step(.72, frac(p.y * 13 + floor(time * 28) * .37));
                p.x += burst * strip * .022 * sin(floor(time * 29));
                float core = Symbol(p);
                float ghost = Symbol(p + float2(.007 + burst * .021, -.002)) * (.16 + burst * .55);
                float wire = TriangleWire(p);
                float bloom = .18 * exp(-wire * wire / .00016);
                float inner = step(.184,p.y) * step(p.y,.81) * step(abs(p.x-.5),(.84-p.y)*.548);
                float scan = lerp(.82,1,step(.28,frac(p.y * 116)));

                // Fine secondary rails and three unequal signal ticks, with plenty of open space.
                float rail = SegmentDistance(p,float2(.419,.790),float2(.111,.236));
                rail = min(rail,SegmentDistance(p,float2(.235,.132),float2(.440,.132)));
                float details = (1-smoothstep(.0015,.003,rail)) * .62;
                float ticks = 1-smoothstep(0,.002,min(BoxDistance(p,float2(.856,.211),float2(.032,.004)),
                    min(BoxDistance(p,float2(.866,.189),float2(.022,.004)),BoxDistance(p,float2(.874,.167),float2(.014,.004)))));
                details = max(details,ticks);
                float grid = inner * step(.94,frac(p.y * 38)) * .07;
                float red = saturate(core * scan + bloom + details + grid);
                float backing = inner * .38;
                float ghostOnly = ghost * (1 - red);
                float alpha = saturate(max(red,backing) + ghostOnly * .65);
                float3 rgb = (input.color.rgb * red + float3(.035,.015,.028) * backing * (1-red) + _Accent.rgb * ghostOnly * .65) / max(alpha,.001);
                fixed4 result = fixed4(rgb, input.color.a * alpha);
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
