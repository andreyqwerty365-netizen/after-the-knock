Shader "AfterTheKnock/Menu atmosphere"
{
    Properties { _MainTex("Scene",2D)="white"{} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;float4 _MainTex_TexelSize;float _Clock,_Brightness,_Grain;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            fixed4 frag(v2f_img i):SV_Target
            {
                float2 p=i.uv-.5;float2 uv=.5+p*(1+dot(p,p)*.025);
                float3 color=tex2D(_MainTex,uv).rgb;
                float2 offset=_MainTex_TexelSize.xy*8;
                float3 glow=(tex2D(_MainTex,uv+offset).rgb+tex2D(_MainTex,uv-offset).rgb+tex2D(_MainTex,uv+float2(offset.x,-offset.y)).rgb+tex2D(_MainTex,uv+float2(-offset.x,offset.y)).rgb)*.25;
                color+=max(0,glow-.7)*.18;
                float depth=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,i.uv));
                float haze=smoothstep(4,16,depth)*.14*(1-smoothstep(17,22,depth));
                color=lerp(color,float3(.035,.048,.055),haze);
                color*=float3(.99,1.01,1.04)*_Brightness;
                color=color/(1+color*.24);
                float edge=smoothstep(.12,.65,dot(p,p));color*=1-edge*.48;
                float grain=frac(sin(dot(i.uv*_ScreenParams.xy,float2(12.9898,78.233))+floor(_Clock*18))*43758.5453)-.5;
                color+=grain*.035*_Grain;return float4(max(0,color),1);
            }
            ENDCG
        }
    }
}
