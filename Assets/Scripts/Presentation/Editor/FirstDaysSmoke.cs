#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class FirstDaysSmoke
    {
        static void Need(bool condition,string reason){if(!condition)throw new InvalidOperationException(reason);}
        static void Call(ShelterView view,string method,params object[] args){var found=typeof(ShelterView).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic);Need(found!=null,"Missing tutorial presentation: "+method);found.Invoke(view,args);}
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("First days acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");
                Call(view,"ShowIntro");
                Call(view,"FinishCinematicCard");
                var frame=root.GetComponentsInChildren<RawImage>().FirstOrDefault(i=>i.name=="Prologue native frame");Need(frame!=null&&frame.texture is RenderTexture,"Prologue renders actual full-resolution bunker geometry");
                Need(root.GetComponentsInChildren<BunkerPrologueStage>().Length==1,"physical radio and hatch share a native stage");
                Call(view,"FinishPrologue");Need(FirstDaysSystem.Guided(view.Model.State)&&!FirstDaysSystem.PowerOn(view.Model.State),"Story starts with guided outage");
                view.OpenRoom("basement");Need(!view.RoomOverlayActive&&view.MovementEnabled,"Basement must be physically walkable on first day");
                view.SelectObject("generator");Need(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Choice: Подготовить запуск"),"First generator start opens hands-on task");
                Call(view,"OpenGeneratorSequence");Call(view,"ItemInput","diagnose",new Dictionary<string,object>{{"fault","fastening"}});Call(view,"ItemInput","isolate",null);Call(view,"CloseModal");Call(view,"ToolboxPickupForSmoke");Need(D.B(D.Map(D.Get(view.Model.State,"flags")),"generator_wrench_owned"),"physical toolbox supplies wrench");Call(view,"CloseModal");Call(view,"OpenItemInteraction","generator");Call(view,"ItemInput","tool",new Dictionary<string,object>{{"tool","wrench"}});
                Need(root.GetComponentsInChildren<PhysicalEquipmentInput>().Any(i=>i.name=="Wrench rotation input"),"Generator includes shared clockwise rotation input");
                for(int i=0;i<6;i++){Call(view,"ItemInput","turn",new Dictionary<string,object>{{"delta",45d}});Call(view,"ItemInput","regrip",null);}
                Need(root.GetComponentsInChildren<PhysicalEquipmentInput>().Any(s=>s.name=="Physical primer input"),"Generator pressure controlled by player");
                Need(root.GetComponentsInChildren<GeneratorMechanism>().Length==1,"Actual cellar equipment contains a 3D spanner and pressure needle");
                view.ReturnToCorridor();view.OpenRoom("bedroom");var bedroom=root.GetComponentInChildren<RoomStage>();Need(bedroom.ObjectTarget("Дежурство")?.Activate!=null,"Watch agreement belongs to the physical notebook");bedroom.ObjectTarget("Дежурство").Click();Need(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Opening watch: player"),"First watch includes the player's choice");
                view.Model.Perform("opening_skip");view.ReturnToCorridor();view.OpenRoom("bedroom");Need(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Other room angle button"),"Authored view switching remains available after the first-hour guidance");
                Call(view,"ShowImageSettings");Need(root.GetComponentsInChildren<Slider>().Any(s=>s.name.Contains("camera_grade"))&&root.GetComponentsInChildren<Slider>().Any(s=>s.name.Contains("camera_grain")),"Camera effects are separately adjustable");
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("FIRST_DAYS_UI_SMOKE_OK: native playable prologue, first-day cellar, draggable generator, watch agreement, patrol, adjustable camera");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif

