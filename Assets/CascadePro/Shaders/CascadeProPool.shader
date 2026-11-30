Shader "CascadePro/PlungePool"
{
    Properties
    {
        _PoolTex("Pool Noise",2D)="gray"{}
        _FoamTex("Foam Breakup",2D)="gray"{}
        _DeepTint("Deep Water",Color)=(.018,.065,.069,1)
        _SurfaceTint("Lit Water",Color)=(.12,.24,.23,1)
        _FoamTint("Foam Tint",Color)=(.78,.86,.81,1)
        _Opacity("Water Opacity",Range(0,1))=1
        _FoamStrength("Impact Foam",Range(0,2))=.65
        _TimeSpeed("Animation Speed",Range(.1,4))=.65
        _Gloss("Sun Sparkle",Range(0,2))=.72
        _Radius("Impact Radius",Range(.02,1))=.28
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+1" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags {"LightMode"="SRPDefaultUnlit"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A{float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct V{float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
            TEXTURE2D(_PoolTex);SAMPLER(sampler_PoolTex);
            TEXTURE2D(_FoamTex);SAMPLER(sampler_FoamTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _DeepTint,_SurfaceTint,_FoamTint;
            float _Opacity,_FoamStrength,_TimeSpeed,_Gloss,_Radius;
            CBUFFER_END
            V vert(A a){V o;o.clip=TransformObjectToHClip(a.pos.xyz);o.uv=a.uv;o.world=TransformObjectToWorld(a.pos.xyz);return o;}
            half4 frag(V i):SV_Target
            {
                float2 uv=i.uv;
                float t=_Time.y*_TimeSpeed;
                float2 d=uv-.5;
                float r=length(d)*2.;
                float wobble=sin(r*78-t*9+sin(atan2(d.y,d.x)*17)*1.1)*.5+.5;
                float4 a=SAMPLE_TEXTURE2D(_PoolTex,sampler_PoolTex,uv*3.6+float2(.07,-.10)*t);
                float4 b=SAMPLE_TEXTURE2D(_PoolTex,sampler_PoolTex,uv*7.2+float2(-.13,.04)*t);
                float4 f=SAMPLE_TEXTURE2D(_FoamTex,sampler_FoamTex,uv*4.6+float2(.04,-.09)*t);
                float impact=saturate(1-r/(_Radius+.001));
                float ring=pow(saturate(wobble),8.) * saturate(1-r*.92) * .20;
                float foam=saturate((impact*.69+ring*.35+f.r*.19*saturate(1-r)) * _FoamStrength);
                float variation=saturate(a.r*.47+b.g*.34+wobble*.10);
                float3 col=lerp(_DeepTint.rgb,_SurfaceTint.rgb,.25+.8*variation);
                float sheen=pow(saturate(variation+.3*wobble),12.)*_Gloss*.25;
                col+=sheen;
                col=lerp(col,_FoamTint.rgb,foam);
                return half4(col,saturate(_Opacity*(.78+.22*variation)));
            }
            ENDHLSL
        }
    }
    SubShader
    {
        Tags {"Queue"="Transparent+1" "RenderType"="Transparent"}
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _PoolTex,_FoamTex;
            float4 _DeepTint,_SurfaceTint,_FoamTint;
            float _Opacity,_FoamStrength,_TimeSpeed,_Gloss,_Radius;
            struct A{float4 pos:POSITION;float2 uv:TEXCOORD0;};
            struct V{float4 clip:SV_POSITION;float2 uv:TEXCOORD0;};
            V vert(A a){V o;o.clip=UnityObjectToClipPos(a.pos);o.uv=a.uv;return o;}
            fixed4 frag(V i):SV_Target
            {
                float2 uv=i.uv,d=uv-.5;float t=_Time.y*_TimeSpeed,r=length(d)*2.;
                float wobble=sin(r*78-t*9+sin(atan2(d.y,d.x)*17)*1.1)*.5+.5;
                float4 a=tex2D(_PoolTex,uv*3.6+float2(.07,-.1)*t);
                float4 b=tex2D(_PoolTex,uv*7.2+float2(-.13,.04)*t);
                float4 f=tex2D(_FoamTex,uv*4.6+float2(.04,-.09)*t);
                float impact=saturate(1-r/(_Radius+.001));
                float ring=pow(saturate(wobble),8.)*saturate(1-r*.92)*.20;
                float foam=saturate((impact*.69+ring*.35+f.r*.19*saturate(1-r))*_FoamStrength);
                float variation=saturate(a.r*.47+b.g*.34+wobble*.10);
                float3 col=lerp(_DeepTint.rgb,_SurfaceTint.rgb,.25+.8*variation);
                col+=pow(saturate(variation+.3*wobble),12.)*_Gloss*.25;
                col=lerp(col,_FoamTint.rgb,foam);
                return fixed4(col,saturate(_Opacity*(.78+.22*variation)));
            }
            ENDCG
        }
    }
    Fallback Off
}
