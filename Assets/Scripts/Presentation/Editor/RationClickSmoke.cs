#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public static class RationClickSmoke
    {
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException("RATION_CLICK: "+message);}
        static RationCrateMechanism Actor(ShelterView view)=>(RationCrateMechanism)typeof(ShelterView).GetField("activeRationCrate",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static int Held(RationCrateMechanism actor)=>(int)typeof(RationCrateMechanism).GetField("held",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(actor);
        static void Render(ShelterView view)
        {
            var events=view.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>();
            if(UnityEngine.EventSystems.EventSystem.current==null)typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(events,null);
            foreach(var raycaster in view.GetComponentsInChildren<BaseRaycaster>(true))if(!RaycasterManager.GetRaycasters().Contains(raycaster))typeof(BaseRaycaster).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(raycaster,null);
            var canvas=view.GetComponentInChildren<RationCrateInput>().GetComponentInParent<Canvas>();var mode=canvas.renderMode;var eye=canvas.worldCamera;float distance=canvas.planeDistance;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=view.World.Eye;canvas.planeDistance=.3f;Canvas.ForceUpdateCanvases();view.World.Eye.Render();
            canvas.renderMode=mode;canvas.worldCamera=eye;canvas.planeDistance=distance;Canvas.ForceUpdateCanvases();
        }
        static void Click(ShelterView view,string part)
        {
            var input=view.GetComponentsInChildren<RationCrateInput>().SingleOrDefault(i=>i.Part==part);
            Need(input!=null,"visible input exists for "+part);
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();
            foreach(var control in view.GetComponentsInChildren<RationCrateInput>())control.UpdateProjection();
            Canvas.ForceUpdateCanvases();
            Render(view);
            var data=(PointerEventData)Call(view,"RationPointer",input);
            Need(data!=null,"physical input is reachable: "+part);
            var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
            Need(hits.Count>0&&hits[0].gameObject==input.gameObject,"EventSystem reaches "+part+"; first="+(hits.Count>0?hits[0].gameObject.name:"none"));
            ExecuteEvents.Execute(hits[0].gameObject,data,ExecuteEvents.pointerDownHandler);
            Need(input.PointerActivated,"pointer down accepted for "+part);
            ExecuteEvents.Execute(hits[0].gameObject,data,ExecuteEvents.pointerUpHandler);
        }
        static void DragUp(ShelterView view,string part)
        {
            var input=view.GetComponentsInChildren<RationCrateInput>().Single(i=>i.Part==part);Render(view);
            var pointer=(PointerEventData)Call(view,"RationPointer",input);Need(pointer!=null,"latch accepts the starting pointer: "+part);
            Vector2 origin=pointer.position;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);Need(input.PointerActivated,"latch begins upward drag: "+part);
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
            pointer.position=origin+Vector2.up*Mathf.Max(90,Screen.height*.20f);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);
            Need(D.F(view.Model.RationCrateSnapshot(),part)>.999,"upward screen-space drag opens latch: "+part);
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Ration click regression");var view=root.AddComponent<ShelterView>();Call(view,"Start");
                view.Model.NewGame();view.Model.State["day"]=2;view.Model.State["minute"]=1000;view.Model.Content["events"]=new List<object>();view.Model.CampaignStatus();
                view.OpenRoom("storage");var job=view.Model.DayJobs().First(j=>D.F(D.Map(D.Get(j,"reward")),"food")>0);Call(view,"OpenSupplyWorkDetail",D.S(job,"id"),"storage");
                if(UnityEngine.EventSystems.EventSystem.current==null)typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(),null);
                Render(view);
                DragUp(view,"latch_left");DragUp(view,"latch_right");Need((bool)Call(view,"RationPointerMove","lid",1f),"drag opens lid after upward latch pulls");
                var actor=Actor(view);string before=Json.Stringify(view.Model.State);
                Click(view,"package_1");
                Need(Held(actor)==1,"any package can be picked first and remains lifted after release");
                Need(before==Json.Stringify(view.Model.State),"pickup is free and never commits a placement");
                Click(view,"reject_destination");
                Need(Held(actor)==-1&&D.S(view.Model.RationCrateSnapshot(),"package_1")=="reject","player chooses separate tray independently of fixed package index");
                before=Json.Stringify(view.Model.State);Click(view,"package_2");Click(view,"reject_destination");
                Need(Held(actor)==-1&&before==Json.Stringify(view.Model.State),"full separate tray returns package without state or cost mutation");
                Click(view,"package_2");Click(view,"stock_destination");Click(view,"package_0");Click(view,"stock_destination");
                Click(view,"package_1");Click(view,"package_1");
                Need(D.S(view.Model.RationCrateSnapshot(),"package_1")=="","second click on an already sorted held package returns it to crate and frees its tray");
                Click(view,"package_0");Click(view,"reject_destination");Click(view,"package_1");Click(view,"stock_destination");
                Click(view,"lid");Click(view,"latch_left");Click(view,"latch_right");
                Need(D.B(view.Model.RationCrateSnapshot(),"ready"),"ordinary clicks close lid and both latches");
                Need(actor.CheckClearances(),"sorted packages rest on their trays");
                Debug.Log("RATION_CLICK_SMOKE_OK: real EventSystem arbitrary pickup/order/destination, full tray return, revised choice, free preparation, retained drag and click lid/latches");
                UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
        public static void RunPadding()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Ration destination click regression");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.Model.NewGame();view.Model.State["day"]=2;view.Model.State["minute"]=1000;view.Model.Content["events"]=new System.Collections.Generic.List<object>();view.Model.CampaignStatus();view.OpenRoom("storage");var job=view.Model.DayJobs().First(entry=>D.F(D.Map(D.Get(entry,"reward")),"food")>0);Call(view,"OpenSupplyWorkDetail",D.S(job,"id"),"storage");
                foreach(string part in new[]{"latch_left","latch_right","lid"})Need(view.Model.Perform("ration_crate_move",new System.Collections.Generic.Dictionary<string,object>{{"source","ration_crate"},{"part",part},{"value",1d}}).Ok,"Fixture opens actual crate "+part);
                var inputs=root.GetComponentsInChildren<RationCrateInput>();var destination=inputs.Single(input=>input.Part=="stock_destination");var actor=destination.Mechanism;actor.Apply(view.Model.RationCrateSnapshot(),true);
                var events=root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>();typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(events,null);foreach(var raycaster in root.GetComponentsInChildren<BaseRaycaster>(true))typeof(BaseRaycaster).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(raycaster,null);
                var canvas=destination.GetComponentInParent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=view.World.Eye;canvas.planeDistance=.3f;Canvas.ForceUpdateCanvases();view.World.Eye.Render();canvas.renderMode=RenderMode.ScreenSpaceOverlay;Canvas.ForceUpdateCanvases();
                string before=Json.Stringify(view.Model.RationCrateSnapshot()),stocks=Json.Stringify(D.Get(view.Model.State,"resources"));int minute=D.I(view.Model.State,"minute");double energy=view.Model.Energy;
                Need((bool)Call(view,"RationPointerClick","package_2")&&actor.CarriedPackage==2,"Real EventSystem click picks package");Canvas.ForceUpdateCanvases();Physics.SyncTransforms();foreach(var input in inputs)input.UpdateProjection();Canvas.ForceUpdateCanvases();
                var bounds=PhysicalPointerHit.ScreenBounds(destination.Eye,destination.Target,destination.HitShape);var point=new Vector2(bounds.xMin-8,bounds.center.y);Need(actor.BinAt(point,destination.Eye)=="","Regression click is eight pixels outside the strict tray floor collider");Need(destination.IsRaycastLocationValid(point,null),"Tray intentionally accepts the comfortable padded click");
                var pointer=new PointerEventData(events){position=point,button=PointerEventData.InputButton.Left};var hits=new System.Collections.Generic.List<RaycastResult>();events.RaycastAll(pointer,hits);Need(hits.Count>0&&hits[0].gameObject==destination.gameObject,"Actual EventSystem routes padded click to stock tray");ExecuteEvents.Execute(destination.gameObject,pointer,ExecuteEvents.pointerDownHandler);Need(destination.PointerActivated,"Padded tray click begins on first press");ExecuteEvents.Execute(destination.gameObject,pointer,ExecuteEvents.pointerUpHandler);
                Need(actor.CarriedPackage==-1,"Releasing an accepted padded destination click must place or return the held package");Need(D.S(view.Model.RationCrateSnapshot(),"package_2")=="stock"&&stocks==Json.Stringify(D.Get(view.Model.State,"resources"))&&minute==D.I(view.Model.State,"minute")&&energy==view.Model.Energy,"Padded click accepts freely chosen stock tray without time, energy or resource costs");
                Debug.Log("RATION_CLICK_PADDING_SMOKE_OK: actual EventSystem padded destination press and release agree; freely chosen tray preserves time, energy and stock resources");UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
