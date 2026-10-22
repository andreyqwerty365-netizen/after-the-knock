Shader "AfterTheKnock/Clock Cutout"
{
    Properties
    {
        _MainTex ("Clock dial", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Transparent silhouette", Range(0,1)) = .1
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows alphatest:_Cutoff addshadow
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        struct Input { float2 uv_MainTex; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 dialColor = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = dialColor.rgb;
            o.Alpha = dialColor.a;
            o.Metallic = 0;
            o.Smoothness = .16;
        }
        ENDCG
    }
    FallBack "Transparent/Cutout/Diffuse"
}
