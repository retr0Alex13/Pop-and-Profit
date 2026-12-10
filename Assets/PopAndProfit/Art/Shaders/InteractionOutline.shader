Shader "PopAndProfit/InteractionOutline"
{
    Properties
    {
        _OutlineColor ("Outline color", Color) = (1, 0.76, 0.2, 1)
        _OutlineWidth ("Outline width in pixels", Float) = 3
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+502" "RenderType"="Opaque" }
        Pass
        {
            Name "Silhouette"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest LEqual
            Stencil { Ref 128 ReadMask 128 WriteMask 0 Comp NotEqual Pass Keep }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float3 normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(input.normalOS));
                float2 projectedNormal = mul((float2x2)UNITY_MATRIX_P, normalVS.xy);
                projectedNormal /= max(length(projectedNormal), 0.0001);
                output.positionCS.xy += projectedNormal * (2.0 * _OutlineWidth / _ScreenParams.xy) * output.positionCS.w;
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }
    }
}
