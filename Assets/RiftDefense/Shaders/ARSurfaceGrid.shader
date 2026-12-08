Shader "Rift Defense/AR Surface Grid"
{
    Properties
    {
        _GridColor ("Grid Color", Color) = (0.15, 0.9, 1, 0.55)
        _FillColor ("Fill Color (unused)", Color) = (0, 0, 0, 0)
        _GridSize ("Cell Size (meters)", Float) = 0.1
        _PlaneAlpha ("Plane Alpha", Range(0,1)) = 1
        _FocusPosition ("Selected point in plane coordinates", Vector) = (0,0,0,0)
        _FocusRadius ("Highlight radius in meters", Float) = 0.85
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
                float4 _FocusPosition;
                float _FocusRadius;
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
                // No full-surface translucent fill. Suppress subpixel grids to reduce moire during motion.
                float footprint = max(fwidth(cells).x, fwidth(cells).y);
                half fade = 1.0 - smoothstep(0.3, 0.8, footprint);
                half4 color = _GridColor;
                // Native ARPlaneMeshGenerator triangulates only the actual boundary vertices.
                // No legacy UV2/center-vertex feathering: geometry itself clips the grid to ARPlane.boundary.
                half selectedArea = 1-smoothstep(_FocusRadius*.65, _FocusRadius, distance(input.planePosition,_FocusPosition.xy));
                color.a *= _PlaneAlpha * gridLine * fade * selectedArea * .72;
                clip(color.a - 0.01);
                return color;
            }
            ENDHLSL
        }
    }
}
