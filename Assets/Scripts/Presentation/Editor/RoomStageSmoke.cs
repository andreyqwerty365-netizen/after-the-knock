#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class RoomStageSmoke
    {
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("3D room acceptance");var view=root.AddComponent<ShelterView>();root.SendMessage("Start");view.BeginGame();
                foreach(var id in new[]{"kitchen","infirmary","bedroom","storage"})
                {
                    view.OpenRoom(id);
                    var image=root.GetComponentsInChildren<RawImage>().SingleOrDefault(x=>x.name=="Room artwork");
                    Require(image!=null&&image.texture is RenderTexture,"Room must display a camera rendering actual 3D geometry: "+id);
                    Require(image.rectTransform.anchorMin==Vector2.zero&&image.rectTransform.anchorMax==Vector2.one,"3D room fills screen");
                    Require(!view.MovementEnabled&&root.GetComponentsInChildren<CharacterController>().Length==1,"Room remains a fixed view without walking");
                    var camera=root.GetComponentsInChildren<Camera>().Single(x=>x.targetTexture==image.texture);
                    if(id=="kitchen")
                    {
                        var stove=camera.transform.parent.GetComponentsInChildren<MeshRenderer>().First(x=>x.name.Replace('_',' ').StartsWith("Enamel cooker",StringComparison.Ordinal));
                        var stage=camera.GetComponentInParent<RoomStage>();var target=stage.ObjectTarget("Печь");
                        Require(target!=null&&target.Activate!=null&&target.gameObject==stove.gameObject,"Stove input binds the visible cooker mesh");
                        Require(stage.ObjectTarget("Общий стол")==null,"Dining table itself is not an interactive ration target");
                    }
                    Require(camera.transform.parent.GetComponentsInChildren<MeshRenderer>().Length>30,"Room contains furnished meshes");
                    if(id=="bedroom")
                    {
                        Require(camera.transform.parent.GetComponentsInChildren<Camera>().Count(x=>x.name=="Mirror reflection camera")==1,"Bedroom mirror must render a real reflection");
                        Require(camera.transform.parent.GetComponentsInChildren<Renderer>().Any(x=>x.sharedMaterial!=null&&x.sharedMaterial.shader.name=="AfterTheKnock/RoomMirror"&&x.sharedMaterial.GetTexture("_ReflectionTex") is RenderTexture),"Mirror silver must use the reflection texture");
                    }
                    var actor=Resources.Load<GameObject>("Environment/Characters/lev");
                    Require(actor!=null,"Lev Klimov must have the supplied 3D character prefab");
                    var bounds=actor.GetComponentsInChildren<Renderer>().Select(x=>x.bounds).ToArray();
                    float lowest=bounds.Min(x=>x.min.y),highest=bounds.Max(x=>x.max.y);
                    Require(Mathf.Abs(highest-lowest-1.86f)<.015f,"Lev must be exactly 186 cm, with uniform proportions");
                    Require(!root.GetComponentsInChildren<Button>().Any(x=>x.name.StartsWith("Hotspot: ")),"Room has no floating hotspot labels");
                    Require(!root.GetComponentsInChildren<RectTransform>().Any(x=>x.name=="Room actions"||x.name=="Room lower shade"),"Permanent bottom descriptions and duplicated action menus are absent");
                    Require(camera.transform.parent.GetComponentsInChildren<RoomObjectTarget>().Count(x=>x.Activate!=null)>=(id=="kitchen"?2:3),"Room keeps real physical object actions");
                    if(id=="infirmary")Require(camera.GetComponentInParent<RoomStage>().ObjectTarget("Записи")?.GetComponent<Collider>()?.enabled==true,"Downloaded notebook gets active physical input");
                    if(id=="storage")Require(camera.GetComponentInParent<RoomStage>().ObjectTarget("Следы")!=camera.GetComponentInParent<RoomStage>().ObjectTarget("Канистры"),"Inspecting traces and stock uses distinct physical meshes");
                    view.ReturnToCorridor();Require(view.MovementEnabled&&!view.RoomOverlayActive,"Return restores corridor input");
                    Require(root.GetComponentsInChildren<Camera>().Length==1,"Return releases room camera");
                }
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("ROOM_STAGE_SMOKE_OK: four furnished 3D camera views, fixed input, object actions and cleanup");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Require(bool value,string message){if(!value)throw new Exception("ROOM_STAGE_SMOKE_FAIL: "+message);}
    }
}
#endif
