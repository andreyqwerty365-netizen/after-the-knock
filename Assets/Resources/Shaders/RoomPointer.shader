Shader "AfterTheKnock/Room pointer"
{
    Properties { _MainTex("Portrait",2D)="white"{} }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Pass { ColorMask 0 ZWrite Off }
    }
}
