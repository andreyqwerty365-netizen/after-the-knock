using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
namespace AfterTheKnock.EditorTools
{
    public static class ReferenceCorridorImport
    {
        const string Destination="Assets/Resources/Environment/ReferenceCorridor";
        public static void Prepare()
        {
            Directory.CreateDirectory(Destination+"/Materials");AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach(string path in Directory.GetFiles("Assets/Resources/Art/Corridor","*",SearchOption.AllDirectories))
            {
                if(!path.EndsWith(".jpg")&&!path.EndsWith(".png"))continue;
                string asset=path.Replace('\\','/');var importer=(TextureImporter)AssetImporter.GetAtPath(asset);
                bool normal=asset.EndsWith("/Normal.jpg");
                importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
                importer.sRGBTexture=!normal&&!asset.EndsWith("/Roughness.jpg")&&!asset.EndsWith("/AO.jpg");
                importer.maxTextureSize=asset.EndsWith("Runner.png")?8192:4096;importer.mipmapEnabled=true;importer.anisoLevel=16;
                importer.wrapMode=asset.EndsWith("Outside.png")?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
                importer.filterMode=FilterMode.Trilinear;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
            var materials=new Dictionary<string,Material>();
            foreach(string key in new[]{"Timber","Floor","Plaster","Iron","Brass","Wax","Flame","Flame core","Glass","Rug"})
            {
                string name="Corridor "+key,path=Destination+"/Materials/"+key+".mat";
                var m=AssetDatabase.LoadAssetAtPath<Material>(path);
                var shader=key=="Timber"||key=="Floor"||key=="Plaster"?Resources.Load<Shader>("Shaders/WorldPBR"):Shader.Find("Standard");
                if(m==null){m=new Material(shader){name=name};AssetDatabase.CreateAsset(m,path);}else m.shader=shader;
                m.color=Color.white;
                if(key=="Timber"||key=="Floor"||key=="Plaster")
                {
                    string prefix="Art/Corridor/"+key+"/";
                    m.SetTexture("_MainTex",Resources.Load<Texture2D>(prefix+"Diffuse"));m.SetTexture("_BumpMap",Resources.Load<Texture2D>(prefix+"Normal"));
                    m.SetTexture("_RoughnessMap",Resources.Load<Texture2D>(prefix+"Roughness"));m.SetTexture("_OcclusionMap",Resources.Load<Texture2D>(prefix+"AO"));
                    m.SetFloat("_WorldScale",key=="Plaster"?.40f:key=="Floor"?.36f:.44f);
                    m.SetFloat("_TileRotation",key=="Floor"?1:0);m.SetFloat("_NormalStrength",key=="Plaster"?.28f:.48f);m.SetFloat("_RoughnessScale",key=="Plaster"?1.1f:.88f);
                    m.SetFloat("_OcclusionStrength",.82f);m.SetFloat("_AlbedoDetailStrength",1);
                    m.color=key=="Plaster"?new Color(.62f,.59f,.53f):key=="Floor"?new Color(.95f,.95f,.95f):new Color(.75f,.80f,.88f);
                }
                else
                {
                    m.SetFloat("_Glossiness",key=="Brass"?.40f:key=="Iron"?.25f:key=="Glass"?.72f:.06f);m.SetFloat("_Metallic",key=="Brass"?.78f:key=="Iron"?.65f:0);
                    if(key=="Brass")m.color=new Color(.37f,.22f,.07f);if(key=="Iron")m.color=new Color(.055f,.036f,.018f);if(key=="Wax")m.color=new Color(.86f,.74f,.49f);
                    if(key.StartsWith("Flame")){m.color=new Color(1,.55f,.15f);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",key=="Flame"?new Color(4.0f,1.15f,.11f):new Color(8f,5.0f,1.6f));}
                    if(key=="Rug"){m.mainTexture=Resources.Load<Texture2D>("Art/Corridor/Runner");m.color=new Color(.72f,.62f,.49f);m.SetFloat("_Glossiness",.02f);}
                    if(key=="Glass")
                    {
                        m.color=new Color(.69f,.61f,.46f,.035f);m.SetFloat("_Mode",3);m.SetOverrideTag("RenderType","Transparent");
                        m.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);m.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);m.SetInt("_ZWrite",0);m.EnableKeyword("_ALPHABLEND_ON");m.renderQueue=3000;
                    }
                }
                EditorUtility.SetDirty(m);materials[name]=m;
            }
            foreach(string key in new[]{"Architecture","Door","Lantern"})
            {
                string path="Assets/CorridorModels/"+key+".fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                importer.importCameras=false;importer.importLights=false;importer.importNormals=ModelImporterNormals.Import;importer.importTangents=ModelImporterTangents.CalculateMikk;
                importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.SaveAndReimport();
                var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));root.name=key;
                foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++){string name=slots[i].name;if(!materials.TryGetValue(name,out var replacement))throw new Exception("Unmapped corridor material "+name);slots[i]=replacement;}
                    renderer.sharedMaterials=slots;
                    string n=renderer.name.Replace('_',' ');
                    if(key=="Architecture"&&(n=="Shell plaster"||n=="Floor collision"||n=="Ceiling planks"||n=="Console table"))renderer.gameObject.AddComponent<MeshCollider>().sharedMesh=renderer.GetComponent<MeshFilter>().sharedMesh;
                    if(key=="Lantern"){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
                }
                PrefabUtility.SaveAsPrefabAsset(root,Destination+"/"+key+".prefab");UnityEngine.Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();Debug.Log("REFERENCE_IMPORT_OK: 4K surfaces, detailed architecture, reusable doors and lanterns");
        }
        public static void Run(){try{Prepare();EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
    }
}
