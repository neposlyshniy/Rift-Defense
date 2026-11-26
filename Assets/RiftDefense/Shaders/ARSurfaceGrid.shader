Shader "Rift Defense/AR Surface Grid"
{
    Properties
    {
        _GridColor ("Grid Color", Color) = (0.15, 0.9, 1, 0.55)
        _FillColor ("Fill Color", Color) = (0.05, 0.55, 0.7, 0.06)
        _GridSize ("Cell Size (meters)", Float) = 0.1
        _PlaneAlpha ("Plane Alpha", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "SurfaceGrid"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 planePosition : TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                half4 _GridColor;
                half4 _FillColor;
                float _GridSize;
                float _PlaneAlpha;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.planePosition = input.positionOS.xz;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 cells = input.planePosition / max(_GridSize, 0.01);
                float2 distanceToLine = abs(frac(cells - 0.5) - 0.5) / max(fwidth(cells), 0.0001);
                half gridLine = 1.0 - saturate(min(distanceToLine.x, distanceToLine.y));
                half4 color = lerp(_FillColor, _GridColor, gridLine);
                // Native ARPlaneMeshGenerator triangulates only the actual boundary vertices.
                // No legacy UV2/center-vertex feathering: geometry itself clips the grid to ARPlane.boundary.
                color.a *= _PlaneAlpha;
                return color;
            }
            ENDHLSL
        }
    }
}
