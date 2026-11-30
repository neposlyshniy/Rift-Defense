Shader "Rift Defense/Portal"
{
    Properties { _BaseColor("Color",Color)=(.6,.1,1,.75) }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            CBUFFER_END
            struct A {float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
            struct V {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
            V vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.uv=i.uv*2-1;return o;}
            half4 frag(V i):SV_Target
            {
                float r=length(i.uv);clip(.99-r);float swirl=sin(r*28-_Time.y*3+atan2(i.uv.y,i.uv.x)*3);
                half glow=.4+.25*swirl+.35*smoothstep(.65,1,r);
                return half4(_BaseColor.rgb*glow,_BaseColor.a*(.3+.7*r)*(1-smoothstep(.85,1,r)));
            }
            ENDHLSL
        }
    }
}
