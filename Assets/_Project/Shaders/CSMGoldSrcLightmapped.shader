Shader "CounterStrikeMemories/GoldSrc/Source Lightmapped" {
 Properties { _MainTex ("Diffuse",2D)="white"{} _Color ("Color",Color)=(1,1,1,1) _SourceLightmap ("Decoded GoldSrc Lightmap",2D)="white"{} _AlphaClip ("Alpha Clip",Float)=0 _Cutoff ("Alpha Cutoff",Range(0,1))=0.5 _GoldSrcSurfaceFlags ("GoldSrc surface flags",Float)=0 _GoldSrcSurfaceSpecial ("GoldSrc special surface",Float)=0 _GoldSrcTextureType ("GoldSrc texture type",Float)=0 }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" } LOD 100
  Pass {
   Tags { "LightMode"="ForwardBase" } Cull Back ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _MainTex_ST;fixed4 _Color;sampler2D _SourceLightmap;float _AlphaClip,_Cutoff,_GoldSrcSurfaceSpecial;
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;float2 uv2:TEXCOORD1;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float2 uv2:TEXCOORD1;};
   v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);o.uv2=v.uv2;return o;}
   fixed4 frag(v2f i):SV_Target{fixed4 c=tex2D(_MainTex,i.uv)*_Color;if(_AlphaClip>0.5)clip(c.a-_Cutoff);if(_GoldSrcSurfaceSpecial<0.5 && i.uv2.x>=0)c.rgb*=tex2D(_SourceLightmap,i.uv2).rgb;return c;}
   ENDCG
  }
  Pass {
   Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_shadowcaster
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _MainTex_ST;fixed4 _Color;float _AlphaClip,_Cutoff;
   struct v2f{V2F_SHADOW_CASTER;float2 uv:TEXCOORD1;};
   v2f vert(appdata_base v){v2f o;TRANSFER_SHADOW_CASTER_NORMALOFFSET(o);o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);return o;}
   float4 frag(v2f i):SV_Target{if(_AlphaClip>0.5)clip(tex2D(_MainTex,i.uv).a*_Color.a-_Cutoff);SHADOW_CASTER_FRAGMENT(i)}
   ENDCG
  }
 }
 Fallback Off
}