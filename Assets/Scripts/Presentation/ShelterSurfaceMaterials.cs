using System;
using UnityEngine;
namespace AfterTheKnock
{
    /// <summary>CC0 Poly Haven materials sampled in metres, independent of stretched cube UVs.</summary>
    public static class ShelterSurfaceMaterials
    {
        public static Material Create(string key,Color tint,float worldCyclesPerMetre=1f)
        {
            if(key!="tile"&&key!="plaster"&&key!="concrete"&&key!="wood"&&key!="metal"&&key!="paint"&&key!="woodfloor"&&key!="joinery"&&key!="wallpaper")throw new ArgumentException("Unknown shelter surface: "+key,nameof(key));
            var shader=Resources.Load<Shader>("Shaders/WorldPBR");if(shader==null)throw new InvalidOperationException("Missing world PBR shader");
            var material=new Material(shader){name=key=="wallpaper"?"Domestic botanical wallpaper":"Poly Haven / "+key};material.SetColor("_Color",tint);
            material.SetFloat("_WorldScale",Mathf.Clamp(worldCyclesPerMetre,.05f,8));material.SetFloat("_NormalStrength",key=="wallpaper"?.10f:key=="paint"?.18f:key=="joinery"?.24f:key=="woodfloor"?.36f:key=="tile"?.42f:key=="concrete"?.65f:key=="metal"?.30f:.48f);
            material.SetFloat("_TileRotation",key=="tile"?1:0);
            material.SetFloat("_Metallic",key=="metal"?.48f:0);material.SetFloat("_RoughnessScale",key=="tile"?.94f:key=="metal"?.92f:key=="paint"?1.15f:1);material.SetFloat("_OcclusionStrength",key=="paint"||key=="wallpaper"?.35f:.56f);
            material.SetFloat("_AlbedoDetailStrength",key=="paint"?.22f:key=="plaster"?.78f:1f);
            string mapKey=key=="wallpaper"?"paint":key;
            material.SetTexture("_MainTex",key=="wallpaper"?Resources.Load<Texture2D>("Art/Textures/wallpaper"):Map(key,"Diffuse"));material.SetTexture("_BumpMap",Map(mapKey,"nor_gl"));material.SetTexture("_RoughnessMap",Map(mapKey,"Rough"));material.SetTexture("_OcclusionMap",Map(mapKey,"AO"));return material;
        }
        static Texture2D Map(string key,string map)
        {var texture=Resources.Load<Texture2D>("Art/Surfaces/"+key+"/"+map);if(texture==null)throw new InvalidOperationException("Missing Poly Haven texture: "+key+"/"+map);return texture;}
    }
}
