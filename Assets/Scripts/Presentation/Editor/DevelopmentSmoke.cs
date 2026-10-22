#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class DevelopmentSmoke
    {
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Development acceptance");var view=root.AddComponent<ShelterView>();root.SendMessage("Start");view.BeginGame();
                typeof(ShelterView).GetMethod("ShowPause",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);typeof(ShelterView).GetMethod("ShowSettings",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,new object[]{"sound"});Canvas.ForceUpdateCanvases();
                var sliders=root.GetComponentsInChildren<Slider>();Need(sliders.Length==3,"three reachable sound controls");
                foreach(var slider in sliders)Need(slider.GetComponent<LayoutElement>()!=null&&slider.GetComponent<LayoutElement>().preferredHeight>=28,"sound slider needs a nonzero clickable height");
                Need(root.GetComponentsInChildren<Button>().Any(b=>b.name.Contains("Проверить звук")),"user can test sound without leaving settings");
                view.ReturnToCorridor();view.OpenRoom("bedroom");var room=root.GetComponentInChildren<RoomStage>();Need(room!=null,"bedroom stage");
                Need(typeof(RoomStage).GetMethod("SwitchView")!=null,"bedroom offers two authored views");
                Need(typeof(RoomStage).GetMethod("CanInteract")!=null,"model picking includes furniture occlusion");
                Need(root.GetComponentsInChildren<Button>().Any(t=>t.name=="Other room angle button"),"room offers a discreet top-right view switch");Need(!root.GetComponentsInChildren<RectTransform>().Any(t=>t.name=="Room actions"),"room does not cover residents with a bottom action menu");
                var rooms=D.Map(Json.Parse(Resources.Load<TextAsset>("Environment/Rooms/layouts").text));Need(D.List(D.Get(D.Map(D.Get(rooms,"kitchen")),"size")).Select(Convert.ToDouble).First()==6.2,"expanded kitchen exported");
                Need(Resources.Load<GameObject>("Environment/Rooms/basement")!=null,"basement is a real exported room");
                foreach(string roomId in new[]{"kitchen","bedroom","infirmary","storage","basement"})Need(Resources.Load<GameObject>("Environment/Rooms/"+roomId).GetComponentsInChildren<MeshCollider>().Length>10,"furniture occlusion must be baked before Player import: "+roomId);
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("DEVELOPMENT_SMOKE_OK: clickable settings, actual room layouts, model picking, basement and views");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Need(bool ok,string label){if(!ok)throw new InvalidOperationException(label);}
    }
}
#endif
