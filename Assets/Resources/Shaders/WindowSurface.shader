Shader "AfterTheKnock/UnlitWindow"
{
    Properties { _MainTex ("Window", 2D) = "white" {} _DayTex ("Day exterior",2D)="white" {} _NightTex ("Night exterior",2D)="black" {} _DayBlend ("Day blend",Range(0,1))=1 _Moon ("Moon visible",Range(0,1))=0 _Rain ("Rain on glass",Range(0,1))=0 _Color ("Outdoor tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            sampler2D _MainTex,_DayTex,_NightTex; float4 _MainTex_ST; fixed4 _Color;float _DayBlend,_Moon,_Rain;
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed3 day=tex2D(_DayTex,i.uv).rgb;
                fixed3 night=tex2D(_NightTex,i.uv).rgb;
                // Cloud cover obscures the small lunar disc on nights without moonlight.
                float disc=1-smoothstep(.035,.075,length((i.uv-float2(.784,.836))*float2(1,1.5)));
                night=lerp(night,min(night,fixed3(.012,.018,.024)),disc*(1-_Moon));night*=lerp(.35,.85,_Moon);
                // A cloudy rainy night has the same recognizable house and garden,
                // without the moon photograph's compounded black exposure.
                float grey=dot(day,float3(.2126,.7152,.0722));
                fixed3 rainyNight=lerp(day,grey.xxx,.40)*float3(.28,.36,.45);
                night=lerp(night,rainyNight,_Rain);
                fixed3 exterior=lerp(night,day*lerp(1,.78,_Rain),_DayBlend);
                // Thin staggered trails slide down the glass; the landscape remains
                // readable instead of being replaced by an opaque weather overlay.
                float column=floor(i.uv.x*36);
                float seed=frac(sin(column*127.1)*43758.5453);
                float centre=.18+seed*.64;
                float rainTrail=1-smoothstep(.025,.070,abs(frac(i.uv.x*36)-centre));
                float trail=frac(i.uv.y*2+_Time.y*(.12+seed*.12)+seed);
                rainTrail*=smoothstep(0,.09,trail)*(1-smoothstep(.20,.55,trail));
                exterior+=rainTrail*_Rain*lerp(.032,.06,_DayBlend)*float3(.75,.85,1);
                return fixed4(exterior*_Color.rgb,1);
            }
            ENDCG
        }
    }
    FallBack "Unlit/Texture"
}
