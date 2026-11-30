Shader "InstantFalls/MistParticle"
{
 Properties { _MainTex("Particle Sprite",2D)="white" {} _Tint("Tint",Color)=(0.85,0.96,1,0.6) }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   Tags {"LightMode"="SRPDefaultUnlit"}
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
   float4 _Tint;
   CBUFFER_END
   struct Attr{float4 positionOS:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct Vary{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   Vary vert(Attr v){Vary o;o.pos=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;o.color=v.color;return o;}
   half4 frag(Vary i):SV_Target {float4 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);return half4(c.rgb*_Tint.rgb*i.color.rgb,c.a*_Tint.a*i.color.a);}
   ENDHLSL
  }
 }
 SubShader
 {
  Tags {"Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _Tint;
   struct appdata{float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   struct v2f{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
   v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
   fixed4 frag(v2f i):SV_Target{fixed4 c=tex2D(_MainTex,i.uv);return fixed4(c.rgb*_Tint.rgb*i.color.rgb,c.a*_Tint.a*i.color.a);}
   ENDCG
  }
 }
 Fallback Off
}
