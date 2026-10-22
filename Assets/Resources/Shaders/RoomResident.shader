Shader "AfterTheKnock/Room resident"
{
    Properties { _MainTex ("Portrait",2D)="white"{} _Color ("Tint",Color)=(1,1,1,1) _Hover ("Hover contour",Float)=0 }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;fixed4 _Color;float4 _MainTex_TexelSize;float _Hover;
            struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
            struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 c=tex2D(_MainTex,i.uv)*_Color;
                if(_Hover>.5&&c.a<.12)
                {
                    float2 d=_MainTex_TexelSize.xy*2;
                    float edge=max(max(tex2D(_MainTex,i.uv+float2(d.x,0)).a,tex2D(_MainTex,i.uv-float2(d.x,0)).a),max(tex2D(_MainTex,i.uv+float2(0,d.y)).a,tex2D(_MainTex,i.uv-float2(0,d.y)).a));
                    if(edge>=.12)return fixed4(1,.79,.42,1);
                }
                clip(c.a-.12);return c;
            }
            ENDCG
        }
    }
}
