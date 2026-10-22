Shader "AfterTheKnock/InteractableOutline"
{
    Properties { _Color("Contour",Color)=(.9,.7,.35,.3) _Width("Width",Float)=.012 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Front ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; float _Width;
            struct v2f {float4 position:SV_POSITION;};
            v2f vert(appdata_base v){v2f o;float3 world=mul(unity_ObjectToWorld,v.vertex).xyz+UnityObjectToWorldNormal(v.normal)*_Width;o.position=UnityWorldToClipPos(world);return o;}
            fixed4 frag(v2f i):SV_Target{return _Color;}
            ENDCG
        }
    }
}
