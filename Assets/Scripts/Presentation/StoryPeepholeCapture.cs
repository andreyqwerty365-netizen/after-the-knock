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
        string storyPeepholeDirectory;bool storyPeepholeFailed;int storyPeepholeFrames;
        bool StoryPeepholeCheck(bool ok,string message)
        {
            if(ok)return true;if(storyPeepholeFailed)return false;storyPeepholeFailed=true;
            File.WriteAllText(Path.Combine(storyPeepholeDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"observation",Model.PeepholeObservationSnapshot(),"modal",modalKind,"buttons",GetComponentsInChildren<Button>().Select(b=>(object)b.name).ToList())));
            CaptureBasementFrame(Path.Combine(storyPeepholeDirectory,"failure.png"));Debug.LogError("STORY_PEEPHOLE_FAILED: "+message);Application.Quit(1);return false;
        }
        string StoryPeepholeSave(string name)=>Path.Combine(storyPeepholeDirectory,"isolated-profile",name+".json");
        bool StoryPeepholeClick(string name)
        {var b=CaptureButton(name);return StoryPeepholeCheck(b!=null&&b.IsInteractable()&&CaptureClick(b.gameObject),"actual pointer reaches "+name);}
        bool StoryPeepholeBlocked(string action,Dictionary<string,object> p=null)
        {string before=Json.Stringify(Model.State);return StoryPeepholeCheck(!Model.Perform(action,p).Ok&&before==Json.Stringify(Model.State),"unobserved decision rejects atomically: "+action);}
        string StoryPeepholeEconomy(GameModel m)=>StoryAlarmEconomy(m)+"|"+Json.Stringify(Get(m.State,"entities"))+"|"+Str(m.State,"ending");
        IEnumerator StoryPeepholeFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.16f);Canvas.ForceUpdateCanvases();
            foreach(var b in modalUI==null?new Button[0]:modalUI.GetComponentsInChildren<Button>())
            {
                if(!b.name.StartsWith("Story peephole ",StringComparison.Ordinal)||b.name=="Story peephole reopen")continue;
                var corners=new Vector3[4];b.GetComponent<RectTransform>().GetWorldCorners(corners);if(!StoryPeepholeCheck(corners.All(p=>p.x>=-1&&p.x<=Screen.width+1&&p.y>=-1&&p.y<=Screen.height+1),"peephole action fits actual screen: "+b.name))yield break;
            }
            string path=Path.Combine(storyPeepholeDirectory,name+".png");CaptureBasementFrame(path);var image=new Texture2D(2,2);bool ok=image.LoadImage(File.ReadAllBytes(path))&&image.width==Screen.width&&image.height==Screen.height;Destroy(image);
            if(StoryPeepholeCheck(ok,"fresh actual Player frame "+name)){storyPeepholeFrames++;Debug.Log("STORY_PEEPHOLE_FRAME_OK: "+name);}
        }
        void StoryPeepholeFixture(string visitor="mark",int day=5)
        {
            CloseModal();Model.NewGame();Model.Content["events"]=new List<object>();Model.Content["horror"]=AfterTheKnock.C.Obj("enabled",false);
            var start=Model.Perform("opening_start",AfterTheKnock.C.Obj("manual_cycle",true,"peephole_episodes",true));if(!StoryPeepholeCheck(start.Ok,"capture story starts with real opt-in"))return;
            var f=Map(Get(Model.State,"flags"));f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["opening_visitor_resolved"]=true;f["generator_started"]=true;f["window_closed"]=true;f["neighbor_closed"]=true;f["cycle_rain_forecast"]=false;f["cycle_phase"]="night";f["visitor_until"]=100000;f["door_questions"]=0;f["campaign_encounter"]="arrival_mark_d2";f["campaign_meeting"]=1;f["energy"]=10d;f["energy_day"]=day;
            Model.State["day"]=day;Model.State["minute"]=1200;Model.State["visitor"]=visitor;Model.State["pending_event"]=AfterTheKnock.C.Obj();Model.State["tasks"]=new List<object>();Model.State["generator"]=100d;
            foreach(string resource in Map(Get(Model.State,"resources")).Keys.ToArray())Map(Get(Model.State,"resources"))[resource]=100d;
            if(visitor.Length>0)Npc(visitor)["status"]="outside";EventSystem.Weather(Model.State,Model.Content);RoomPlacementSystem.Normalize(Model.State,Model.Content);storyPeepholeConversationStamp="";BeginGame();
        }
        IEnumerator StoryPeepholePoint()
        {
            CloseModal();ReturnToCorridor();World.FocusPointForCapture("door");yield return new WaitForSecondsRealtime(.15f);Physics.SyncTransforms();var point=World.PickPoint(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f)));
            if(!StoryPeepholeCheck(point!=null&&point.Id=="door","actual corridor ray reaches front door"))yield break;SelectObject(point.Id);yield return null;yield return FirstHourReadGuide();
            float deadline=Time.realtimeSinceStartup+4f;while((transitioning||exteriorScene==null)&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!StoryPeepholeCheck(!transitioning,"actual approach to the door completes before inspecting its lens"))yield break;
            while(modalUI!=null&&modalUI.GetComponent<CanvasGroup>()!=null&&modalUI.GetComponent<CanvasGroup>().alpha<.999f&&Time.realtimeSinceStartup<deadline)yield return null;
            yield return null;Canvas.ForceUpdateCanvases();
            if(!StoryPeepholeCheck(exteriorScene!=null&&exteriorScene.Artwork.sprite!=null&&exteriorScene.Artwork.GetComponent<PeepholeLens>()!=null&&exteriorScene.Artwork.GetComponent<PeepholeLens>().IsActive,"real door art uses active peephole lens"))yield break;
            var snapshot=Model.PeepholeObservationSnapshot();if(modalKind=="story_peephole")
            {
                string portrait=Str(snapshot,"portrait_id");if(!StoryPeepholeCheck(exteriorScene.VisitorId==portrait&&exteriorScene.ArtworkPath==Str(snapshot,"art"),"actual lens uses current visible portrait and artwork"))yield break;
                if(portrait.Length>0)StoryPeepholeCheck(activePortrait!=null&&activePortrait.ArtworkPath==(CharacterArtwork.IsHost(portrait)?CharacterArtwork.HostPosePath(1):CharacterArtwork.DoorPath(portrait)),"actual figure texture is loaded into the lens");
            }
        }
        GameModel StoryPeepholeControl(string save,string name)
        {
            var m=new GameModel(Model.Content,Path.Combine(storyPeepholeDirectory,"isolated-profile","control-"+name));m.NewGame();if(!StoryPeepholeCheck(m.LoadGame(save),"legacy control loads same valid checkpoint: "+name))return null;Map(Get(m.State,"flags"))["story_peephole_flow"]=false;return m;
        }
        IEnumerator StoryPeepholeDecisionPage()
        {visitorDecisionPage=false;RenderExterior("door");yield return FinishFeedbackDialogue();if(!StoryPeepholeClick("Choice: Решить у порога"))yield break;yield return FinishFeedbackDialogue();}
        IEnumerator CaptureStoryPeephole(string directory)
        {
            storyPeepholeDirectory=directory;storyPeepholeFailed=false;storyPeepholeFrames=0;Directory.CreateDirectory(directory);var stack=new Stack<IEnumerator>();stack.Push(StoryPeepholeSteps());
            while(stack.Count>0&&!storyPeepholeFailed){bool next=false;object value=null;Exception error=null;try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){StoryPeepholeCheck(false,error.ToString());yield break;}if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        }
        IEnumerator StoryPeepholeSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyPeepholeWidth"),hi=Array.IndexOf(args,"-storyPeepholeHeight");if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=w;if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=h;
            if(!StoryPeepholeCheck(Array.IndexOf(args,"-captureDir")>=0,"isolated capture profile required"))yield break;GamePreferences.SetCaptureFloat("image_shake",.25f);Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            StoryPeepholeFixture();yield return StoryPeepholePoint();if(storyPeepholeFailed)yield break;
            if(!StoryPeepholeCheck(modalKind=="story_peephole"&&!Bool(Model.PeepholeObservationSnapshot(),"has_observation")&&Str(Model.PeepholeObservationSnapshot(),"text")==""&&!CaptureButton("Story peephole continue").interactable,"opening the real scene does not record facts or unlock continuation"))yield break;yield return StoryPeepholeFrame("peephole_unobserved");
            foreach(string action in new[]{"door_admit","door_refuse","door_isolate","door_supply"})if(!StoryPeepholeBlocked(action))yield break;
            string free=StoryPeepholeEconomy(Model);if(!StoryPeepholeClick("Story peephole questions"))yield break;yield return FinishFeedbackDialogue();yield return ReachCapturedVisitorQuestion("route");if(!StoryPeepholeClick("Door question: route"))yield break;yield return FinishFeedbackDialogue();
            if(!StoryPeepholeCheck(modalKind=="exterior"&&!Bool(Model.PeepholeObservationSnapshot(),"fresh"),"questions remain usable before observation without a loop"))yield break;yield return StoryPeepholeFrame("peephole_questions_before");
            yield return StoryPeepholeDecisionPage();if(!StoryPeepholeClick("Choice: Впустить"))yield break;yield return null;
            if(!StoryPeepholeCheck(modalKind=="story_peephole"&&Str(Model.State,"visitor")=="mark","attempted commitment opens the eye lens without admitting the visitor"))yield break;yield return StoryPeepholeFrame("peephole_decision_needs_observation");
            free=StoryPeepholeEconomy(Model);if(!StoryPeepholeClick("Story peephole observe"))yield break;yield return null;var snap=Model.PeepholeObservationSnapshot();string history=Str(snap,"text");
            if(!StoryPeepholeCheck(Bool(snap,"fresh")&&history.Contains(Str(Npc("mark"),"door_text"))&&StoryPeepholeEconomy(Model)==free&&Str(Model.State,"visitor")=="mark"&&CaptureButton("Story peephole continue").interactable,"explicit original peek records actual porch facts freely and never commits a decision"))yield break;yield return StoryPeepholeFrame("peephole_observed");
            CloseModal();string observed=StoryPeepholeSave("peephole-observed");if(!StoryPeepholeCheck(Model.SaveGame(observed)&&Model.LoadGame(observed)&&StoryPeepholeSystem.Fresh(Model.State,Model.Content)&&Str(Model.PeepholeObservationSnapshot(),"text")==history,"actual observed visit roundtrips save/load"))yield break;
            yield return StoryPeepholePoint();if(!StoryPeepholeCheck(modalKind=="exterior","saved fresh observation returns directly to the original visitor dialogue"))yield break;yield return FinishFeedbackDialogue();
            if(!StoryPeepholeClick("Story peephole reopen"))yield break;yield return null;yield return StoryPeepholeFrame("peephole_reloaded");if(!StoryPeepholeClick("Story peephole continue"))yield break;yield return FinishFeedbackDialogue();
            visitorDecisionPage=false;RenderExterior("door");yield return FinishFeedbackDialogue();yield return ReachCapturedVisitorQuestion("weather");if(!StoryPeepholeClick("Door question: weather"))yield break;yield return FinishFeedbackDialogue();
            if(!StoryPeepholeCheck(StoryPeepholeSystem.Fresh(Model.State,Model.Content)&&Str(Model.PeepholeObservationSnapshot(),"text")==history,"another question preserves the same observed visit and fixed visible facts"))yield break;yield return StoryPeepholeFrame("peephole_questions_after");
            CloseModal();string decisions=StoryPeepholeSave("peephole-decisions");if(!StoryPeepholeCheck(Model.SaveGame(decisions),"original decision boundary saves"))yield break;
            foreach(string action in new[]{"door_admit","door_refuse","door_isolate","door_supply"})
            {
                if(!StoryPeepholeCheck(Model.LoadGame(decisions),"restore one observed visitor boundary: "+action))yield break;var control=StoryPeepholeControl(decisions,action);if(control==null||!StoryPeepholeCheck(control.Perform(action).Ok,"legacy original decision succeeds: "+action))yield break;
                if(action=="door_admit"||action=="door_refuse")
                {yield return StoryPeepholePoint();yield return StoryPeepholeDecisionPage();if(!StoryPeepholeClick(action=="door_admit"?"Choice: Впустить":"Choice: Отказать"))yield break;yield return new WaitForSecondsRealtime(.3f);}
                else if(!StoryPeepholeCheck(Model.Perform(action).Ok,"other original decision remains available: "+action))yield break;
                if(!StoryPeepholeCheck(StoryPeepholeEconomy(Model)==StoryPeepholeEconomy(control)&&Str(Model.State,"visitor")=="","all original costs, residents and ending retained: "+action))yield break;
                if(action=="door_admit"||action=="door_refuse")yield return StoryPeepholeFrame(action=="door_admit"?"peephole_visitor_admit":"peephole_visitor_refuse");
            }
            CloseModal();if(!StoryPeepholeCheck(Model.LoadGame(decisions),"restore before a different caller"))yield break;Model.State["visitor"]="nina";storyPeepholeConversationStamp="";yield return StoryPeepholePoint();
            if(!StoryPeepholeCheck(!Bool(Model.PeepholeObservationSnapshot(),"fresh")&&Str(Model.PeepholeObservationSnapshot(),"text")==history,"new caller keeps history but requires a new look"))yield break;yield return StoryPeepholeFrame("peephole_new_visitor");
            CloseModal();if(!StoryPeepholeCheck(Model.LoadGame(decisions),"restore before repeated visit"))yield break;Map(Get(Model.State,"flags"))["campaign_meeting"]=2;yield return StoryPeepholePoint();if(!StoryPeepholeCheck(!Bool(Model.PeepholeObservationSnapshot(),"fresh"),"same face in a new meeting cannot reuse previous facts"))yield break;yield return StoryPeepholeFrame("peephole_repeat_visit");
            // A real prepared expedition creates the returning encounter; no hidden identity is manufactured.
            StoryPeepholeFixture("",2);Model.State["minute"]=480;var flags=Map(Get(Model.State,"flags"));flags["cycle_phase"]="morning";Npc("vera")["status"]="resident";Npc("vera")["location"]="kitchen";Npc("vera")["current_task"]="";Npc("vera")["fatigue"]=0d;Npc("vera")["health"]=100d;EventSystem.Weather(Model.State,Model.Content);
            if(!StoryPeepholeCheck(Model.Perform("expedition_prepare",AfterTheKnock.C.Obj("npc","vera","password","Синяя чашка","detail","cup")).Ok&&Model.Perform("expedition",AfterTheKnock.C.Obj("npc","vera")).Ok,"actual resident prepares and departs on a normal expedition"))yield break;
            var task=List(Get(Model.State,"tasks")).Select(Map).First(t=>Str(t,"npc")=="vera");int finish=Int(task,"finish_at");Model.State["day"]=finish/1440+1;Model.State["minute"]=finish%1440;TaskSystem.Finish(Model.State,Model.Content);ReturningSystem.Tick(Model.State,Model.Content);
            if(!StoryPeepholeCheck(Model.ReturningEncounter().Count>0,"actual expedition completion creates a waiting return"))yield break;storyPeepholeConversationStamp="";yield return StoryPeepholePoint();if(!StoryPeepholeCheck(Str(Model.PeepholeObservationSnapshot(),"kind")=="returning"&&!Bool(Model.PeepholeObservationSnapshot(),"fresh"),"returning arrival uses the real occupied porch instead of an empty snapshot"))yield break;yield return StoryPeepholeFrame("peephole_returning_unobserved");
            if(!StoryPeepholeClick("Story peephole questions"))yield break;yield return null;if(!StoryPeepholeClick("Returning question: password"))yield break;yield return null;
            if(!StoryPeepholeCheck(modalKind=="returning"&&!Bool(Model.PeepholeObservationSnapshot(),"fresh"),"return password remains available before looking"))yield break;
            if(!StoryPeepholeClick("Returning action: return_admit"))yield break;yield return null;if(!StoryPeepholeClick("Story peephole observe"))yield break;yield return null;if(!StoryPeepholeClick("Story peephole continue"))yield break;yield return null;
            if(!StoryPeepholeCheck(StoryPeepholeSystem.Fresh(Model.State,Model.Content)&&!Str(Model.PeepholeObservationSnapshot(),"text").Contains("origin"),"returning observation records visible facts without a hidden verdict"))yield break;yield return StoryPeepholeFrame("peephole_returning_observed");
            CloseModal();string returningSave=StoryPeepholeSave("peephole-returning");if(!StoryPeepholeCheck(Model.SaveGame(returningSave)&&Model.LoadGame(returningSave),"actual waiting return and observed facts save/load"))yield break;yield return StoryPeepholePoint();var returningControl=StoryPeepholeControl(returningSave,"return");if(returningControl==null||!StoryPeepholeCheck(returningControl.Perform("return_admit").Ok,"legacy returning admission succeeds"))yield break;
            if(!StoryPeepholeClick("Returning action: return_admit"))yield break;yield return null;if(!StoryPeepholeCheck(StoryPeepholeEconomy(Model)==StoryPeepholeEconomy(returningControl)&&Model.ReturningEncounter().Count==0,"real returning admission preserves original report and economy"))yield break;yield return StoryPeepholeFrame("peephole_returning_admitted");
            CloseModal();MainlinePresentationFixture.Opening(Model);MainlinePresentationFixture.Host(Model,"host_first");flags=Map(Get(Model.State,"flags"));flags["mainline_world_flow"]=true;flags["story_peephole_flow"]=true;flags["mainline_host_waiting"]=true;flags["mainline_host_deferred"]=false;storyPeepholeConversationStamp="";EventSystem.Weather(Model.State,Model.Content);Refresh();
            var stage=Model.MainlineSnapshot();string hostAction=Str(Map(List(Get(stage,"actions"))[0]),"id");var hostArgs=AfterTheKnock.C.Obj("stage","host_first","action",hostAction,"room","door");if(!StoryPeepholeBlocked("mainline_action",hostArgs))yield break;yield return StoryPeepholePoint();
            if(!StoryPeepholeCheck(modalKind=="story_peephole"&&Str(Model.PeepholeObservationSnapshot(),"kind")=="host"&&exteriorScene.VisitorId=="host"&&CaptureButton("Story peephole defer")!=null,"authored host is visible behind the actual lens with an optional free departure"))yield break;yield return StoryPeepholeFrame("peephole_host_unobserved");
            if(!StoryPeepholeClick("Story peephole observe"))yield break;yield return null;yield return StoryPeepholeFrame("peephole_host_observed");string hostSave=StoryPeepholeSave("peephole-host");if(!StoryPeepholeCheck(Model.SaveGame(hostSave),"observed authored host saves at original action boundary"))yield break;var hostControl=StoryPeepholeControl(hostSave,"host");if(hostControl==null||!StoryPeepholeCheck(hostControl.Perform("mainline_action",hostArgs).Ok,"legacy authored host meeting succeeds"))yield break;
            if(!StoryPeepholeClick("Story peephole continue"))yield break;yield return null;yield return ReadLateHostPages();if(!StoryPeepholeClick("Mainline action: host_first:"+hostAction))yield break;yield return DrivePhysicalMainlineCapture();yield return null;if(!StoryPeepholeCheck(StoryPeepholeEconomy(Model)==StoryPeepholeEconomy(hostControl),"actual authored host action preserves original economy and result"))yield break;yield return StoryPeepholeFrame("peephole_host_result");
            StoryPeepholeFixture("host");if(!StoryPeepholeBlocked("door_admit"))yield break;yield return StoryPeepholePoint();if(!StoryPeepholeClick("Story peephole observe"))yield break;yield return null;if(!StoryPeepholeClick("Story peephole continue"))yield break;yield return StoryPeepholeDecisionPage();if(!StoryPeepholeClick("Choice: Открыть дверь"))yield break;yield return null;if(!StoryPeepholeCheck(Str(Model.State,"ending")=="host_takeover","original dangerous host admission remains possible after actual observation"))yield break;yield return StoryPeepholeFrame("peephole_takeover");
            StoryPeepholeFixture();Map(Get(Model.State,"flags"))["story_peephole_flow"]=false;yield return StoryPeepholePoint();if(!StoryPeepholeCheck(modalKind=="exterior"&&CaptureButton("Story peephole observe")==null,"legacy visitor dialogue is unchanged without the new opt-in"))yield break;yield return FinishFeedbackDialogue();yield return StoryPeepholeFrame("peephole_legacy");
            File.WriteAllText(Path.Combine(storyPeepholeDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",storyPeepholeFrames,"width",Screen.width,"height",Screen.height,"actualDoorLens",true,"isolatedProfile",true,"observationReload",true,"questionsBeforeAndAfter",true,"originalVisitorAlternatives",4,"legacyEquivalent",true,"visitStaleness",true,"realReturningEncounter",true,"authoredHost",true,"originalTakeover",true,"legacyOrdinary",true,"noAutoCommit",true)));
            Debug.Log("STORY_PEEPHOLE_PLAYER_OK: real door ray and lens, explicit free observation and save/load, preserved questions and four original decisions, visit staleness, actual returning expedition, authored host and original dangerous ending, legacy dialogue");Application.Quit();
        }
    }
}
