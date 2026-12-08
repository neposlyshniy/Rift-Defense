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
                float2 p=i.uv; p.x*=1.22;
                float angle=atan2(p.y,p.x);
                float distortion=sin(angle*7+_Time.y*.7)*.035+sin(angle*13-_Time.y*1.1)*.025;
                float r=length(p)+distortion;clip(.98-r);
                float rim=exp(-abs(r-.79)*29)+.5*exp(-abs(r-.91)*50);
                float field=sin(p.x*19+sin(p.y*11+_Time.y)*2-_Time.y*.8)*sin(p.y*15-p.x*7+_Time.y*.6);
                float threads=pow(saturate(field),7)*(1-smoothstep(.55,.9,r));
                float heart=.08+.12*(1-r)+threads*.45;
                half3 rgb=_BaseColor.rgb*(heart+rim*1.6)+half3(.24,.62,1)*rim*.28;
                return half4(rgb,_BaseColor.a*saturate(.18+rim*.65+threads*.6)*(1-smoothstep(.95,.98,r)));
            }
            ENDHLSL
        }
    }
}
