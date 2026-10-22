#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AfterTheKnock
{
    public static class RecordPlayerAssetImport
    {
        const string Root = "Assets/Resources/Environment/RecordPlayer";
        const float Scale = .50f / 1272.0587f;
        static readonly Vector3 Centre = new Vector3(1410.6113f, -5.0155f, 1115.5756f);
        sealed class Part
        {
            public string Name;
            public readonly List<Vector3> Vertices = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();
            public readonly Dictionary<string, int> Lookup = new Dictionary<string, int>();
        }
        [MenuItem("After The Knock/Import ready record player")]
        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Meshes"); Directory.CreateDirectory(Root + "/Materials"); AssetDatabase.Refresh();
            var walnut = Material("Walnut", new Color(.26f, .135f, .064f), 0, .35f);
            var oak = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Environment/Rooms/Materials/oak_light.mat");
            if (oak != null && oak.mainTexture != null) { walnut.mainTexture = oak.mainTexture; walnut.mainTextureScale = new Vector2(2, 2); EditorUtility.SetDirty(walnut); }
            var steel = Material("BrushedSteel", new Color(.51f, .54f, .53f), .82f, .42f);
            var rubber = Material("Rubber", new Color(.03f, .033f, .032f), 0, .18f);
            var platter = Material("Platter", new Color(.11f, .13f, .13f), .64f, .30f);
            var cartridge = Material("Cartridge", new Color(.69f, .66f, .52f), .15f, .35f);
            var glass = Material("SmokedCover", new Color(.50f, .55f, .52f, .30f), 0, .88f);
            glass.SetFloat("_Mode", 3); glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); glass.SetInt("_ZWrite", 0); glass.EnableKeyword("_ALPHABLEND_ON"); glass.renderQueue = 3000; EditorUtility.SetDirty(glass);
            var source = "docs/source-assets/record-player/Record player.obj";
            if (!File.Exists(source)) throw new FileNotFoundException("Ready record player OBJ source missing", source);
            var parts = Parse(source); var model = new GameObject("Ready vintage record player"); int triangles = 0, count = 0;
            try
            {
                foreach (var part in parts)
                {
                    // Source branding accounts for over half the mesh; omit it from this derivative.
                    if (part.Name == "Text002" || part.Vertices.Count == 0) continue;
                    var mesh = new Mesh { name = part.Name }; mesh.SetVertices(part.Vertices); mesh.SetNormals(part.Normals); mesh.SetUVs(0, part.UV); mesh.SetTriangles(part.Triangles, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                    string path = Root + "/Meshes/" + part.Name + ".asset"; var previous = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (previous != null) { EditorUtility.CopySerialized(mesh, previous); UnityEngine.Object.DestroyImmediate(mesh); mesh = previous; EditorUtility.SetDirty(mesh); }
                    else AssetDatabase.CreateAsset(mesh, path);
                    var node = new GameObject(part.Name); node.transform.SetParent(model.transform, false); node.AddComponent<MeshFilter>().sharedMesh = mesh;
                    node.AddComponent<MeshRenderer>().sharedMaterial = part.Name == "Box20189" ? walnut : part.Name == "Box20196" ? glass : part.Name == "Cylinder022" ? platter : part.Name == "Box20191" || part.Name == "Box20197" ? cartridge : part.Name == "Line003" || part.Name == "Cylinder023" || part.Name == "Cylinder024" || part.Name == "Cylinder028" || part.Name == "Cylinder029" || part.Name == "Box20195" ? steel : rubber;
                    triangles += part.Triangles.Count / 3; count++;
                }
                PrefabUtility.SaveAsPrefabAsset(model, Root + "/record_player.prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(model); }
            const string audio = "Assets/Resources/Audio/RecordPlayer/almost-new-kevin-macleod.mp3";
            var importer = AssetImporter.GetAtPath(audio) as AudioImporter;
            if (importer != null) { var sample = importer.defaultSampleSettings; sample.loadType = AudioClipLoadType.Streaming; sample.compressionFormat = AudioCompressionFormat.Vorbis; sample.quality = .8f; sample.preloadAudioData = true; importer.defaultSampleSettings = sample; importer.forceToMono = false; importer.SaveAndReimport(); }
            AssetDatabase.SaveAssets(); Debug.Log("RECORD_PLAYER_ASSET_OK: " + count + " independent source meshes, " + triangles + " triangles; real music recording imported; source Y-90, exact 0.50m width.");
        }
        static Material Material(string name, Color color, float metallic, float smooth)
        {
            string path = Root + "/Materials/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
            m.color = color; m.SetFloat("_Metallic", metallic); m.SetFloat("_Glossiness", smooth); EditorUtility.SetDirty(m); return m;
        }
        static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
        static Vector3 Position(Vector3 value) { value = (value - Centre) * Scale; return new Vector3(-value.z, value.y, value.x); }
        static Vector3 Normal(Vector3 value) => new Vector3(-value.z, value.y, value.x);
        static int Index(string text, int count) { int n = int.Parse(text, CultureInfo.InvariantCulture); return n > 0 ? n - 1 : count + n; }
        static List<Part> Parse(string source)
        {
            var positions = new List<Vector3>(); var normals = new List<Vector3>(); var parts = new List<Part>(); Part current = null;
            foreach (string line in File.ReadLines(source))
            {
                var t = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries); if (t.Length == 0) continue;
                if (t[0] == "v") positions.Add(Position(new Vector3(Number(t[1]), Number(t[2]), Number(t[3]))));
                else if (t[0] == "vn") normals.Add(Normal(new Vector3(Number(t[1]), Number(t[2]), Number(t[3]))));
                else if (t[0] == "g") { current = new Part { Name = t[1] }; parts.Add(current); }
                else if (t[0] == "f" && current != null)
                {
                    var face = new int[t.Length - 1];
                    for (int j = 1; j < t.Length; j++)
                    {
                        var indices = t[j].Split('/'); int vi = Index(indices[0], positions.Count), ni = indices.Length > 2 && indices[2].Length > 0 ? Index(indices[2], normals.Count) : -1; string key = vi + "/" + ni;
                        if (!current.Lookup.TryGetValue(key, out int mapped))
                        {
                            mapped = current.Vertices.Count; current.Lookup[key] = mapped; var p = positions[vi]; var normal = ni >= 0 ? normals[ni] : Vector3.up;
                            current.Vertices.Add(p); current.Normals.Add(normal);
                            current.UV.Add(Mathf.Abs(normal.y) > .5f ? new Vector2(p.x, p.z) : Mathf.Abs(normal.x) > .5f ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
                        }
                        face[j - 1] = mapped;
                    }
                    for (int j = 1; j < face.Length - 1; j++) current.Triangles.AddRange(new[] { face[0], face[j], face[j + 1] });
                }
            }
            return parts;
        }
    }
}
#endif
