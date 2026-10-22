Shader "AfterTheKnock/DustBeam"
{
    Properties
    {
        _Tint ("Dust tint", Color) = (0.87, 0.84, 0.67, 0.055)
        _Strength ("Shaft strength", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        ZTest LEqual
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            fixed4 _Tint;
            float _Strength;
            v2f vert(appdata input)
            {
                v2f output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                return output;
            }
            fixed4 frag(v2f input) : SV_Target
            {
                float edge = pow(saturate(1 - abs(input.uv.x * 2 - 1)), 2.0);
                float start = smoothstep(0, .045, input.uv.y);
                float finish = pow(saturate(1 - input.uv.y), .7);
                float dust = frac(sin(dot(floor(input.world * 29 + _Time.y * .026), float3(12.9898, 78.233, 37.719))) * 43758.5453);
                float alpha = _Tint.a * _Strength * edge * start * finish * lerp(.78, 1.16, dust);
                return fixed4(_Tint.rgb, alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
