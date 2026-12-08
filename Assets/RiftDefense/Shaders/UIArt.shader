Shader "Rift Defense/UI Art"
{
 Properties { [PerRendererData] _MainTex("Art",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) }
 SubShader
 {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct A{float4 vertex:POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   struct V{float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;fixed4 color:COLOR;};
   sampler2D _MainTex;fixed4 _Color;
   V vert(A v){V o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;return o;}
   fixed4 frag(V i):SV_Target{fixed4 c=tex2D(_MainTex,i.uv)*i.color;float edge=min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y));c.a*=smoothstep(0,.075,edge);return c;}
   ENDHLSL
  }
 }
}
