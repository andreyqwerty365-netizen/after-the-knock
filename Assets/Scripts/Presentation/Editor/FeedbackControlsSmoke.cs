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
    public static class FeedbackControlsSmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new Exception("FEEDBACK_CONTROLS_FAIL: "+message);}
        static void Call(ShelterView view,string method,params object[] args){typeof(ShelterView).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,args);}
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Feedback controls acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.BeginGame();
                view.Model.Perform("opening_start");
                foreach(var flag in new[]{"opening_vera","generator_started","opening_radio","opening_sky","opening_ration","guide_read_rest","guide_read_watch","guide_read_radio"})D.Map(D.Get(view.Model.State,"flags"))[flag]=true;
                view.OpenRoom("bedroom");Call(view,"OpenRoomTask","rest","bedroom");
                var rest=root.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Choice: Отправить отдыхать: "));rest.onClick.Invoke();
                Need(D.B(D.Map(D.Get(view.Model.State,"flags")),"opening_prepared"),"Room rest assignment completes first-night preparation");
                Call(view,"OpenRoomTask","watch","bedroom");
                var watch=root.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Choice: Поручить: "));Need(watch.interactable,"Rest can be changed to watch from room UI");watch.onClick.Invoke();
                var cancel=root.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Choice: Отменить поручение: "));cancel.onClick.Invoke();
                Need(!D.List(D.Get(view.Model.State,"tasks")).Any(t=>D.S(D.Map(t),"npc")=="vera"),"Cancellation removes the actual assignment");
                root.GetComponentsInChildren<Button>().Single(b=>b.name.StartsWith("Choice: Поручить: ")).onClick.Invoke();
                Call(view,"SleepDialog");root.GetComponentsInChildren<Button>().Single(b=>b.name=="Choice: Спать 8 часов").onClick.Invoke();
                Need(D.S(view.Model.State,"visitor")=="lev","Room assignment and player sleep reach the first visitor");
                view.ReturnToCorridor();Call(view,"OpenItemInteraction","radio");Canvas.ForceUpdateCanvases();
                var dial=root.GetComponentsInChildren<PhysicalEquipmentInput>().Single(s=>s.name=="House radio physical dial input");Need(dial.Target!=null&&dial.HitShape!=null&&dial.Mode=="rotate","House tuning uses a real animated spindle with mesh hit filtering");
                foreach(float value in new[]{0f,.5f,1f}){view.Model.Perform("interaction_input",new System.Collections.Generic.Dictionary<string,object>{{"operation","tune"},{"value",value}});Need(Math.Abs(D.F(view.Model.InteractionSnapshot(),"tuning")-value)<.001,"Radio retains bounded bidirectional tuning");}
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("FEEDBACK_CONTROLS_OK: room rest/watch replacement, cancellation, sleep to first knock, bounded physical radio spindle");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif
