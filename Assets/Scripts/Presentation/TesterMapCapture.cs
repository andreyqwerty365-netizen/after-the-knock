using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator TesterCaptureLatestMap()
        {
            foreach(string part in new[]{"clip","first"})
            {
                testerCaptureContext="latest/map-held-"+part;LaunchTesterScenario("latest","map_inspection");testerCaptureScenarios++;
                yield return new WaitForSecondsRealtime(.2f);
                if(part=="first"&&!TesterCaptureCheck(MapPointerMove("clip",1),"Release real clip before holding the map fold"))yield break;
                var input=MapInput(part);var pointer=MapPointer(input);
                if(!TesterCaptureCheck(input!=null&&pointer!=null,"Map part has an actual visible pointer target before F2"))yield break;
                int commits=0;var originalCommit=input.Commit;input.Commit=value=>{commits++;originalCommit?.Invoke(value);};
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
                pointer.position+=(part=="first"?Vector2.left:Vector2.right)*.38f*Mathf.Max(80,Screen.height*.22f);
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);
                TesterCaptureCheck(input.PointerActivated&&input.Mechanism.Previewing&&Math.Abs(input.Value-.38f)<.02f&&commits==0&&Float(Model.MapInspectionSnapshot(),part)<.01f,"Map previews the held gesture without committing before F2");
                yield return TesterCaptureLatestFeedback("map_inspection",()=>{
                    input.OnPointerUp(pointer);
                    TesterCaptureCheck(commits==0&&input.Mechanism.Previewing&&Math.Abs(input.Value-.38f)<.02f&&Float(Model.MapInspectionSnapshot(),part)<.01f,"Feedback freezes the same held map gesture despite release");
                });
                yield return null;yield return null;
                TesterCaptureCheck(commits==1&&Math.Abs(Float(Model.MapInspectionSnapshot(),part)-.38f)<.02f&&!input.Mechanism.Previewing&&!MapInspectionSystem.Ready(Model.State),"Map resumes the same partial gesture with one commit");
                yield return new WaitForSecondsRealtime(.15f);
                TesterCaptureCheck(commits==1,"Map resume never duplicates the commit");
            }
            testerCaptureCounts["latest_map_resume"]=2;
            testerCaptureContext="latest/map-physical-inspection";LaunchTesterScenario("latest","map_inspection");testerCaptureScenarios++;
            yield return new WaitForSecondsRealtime(.2f);
            if(!TesterCapturePanel("map_inspection")||!TesterCaptureCheck(mapInspectionMechanism!=null&&MapInput("marker")!=null,"Direct map uses the actual folding sheet and route marker"))yield break;
            var eyePosition=itemEyePosition;var eyeRotation=itemEyeRotation;float fov=itemEyeFov;
            int minute=Int(Model.State,"minute");double energy=Model.Energy;string stocks=Json.Stringify(Map(Get(Model.State,"resources")));
            var state=Model.MapInspectionSnapshot();
            TesterCaptureCheck(Bool(state,"enabled")&&Float(state,"clip")==0&&Float(state,"first")==0&&Float(state,"second")==0&&Str(state,"route")=="","Direct map starts secured and has no selected route");
            TesterCaptureCheck(!MapPointerMove("first",1)&&!MapPointerSelect("boardwalk"),"Secured sheet blocks premature folding and route selection");
            yield return TesterCaptureFrame("latest_map_folded");
            if(!TesterCaptureCheck(MapPointerMove("clip",1)&&MapPointerMove("first",.38f),"Actual clip and partial first fold move"))yield break;
            TesterCaptureCheck(!MapPointerMove("second",1),"Partial first fold blocks the second fold");
            yield return TesterCaptureFrame("latest_map_partial");
            CloseModal();SelectObject("map");yield return new WaitForSecondsRealtime(.2f);
            TesterCaptureCheck(Math.Abs(Float(Model.MapInspectionSnapshot(),"first")-.38f)<.03f,"Map reopens at its actual saved partial fold");
            if(!TesterCaptureCheck(MapPointerMove("first",1)&&MapPointerMove("second",1),"Both real paper folds unfold"))yield break;
            yield return TesterCaptureFrame("latest_map_unfolded");
            if(!TesterCaptureCheck(MapPointerSelect("boardwalk")&&Str(Model.MapInspectionSnapshot(),"route")=="boardwalk","Real marker selects the boardwalk"))yield break;
            yield return TesterCaptureFrame("latest_map_boardwalk");
            if(!TesterCaptureCheck(MapPointerSelect("service_hatch")&&Str(Model.MapInspectionSnapshot(),"route")=="service_hatch","Real marker selects the service hatch"))yield break;
            yield return TesterCaptureFrame("latest_map_service_hatch");
            TesterCaptureCheck(Str(Model.State,"ending")==""&&Model.FinaleSnapshot().Count==0,"Choosing either marker never begins departure");
            yield return TesterCaptureLatestFeedback("map_inspection");
            TesterCaptureCheck(Str(Model.MapInspectionSnapshot(),"route")=="service_hatch","Feedback preserves the selected route");
            TesterCaptureCheck(!MapPointerMove("first",-1)&&MapPointerMove("second",-1)&&!MapPointerSelect("boardwalk"),"Reverse folding follows the actual paper sequence");
            yield return new WaitForSecondsRealtime(.2f);
            if(!TesterCaptureCheck(MapPointerMove("first",-1)&&MapPointerMove("clip",-1),"Map folds and secures again"))yield break;
            CloseModal();
            TesterCaptureCheck(!mapInspectionMechanism.InspectionLight.enabled&&Vector3.Distance(eyePosition,World.Eye.transform.position)<.001f&&Quaternion.Angle(eyeRotation,World.Eye.transform.rotation)<.01f&&Mathf.Abs(fov-World.Eye.fieldOfView)<.001f,"Map restores the original camera and light");
            TesterCaptureCheck(minute==Int(Model.State,"minute")&&energy==Model.Energy&&stocks==Json.Stringify(Map(Get(Model.State,"resources"))),"Map gestures add no time, energy or resource costs");
            SelectObject("map");yield return new WaitForSecondsRealtime(.2f);
            if(!TesterCaptureCheck(MapPointerMove("clip",1)&&MapPointerMove("first",1)&&MapPointerMove("second",1)&&MapPointerSelect("service_hatch"),"Reopened map still accepts route replanning"))yield break;
            yield return new WaitForSecondsRealtime(.25f);
            var confirm=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Map confirm departure");
            TesterCaptureCheck(confirm!=null&&confirm.interactable&&CaptureClick(confirm.gameObject)&&Str(Model.FinaleSnapshot(),"route")=="service_hatch"&&Str(Model.State,"ending")=="","Explicit confirmation starts the existing finale preparation");
            testerCaptureCounts["latest_map"]=1;
        }
    }
}
