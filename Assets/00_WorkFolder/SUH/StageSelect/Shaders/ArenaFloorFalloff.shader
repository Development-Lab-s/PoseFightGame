Shader "PoseFight/Stage Select/Arena Floor Falloff"
{
    Properties
    {
        _Start ("Start from back (world Z)", Float) = 16
        _End ("Fully dark at (world Z)", Float) = -8
        _Density ("Maximum shadow", Range(0,1)) = 0.996
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
        Pass
        {
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Start;
                float _End;
                float _Density;
            CBUFFER_END

            float4 Vert(float3 pos : POSITION, out float depth : TEXCOORD0) : SV_POSITION
            {
                float3 world = TransformObjectToWorld(pos);
                depth = world.z;
                return TransformWorldToHClip(world);
            }

            half4 Frag(float depth : TEXCOORD0) : SV_Target
            {
                // Darken the floor itself, behind the selection rings and foreground models.
                float light = smoothstep(_End, _Start, depth);
                return half4(0.0004, 0.0005, 0.0018, _Density * (1 - light * light));
            }
            ENDHLSL
        }
    }
}
