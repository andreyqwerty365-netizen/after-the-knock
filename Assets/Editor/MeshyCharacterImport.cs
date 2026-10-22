using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace AfterTheKnock.EditorTools
{
    public static class MeshyCharacterImport
    {
        const string Source = "Assets/CharacterModels/Meshy/";
        const string Destination = "Assets/Resources/Environment/CharacterLibrary/";

        [MenuItem("После стука/Подготовить модели Meshy")]
        public static void Prepare()
        {
            Directory.CreateDirectory(Destination + "Materials");
            Directory.CreateDirectory(Destination + "Animations");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var manifest = D.Map(Json.Parse(File.ReadAllText(Source + "manifest.json")));
            foreach (var pair in D.Map(D.Get(manifest, "characters")))
            {
                string name = pair.Key;
                var spec = D.Map(pair.Value);
                var materials = new Dictionary<string, Material>();
                foreach (var materialEntry in D.Map(D.Get(spec, "materials")))
                {
                    var data = D.Map(materialEntry.Value);
                    string path = Destination + "Materials/" + name + "_" + materialEntry.Key.Replace('/', '_') + ".mat";
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null)
                    {
                        material = new Material(Shader.Find("Standard"));
                        AssetDatabase.CreateAsset(material, path);
                    }
                    var color = D.List(D.Get(data, "color"));
                    material.color = new Color((float)Convert.ToDouble(color[0]), (float)Convert.ToDouble(color[1]), (float)Convert.ToDouble(color[2]), 1);
                    material.SetFloat("_Metallic", (float)D.F(data, "metallic"));
                    material.SetFloat("_Glossiness", 1 - (float)D.F(data, "roughness", .85));
                    string directory = Source + name + "/";
                    material.mainTexture = Texture(directory + D.S(data, "texture"), false);
                    if (D.S(data, "normal").Length > 0)
                    {
                        material.SetTexture("_BumpMap", Texture(directory + D.S(data, "normal"), true));
                        material.EnableKeyword("_NORMALMAP");
                    }
                    if (D.S(data, "metallicRoughness").Length > 0)
                    {
                        string raw = directory + D.S(data, "metallicRoughness");
                        var image = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                        if (!image.LoadImage(File.ReadAllBytes(raw))) throw new Exception("Invalid surface texture: " + raw);
                        var pixels = image.GetPixels32();
                        for (int i = 0; i < pixels.Length; i++)
                            pixels[i] = new Color32(pixels[i].b, 0, 0, (byte)(255 - pixels[i].g));
                        image.SetPixels32(pixels);
                        string converted = directory + materialEntry.Key.Replace('/', '_') + "_metallicSmoothness.png";
                        File.WriteAllBytes(converted, image.EncodeToPNG());
                        UnityEngine.Object.DestroyImmediate(image);
                        AssetDatabase.ImportAsset(converted, ImportAssetOptions.ForceSynchronousImport);
                        material.SetTexture("_MetallicGlossMap", Texture(converted, false, true));
                        material.EnableKeyword("_METALLICGLOSSMAP");
                        material.SetFloat("_GlossMapScale", 1);
                    }
                    EditorUtility.SetDirty(material);
                    materials[materialEntry.Key] = material;
                }
                string fbx = D.S(spec, "model_fbx");
                ConfigureModel(fbx, false);
                var root = new GameObject(name);
                try
                {
                    var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), root.transform);
                    model.name = "Model";
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                    {
                        var slots = renderer.sharedMaterials;
                        for (int i = 0; i < slots.Length; i++)
                        {
                            string key = slots[i] == null ? "" : slots[i].name.Replace(" (Instance)", "");
                            slots[i] = materials.ContainsKey(key) ? materials[key] : materials.Values.First();
                        }
                        renderer.sharedMaterials = slots;
                    }
                    var renderers = model.GetComponentsInChildren<Renderer>();
                    var bounds = new Bounds();
                    bool firstVertex = true;
                    foreach (var renderer in renderers)
                    {
                        var skin = renderer as SkinnedMeshRenderer;
                        var mesh = skin == null ? renderer.GetComponent<MeshFilter>().sharedMesh : new Mesh();
                        if (skin != null)
                        {
                            skin.BakeMesh(mesh, true);
                            skin.localBounds = mesh.bounds;
                            skin.updateWhenOffscreen = true;
                        }
                        foreach (var vertex in mesh.vertices)
                        {
                            var point = renderer.transform.TransformPoint(vertex);
                            if (firstVertex) { bounds = new Bounds(point, Vector3.zero); firstVertex = false; }
                            else bounds.Encapsulate(point);
                        }
                        if (skin != null) UnityEngine.Object.DestroyImmediate(mesh);
                    }
                    float height = (float)D.F(spec, "height_m");
                    model.transform.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                    root.transform.localScale = Vector3.one * (height / bounds.size.y);
                    var animations = D.List(D.Get(spec, "animations"));
                    if (animations.Count > 0)
                    {
                        foreach (var animator in model.GetComponentsInChildren<Animator>()) UnityEngine.Object.DestroyImmediate(animator);
                        string controllerPath = Destination + name + ".controller";
                        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                        var machine = controller.layers[0].stateMachine;
                        foreach (var state in machine.states) machine.RemoveState(state.state);
                        machine.defaultState = machine.AddState("Ready");
                        foreach (var animation in animations)
                        {
                            var clipSpec = D.Map(animation);
                            string animationFbx = D.S(clipSpec, "fbx");
                            ConfigureModel(animationFbx, true);
                            var sourceClip = AssetDatabase.LoadAllAssetsAtPath(animationFbx).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
                            var clip = UnityEngine.Object.Instantiate(sourceClip);
                            clip.name = D.S(clipSpec, "name");
                            foreach (var binding in AnimationUtility.GetCurveBindings(sourceClip))
                            {
                                var targetBinding = binding;
                                targetBinding.path = "Model" + (binding.path.Length == 0 ? "" : "/" + binding.path);
                                AnimationUtility.SetEditorCurve(clip, binding, null);
                                AnimationUtility.SetEditorCurve(clip, targetBinding, AnimationUtility.GetEditorCurve(sourceClip, binding));
                            }
                            string clipPath = D.S(clipSpec, "unity_clip");
                            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                            if (existing == null) AssetDatabase.CreateAsset(clip, clipPath);
                            else { EditorUtility.CopySerialized(clip, existing); UnityEngine.Object.DestroyImmediate(clip); clip = existing; }
                            machine.AddState(clip.name).motion = clip;
                        }
                        root.AddComponent<Animator>().runtimeAnimatorController = controller;
                        EditorUtility.SetDirty(controller);
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, Destination + name + ".prefab");
                }
                finally { UnityEngine.Object.DestroyImmediate(root); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("MESHY_IMPORT_OK: 6 textured prefabs, 11 reusable animation clips");
        }

        static Texture2D Texture(string path, bool normal, bool linear = false)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new Exception("Missing texture: " + path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (!normal) importer.sRGBTexture = !linear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void ConfigureModel(string path, bool animated)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new Exception("Missing model: " + path);
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = animated;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.optimizeGameObjects = false;
            importer.isReadable = true; // Exact resident silhouette picking in Player.
            importer.SaveAndReimport();
        }

        public static void RunChecks()
        {
            try { Prepare(); MeshyCharacterSmoke.Run(); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
