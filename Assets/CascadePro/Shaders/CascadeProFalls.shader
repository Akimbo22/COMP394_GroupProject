Shader "CascadePro/CinematicFalls"
{
    Properties
    {
        _FlowTex ("Directional Flow Field", 2D) = "gray" {}
        _BreakTex ("Foam Breakup", 2D) = "gray" {}
        _NormalTex ("Flow Surface Normals", 2D) = "bump" {}
        _WaterColor ("Water Shadow Tint", Color) = (0.08,0.15,0.17,1)
        _TranslucentColor ("Water Light Tint", Color) = (0.32,0.39,0.38,1)
        _FoamColor ("Whitewater", Color) = (0.85,0.89,0.86,1)
        _FlowSpeed ("Fall Speed", Range(0.1,8)) = 2.0
        _Opacity ("Opacity", Range(0,1)) = 0.77
        _FoamIntensity ("Foam Intensity", Range(0,2)) = 0.75
        _WaveHeight ("Surface Flutter", Range(0,0.2)) = 0.045
        _UVScaleX ("Horizontal Tiling", Range(.2,20)) = 2.6
        _UVScaleY ("Vertical Tiling", Range(.2,20)) = 4.8
        _ImpactFoam ("Base Whitewater", Range(0,2)) = 0.6
        _EdgeFade ("Soft Edge", Range(0,1)) = 0.55
        _Gloss ("Specular Brightness", Range(0,2)) = 0.75
        _Phase ("Flow Phase", Range(0,10)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 pos:POSITION; float2 uv:TEXCOORD0; float3 normal:NORMAL; };
            struct Varyings { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 geoNormal:TEXCOORD2; };
            TEXTURE2D(_FlowTex);SAMPLER(sampler_FlowTex);
            TEXTURE2D(_BreakTex);SAMPLER(sampler_BreakTex);
            TEXTURE2D(_NormalTex);SAMPLER(sampler_NormalTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _WaterColor,_TranslucentColor,_FoamColor;
            float _FlowSpeed,_Opacity,_FoamIntensity,_WaveHeight,_UVScaleX,_UVScaleY,_ImpactFoam,_EdgeFade,_Gloss,_Phase;
            CBUFFER_END
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p=v.pos.xyz;
                float t=_Time.y;
                float rip=sin(v.uv.y*46.2+v.uv.x*23.1-t*13.0+_Phase);
                rip+=.43*sin(v.uv.y*91-v.uv.x*37-t*20.4+_Phase*2.2);
                p.z+= _WaveHeight*rip;
                o.clip=TransformObjectToHClip(p);
                o.world=TransformObjectToWorld(p);
                o.geoNormal=TransformObjectToWorldNormal(v.normal);
                o.uv=v.uv;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float t=_Time.y*_FlowSpeed;
                float2 warped=float2(i.uv.x+.018*sin(i.uv.y*32+_Phase+t*.71),i.uv.y);
                float2 a=float2(warped.x*_UVScaleX,warped.y*_UVScaleY-t+_Phase);
                float2 b=float2(warped.x*_UVScaleX*1.91+.27,warped.y*_UVScaleY*.76-t*1.51-_Phase);
                float2 c=float2(i.uv.x*_UVScaleX*.83+.25,i.uv.y*_UVScaleY*1.33-t*.68);
                float4 flow1=SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,a);
                float4 flow2=SAMPLE_TEXTURE2D(_FlowTex,sampler_FlowTex,b);
                float4 brk=SAMPLE_TEXTURE2D(_BreakTex,sampler_BreakTex,c);
                float2 n1=SAMPLE_TEXTURE2D(_NormalTex,sampler_NormalTex,a*.65).rg*2-1;
                float2 n2=SAMPLE_TEXTURE2D(_NormalTex,sampler_NormalTex,b*.84).rg*2-1;
                float grad=saturate(flow1.r*.57+flow2.r*.28+brk.g*.15);
                float crests=smoothstep(.57,.88,grad+brk.r*.22);
                float turbulence=smoothstep(.57,.91,flow2.g*.51+brk.r*.52);
                float splashFade=smoothstep(.68,1.03,i.uv.y);
                float foam=saturate((_FoamIntensity*(crests*.8+turbulence*.68)+_ImpactFoam*splashFade*(.36+.64*brk.r))* .80);
                float2 xy=(n1*.68+n2*.42)*float2(.88,.55);
                float3 N=normalize(float3(xy.x,xy.y,1.0));
                float3 geom=normalize(i.geoNormal);
                if(geom.z<0) geom=-geom;
                float3 wsN=normalize(geom + float3(N.xy*.63,0));
                float3 V=normalize(GetCameraPositionWS()-i.world);
                float3 L=normalize(float3(-.29,.79,.56));
                float fresnel=pow(1-saturate(dot(wsN,V)),4);
                float spark=pow(saturate(dot(reflect(-L,wsN),V)),95)*_Gloss;
                float flashes=pow(saturate(dot(reflect(-L,normalize(wsN+float3(.14*sin(t*8+i.uv.y*32),.04,0))),V)),140)*.36*_Gloss;
                float3 base=lerp(_WaterColor.rgb,_TranslucentColor.rgb,saturate(.22+grad*.67));
                base*=.72+.28*saturate(dot(wsN,L)) +fresnel*.30;
                base+=float3(.76,.84,.82)*(spark*.68+flashes*.33);
                float3 color=lerp(base,_FoamColor.rgb,foam);
                float edge=smoothstep(0,.075,i.uv.x)*(1-smoothstep(.925,1,i.uv.x));
                float alpha=_Opacity*(.64+grad*.23+foam*.2);
                alpha*=lerp(1,edge,_EdgeFade);
                alpha=saturate(alpha+fresnel*.12);
                return half4(color,alpha);
            }
            ENDHLSL
        }
    }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _FlowTex,_BreakTex,_NormalTex;
            float4 _WaterColor,_TranslucentColor,_FoamColor;
            float _FlowSpeed,_Opacity,_FoamIntensity,_WaveHeight,_UVScaleX,_UVScaleY,_ImpactFoam,_EdgeFade,_Gloss,_Phase;
            struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;float3 normal:NORMAL;};
            struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;float3 n:TEXCOORD2;};
            v2f vert(appdata v)
            {
                v2f o;
                float rip=sin(v.uv.y*46.2+v.uv.x*23.1-_Time.y*13+_Phase)+.43*sin(v.uv.y*91-v.uv.x*37-_Time.y*20.4+_Phase*2.2);
                v.vertex.z+=_WaveHeight*rip;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.uv=v.uv;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float t=_Time.y*_FlowSpeed;
                float2 warped=float2(i.uv.x+.018*sin(i.uv.y*32+_Phase+t*.71),i.uv.y);
                float2 a=float2(warped.x*_UVScaleX,warped.y*_UVScaleY-t+_Phase);
                float2 b=float2(warped.x*_UVScaleX*1.91+.27,warped.y*_UVScaleY*.76-t*1.51-_Phase);
                float2 c=float2(i.uv.x*_UVScaleX*.83+.25,i.uv.y*_UVScaleY*1.33-t*.68);
                float4 flow1=tex2D(_FlowTex,a),flow2=tex2D(_FlowTex,b),brk=tex2D(_BreakTex,c);
                float2 n1=tex2D(_NormalTex,a*.65).rg*2-1;
                float2 n2=tex2D(_NormalTex,b*.84).rg*2-1;
                float grad=saturate(flow1.r*.57+flow2.r*.28+brk.g*.15);
                float crests=smoothstep(.57,.88,grad+brk.r*.22);
                float turbulence=smoothstep(.57,.91,flow2.g*.51+brk.r*.52);
                float splashFade=smoothstep(.68,1.03,i.uv.y);
                float foam=saturate((_FoamIntensity*(crests*.8+turbulence*.68)+_ImpactFoam*splashFade*(.36+.64*brk.r))*.80);
                float2 xy=(n1*.68+n2*.42)*float2(.88,.55);
                float3 geom=normalize(i.n);if(geom.z<0)geom=-geom;
                float3 wsN=normalize(geom+float3(xy*.63,0));
                float3 V=normalize(_WorldSpaceCameraPos-i.world),L=normalize(float3(-.29,.79,.56));
                float fresnel=pow(1-saturate(dot(wsN,V)),4);
                float spark=pow(saturate(dot(reflect(-L,wsN),V)),95)*_Gloss;
                float flashes=pow(saturate(dot(reflect(-L,normalize(wsN+float3(.14*sin(t*8+i.uv.y*32),.04,0))),V)),140)*.36*_Gloss;
                float3 base=lerp(_WaterColor.rgb,_TranslucentColor.rgb,saturate(.22+grad*.67));
                base*=.72+.28*saturate(dot(wsN,L))+fresnel*.30;
                base+=float3(.76,.84,.82)*(spark*.68+flashes*.33);
                float3 color=lerp(base,_FoamColor.rgb,foam);
                float edge=smoothstep(0,.075,i.uv.x)*(1-smoothstep(.925,1,i.uv.x));
                float alpha=_Opacity*(.64+grad*.23+foam*.2);
                alpha*=lerp(1,edge,_EdgeFade);
                return fixed4(color,saturate(alpha+fresnel*.12));
            }
            ENDCG
        }
    }
    Fallback Off
}
