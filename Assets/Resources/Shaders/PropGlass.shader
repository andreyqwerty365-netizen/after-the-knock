Shader "AfterTheKnock/PropGlass"
{
    Properties { _Color("Glass tint",Color)=(.82,.92,.9,.06) _MainTex("Unused texture",2D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct v2f {float4 position:SV_POSITION;float3 normal:TEXCOORD0;float3 view:TEXCOORD1;};
            v2f vert(appdata_base v){v2f o;o.position=UnityObjectToClipPos(v.vertex);o.normal=UnityObjectToWorldNormal(v.normal);o.view=WorldSpaceViewDir(v.vertex);return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float edge=pow(1-saturate(abs(dot(normalize(i.normal),normalize(i.view)))),5);
                return fixed4(lerp(_Color.rgb,fixed3(1,1,1),edge*.6),saturate(_Color.a+edge*.16));
            }
            ENDCG
        }
    }
    FallBack Off
}
