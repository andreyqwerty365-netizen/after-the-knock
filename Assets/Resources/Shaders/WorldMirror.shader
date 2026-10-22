Shader "AfterTheKnock/World Mirror"
{
    Properties { _MainTex ("Silvered reflection", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        struct Input { float2 uv_MainTex; };
        void surf(Input input,inout SurfaceOutputStandard output)
        {
            output.Albedo=tex2D(_MainTex,input.uv_MainTex).rgb*.88;
            output.Metallic=.05;output.Smoothness=.65;output.Emission=0;output.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}
