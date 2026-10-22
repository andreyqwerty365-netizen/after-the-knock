using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AfterTheKnock.EditorTools
{
    public static class MeshyCharacterSmoke
    {
        public static void Run()
        {
            try
            {
                string[] names = { "KindlyWidow", "HollowWayfarer", "WitheredWelcome", "MourningTailor", "KeykeeperNurse", "GrinningRingmaster" };
                foreach (string name in names)
                {
                    string path = "Assets/Resources/Environment/CharacterLibrary/" + name + ".prefab";
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null) throw new Exception("Missing prepared character: " + name);
                    var instance = UnityEngine.Object.Instantiate(prefab);
                    try
                    {
                        var renderers = instance.GetComponentsInChildren<Renderer>();
                        if (renderers.Length == 0) throw new Exception("No geometry: " + name);
                        var bounds = renderers[0].bounds;
                        foreach (var renderer in renderers)
                        {
                            bounds.Encapsulate(renderer.bounds);
                            foreach (var material in renderer.sharedMaterials)
                                if (material == null || material.mainTexture == null)
                                    throw new Exception("Missing textured material: " + name);
                        }
                        if (name == "GrinningRingmaster")
                        {
                            var physicalBounds = new Bounds();
                            bool firstVertex = true;
                            foreach (var renderer in renderers)
                            {
                                var baked = new Mesh();
                                var skin = renderer as SkinnedMeshRenderer;
                                if (skin != null) skin.BakeMesh(baked, true);
                                else baked = renderer.GetComponent<MeshFilter>().sharedMesh;
                                foreach (var vertex in baked.vertices)
                                {
                                    var position = renderer.transform.TransformPoint(vertex);
                                    if (firstVertex) { physicalBounds = new Bounds(position, Vector3.zero); firstVertex = false; }
                                    else physicalBounds.Encapsulate(position);
                                }
                                if (skin != null) UnityEngine.Object.DestroyImmediate(baked);
                            }
                            if (Mathf.Abs(physicalBounds.size.y - 1.94f) > .005f || Mathf.Abs(physicalBounds.min.y) > .005f)
                                throw new Exception("Actual host geometry must stand 1.94 m tall on the floor: " + physicalBounds);
                            var skinned = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
                            if (skinned.Length == 0 || skinned.All(r => r.bones.Length == 0))
                                throw new Exception("Host skeleton was lost");
                            var report = D.Map(Json.Parse(File.ReadAllText("Assets/CharacterModels/Meshy/manifest.json")));
                            var host = D.Map(D.Get(D.Map(D.Get(report, "characters")), name));
                            var clips = D.List(D.Get(host, "animations"));
                            if (clips.Count != 11) throw new Exception("Expected all 11 source animations");
                            foreach (var entry in clips)
                            {
                                var spec = D.Map(entry);
                                string clipPath = D.S(spec, "unity_clip");
                                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                                if (clip == null || clip.length <= 0 || AnimationUtility.GetCurveBindings(clip).Length == 0)
                                    throw new Exception("Empty animation: " + clipPath);
                                float expected = (float)D.F(spec, "duration_seconds");
                                if (Mathf.Abs(clip.length - expected) > .08f)
                                    throw new Exception("Animation duration changed: " + clipPath);
                                var bones = instance.GetComponentsInChildren<Transform>();
                                clip.SampleAnimation(instance, 0);
                                var before = bones.Select(b => b.localToWorldMatrix).ToArray();
                                bool changed = false;
                                foreach (float fraction in new[] { .25f, .5f, .75f })
                                {
                                    clip.SampleAnimation(instance, clip.length * fraction);
                                    for (int i = 0; i < bones.Length; i++)
                                        if (bones[i].localToWorldMatrix != before[i]) changed = true;
                                }
                                if (!changed) throw new Exception("Animation does not move skeleton: " + clipPath);
                                var animator = instance.GetComponent<Animator>();
                                if (animator == null || animator.runtimeAnimatorController == null)
                                    throw new Exception("Missing cinematic animation controller");
                                animator.Rebind();
                                animator.Play(D.S(spec, "name"), 0, 0);
                                animator.Update(0);
                                before = bones.Select(b => b.localToWorldMatrix).ToArray();
                                animator.Update(clip.length * .5f);
                                if (!bones.Where((b, i) => b.localToWorldMatrix != before[i]).Any())
                                    throw new Exception("Animator cannot play state: " + D.S(spec, "name"));
                            }
                        }
                    }
                    finally { UnityEngine.Object.DestroyImmediate(instance); }
                }
                Debug.Log("MESHY_CHARACTERS_OK: 6 textured prefabs; host 1.94m; 11 working animations");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
