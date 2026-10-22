#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class RoomGeometryCorrectionSmoke
    {
        public static void RunKitchen()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var root = new GameObject("Kitchen timber floor acceptance");
                var image = new GameObject("Room texture", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                image.transform.SetParent(root.transform, false);
                var stage = RoomStage.Create(root.transform, "kitchen", image);
                var model = stage.transform.Find("Furnished interior");
                var floors = model.GetComponentsInChildren<MeshRenderer>().Where(x => x.name.Replace('_', ' ').StartsWith("FLOOR ", StringComparison.Ordinal)).ToArray();
                Require(floors.Length > 0, "Kitchen must retain a real floor mesh");
                int vertices = floors.Sum(x => x.GetComponent<MeshFilter>().sharedMesh.vertexCount);
                Debug.Log("KITCHEN_FLOOR_TOPOLOGY: renderers=" + floors.Length + " vertices=" + vertices);
                Require(vertices < 1000, "Kitchen must use simple timber decking rather than hundreds of individually bevelled square ceramic tiles; vertices=" + vertices);
                var bounds = floors[0].bounds;
                foreach (var floor in floors.Skip(1)) bounds.Encapsulate(floor.bounds);
                Require(bounds.size.x > 6.0f && bounds.size.z > 4.8f, "Timber decking must cover the original kitchen footprint");
                Require(Mathf.Abs(bounds.max.y) < .015f, "Kitchen support height must remain at the existing furniture feet");
                Physics.SyncTransforms();
                foreach (float x in new[] { -.75f, 0f, .75f })
                foreach (float z in new[] { .15f, .50f, .85f })
                {
                    var sample = new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, (x+1f)*.5f), bounds.max.y+.02f, Mathf.Lerp(bounds.min.z, bounds.max.z, z));
                    Require(Physics.RaycastAll(sample, Vector3.down, .2f, 1 << RoomStage.StageLayer).Any(hit => floors.Any(floor => hit.collider.transform == floor.transform)), "Wooden floor must physically support the full room footprint at " + sample);
                }
                Require(model.GetComponentsInChildren<Renderer>().Any(x => x.name.Replace('_', ' ').StartsWith("Enamel cooker", StringComparison.Ordinal)), "Kitchen cooker must remain");
                UnityEngine.Object.DestroyImmediate(root);
                Debug.Log("KITCHEN_TIMBER_GEOMETRY_OK: no checker tile topology, original footprint and support height, cooker retained");
                EditorApplication.Exit(0);
            }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }

        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var root = new GameObject("Pantry aisle acceptance");
                var image = new GameObject("Room texture", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                image.transform.SetParent(root.transform, false);
                var stage = RoomStage.Create(root.transform, "storage", image);
                var model = stage.transform.Find("Furnished interior");
                Physics.SyncTransforms();
                var partitions = model.GetComponentsInChildren<Renderer>(true).Where(x => x.name.StartsWith("Isolation cloth partition", StringComparison.Ordinal)).ToArray();
                Require(partitions.Length == 3, "Authored isolation meshes must remain available in the source model");
                foreach (var partition in partitions)
                    Debug.Log("PANTRY_PARTITION_BOUNDS: " + partition.name + " center=" + (partition.bounds.center-stage.transform.position) + " size=" + partition.bounds.size);
                int clothHits = 0;
                foreach (float x in new[] { .48f, .50f, .52f })
                foreach (float y in new[] { .38f, .50f, .62f, .74f })
                {
                    var ray = stage.Eye.ViewportPointToRay(new Vector3(x, y, 0));
                    if (Physics.RaycastAll(ray, 12, 1 << RoomStage.StageLayer).Any(hit => hit.collider.name.StartsWith("Isolation cloth partition", StringComparison.Ordinal))) clothHits++;
                }
                Require(clothHits == 0, "Central pantry view must not be obstructed by the edge-on isolation partitions; occluded sample rays=" + clothHits);
                Require(partitions.All(x => !x.gameObject.activeInHierarchy || !x.enabled), "Removed central curtains must not cast shadows across the pantry aisle");
                Require(model.GetComponentsInChildren<Renderer>().Count(x => x.name.StartsWith("Pantry wood shelf", StringComparison.Ordinal)) == 2, "Both supplied stock shelves must remain");
                Require(model.GetComponentsInChildren<Renderer>().Any(x => x.name.StartsWith("Horizontal oil cask", StringComparison.Ordinal)), "Oil cask and spigot must remain");
                Require(model.GetComponentsInChildren<Renderer>().Any(x => x.name.StartsWith("Back wall with real aperture", StringComparison.Ordinal)), "Real pantry window opening must remain");
                UnityEngine.Object.DestroyImmediate(root);
                Debug.Log("ROOM_GEOMETRY_CORRECTION_OK: clear pantry view, no central curtain shadows, shelves and true window preserved");
                EditorApplication.Exit(0);
            }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }

        static void Require(bool value, string message)
        {
            if (!value) throw new Exception("ROOM_GEOMETRY_CORRECTION_FAIL: " + message);
        }
    }
}
#endif
