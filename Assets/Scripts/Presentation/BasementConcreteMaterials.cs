using System;
using UnityEngine;

namespace AfterTheKnock
{
    /// <summary>Original CC0 cast concrete from Poly Haven, with its physical 1.8m tile scale.</summary>
    public static class BasementConcreteMaterials
    {
        public const string ResourcePath = "Art/BunkerSurfaces/concrete_wall_009/";

        public static Material Create()
        {
            return Create(new Color(.88f,.88f,.86f),1f/1.8f);
        }

        public static Material Create(Color tint,float worldCyclesPerMetre=1f/1.8f)
        {
            var shader=Resources.Load<Shader>("Shaders/WorldPBR");
            if(shader==null)throw new InvalidOperationException("Missing world PBR shader");
            var material=new Material(shader){name="Poly Haven / concrete_wall_009 (cast concrete)"};
            material.SetColor("_Color",tint);
            material.SetFloat("_WorldScale",Mathf.Clamp(worldCyclesPerMetre,.05f,8f));
            material.SetFloat("_NormalStrength",.24f);
            material.SetFloat("_RoughnessScale",1.08f);
            material.SetFloat("_OcclusionStrength",.48f);
            material.SetFloat("_AlbedoDetailStrength",1f);
            material.SetFloat("_Metallic",0f);
            material.SetTexture("_MainTex",Map("Diffuse"));
            material.SetTexture("_BumpMap",Map("nor_gl"));
            material.SetTexture("_RoughnessMap",Map("Rough"));
            material.SetTexture("_OcclusionMap",Map("AO"));
            return material;
        }

        static Texture2D Map(string map)
        {
            var texture=Resources.Load<Texture2D>(ResourcePath+map);
            if(texture==null)throw new InvalidOperationException("Missing cast concrete texture: "+map);
            return texture;
        }
    }
}
