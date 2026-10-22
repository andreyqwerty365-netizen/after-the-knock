Shader "AfterTheKnock/World PBR"
{
    Properties
    {
        _Color ("Surface tint", Color) = (1,1,1,1)
        _MainTex ("Poly Haven diffuse", 2D) = "white" {}
        _BumpMap ("Poly Haven normal", 2D) = "bump" {}
        _RoughnessMap ("Poly Haven roughness", 2D) = "white" {}
        _OcclusionMap ("Poly Haven occlusion", 2D) = "white" {}
        _WorldScale ("Texture cycles per metre", Float) = 1
        _TileRotation ("Rotate texture 90 degrees", Range(0,1)) = 0
        _NormalStrength ("Normal strength", Range(0,2)) = 0.65
        _Metallic ("Exposed metal fraction", Range(0,1)) = 0
        _RoughnessScale ("Roughness scale", Range(0,2)) = 1
        _OcclusionStrength ("Occlusion strength", Range(0,1)) = 0.72
        _AlbedoDetailStrength ("Painted surface variation", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 250
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        #include "UnityCG.cginc"
        sampler2D _MainTex,_BumpMap,_RoughnessMap,_OcclusionMap;
        fixed4 _Color;
        float _WorldScale,_NormalStrength,_Metallic,_RoughnessScale,_OcclusionStrength,_TileRotation,_AlbedoDetailStrength;
        struct Input { float3 worldPos; float3 worldNormal; INTERNAL_DATA };
        fixed4 TriplanarColor(sampler2D tex,float2 x,float2 y,float2 z,float3 weights)
        { return tex2D(tex,x)*weights.x+tex2D(tex,y)*weights.y+tex2D(tex,z)*weights.z; }
        void surf(Input input,inout SurfaceOutputStandard output)
        {
            float3 normal=normalize(WorldNormalVector(input,float3(0,0,1)));
            float3 weights=pow(abs(normal),4);weights/=max(dot(weights,float3(1,1,1)),.0001);
            float3 position=input.worldPos*_WorldScale;
            float3 axisSign=float3(normal.x<0?-1:1,normal.y<0?-1:1,normal.z<0?-1:1);
            float2 uvX=position.zy*float2(axisSign.x,1);
            float2 uvY=position.xz*float2(axisSign.y,1);
            float2 uvZ=position.xy*float2(-axisSign.z,1);
            uvX=lerp(uvX,float2(-uvX.y,uvX.x),_TileRotation);
            uvY=lerp(uvY,float2(-uvY.y,uvY.x),_TileRotation);
            uvZ=lerp(uvZ,float2(-uvZ.y,uvZ.x),_TileRotation);
            float3 nx=UnpackNormal(tex2D(_BumpMap,uvX));nx.xy*=_NormalStrength;
            float3 ny=UnpackNormal(tex2D(_BumpMap,uvY));ny.xy*=_NormalStrength;
            float3 nz=UnpackNormal(tex2D(_BumpMap,uvZ));nz.xy*=_NormalStrength;
            nx.xy=lerp(nx.xy,float2(nx.y,-nx.x),_TileRotation);
            ny.xy=lerp(ny.xy,float2(ny.y,-ny.x),_TileRotation);
            nz.xy=lerp(nz.xy,float2(nz.y,-nz.x),_TileRotation);
            // Blend perturbations around the geometric normal so smooth cylinders retain their shape.
            float3 worldX=float3(nx.z*normal.x,nx.y+normal.y,nx.x*axisSign.x+normal.z);
            float3 worldY=float3(ny.x*axisSign.y+normal.x,ny.z*normal.y,ny.y+normal.z);
            float3 worldZ=float3(-nz.x*axisSign.z+normal.x,nz.y+normal.y,nz.z*normal.z);
            float3 worldMapped=normalize(worldX*weights.x+worldY*weights.y+worldZ*weights.z);
            float3 tangent=normalize(WorldNormalVector(input,float3(1,0,0)));
            float3 bitangent=normalize(WorldNormalVector(input,float3(0,1,0)));
            output.Normal=normalize(float3(dot(worldMapped,tangent),dot(worldMapped,bitangent),dot(worldMapped,normal)));
            output.Albedo=lerp(float3(1,1,1),TriplanarColor(_MainTex,uvX,uvY,uvZ,weights).rgb,_AlbedoDetailStrength)*_Color.rgb;
            float roughness=saturate(TriplanarColor(_RoughnessMap,uvX,uvY,uvZ,weights).r*_RoughnessScale);
            output.Smoothness=1-roughness;
            output.Occlusion=lerp(1,TriplanarColor(_OcclusionMap,uvX,uvY,uvZ,weights).r,_OcclusionStrength);
            output.Metallic=_Metallic;
            output.Alpha=1;
        }
        ENDCG
    }
    FallBack "Standard"
}
