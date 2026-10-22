Shader "AfterTheKnock/RoomMirror"
{
    Properties { _ReflectionTex ("Room reflection",2D)="black" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _ReflectionTex;
            struct appdata { float4 vertex:POSITION; };
            struct v2f { float4 vertex:SV_POSITION; float4 screen:TEXCOORD0; };
            v2f vert(appdata v) { v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.screen=ComputeScreenPos(o.vertex);return o; }
            fixed4 frag(v2f i):SV_Target { fixed3 c=tex2Dproj(_ReflectionTex,UNITY_PROJ_COORD(i.screen)).rgb;return fixed4(c*fixed3(.97,.98,.96),1); }
            ENDCG
        }
    }
    Fallback Off
}
