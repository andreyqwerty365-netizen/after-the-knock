using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator CaptureLateGameplayProof(string directory)
        {
            int tested=0;
            var definitions=AfterTheKnock.C.L(MainlineSystem.Definition(Model.Content),"stages").Select(AfterTheKnock.D.Map)
                .Where(s=>AfterTheKnock.C.L(s,"actions").Select(AfterTheKnock.D.Map).Any(a=>MainlineWorkSystem.Kind(Str(s,"id"),Str(a,"id"))!="")).ToList();
            foreach(var definition in definitions)
            {
                string id=Str(definition,"id");CloseModal();MainlinePresentationFixture.Work(Model,id);Refresh();yield return null;
                var stage=Model.MainlineSnapshot();var action=List(Get(stage,"actions")).Select(Map).First(a=>MainlineWorkSystem.Kind(id,Str(a,"id"))!="");
                string actionId=Str(action,"id"),room=Str(action,"room",Str(stage,"room"));int before=AfterTheKnock.C.Now(Model.State);string stock=AfterTheKnock.Json.Stringify(AfterTheKnock.C.M(Model.State,"resources"));
                yield return OpenCaptureWorkAtActualPlace(stage,action,room);
                MainlinePresentationFixture.Need(modalKind=="mainline_work","physical surface opens at its real location: "+id);
                MainlinePresentationFixture.Need(AfterTheKnock.C.Now(Model.State)==before&&stock==AfterTheKnock.Json.Stringify(AfterTheKnock.C.M(Model.State,"resources")),"opening manual work spends nothing: "+id);
                yield return CaptureOnePhysicalInput();
                var partial=AfterTheKnock.D.Clone(MainlineWorkSystem.Work(Model.State));
                MainlinePresentationFixture.Need(AfterTheKnock.C.Now(Model.State)==before&&stock==AfterTheKnock.Json.Stringify(AfterTheKnock.C.M(Model.State,"resources")),"real preparatory input spends no supplies or game time: "+id);
                MainlineCaptureClick("Choice: Отложить · сохранить работу");yield return null;
                string save=Path.Combine(directory,"physical_"+id+"_partial.save.json");
                MainlinePresentationFixture.Need(Model.SaveGame(save),"partial physical work saves: "+id);
                MainlinePresentationFixture.Need(Model.LoadGame(save),"partial physical work reloads: "+id);Refresh();yield return null;
                var restored=MainlineWorkSystem.Work(Model.State);
                MainlinePresentationFixture.Need(Str(restored,"stage")==id&&Str(restored,"action")==actionId&&Math.Abs(Float(restored,"progress")-Float(partial,"progress"))<.00001f&&Math.Abs(Float(restored,"tuning")-Float(partial,"tuning"))<.00001f&&List(Get(restored,"placed")).Count==List(Get(partial,"placed")).Count,"load preserves actual partial work: "+id);
                stage=Model.MainlineSnapshot();action=List(Get(stage,"actions")).Select(Map).First(a=>Str(a,"id")==actionId);
                yield return OpenCaptureWorkAtActualPlace(stage,action,room);
                MainlinePresentationFixture.Need(modalKind=="mainline_work","saved physical work can be resumed at its actual place: "+id);
                yield return MainlineCaptureFrame(directory,"physical_"+id+"_resume");
                yield return DrivePhysicalMainlineCapture();
                var progress=Map(Get(Model.State,"mainline_state"));
                MainlinePresentationFixture.Need(List(Get(progress,"completed")).Count(x=>Convert.ToString(x)==id+":"+actionId)==1,"physical confirm commits the authored step once: "+id);
                foreach(var flag in Map(Get(action,"flags")))
                {
                    object expected=flag.Key=="mainline_seven_in_house"?(object)(1+ModernizationSystem.AllEntities(Model.State).Count(AfterTheKnock.C.IsResident)==7):flag.Value;
                    MainlinePresentationFixture.Need(AfterTheKnock.Json.Stringify(Map(Get(Model.State,"flags"))[flag.Key])==AfterTheKnock.Json.Stringify(expected),"physical confirm preserves the authored or actual occupancy flag "+id+":"+flag.Key);
                }
                var committed=AfterTheKnock.D.Clone(Model.State);double committedEnergy=Model.Energy;int committedTime=AfterTheKnock.C.Now(Model.State);
                Model.Perform("mainline_action",AfterTheKnock.C.Obj("stage",id,"action",actionId,"room",room));
                var beforeFlags=AfterTheKnock.C.M(committed,"flags");var afterFlags=AfterTheKnock.C.M(Model.State,"flags");
                var changedFlags=beforeFlags.Keys.Union(afterFlags.Keys).Where(key=>AfterTheKnock.Json.Stringify(AfterTheKnock.D.Get(beforeFlags,key))!=AfterTheKnock.Json.Stringify(AfterTheKnock.D.Get(afterFlags,key))).ToArray();
                File.WriteAllText(Path.Combine(directory,"physical_"+id+"_repeat.json"),AfterTheKnock.Json.Stringify(AfterTheKnock.C.Obj("changed_flags",changedFlags.Cast<object>().ToList(),"time_before",committedTime,"time_after",AfterTheKnock.C.Now(Model.State),"energy_before",committedEnergy,"energy_after",Model.Energy)));
                MainlinePresentationFixture.Need(committedTime==AfterTheKnock.C.Now(Model.State)&&committedEnergy==Model.Energy&&AfterTheKnock.Json.Stringify(AfterTheKnock.C.M(committed,"resources"))==AfterTheKnock.Json.Stringify(AfterTheKnock.C.M(Model.State,"resources"))&&AfterTheKnock.Json.Stringify(AfterTheKnock.C.M(committed,"mainline_state"))==AfterTheKnock.Json.Stringify(AfterTheKnock.C.M(Model.State,"mainline_state")),"repeat confirm cannot charge time, supplies or energy twice: "+id);
                Debug.Log("PHYSICAL_STAGE_PLAYER_OK: "+id+" kind="+MainlineWorkSystem.Kind(id,actionId)+" partial save/load/resume and single authored commit");tested++;
            }
            MainlinePresentationFixture.Need(tested==definitions.Count&&tested>=18,"all authored physical stages have actual player proof");
            Debug.Log("LATE_GAMEPLAY_PLAYER_OK: "+tested+" physical stages through drag/rotate/hold, partial pause/save/load/resume, single commit and authored flags");
        }
        IEnumerator OpenCaptureWorkAtActualPlace(System.Collections.Generic.Dictionary<string,object> stage,System.Collections.Generic.Dictionary<string,object> action,string room)
        {
            yield return MainlineCaptureGoPoint(room);
            string id=Str(stage,"id"),actionId=Str(action,"id");
            if(Bool(stage,"world_host"))
            {
                var response=MainlineCaptureButton("Host response: "+id+":"+actionId);if(response!=null){MainlineCaptureClick("Host response: "+id+":"+actionId);yield return null;}
                yield return ReadLateHostPages();
            }
            var button=MainlineCaptureButton("Mainline action: "+id+":"+actionId);
            MainlinePresentationFixture.Need(button!=null&&button.interactable,"actual action button opens or resumes the physical stage: "+id);
            MainlineCaptureClick("Mainline action: "+id+":"+actionId);yield return null;
        }
        IEnumerator CaptureOnePhysicalInput()
        {
            if(physicalStage=="dated_evidence")
            {
                MainlineCaptureClick("Story read: journal");yield return null;
                MainlineCaptureClick("Story desk return");yield return null;yield break;
            }
            yield return null;var drag=modalUI.GetComponentsInChildren<MainlineDragItem>().FirstOrDefault(d=>!d.Placed);
            if(drag!=null)
            {
                var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,drag.transform.position)};
                drag.OnBeginDrag(pointer);pointer.position=RectTransformUtility.WorldToScreenPoint(null,drag.Target.position);drag.OnDrag(pointer);drag.OnEndDrag(pointer);yield return null;yield break;
            }
            var rotation=modalUI.GetComponentInChildren<ItemRotationInput>();
            if(rotation!=null)
            {
                var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current);Vector2 center=rotation.ScreenCenter();pointer.position=center+Vector2.right*20;rotation.OnBeginDrag(pointer);
                pointer.position+=Vector2.right*(8.64f/360)*PhysicalEquipmentInput.RotationPixels;rotation.OnDrag(pointer);rotation.OnEndDrag(pointer);yield return null;yield break;
            }
            var hold=modalUI.GetComponentInChildren<ItemHoldInput>();MainlinePresentationFixture.Need(hold!=null,"physical stage has an actual drag, rotary or hold control");
            hold.OnPointerDown(new PointerEventData(UnityEngine.EventSystems.EventSystem.current));float until=Time.unscaledTime+.6f;
            while(Time.unscaledTime<until&&Float(MainlineWorkSystem.Work(Model.State),"progress")<.15f)yield return null;hold.OnPointerUp(null);yield return null;
        }
    }
}
