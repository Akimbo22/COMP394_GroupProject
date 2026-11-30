Shader "InstantFalls/FlowingWater"
{
    Properties
    {
        _FlowTex ("Flowing Streak Texture", 2D) = "white" {}
        _DeepColor ("Deep Water", Color) = (0.018, 0.20, 0.32, 1)
        _LightColor ("Glowing Water", Color) = (0.18, 0.78, 0.95, 1)
        _FoamColor ("Foam Highlights", Color) = (0.84, 0.98, 1, 1)
        _Speed ("Flow Speed", Range(-5,5)) = 1.25
        _TilingX ("Horizontal Texture Tiling", Range(0.2,12)) = 2.5
        _TilingY ("Vertical Texture Tiling", Range(0.2,12)) = 3.0
        _Opacity ("Overall Opacity", Range(0,1)) = 0.82
        _FoamAmount ("Highlight Brightness", Range(0,1)) = 0.58
        _WaveStrength ("Vertex Shimmer", Range(0,3)) = 1.0
        _EdgeSoftness ("Edge Dissolve", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 200
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Name "WaterURP"
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; };
            TEXTURE2D(_FlowTex); SAMPLER(sampler_FlowTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _DeepColor, _LightColor, _FoamColor;
            float _Speed,_TilingX,_TilingY,_Opacity,_FoamAmount,_WaveStrength,_EdgeSoftness;
            CBUFFER_END
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p=v.positionOS.xyz;
                float flutter=sin(v.uv.y*41.0+_Time.y*7.7+v.uv.x*14.0)*0.012;
                flutter+=cos(v.uv.y*76.0-_Time.y*5.2-v.uv.x*21.0)*0.006;
                p.z += _WaveStrength*flutter;
                o.pos=TransformObjectToHClip(p);
                o.uv=v.uv;
                o.world=TransformObjectToWorld(p);
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float t=_Time.y*_Speed;
                float sideWarp=0.035*sin(i.uv.y*26.0+t*3.7)+0.012*sin(i.uv.y*53.0-t*2.1);
                float2 uvA=float2((i.uv.x+sideWarp)*_TilingX,i.uv.y*_TilingY-t);
                float2 uvB=float2(i.uv.x*_TilingX*1.71+0.21,i.uv.y*_TilingY*.73-t*1.42);
                float a=SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,uvA).r;
                float b=SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,uvB).g;
                float rip=sin(i.uv.x*82.0 + i.uv.y*16.0 +t*16.0)*0.5+0.5;
                float streak=saturate(a*.65+b*.35);
                float shine=smoothstep(.60,.91,streak*.86+rip*.14);
                float bottom=smoothstep(.68,1.0,i.uv.y)*.23;
                float3 col=lerp(_DeepColor.rgb,_LightColor.rgb,saturate(.25+streak*.78));
                col=lerp(col,_FoamColor.rgb,saturate(shine*_FoamAmount+bottom*_FoamAmount));
                col+=_LightColor.rgb*(.08+.08*shine);
                float edge=smoothstep(0.0,.11,i.uv.x)*(1.0-smoothstep(.89,1.0,i.uv.x));
                float alpha=_Opacity*(.70+.30*streak)*(1.0-_EdgeSoftness+_EdgeSoftness*edge);
                alpha=saturate(alpha+shine*.15);
                return half4(col,alpha);
            }
            ENDHLSL
        }
    }
    // The same asset also runs in Built-in Render Pipeline, no Shader Graph dependency.
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 200
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _FlowTex;
            float4 _DeepColor,_LightColor,_FoamColor;
            float _Speed,_TilingX,_TilingY,_Opacity,_FoamAmount,_WaveStrength,_EdgeSoftness;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            v2f vert(appdata v)
            {
                v2f o;
                float flutter=sin(v.uv.y*41.0+_Time.y*7.7+v.uv.x*14.0)*0.012;
                flutter+=cos(v.uv.y*76.0-_Time.y*5.2-v.uv.x*21.0)*0.006;
                v.vertex.z+=_WaveStrength*flutter;
                o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float t=_Time.y*_Speed;
                float sideWarp=.035*sin(i.uv.y*26+t*3.7)+.012*sin(i.uv.y*53-t*2.1);
                float2 uva=float2((i.uv.x+sideWarp)*_TilingX,i.uv.y*_TilingY-t);
                float2 uvb=float2(i.uv.x*_TilingX*1.71+.21,i.uv.y*_TilingY*.73-t*1.42);
                float a=tex2D(_FlowTex,uva).r;
                float b=tex2D(_FlowTex,uvb).g;
                float rip=sin(i.uv.x*82+i.uv.y*16+t*16)*.5+.5;
                float streak=saturate(a*.65+b*.35);
                float shine=smoothstep(.60,.91,streak*.86+rip*.14);
                float bottom=smoothstep(.68,1,i.uv.y)*.23;
                float3 col=lerp(_DeepColor.rgb,_LightColor.rgb,saturate(.25+streak*.78));
                col=lerp(col,_FoamColor.rgb,saturate(shine*_FoamAmount+bottom*_FoamAmount));
                col+=_LightColor.rgb*(.08+.08*shine);
                float edge=smoothstep(0,.11,i.uv.x)*(1-smoothstep(.89,1,i.uv.x));
                float alpha=_Opacity*(.7+.3*streak)*(1-_EdgeSoftness+_EdgeSoftness*edge);
                return fixed4(col,saturate(alpha+shine*.15));
            }
            ENDCG
        }
    }
    Fallback Off
}
