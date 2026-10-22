using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string storyItemCaptureDirectory;
        bool storyItemCaptureFailed;
        int storyItemCaptureFrames;
        Dictionary<string,object> StoryCaptureFlags=>Map(Get(Model.State,"flags"));
        string StoryCaptureEconomy(GameModel model)=>Json.Stringify(AfterTheKnock.C.Obj("resources",Map(Get(model.State,"resources")),"day",Int(model.State,"day"),"minute",Int(model.State,"minute"),"energy",model.Energy));
        bool StoryCaptureCheck(bool ok,string message)
        {
            if(ok)return true;if(storyItemCaptureFailed)return false;storyItemCaptureFailed=true;
            Directory.CreateDirectory(storyItemCaptureDirectory);
            File.WriteAllText(Path.Combine(storyItemCaptureDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"modal",modalKind,"buttons",GetComponentsInChildren<Button>().Select(b=>(object)b.name).ToList())));
            CaptureBasementFrame(Path.Combine(storyItemCaptureDirectory,"failure.png"));Debug.LogError("STORY_ITEM_EPISODE_FAILED: "+message);Application.Quit(1);return false;
        }
        bool StoryCaptureClick(string name)
        {
            var button=MainlineCaptureButton(name);
            return StoryCaptureCheck(button!=null&&button.IsInteractable()&&CaptureClick(button.gameObject),"real pointer reaches "+name);
        }
        IEnumerator StoryCaptureGuides()
        {
            for(int count=0;modalKind=="guide"&&count<4;count++)
            {yield return new WaitForSecondsRealtime(.25f);var button=CaptureButton("Guide close")??CaptureButton("Guide continue");if(!StoryCaptureCheck(button!=null&&CaptureClick(button.gameObject),"real guide acknowledgement"))yield break;yield return new WaitForSecondsRealtime(.25f);}
            StoryCaptureCheck(modalKind!="guide","item instruction returns to its original interaction");
        }
        IEnumerator StoryCaptureFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.2f);Canvas.ForceUpdateCanvases();string path=Path.Combine(storyItemCaptureDirectory,name+".png");CaptureBasementFrame(path);
            var frame=new Texture2D(2,2);bool valid=frame.LoadImage(File.ReadAllBytes(path))&&frame.width==Screen.width&&frame.height==Screen.height;Destroy(frame);
            if(StoryCaptureCheck(valid,"fresh frame has requested Player dimensions: "+name)){storyItemCaptureFrames++;Debug.Log("STORY_ITEM_FRAME_OK: "+name);}
        }
        bool StoryCaptureBlocked(string action,Dictionary<string,object> payload)
        {string before=Json.Stringify(Model.State);var result=Model.Perform(action,payload);return StoryCaptureCheck(!result.Ok&&Json.Stringify(Model.State)==before,"direct/stale bypass is rejected without mutation: "+action);}
        Dictionary<string,object> StoryCaptureCommit(string stage,string action)=>AfterTheKnock.C.Obj("stage",stage,"action",action,"room",stage=="early_facts"?"infirmary":"map");
        IEnumerator StoryCaptureMedicalPoint()
        {
            CloseModal();ReturnToCorridor();OpenRoom("infirmary");yield return new WaitForSecondsRealtime(.3f);
            if(!NightRoomPointer("Лекарства"))yield break;yield return null;yield return StoryCaptureGuides();
        }
        IEnumerator StoryCaptureMapPoint()
        {
            CloseModal();ReturnToCorridor();World.FocusPointForCapture("map");yield return new WaitForSecondsRealtime(.25f);Physics.SyncTransforms();
            var point=World.PickPoint(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f)));
            if(!StoryCaptureCheck(point!=null&&point.Id=="map","actual corridor interaction ray reaches physical map"))yield break;
            SelectObject(point.Id);yield return null;yield return StoryCaptureGuides();
        }
        IEnumerator StoryCaptureMedicineReady()
        {
            if(!StoryCaptureCheck(MedicinePointerMove("latch",1),"actual medicine latch opens"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(MedicinePointerMove("door",1),"actual medicine glass door opens"))yield break;yield return MedicineSettle();
            int good=Int(Model.MedicineCabinetSnapshot(),"target_index");
            if(!StoryCaptureCheck(MedicinePointerClick("bottle_"+good),"actual suitable bottle lifts"))yield break;yield return MedicineSettle();
            if(!Bool(Model.MedicineCabinetSnapshot(),"read_"+good))
            {float turn=.5f-Float(Model.MedicineCabinetSnapshot(),"angle_"+good);if(!StoryCaptureCheck(MedicinePointerMove("bottle_"+good,turn),"manual rotation reveals suitable label"))yield break;yield return MedicineSettle();}
            if(!StoryCaptureCheck(Bool(Model.MedicineCabinetSnapshot(),"read_"+good)&&MedicinePointerClick("tray"),"actual tray receives the inspected suitable medicine"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(MedicinePointerMove("door",-1),"actual medicine door closes"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(MedicinePointerMove("latch",-1),"actual medicine latch secures"))yield break;yield return MedicineSettle();
            StoryCaptureCheck(Bool(Model.MedicineCabinetSnapshot(),"ready"),"secured inspected medicine is ready for explicit confirmation");
        }
        IEnumerator CaptureStoryItemEpisodes(string dir)
        {
            storyItemCaptureDirectory=dir;storyItemCaptureFailed=false;storyItemCaptureFrames=0;Directory.CreateDirectory(dir);
            medicineCaptureDirectory=nightCaptureDirectory=mapCaptureDirectory=dir;medicineQaFailed=nightCaptureFailed=false;
            var stack=new Stack<IEnumerator>();stack.Push(CaptureStoryItemEpisodeSteps());
            while(stack.Count>0&&!storyItemCaptureFailed)
            {
                bool next=false;object value=null;Exception failure=null;try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){failure=e;}
                if(failure!=null){StoryCaptureCheck(false,failure.ToString());yield break;}
                if(medicineQaFailed||nightCaptureFailed){StoryCaptureCheck(false,"shared physical pointer/geometry helper failed");yield break;}
                if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        IEnumerator CaptureStoryItemEpisodeSteps()
        {
            string dir=storyItemCaptureDirectory;var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyItemCaptureWidth"),hi=Array.IndexOf(args,"-storyItemCaptureHeight");
            if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=Mathf.Clamp(w,640,3840);
            if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=Mathf.Clamp(h,480,2160);
            if(!StoryCaptureCheck(Array.IndexOf(args,"-captureDir")>=0,"capture requires an isolated profile"))yield break;
            Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            Model.NewGame();Model.Perform("opening_start",AfterTheKnock.C.Obj("manual_cycle",true));
            if(!StoryCaptureCheck(Model.Perform("mainline_start",AfterTheKnock.C.Obj("item_episodes",true)).Ok,"new story opts into physical item episodes"))yield break;
            // Focused checkpoint: prior arrival/radio are fixtures; interviews and every item action below are real UI work.
            Model.State["day"]=2;Model.State["minute"]=1230;Model.State["visitor"]="";Model.State["pending_event"]=AfterTheKnock.C.Obj();Model.State["tasks"]=new List<object>();
            foreach(string flag in new[]{"opening_complete","opening_prologue_finished","opening_arrival_reported","opening_visitor_resolved","mainline_bunker_windows","generator_started","window_closed","neighbor_closed"})StoryCaptureFlags[flag]=true;
            StoryCaptureFlags["cycle_phase"]="night";StoryCaptureFlags["energy"]=10d;StoryCaptureFlags["energy_limit"]=10d;StoryCaptureFlags["energy_day"]=2;StoryCaptureFlags["house_condition"]=100d;Model.State["generator"]=100d;
            Map(Get(Model.State,"mainline_state"))["stage"]="early_facts";
            foreach(var e in List(Get(Model.Content,"events")).Select(Map).Where(e=>Int(e,"day")<=2))StoryCaptureFlags["event_"+Str(e,"id")]=true;
            foreach(string id in new[]{"vera","lev","nina","mark"})
            {var npc=AfterTheKnock.C.Npc(Model.State,id);npc["status"]="resident";npc["current_task"]="";npc["health"]=80d;npc["fatigue"]=20d;ResidenceAgreementSystem.RecordDecision(Model.State,id,"door_admit");StoryCaptureFlags["mainline_contact_"+id]=StoryCaptureFlags["visitor_identified_"+id]=true;}
            RoomPlacementSystem.Normalize(Model.State,Model.Content);foreach(string id in new[]{"vera","lev","nina","mark"})AfterTheKnock.C.Npc(Model.State,id)["location"]="infirmary";
            BeginGame();ReturnToCorridor();OpenRoom("infirmary");yield return new WaitForSecondsRealtime(.3f);
            foreach(string id in new[]{"lev","nina"})
            {
                CloseModal();if(!StoryCaptureCheck(CaptureClick(CaptureNode("Resident in room: "+id)),"actual resident opens interview: "+id))yield break;yield return null;
                var clue=MainlineSystem.ClueOptions(Model.State,Model.MainlineSnapshot(),id).First();if(!StoryCaptureClick("Choice: "+Str(clue,"text")))yield break;yield return null;
            }
            CloseModal();OpenJournal();yield return null;yield return StoryCaptureGuides();if(!StoryCaptureClick("Journal compare early facts"))yield break;yield return null;
            if(!StoryCaptureCheck(Bool(StoryCaptureFlags,"mainline_clue_lev")&&Bool(StoryCaptureFlags,"mainline_clue_nina")&&Bool(StoryCaptureFlags,"mainline_clues_compared"),"real Lev/Nina answers are compared in the infirmary journal"))yield break;
            yield return StoryCaptureFrame("story_interviews_compared");
            if(!StoryCaptureBlocked("mainline_action",StoryCaptureCommit("early_facts","check_early_facts")))yield break;
            string economy=StoryCaptureEconomy(Model);yield return StoryCaptureMedicalPoint();if(storyItemCaptureFailed)yield break;yield return StoryCaptureFrame("story_medicine_brief");
            if(!StoryCaptureClick("Story item begin: medicine"))yield break;yield return MedicineSettle();yield return StoryCaptureFrame("story_medicine_closed");
            if(!StoryCaptureCheck(activeMedicineCabinet!=null&&Bool(StoryCaptureFlags,"story_items_medicine_briefed")&&StoryCaptureEconomy(Model)==economy,"Nina's cabinet briefing is free"))yield break;
            int good=Int(Model.MedicineCabinetSnapshot(),"target_index"),bad=(good+1)%3;
            if(!StoryCaptureCheck(!MedicinePointerMove("door",1)&&!MedicinePointerClick("bottle_"+good)&&MedicinePointerMove("latch",1),"closed glass and latch prevent shortcuts"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(MedicinePointerMove("door",1),"actual glass door opens"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(MedicinePointerClick("bottle_"+bad),"actual unsuitable bottle lifts"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(MedicinePointerMove("bottle_"+bad,.5f),"actual unsuitable back label rotates into view"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(Bool(Model.MedicineCabinetSnapshot(),"read_"+bad)&&MedicinePointerClick("tray"),"unsuitable inspected bottle is tested on actual tray"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(Int(Model.MedicineCabinetSnapshot(),"selected",-1)==-1&&Int(Model.MedicineCabinetSnapshot(),"held",-1)==-1&&StoryCaptureEconomy(Model)==economy,"unsuitable medicine returns without treatment or cost")||!StoryCaptureBlocked("mainline_action",StoryCaptureCommit("early_facts","check_early_facts")))yield break;
            yield return StoryCaptureFrame("story_medicine_unsuitable");
            if(!StoryCaptureCheck(MedicinePointerClick("bottle_"+good),"suitable actual bottle lifts"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(MedicinePointerMove("bottle_"+good,.27f),"suitable bottle is partly rotated manually"))yield break;yield return MedicineSettle();
            string medicinePartial=Path.Combine(dir,"isolated-profile","story-medicine-partial.json");if(!StoryCaptureCheck(Model.SaveGame(medicinePartial),"partial medicine saves in isolated profile"))yield break;
            var oldCabinet=activeMedicineCabinet;CloseModal();Destroy(oldCabinet.gameObject);yield return null;if(!StoryCaptureCheck(Model.LoadGame(medicinePartial),"partial medicine restores"))yield break;
            yield return StoryCaptureMedicalPoint();if(!StoryCaptureClick("Story item begin: medicine"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(activeMedicineCabinet!=oldCabinet&&Int(Model.MedicineCabinetSnapshot(),"held",-1)==good&&Mathf.Abs(Float(Model.MedicineCabinetSnapshot(),"angle_"+good)-.27f)<.001f&&Bool(Model.MedicineCabinetSnapshot(),"read_"+bad),"fresh cabinet restores held bottle, partial rotation and earlier label"))yield break;
            yield return StoryCaptureFrame("story_medicine_partial_reload");
            if(!StoryCaptureCheck(MedicinePointerMove("bottle_"+good,.23f),"remaining manual rotation reveals suitable label"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(Bool(Model.MedicineCabinetSnapshot(),"read_"+good)&&MedicinePointerClick("tray"),"suitable read bottle moves to tray"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(MedicinePointerMove("door",-1),"medicine door closes before author action"))yield break;yield return MedicineSettle();
            if(!StoryCaptureCheck(MedicinePointerMove("latch",-1),"medicine latch secures before author action"))yield break;yield return MedicineSettle();yield return StoryCaptureFrame("story_medicine_ready");
            if(!StoryCaptureCheck(Bool(Model.MedicineCabinetSnapshot(),"ready")&&StoryCaptureEconomy(Model)==economy,"all physical medicine preparation stays free"))yield break;
            double stock=Float(Map(Get(Model.State,"resources")),"medicine");int minute=Int(Model.State,"minute");
            if(!StoryCaptureClick("Continue medicine cabinet"))yield break;yield return null;
            if(!StoryCaptureCheck(Str(Model.MainlineSnapshot(),"id")=="upper_route"&&Float(Map(Get(Model.State,"resources")),"medicine")==stock-1&&Int(Model.State,"minute")==minute+20&&Bool(StoryCaptureFlags,"story_items_medicine_used")&&Int(Model.MedicineCabinetSnapshot(),"selected",-1)==-1&&!Bool(Model.MedicineCabinetSnapshot(),"ready"),"explicit author treatment bills one medicine and twenty minutes exactly once and clears tray"))yield break;
            string afterTreatment=StoryCaptureEconomy(Model);if(!StoryCaptureCheck(Model.Perform("mainline_action",StoryCaptureCommit("early_facts","check_early_facts")).Ok&&StoryCaptureEconomy(Model)==afterTreatment,"repeated completed treatment cannot charge again"))yield break;yield return StoryCaptureFrame("story_medicine_done");
            if(!StoryCaptureBlocked("mainline_action",StoryCaptureCommit("upper_route","map_upper_route")))yield break;
            yield return StoryCaptureMapPoint();yield return StoryCaptureFrame("story_map_brief");
            if(!StoryCaptureClick("Mainline action: upper_route:map_upper_route"))yield break;yield return null;
            if(!StoryCaptureCheck(mapInspectionMechanism!=null&&modalKind=="map_inspection"&&Bool(StoryCaptureFlags,"story_items_map_briefed"),"Lev and Vera open the actual folded early map"))yield break;
            economy=StoryCaptureEconomy(Model);if(!StoryCaptureCheck(!MapPointerMove("first",1)&&!MapPointerSelect("upper_trail")&&MapPointerMove("clip",1),"clip and paper block premature notes"))yield break;yield return new WaitForSecondsRealtime(.3f);
            if(!StoryCaptureCheck(MapPointerMove("first",.4f),"actual first paper fold opens partly"))yield break;yield return new WaitForSecondsRealtime(.3f);
            string mapPartial=Path.Combine(dir,"isolated-profile","story-map-partial.json");if(!StoryCaptureCheck(Model.SaveGame(mapPartial),"partial early map saves"))yield break;
            var oldMap=mapInspectionMechanism;CloseModal();Destroy(oldMap.gameObject);yield return null;if(!StoryCaptureCheck(Model.LoadGame(mapPartial),"partial early map restores"))yield break;
            yield return StoryCaptureMapPoint();if(!StoryCaptureClick("Mainline action: upper_route:map_upper_route"))yield break;yield return new WaitForSecondsRealtime(.3f);
            if(!StoryCaptureCheck(mapInspectionMechanism!=oldMap&&Mathf.Abs(Float(Model.MapInspectionSnapshot(),"first")-.4f)<.001f&&Bool(StoryCaptureFlags,"story_items_medicine_used"),"fresh map restores partial fold and preceding treatment"))yield break;yield return StoryCaptureFrame("story_map_partial_reload");
            if(!StoryCaptureBlocked("story_map_mark",AfterTheKnock.C.Obj("stage","upper_route","source","map_inspection","point","unchecked_supports")))yield break;
            if(!StoryCaptureCheck(MapPointerMove("first",1),"first actual paper fold opens fully"))yield break;yield return new WaitForSecondsRealtime(.3f);
            if(!StoryCaptureCheck(MapPointerMove("second",1),"second actual paper fold opens fully"))yield break;yield return new WaitForSecondsRealtime(.3f);
            if(!StoryCaptureCheck(!mapInspectionMechanism.Destinations.ContainsKey("boardwalk")&&!mapInspectionMechanism.Destinations.ContainsKey("service_hatch")&&!MapPointerSelect("boardwalk"),"early physical map reveals no final escape routes"))yield break;
            if(!StoryCaptureCheck(MapPointerSelect("unchecked_supports"),"real marker records unverified stretcher supports")||!StoryCaptureBlocked("mainline_action",StoryCaptureCommit("upper_route","map_upper_route")))yield break;yield return new WaitForSecondsRealtime(.2f);
            if(!StoryCaptureCheck(MapPointerSelect("upper_trail"),"real marker records upper trail separately"))yield break;yield return new WaitForSecondsRealtime(.2f);yield return StoryCaptureFrame("story_map_both_notes");
            if(!StoryCaptureCheck(Bool(StoryCaptureFlags,"story_items_map_upper_trail")&&Bool(StoryCaptureFlags,"story_items_map_unchecked_supports")&&!Bool(StoryCaptureFlags,"mainline_upper_route_available")&&StoryCaptureEconomy(Model)==economy,"both actual notes stay free and do not perform the authored outing"))yield break;
            minute=Int(Model.State,"minute");string mapReady=Path.Combine(dir,"isolated-profile","story-map-ready.json");
            if(!StoryCaptureCheck(Model.SaveGame(mapReady),"prepared map saves before its original author confirmation"))yield break;
            var mapControl=new GameModel(Model.Content,Path.Combine(dir,"isolated-profile","control-map-confirmation"));mapControl.NewGame();
            if(!StoryCaptureCheck(mapControl.LoadGame(mapReady),"original map cost control restores the same prepared save"))yield break;
            Map(Get(mapControl.State,"flags"))["story_item_flow"]=false;
            if(!StoryCaptureCheck(mapControl.Perform("mainline_action",StoryCaptureCommit("upper_route","map_upper_route")).Ok,"baseline original map confirmation succeeds"))yield break;
            if(!StoryCaptureClick("Story item finish: map"))yield break;yield return null;
            if(!StoryCaptureCheck(Str(Model.MainlineSnapshot(),"id")=="delayed_departure"&&Bool(StoryCaptureFlags,"story_items_map_compared")&&Bool(StoryCaptureFlags,"mainline_upper_route_available")&&Int(Model.State,"minute")==minute+25&&StoryCaptureEconomy(Model)==StoryCaptureEconomy(mapControl),"explicit original map confirmation costs exactly twenty-five minutes and preserves original hourly economy"))yield break;yield return StoryCaptureFrame("story_map_done");
            if(!StoryCaptureBlocked("story_map_mark",AfterTheKnock.C.Obj("stage","upper_route","source","map_inspection","point","upper_trail")))yield break;
            string mapDone=Path.Combine(dir,"isolated-profile","story-map-done.json");if(!StoryCaptureCheck(Model.SaveGame(mapDone),"complete item episodes save before independent ordinary treatment"))yield break;
            yield return StoryCaptureMedicalPoint();if(!StoryCaptureCheck(activeMedicineCabinet!=null,"ordinary medicine cabinet remains reachable after story episode"))yield break;yield return MedicineSettle();yield return StoryCaptureMedicineReady();
            if(!StoryCaptureClick("Continue medicine cabinet"))yield break;yield return null;if(!StoryCaptureCheck(modalKind=="room_task","ordinary original treatment chooser remains accessible"))yield break;yield return StoryCaptureFrame("story_ordinary_treatment");
            CloseModal();if(!StoryCaptureCheck(Model.LoadGame(mapDone),"independent delayed-choice branch restores completed episodes"))yield break;
            // The two original decisions occur on the following authored night; no additional outing is inserted.
            Model.State["day"]=3;Model.State["minute"]=1230;StoryCaptureFlags["cycle_phase"]="night";StoryCaptureFlags["energy_day"]=3;StoryCaptureFlags["energy"]=10d;
            string choiceSave=Path.Combine(dir,"isolated-profile","story-delayed-choices.json");if(!StoryCaptureCheck(Model.SaveGame(choiceSave),"two original alternatives share one saved decision boundary"))yield break;
            foreach(string choice in new[]{"delay_for_house","delay_without_confession"})
            {
                CloseModal();if(!StoryCaptureCheck(Model.LoadGame(choiceSave),"original choice branch restores: "+choice))yield break;
                var control=new GameModel(Model.Content,Path.Combine(dir,"isolated-profile","control-"+choice));control.NewGame();if(!StoryCaptureCheck(control.LoadGame(choiceSave),"original cost control restores"))yield break;Map(Get(control.State,"flags"))["story_item_flow"]=false;
                var original=control.Perform("mainline_action",StoryCaptureCommit("delayed_departure",choice));if(!StoryCaptureCheck(original.Ok,"baseline original choice is available"))yield break;
                yield return StoryCaptureMapPoint();
                var options=List(Get(Model.MainlineSnapshot(),"actions")).Select(Map).Select(a=>Str(a,"id")).ToArray();
                if(!StoryCaptureCheck(options.SequenceEqual(new[]{"delay_for_house","delay_without_confession"}),"exactly two authored independent departure choices remain")||!StoryCaptureClick("Mainline action: delayed_departure:"+choice))yield break;yield return null;
                if(!StoryCaptureCheck(Str(Model.MainlineSnapshot(),"id")=="host_first"&&StoryCaptureEconomy(Model)==StoryCaptureEconomy(control)&&Bool(StoryCaptureFlags,"mainline_route_rehearsed")==Bool(Map(Get(control.State,"flags")),"mainline_route_rehearsed")&&Str(Model.State,"ending")=="","real original alternative preserves cost, timing and outcome: "+choice))yield break;
                if(!StoryCaptureCheck(Model.SaveGame(Path.Combine(dir,"isolated-profile","branch-"+choice+".json")),"separate completed choice branch saves"))yield break;
                yield return StoryCaptureFrame(choice=="delay_for_house"?"story_original_stay":"story_original_go");
            }
            File.WriteAllText(Path.Combine(dir,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",storyItemCaptureFrames,"isolatedProfile",true,"physicalMedicine",true,"physicalMap",true,"actualInterviews",true,"partialReloads",2,"originalAlternatives",2,"ordinaryTreatment",true,"bypassesBlocked",true,"width",Screen.width,"height",Screen.height)));
            Debug.Log("STORY_ITEM_EPISODE_PLAYER_OK: real interviews, cabinet gestures, unsuitable bottle, fresh partial medicine/map actors, separate early notes, original single author costs, stale guards, ordinary treatment, both saved original decisions");Application.Quit();
        }
    }
}
