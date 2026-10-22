Shader "AfterTheKnock/CandleFlame"
{
    Properties
    {
        _MainTex("Original flame silhouette", 2D) = "white" {}
        _Color("Warm flame", Color) = (1, .84, .45, 1)
        _EmissionColor("Glow", Color) = (1.8, 1.7, 1.3, 1)
        _Sway("Flame movement in meters", Float) = .0015
        _Phase("Individual flame phase", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST, _Color, _EmissionColor;
            float _Sway, _Phase;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; UNITY_FOG_COORDS(1) float flicker:TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                float t = _Time.y * 7.1 + _Phase;
                float4 world = mul(unity_ObjectToWorld, v.vertex);
                world.x += sin(t + v.uv.y * 2.3) * _Sway;
                world.z += cos(t * .73 + v.uv.y) * _Sway * .45;
                o.vertex = mul(UNITY_MATRIX_VP, world);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.flicker = .94 + .045 * sin(t) + .025 * sin(t * 1.73);
                UNITY_TRANSFER_FOG(o, o.vertex);
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 flame = tex2D(_MainTex, i.uv);
                float luminance = max(flame.r, max(flame.g, flame.b));
                // Gold at the edge, pale yellow at the hot center; no red emissive rim.
                float3 warm = lerp(float3(1, .69, .27), float3(1, .97, .82), saturate(luminance * 1.35));
                fixed4 color = fixed4(warm * _Color.rgb * _EmissionColor.rgb * i.flicker, flame.a * _Color.a);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
}
