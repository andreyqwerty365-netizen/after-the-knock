using System;
using UnityEngine;
namespace AfterTheKnock
{
    /// <summary>Original photographed CC0 green_metal_rust 4K maps, separate from general room surfaces.</summary>
    public static class ArtecMetalMaterials
    {
        public static Material Create(){return Create(new Color(.76f,.79f,.76f),3f);}
        public static Material Create(Color tint,float worldCyclesPerMetre=3f)
        {
            var metal=ShelterSurfaceMaterials.Create("metal",tint,worldCyclesPerMetre);
            metal.name="CC0 photographed worn steel 4K / Rob Tuytel";
            metal.SetTexture("_MainTex",Map("Diffuse"));metal.SetTexture("_BumpMap",Map("nor_gl"));
            metal.SetTexture("_RoughnessMap",Map("Rough"));metal.SetTexture("_OcclusionMap",Map("AO"));
            metal.SetFloat("_Metallic",.67f);metal.SetFloat("_NormalStrength",.15f);return metal;
        }
        static Texture2D Map(string map)
        {
            var texture=Resources.Load<Texture2D>("Art/PumpMetal/green_metal_rust/"+map);
            if(texture==null)throw new InvalidOperationException("Missing original photographed 4K metal map: "+map);
            return texture;
        }
    }
}
