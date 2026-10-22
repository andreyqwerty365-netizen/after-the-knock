using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AfterTheKnock.EditorTools
{
    /// <summary>Import an optimized original Artec3D CC BY 4.0 scan, not a generated model.</summary>
    public static class ArtecWaterPumpImport
    {
        const string Source="Assets/ReadyEnvironmentModels/artec_water_pump/water_pump_100k.obj";
        const string Destination="Assets/Resources/Environment/ArtecWaterPump";
        public static void Prepare()
        {
            Directory.CreateDirectory(Destination);ArtecMetalTextureImport.Prepare();AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var importer=AssetImporter.GetAtPath(Source) as ModelImporter;
            if(importer==null)throw new InvalidOperationException("Missing optimized original Artec water pump OBJ.");
            importer.globalScale=1;importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;
            importer.importNormals=ModelImporterNormals.Calculate;importer.normalSmoothingAngle=65;
            importer.importTangents=ModelImporterTangents.CalculateMikk;importer.addCollider=false;importer.isReadable=true;
            importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.SaveAndReimport();
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            if(source==null)throw new InvalidOperationException("Could not import original Artec scan.");
            var metal=ArtecMetalMaterials.Create();
            metal.name="Artec scan — CC0 photographed worn metal";metal.SetFloat("_Metallic",.67f);metal.SetFloat("_NormalStrength",.15f);
            var materialPath=Destination+"/WornMetal.mat";var saved=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(saved==null)AssetDatabase.CreateAsset(metal,materialPath);
            else{EditorUtility.CopySerialized(metal,saved);UnityEngine.Object.DestroyImmediate(metal);metal=saved;}
            var root=new GameObject("Water pump by Artec3D — optimized original CC BY 4.0 scan");
            try
            {
                var art=UnityEngine.Object.Instantiate(source,root.transform,false);art.name="Original scanned pump geometry";
                var renderers=art.GetComponentsInChildren<Renderer>();
                if(renderers.Length==0)throw new InvalidOperationException("Original scan has no rendered mesh.");
                var bounds=BoundsOf(art);art.transform.localScale*=.55f/bounds.size.x;
                bounds=BoundsOf(art);art.transform.position+=new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z);
                foreach(var renderer in renderers)renderer.sharedMaterials=Enumerable.Repeat(metal,Mathf.Max(1,renderer.sharedMaterials.Length)).ToArray();
                PrefabUtility.SaveAsPrefabAsset(root,Destination+"/WaterPump.prefab");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
            File.Copy("docs/source-assets/artec-water-pump/ATTRIBUTION.txt",Destination+"/ATTRIBUTION.txt",true);
            File.Copy("docs/source-assets/artec-water-pump/license.txt",Destination+"/LICENSE.txt",true);
            File.Copy("docs/ARTEC_WATER_PUMP.json",Destination+"/provenance.json",true);
            File.Copy("docs/artec-metal-provenance.json",Destination+"/metal-provenance.json",true);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);AssetDatabase.SaveAssets();
            Debug.Log("ARTEC_WATER_PUMP_IMPORTED: optimized original scan, 100000 triangles, licensed worn-metal PBR");
        }
        static Bounds BoundsOf(GameObject root)
        {
            var renderers=root.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;
            foreach(var renderer in renderers.Skip(1))bounds.Encapsulate(renderer.bounds);return bounds;
        }
        public static void Run()
        {
            try{Prepare();ReadyEnvironmentPropsSmoke.Check();EditorApplication.Exit(0);}
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
