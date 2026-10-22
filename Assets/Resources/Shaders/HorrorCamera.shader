// Upgrade NOTE: replaced '_CameraToWorld' with '_LensCameraToWorld'

Shader "AfterTheKnock/HorrorCamera"
{
    Properties { _MainTex ("Camera", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _CameraDepthNormalsTexture, _GeometryTex, _SoftTex, _BloomTex;
        UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        float4 _MainTex_TexelSize;
        float _Strength, _Darkness, _DarkDistance, _Clock, _FarClip, _RetroAmount;
        float _Grade, _Grain, _Vignette, _Blur, _Distortion;
        float4 _PixelGrid;
        float4x4 _InverseProjection, _Projection, _LensCameraToWorld;
        float4 _LightPositions[4], _LightProperties[4];
        float2 DepthUV(float2 uv)
        {
            #if UNITY_UV_STARTS_AT_TOP
            if (_MainTex_TexelSize.y < 0) uv.y=1-uv.y;
            #endif
            return uv;
        }
        float EyeDepth(float2 uv) {return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,DepthUV(uv)));}
        float3 ViewPosition(float2 uv,float depth)
        {
            float4 ray=mul(_InverseProjection,float4(DepthUV(uv)*2-1,1,1));
            float3 p=ray.xyz/ray.w;
            return p*(depth/max(.0001,-p.z));
        }
        float3 ViewNormal(float2 uv)
        {float depth;float3 normal;DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture,DepthUV(uv)),depth,normal);return normalize(normal);}
        float2 ProjectUV(float3 p)
        {float4 clip=mul(_Projection,float4(p,1));return DepthUV(clip.xy/clip.w*.5+.5);}
        float Noise(float2 p){return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453);}
        float Luma(float3 c){return dot(c,float3(.2126,.7152,.0722));}
        float OrderedDither(float2 cell)
        {
            // A stable four-by-four Bayer threshold, evaluated per logical pixel rather than per frame.
            float2 low=fmod(floor(cell),2),high=fmod(floor(cell*.5),2);
            float a=2*low.x+3*low.y-4*low.x*low.y;
            float b=2*high.x+3*high.y-4*high.x*high.y;
            return (4*a+b+.5)/16-.5;
        }
        float4 Geometry(v2f_img i):SV_Target
        {
            // Opaque surfaces own their occlusion and reflection materials. Screen-space
            // ray guesses on depth discontinuities painted neighboring objects onto walls.
            return float4(0,0,0,1);
        }
        float4 Blur(float2 uv,float2 axis)
        {
            float4 color=tex2D(_MainTex,uv)*.227027;
            color+=(tex2D(_MainTex,uv+axis*1.384615)+tex2D(_MainTex,uv-axis*1.384615))*.316216;
            color+=(tex2D(_MainTex,uv+axis*3.230769)+tex2D(_MainTex,uv-axis*3.230769))*.070270;
            return color;
        }
        float4 Horizontal(v2f_img i):SV_Target{return Blur(i.uv,float2(abs(_MainTex_TexelSize.x),0));}
        float4 Vertical(v2f_img i):SV_Target{return Blur(i.uv,float2(0,abs(_MainTex_TexelSize.y)));}
        float4 Bloom(v2f_img i):SV_Target
        {float3 c=tex2D(_MainTex,i.uv).rgb;float l=Luma(c);return float4(c*max(0,l-.68)/max(.001,l),1);}
        float4 Composite(v2f_img i):SV_Target
        {
            float2 center=i.uv-.5;float radius=dot(center,center);
            float2 uv=.5+center*(1+radius*.28*_Distortion);
            float2 aberration=center*radius*.020*_Distortion;
            float3 color=tex2D(_MainTex,uv).rgb;
            color.r=tex2D(_MainTex,uv+aberration).r;color.b=tex2D(_MainTex,uv-aberration).b;
            float depth=EyeDepth(uv);float distance=length(ViewPosition(uv,depth));
            float focus=clamp(EyeDepth(float2(.5,.5)),1.6,5.5);
            float defocus=saturate(abs(depth-focus)/max(focus,1.0)-.45)*.36*_Blur;
            // A soft, slightly cloudy lens remains at the focal plane; distant focus adds haze.
            // Composition still occurs inside the logical pixel grid before its point upscale.
            float3 softened=tex2D(_SoftTex,uv).rgb;
            float3 glow=tex2D(_BloomTex,uv).rgb;
            // Bound the energy carried out of HDR fixtures while preserving each halo's hue.
            // Ordinary diffuse textures below these soft limits retain the same focus blend.
            softened*=min(1,.90/max(.90,max(softened.r,max(softened.g,softened.b))));
            glow*=min(1,.30/max(.30,max(glow.r,max(glow.g,glow.b))));
            color=lerp(color,softened,saturate(.36*_Blur+defocus));
            color+=glow*.22*_Grade;
            float luminance=Luma(color);
            // Neutral film shoulder preserves skin and warm practical lights, without a teal wash.
            float3 film=saturate((color*(2.51*color+.03))/(color*(2.43*color+.59)+.14));
            color=lerp(color,film,_Grade);
            float shadow=1-smoothstep(.02,.35,luminance);
            color*=lerp(float3(1,1,1),lerp(float3(1.01,1.0,.985),float3(.975,1.005,1.025),shadow),_Grade*.35);
            // Atmospheric fog is camera-local and does not alter authored lighting or RenderSettings.
            float mist=(1-exp(-max(0,distance-1.5)*.012))*_Grade;
            color=lerp(color,float3(.012,.023,.025),mist*.55*(1-_Darkness));
            float pool=0;float3 world=mul(_LensCameraToWorld,float4(ViewPosition(uv,depth),1)).xyz;
            [unroll]for(int light=0;light<4;light++)
            {
                float weight=saturate(1-length(world-_LightPositions[light].xyz)/max(.01,_LightPositions[light].w));
                pool=max(pool,weight*weight*_LightProperties[light].x*_LightProperties[light].y);
            }
            pool*=smoothstep(.007,.10,luminance);
            float closeVisibility=1-smoothstep(.65,_DarkDistance,distance);
            float visibility=lerp(1,max(closeVisibility,pool),_Darkness);
            color*=visibility;
            color*=1-smoothstep(.10,.48,radius)*.35*_Vignette;
            float grain=(Noise(i.uv*_ScreenParams.xy+frac(_Clock*.7)*173.31)-.5)*.020*_Grain;
            // Quantize the perceived display color. Linear-space steps would turn dark
            // channel boundaries into conspicuous colored dots after display conversion.
            if(_RetroAmount>.0001||_Grain>.0001)
            {
                float3 perceptual=max(0,color);
                #ifndef UNITY_COLORSPACE_GAMMA
                perceptual=float3(LinearToGammaSpaceExact(perceptual.r),LinearToGammaSpaceExact(perceptual.g),LinearToGammaSpaceExact(perceptual.b));
                #endif
                // Neutral film grain is added in display space so dark hues do not break into RGB dots.
                perceptual=max(0,perceptual+grain*saturate(Luma(perceptual)*3)*visibility);
                if(_RetroAmount>.0001)
                {float3 palette=floor(perceptual*48+.5+OrderedDither(i.uv*_PixelGrid.xy)*.65)/48;perceptual=lerp(perceptual,palette,_RetroAmount*.48);}
                #ifndef UNITY_COLORSPACE_GAMMA
                color=float3(GammaToLinearSpaceExact(perceptual.r),GammaToLinearSpaceExact(perceptual.g),GammaToLinearSpaceExact(perceptual.b));
                #else
                color=perceptual;
                #endif
            }
            if(any(uv<0)||any(uv>1))color=0;
            return float4(max(0,color),1);
        }
        ENDCG
        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Geometry
        ENDCG }
        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Horizontal
        ENDCG }
        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Vertical
        ENDCG }
        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Bloom
        ENDCG }
        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Composite
        ENDCG }
    }
    Fallback Off
}

