// Contorno de lo clicable (DFOutline), paso 1: marca en el stencil (bit de usuario 64 de HDRP) los píxeles de la pieza,
// para que el paso 2 (DFOutline.shader) solo pinte el borde que sobresale alrededor.
Shader "Hidden/DeadFrequency/OutlineMask"
{
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-20" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            ColorMask 0
            Stencil
            {
                Ref 64
                WriteMask 64
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 d3d12 vulkan metal
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            struct Attributes { float3 positionOS : POSITION; };

            float4 Vert(Attributes v) : SV_POSITION
            {
                return TransformWorldToHClip(TransformObjectToWorld(v.positionOS));
            }

            float4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
