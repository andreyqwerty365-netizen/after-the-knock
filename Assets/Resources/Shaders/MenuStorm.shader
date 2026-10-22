Shader "AfterTheKnock/Menu storm"
{
    Properties { _Flash("Lightning",Float)=0 _Bolt("Lightning branch",Float)=0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Clock,_Flash,_Bolt;
            struct input { float4 vertex:POSITION;float2 uv:TEXCOORD0; };
            struct output { float4 position:SV_POSITION;float2 uv:TEXCOORD0; };
            output vert(input v){output o;o.position=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float noise(float2 p)
            {
                float2 cell=floor(p),f=frac(p);f=f*f*(3-2*f);
                return lerp(lerp(hash(cell),hash(cell+float2(1,0)),f.x),lerp(hash(cell+float2(0,1)),hash(cell+1),f.x),f.y);
            }
            fixed4 frag(output i):SV_Target
            {
                if(_Bolt>.5)return float4(float3(.37,.49,.68)*_Flash,1);
                float2 uv=i.uv*float2(6,3)+float2(_Clock*.007,0);
                float cloud=noise(uv)*.65+noise(uv*2.3)*.25+noise(uv*5.1)*.10;
                float3 night=float3(.0003,.0005,.0008);
                float3 storm=float3(.030,.043,.065)*cloud*_Flash;
                return float4(night+storm,1);
            }
            ENDCG
        }
    }
    FallBack Off
}
