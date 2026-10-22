#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace AfterTheKnock
{
    public static class ReadyMechanicPropsImport
    {
        const string Fuel="Assets/Resources/Environment/FuelTransfer/";
        public static void Build()
        {
            AssetDatabase.Refresh();
            MedicineCabinetAssetImport.Build();
            var paint=Surface(Fuel+"Materials/PolyHavenJerrycan.mat");
            paint.color=Color.white;paint.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Fuel+"Source/plastic_jerrycan_diff_1k.jpg");
            var normalPath=Fuel+"Source/plastic_jerrycan_nor_gl_1k.jpg";var normal=AssetImporter.GetAtPath(normalPath) as TextureImporter;normal.textureType=TextureImporterType.NormalMap;normal.SaveAndReimport();
            paint.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));paint.EnableKeyword("_NORMALMAP");paint.SetFloat("_Glossiness",.22f);EditorUtility.SetDirty(paint);
            Save(Fuel+"Source/ReadyJerrycan.obj",Fuel+"gas_can.prefab",paint);
            Save(Fuel+"Source/ReadyCap.obj",Fuel+"ready_cap.prefab",paint);
            AssetDatabase.SaveAssets();Debug.Log("READY_MECHANIC_PROPS_OK: ready pill bottle and textured Poly Haven jerrycan/cap imported");
        }
        static Material Surface(string path){var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}return m;}
        static void Save(string path,string prefab,Material material)
        {
            var importer=AssetImporter.GetAtPath(path) as ModelImporter;if(importer==null)throw new InvalidDataException(path);importer.globalScale=1;importer.isReadable=true;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.importNormals=ModelImporterNormals.Import;importer.SaveAndReimport();
            var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try{foreach(var r in go.GetComponentsInChildren<MeshRenderer>())r.sharedMaterial=material;PrefabUtility.SaveAsPrefabAsset(go,prefab);}finally{UnityEngine.Object.DestroyImmediate(go);}
        }
    }
}
#endif
