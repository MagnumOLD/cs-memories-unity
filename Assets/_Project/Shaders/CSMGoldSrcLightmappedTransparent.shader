Shader "CounterStrikeMemories/GoldSrc/Source Lightmapped Transparent" {
 Properties { _MainTex ("Diffuse",2D)="white"{} _Color ("Color",Color)=(1,1,1,1) _SourceLightmap ("Decoded GoldSrc Lightmap",2D)="white"{} _GoldSrcSurfaceFlags ("GoldSrc surface flags",Float)=0 _GoldSrcSurfaceSpecial ("GoldSrc special surface",Float)=0 _GoldSrcTextureType ("GoldSrc texture type",Float)=0 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" } LOD 100
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _MainTex_ST;fixed4 _Color;sampler2D _SourceLightmap;float _GoldSrcSurfaceSpecial;
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;float2 uv2:TEXCOORD1;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float2 uv2:TEXCOORD1;};
   v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);o.uv2=v.uv2;return o;}
   fixed4 frag(v2f i):SV_Target{fixed4 c=tex2D(_MainTex,i.uv)*_Color;if(_GoldSrcSurfaceSpecial<0.5 && i.uv2.x>=0)c.rgb*=tex2D(_SourceLightmap,i.uv2).rgb;return c;}
   ENDCG
  }
 }
 Fallback Off
}