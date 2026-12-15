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
            Cull Off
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
            float2 _OutlineOffset;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionCS.xy += _OutlineOffset * (2.0 * _OutlineWidth / _ScaledScreenParams.xy) * output.positionCS.w;
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }
    }
}
