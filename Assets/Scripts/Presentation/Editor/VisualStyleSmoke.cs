#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class VisualStyleSmoke
    {
        static void Need(bool condition,string label){if(!condition)throw new InvalidOperationException("VISUAL_STYLE_FAIL: "+label);}
        static bool Pbr(Renderer renderer)=>renderer!=null&&renderer.sharedMaterials.Any(m=>m!=null&&m.shader.name=="AfterTheKnock/World PBR"&&m.mainTexture!=null);
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Actual material integration");
                var world=CorridorWorld.Build(root.transform,Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),_=>{},_=>{});
                var corridor=world.transform.Find("Reference architecture");
                Need(Pbr(corridor.Find("Floorboards").GetComponent<Renderer>()),"corridor walking surface uses real Poly Haven PBR");
                Need(Pbr(corridor.Find("Shell plaster").GetComponent<Renderer>()),"aged reference plaster wraps physical door and window apertures");
                Need(Pbr(world.Basement.transform.Find("Cellar left wall").GetComponent<Renderer>()),"physical basement concrete uses real PBR");
                Need(Pbr(world.Basement.transform.Find("Cellar slab").GetComponent<Renderer>()),"basement slab uses real PBR");
                Need(world.DoorCount==4,"existing four interactive doors preserved");
                foreach(string room in new[]{"bedroom","kitchen","infirmary","storage"})
                {
                    var panel=new GameObject("Room panel",typeof(RectTransform),typeof(RawImage));var stage=RoomStage.Create(root.transform,room,panel.GetComponent<RawImage>());
                    Need(stage.GetComponentsInChildren<Renderer>().Count(Pbr)>=3,"authored room structural surfaces upgraded "+room);
                    Need(stage.GetComponentsInChildren<Renderer>().Any(r=>r.sharedMaterials.Any(m=>m!=null&&m.mainTexture!=null&&!Pbr(r))),"authored prop textures retained "+room);
                    UnityEngine.Object.DestroyImmediate(stage.gameObject);UnityEngine.Object.DestroyImmediate(panel);
                }
                Debug.Log("VISUAL_STYLE_SMOKE_OK: botanical hallway, real cellar PBR, four furnished rooms, original props and doors");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif
