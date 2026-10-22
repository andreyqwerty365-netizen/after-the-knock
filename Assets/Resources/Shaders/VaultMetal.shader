Shader "AfterTheKnock/Vault Metal"
{
    Properties
    {
        _Color ("Steel tint", Color) = (0.6,0.62,0.6,1)
        _MainTex ("Worn steel", 2D) = "white" {}
        _RoughnessMap ("Roughness", 2D) = "white" {}
        _OcclusionMap ("Occlusion", 2D) = "white" {}
        _WorldScale ("Texture cycles per metre", Float) = 2
        _Metallic ("Exposed metal fraction", Range(0,1)) = 0.32
        _Glossiness ("Maximum smoothness", Range(0,1)) = 0.37
        _AlbedoDetailStrength ("Surface wear", Range(0,1)) = 0.8
        _OcclusionStrength ("Occlusion strength", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 250
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.0
        sampler2D _MainTex,_RoughnessMap,_OcclusionMap;
        fixed4 _Color;
        float _WorldScale,_Metallic,_Glossiness,_AlbedoDetailStrength,_OcclusionStrength;
        struct Input { float3 localPosition; float3 localNormal; };
        void vert(inout appdata_full vertex,out Input output)
        {
            UNITY_INITIALIZE_OUTPUT(Input,output);
            // Measure along the object's axes in metres, without using its
            // changing world translation or rotation as texture coordinates.
            float3 metresPerAxis=float3(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
            output.localPosition=vertex.vertex.xyz*metresPerAxis;
            output.localNormal=vertex.normal;
        }
        fixed4 SampleSurface(sampler2D map,float3 position,float3 weights)
        { return tex2D(map,position.zy)*weights.x+tex2D(map,position.xz)*weights.y+tex2D(map,position.xy)*weights.z; }
        void surf(Input input,inout SurfaceOutputStandard output)
        {
            float3 weights=pow(abs(normalize(input.localNormal)),4);
            weights/=max(weights.x+weights.y+weights.z,.0001);
            // Imported flat beam faces have degenerate UV tangents. Keep their
            // geometric normal; object-space wear remains attached as the wheel turns.
            float3 position=input.localPosition*_WorldScale;
            output.Albedo=lerp(float3(1,1,1),SampleSurface(_MainTex,position,weights).rgb,_AlbedoDetailStrength)*_Color.rgb;
            output.Smoothness=min(_Glossiness,1-SampleSurface(_RoughnessMap,position,weights).r);
            output.Occlusion=lerp(1,SampleSurface(_OcclusionMap,position,weights).r,_OcclusionStrength);
            output.Metallic=_Metallic;
            output.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}
