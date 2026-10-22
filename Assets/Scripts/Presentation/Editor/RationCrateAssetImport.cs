#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AfterTheKnock
{
    public static class RationCrateAssetImport
    {
        const string Source = "docs/source-assets/ration-crate";
        const string Root = "Assets/Resources/Environment/RationCrate";
        [Serializable] sealed class Manifest { public Part[] parts; }
        [Serializable] sealed class Part { public string name; public float[] pivot; }
        sealed class Geometry
        {
            public string Name;
            public readonly List<Vector3> Positions = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();
            public readonly Dictionary<string, int> Lookup = new Dictionary<string, int>();
        }

        [MenuItem("After The Knock/Import ready ration crate and packages")]
        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Meshes"); Directory.CreateDirectory(Root + "/Materials"); Directory.CreateDirectory(Root + "/Textures");
            CopyTexture("wooden_military_crate", "diff"); CopyTexture("wooden_military_crate", "nor_gl");
            CopyTexture("long_life_food", "diff"); CopyTexture("long_life_food", "nor_gl"); AssetDatabase.Refresh();
            var crateMaterial = Pbr("wooden_military_crate", "crate"); var foodMaterial = Pbr("long_life_food", "ration");
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Source + "/asset-manifest.json"));
            if (manifest == null || manifest.parts == null || manifest.parts.Length != 4) throw new InvalidDataException("Expected Body, Lid and two original outer latches.");
            var parts = new Dictionary<string, Part>(); foreach (var p in manifest.parts) parts[p.name] = p;
            var geometry = ReadObj(Source + "/crate.obj"); var crate = new GameObject("Ready ration crate / Poly Haven"); int count = 0;
            try
            {
                foreach (var g in geometry)
                {
                    if (!parts.TryGetValue(g.Name, out var part)) throw new InvalidDataException("Missing source pivot: " + g.Name);
                    var node = new GameObject(g.Name); node.transform.SetParent(crate.transform, false); node.transform.localPosition = new Vector3(part.pivot[0], part.pivot[1], part.pivot[2]);
                    Attach(node, SaveMesh(g, "crate_" + g.Name), crateMaterial); count += g.Triangles.Count / 3;
                }
                PrefabUtility.SaveAsPrefabAsset(crate, Root + "/crate.prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(crate); }
            var food = ReadObj(Source + "/ration.obj"); if (food.Count != 1) throw new InvalidDataException("Expected one original sardines package.");
            var foodMesh = SaveMesh(food[0], "ration_original");
            // Three resource identities share exactly the same original mesh/material/texture assets.
            // The presentation owner adds the explicit damaged-package marker at runtime.
            foreach (string id in new[] { "ration_intact_a", "ration_intact_b", "ration_damaged" })
            {
                var package = new GameObject(id); try { Attach(package, foodMesh, foodMaterial); PrefabUtility.SaveAsPrefabAsset(package, Root + "/" + id + ".prefab"); } finally { UnityEngine.Object.DestroyImmediate(package); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("RATION_CRATE_ASSET_OK: Body/Lid/LatchLeft/LatchRight, " + count + " original crate triangles; hollow body; 3 food resource identities share one " + food[0].Triangles.Count / 3 + "-triangle mesh and PBR atlas; source smooth normals preserved.");
        }
        static void CopyTexture(string id, string map)
        { string file = id + "_" + map + "_2k.jpg"; File.Copy(Source + "/" + id + "/textures/" + file, Root + "/Textures/" + file, true); }
        static Texture2D Texture(string path, bool srgb, bool normal = false)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter; if (importer == null) throw new InvalidDataException("Texture import failed: " + path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; importer.sRGBTexture = srgb; importer.alphaIsTransparency = false; importer.maxTextureSize = 2048; importer.mipmapEnabled = true; importer.anisoLevel = 4; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Material Pbr(string id, string materialName)
        {
            string stem = Root + "/Textures/" + id;
            var diffuse = Texture(stem + "_diff_2k.jpg", true); var normal = Texture(stem + "_nor_gl_2k.jpg", false, true);
            var arm = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!arm.LoadImage(File.ReadAllBytes(Source + "/" + id + "/textures/" + id + "_arm_2k.jpg"), false)) throw new InvalidDataException("ARM decode failed: " + id);
                var pixels = arm.GetPixels32(); var packed = new Color32[pixels.Length]; var ao = new Color32[pixels.Length];
                for (int i = 0; i < pixels.Length; i++) { var p = pixels[i]; packed[i] = new Color32(p.b, 0, 0, (byte)(255 - p.g)); ao[i] = new Color32(p.r, p.r, p.r, 255); }
                WriteMap(stem + "_metallic_smoothness.png", arm.width, arm.height, packed); WriteMap(stem + "_occlusion.png", arm.width, arm.height, ao);
            }
            finally { UnityEngine.Object.DestroyImmediate(arm); }
            var metal = Texture(stem + "_metallic_smoothness.png", false); var occlusion = Texture(stem + "_occlusion.png", false);
            string path = Root + "/Materials/" + materialName + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
            m.color = Color.white; m.mainTexture = diffuse; m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", 1); m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", metal); m.SetFloat("_Metallic", 1); m.SetFloat("_GlossMapScale", 1); m.EnableKeyword("_METALLICGLOSSMAP");
            m.SetTexture("_OcclusionMap", occlusion); m.SetFloat("_OcclusionStrength", 1); EditorUtility.SetDirty(m); return m;
        }
        static void WriteMap(string path, int width, int height, Color32[] pixels)
        { var image = new Texture2D(width, height, TextureFormat.RGBA32, false, true); try { image.SetPixels32(pixels); image.Apply(false); File.WriteAllBytes(path, image.EncodeToPNG()); } finally { UnityEngine.Object.DestroyImmediate(image); } }
        static Mesh SaveMesh(Geometry data, string name)
        {
            var mesh = new Mesh { name = name }; mesh.SetVertices(data.Positions); mesh.SetNormals(data.Normals); mesh.SetUVs(0, data.UV); mesh.SetTriangles(data.Triangles, 0);
            // RecalculateTangents uses the original custom normals; never flatten/recompute those normals.
            mesh.RecalculateTangents(); mesh.RecalculateBounds(); string path = Root + "/Meshes/" + name + ".asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) AssetDatabase.CreateAsset(mesh, path); else { EditorUtility.CopySerialized(mesh, old); UnityEngine.Object.DestroyImmediate(mesh); mesh = old; EditorUtility.SetDirty(mesh); } return mesh;
        }
        static void Attach(GameObject node, Mesh mesh, Material material)
        { node.AddComponent<MeshFilter>().sharedMesh = mesh; node.AddComponent<MeshRenderer>().sharedMaterial = material; node.AddComponent<MeshCollider>().sharedMesh = mesh; }
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static int Index(string s, int count) { int n = int.Parse(s, CultureInfo.InvariantCulture); return n > 0 ? n - 1 : count + n; }
        static List<Geometry> ReadObj(string path)
        {
            var positions = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>(); var groups = new List<Geometry>(); Geometry current = null;
            foreach (string line in File.ReadLines(path))
            {
                var p = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries); if (p.Length == 0) continue;
                if (p[0] == "v") positions.Add(new Vector3(F(p[1]), F(p[2]), F(p[3])));
                else if (p[0] == "vn") normals.Add(new Vector3(F(p[1]), F(p[2]), F(p[3])));
                else if (p[0] == "vt") uv.Add(new Vector2(F(p[1]), F(p[2])));
                else if (p[0] == "g") { current = new Geometry { Name = p[1] }; groups.Add(current); }
                else if (p[0] == "f" && current != null)
                {
                    var face = new int[p.Length - 1];
                    for (int i = 1; i < p.Length; i++)
                    {
                        if (!current.Lookup.TryGetValue(p[i], out int mapped))
                        {
                            var t = p[i].Split('/'); int vi = Index(t[0], positions.Count), ti = Index(t[1], uv.Count), ni = Index(t[2], normals.Count);
                            mapped = current.Positions.Count; current.Lookup[p[i]] = mapped; current.Positions.Add(positions[vi]); current.Normals.Add(normals[ni]); current.UV.Add(uv[ti]);
                        }
                        face[i - 1] = mapped;
                    }
                    for (int i = 1; i < face.Length - 1; i++) current.Triangles.AddRange(new[] { face[0], face[i], face[i + 1] });
                }
            }
            return groups;
        }
    }
}
#endif
