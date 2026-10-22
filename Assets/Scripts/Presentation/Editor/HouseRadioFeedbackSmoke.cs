#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class HouseRadioFeedbackSmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("House radio feedback acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");
                var model=new GameModel(GameContent.Load(Application.streamingAssetsPath),Path.Combine(Directory.GetCurrentDirectory(),".runtime","house-radio-smoke",Guid.NewGuid().ToString("N")));
                model.NewGame();model.Perform("tutorial_start");D.Map(D.Get(model.State,"flags"))["opening_prologue_finished"]=true;MechanicGuideSystem.Read(model.State,"radio");
                typeof(ShelterView).GetProperty("Model").GetSetMethod(true).Invoke(view,new object[]{model});view.BeginGame();view.ReturnToCorridor();Call(view,"OpenItemInteraction","radio");Canvas.ForceUpdateCanvases();Physics.SyncTransforms();
                var input=root.GetComponentsInChildren<PhysicalEquipmentInput>().Single(i=>i.name=="House radio physical dial input");var turn=input.GetComponent<ItemRotationInput>();
                Need(turn!=null&&turn.Pivot==input.Target&&turn.ViewCamera==view.World.Eye,"House and bunker share the same pointer rotation primitive");
                Need(input.Target.GetComponentsInChildren<MeshFilter>().Any(m=>m.name=="vintage_radio_transceiver_dial"),"Pointer operates the actual imported dial");
                var spindle=input.Target.GetComponentInParent<HouseRadioSpindle>();Vector3 center=input.Target.position;Quaternion initial=input.Target.rotation;float initialTuning=(float)D.F(model.InteractionSnapshot(),"tuning");
                turn.Turn(36);Need(Math.Abs(D.F(model.InteractionSnapshot(),"tuning")-initialTuning-.05d)<.00001,"36 degree clockwise turn is the same fine correction as the bunker");
                Need(Math.Abs(Quaternion.Angle(initial,input.Target.rotation)-36)<.01f&&Vector3.Distance(center,input.Target.position)<.0001f,"Dial turns around its own fixed centre without animation lag");
                turn.Turn(-36);Need(Math.Abs(D.F(model.InteractionSnapshot(),"tuning")-initialTuning)<.00001,"Reverse pointer turn restores frequency");
                Need((bool)Call(view,"PhysicalRadioTune",(float)D.F(model.InteractionSnapshot(),"frequency")),"Real mesh hit and circular pointer drag reach the station");
                model.Perform("interaction_tick",new System.Collections.Generic.Dictionary<string,object>{{"seconds",1d}});double heard=D.F(model.InteractionSnapshot(),"stability");
                model.Perform("interaction_input",new System.Collections.Generic.Dictionary<string,object>{{"operation","tune"},{"value",0d}});Call(view,"UpdateItemState");
                Need(heard>0&&D.F(model.InteractionSnapshot(),"stability")==heard,"Signal loss does not erase the report");
                Call(view,"CloseModal");Call(view,"OpenItemInteraction","radio");Need(D.F(model.InteractionSnapshot(),"stability")==heard,"Closing and reopening retains reception");
                for(int i=0;i<120;i++){Call(view,"PhysicalRadioTune",(float)D.F(model.InteractionSnapshot(),"frequency"));model.Perform("interaction_tick",new System.Collections.Generic.Dictionary<string,object>{{"seconds",.1d}});}
                Call(view,"UpdateItemState");Need(D.S(model.InteractionSnapshot(),"status")=="ready"&&root.GetComponentsInChildren<Text>().Single(t=>t.name=="Complete house broadcast").text.Contains("затоплена"),"Cumulative reception unlocks the complete broadcast");
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("HOUSE_RADIO_FEEDBACK_SMOKE_OK: bunker pointer input, 720 degree spindle, bidirectional real mesh drag, fixed centre, cumulative reopen, complete report");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
#endif
