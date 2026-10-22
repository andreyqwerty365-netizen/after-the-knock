Shader "AfterTheKnock/UI Mirror"
{
    Properties
    {
        [PerRendererData] _MainTex ("Mirror scene", 2D) = "white" {}
        _Strain ("Strain", Range(0,1)) = 0
        _Reaction ("Reaction", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            sampler2D _MainTex;float _Strain,_Reaction;
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float2 uv=i.uv;
                float glass=smoothstep(.09,.14,uv.x)*(1-smoothstep(.47,.52,uv.x))*smoothstep(.04,.1,uv.y)*(1-smoothstep(.9,.95,uv.y));
                float amplitude=.0015+_Strain*.004+_Reaction*.01;
                float2 drift=float2(sin(uv.y*32+_Time.y*1.3),cos(uv.x*21+_Time.y*.9))*amplitude*glass;
                fixed4 color=tex2D(_MainTex,saturate(uv+drift));
                fixed3 echo=tex2D(_MainTex,saturate(uv+float2(.016,-.004)*glass)).rgb;
                color.rgb=lerp(color.rgb,echo,_Reaction*.34*glass);
                color.rgb*=1-_Reaction*.13*glass;
                return color*i.color;
            }
            ENDCG
        }
    }
}
