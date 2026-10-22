using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string mapCaptureDirectory;
        MapPartInput MapInput(string part)=>modalUI?.GetComponentsInChildren<MapPartInput>().FirstOrDefault(i=>i.Part==part);
        PointerEventData MapPointer(MapPartInput input)
        {
            if(input==null)return null;Canvas.ForceUpdateCanvases();Physics.SyncTransforms();input.UpdateProjection();var b=input.HitShape.bounds;
            for(int y=0;y<9;y++)for(int x=0;x<9;x++)
            {
                var position=b.center+input.Eye.transform.right*b.extents.magnitude*(x-4)*.12f+input.Eye.transform.up*b.extents.magnitude*(y-4)*.12f;
                var p=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.Eye.WorldToScreenPoint(position),button=PointerEventData.InputButton.Left};if(!input.IsRaycastLocationValid(p.position,null))continue;if(!Application.isPlaying)return p;
                var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(p,hits);if(hits.Count>0&&hits[0].gameObject==input.gameObject)return p;
            }
            Debug.Log("MAP_POINTER_MISS: "+input.Part+" bounds="+b+" eye="+input.Eye.transform.position);return null;
        }
        bool MapPointerMove(string part,float amount)
        {
            var input=MapInput(part);var pointer=MapPointer(input);if(pointer==null)return false;
            try
            {
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);var origin=pointer.position;var direction=part=="first"?Vector2.left:Vector2.right;
                for(int i=1;i<=8;i++){pointer.position=origin+direction*amount*Mathf.Max(80,Screen.height*.22f)*i/8;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);}ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);return true;
            }
            finally{if(input!=null)ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);}
        }
        bool MapPointerSelect(string route)
        {
            var input=MapInput("marker");var pointer=MapPointer(input);if(pointer==null||!mapInspectionMechanism.Destinations.ContainsKey(route))return false;
            try
            {
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
                Vector2 origin=pointer.position,target=input.Eye.WorldToScreenPoint(mapInspectionMechanism.transform.TransformPoint(mapInspectionMechanism.Destinations[route]));
                for(int i=1;i<=8;i++){pointer.position=Vector2.Lerp(origin,target,i/8f);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);}ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);return (storyMapContext?Str(Map(Get(Model.State,"flags")),"story_items_map_last"):Str(Model.MapInspectionSnapshot(),"route"))==route;
            }
            finally{if(input!=null)ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);}
        }
        bool MapCaptureCheck(bool ok,string message)
        {
            if(ok)return true;if(!string.IsNullOrEmpty(mapCaptureDirectory)){CaptureBasementFrame(Path.Combine(mapCaptureDirectory,"failure.png"));File.WriteAllText(Path.Combine(mapCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message)));}return CaptureCheck(false,message);
        }
        IEnumerator MapFrame(string name){yield return new WaitForSecondsRealtime(.2f);CaptureBasementFrame(Path.Combine(mapCaptureDirectory,name+".png"));}
        IEnumerator CaptureMapInspection(string directory)
        {
            mapCaptureDirectory=directory;Directory.CreateDirectory(directory);var stack=new Stack<IEnumerator>();stack.Push(CaptureMapInspectionSteps());
            while(stack.Count>0)
            {
                bool next=false;object value=null;Exception error=null;try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){error=e;}
                if(error!=null){MapCaptureCheck(false,"map coroutine: "+error);yield break;}if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        IEnumerator CaptureMapInspectionSteps()
        {
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.5f);Model.NewGame();
            Model.State["day"]=14;var flags=Map(Get(Model.State,"flags"));foreach(var resource in Map(Get(Model.State,"resources")).Keys.ToArray())Map(Get(Model.State,"resources"))[resource]=100d;
            foreach(var route in List(Get(Map(Get(Model.Campaign,"finale")),"routes")).Select(Map))foreach(var flag in List(Get(Map(Get(route,"requirements")),"flags")))flags[Convert.ToString(flag)]=true;
            Model.State["generator"]=90d;Map(Get(Model.State,"weather"))["danger"]=false;BeginGame();ReturnToCorridor();yield return null;
            var eyePosition=World.Eye.transform.position;var eyeRotation=World.Eye.transform.rotation;float eyeFov=World.Eye.fieldOfView;int minute=Int(Model.State,"minute");double energy=Model.Energy;string resourcesBefore=Json.Stringify(Map(Get(Model.State,"resources")));
            SelectObject("map");yield return MapFrame("01_folded");if(!MapCaptureCheck(!MapPointerMove("first",1)&&!MapPointerSelect("boardwalk"),"clip and folds block premature gestures"))yield break;
            if(!MapCaptureCheck(MapPointerMove("clip",1)&&MapPointerMove("first",.38f),"real pointer moves clip and first fold partly"))yield break;yield return MapFrame("02_partial_fold");
            if(!MapCaptureCheck(!MapPointerMove("second",1),"first fold blocks second"))yield break;
            string save=Path.Combine(mapCaptureDirectory,"isolated-profile","map-progress.json");Directory.CreateDirectory(Path.GetDirectoryName(save));if(!MapCaptureCheck(Model.SaveGame(save),"partial map saves"))yield break;
            var actor=mapInspectionMechanism;CloseModal();Destroy(actor.gameObject);yield return null;if(!MapCaptureCheck(Model.LoadGame(save)&&Mathf.Abs(Float(Model.MapInspectionSnapshot(),"first")-.38f)<.03f,"partial map reloads"))yield break;SelectObject("map");yield return MapFrame("03_fresh_reload");
            if(!MapCaptureCheck(MapPointerMove("first",1)&&MapPointerMove("second",1),"actual remaining paper folds unfold"))yield break;yield return MapFrame("04_unfolded");
            if(!MapCaptureCheck(MapPointerSelect("boardwalk")&&Str(Model.State,"ending")==""&&Model.FinaleSnapshot().Count==0,"marker selects route without leaving"))yield break;yield return MapFrame("05_boardwalk");
            if(!MapCaptureCheck(MapPointerSelect("service_hatch")&&Str(Model.MapInspectionSnapshot(),"route")=="service_hatch","marker changes route"))yield break;yield return MapFrame("06_service_hatch");
            if(!MapCaptureCheck(!MapPointerMove("first",-1)&&MapPointerMove("second",-1)&&!MapPointerSelect("boardwalk"),"reverse folding is sequential and hides marker"))yield break;yield return new WaitForSecondsRealtime(.3f);
            if(!MapCaptureCheck(MapPointerMove("first",-1)&&MapPointerMove("clip",-1),"map folds and can be secured again"))yield break;CloseModal();
            if(!MapCaptureCheck(Vector3.Distance(eyePosition,World.Eye.transform.position)<.001f&&Quaternion.Angle(eyeRotation,World.Eye.transform.rotation)<.01f&&Mathf.Abs(eyeFov-World.Eye.fieldOfView)<.001f&&!mapInspectionMechanism.InspectionLight.enabled,"camera restores and reading light stops"))yield break;
            if(!MapCaptureCheck(minute==Int(Model.State,"minute")&&energy==Model.Energy&&resourcesBefore==Json.Stringify(Map(Get(Model.State,"resources"))),"gestures are free of time energy resources"))yield break;
            SelectObject("map");yield return null;if(!MapCaptureCheck(MapPointerMove("clip",1)&&MapPointerMove("first",1)&&MapPointerMove("second",1)&&MapPointerSelect("service_hatch"),"saved marker can be replanned on reopened sheet"))yield break;yield return new WaitForSecondsRealtime(.25f);
            var confirm=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Map confirm departure");if(!MapCaptureCheck(confirm!=null&&confirm.interactable&&CaptureClick(confirm.gameObject)&&Str(Model.FinaleSnapshot(),"route")=="service_hatch"&&Str(Model.State,"ending")=="","explicit confirmation begins existing finale preparation"))yield break;
            Debug.Log("MAP_INSPECTION_PLAYER_OK: real clip, sequential folds, fresh partial reload, marker replanning, reverse folds, camera, no gesture costs, existing explicit departure");File.WriteAllText(Path.Combine(mapCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",6,"isolatedProfile",true)));Application.Quit();
        }
    }
}
