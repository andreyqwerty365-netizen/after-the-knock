#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AfterTheKnock
{
    public static class BunkerDoorImport
    {
        const string Source="Assets/BunkerModels/vault-door/";
        const string Destination="Assets/Resources/Environment/Bunker/";
        const string PrefabPath=Destination+"VaultDoor.prefab";
        const string VersionMarker="Original frame explicit triangles v4 corrected cavity normals metal 4K";
        [MenuItem("After The Knock/Import CC0 vault door")]
        public static void EnsureImported()
        {
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if(existing!=null&&existing.transform.Find(VersionMarker)!=null)return;
            Directory.CreateDirectory(Destination);AssetDatabase.Refresh();
            PrepareMesh(Source+"door/door_leaf.obj");PrepareMesh(Source+"door/original_handle.obj");PrepareMesh(Source+"wall/wall_triangulated.obj");
            // Unity's OBJ importer combines `o` groups. These two files are lossless
            // extractions of the author's existing door_Cylinder and handle_Torus.
            var doorSource=AssetDatabase.LoadAssetAtPath<GameObject>(Source+"door/door_leaf.obj");
            var handleSource=AssetDatabase.LoadAssetAtPath<GameObject>(Source+"door/original_handle.obj");
            var frameSource=AssetDatabase.LoadAssetAtPath<GameObject>(Source+"wall/wall_triangulated.obj");
            if(doorSource==null||handleSource==null||frameSource==null)throw new InvalidOperationException("Missing downloaded tbbk CC0 vault OBJ meshes. Run tools/split-vault-source.py to separate the original objects.");
            var steel=Metal("Scratched vault steel",new Color(.42f,.43f,.40f),.63f,.28f);
            var dark=Metal("Dark scratched vault steel",new Color(.22f,.24f,.23f),.64f,.24f);
            var recess=Metal("Black vault hinges",new Color(.08f,.10f,.09f),.50f,.18f);
            var concrete=BasementConcreteMaterials.Create();
            var concretePath=Destination+"Cast_concrete_frame.mat";
            var savedConcrete=AssetDatabase.LoadAssetAtPath<Material>(concretePath);
            if(savedConcrete==null)AssetDatabase.CreateAsset(concrete,concretePath);
            else {EditorUtility.CopySerialized(concrete,savedConcrete);UnityEngine.Object.DestroyImmediate(concrete);concrete=savedConcrete;}
            var root=new GameObject("Vault door CC0 tbbk triangulated");
            new GameObject(VersionMarker).transform.SetParent(root.transform,false);
            try
            {
                var art=new GameObject("Downloaded door mesh");art.transform.SetParent(root.transform,false);
                var importedLeaf=UnityEngine.Object.Instantiate(doorSource,art.transform,false);importedLeaf.name="Original door_Cylinder";
                var handle=UnityEngine.Object.Instantiate(handleSource,art.transform,false).transform;handle.name="Original handle_Torus";
                // OBJ import can mirror the source's handedness. Always face the actual
                // handle towards the camera, rather than guessing the importer's sign.
                float facing=BoundsOf(handle.gameObject).center.x>=BoundsOf(art).center.x?90:-90;
                art.transform.localRotation=Quaternion.Euler(0,facing,0);
                Bounds initial=BoundsOf(art);float scale=2.5f/initial.size.y;art.transform.localScale*=scale;
                var b=BoundsOf(art);Vector3 offset=new Vector3(-.52f,1.48f,-.14f)-b.center;art.transform.position+=offset;b=BoundsOf(art);
                var leaf=new GameObject("Leaf").transform;leaf.SetParent(root.transform,false);leaf.position=new Vector3(b.min.x,.10f,-.14f);art.transform.SetParent(leaf,true);
                foreach(var r in art.GetComponentsInChildren<Renderer>())
                {
                    var materials=r.sharedMaterials;
                    for(int i=0;i<materials.Length;i++)
                    {
                        string name=materials[i]==null?"":materials[i].name.ToLowerInvariant();
                        materials[i]=name.Contains("darkerdark")?recess:name.Contains("darker")?dark:steel;
                    }
                    r.sharedMaterials=materials;
                }
                var wheel=new GameObject("Wheel").transform;wheel.SetParent(leaf,false);wheel.position=BoundsOf(handle.gameObject).center;handle.SetParent(wheel,true);
                var edge=new GameObject("Pull edge").transform;edge.SetParent(leaf,false);edge.position=new Vector3(b.max.x-.09f,1.48f,b.min.z-.02f);
                var frame=UnityEngine.Object.Instantiate(frameSource,root.transform,false);frame.name="Downloaded circular frame";frame.transform.localRotation=Quaternion.Euler(0,facing,0);frame.transform.localScale*=scale;frame.transform.localPosition=offset;
                foreach(var r in frame.GetComponentsInChildren<Renderer>())r.sharedMaterial=concrete;
                foreach(var collider in root.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(collider);
                foreach(var t in root.GetComponentsInChildren<Transform>())t.gameObject.layer=26;
                PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);AssetDatabase.SaveAssets();
                Debug.Log("BUNKER_DOOR_IMPORTED: original CC0 OBJ door, separate wheel and circular frame");
            }
            finally {UnityEngine.Object.DestroyImmediate(root);}
        }
        static Bounds BoundsOf(GameObject o)
        {var rs=o.GetComponentsInChildren<Renderer>();if(rs.Length==0)throw new InvalidOperationException("No renderers in downloaded vault part: "+o.name);var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);return b;}
        static void PrepareMesh(string path)
        {
            var importer=AssetImporter.GetAtPath(path) as ModelImporter;
            if(importer==null)throw new InvalidOperationException("Missing vault source importer: "+path);
            importer.importNormals=ModelImporterNormals.Calculate;
            importer.normalSmoothingSource=ModelImporterNormalSmoothingSource.FromAngle;
            importer.normalSmoothingAngle=45;
            importer.importTangents=ModelImporterTangents.CalculateMikk;
            importer.SaveAndReimport();
        }
        static Material Metal(string name,Color color,float metallic,float smooth)
        {
            var material=ArtecMetalMaterials.Create(color,2f);material.name=name;
            material.SetFloat("_Metallic",metallic);
            var path=Destination+name.Replace(" ","_")+".mat";var saved=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(saved==null){AssetDatabase.CreateAsset(material,path);return material;}
            EditorUtility.CopySerialized(material,saved);UnityEngine.Object.DestroyImmediate(material);EditorUtility.SetDirty(saved);return saved;
        }
    }
}
#endif
