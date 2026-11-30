Shader "Rift Defense/Energy FX"
{
    Properties { _BaseColor("Color",Color)=(1,1,1,1) }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            CBUFFER_END
            struct A {float4 positionOS:POSITION;half4 color:COLOR;};
            struct V {float4 positionCS:SV_POSITION;half4 color:COLOR;};
            V vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.color=i.color*_BaseColor;return o;}
            half4 frag(V i):SV_Target{return i.color;}
            ENDHLSL
        }
    }
}
