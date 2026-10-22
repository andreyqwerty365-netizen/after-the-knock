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
        string fuelCaptureDirectory;
        FuelPartInput FuelInput(string part)=>modalUI?.GetComponentsInChildren<FuelPartInput>().FirstOrDefault(p=>p.Part==part);
        PointerEventData FuelPointer(FuelPartInput input)
        {
            if(input==null)return null;Canvas.ForceUpdateCanvases();Physics.SyncTransforms();input.UpdateProjection();var b=input.HitShape.bounds;
            for(int y=0;y<9;y++)for(int x=0;x<9;x++)
            {
                var position=b.center+input.Eye.transform.right*(b.extents.magnitude*(x-4)*.14f)+input.Eye.transform.up*(b.extents.magnitude*(y-4)*.14f);
                var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.Eye.WorldToScreenPoint(position),button=PointerEventData.InputButton.Left};
                if(!input.IsRaycastLocationValid(pointer.position,null))continue;if(!Application.isPlaying)return pointer;
                var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);if(hits.Count>0&&hits[0].gameObject==input.gameObject)return pointer;
            }
            Debug.Log("FUEL_POINTER_MISS: "+input.name+" bounds="+b+" eye="+input.Eye.transform.position);return null;
        }
        bool FuelPointerMove(string part,float amount)
        {
            var input=FuelInput(part);var pointer=FuelPointer(input);if(pointer==null)return false;
            try
            {
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);var origin=pointer.position;
                Vector2 center=input.Eye.WorldToScreenPoint(input.Target.position),radial=origin-center;float angle=Mathf.Atan2(radial.y,radial.x),radius=Mathf.Max(28,radial.magnitude);
                if(part=="cap"){pointer.position=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);}
                for(int i=1;i<=72;i++){float a=angle+amount*Mathf.PI*2*i/72;pointer.position=part=="cap"?center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius:origin+Vector2.up*Mathf.Max(70,Screen.height*.18f)*amount*i/72;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);}
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);return true;
            }
            finally{if(input!=null)ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);}
        }
        bool FuelPointerRadial(string part,bool tap=false)
        {
            var input=FuelInput(part);var pointer=FuelPointer(input);if(pointer==null)return false;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
            if(!tap){Vector2 center=input.Eye.WorldToScreenPoint(input.Target.position),radial=pointer.position-center;if(radial.sqrMagnitude<.01f)radial=Vector2.right;for(int i=1;i<=24;i++){pointer.position=center+radial.normalized*(radial.magnitude+i*5);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);}}
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);return true;
        }
        bool FuelCaptureCheck(bool ok,string message)
        {
            if(ok)return true;if(!string.IsNullOrEmpty(fuelCaptureDirectory)){CaptureBasementFrame(Path.Combine(fuelCaptureDirectory,"failure.png"));File.WriteAllText(Path.Combine(fuelCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message)));}return CaptureCheck(false,message);
        }
        IEnumerator FuelFrame(string name){yield return new WaitForSecondsRealtime(.2f);CaptureBasementFrame(Path.Combine(fuelCaptureDirectory,name+".png"));}
        IEnumerator CaptureFuelInspection(string directory)
        {
            fuelCaptureDirectory=directory;Directory.CreateDirectory(directory);var stack=new Stack<IEnumerator>();stack.Push(CaptureFuelInspectionSteps());
            while(stack.Count>0)
            {
                bool next=false;object value=null;Exception error=null;try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){error=e;}
                if(error!=null){FuelCaptureCheck(false,"fuel coroutine: "+error);yield break;}if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        IEnumerator CaptureFuelInspectionSteps()
        {
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);PrepareAuthoredPrologue();ShowPrologueScene(3);yield return null;
            if(!FuelCaptureCheck(BreakerPointerMove("cover",1)&&BreakerPointerMove("lever",1),"existing breaker powers house"))yield break;FinishAuthoredPrologue();yield return null;
            foreach(string topic in new[]{"sit","plan"})if(!FuelCaptureCheck(Model.Perform("conversation_question",AfterTheKnock.C.Obj("npc","vera","topic",topic)).Ok,"Vera starts inspection: "+topic))yield break;
            SelectObject("pump");yield return null;if(!FuelCaptureCheck(CisternPointerMove(1)&&CisternPointerObserve(.8f),"existing water inspection"))yield break;CloseModal();
            var eyePosition=World.Eye.transform.position;var eyeRotation=World.Eye.transform.rotation;float eyeFov=World.Eye.fieldOfView;int minute=Int(Model.State,"minute");double energy=Model.Energy;string stock=Json.Stringify(Map(Get(Model.State,"resources")));
            SelectObject("generator");yield return FuelFrame("01_closed");if(!FuelCaptureCheck(!FuelPointerMove("rod",1)&&!Model.Perform("opening_check_fuel").Ok,"sealed cap blocks probe and text shortcut"))yield break;
            if(!FuelCaptureCheck(FuelPointerMove("cap",.46f),"real circular pointer partly unscrews cap"))yield break;yield return FuelFrame("02_partial_cap");
            string save=Path.Combine(fuelCaptureDirectory,"isolated-profile","fuel-progress.json");Directory.CreateDirectory(Path.GetDirectoryName(save));if(!FuelCaptureCheck(Model.SaveGame(save),"partial cap saves"))yield break;
            var actor=World.FuelInspection;CloseModal();World.Points.Remove("fuel_inspection");Destroy(actor.gameObject);yield return null;
            if(!FuelCaptureCheck(Model.LoadGame(save)&&Mathf.Abs(Float(Model.FuelInspectionSnapshot(),"cap")-.46f)<.03f,"partial cap reloads"))yield break;
            SelectObject("generator");yield return FuelFrame("03_fresh_reload");if(!FuelCaptureCheck(FuelPointerMove("cap",1),"fresh geometry remains rotatable"))yield break;
            if(!FuelCaptureCheck(FuelPointerMove("rod",1)&&Bool(Model.FuelInspectionSnapshot(),"observed")&&!Bool(Model.FuelInspectionSnapshot(),"checked")&&FirstDaysSystem.PowerOn(Model.State),"pull exposes fuel marks without early outage"))yield break;yield return FuelFrame("04_probe_out");
            if(!FuelCaptureCheck(!FuelPointerMove("cap",-1),"raised probe blocks closure"))yield break;
            if(!FuelCaptureCheck(FuelPointerMove("rod",-1),"real pointer returns probe"))yield break;yield return FuelFrame("05_probe_returned");
            if(!FuelCaptureCheck(FuelPointerMove("cap",-1)&&Bool(Model.FuelInspectionSnapshot(),"checked")&&!FirstDaysSystem.PowerOn(Model.State)&&Str(Model.State,"visitor")=="lev","sealing commits inspection then outage and Lev"))yield break;yield return FuelFrame("06_sealed");
            var lamp=World.FuelInspection.InspectionLight;CloseModal();
            if(!FuelCaptureCheck(!lamp.enabled&&Vector3.Distance(eyePosition,World.Eye.transform.position)<.001f&&Quaternion.Angle(eyeRotation,World.Eye.transform.rotation)<.01f&&Mathf.Abs(eyeFov-World.Eye.fieldOfView)<.001f,"camera and inspection lamp restore"))yield break;
            if(!FuelCaptureCheck(minute==Int(Model.State,"minute")&&energy==Model.Energy&&stock==Json.Stringify(Map(Get(Model.State,"resources"))),"hand gestures add no time, energy or resource costs"))yield break;
            int entries=List(Get(Model.State,"journal")).Select(Map).Count(e=>Str(e,"id")=="opening_fuel_check");if(!FuelCaptureCheck(entries==1,"exactly one existing fuel journal entry"))yield break;
            Debug.Log("FUEL_INSPECTION_PLAYER_OK: real circular cap, raised probe pull-return, partial fresh reload, physical gates, sealed outage, camera and resources");File.WriteAllText(Path.Combine(fuelCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",6,"isolatedProfile",true)));Application.Quit();
        }
    }
}

