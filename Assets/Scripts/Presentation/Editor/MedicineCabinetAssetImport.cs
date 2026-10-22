#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AfterTheKnock
{
    /// <summary>Imports existing ready bottle geometry; no generated replacement meshes.</summary>
    public static class MedicineCabinetAssetImport
    {
        const string Root = "Assets/Resources/Environment/MedicineCabinet";

        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Materials");
            AssetDatabase.Refresh();
            var amber = Material("Ready prescription bottle", Color.white, .30f);
            amber.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Source/PillBottle_BaseColor.png");
            EditorUtility.SetDirty(amber);
            var cork = Material("Cork", new Color(.35f, .245f, .13f), .17f);
            var seal = Material("Seal", new Color(.45f, .37f, .245f), .21f);
            var names = new[] { "BottleA", "BottleB", "BottleC" };
            var heights = new[] { .18f, .18f, .18f };
            for (int i = 0; i < names.Length; i++)
            {
                string path = Root + "/Source/" + names[i] + ".obj";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) throw new InvalidDataException("Bottle model importer missing: " + path);
                importer.globalScale = 1;
                importer.importNormals = ModelImporterNormals.Import;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.isReadable = true;
                importer.SaveAndReimport();
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (source == null) throw new InvalidDataException("Bottle model missing: " + path);
                var bottle = UnityEngine.Object.Instantiate(source);
                bottle.name = names[i];
                try
                {
                    bool first = true; Bounds bounds = default; int triangles = 0;
                    foreach (var renderer in bottle.GetComponentsInChildren<MeshRenderer>())
                    {
                        var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                        if (mesh == null) throw new InvalidDataException("Ready bottle has empty geometry.");
                        renderer.sharedMaterial = renderer.name.StartsWith("Cap", StringComparison.Ordinal) ? cork : renderer.name.StartsWith("Seal", StringComparison.Ordinal) ? seal : amber;
                        // Ray picking follows precisely the visible source triangles, including the neck and cork.
                        var collider = renderer.gameObject.AddComponent<MeshCollider>();
                        collider.sharedMesh = mesh;
                        collider.convex = false;
                        triangles += mesh.triangles.Length / 3;
                        if (first) { bounds = renderer.bounds; first = false; } else bounds.Encapsulate(renderer.bounds);
                    }
                    if (first || Mathf.Abs(bounds.min.y) > .001f || Mathf.Abs(bounds.size.y - heights[i]) > .001f || Mathf.Abs(bounds.center.x) > .001f || Mathf.Abs(bounds.center.z) > .001f)
                        throw new InvalidDataException("Bottle normalization contract failed: " + names[i] + " bounds=" + bounds);
                    int expected = 500;
                    if (triangles != expected) throw new InvalidDataException("Source triangle preservation failed: " + names[i] + " count=" + triangles);
                    string prefab = Root + "/" + names[i] + ".prefab";
                    PrefabUtility.SaveAsPrefabAsset(bottle, prefab);
                    Debug.Log("MEDICINE_BOTTLE_OK " + names[i] + " triangles=" + triangles + " size=" + bounds.size.ToString("F7"));
                }
                finally { UnityEngine.Object.DestroyImmediate(bottle); }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("MEDICINE_CABINET_ASSET_OK");
        }

        static Material Material(string name, Color color, float smoothness)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Standard");
                if (shader == null) throw new InvalidOperationException("Standard shader unavailable.");
                material = new Material(shader) { name = "Medicine " + name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            material.SetFloat("_Metallic", 0);
            material.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
#endif
