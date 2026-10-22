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
        ToolboxPartInput ToolboxInput(string part){return modalUI?.GetComponentsInChildren<ToolboxPartInput>().FirstOrDefault(i=>i.name=="Toolbox input: "+part);}
        PointerEventData ToolboxPointer(ToolboxPartInput input)
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();input.UpdateProjection();
            var b=input.HitShape.bounds;var eye=input.Eye;
            for(int y=0;y<5;y++)for(int x=0;x<5;x++)
            {
                Vector3 p=b.center+eye.transform.right*(b.extents.magnitude*(x-2)*.18f)+eye.transform.up*(b.extents.magnitude*(y-2)*.18f);
                var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=eye.WorldToScreenPoint(p),button=PointerEventData.InputButton.Left};
                if(!input.IsRaycastLocationValid(pointer.position,null))continue;
                // Edit-mode smoke has no rendered UI depth. Player acceptance
                // below additionally requires the real GraphicRaycaster hit.
                if(!Application.isPlaying)return pointer;
                var results=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,results);
                if(results.Count>0&&results[0].gameObject==input.gameObject)return pointer;
            }
            var ray=eye.ScreenPointToRay(eye.WorldToScreenPoint(b.center));bool direct=input.HitShape.Raycast(ray,out var selected,3);
            string occlusion=string.Join(",",input.Mechanism.Surfaces.Where(s=>s!=null&&s.enabled).Select(s=>s.Raycast(ray,out var h,3)?s.name+":"+h.distance.ToString("F3"):"").Where(s=>s.Length>0));
            var centerPointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=eye.WorldToScreenPoint(b.center)};var uiHits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(centerPointer,uiHits);
            Debug.Log("TOOLBOX_POINTER_MISS: "+input.name+" bounds="+b+" eye="+eye.transform.position+" direct="+direct+" valid="+input.IsRaycastLocationValid(centerPointer.position,null)+" cull="+input.GetComponent<UnityEngine.UI.Image>().canvasRenderer.cull+" distance="+selected.distance+" surfaces="+occlusion+" UI="+string.Join(",",uiHits.Select(h=>h.gameObject.name))+" screen="+eye.WorldToScreenPoint(b.center)+" rect="+input.GetComponent<RectTransform>().rect);return null;
        }
        bool ToolboxPointerMove(string part,float amount)
        {
            var input=ToolboxInput(part);if(input==null)return false;var pointer=ToolboxPointer(input);if(pointer==null)return false;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
            if(input.DragControl)
            {
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);pointer.position+=Vector2.up*amount*Mathf.Max(70,Screen.height*.18f);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);
            }
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);return true;
        }
        IEnumerator PhysicalOpenToolbox()
        {
            SelectObject("basement_tools");yield return null;
            foreach(string part in new[]{"left","right"}){if(!CaptureCheck(ToolboxPointerMove(part,0),"actual pointer releases toolbox "+part+" latch"))yield break;yield return new WaitForSecondsRealtime(.18f);}
            if(!CaptureCheck(ToolboxPointerMove("lid",1),"actual pointer lifts hinged toolbox lid"))yield break;yield return new WaitForSecondsRealtime(.2f);
            if(!CaptureCheck(ToolboxPointerMove("tray",1),"actual pointer removes metal tray"))yield break;yield return new WaitForSecondsRealtime(.2f);
            if(!CaptureCheck(ToolboxPointerMove("wrench",0),"actual pointer takes exposed wrench"))yield break;yield return new WaitForSecondsRealtime(.4f);
            if(!CaptureCheck(Bool(Model.ToolboxSnapshot(),"owned"),"toolbox pickup supplies generator story tool"))yield break;
            if(StoryToolboxSystem.Current(Model.State))
            {
                foreach(string part in new[]{"tray","lid","left","right"})
                {
                    if(!CaptureCheck(ToolboxPointerMove(part,part=="tray"||part=="lid"?-1:0),"story repair returns and secures toolbox "+part))yield break;
                    yield return new WaitForSecondsRealtime(.2f);
                }
                if(!CaptureCheck(StoryToolboxSystem.Secured(Model.State),"story repair leaves the real toolbox secured"))yield break;
            }
        }
#if UNITY_EDITOR
        bool ToolboxPickupForSmoke()
        {
            OpenToolboxInteraction();
            foreach(string part in new[]{"left","right","lid","tray","wrench"})if(!ToolboxPointerMove(part,part=="lid"||part=="tray"?1:0))return false;
            return Bool(Model.ToolboxSnapshot(),"owned");
        }
#endif
        IEnumerator CaptureToolbox(string dir)
        {
            Directory.CreateDirectory(dir);Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.7f);
            Model.Content["events"]=new List<object>();BeginGame();Model.Perform("tutorial_start");ReturnToCorridor();World.FocusPointForCapture("basement_tools");yield return null;
            Physics.SyncTransforms();bool hit=Physics.Raycast(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f)),out var rayHit,2.7f);
            if(!CaptureCheck(hit&&rayHit.collider.GetComponentInParent<ShelterPoint>()?.Id=="basement_tools","first-person ray selects visible toolbox"))yield break;
            var beforePosition=World.Eye.transform.position;var beforeRotation=World.Eye.transform.rotation;float beforeFov=World.Eye.fieldOfView;
            int minutes=Int(Model.State,"minute");string stock=Json.Stringify(Map(Get(Model.State,"resources")));SelectObject("basement_tools");yield return new WaitForSecondsRealtime(.2f);
            CaptureBasementFrame(Path.Combine(dir,"01_closed.png"));
            var lid=ToolboxInput("lid");var lidPointer=ToolboxPointer(lid);
            if(!CaptureCheck(lidPointer!=null,"lid has a visible real mesh target"))yield break;lid.OnPointerDown(lidPointer);
            if(!CaptureCheck(!lid.PointerActivated&&!Model.Perform("interaction_pickup_wrench",Payload("source","basement_tools")).Ok,"latched lid and hidden wrench reject soft mistakes"))yield break;
            foreach(string part in new[]{"left","right"}){if(!CaptureCheck(ToolboxPointerMove(part,0),"raycast and canvas pointer release "+part+" latch"))yield break;yield return new WaitForSecondsRealtime(.2f);}
            if(!CaptureCheck(ToolboxPointerMove("lid",.46f),"lid follows partial pointer drag"))yield break;yield return new WaitForSecondsRealtime(.15f);
            string save=Path.Combine(dir,"isolated-profile","toolbox-progress.json");
            if(!CaptureCheck(Model.SaveGame(save),"save partial physical state"))yield break;CloseModal();
            if(!CaptureCheck(Vector3.Distance(beforePosition,World.Eye.transform.position)<.001f&&Quaternion.Angle(beforeRotation,World.Eye.transform.rotation)<.01f&&Mathf.Abs(beforeFov-World.Eye.fieldOfView)<.001f,"closing toolbox restores camera"))yield break;
            if(!CaptureCheck(toolboxInspectionLight!=null&&!toolboxInspectionLight.enabled,"inspection light ends when the box closes"))yield break;
            // Check restoration before the resumed controller moves the eye.
            yield return null;
            if(!CaptureCheck(Model.LoadGame(save)&&Mathf.Abs(Float(Model.ToolboxSnapshot(),"lid")-.46f)<.01f,"saved partial lid reloads"))yield break;
            SelectObject("basement_tools");yield return new WaitForSecondsRealtime(.2f);CaptureBasementFrame(Path.Combine(dir,"02_partial_reload.png"));
            if(!CaptureCheck(ToolboxPointerMove("lid",1),"continue saved lid with pointer"))yield break;yield return new WaitForSecondsRealtime(.2f);CaptureBasementFrame(Path.Combine(dir,"03_open_tray.png"));
            if(!CaptureCheck(ToolboxPointerMove("tray",1),"lift and slide tray with actual pointer"))yield break;yield return new WaitForSecondsRealtime(.25f);CaptureBasementFrame(Path.Combine(dir,"04_wrench_exposed.png"));
            if(!CaptureCheck(Mathf.Abs(activeToolbox.Tray.GetComponentsInChildren<MeshRenderer>().Min(r=>r.bounds.min.y)-activeToolbox.transform.position.y)<.005f,"removed tray rests on real workbench height"))yield break;
            if(!CaptureCheck(ToolboxPointerMove("lid",-1)&&Float(Model.ToolboxSnapshot(),"lid")>=(float)ToolboxSystem.OpenEnough,"lid preview stops above removed tray without clipping"))yield break;yield return new WaitForSecondsRealtime(.2f);
            if(!CaptureCheck(ToolboxPointerMove("lid",1),"lid reopens after soft physical stop"))yield break;yield return new WaitForSecondsRealtime(.2f);
            var actualWrench=activeToolbox.Wrench;var wrenchHome=actualWrench.localPosition;
            if(!CaptureCheck(ToolboxPointerMove("wrench",0),"begin physical pickup"))yield break;yield return new WaitForSecondsRealtime(.08f);CloseModal();yield return null;
            if(!CaptureCheck(!Bool(Model.ToolboxSnapshot(),"owned")&&Vector3.Distance(actualWrench.localPosition,wrenchHome)<.001f&&actualWrench.GetComponentsInChildren<Renderer>().Any(r=>r.enabled),"cancelled pickup returns original tool without inventory commit"))yield break;
            SelectObject("basement_tools");yield return new WaitForSecondsRealtime(.2f);
            if(!CaptureCheck(ToolboxPointerMove("wrench",0),"click exposed mesh after cancellation"))yield break;yield return new WaitForSecondsRealtime(.4f);
            if(!CaptureCheck(Bool(Model.ToolboxSnapshot(),"owned")&&!activeToolbox.Wrench.GetComponentsInChildren<Renderer>().Any(r=>r.enabled),"wrench lifts then disappears into inventory"))yield break;CaptureBasementFrame(Path.Combine(dir,"05_taken.png"));
            if(!CaptureCheck(ToolboxPointerMove("tray",-1),"tray can return without punishment"))yield break;yield return new WaitForSecondsRealtime(.2f);
            if(!CaptureCheck(ToolboxPointerMove("lid",-1),"lid can close after tray returns"))yield break;yield return new WaitForSecondsRealtime(.2f);
            foreach(string part in new[]{"left","right"}){if(!CaptureCheck(ToolboxPointerMove(part,0),"latch can close again: "+part))yield break;yield return new WaitForSecondsRealtime(.2f);}CaptureBasementFrame(Path.Combine(dir,"06_closed_again.png"));
            if(!CaptureCheck(minutes==Int(Model.State,"minute")&&stock==Json.Stringify(Map(Get(Model.State,"resources"))),"hand motions cost no extra time or supplies"))yield break;
            foreach(string clip in new[]{"latch","lid","tray","wrench_pickup"})if(!CaptureCheck(Resources.Load<AudioClip>("Audio/Toolbox/"+clip)?.samples>0,"recorded toolbox audio is present: "+clip))yield break;
            CloseModal();World.FocusPointForCapture("generator");OpenItemInteraction("generator");ItemInput("diagnose",Payload("fault","fastening"));if(!CaptureCheck(PhysicalBreakerPull(),"real generator breaker after toolbox pickup"))yield break;
            for(int i=0;i<6;i++)yield return PhysicalWrenchStroke(true);
            if(!CaptureCheck(Float(Model.InteractionSnapshot(),"tightening")>=240,"toolbox wrench completes actual generator bolt"))yield break;
            Debug.Log("TOOLBOX_PLAYER_OK: visible selection, both latches, hinged drag, partial save/reload, tray removal/return, animated pickup, closing, four recordings, camera restore, generator integration; isolated profile");
            File.WriteAllText(Path.Combine(dir,"result.json"),"{\"ok\":true,\"captures\":6,\"isolatedProfile\":true}");Application.Quit();
        }
    }
}
