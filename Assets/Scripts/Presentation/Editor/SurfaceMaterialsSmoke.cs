#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace AfterTheKnock
{
    public static class SurfaceMaterialsSmoke
    {
        static void Need(bool condition,string label){if(!condition)throw new InvalidOperationException("SURFACE_FAIL: "+label);}
        public static void Run()
        {
            try
            {
                SurfaceTextureImport.ConfigureAll();
                var factory=typeof(ShelterView).Assembly.GetType("AfterTheKnock.ShelterSurfaceMaterials");Need(factory!=null,"actual PBR surface factory required");
                var create=factory.GetMethod("Create",BindingFlags.Public|BindingFlags.Static);Need(create!=null,"public material creation");
                foreach(string key in new[]{"tile","plaster","concrete","wood","metal"})
                {
                    var material=(Material)create.Invoke(null,new object[]{key,Color.white,1.0f});
                    Need(material!=null&&material.shader.name=="AfterTheKnock/World PBR","world-space surface shader "+key);
                    Need(material.shader.isSupported,"surface shader supported "+key);
                    Need(!ShaderUtil.ShaderHasError(material.shader),"PBR shader compiles without fallback errors "+key);
                    foreach(string map in new[]{"_MainTex","_BumpMap","_RoughnessMap","_OcclusionMap"})Need(material.GetTexture(map)!=null,"real downloaded PBR map "+key+" "+map);
                    Need(material.GetTexture("_MainTex").width>=1024,"at least 1k color map "+key);
                    Need(material.GetFloat("_WorldScale")==1f,"world-space sampling density independent of object scale "+key);
                    Need(material.GetFloat("_TileRotation")== (key=="tile"?1:0),"horizontal ceramic orientation preserves other texture directions "+key);
                    var normalPath=AssetDatabase.GetAssetPath(material.GetTexture("_BumpMap"));var normalImporter=(TextureImporter)AssetImporter.GetAtPath(normalPath);Need(normalImporter.textureType==TextureImporterType.NormalMap,"normal map import "+key);
                    var roughnessPath=AssetDatabase.GetAssetPath(material.GetTexture("_RoughnessMap"));Need(!((TextureImporter)AssetImporter.GetAtPath(roughnessPath)).sRGBTexture,"roughness is linear data "+key);
                    UnityEngine.Object.DestroyImmediate(material);
                }
                Need(System.IO.File.Exists("docs/POLYHAVEN_SOURCES.json"),"source license URLs and hashes retained");
                Debug.Log("SURFACE_MATERIALS_SMOKE_OK: five real Poly Haven PBR sets, world-scale shader, normals and linear roughness");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif
