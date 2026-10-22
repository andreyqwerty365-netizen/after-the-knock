using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string rationCaptureDir;
        RationCrateInput heldRation;
        PointerEventData heldRationPointer;
        RationCrateInput RationInput(string part)=>modalUI?.GetComponentsInChildren<RationCrateInput>().FirstOrDefault(i=>i.Part==part);
        PointerEventData RationPointer(RationCrateInput input)
        {
            if(input==null)return null;
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();input.UpdateProjection();var bounds=input.HitShape.bounds;
            for(int y=0;y<19;y++)for(int x=0;x<19;x++)
            {
                Vector3 point=bounds.center+input.Eye.transform.right*bounds.extents.magnitude*(x-9)*.07f+input.Eye.transform.up*bounds.extents.magnitude*(y-9)*.07f;
                var data=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.Eye.WorldToScreenPoint(point),button=PointerEventData.InputButton.Left};
                if(!input.IsRaycastLocationValid(data.position,null))continue;
                if(!Application.isPlaying)return data;
                var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
                if(hits.Count>0&&hits[0].gameObject==input.gameObject)return data;
            }
            Debug.Log("RATION_POINTER_MISS: "+input.Part+" "+bounds);return null;
        }
        bool RationPointerClick(string part)
        {
            if(modalUI==null||UnityEngine.EventSystems.EventSystem.current==null)return false;
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();
            foreach(var control in modalUI.GetComponentsInChildren<RationCrateInput>())control.UpdateProjection();
            Canvas.ForceUpdateCanvases();
            var input=RationInput(part);var data=RationPointer(input);if(data==null)return false;
            var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
            if(hits.Count==0||hits[0].gameObject!=input.gameObject)return false;
            ExecuteEvents.Execute(hits[0].gameObject,data,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
            ExecuteEvents.Execute(hits[0].gameObject,data,ExecuteEvents.pointerUpHandler);return true;
        }
        bool RationComfortableLatchClick(string part)
        {
            var input=RationInput(part);if(input==null)return false;Canvas.ForceUpdateCanvases();Physics.SyncTransforms();foreach(var control in modalUI.GetComponentsInChildren<RationCrateInput>())control.UpdateProjection();Canvas.ForceUpdateCanvases();
            var bounds=PhysicalPointerHit.ScreenBounds(input.Eye,input.Target,input.HitShape);var point=new Vector2(bounds.xMax+8,bounds.center.y);var data=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=point,button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
            Debug.Log("RATION_LATCH_FIRST_PRESS: "+part+" actualBounds="+bounds+" pointer="+point+" target="+(hits.Count==0?"none":hits[0].gameObject.name));
            if(hits.Count==0||hits[0].gameObject!=input.gameObject)return false;ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerUpHandler);return Float(Model.RationCrateSnapshot(),part)>.999f;
        }
        bool RationPointerMove(string part,float amount)
        {
            var input=RationInput(part);var data=RationPointer(input);if(data==null)return false;
            ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
            ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.beginDragHandler);
            Vector2 origin=data.position,direction=part.StartsWith("latch_")?Vector2.up:input.DragDirection();
            for(int i=1;i<=24;i++){data.position=origin+direction*amount*Mathf.Max(90,Screen.height*.20f)*i/24;ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.dragHandler);}
            ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerUpHandler);return true;
        }
        bool RationPointerPlace(int index,string bin,bool keep)
        {
            var input=RationInput("package_"+index);var data=RationPointer(input);if(data==null)return false;
            ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
            ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.beginDragHandler);
            Vector2 origin=data.position,target=input.Eye.WorldToScreenPoint(activeRationCrate.BinPoint(bin));
            for(int i=1;i<=24;i++){data.position=Vector2.Lerp(origin,target,i/24f);ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.dragHandler);}
            if(keep){heldRation=input;heldRationPointer=data;}
            else{ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerUpHandler);}
            return true;
        }
        void RationRelease()
        {
            if(heldRation!=null){ExecuteEvents.Execute(heldRation.gameObject,heldRationPointer,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(heldRation.gameObject,heldRationPointer,ExecuteEvents.pointerUpHandler);}
            heldRation=null;heldRationPointer=null;
        }
        bool RationCheck(bool ok,string message)
        {
            if(ok)return true;
            Debug.LogError("RATION_CRATE_FAILED: "+message);CaptureBasementFrame(Path.Combine(rationCaptureDir,"failure.png"));File.WriteAllText(Path.Combine(rationCaptureDir,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message)));Application.Quit(1);return false;
        }
        IEnumerator RationSettle()
        {
            float end=Time.realtimeSinceStartup+4;
            while(activeRationCrate!=null&&!activeRationCrate.IsSettled&&Time.realtimeSinceStartup<end)yield return null;
            yield return new WaitForSecondsRealtime(.12f);
        }
        IEnumerator RationFrame(string name){yield return RationSettle();CaptureBasementFrame(Path.Combine(rationCaptureDir,name+".png"));}
        IEnumerator CaptureRationCrate(string dir)
        {
            rationCaptureDir=dir;Directory.CreateDirectory(dir);var stack=new Stack<IEnumerator>();stack.Push(CaptureRationCrateSteps());
            while(stack.Count>0)
            {
                bool more=false;object value=null;Exception error=null;
                try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){error=e;}
                if(error!=null){RationCheck(false,error.ToString());yield break;}
                if(!more){stack.Pop();continue;}
                if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        IEnumerator CaptureRationCrateSteps()
        {
            var args=Environment.GetCommandLineArgs();int widthIndex=Array.IndexOf(args,"-rationCaptureWidth"),heightIndex=Array.IndexOf(args,"-rationCaptureHeight");int width=1920,height=1080;if(widthIndex>=0&&widthIndex+1<args.Length)int.TryParse(args[widthIndex+1],out width);if(heightIndex>=0&&heightIndex+1<args.Length)int.TryParse(args[heightIndex+1],out height);
            Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            if(!TesterMode)gameObject.AddComponent<TesterBuildMarker>();
            Model.NewGame();Model.State["day"]=2;Model.State["minute"]=1000;Model.CampaignStatus();TimeCycleSystem.Begin(Model.State,Model.Content);Model.Content["events"]=new List<object>();BeginGame();ReturnToCorridor();OpenRoom("storage");
            var job=Model.DayJobs().First(j=>Float(Map(Get(j,"reward")),"food")>0);string id=Str(job,"id");OpenSupplyWorkDetail(id,"storage");yield return RationFrame("01_closed");
            if(!RationCheck(!RoomOverlayActive,"real storage overlay hides for visible physical sorting"))yield break;
            int minute=Int(Model.State,"minute");double energy=Model.Energy;string stocks=Json.Stringify(Map(Get(Model.State,"resources")));
            if(!RationCheck(!RationPointerMove("lid",1)&&!RationPointerPlace(0,"stock",false),"closed physical crate blocks lid and hidden packages"))yield break;
            if(!RationCheck(RationComfortableLatchClick("latch_left"),"left tiny latch accepts first click eight pixels beside its metal"))yield break;yield return RationSettle();
            if(!RationCheck(!RationPointerMove("lid",1)&&RationComfortableLatchClick("latch_right"),"both latches required; right tiny latch accepts first comfortable click"))yield break;yield return RationSettle();
            if(!RationCheck(RationPointerMove("lid",.43f),"lid slides partially"))yield break;yield return RationSettle();
            string save=Path.Combine(rationCaptureDir,"isolated-profile","ration-crate.json");if(!RationCheck(Model.SaveGame(save),"partial lid saves"))yield break;CloseModal();Destroy(rationCrate.gameObject);yield return null;
            if(!RationCheck(Model.LoadGame(save),"partial crate reloads"))yield break;Model.Content["events"]=new List<object>();OpenRoom("storage");OpenSupplyWorkDetail(id,"storage");yield return RationFrame("02_partial_reload");
            if(!RationCheck(Mathf.Abs(Float(Model.RationCrateSnapshot(),"lid")-.43f)<.0001f&&RationPointerMove("lid",1),"new actor restores exact partial lid and opens"))yield break;yield return RationFrame("03_open");
            string before=Json.Stringify(Model.RationCrateSnapshot());
            Vector3 packageOrigin=activeRationCrate.Part("package_2").position;
            if(!RationCheck(RationPointerPlace(2,"stock",true),"rear package can be picked first and dragged to freely chosen stock tray"))yield break;yield return new WaitForSecondsRealtime(1.35f);
            if(!RationCheck(Vector3.Distance(activeRationCrate.Part("package_2").position,packageOrigin)>.12f&&activeRationCrate.CheckClearances(),"first package actually lifts and travels above solid geometry"))yield break;
            RationRelease();yield return RationFrame("04_first_free_choice");
            if(!RationCheck(Str(Model.RationCrateSnapshot(),"package_2")=="stock"&&activeRationCrate.IsSettled,"destination is accepted independently of fixed package identity"))yield break;
            if(!RationCheck(RationPointerPlace(0,"reject",true),"another package can be freely assigned to separate tray"))yield break;yield return new WaitForSecondsRealtime(.45f);CaptureBasementFrame(Path.Combine(rationCaptureDir,"05_package_held.png"));
            var actor=activeRationCrate;var pose=actor.Part("package_0").localToWorldMatrix;string paused=Json.Stringify(Model.State);var modal=modalUI;OpenTesterFeedback();yield return new WaitForSecondsRealtime(.3f);
            if(!RationCheck(TesterFeedbackActive&&ReferenceEquals(modal,modalUI)&&pose==actor.Part("package_0").localToWorldMatrix&&paused==Json.Stringify(Model.State),"F2 freezes actual lifted package and preparation state"))yield break;CloseTesterFeedback();RationRelease();yield return RationSettle();
            if(!RationCheck(Str(Model.RationCrateSnapshot(),"package_0")=="reject", "one package placed exactly once after pause"))yield break;
            if(!RationCheck(Model.SaveGame(save),"partly sorted batch saves"))yield break;CloseModal();Destroy(rationCrate.gameObject);yield return null;
            if(!RationCheck(Model.LoadGame(save),"partly sorted batch reloads"))yield break;Model.Content["events"]=new List<object>();OpenRoom("storage");OpenSupplyWorkDetail(id,"storage");yield return RationSettle();
            if(!RationCheck(Str(Model.RationCrateSnapshot(),"package_0")=="reject"&&Str(Model.RationCrateSnapshot(),"package_2")=="stock","fresh actor preserves independently chosen package destinations"))yield break;
            before=Json.Stringify(Model.RationCrateSnapshot());if(!RationCheck(RationPointerPlace(1,"reject",false),"remaining package can be picked before choosing a full tray"))yield break;yield return RationSettle();
            if(!RationCheck(before==Json.Stringify(Model.RationCrateSnapshot()),"full separate tray returns package without changing selection"))yield break;
            if(!RationCheck(RationPointerPlace(1,"stock",false),"last package reaches remaining stock slot"))yield break;yield return RationFrame("06_sorted");
            if(!RationCheck(RationPointerMove("lid",-1),"empty crate lid closes"))yield break;yield return RationSettle();
            if(!RationCheck(RationPointerMove("latch_left",-1),"left latch closes"))yield break;yield return RationSettle();
            if(!RationCheck(RationPointerMove("latch_right",-1),"right latch closes"))yield break;yield return RationFrame("07_ready");
            if(!RationCheck(Bool(Model.RationCrateSnapshot(),"ready")&&activeRationCrate.CheckClearances()&&Int(Model.State,"minute")==minute&&Model.Energy==energy&&stocks==Json.Stringify(Map(Get(Model.State,"resources"))),"physical clearance and free preparation preserve all game costs"))yield break;
            string ready=Path.Combine(rationCaptureDir,"isolated-profile","ready-baseline.json");if(!RationCheck(Model.SaveGame(ready),"ready baseline saves"))yield break;
            var baseline=new GameModel(D.Clone(Model.Content),Path.Combine(rationCaptureDir,"isolated-profile","original-job"));baseline.NewGame();if(!RationCheck(baseline.LoadGame(ready),"original job baseline loads"))yield break;D.Map(D.Get(baseline.State,"flags"))["ration_crate_flow"]=false;baseline.Content["events"]=new List<object>();
            if(!RationCheck(baseline.Perform("day_job",AfterTheKnock.C.Obj("id",id)).Ok,"original job completes"))yield break;
            string expected=Json.Stringify(D.Map(D.Get(baseline.State,"resources")));FinishRationCrate();yield return null;
            if(!RationCheck(Bool(Model.RationCrateSnapshot(),"done")&&expected==Json.Stringify(Map(Get(Model.State,"resources")))&&!Model.DayJobs().Any(j=>Str(j,"id")==id),"explicit finish applies exact original job result once"))yield break;
            CaptureBasementFrame(Path.Combine(rationCaptureDir,"08_completed.png"));
            Model.State["day"]=Int(Model.State,"day")+1;Model.State["minute"]=1000;Model.CampaignStatus();TimeCycleSystem.Begin(Model.State,Model.Content);Model.Content["events"]=new List<object>();OpenRoom("storage");
            var nextJob=Model.DayJobs().First(j=>Float(Map(Get(j,"reward")),"food")>0);OpenSupplyWorkDetail(Str(nextJob,"id"),"storage");yield return RationSettle();
            if(!RationCheck(Bool(Model.RationCrateSnapshot(),"repeat")&&activeRationCrate.AnimationRate>1.6f&&!Bool(Model.RationCrateSnapshot(),"ready")&&Enumerable.Range(0,3).All(i=>Str(Model.RationCrateSnapshot(),"package_"+i)==""),"successful first batch enables faster next batch without automatically sorting its packages"))yield break;
            if(!RationCheck(RationPointerMove("latch_left",1),"faster repeat still requires actual manual latch"))yield break;yield return RationFrame("09_repeat_batch");
            if(!RationCheck(Float(Model.RationCrateSnapshot(),"latch_left")==1&&activeRationCrate.IsSettled,"repeat animation reaches actual opened latch"))yield break;
            File.WriteAllText(Path.Combine(rationCaptureDir,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",9,"isolatedProfile",true)));Debug.Log("RATION_CRATE_PLAYER_OK: actual latches, sliding lid, arbitrary package order and destinations, full tray return, lifted package, F2, fresh partial reload, original job once and faster manual repeat");Application.Quit();
        }
    }
}
