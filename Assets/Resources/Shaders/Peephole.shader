Shader "AfterTheKnock/UI Peephole"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ready porch scene", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Strength ("Optical distortion", Range(0,.3)) = .095
        _EdgeBlur ("Edge blur in texture pixels", Range(0,5)) = 2.2
        _LensAspect ("Lens aspect", Float) = 1
        _SourceAspect ("Original scene aspect", Float) = .666667
        _Frame ("Character framing (scale, UV offset)", Vector) = (1,0,0,0)
        _Viewport ("Lens viewport", Vector) = (.035,.06,.58,.95)
        _EyeOffset ("Eye movement", Vector) = (0,0,0,0)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 world : TEXCOORD1; };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Viewport, _EyeOffset, _ClipRect, _Frame;
            fixed4 _Color;
            float _Strength, _EdgeBlur, _LensAspect, _SourceAspect;
            v2f vert(appdata v)
            {
                v2f o; o.world=v.vertex; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color*_Color; return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 pane=(i.uv-_Viewport.xy)/(_Viewport.zw-_Viewport.xy);
                float2 p=(pane-.5)*2;
                float radius=length(float2(p.x*_LensAspect,p.y));
                float reveal=1-smoothstep(.82,1.015,radius);
                float2 bend=p*(1+_Strength*radius*radius);
                float2 uv=.5+bend*.5;
                // Fill the circular aperture without stretching a portrait source.
                // Keep the face above center; the lower legs sit outside the lens.
                if (_SourceAspect < _LensAspect)
                    uv.y=.63+(uv.y-.5)*_SourceAspect/_LensAspect;
                else
                    uv.x=.5+(uv.x-.5)*_LensAspect/_SourceAspect;
                float inTexture=step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
                // Uniformly sample a wider piece of the fused porch scene for each visitor.
                // This scales the person and the prepared environment together while keeping
                // their original proportions, lamp, doorway, and the circular lens unchanged.
                uv=(uv-.5)*_Frame.x+.5+_Frame.yz;
                uv+=_EyeOffset.xy;
                // At the expanded frame's outer edge, extend the fused scene's own edge pixels
                // instead of drawing a new black seam inside the aperture.
                uv=clamp(uv,0,1);
                float2 blur=_MainTex_TexelSize.xy*_EdgeBlur*smoothstep(.36,.97,radius);
                fixed3 scene=tex2D(_MainTex,uv).rgb*.4;
                scene+=tex2D(_MainTex,uv+float2(blur.x,0)).rgb*.15;
                scene+=tex2D(_MainTex,uv-float2(blur.x,0)).rgb*.15;
                scene+=tex2D(_MainTex,uv+float2(0,blur.y)).rgb*.15;
                scene+=tex2D(_MainTex,uv-float2(0,blur.y)).rgb*.15;
                scene*=reveal*inTexture*(1-.12*radius*radius);
                fixed4 result=fixed4(scene*i.color.rgb,i.color.a);
                #ifdef UNITY_UI_CLIP_RECT
                result.a*=UnityGet2DClipping(i.world.xy,_ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a-.001);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
