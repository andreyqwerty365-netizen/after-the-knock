#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AfterTheKnock
{
    // Captures the downloaded rig once, preserving its original vertices, UVs and custom normals.
    public static class AlarmClockAssetImport
    {
        const string Source = "Assets/Resources/Environment/PolyHaven/alarm_clock_01.prefab";
        const string Root = "Assets/Resources/Environment/AlarmClock";
        const string Docs = "docs/source-assets/alarm-clock";
        sealed class Shape
        {
            public string Name;
            public Vector3[] Vertices, Normals;
            public Vector2[] UV;
            public int[] Triangles;
            public Material Material;
        }
        sealed class Component
        {
            public readonly List<int> Triangles = new List<int>();
            public Bounds Bounds;
            public int Count => Triangles.Count / 3;
        }
        [Serializable] sealed class PartInfo
        {
            public string name;
            public Vector3 pivot, axis, min, max;
            public int triangles;
        }
        [Serializable] sealed class Layer
        {
            public string name;
            public float minZ, maxZ;
        }
        [Serializable] sealed class Manifest
        {
            public string source = "https://polyhaven.com/a/alarm_clock_01";
            public string license = "CC0 1.0";
            public string resource = "Environment/AlarmClock/clock";
            public string coordinates = "metres, Y up, front negative Z, base Y0, centered XZ";
            public float height = .32f, scale;
            public Vector3 sourceBoundsMin, sourceBoundsMax, size, dialCenter, alarmHandPivot;
            public float recommendedAlarmHandThickness = .0006f, recommendedAlarmHandRadius = .085f;
            public string notes = "Original whole rest pose baked; no ctrl constraints required. Body/glass remain fixed. Key and wheels extracted as complete original connected components. Bell swing not needed. Hook is the top stop hook next to the hammer. All normals/UVs preserved. MeshCollider geometry is not convex.";
            public List<PartInfo> parts = new List<PartInfo>();
            public List<Layer> layers = new List<Layer>();
        }

        [MenuItem("After The Knock/Import physical alarm clock parts")]
        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Meshes"); Directory.CreateDirectory(Docs);
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            if (original == null) throw new FileNotFoundException(Source);
            var source = UnityEngine.Object.Instantiate(original); source.name = "Alarm clock source snapshot";
            source.hideFlags = HideFlags.HideAndDontSave;
            var result = new GameObject("Ready physical alarm clock / Poly Haven");
            try
            {
                source.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); source.transform.localScale = Vector3.one;
                // FBX importConstraints is already false; disable any animation/constraint Behaviours on the temporary instance.
                foreach (var behaviour in source.GetComponentsInChildren<Behaviour>(true)) behaviour.enabled = false;
                var shapes = new Dictionary<string, Shape>();
                bool first = true; Bounds all = default;
                foreach (var renderer in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var baked = new Mesh();
                    try
                    {
                        // This FBX has a 100x rig scale plus the ready-prefab normalization.
                        // Inspect proved BakeMesh(false) retains that skin scale in its vertex buffer,
                        // while true gives renderer-local vertices matching the manual bind-pose skin.
                        renderer.BakeMesh(baked, true);
                        var matrix = source.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                        var normalMatrix = matrix.inverse.transpose;
                        var v = baked.vertices; var n = baked.normals;
                        if (n.Length != v.Length || baked.uv.Length != v.Length) throw new InvalidDataException("Original custom normals/UV missing: " + renderer.name);
                        var shared = renderer.sharedMesh; var weight = shared.boneWeights[0]; var bindposes = shared.bindposes; var vertex = shared.vertices[0];
                        Vector3 manualWorld = Vector3.zero;
                        void Accumulate(int index, float amount) { if (amount > 0) manualWorld += renderer.bones[index].localToWorldMatrix.MultiplyPoint3x4(bindposes[index].MultiplyPoint3x4(vertex)) * amount; }
                        Accumulate(weight.boneIndex0, weight.weight0); Accumulate(weight.boneIndex1, weight.weight1); Accumulate(weight.boneIndex2, weight.weight2); Accumulate(weight.boneIndex3, weight.weight3);
                        float bakeError = Vector3.Distance(matrix.MultiplyPoint3x4(v[0]), source.transform.InverseTransformPoint(manualWorld));
                        if (bakeError > .00001f) throw new InvalidDataException("Bake/manual bind-pose mismatch: " + renderer.name + " error=" + bakeError);
                        Debug.Log("ALARM_BAKE_VERIFIED " + renderer.name + " firstVertexManualError=" + bakeError.ToString("F10"));
                        for (int i = 0; i < v.Length; i++)
                        {
                            v[i] = matrix.MultiplyPoint3x4(v[i]); n[i] = normalMatrix.MultiplyVector(n[i]).normalized;
                            if (first) { all = new Bounds(v[i], Vector3.zero); first = false; } else all.Encapsulate(v[i]);
                        }
                        shapes.Add(renderer.name, new Shape { Name = renderer.name, Vertices = v, Normals = n, UV = baked.uv, Triangles = baked.triangles, Material = renderer.sharedMaterial });
                    }
                    finally { UnityEngine.Object.DestroyImmediate(baked); }
                }
                if (shapes.Count != 5 || all.size.y < .20f || all.size.y > .26f) throw new InvalidDataException("Unexpected source pose/scale: renderers=" + shapes.Count + ", bounds=" + all);
                var manifest = new Manifest { scale = .32f / all.size.y, sourceBoundsMin = all.min, sourceBoundsMax = all.max };
                var origin = new Vector3(all.center.x, all.min.y, all.center.z);
                Func<Vector3, Vector3> normalize = p => { p = (p - origin) * manifest.scale; return new Vector3(-p.x, p.y, -p.z); };
                Func<Vector3, Vector3> axis = p => new Vector3(-p.x, p.y, -p.z).normalized;
                Func<string, Vector3> bone = name =>
                {
                    foreach (var t in source.GetComponentsInChildren<Transform>(true)) if (t.name == name) return source.transform.InverseTransformPoint(t.position);
                    throw new InvalidDataException("Missing original bone: " + name);
                };
                var body = shapes["alarm_clock_01"]; var components = Components(body);
                var taken = new HashSet<Component>();
                Component Pick(int count, Vector3 expected)
                {
                    Component best = null; float distance = float.MaxValue;
                    foreach (var c in components)
                    {
                        if (taken.Contains(c) || c.Count != count) continue;
                        float d = (c.Bounds.center - expected).sqrMagnitude; if (d < distance) { best = c; distance = d; }
                    }
                    if (best == null || distance > .0001f) throw new InvalidDataException("Original connected component not found: triangles=" + count + ", expected=" + expected);
                    taken.Add(best); return best;
                }
                var bellSourceL = Pick(720, new Vector3(-.04644354f, .17211314f, -.00385193f));
                var bellSourceR = Pick(720, new Vector3(.04644350f, .17211314f, -.00385193f));
                var hammerHead = Pick(96, new Vector3(.00243708f, .18212744f, -.00623860f));
                var hammerStem = Pick(40, new Vector3(.00234792f, .17877289f, -.00621956f));
                var hook = Pick(140, new Vector3(-.00412582f, .17965801f, .01008116f));
                var key = Pick(224, new Vector3(0, .05601414f, -.03634396f));
                var sourceWheelL = Pick(176, new Vector3(-.02812211f, .11175399f, -.03894017f));
                var sourceWheelR = Pick(176, new Vector3(.02812207f, .11175399f, -.03894017f));
                var staticTriangles = new List<int>(); foreach (var c in components) if (!taken.Contains(c)) staticTriangles.AddRange(c.Triangles);
                int retained = staticTriangles.Count; foreach (var c in taken) retained += c.Triangles.Count;
                if (retained != body.Triangles.Length || retained / 3 != 7840) throw new InvalidDataException("Body split lost or duplicated source triangles.");

                void Add(string name, Shape shape, IList<int> triangles, Vector3 pivot, Vector3 spinAxis)
                {
                    var node = new GameObject(name); node.transform.SetParent(result.transform, false); node.transform.localPosition = normalize(pivot);
                    var mesh = Subset(shape, triangles, normalize, node.transform.localPosition); mesh.name = name;
                    string path = Root + "/Meshes/" + name + ".asset"; var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (old == null) AssetDatabase.CreateAsset(mesh, path); else { EditorUtility.CopySerialized(mesh, old); UnityEngine.Object.DestroyImmediate(mesh); mesh = old; EditorUtility.SetDirty(mesh); }
                    node.AddComponent<MeshFilter>().sharedMesh = mesh; node.AddComponent<MeshRenderer>().sharedMaterial = shape.Material;
                    node.AddComponent<MeshCollider>().sharedMesh = mesh;
                    var bounds = mesh.bounds; var info = new PartInfo { name = name, pivot = node.transform.localPosition, axis = spinAxis.sqrMagnitude > .1f ? axis(spinAxis) : Vector3.zero, min = bounds.min + node.transform.localPosition, max = bounds.max + node.transform.localPosition, triangles = triangles.Count / 3 };
                    manifest.parts.Add(info); Debug.Log("ALARM_CLOCK_PART " + name + " pivot=" + info.pivot.ToString("F8") + " axis=" + info.axis.ToString("F5") + " min=" + info.min.ToString("F8") + " max=" + info.max.ToString("F8") + " tris=" + info.triangles);
                }
                Add("Body", body, staticTriangles, all.center, Vector3.zero);
                var glass = shapes["alarm_clock_01_glass"]; Add("Glass", glass, glass.Triangles, all.center, Vector3.zero);
                foreach (var pair in new[] { new[] { "HourHand", "alarm_clock_01_hour_hand", "def_hours" }, new[] { "MinuteHand", "alarm_clock_01_minute_hand", "def_minutes" }, new[] { "SecondHand", "alarm_clock_01_second_hand", "def_seconds" } })
                { var s = shapes[pair[1]]; Add(pair[0], s, s.Triangles, bone(pair[2]), Vector3.forward); }
                var hammerTriangles = new List<int>(hammerHead.Triangles); hammerTriangles.AddRange(hammerStem.Triangles);
                Add("Hammer", body, hammerTriangles, bone("def_hammer"), Vector3.forward);
                Add("Hook", body, hook.Triangles, bone("def_hook"), Vector3.up);
                // Y180 swaps screen-left/right; names refer to the finished front view.
                Add("BellLeft", body, bellSourceR.Triangles, bone("def_bell_R"), Vector3.up);
                Add("BellRight", body, bellSourceL.Triangles, bone("def_bell_L"), Vector3.up);
                Add("WindingKey", body, key.Triangles, key.Bounds.center, Vector3.back);
                Add("SettingWheelLeft", body, sourceWheelR.Triangles, sourceWheelR.Bounds.center, Vector3.back);
                Add("SettingWheelRight", body, sourceWheelL.Triangles, sourceWheelL.Bounds.center, Vector3.back);
                manifest.size = new Vector3(all.size.x, all.size.y, all.size.z) * manifest.scale;
                manifest.dialCenter = normalize(new Vector3(0, .08606901f, FrontSurface(body, .01f, .09606901f)));
                manifest.alarmHandPivot = normalize(new Vector3(0, .08606901f, .0265f));
                foreach (var p in manifest.parts) if (p.name == "HourHand" || p.name == "MinuteHand" || p.name == "SecondHand") manifest.layers.Add(new Layer { name = p.name, minZ = p.min.z, maxZ = p.max.z });
                manifest.layers.Add(new Layer { name = "DialBody", minZ = manifest.dialCenter.z, maxZ = manifest.dialCenter.z });
                // Ray samples span the intended .085m alarm hand area, not the outer glass lip.
                float minGlass = float.MaxValue, maxGlass = float.MinValue;
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI / 12; float r = .085f / manifest.scale;
                    float z = FrontSurface(glass, Mathf.Cos(a) * r, .08606901f + Mathf.Sin(a) * r); float nz = normalize(new Vector3(0, 0, z)).z;
                    minGlass = Mathf.Min(minGlass, nz); maxGlass = Mathf.Max(maxGlass, nz);
                }
                manifest.layers.Add(new Layer { name = "GlassSurfaceWithinAlarmSweep", minZ = minGlass, maxZ = maxGlass });
                if (manifest.alarmHandPivot.z + .0003f >= Find(manifest.parts, "HourHand").min.z || manifest.alarmHandPivot.z - .0003f <= maxGlass) throw new InvalidDataException("Fourth alarm hand would overlap an original hand/glass.");
                string json = JsonUtility.ToJson(manifest, true); File.WriteAllText(Root + "/parts-manifest.json", json); File.WriteAllText(Docs + "/parts-manifest.json", json);
                PrefabUtility.SaveAsPrefabAsset(result, Root + "/clock.prefab"); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
                Debug.Log("ALARM_CLOCK_ASSET_OK: 12 rigid original parts; 8985 triangles retained; source pose baked; height=" + manifest.size.y + "; source component count=" + components.Count + "; resource Environment/AlarmClock/clock; manifest=" + Docs + "/parts-manifest.json");
            }
            finally { UnityEngine.Object.DestroyImmediate(source); UnityEngine.Object.DestroyImmediate(result); }
        }

        public static void Inspect()
        {
            var source = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Source));
            try
            {
                source.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); source.transform.localScale = Vector3.one;
                foreach (var behaviour in source.GetComponentsInChildren<Behaviour>(true)) behaviour.enabled = false;
                foreach (var renderer in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var mesh = renderer.sharedMesh; var baked = new Mesh();
                    try
                    {
                        renderer.BakeMesh(baked, false); var first = baked.vertices[0]; var m = renderer.transform.localToWorldMatrix;
                        Debug.Log("ALARM_INSPECT " + renderer.name + " sharedBounds=" + mesh.bounds.ToString("F9") + " bakedFalse=" + baked.bounds.ToString("F9") + " rendererScale=" + renderer.transform.lossyScale.ToString("F9") + " rendererPos=" + renderer.transform.position.ToString("F9") + " baked0=" + first.ToString("F9") + " mapped0=" + m.MultiplyPoint3x4(first).ToString("F9") + " bone0Scale=" + renderer.bones[0].lossyScale.ToString("F9") + " bone0Pos=" + renderer.bones[0].position.ToString("F9"));
                        try
                        {
                            var v = mesh.vertices; var w = mesh.boneWeights[0]; var poses = mesh.bindposes;
                            var manual = renderer.bones[w.boneIndex0].localToWorldMatrix.MultiplyPoint3x4(poses[w.boneIndex0].MultiplyPoint3x4(v[0]));
                            Debug.Log("ALARM_INSPECT_SHARED " + renderer.name + " vertex0=" + v[0].ToString("F9") + " weight=" + w.weight0 + " bone=" + renderer.bones[w.boneIndex0].name + " manualWorld0=" + manual.ToString("F9") + " bindPose=" + poses[w.boneIndex0].ToString("F9"));
                        }
                        catch (Exception e) { Debug.Log("ALARM_INSPECT_SHARED_UNREADABLE " + e.Message); }
                        renderer.BakeMesh(baked, true); Debug.Log("ALARM_INSPECT_TRUE " + renderer.name + " bounds=" + baked.bounds.ToString("F9") + " vertex0=" + baked.vertices[0].ToString("F9"));
                    }
                    finally { UnityEngine.Object.DestroyImmediate(baked); }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(source); }
        }

        static PartInfo Find(List<PartInfo> parts, string name) { foreach (var p in parts) if (p.name == name) return p; throw new InvalidDataException(name); }
        static Mesh Subset(Shape source, IList<int> indices, Func<Vector3, Vector3> normalize, Vector3 pivot)
        {
            var map = new Dictionary<int, int>(); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            foreach (int index in indices)
            {
                if (!map.TryGetValue(index, out int mapped))
                {
                    mapped = v.Count; map.Add(index, mapped); v.Add(normalize(source.Vertices[index]) - pivot);
                    var normal = source.Normals[index]; n.Add(new Vector3(-normal.x, normal.y, -normal.z)); uv.Add(source.UV[index]);
                }
                t.Add(mapped);
            }
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); mesh.RecalculateTangents(); return mesh;
        }
        static List<Component> Components(Shape shape)
        {
            int[] parent = new int[shape.Vertices.Length]; for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int FindRoot(int i) { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; }
            void Join(int a, int b) { parent[FindRoot(a)] = FindRoot(b); }
            var welded = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < parent.Length; i++)
            {
                var p = shape.Vertices[i]; var key = new Vector3Int(Mathf.RoundToInt(p.x * 1000000), Mathf.RoundToInt(p.y * 1000000), Mathf.RoundToInt(p.z * 1000000));
                if (welded.TryGetValue(key, out int other)) Join(i, other); else welded.Add(key, i);
            }
            for (int i = 0; i < shape.Triangles.Length; i += 3) { Join(shape.Triangles[i], shape.Triangles[i + 1]); Join(shape.Triangles[i], shape.Triangles[i + 2]); }
            var groups = new Dictionary<int, Component>();
            for (int i = 0; i < shape.Triangles.Length; i += 3)
            {
                int root = FindRoot(shape.Triangles[i]);
                if (!groups.TryGetValue(root, out var group)) { group = new Component { Bounds = new Bounds(shape.Vertices[shape.Triangles[i]], Vector3.zero) }; groups.Add(root, group); }
                for (int j = 0; j < 3; j++) { int index = shape.Triangles[i + j]; group.Triangles.Add(index); group.Bounds.Encapsulate(shape.Vertices[index]); }
            }
            return new List<Component>(groups.Values);
        }
        static float FrontSurface(Shape shape, float x, float y)
        {
            float highest = float.NegativeInfinity;
            for (int i = 0; i < shape.Triangles.Length; i += 3)
            {
                var a = shape.Vertices[shape.Triangles[i]]; var b = shape.Vertices[shape.Triangles[i + 1]]; var c = shape.Vertices[shape.Triangles[i + 2]];
                float den = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y); if (Mathf.Abs(den) < 1e-13f) continue;
                float u = ((b.y - c.y) * (x - c.x) + (c.x - b.x) * (y - c.y)) / den;
                float v = ((c.y - a.y) * (x - c.x) + (a.x - c.x) * (y - c.y)) / den;
                if (u >= -.00001f && v >= -.00001f && u + v <= 1.00001f) highest = Mathf.Max(highest, u * a.z + v * b.z + (1 - u - v) * c.z);
            }
            if (float.IsNegativeInfinity(highest)) throw new InvalidDataException("No source surface at ray " + x + "," + y); return highest;
        }
    }
}
#endif
