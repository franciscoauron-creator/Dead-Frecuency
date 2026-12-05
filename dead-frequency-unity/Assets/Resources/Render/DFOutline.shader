// Contorno de lo clicable (DFOutline), paso 2: la malla hinchada desde el centro de la pieza (o, si es plana, solo en su
// plano) y pintada en un color fijo, salvo donde el paso 1 marcó la propia pieza. El grosor va en proporción a la
// distancia a la cámara (_Width = metros por metro), así se ve igual de fino de cerca y de lejos.
Shader "Hidden/DeadFrequency/Outline"
{
    Properties
    {
        _Color ("Color", Color) = (0.86, 0.70, 0.46, 0.3)
        _Width ("Grosor (m por m de distancia)", Float) = 0.002
        _CenterOS ("Centro (objeto)", Vector) = (0, 0, 0, 0)
        _Flat ("Plana", Float) = 0
        _FlatAxisOS ("Normal de la pieza plana (objeto)", Vector) = (0, 0, 1, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil
            {
                Ref 64
                ReadMask 64
                Comp NotEqual
            }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 d3d12 vulkan metal
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Width;
                float4 _CenterOS;
                float _Flat;
                float4 _FlatAxisOS;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; };

            float4 Vert(Attributes v) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(v.positionOS);      // relativo a la cámara (HDRP)
                float3 d = p - TransformObjectToWorld(_CenterOS.xyz);
                if (_Flat > 0.5)
                {
                    float3 n = normalize(TransformObjectToWorldDir(_FlatAxisOS.xyz));
                    d -= n * dot(d, n);
                }
                float len = length(d);
                if (len > 1e-5) p += d / len * (_Width * max(length(p - GetCurrentViewPosition()), 0.3));
                return TransformWorldToHClip(p);
            }

            float4 Frag() : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
