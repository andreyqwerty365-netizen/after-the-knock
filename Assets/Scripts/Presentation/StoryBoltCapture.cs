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
        string storyBoltDirectory;bool storyBoltFailed;int storyBoltFrames;
        bool StoryBoltCheck(bool ok,string message)
        {
            if(ok)return true;if(storyBoltFailed)return false;storyBoltFailed=true;
            File.WriteAllText(Path.Combine(storyBoltDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"bolt",Model.DoorBoltSnapshot(),"modal",modalKind,"muted",CaptureAudioPolicy.Muted)));
            modalUI?.GetComponentInChildren<DoorBoltStage>()?.Render();CaptureBasementFrame(Path.Combine(storyBoltDirectory,"failure.png"));Debug.LogError("STORY_BOLT_FAILED: "+message);Application.Quit(1);return false;
        }
        string StoryBoltSave(string name)=>Path.Combine(storyBoltDirectory,"isolated-profile",name+".json");
        string StoryBoltEconomy(GameModel model)=>Json.Stringify(AfterTheKnock.C.Obj("resources",Get(model.State,"resources"),"day",Get(model.State,"day"),"minute",Get(model.State,"minute"),"energy",model.Energy,"player",Get(model.State,"player"),"npcs",Get(model.State,"npcs"),"entities",Get(model.State,"entities"),"tasks",Get(model.State,"tasks"),"generator",Get(model.State,"generator"),"sanity",Get(model.State,"sanity"),"ending",Get(model.State,"ending")));
        bool StoryBoltClick(string name)
        {var button=CaptureButton(name);return StoryBoltCheck(button!=null&&button.IsInteractable()&&CaptureClick(button.gameObject),"real button pointer reaches "+name);}
        bool StoryBoltBlocked(string action,Dictionary<string,object> payload=null)
        {string before=Json.Stringify(Model.State);return StoryBoltCheck(!Model.Perform(action,payload).Ok&&before==Json.Stringify(Model.State),"unprepared decision rejects atomically: "+action);}
        GameModel StoryBoltControl(string save,string name)
        {
            var control=new GameModel(Model.Content,Path.Combine(storyBoltDirectory,"isolated-profile","control-"+name));control.NewGame();
            if(!StoryBoltCheck(control.LoadGame(save),"legacy control loads identical checkpoint: "+name))return null;
            Map(Get(control.State,"flags"))["story_bolt_flow"]=false;return control;
        }
        IEnumerator StoryBoltFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.16f);Canvas.ForceUpdateCanvases();
            if(!StoryBoltCheck(CaptureAudioPolicy.Muted,"capture output remains muted for frame "+name))yield break;
            foreach(var button in modalUI==null?new Button[0]:modalUI.GetComponentsInChildren<Button>())
            {
                if(button.name!="Story bolt continue"&&button.name!="Story bolt close"&&button.name!="Physical mainline finish")continue;
                var corners=new Vector3[4];button.GetComponent<RectTransform>().GetWorldCorners(corners);
                if(!StoryBoltCheck(corners.All(p=>p.x>=-1&&p.x<=Screen.width+1&&p.y>=-1&&p.y<=Screen.height+1),"fixed bolt control fits actual screen: "+button.name))yield break;
            }
            modalUI?.GetComponentInChildren<DoorBoltStage>()?.Render();string path=Path.Combine(storyBoltDirectory,name+".png");CaptureBasementFrame(path);
            var frame=new Texture2D(2,2);bool valid=frame.LoadImage(File.ReadAllBytes(path))&&frame.width==Screen.width&&frame.height==Screen.height;Destroy(frame);
            if(StoryBoltCheck(valid,"fresh actual Player frame "+name)){storyBoltFrames++;Debug.Log("STORY_BOLT_FRAME_OK: "+name);}
        }
        DoorBoltInput StoryBoltPart(string part)=>modalUI==null?null:modalUI.GetComponentsInChildren<DoorBoltInput>().FirstOrDefault(input=>input.Part==part);
        bool StoryBoltPress(DoorBoltInput input,Func<bool,string,bool> need,out PointerEventData pointer)
        {
            pointer=null;Canvas.ForceUpdateCanvases();Physics.SyncTransforms();
            if(!need(input!=null&&input.Stage!=null,"actual physical bolt part exists"))return false;
            // Authored Meshy pivots can lie in an opening. Find a visible piece of the real mesh.
            var candidates=new List<Vector2>{input.Stage.ScreenPoint(input.Part)};
            var bounds=input.Stage.Shape(input.Part).bounds;Vector2 min=new Vector2(Screen.width,Screen.height),max=Vector2.zero;
            for(int i=0;i<8;i++){var at=input.Stage.ScreenPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));min=Vector2.Min(min,at);max=Vector2.Max(max,at);}
            min=Vector2.Max(Vector2.zero,min);max=Vector2.Min(new Vector2(Screen.width,Screen.height),max);
            for(int y=0;y<=30;y++)for(int x=0;x<=30;x++)candidates.Add(new Vector2(Mathf.Lerp(min.x,max.x,x/30f),Mathf.Lerp(min.y,max.y,y/30f)));
            var hits=new List<RaycastResult>();
            foreach(var at in candidates){var attempt=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=at,button=PointerEventData.InputButton.Left};if(!input.IsRaycastLocationValid(at,null))continue;hits.Clear();UnityEngine.EventSystems.EventSystem.current.RaycastAll(attempt,hits);if(hits.Count==0||hits[0].gameObject!=input.gameObject)continue;pointer=attempt;break;}
            if(!need(pointer!=null,"actual UI ray and physical mesh reach bolt "+input.Part))return false;pointer.pressPosition=pointer.position;
            pointer.pointerPressRaycast=hits[0];pointer.pointerPress=input.gameObject;pointer.pointerDrag=input.gameObject;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);
            return need(input.PointerActivated,"physical bolt pointer down accepted: "+input.Part);
        }
        IEnumerator StoryBoltGesture(string part,Vector2 movement,Func<bool,string,bool> need)
        {
            var input=StoryBoltPart(part);if(!StoryBoltPress(input,need,out var pointer))yield break;
            Vector2 origin=pointer.position;pointer.dragging=true;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
            for(int i=1;i<=8;i++){pointer.position=origin+movement*(i/8f);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);yield return null;}
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);yield return null;
        }
        Vector2 StoryBoltSlideMovement(DoorBoltStage stage,float delta)
        {
            var movement=stage.ScreenPoint(stage.Bar.position+stage.Bar.parent.right*(.55f*delta))-stage.ScreenPoint("bar");
            // Near an end stop the remaining travel can be smaller than the drag threshold.
            return movement.sqrMagnitude>0&&movement.magnitude<10?movement.normalized*10:movement;
        }
        public IEnumerator StoryBoltPhysicalPrepare(string target,bool night,Func<bool,string,bool> check)
        {
            Func<bool,string,bool> need=check??((ok,message)=>{if(!ok)throw new InvalidOperationException(message);return ok;});
            if(!StoryBoltSystem.Enabled(Model.State))yield break;
            if(!need(CaptureAudioPolicy.Muted,"physical bolt capture is muted before interaction"))yield break;
            string economy=StoryBoltEconomy(Model),visitor=Str(Model.State,"visitor"),mainline=Str(Model.MainlineSnapshot(),"id");
            if(modalUI==null||modalUI.GetComponentInChildren<DoorBoltStage>()==null)OpenStoryBolt(target,CloseModal,night);
            yield return null;Canvas.ForceUpdateCanvases();var stage=modalUI?.GetComponentInChildren<DoorBoltStage>();
            if(!need(stage!=null&&StoryBoltPart("bar")!=null&&StoryBoltPart("catch")!=null,"actual manor bolt scene and both inputs are open"))yield break;
            float destination=target=="closed"?1:0;
            if(Mathf.Abs(stage.Position-destination)>.001f)
            {
                if(!stage.CatchUp){yield return StoryBoltGesture("catch",Vector2.up*64,need);if(!need(stage.CatchUp,"vertical gesture lifts actual keeper"))yield break;}
                for(int i=0;i<8&&Mathf.Abs(stage.Position-destination)>.001f;i++)
                {
                    float before=stage.Position;Vector3 physical=stage.Bar.position;float delta=Mathf.Clamp(destination-before,-.2f,.2f);
                    yield return StoryBoltGesture("bar",StoryBoltSlideMovement(stage,delta),need);
                    if(!need(Mathf.Abs(stage.Position-before)>.0001f&&Vector3.Distance(physical,stage.Bar.position)>.0001f,"horizontal gesture moves saved position and real metal bar"))yield break;
                }
            }
            if(!need(Mathf.Abs(stage.Position-destination)<=.001f,"actual bar reaches intended "+target+" end stop"))yield break;
            if(stage.CatchUp){yield return StoryBoltGesture("catch",Vector2.down*64,need);if(!need(!stage.CatchUp,"vertical gesture lowers actual keeper"))yield break;}
            bool Ready()=>night?StoryBoltSystem.NightReady(Model.State):StoryBoltSystem.Ready(Model.State,Model.Content,target);
            bool WorkReady()=>modalKind!="mainline_work"||physicalKind!="door"||MainlineWorkSystem.Ready(Model.State,physicalStage,physicalAction);
            if(!Ready()||!WorkReady())
            {
                var input=StoryBoltPart("bar");if(!StoryBoltPress(input,need,out var pointer))yield break;
                float deadline=Time.realtimeSinceStartup+6;while((!Ready()||!WorkReady())&&Time.realtimeSinceStartup<deadline)yield return null;
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);
            }
            if(!need(Ready()&&WorkReady()&&!stage.CatchUp&&Mathf.Abs(stage.Position-destination)<=.001f,"real held bar verifies target and matching original door work"))yield break;
            need(StoryBoltEconomy(Model)==economy&&Str(Model.State,"visitor")==visitor&&Str(Model.MainlineSnapshot(),"id")==mainline,"physical preparation is free and never commits an answer or next stage");
        }
        void StoryBoltFixture(string kind="visitor",bool enabled=true)
        {
            CloseModal();ReturnToCorridor();Model.NewGame();Model.Content["events"]=new List<object>();Model.Content["horror"]=AfterTheKnock.C.Obj("enabled",false);
            if(!StoryBoltCheck(Model.Perform("opening_start",AfterTheKnock.C.Obj("manual_cycle",true,"bolt_episodes",enabled)).Ok,"isolated story starts with actual bolt opt-in"))return;
            if(kind=="bandit"&&!StoryBoltCheck(Model.Perform("mainline_start").Ok,"bandit fixture uses actual mainline start"))return;
            var flags=Map(Get(Model.State,"flags"));foreach(string flag in new[]{"opening_complete","opening_prologue_finished","opening_visitor_resolved","generator_started","window_closed","neighbor_closed"})flags[flag]=true;
            foreach(string flag in new[]{"cycle_rain_forecast","story_peephole_flow","story_prayer_flow","story_alarm_flow","story_temperature_flow","story_rats_flow","story_window_flow","story_neighbor_flow","story_radio_flow","night_preparation_flow","mainline_host_waiting"})flags[flag]=false;
            flags["cycle_phase"]=kind=="night"?"evening":"night";flags["visitor_until"]=100000;flags["door_questions"]=0;flags["campaign_encounter"]="arrival_mark_d2";flags["campaign_meeting"]=1;flags["energy"]=10d;flags["energy_day"]=8;
            Model.State["day"]=8;Model.State["minute"]=kind=="night"?1080:1200;Model.State["visitor"]=kind=="visitor"?"mark":"";Model.State["pending_event"]=AfterTheKnock.C.Obj();Model.State["tasks"]=new List<object>();Model.State["generator"]=100d;
            foreach(string resource in Map(Get(Model.State,"resources")).Keys.ToArray())Map(Get(Model.State,"resources"))[resource]=100d;
            if(kind=="returning")Map(Get(Model.State,"modernization"))["returning"]=AfterTheKnock.C.Obj("id","return_mark_bolt","entity_id","mark","character_id","mark","at",AfterTheKnock.C.Now(Model.State),"preparation",AfterTheKnock.C.Obj("password","Синяя чашка","detail","cup","detail_answer","Трещина у ручки.","prepared_at",AfterTheKnock.C.Now(Model.State)-90,"used",true,"in_use",true),"asked",new List<object>(),"last_answer","","tutorial",false,"borrowed_password",false,"recalled",false,"report_paid",false,"reckless",false);
            if(kind=="bandit")
            {
                Map(Get(Model.State,"mainline_state"))["stage"]="bandit_stand";
                foreach(string id in new[]{"vera","lev","nina","mark","pavel"})Npc(id)["status"]="resident";
                foreach(var flag in List(Get(MainlineSystem.Stage(Model.State,Model.Content),"requires")))flags[Convert.ToString(flag)]=true;
            }
            EventSystem.Weather(Model.State,Model.Content);RoomPlacementSystem.Normalize(Model.State,Model.Content);BeginGame();
        }
        IEnumerator StoryBoltDoor()
        {
            CloseModal();ReturnToCorridor();World.FocusPointForCapture("door");yield return new WaitForSecondsRealtime(.15f);Physics.SyncTransforms();
            var point=World.PickPoint(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f)));if(!StoryBoltCheck(point!=null&&point.Id=="door","actual corridor ray reaches wooden entrance"))yield break;
            SelectObject(point.Id);yield return null;yield return FirstHourReadGuide();
            float deadline=Time.realtimeSinceStartup+4;while(transitioning&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!StoryBoltCheck(!transitioning,"actual approach to the door settles"))yield break;yield return FinishFeedbackDialogue();Canvas.ForceUpdateCanvases();
        }
        IEnumerator StoryBoltDecisionPage()
        {
            visitorDecisionPage=false;RenderExterior("door");yield return FinishFeedbackDialogue();
            if(!StoryBoltClick("Choice: Решить у порога"))yield break;yield return FinishFeedbackDialogue();
        }
        IEnumerator CaptureStoryBolt(string directory)
        {
            storyBoltDirectory=directory;storyBoltFailed=false;storyBoltFrames=0;Directory.CreateDirectory(directory);Directory.CreateDirectory(Path.Combine(directory,"isolated-profile"));var stack=new Stack<IEnumerator>();stack.Push(StoryBoltSteps());
            while(stack.Count>0&&!storyBoltFailed){bool next=false;object value=null;Exception error=null;try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){StoryBoltCheck(false,error.ToString());yield break;}if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        }
        IEnumerator StoryBoltSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyBoltWidth"),hi=Array.IndexOf(args,"-storyBoltHeight");if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=w;if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=h;
            if(!StoryBoltCheck(Array.IndexOf(args,"-captureDir")>=0&&CaptureAudioPolicy.Muted,"isolated profile and muted output precede all capture sources"))yield break;
            Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);if(!StoryBoltCheck(Screen.width==width&&Screen.height==height,"requested actual Player resolution is active"))yield break;
            StoryBoltFixture();yield return StoryBoltDoor();
            if(!StoryBoltCheck(modalKind=="exterior"&&CaptureButton("Story bolt reopen")!=null,"ordinary conversation remains available before bolt preparation"))yield break;
            var question=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(button=>button.name.StartsWith("Door question: ",StringComparison.Ordinal));if(!StoryBoltCheck(question!=null&&CaptureClick(question.gameObject),"actual questions remain available before bolt proof"))yield break;yield return FinishFeedbackDialogue();
            yield return StoryBoltDecisionPage();if(!StoryBoltClick("Choice: Отказать"))yield break;yield return null;
            if(!StoryBoltCheck(modalKind=="story_bolt"&&Str(Model.State,"visitor")=="mark"&&!Bool(Model.DoorBoltSnapshot(),"closed_ready"),"original refusal opens closed preparation without committing"))yield break;yield return StoryBoltFrame("bolt_closed_goal");
            var stage=modalUI.GetComponentInChildren<DoorBoltStage>();float before=stage.Position;Vector3 oldTransform=stage.Bar.position;
            yield return StoryBoltGesture("bar",StoryBoltSlideMovement(stage,.3f),StoryBoltCheck);
            if(!StoryBoltCheck(stage.Position==before&&stage.Bar.position==oldTransform,"lowered keeper blocks actual horizontal bar gesture"))yield break;yield return StoryBoltFrame("bolt_keeper_blocks");
            yield return StoryBoltGesture("catch",Vector2.up*64,StoryBoltCheck);if(!StoryBoltCheck(stage.CatchUp,"actual keeper lifts before partial travel"))yield break;
            yield return StoryBoltGesture("bar",StoryBoltSlideMovement(stage,.45f),StoryBoltCheck);float partial=stage.Position;
            if(!StoryBoltCheck(partial>.1f&&partial<.9f&&!Bool(Model.DoorBoltSnapshot(),"closed_ready"),"real horizontal drag preserves partial progress without proof"))yield break;yield return StoryBoltFrame("bolt_partial");
            if(!StoryBoltClick("Story bolt close"))yield break;yield return null;CloseModal();string partialSave=StoryBoltSave("bolt-partial");
            if(!StoryBoltCheck(Model.SaveGame(partialSave)&&Model.LoadGame(partialSave),"actual partial bolt state roundtrips valid isolated save"))yield break;BeginGame();OpenStoryBolt("closed",CloseModal);yield return null;stage=modalUI.GetComponentInChildren<DoorBoltStage>();
            if(!StoryBoltCheck(Mathf.Abs(stage.Position-partial)<.0001f&&stage.CatchUp&&!Bool(Model.DoorBoltSnapshot(),"closed_ready"),"reload restores real bar and raised keeper without fabricated readiness"))yield break;yield return StoryBoltFrame("bolt_partial_reloaded");
            yield return StoryBoltPhysicalPrepare("closed",false,StoryBoltCheck);if(storyBoltFailed)yield break;yield return StoryBoltFrame("bolt_closed_ready");
            if(!StoryBoltCheck(Str(Model.State,"visitor")=="mark"&&CaptureButton("Story bolt continue").interactable,"complete closed proof leaves original decision pending"))yield break;
            Map(Get(Model.State,"flags"))["campaign_meeting"]=2;if(!StoryBoltCheck(!Bool(Model.DoorBoltSnapshot(),"closed_ready"),"repeat meeting with same face cannot reuse prior proof"))yield break;
            CloseModal();yield return StoryBoltPhysicalPrepare("closed",false,StoryBoltCheck);if(storyBoltFailed)yield break;CloseModal();
            foreach(string action in new[]{"door_admit","door_refuse","door_isolate","door_supply"})
            {
                StoryBoltFixture();foreach(string blocked in new[]{"door_admit","door_refuse","door_isolate","door_supply"})if(!StoryBoltBlocked(blocked))yield break;
                string target=StoryBoltSystem.Target(action);
                if(action=="door_admit"){yield return StoryBoltPhysicalPrepare("closed",false,StoryBoltCheck);if(storyBoltFailed)yield break;CloseModal();}
                yield return StoryBoltPhysicalPrepare(target,false,StoryBoltCheck);if(storyBoltFailed)yield break;
                if(action=="door_admit")yield return StoryBoltFrame("bolt_open_ready");
                CloseModal();string save=StoryBoltSave("bolt-"+action);if(!StoryBoltCheck(Model.SaveGame(save),"actual prepared visitor boundary saves: "+action))yield break;var control=StoryBoltControl(save,action);
                if(control==null||!StoryBoltCheck(control.Perform(action).Ok,"original legacy alternative succeeds: "+action))yield break;
                if(action=="door_admit"||action=="door_refuse")
                {
                    yield return StoryBoltDoor();yield return StoryBoltDecisionPage();if(!StoryBoltClick(action=="door_admit"?"Choice: Впустить":"Choice: Отказать"))yield break;yield return new WaitForSecondsRealtime(.3f);
                }
                else if(!StoryBoltCheck(Model.Perform(action).Ok,"original explicit alternative remains selectable: "+action))yield break;
                if(!StoryBoltCheck(StoryBoltEconomy(Model)==StoryBoltEconomy(control)&&Str(Model.State,"visitor")=="","all original visitor effects and full economy retained: "+action))yield break;
                if(action=="door_admit"||action=="door_refuse")yield return StoryBoltFrame(action=="door_admit"?"bolt_visitor_admit":"bolt_visitor_refuse");
            }
            StoryBoltFixture("returning");foreach(string action in new[]{"return_admit","return_isolate","return_refuse"})if(!StoryBoltBlocked(action))yield break;
            yield return StoryBoltDoor();if(!StoryBoltClick("Returning question: password"))yield break;yield return null;
            if(!StoryBoltCheck(modalKind=="returning"&&!Bool(Model.DoorBoltSnapshot(),"open_ready"),"return questions remain available before preparation"))yield break;yield return StoryBoltFrame("bolt_returning_guard");
            string pending=Str(Model.ReturningEncounter(),"id");if(!StoryBoltClick("Returning action: return_admit"))yield break;yield return null;
            yield return StoryBoltPhysicalPrepare("open",false,StoryBoltCheck);if(storyBoltFailed)yield break;
            if(!StoryBoltCheck(Str(Model.ReturningEncounter(),"id")==pending,"preparing open bolt never admits returning guest automatically"))yield break;yield return StoryBoltFrame("bolt_returning_ready");
            string returningSave=StoryBoltSave("bolt-returning");if(!StoryBoltCheck(Model.SaveGame(returningSave),"actual returning decision boundary saves"))yield break;var returningControl=StoryBoltControl(returningSave,"returning");
            if(returningControl==null||!StoryBoltCheck(returningControl.Perform("return_admit").Ok,"legacy returning admission succeeds"))yield break;
            if(!StoryBoltClick("Story bolt continue"))yield break;yield return null;if(!StoryBoltClick("Returning action: return_admit"))yield break;yield return null;
            if(!StoryBoltCheck(Model.ReturningEncounter().Count==0&&StoryBoltEconomy(Model)==StoryBoltEconomy(returningControl),"real returning UI admission retains complete original economy"))yield break;yield return StoryBoltFrame("bolt_returning_admitted");
            foreach(string action in new[]{"hold_against_bandits","defend_bandit_entry"})
            {
                StoryBoltFixture("bandit");var payload=AfterTheKnock.C.Obj("stage","bandit_stand","action",action,"room","door");if(!StoryBoltBlocked("mainline_action",payload))yield break;
                yield return StoryBoltDoor();if(!StoryBoltClick("Mainline action: bandit_stand:"+action))yield break;yield return null;
                if(!StoryBoltCheck(modalKind=="mainline_work"&&modalUI.GetComponentInChildren<DoorBoltStage>()!=null&&CaptureNode("Work motion")==null&&MainlineWorkSystem.Matches(Model.State,"bandit_stand",action),"actual original bandit UI begins door work using manor bolt"))yield break;
                double energy=Model.Energy;yield return StoryBoltPhysicalPrepare("closed",false,StoryBoltCheck);if(storyBoltFailed)yield break;
                if(!StoryBoltCheck(MainlineWorkSystem.Ready(Model.State,"bandit_stand",action)&&Model.Energy==energy,"real three-second bolt hold feeds original work without extra energy"))yield break;
                yield return StoryBoltFrame(action=="hold_against_bandits"?"bolt_bandit_hold_ready":"bolt_bandit_defend_ready");
                string save=StoryBoltSave("bolt-"+action);if(!StoryBoltCheck(Model.SaveGame(save),"actual bandit decision boundary saves: "+action))yield break;var control=StoryBoltControl(save,action);
                if(control==null||!StoryBoltCheck(control.Perform("mainline_action",payload).Ok,"legacy original bandit decision succeeds: "+action))yield break;
                if(!StoryBoltClick("Physical mainline finish"))yield break;yield return null;
                if(!StoryBoltCheck(StoryBoltEconomy(Model)==StoryBoltEconomy(control)&&Math.Abs(Model.Energy-energy+1)<.001&&Str(Model.MainlineSnapshot(),"id")=="mark_departure","actual bandit alternative preserves original next stage, full costs and one energy: "+action))yield break;
                yield return StoryBoltFrame(action=="hold_against_bandits"?"bolt_bandit_hold_result":"bolt_bandit_defend_result");
            }
            StoryBoltFixture("night");if(!StoryBoltBlocked("read_book"))yield break;yield return StoryBoltPhysicalPrepare("closed",true,StoryBoltCheck);if(storyBoltFailed)yield break;
            if(!StoryBoltCheck(Model.Phase()=="Вечер","physical securing never starts night automatically"))yield break;yield return StoryBoltFrame("bolt_night_ready");
            CloseModal();string nightSave=StoryBoltSave("bolt-night");if(!StoryBoltCheck(Model.SaveGame(nightSave),"secured original night boundary saves"))yield break;var nightControl=StoryBoltControl(nightSave,"night");
            if(nightControl==null||!StoryBoltCheck(nightControl.Perform("read_book").Ok&&Model.Perform("read_book").Ok&&Model.Phase()=="Ночь"&&StoryBoltEconomy(Model)==StoryBoltEconomy(nightControl),"explicit original night action retains identical economy after securing"))yield break;Refresh();yield return StoryBoltFrame("bolt_night_started");
            StoryBoltFixture("visitor",false);yield return StoryBoltDoor();if(!StoryBoltCheck(CaptureButton("Story bolt reopen")==null,"legacy door retains original UI without bolt controls"))yield break;
            yield return StoryBoltDecisionPage();if(!StoryBoltClick("Choice: Отказать"))yield break;yield return new WaitForSecondsRealtime(.3f);
            if(!StoryBoltCheck(Str(Model.State,"visitor")==""&&!StoryBoltSystem.Enabled(Model.State),"legacy ordinary refusal still works without new proof"))yield break;yield return StoryBoltFrame("bolt_legacy");
            File.WriteAllText(Path.Combine(storyBoltDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",storyBoltFrames,"width",Screen.width,"height",Screen.height,"muted",CaptureAudioPolicy.Muted,"isolatedProfile",true,"actualPointerPhysics",true,"keeperBlocks",true,"partialReload",true,"noAutoCommit",true,"visitorAlternatives",4,"returnGuards",3,"returningActualUI",true,"banditActualAlternatives",2,"originalBanditEnergy",1,"nightLegacyEquivalent",true,"visitStaleness",true,"legacyOrdinary",true,"legacyEquivalent",true)));
            Debug.Log("STORY_BOLT_PLAYER_OK: actual manor bolt pointers; keeper and horizontal travel; partial reload; explicit visitor, return and both bandit decisions; original economy and one energy; secured night; stale repeat visits; muted isolated capture");Application.Quit();
        }
    }
}
