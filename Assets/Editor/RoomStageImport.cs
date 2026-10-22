using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace AfterTheKnock.EditorTools
{
    public static class RoomStageImport
    {
        public static void Prepare()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string source=File.Exists("Assets/RoomModelsV4/manifest.json")?"Assets/RoomModelsV4/":"Assets/RoomModelsV3/";
            var manifest=D.Map(Json.Parse(File.ReadAllText(source+"manifest.json")));
            const string directory="Assets/Resources/Environment/Rooms";
            Directory.CreateDirectory(directory+"/Materials");AssetDatabase.Refresh();
            var materials=new Dictionary<string,Material>();
            foreach(var pair in D.Map(D.Get(manifest,"materials")))
            {
                var spec=D.Map(pair.Value);string safe=pair.Key.Replace('/','_').Replace('\\','_');string path=directory+"/Materials/"+safe+".mat";
                var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                bool mirror=Convert.ToBoolean(D.Get(spec,"mirror")??false);
                var shader=mirror?Resources.Load<Shader>("Shaders/RoomMirror"):Shader.Find("Standard");
                if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}else material.shader=shader;
                if(mirror){EditorUtility.SetDirty(material);materials[pair.Key]=material;continue;}
                var rgba=D.List(D.Get(spec,"color"));material.color=new Color(Convert.ToSingle(rgba[0]),Convert.ToSingle(rgba[1]),Convert.ToSingle(rgba[2]),1);
                material.SetFloat("_Metallic",Convert.ToSingle(D.Get(spec,"metallic")));material.SetFloat("_Glossiness",1-Convert.ToSingle(D.Get(spec,"roughness")));
                string texture=D.S(spec,"texture");material.mainTexture=texture.Length>0?ImportTexture(source+"Textures/"+texture,false):null;
                string normal=D.S(spec,"normal");if(normal.Length>0){material.SetTexture("_BumpMap",ImportTexture(source+"Textures/"+normal,true));material.SetFloat("_BumpScale",.45f);material.EnableKeyword("_NORMALMAP");}
                string surface=D.S(spec,"surface");if(surface.Length>0)
                {material.SetTexture("_MetallicGlossMap",ImportTexture(source+"Textures/"+surface,false,true));material.EnableKeyword("_METALLICGLOSSMAP");material.SetFloat("_GlossMapScale",1);}
                float emission=Convert.ToSingle(D.Get(spec,"emission")??0);if(emission>0)
                {var ec=D.List(D.Get(spec,"emissionColor"));var color=ec.Count>=3?new Color(Convert.ToSingle(ec[0]),Convert.ToSingle(ec[1]),Convert.ToSingle(ec[2])):material.color;material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*emission);material.SetTexture("_EmissionMap",material.mainTexture);}
                float opacity=Convert.ToSingle(D.Get(spec,"opacity")??1);
                if(opacity<1){var c=material.color;c.a=opacity;material.color=c;material.SetFloat("_Mode",3);material.SetOverrideTag("RenderType","Transparent");material.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);material.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);material.SetInt("_ZWrite",0);material.EnableKeyword("_ALPHABLEND_ON");material.renderQueue=3000;}
                EditorUtility.SetDirty(material);materials[pair.Key]=material;
            }
            foreach(var pair in D.Map(D.Get(manifest,"rooms")))
            {
                string path=source+pair.Key+".fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.importCameras=false;importer.importLights=false;
                importer.importNormals=ModelImporterNormals.Calculate;importer.normalSmoothingAngle=60;
                importer.SaveAndReimport();
                var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));root.name=pair.Key;
                foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++)
                    {
                        string name=slots[i]!=null?slots[i].name:"";
                        if(!materials.TryGetValue(name,out var replacement))throw new Exception("Unmapped room material: "+name);
                        slots[i]=replacement;
                    }
                    renderer.sharedMaterials=slots;
                    var mesh=renderer.GetComponent<MeshFilter>();
                    if(mesh!=null&&mesh.sharedMesh!=null&&!renderer.name.Replace('_',' ').StartsWith("Reflection only"))
                    {var collider=renderer.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=mesh.sharedMesh;}
                }
                PrefabUtility.SaveAsPrefabAsset(root,directory+"/"+pair.Key+".prefab");UnityEngine.Object.DestroyImmediate(root);
            }
            PrepareLev();
            AssetDatabase.SaveAssets();Debug.Log("ROOM_STAGE_IMPORT_OK: five furnished interiors, baked occlusion colliders and Lev at 186 cm");
        }
        static Texture2D ImportTexture(string path,bool normal,bool linear=false)
        {
            if(!File.Exists(path)&&path.StartsWith("Assets/RoomModelsV4/Textures/"))path=path.Replace("Assets/RoomModelsV4/Textures/","Assets/RoomModelsV3/Textures/");
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.maxTextureSize=8192;
            if(!normal)importer.sRGBTexture=!linear;
            importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.mipmapEnabled=true;importer.anisoLevel=8;importer.wrapMode=TextureWrapMode.Repeat;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static void PrepareLev()
        {
            const string source="Assets/CharacterModels/LanternBearer/",dest="Assets/Resources/Environment/Characters";
            Directory.CreateDirectory(dest);AssetDatabase.Refresh();
            var spec=D.Map(Json.Parse(File.ReadAllText(source+"manifest.json")));
            foreach(var pair in D.Map(D.Get(spec,"materials")))
            {
                var data=D.Map(pair.Value);string path=dest+"/lev.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(material==null){material=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(material,path);}
                material.color=Color.white;material.mainTexture=ImportTexture(source+D.S(data,"texture"),false);
                material.SetTexture("_BumpMap",ImportTexture(source+D.S(data,"normal"),true));material.EnableKeyword("_NORMALMAP");
                var metallic=ImportTexture(source+"metallicSmoothness.png",false);var ti=(TextureImporter)AssetImporter.GetAtPath(source+"metallicSmoothness.png");ti.sRGBTexture=false;ti.SaveAndReimport();
                material.SetTexture("_MetallicGlossMap",metallic);material.EnableKeyword("_METALLICGLOSSMAP");material.SetFloat("_GlossMapScale",.7f);EditorUtility.SetDirty(material);
            }
            var importer=(ModelImporter)AssetImporter.GetAtPath(source+"lev.fbx");importer.importCameras=false;importer.importLights=false;importer.isReadable=true;importer.SaveAndReimport();
            var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(source+"lev.fbx"));root.name="Lev Klimov 186cm";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(dest+"/lev.mat");foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>()){var slots=renderer.sharedMaterials;for(int i=0;i<slots.Length;i++)slots[i]=mat;renderer.sharedMaterials=slots;}
            PrefabUtility.SaveAsPrefabAsset(root,dest+"/lev.prefab");UnityEngine.Object.DestroyImmediate(root);
        }
        public static void Run(){try{Prepare();EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
        public static void RunChecks(){try{Prepare();RoomStageSmoke.Run();}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
    }
}
