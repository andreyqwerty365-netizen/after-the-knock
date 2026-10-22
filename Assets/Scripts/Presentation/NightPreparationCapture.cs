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
        string nightCaptureDirectory;
        bool nightCaptureFailed;
        int nightCaptureFrames;
        static readonly string[] NightPreparationWorkFrames={"night_fuel_closed","night_fuel_partial_reload","night_fuel_pouring","night_fuel_ready","night_fuel_done","night_rations_closed","night_rations_partial_reload","night_rations_sorted","night_rations_done"};
        bool NightCheck(bool ok,string message)
        {
            if(ok)return true;
            if(nightCaptureFailed)return false;
            nightCaptureFailed=true;Debug.LogError("NIGHT_PREPARATION_FAILED: "+message);
            Directory.CreateDirectory(nightCaptureDirectory);
            File.WriteAllText(Path.Combine(nightCaptureDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"modal",modalKind,"buttons",GetComponentsInChildren<Button>().Select(b=>(object)b.name).ToList())));
            CaptureBasementFrame(Path.Combine(nightCaptureDirectory,"failure.png"));Application.Quit(1);return false;
        }
        bool NightClick(string name)
        {
            var button=CaptureButton(name);
            return NightCheck(button!=null&&button.IsInteractable()&&CaptureClick(button.gameObject),"real pointer reaches "+name);
        }
        bool NightRoomPointer(string label)
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();
            var input=GetComponentsInChildren<RoomObjectInput>().SingleOrDefault(i=>i.name=="Room artwork");
            var target=roomStage==null?null:roomStage.ObjectTarget(label);
            if(!NightCheck(input!=null&&target!=null,"real room pointer has artwork and target: "+label))return false;
            var rect=input.GetComponent<RectTransform>();var bounds=target.Bounds;
            Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
            var candidates=new List<Vector2>();
            for(int corner=0;corner<8;corner++)
            {
                var world=bounds.center+Vector3.Scale(bounds.extents,new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1));
                var uv=roomStage.Eye.WorldToViewportPoint(world);if(uv.z<=0)continue;
                min=Vector2.Min(min,uv);max=Vector2.Max(max,uv);candidates.Add(uv);
            }
            min=Vector2.Max(Vector2.zero,min);max=Vector2.Min(Vector2.one,max);
            for(int y=0;y<=24;y++)for(int x=0;x<=24;x++)candidates.Add(new Vector2(Mathf.Lerp(min.x,max.x,x/24f),Mathf.Lerp(min.y,max.y,y/24f)));
            var uiHits=new HashSet<string>();var objectHits=new HashSet<string>();int exposed=0,tested=0;
            foreach(var uv in candidates)
            {
                if(uv.x<0||uv.x>1||uv.y<0||uv.y>1)continue;
                var world=rect.TransformPoint(new Vector3(rect.rect.xMin+uv.x*rect.rect.width,rect.rect.yMin+uv.y*rect.rect.height,0));
                var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,world),button=PointerEventData.InputButton.Left};
                var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
                var actual=input.Pick(pointer.position);tested++;if(actual==target)exposed++;
                uiHits.Add(hits.Count==0?"none":hits[0].gameObject.name);objectHits.Add(actual==null?"none":actual.Label+" / "+actual.name);
                if(actual!=target||hits.Count==0||hits[0].gameObject!=input.gameObject)continue;
                Debug.Log("NIGHT_ROOM_POINTER_OK: expected="+label+" actual="+actual.Label+" / "+actual.name+" ui="+hits[0].gameObject.name+" pointer="+pointer.position+" candidate="+tested);
                return NightCheck(ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerClickHandler),"real room pointer dispatches "+label);
            }
            return NightCheck(false,"real room pointer cannot reach "+label+"; tested="+tested+" exposedTargetPoints="+exposed+" actualObjectHits="+string.Join(",",objectHits.Take(8))+" actualUIHits="+string.Join(",",uiHits.Take(8)));
        }
        bool NightEarlyRestBlocked()
        {
            foreach(string action in new[]{"read_book","sleep_until"})
            {
                string before=Json.Stringify(Model.State);var result=Model.Perform(action,action=="sleep_until"?Payload("target","morning"):null);
                if(!NightCheck(!result.Ok&&Json.Stringify(Model.State)==before,"unfinished preparation rejects "+action+" without mutation"))return false;
            }
            return true;
        }
        string NightEconomy()=>Json.Stringify(AfterTheKnock.C.Obj("resources",Map(Get(Model.State,"resources")),"energy",Model.Energy,"day",Int(Model.State,"day"),"minute",Int(Model.State,"minute")));
        IEnumerator NightFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.20f);Canvas.ForceUpdateCanvases();
            CaptureBasementFrame(Path.Combine(nightCaptureDirectory,name+".png"));nightCaptureFrames++;
        }
        IEnumerator NightOpenPreparation(string kind)
        {
            ReturnToCorridor();
            if(kind=="fuel")
            {
                World.FocusPointForCapture("generator");SelectObject("generator");yield return new WaitForSecondsRealtime(.25f);yield return FirstHourReadGuide();
            }
            else
            {
                OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.25f);
                if(!NightRoomPointer("Пайки"))yield break;
                yield return null;yield return FirstHourReadGuide();
            }
            if(!NightClick("Night preparation open: "+kind))yield break;
            yield return kind=="fuel"?TransferSettle():RationSettle();
            NightCheck(kind=="fuel"?activeFuelTransfer!=null&&modalKind=="fuel_transfer":activeRationCrate!=null&&modalKind=="ration_crate","first-night "+kind+" opens its real physical scene without a day job");
        }
        // Shared by the focused acceptance run and the complete first-hour journey.
        // Earlier arrival checks are left intact; only the two physical reserves are performed here.
        IEnumerator NightPreparationCapturedWork(string dir)
        {
            nightCaptureDirectory=dir;nightCaptureFailed=false;nightCaptureFrames=0;
            transferCaptureDir=dir;rationCaptureDir=dir;Directory.CreateDirectory(dir);
            if(!NightCheck(NightPreparationSystem.Enabled(Model.State)&&OpeningSystem.NextStep(Model.State)=="night_fuel","first night has reached its physical reserve goal")||!NightEarlyRestBlocked())yield break;
            string economy=NightEconomy();
            yield return NightOpenPreparation("fuel");if(nightCaptureFailed)yield break;yield return NightFrame("night_fuel_closed");
            if(!NightCheck(TransferPointerMove("cap",1),"counterclockwise cap orbit unscrews actual reserve"))yield break;yield return TransferSettle();
            if(!NightCheck(TransferPointerClick("cap_destination"),"real table destination parks unscrewed cap"))yield break;yield return TransferSettle();
            if(!NightCheck(TransferPointerClick("filter"),"actual filter can be picked up"))yield break;yield return TransferSettle();
            if(!NightCheck(TransferPointerClick("filter_destination"),"actual funnel accepts filter"))yield break;yield return TransferSettle();
            if(!NightCheck(TransferPointerMove("tilt",.55f,true),"real canister handle starts moderate held pour"))yield break;
            float deadline=Time.realtimeSinceStartup+8;
            while(Float(Model.FuelTransferSnapshot(),"progress")<.22f&&Time.realtimeSinceStartup<deadline)yield return null;
            TransferRelease();yield return TransferSettle();float partial=Float(Model.FuelTransferSnapshot(),"progress");
            if(!NightCheck(partial>0&&partial<1,"actual stream has produced partial saved fuel progress")||!NightEarlyRestBlocked())yield break;
            string fuelSave=Path.Combine(dir,"isolated-profile","night-fuel-partial.json");
            if(!NightCheck(Model.SaveGame(fuelSave),"partial first-night fuel save succeeds"))yield break;
            CloseModal();Destroy(fuelTransfer.gameObject);yield return null;
            if(!NightCheck(Model.LoadGame(fuelSave),"partial fuel save reloads into a fresh mechanism"))yield break;
            yield return NightOpenPreparation("fuel");if(nightCaptureFailed)yield break;yield return NightFrame("night_fuel_partial_reload");
            if(!NightCheck(Mathf.Abs(Float(Model.FuelTransferSnapshot(),"progress")-partial)<.0001f&&Float(Model.FuelTransferSnapshot(),"cap")>.99f&&Float(Model.FuelTransferSnapshot(),"filter")>.99f,"fresh fuel actor preserves actual partial progress, cap and filter")||!NightCheck(TransferPointerMove("tilt",0,true),"actual held handle resumes saved pour"))yield break;
            deadline=Time.realtimeSinceStartup+12;
            while(Float(Model.FuelTransferSnapshot(),"progress")<Mathf.Min(.88f,partial+.15f)&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!NightCheck(activeFuelTransfer.CanFlow&&activeFuelTransfer.GetComponentsInChildren<LineRenderer>().Any(l=>l.enabled),"actual saved reserve visibly pours through its filter"))yield break;
            yield return NightFrame("night_fuel_pouring");
            while(Float(Model.FuelTransferSnapshot(),"progress")<1&&Time.realtimeSinceStartup<deadline)yield return null;
            TransferRelease();
            if(!NightCheck(Float(Model.FuelTransferSnapshot(),"progress")==1&&TransferPointerMove("tilt",-1),"reserve reaches its physical mark and canister returns upright"))yield break;yield return TransferSettle();
            if(!NightCheck(TransferPointerClick("cap"),"parked cap lifts"))yield break;yield return TransferSettle();
            if(!NightCheck(TransferPointerClick("cap_destination"),"cap returns onto actual nozzle"))yield break;yield return TransferSettle();
            if(!NightCheck(TransferPointerMove("cap",-1),"clockwise pointer orbit tightens cap"))yield break;yield return TransferSettle();yield return NightFrame("night_fuel_ready");
            if(!NightCheck(Bool(Model.FuelTransferSnapshot(),"ready"),"real fuel rig is sealed before explicit completion")||!NightClick("Night preparation finish: fuel"))yield break;yield return null;
            if(!NightCheck(Bool(Map(Get(Model.State,"flags")),"night_preparation_fuel_done")&&NightEconomy()==economy,"first-night fuel completion creates no stocks or game costs"))yield break;yield return NightFrame("night_fuel_done");
            if(!NightEarlyRestBlocked())yield break;
            yield return NightOpenPreparation("rations");if(nightCaptureFailed)yield break;yield return NightFrame("night_rations_closed");
            if(!NightCheck(RationPointerMove("latch_left",1),"left crate latch opens"))yield break;yield return RationSettle();
            if(!NightCheck(RationPointerMove("latch_right",1),"right crate latch opens"))yield break;yield return RationSettle();
            if(!NightCheck(RationPointerMove("lid",.43f),"crate lid slides partly under real pointer"))yield break;yield return RationSettle();
            string rationSave=Path.Combine(dir,"isolated-profile","night-rations-partial.json");
            if(!NightCheck(Model.SaveGame(rationSave),"partial first-night crate saves"))yield break;
            CloseModal();Destroy(rationCrate.gameObject);yield return null;
            if(!NightCheck(Model.LoadGame(rationSave),"partial crate reloads"))yield break;
            yield return NightOpenPreparation("rations");if(nightCaptureFailed)yield break;yield return NightFrame("night_rations_partial_reload");
            if(!NightCheck(Mathf.Abs(Float(Model.RationCrateSnapshot(),"lid")-.43f)<.0001f&&Bool(Map(Get(Model.State,"flags")),"night_preparation_fuel_done"),"fresh crate restores partial lid without losing prepared fuel")||!NightEarlyRestBlocked())yield break;
            if(!NightCheck(RationPointerMove("lid",1),"saved lid opens fully"))yield break;yield return RationSettle();
            foreach(int index in new[]{2,0,1})
            {
                if(!NightCheck(RationPointerPlace(index,index==2?"reject":"stock",true),"real package drag sorts index "+index))yield break;
                yield return new WaitForSecondsRealtime(.55f);RationRelease();yield return RationSettle();
            }
            if(!NightCheck(Str(Model.RationCrateSnapshot(),"package_2")=="reject"&&Str(Model.RationCrateSnapshot(),"package_0")=="stock"&&Str(Model.RationCrateSnapshot(),"package_1")=="stock","damaged package is separated from two intact night portions"))yield break;
            yield return NightFrame("night_rations_sorted");
            if(!NightCheck(RationPointerMove("lid",-1),"emptied crate lid closes"))yield break;yield return RationSettle();
            if(!NightCheck(RationPointerMove("latch_left",-1),"left crate latch closes"))yield break;yield return RationSettle();
            if(!NightCheck(RationPointerMove("latch_right",-1),"right crate latch closes"))yield break;yield return RationSettle();
            if(!NightCheck(Bool(Model.RationCrateSnapshot(),"ready"),"physical crate closes before explicit completion")||!NightClick("Night preparation finish: rations"))yield break;yield return null;
            if(!NightCheck(Bool(Map(Get(Model.State,"flags")),"night_preparation_rations_done")&&NightEconomy()==economy&&OpeningSystem.NextStep(Model.State)==(StoryPumpSystem.Enabled(Model.State)&&!StoryPumpSystem.Resolved(Model.State)?"night_pump":StoryWaterSystem.Enabled(Model.State)&&!StoryWaterSystem.Resolved(Model.State)?"night_water":"ration"),"physical night reserves complete without extra costs; ration policy remains separate"))yield break;
            yield return NightFrame("night_rations_done");
        }
        IEnumerator NightChooseRationAndWatch(string who)
        {
            ReturnToCorridor();OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.2f);
            if(!NightRoomPointer("Пайки"))yield break;yield return null;yield return FirstHourReadGuide();
            if(!NightClick("Choice: Экономный · сейчас"))yield break;yield return null;
            if(!NightCheck(OpeningSystem.NextStep(Model.State)=="watch","ration policy advances to watch decision"))yield break;
            ReturnToCorridor();OpenRoom("bedroom");yield return new WaitForSecondsRealtime(.2f);
            if(!NightCheck(FirstHourRoomPointer("Дежурство","Room artwork"),"actual bedroom notebook opens watch alternatives"))yield break;yield return null;yield return FirstHourReadGuide();
            if(!NightClick("Opening watch: "+who))yield break;yield return null;
            NightCheck(OpeningSystem.NextStep(Model.State)=="night_start"&&Bool(Map(Get(Model.State,"flags")),"opening_player_watch")== (who=="player"),"saved first shift belongs to "+who);
        }
        IEnumerator NightReadActualBook()
        {
            CloseModal();ReturnToCorridor();OpenRoom("bedroom");yield return new WaitForSecondsRealtime(.2f);
            if(!NightCheck(FirstHourRoomPointer("Молитвенник","Room artwork"),"real prayer book opens after all preparation"))yield break;
            yield return new WaitForSecondsRealtime(.9f);
            if(!NightCheck(FirstHourRoomPointer("Правая страница","Prayer book physical page input"),"actual page pointer starts read_book night transition"))yield break;
            float deadline=Time.realtimeSinceStartup+10;while(Model.Phase()!="Ночь"&&Time.realtimeSinceStartup<deadline)yield return null;
            NightCheck(Model.Phase()=="Ночь"&&Bool(Map(Get(Model.State,"flags")),"night_preparation_applied")&&Bool(Map(Get(Model.State,"flags")),"first_night_generator_failed"),"actual read_book applies reserve outcome while preserving authored first-night engine breakdown");
        }
        IEnumerator CaptureNightPreparation(string dir)
        {
            nightCaptureDirectory=dir;Directory.CreateDirectory(dir);var stack=new Stack<IEnumerator>();stack.Push(CaptureNightPreparationSteps());
            while(stack.Count>0&&!nightCaptureFailed)
            {
                bool more=false;object value=null;Exception error=null;
                try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){error=e;}
                if(error!=null){NightCheck(false,error.ToString());yield break;}
                if(!more){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        IEnumerator CaptureNightPreparationSteps()
        {
            string dir=nightCaptureDirectory;var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-nightCaptureWidth"),hi=Array.IndexOf(args,"-nightCaptureHeight");
            if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=Mathf.Clamp(w,640,3840);
            if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=Mathf.Clamp(h,480,2160);
            if(!NightCheck(Array.IndexOf(args,"-captureDir")>=0,"acceptance run requires isolated capture profile"))yield break;
            Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            Model.NewGame();
            if(!NightCheck(Model.Perform("opening_start",AfterTheKnock.C.Obj("manual_cycle",true,"night_preparation",true)).Ok,"fresh story starts opted-in first-night episode"))yield break;
            // Earlier journey is exercised by FirstHourCapture. This fixture starts at its closed-window boundary.
            var flags=Map(Get(Model.State,"flags"));
            foreach(string flag in new[]{"opening_prologue_finished","opening_vera","opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported","opening_radio","opening_sky","window_closed","neighbor_closed"})flags[flag]=true;
            Model.State["pending_event"]=new Dictionary<string,object>();BeginGame();ReturnToCorridor();
            string initial=Path.Combine(dir,"isolated-profile","night-initial.json");if(!NightCheck(Model.SaveGame(initial),"isolated pre-work branch saves"))yield break;
            yield return NightPreparationCapturedWork(dir);if(nightCaptureFailed)yield break;
            string ready=Path.Combine(dir,"isolated-profile","night-ready.json");if(!NightCheck(Model.SaveGame(ready),"both finished reserves save before policy and watch"))yield break;
            yield return NightChooseRationAndWatch("player");if(nightCaptureFailed)yield break;yield return NightFrame("night_player_watch");
            if(!NightCheck(Model.LoadGame(ready),"same prepared reserves restore for alternative watch"))yield break;
            yield return NightChooseRationAndWatch("vera");if(nightCaptureFailed)yield break;yield return NightFrame("night_vera_watch");
            yield return NightReadActualBook();if(nightCaptureFailed)yield break;
            if(!NightCheck(Float(Map(Get(Model.State,"flags")),"night_preparation_food_lost")==0&&Float(Map(Get(Model.State,"flags")),"night_preparation_fuel_lost")==0,"completed physical reserves prevent both announced losses"))yield break;
            OpenNightPreparationSummary();yield return NightFrame("night_visible_outcome");
            string outcome=NightPreparationSystem.Outcome(Model.State);
            if(!NightCheck(outcome.Length>0&&modalUI.GetComponentsInChildren<Text>().Any(t=>t.text.Contains(outcome)),"actual saved outcome is visible in summary"))yield break;
            CloseModal();
            for(int n=0;Str(Model.State,"visitor")==""&&n<8;n++){var wait=Model.Perform("wait",Payload("minutes",30));if(!NightCheck(wait.Ok,"actual wait reaches original first knock"))yield break;yield return null;}
            if(!NightCheck(Str(Model.State,"visitor")=="lev","original first knock still brings Lev"))yield break;
            ReturnToCorridor();SelectObject("door");yield return new WaitForSecondsRealtime(.5f);yield return FinishFeedbackDialogue();yield return NightFrame("night_original_knock");
            CloseModal();if(!NightCheck(Model.LoadGame(initial),"separate refusal branch restores same initial evening"))yield break;
            foreach(string kind in new[]{"fuel","rations"})
            {
                yield return NightOpenPreparation(kind);if(nightCaptureFailed)yield break;
                if(!NightClick("Night preparation skip: "+kind))yield break;yield return null;
                if(!NightCheck(!NightPreparationSystem.Resolved(Model.State,kind),"refusal preview cannot silently commit "+kind)||!NightClick("Night preparation refuse: "+kind))yield break;yield return null;
                if(!NightCheck(Bool(Map(Get(Model.State,"flags")),"night_preparation_"+kind+"_skipped"),"explicit pointer refusal records "+kind))yield break;
            }
            yield return NightChooseRationAndWatch("player");if(nightCaptureFailed)yield break;
            double food=Float(Map(Get(Model.State,"resources")),"food"),fuel=Float(Map(Get(Model.State,"resources")),"fuel");
            yield return NightReadActualBook();if(nightCaptureFailed)yield break;
            if(!NightCheck(Float(Map(Get(Model.State,"resources")),"food")==food-1&&Float(Map(Get(Model.State,"resources")),"fuel")==fuel-1,"explicit refusals lose exactly one food and one fuel on actual night transition"))yield break;
            string refusal=Path.Combine(dir,"isolated-profile","night-refused.json");string stocks=Json.Stringify(Map(Get(Model.State,"resources")));string refusedOutcome=NightPreparationSystem.Outcome(Model.State);
            if(!NightCheck(Model.SaveGame(refusal)&&Model.LoadGame(refusal)&&NightPreparationSystem.Outcome(Model.State)==refusedOutcome,"refused outcome restores from isolated night save"))yield break;
            for(int n=0;n<3;n++)Model.Perform("clock");
            if(!NightCheck(Json.Stringify(Map(Get(Model.State,"resources")))==stocks,"night reload and repeated clock never charge refusals twice"))yield break;
            OpenNightPreparationSummary();yield return NightFrame("night_refusal_outcome");
            if(!NightCheck(modalUI.GetComponentsInChildren<Text>().Any(t=>t.text.Contains(refusedOutcome)),"restored refusal outcome is actually visible"))yield break;
            string[] frames=NightPreparationWorkFrames.Concat(new[]{"night_player_watch","night_vera_watch","night_visible_outcome","night_original_knock","night_refusal_outcome"}).ToArray();
            if(!NightCheck(nightCaptureFrames==frames.Length&&ValidateCaptures(dir,frames),"all freshly captured night-preparation frames validate at requested resolution"))yield break;
            File.WriteAllText(Path.Combine(dir,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",frames.Length,"isolatedProfile",true,"physicalFuel",true,"physicalRations",true,"partialReloads",2,"watchAlternatives",2,"refusalOnce",true,"originalKnock",true,"width",Screen.width,"height",Screen.height)));
            Debug.Log("NIGHT_PREPARATION_PLAYER_OK: real first-night fuel and package pointers, two fresh partial reloads, early sleep rejection, separate ration policy, both watches, actual read_book, original failure and knock, visible outcomes and once-only refusal losses; isolated profile");Application.Quit(0);
        }
    }
}
