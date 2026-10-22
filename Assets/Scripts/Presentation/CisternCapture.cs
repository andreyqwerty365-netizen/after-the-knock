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
        string cisternCaptureDirectory;
        CisternPartInput CisternInput(string part)=>modalUI?.GetComponentsInChildren<CisternPartInput>().FirstOrDefault(p=>p.name=="Cistern input: "+part);
        PointerEventData CisternPointer(CisternPartInput input)
        {
            if(input==null)return null;Canvas.ForceUpdateCanvases();Physics.SyncTransforms();input.UpdateProjection();var b=input.HitShape.bounds;
            for(int y=0;y<7;y++)for(int x=0;x<7;x++)
            {
                var position=b.center+input.Eye.transform.right*(b.extents.magnitude*(x-3)*.12f)+input.Eye.transform.up*(b.extents.magnitude*(y-3)*.12f);
                var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.Eye.WorldToScreenPoint(position),button=PointerEventData.InputButton.Left};
                if(!input.IsRaycastLocationValid(pointer.position,null))continue;if(!Application.isPlaying)return pointer;
                var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);if(hits.Count>0&&hits[0].gameObject==input.gameObject)return pointer;
            }
            Debug.Log("CISTERN_POINTER_MISS: "+input.name+" bounds="+b+" eye="+input.Eye.transform.position);return null;
        }
        bool CisternPointerMove(float amount)
        {
            var input=CisternInput("lid");var pointer=CisternPointer(input);if(pointer==null)return false;input.DrivenForCapture=true;
            try
            {
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);var origin=pointer.position;
                for(int i=1;i<=8;i++){pointer.position=origin+Vector2.up*amount*Mathf.Max(70,Screen.height*.18f)*i/8;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);}
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);return true;
            }
            finally{if(input!=null){ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);input.DrivenForCapture=false;}}
        }
        bool CisternPointerObserve(float seconds)
        {
            var input=CisternInput("water");var pointer=CisternPointer(input);if(pointer==null)return false;input.DrivenForCapture=true;
            try
            {
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
                for(float elapsed=0;elapsed<seconds-.0001f;elapsed+=.05f)
                {if(!input.AdvanceObservation(Mathf.Min(.05f,seconds-elapsed),pointer.position))return false;if(input.Value>=.999f)return true;}return true;
            }
            finally{if(input!=null){ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);input.DrivenForCapture=false;}}
        }
        bool CisternCaptureCheck(bool ok,string message)
        {
            if(ok)return true;
            if(!string.IsNullOrEmpty(cisternCaptureDirectory)){CaptureBasementFrame(Path.Combine(cisternCaptureDirectory,"failure.png"));File.WriteAllText(Path.Combine(cisternCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message)));}
            return CaptureCheck(false,message);
        }
        IEnumerator CaptureCistern(string directory)
        {
            cisternCaptureDirectory=directory;Directory.CreateDirectory(directory);var stack=new Stack<IEnumerator>();stack.Push(CaptureCisternSteps());
            while(stack.Count>0)
            {
                bool next=false;object value=null;Exception error=null;
                try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){error=e;}
                if(error!=null){CisternCaptureCheck(false,"cistern coroutine: "+error);yield break;}if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        IEnumerator CaptureCisternSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-cisternCaptureWidth"),hi=Array.IndexOf(args,"-cisternCaptureHeight");
            if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=Mathf.Clamp(w,640,3840);
            if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=Mathf.Clamp(h,480,2160);
            Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);
            if(!CisternCaptureCheck(Screen.width==width&&Screen.height==height,"actual Player resolution matches requested capture dimensions"))yield break;Model.NewGame();
            foreach(var command in new[]{AfterTheKnock.C.Obj("action","opening_start","payload",AfterTheKnock.C.Obj("manual_cycle",true)),AfterTheKnock.C.Obj("action","opening_main_breaker_enable"),AfterTheKnock.C.Obj("action","opening_cistern_inspection_enable"),AfterTheKnock.C.Obj("action","mainline_start"),AfterTheKnock.C.Obj("action","prologue_step","payload",AfterTheKnock.C.Obj("index",3)),AfterTheKnock.C.Obj("action","main_breaker_move","payload",AfterTheKnock.C.Obj("source","main_breaker","part","cover","value",1d)),AfterTheKnock.C.Obj("action","main_breaker_move","payload",AfterTheKnock.C.Obj("source","main_breaker","part","lever","value",1d)),AfterTheKnock.C.Obj("action","opening_arrive")})
            {var result=Model.Perform(D.S(command,"action"),AfterTheKnock.C.M(command,"payload"));if(!CisternCaptureCheck(result.Ok,D.S(command,"action")+": "+result.Message))yield break;}
            BeginGame();ReturnToCorridor();
            if(!CisternCaptureCheck(!Model.Perform("cistern_inspection_observe",AfterTheKnock.C.Obj("source","cistern","value",1d)).Ok,"Vera gate rejects premature water observation"))yield break;
            foreach(string topic in new[]{"sit","plan"})if(!CisternCaptureCheck(Model.Perform("conversation_question",AfterTheKnock.C.Obj("npc","vera","topic",topic)).Ok,"Vera introduces inspection: "+topic))yield break;
            World.SyncCistern(Model.CisternInspectionSnapshot());World.FocusPointForCapture("cistern");yield return null;
            var beforePosition=World.Eye.transform.position;var beforeRotation=World.Eye.transform.rotation;float beforeFov=World.Eye.fieldOfView;int minute=Int(Model.State,"minute");string stock=Json.Stringify(Map(Get(Model.State,"resources")));
            SelectObject("cistern");yield return new WaitForSecondsRealtime(.2f);
            var inspection=World.Cistern.InspectionLight;Debug.Log("CISTERN_VISUAL: enabled="+inspection.enabled+" intensity="+inspection.intensity+" range="+inspection.range+" lightPos="+inspection.transform.position+" camera="+World.Eye.transform.position+" pixelLights="+QualitySettings.pixelLightCount+" shader="+World.Cistern.Lid.GetComponentInChildren<MeshRenderer>().sharedMaterial.shader.name+" lightMask="+inspection.cullingMask+" layer="+World.Cistern.Lid.GetComponentInChildren<MeshRenderer>().gameObject.layer);
            CaptureBasementFrame(Path.Combine(cisternCaptureDirectory,"01_closed.png"));
            if(!CisternCaptureCheck(!CisternPointerObserve(.8f)&&!Model.Perform("opening_check_water").Ok,"metal lid hides water and blocks textual shortcut"))yield break;
            if(!CisternCaptureCheck(CisternPointerMove(.42f),"real pointer partly lifts lid"))yield break;yield return new WaitForSecondsRealtime(.15f);
            string save=Path.Combine(cisternCaptureDirectory,"isolated-profile","cistern-progress.json");Directory.CreateDirectory(Path.GetDirectoryName(save));if(!CisternCaptureCheck(Model.SaveGame(save),"partial lid saves"))yield break;
            CloseModal();if(!CisternCaptureCheck(Vector3.Distance(beforePosition,World.Eye.transform.position)<.001f&&Quaternion.Angle(beforeRotation,World.Eye.transform.rotation)<.01f&&Mathf.Abs(beforeFov-World.Eye.fieldOfView)<.001f,"closing restores original camera"))yield break;
            if(!CisternCaptureCheck(Model.LoadGame(save)&&Mathf.Abs(Float(Model.CisternInspectionSnapshot(),"lid")-.42f)<.01f&&!Bool(Model.CisternInspectionSnapshot(),"checked"),"reload preserves partial lid without story commit"))yield break;
            SelectObject("cistern");yield return new WaitForSecondsRealtime(.15f);CaptureBasementFrame(Path.Combine(cisternCaptureDirectory,"02_partial_reload.png"));
            if(!CisternCaptureCheck(CisternPointerMove(1f),"reloaded lid remains directly draggable"))yield break;yield return new WaitForSecondsRealtime(.2f);
            if(!CisternCaptureCheck(CisternPointerObserve(.3f)&&!Bool(Model.CisternInspectionSnapshot(),"checked")&&Float(Model.CisternInspectionSnapshot(),"progress")>.2f,"short physical hold records partial observation"))yield break;
            var waterInput=CisternInput("water");var hover=CisternPointer(waterInput);if(hover!=null)ExecuteEvents.Execute(waterInput.gameObject,hover,ExecuteEvents.pointerEnterHandler);yield return new WaitForSecondsRealtime(.2f);
            CaptureBasementFrame(Path.Combine(cisternCaptureDirectory,"03_partial_observation.png"));if(hover!=null)ExecuteEvents.Execute(waterInput.gameObject,hover,ExecuteEvents.pointerExitHandler);CloseModal();
            if(!CisternCaptureCheck(!Bool(Model.CisternInspectionSnapshot(),"checked"),"closing does not finish interrupted observation"))yield break;
            SelectObject("cistern");yield return new WaitForSecondsRealtime(.15f);
            if(!CisternCaptureCheck(CisternPointerObserve(.55f)&&Bool(Model.CisternInspectionSnapshot(),"checked"),"resumed visible-water pointer completes existing story action"))yield break;
            int count=List(Get(Model.State,"journal")).Select(Map).Count(e=>Str(e,"id")=="opening_cistern_check");if(!CisternCaptureCheck(count==1&&OpeningSystem.NextStep(Model.State)=="fuel","water story is committed exactly once before fuel"))yield break;
            CaptureBasementFrame(Path.Combine(cisternCaptureDirectory,"04_water_checked.png"));if(!CisternCaptureCheck(CisternPointerMove(-1f),"checked cistern can close"))yield break;CloseModal();SelectObject("cistern");yield return new WaitForSecondsRealtime(.15f);
            if(!CisternCaptureCheck(CisternPointerMove(1f)&&List(Get(Model.State,"journal")).Select(Map).Count(e=>Str(e,"id")=="opening_cistern_check")==1,"checked cistern can reopen without duplicate story"))yield break;CloseModal();
            if(!CisternCaptureCheck(minute==Int(Model.State,"minute")&&stock==Json.Stringify(Map(Get(Model.State,"resources"))),"hand gestures add no game time or resource costs"))yield break;
            Debug.Log("CISTERN_PLAYER_OK: real lid and water pointers, covered reject, interrupted hold, partial save/reload, exactly-once existing water commit, reopening, camera restoration");File.WriteAllText(Path.Combine(cisternCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",4,"isolatedProfile",true,"width",width,"height",height)));Application.Quit();
        }
    }
}
