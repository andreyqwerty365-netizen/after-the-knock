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
        string pumpCaptureDirectory;bool pumpCaptureFailed;int pumpCaptureFrames,pumpPointerHits;
        bool PumpCheck(bool ok,string message)
        {
            if(ok)return true;if(pumpCaptureFailed)return false;pumpCaptureFailed=true;Directory.CreateDirectory(pumpCaptureDirectory);
            File.WriteAllText(Path.Combine(pumpCaptureDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"snapshot",Model.StoryPumpSnapshot(),"modal",modalKind)));
            storyPumpStage?.Render();CaptureBasementFrame(Path.Combine(pumpCaptureDirectory,"failure.png"));Debug.LogError("STORY_PUMP_FAILED: "+message);Application.Quit(1);return false;
        }
        string PumpSave(string name)=>Path.Combine(pumpCaptureDirectory,"isolated-profile",name+".json");
        bool PumpClick(string name){var b=CaptureButton(name);return PumpCheck(b!=null&&b.IsInteractable()&&CaptureClick(b.gameObject),"actual button pointer clicks "+name);}
        bool PumpBlocked(string action,Dictionary<string,object> payload=null){string before=Json.Stringify(Model.State);var result=Model.Perform(action,payload);return PumpCheck(!result.Ok&&before==Json.Stringify(Model.State),"unready action fails atomically: "+action);}
        string PumpWaterState(){var s=Model.StoryWaterSnapshot();return Json.Stringify(AfterTheKnock.C.Obj("cap",Get(s,"cap"),"filter",Get(s,"filter"),"tilt",Get(s,"tilt"),"progress",Get(s,"progress"),"ready",Get(s,"ready"),"done",Get(s,"done"),"skipped",Get(s,"skipped")));}
        string PumpEconomy(GameModel m,double waterAdjustment=0)
        {
            var resources=Map(Json.Parse(Json.Stringify(Get(m.State,"resources"))));resources["water"]=Math.Round(D.F(resources,"water")+waterAdjustment,6);
            return Json.Stringify(AfterTheKnock.C.Obj("resources",resources,"day",Int(m.State,"day"),"minute",Int(m.State,"minute"),"energy",m.Energy,"player",Get(m.State,"player"),"npcs",Get(m.State,"npcs"),"generator",Get(m.State,"generator"),"sanity",Get(m.State,"sanity"),"tasks",Get(m.State,"tasks")));
        }
        IEnumerator PumpFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.16f);Canvas.ForceUpdateCanvases();if(!PumpCheck(CaptureAudioPolicy.Muted,"capture remains muted: "+name))yield break;
            foreach(var b in modalUI==null?new Button[0]:modalUI.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Story pump ",StringComparison.Ordinal)).ToArray())
            {var corners=new Vector3[4];b.GetComponent<RectTransform>().GetWorldCorners(corners);if(!PumpCheck(corners.All(c=>c.x>=-1&&c.x<=Screen.width+1&&c.y>=-1&&c.y<=Screen.height+1),"pump fixed decision fits viewport: "+b.name))yield break;}
            if(storyPumpStage!=null&&!PumpCheck(storyPumpStage.OnScreen("lever")&&storyPumpStage.OnScreen("valve"),"actual lever and valve fit render viewport"))yield break;
            storyPumpStage?.Render();string path=Path.Combine(pumpCaptureDirectory,name+".png");CaptureBasementFrame(path);var image=new Texture2D(2,2);bool valid=image.LoadImage(File.ReadAllBytes(path))&&image.width==Screen.width&&image.height==Screen.height;Destroy(image);
            if(PumpCheck(valid,"fresh actual Player frame: "+name)){pumpCaptureFrames++;Debug.Log("STORY_PUMP_FRAME_OK: "+name);}
        }
        IEnumerator PumpOpen(Func<bool,string,bool> need)
        {
            CloseModal();ReturnToCorridor();yield return null;World.FocusPointForCapture("pump");yield return new WaitForSecondsRealtime(.18f);World.SetInputEnabled(false);Physics.SyncTransforms();
            // Gravity settles the capsule after teleport. Aim from the actual settled eye,
            // then keep it still until the same real first-person ray opens the object.
            var origin=World.Eye.transform.position;bool aimed=false;
            foreach(var shape in World.Points["pump"].VisualRoot.GetComponentsInChildren<Collider>())
            {
                if(!shape.enabled||!shape.gameObject.activeInHierarchy)continue;var bounds=shape.bounds;
                for(int sample=0;sample<81;sample++)
                {
                    var target=bounds.center+new Vector3((sample%9-4)*bounds.extents.x*.2f,(sample/9-4)*bounds.extents.y*.2f,0);
                    var visible=World.PickPoint(new Ray(origin,target-origin));if(visible==null||visible.Id!="pump")continue;
                    World.Eye.transform.rotation=Quaternion.LookRotation(target-origin);aimed=true;break;
                }
                if(aimed)break;
            }
            var point=World.PickPoint(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f,0)));
            if(point==null||point.Id!="pump")Debug.Log("PUMP_APPROACH_MISS: eye="+World.Eye.transform.position+" forward="+World.Eye.transform.forward+" actual="+(point==null?"none":point.Id)+" hits="+string.Join(";",Physics.RaycastAll(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f,0)),2.7f).OrderBy(h=>h.distance).Select(h=>h.collider.name+"@"+h.distance))+" source="+string.Join(";",World.Points["pump"].VisualRoot.GetComponentsInChildren<Collider>(true).Select(c=>c.name+" active="+c.gameObject.activeInHierarchy+" enabled="+c.enabled+" bounds="+c.bounds)));
            if(!need(point!=null&&point.Id=="pump","actual first-person ray reaches existing Artec pump"))yield break;SelectObject(point.Id);yield return null;Canvas.ForceUpdateCanvases();need(storyPumpStage!=null&&modalKind=="story_pump","external pump opens manual first-night service before day-four access");
        }
        IEnumerator PumpGesture(string part,float delta,Func<bool,string,bool> need)
        {
            var input=modalUI?.GetComponentsInChildren<StoryPumpInput>().FirstOrDefault(i=>i.Part==part);if(!need(input!=null&&storyPumpStage!=null,"actual pump control exists: "+part))yield break;
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();var p=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=storyPumpStage.ScreenPoint(part),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(p,hits);
            if(!need(input.IsRaycastLocationValid(p.position,null)&&hits.Count>0&&hits[0].gameObject==input.gameObject,"actual UI ray and control collider reach pump "+part))yield break;pumpPointerHits++;
            p.pressPosition=p.position;p.pointerPressRaycast=hits[0];p.pointerPress=input.gameObject;p.pointerDrag=input.gameObject;ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerDownHandler);if(!need(input.PointerActivated,"actual pump control accepts pointer down: "+part))yield break;
            Vector2 origin=p.position,center=storyPumpStage.Center(part),radial=origin-center;float angle=Mathf.Atan2(radial.y,radial.x);Vector2 movement=storyPumpStage.LeverMovement(delta);p.dragging=true;ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.beginDragHandler);
            var rigid=storyPumpStage.Casting.localToWorldMatrix;var partPosition=storyPumpStage.Part(part).position;var partRotation=storyPumpStage.Part(part).rotation;
            for(int i=1;i<=24;i++)
            {
                float a=angle+delta*Mathf.PI*2*i/24;p.position=part=="valve"?center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radial.magnitude:origin+movement*i/24f;
                ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.dragHandler);yield return null;
                if(!need(storyPumpStage.Casting.localToWorldMatrix==rigid,"Artec scanned casting stays rigid during manual gesture"))yield break;
            }
            ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.endDragHandler);yield return null;
            // Blocked lever gestures are checked by their caller. Every accepted gesture moves real geometry.
            if(part=="valve"||Float(Model.StoryPumpSnapshot(),"valve")>=.95f)need(Vector3.Distance(storyPumpStage.Part(part).position,partPosition)>.0001f||Quaternion.Angle(storyPumpStage.Part(part).rotation,partRotation)>.01f,"saved pump input moves actual "+part+" geometry");
        }
        IEnumerator StoryPumpPrepare(Func<bool,string,bool> need)
        {
            if(!StoryPumpSystem.Enabled(Model.State)||StoryPumpSystem.Resolved(Model.State))yield break;yield return PumpOpen(need);if(storyPumpStage==null)yield break;
            if(!Bool(Model.StoryPumpSnapshot(),"ready"))
            {
                float valve=Float(Model.StoryPumpSnapshot(),"valve");if(valve<.999f){yield return PumpGesture("valve",1-valve,need);if(!need(Float(Model.StoryPumpSnapshot(),"valve")>=.95f,"actual valve opens fully"))yield break;}
                for(int guard=0;Int(Model.StoryPumpSnapshot(),"strokes")<4&&guard<5;guard++)
                {
                    float lever=Float(Model.StoryPumpSnapshot(),"lever");if(lever<.999f)yield return PumpGesture("lever",1-lever,need);
                    if(!need(Float(Model.StoryPumpSnapshot(),"lever")>=.999f,"actual manual lever reaches lower stop"))yield break;int before=Int(Model.StoryPumpSnapshot(),"strokes");yield return PumpGesture("lever",-1,need);
                    if(!need(Float(Model.StoryPumpSnapshot(),"lever")<=.001f&&Int(Model.StoryPumpSnapshot(),"strokes")==Math.Min(4,before+1),"actual return stroke counts exactly once"))yield break;
                }
                if(!need(Int(Model.StoryPumpSnapshot(),"strokes")==4,"four complete physical strokes finish manual priming"))yield break;yield return PumpGesture("valve",-1,need);
            }
            var finish=CaptureButton("Story pump finish");if(!need(Bool(Model.StoryPumpSnapshot(),"ready")&&!StoryPumpSystem.Resolved(Model.State)&&finish!=null&&finish.IsInteractable()&&CaptureClick(finish.gameObject),"manual readiness requires separate pointer confirmation for water gain"))yield break;yield return null;
            need(Bool(Model.StoryPumpSnapshot(),"done"),"explicit pointer confirms completed manual supply");CloseModal();
        }
        IEnumerator PumpGuides()
        {
            for(int i=0;modalKind=="guide"&&i<4;i++){yield return new WaitForSecondsRealtime(.2f);var b=CaptureButton("Guide close")??CaptureButton("Guide continue");if(!PumpCheck(b!=null&&CaptureClick(b.gameObject),"read actual original mechanic introduction"))yield break;yield return null;}PumpCheck(modalKind!="guide","original mechanic guide resumes its interaction");
        }
        bool PumpRoomPointer(string label,string inputName="Room artwork")
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();var target=roomStage?.ObjectTarget(label);var input=GetComponentsInChildren<MonoBehaviour>().FirstOrDefault(i=>(i is RoomObjectInput||i is PrayerBookInput)&&i.name==inputName);
            if(!PumpCheck(target!=null&&input!=null,"actual room input and target exist: "+label))return false;var rect=input.GetComponent<RectTransform>();var bounds=target.Bounds;Vector2 min=Vector2.one,max=Vector2.zero;
            for(int i=0;i<8;i++){var p=roomStage.Eye.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(p.z<=0)continue;min=Vector2.Min(min,p);max=Vector2.Max(max,p);}min=Vector2.Max(Vector2.zero,min);max=Vector2.Min(Vector2.one,max);
            for(int y=0;y<=26;y++)for(int x=0;x<=26;x++)
            {
                var uv=new Vector2(Mathf.Lerp(min.x,max.x,x/26f),Mathf.Lerp(min.y,max.y,y/26f));var w=rect.TransformPoint(new Vector3(rect.rect.xMin+uv.x*rect.rect.width,rect.rect.yMin+uv.y*rect.rect.height,0));var p=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,w),button=PointerEventData.InputButton.Left};
                var actual=input is RoomObjectInput room?room.Pick(p.position):((PrayerBookInput)input).Pick(p.position);if(actual!=target)continue;var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(p,hits);if(hits.Count>0&&hits[0].gameObject==input.gameObject)return PumpCheck(ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerClickHandler),"actual room pointer dispatches "+label);
            }
            return PumpCheck(false,"real room pointer cannot reach "+label);
        }
        IEnumerator PumpPolicies(string ration,string watch)
        {
            ReturnToCorridor();OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.2f);if(!PumpRoomPointer("Пайки"))yield break;yield return null;yield return PumpGuides();
            var b=GetComponentsInChildren<Button>().FirstOrDefault(x=>x.name.StartsWith("Choice: "+RationName(ration),StringComparison.Ordinal));if(!PumpCheck(b!=null&&b.IsInteractable()&&CaptureClick(b.gameObject),"actual original ration choice "+ration))yield break;yield return null;
            ReturnToCorridor();OpenRoom("bedroom");yield return new WaitForSecondsRealtime(.2f);if(!PumpRoomPointer("Дежурство"))yield break;yield return null;yield return PumpGuides();if(!PumpClick("Opening watch: "+watch))yield break;yield return null;
            PumpCheck(Str(Model.State,"ration")==ration&&Bool(Map(Get(Model.State,"flags")),"opening_player_watch")== (watch=="player"),"original ration and watch persist independently");
        }
        IEnumerator PumpBook()
        {
            ReturnToCorridor();OpenRoom("bedroom");yield return new WaitForSecondsRealtime(.2f);if(!PumpRoomPointer("Молитвенник"))yield break;yield return new WaitForSecondsRealtime(.9f);if(!PumpRoomPointer("Правая страница","Prayer book physical page input"))yield break;
            float deadline=Time.realtimeSinceStartup+10;while(Model.Phase()!="Ночь"&&Time.realtimeSinceStartup<deadline)yield return null;PumpCheck(Model.Phase()=="Ночь","actual prayer book begins original night");
        }
        IEnumerator CaptureStoryPump(string directory)
        {
            pumpCaptureDirectory=directory;pumpCaptureFailed=false;pumpCaptureFrames=pumpPointerHits=0;Directory.CreateDirectory(directory);var stack=new Stack<IEnumerator>();stack.Push(StoryPumpSteps());
            while(stack.Count>0&&!pumpCaptureFailed){bool more=false;object value=null;Exception error=null;try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){PumpCheck(false,error.ToString());yield break;}if(!more){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        }
        IEnumerator StoryPumpSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyPumpWidth"),hi=Array.IndexOf(args,"-storyPumpHeight");if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=w;if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=h;
            if(!PumpCheck(Array.IndexOf(args,"-captureDir")>=0&&CaptureAudioPolicy.Muted,"isolated muted capture required"))yield break;Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            Model.NewGame();Model.Content["events"]=new List<object>();Model.Content["horror"]=AfterTheKnock.C.Obj("enabled",false);if(!PumpCheck(Model.Perform("opening_start",AfterTheKnock.C.Obj("manual_cycle",true,"pump_episodes",true,"water_episodes",true)).Ok,"new opening explicitly opts into separate pump and canister episodes"))yield break;
            if(!PumpCheck(Model.Perform("opening_cistern_inspection_enable").Ok,"fixture installs the physical cistern used by the actual prologue"))yield break;
            // The existing first-hour capture covers arrival; this checkpoint starts after its actual checks.
            var f=Map(Get(Model.State,"flags"));foreach(string flag in new[]{"opening_prologue_finished","opening_vera","opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported","opening_radio","opening_sky","window_closed","neighbor_closed"})f[flag]=true;
            f["night_preparation_flow"]=false;f["mainline_enabled"]=false;f["cycle_phase"]="evening";f["cycle_rain_forecast"]=false;Model.State["day"]=1;Model.State["minute"]=1000;Model.State["tasks"]=new List<object>();BeginGame();
            string initial=PumpSave("pump-initial");if(!PumpCheck(Model.SaveGame(initial)&&Model.LoadGame(initial),"isolated original evening boundary saves and normalizes resident placement"))yield break;string economy=PumpEconomy(Model),waterState=PumpWaterState();bool access=Bool(Map(Get(Model.State,"flags")),"basement_unlocked");
            if(!PumpBlocked("story_water_begin",AfterTheKnock.C.Obj("source","water_canister")))yield break;yield return PumpOpen(PumpCheck);if(pumpCaptureFailed)yield break;yield return PumpFrame("pump_closed");
            yield return PumpGesture("lever",.3f,PumpCheck);if(!PumpCheck(Float(Model.StoryPumpSnapshot(),"lever")==0&&Int(Model.StoryPumpSnapshot(),"strokes")==0,"closed valve blocks real lever gesture")||!PumpBlocked("story_pump_finish")||!PumpBlocked("read_book"))yield break;
            yield return PumpGesture("valve",1,PumpCheck);yield return PumpGesture("lever",1,PumpCheck);if(!PumpCheck(Bool(Model.StoryPumpSnapshot(),"primed")&&Int(Model.StoryPumpSnapshot(),"strokes")==0,"lower stop alone never counts a complete stroke"))yield break;yield return PumpFrame("pump_lower_stop");
            yield return PumpGesture("lever",-1,PumpCheck);yield return PumpGesture("lever",.42f,PumpCheck);yield return PumpFrame("pump_partial");
            var leverPosition=storyPumpStage.Lever.localPosition;var leverWorld=storyPumpStage.Lever.position;float savedLever=Float(Model.StoryPumpSnapshot(),"lever");string partial=PumpSave("pump-partial");
            if(!PumpClick("Story pump postpone"))yield break;yield return null;if(!PumpCheck(Model.SaveGame(partial)&&PumpEconomy(Model)==economy&&!StoryPumpSystem.Resolved(Model.State),"postponed partial stroke saves with zero automatic gain"))yield break;yield return PumpFrame("pump_postponed");
            if(!PumpCheck(Model.LoadGame(partial),"partial manual pump save reloads"))yield break;yield return PumpOpen(PumpCheck);if(pumpCaptureFailed)yield break;
            if(!PumpCheck(Int(Model.StoryPumpSnapshot(),"strokes")==1&&Mathf.Abs(Float(Model.StoryPumpSnapshot(),"lever")-savedLever)<.001f&&Vector3.Distance(storyPumpStage.Lever.position,leverWorld)<.002f&&Vector3.Distance(storyPumpStage.Lever.localPosition,leverPosition)<.002f,"new RT stage restores saved partial stroke and actual lever transform"))yield break;yield return PumpFrame("pump_partial_reload");
            yield return PumpGesture("valve",-1,PumpCheck);float paused=Float(Model.StoryPumpSnapshot(),"lever");yield return PumpGesture("lever",.2f,PumpCheck);if(!PumpCheck(Float(Model.StoryPumpSnapshot(),"lever")==paused,"closing valve pauses intermediate lever without inventing a stroke"))yield break;yield return PumpGesture("valve",1,PumpCheck);
            for(int guard=0;Int(Model.StoryPumpSnapshot(),"strokes")<4&&guard<4;guard++)
            {yield return PumpGesture("lever",1-Float(Model.StoryPumpSnapshot(),"lever"),PumpCheck);yield return PumpGesture("lever",-1,PumpCheck);}
            if(!PumpCheck(Int(Model.StoryPumpSnapshot(),"strokes")==4&&!Bool(Model.StoryPumpSnapshot(),"ready")&&PumpEconomy(Model)==economy,"four physical strokes leave valve closure and explicit resource confirmation pending"))yield break;yield return PumpFrame("pump_four_strokes");
            yield return PumpGesture("valve",-1,PumpCheck);if(!PumpCheck(Bool(Model.StoryPumpSnapshot(),"ready")&&!StoryPumpSystem.Resolved(Model.State)&&PumpEconomy(Model)==economy&&PumpWaterState()==waterState&&Bool(Map(Get(Model.State,"flags")),"basement_unlocked")==access,"closed ready pump gives no automatic water and leaves canister/access unchanged"))yield break;yield return PumpFrame("pump_ready");
            if(!PumpClick("Story pump skip preview"))yield break;yield return null;yield return PumpFrame("pump_refusal_preview");if(!PumpCheck(!StoryPumpSystem.Resolved(Model.State)&&PumpEconomy(Model)==economy,"refusal preview commits no outcome")||!PumpClick("Story pump return"))yield break;yield return null;
            if(!PumpClick("Story pump finish"))yield break;yield return null;if(!PumpCheck(Bool(Model.StoryPumpSnapshot(),"done")&&D.F(Model.StoryPumpSnapshot(),"collected")==1&&PumpEconomy(Model,-1)==economy&&PumpWaterState()==waterState,"separate explicit confirmation adds exactly one water and preserves canister"))yield break;yield return PumpFrame("pump_done");
            CloseModal();yield return StoryWaterPrepare(PumpCheck);if(pumpCaptureFailed)yield break;string done=PumpSave("pump-prepared-canister-ready");if(!PumpCheck(Model.SaveGame(done)&&Bool(Model.StoryWaterSnapshot(),"done"),"manual supply then actual physical water canister preparation saves"))yield break;
            if(!PumpCheck(Model.LoadGame(initial),"separate refusal restores original boundary"))yield break;yield return PumpOpen(PumpCheck);if(!PumpClick("Story pump skip preview"))yield break;yield return null;if(!PumpClick("Story pump refuse"))yield break;yield return null;
            if(!PumpCheck(Bool(Model.StoryPumpSnapshot(),"skipped")&&PumpEconomy(Model)==economy&&PumpWaterState()==waterState,"explicit pump refusal has zero gain/loss and never decides the canister"))yield break;yield return PumpFrame("pump_refused");CloseModal();yield return StoryWaterPrepare(PumpCheck);if(pumpCaptureFailed)yield break;string refused=PumpSave("pump-refused-canister-ready");if(!PumpCheck(Model.SaveGame(refused),"refusal with separate physically prepared canister saves"))yield break;
            int outcomes=0;foreach(string source in new[]{done,refused})foreach(string watch in new[]{"player","vera"})foreach(string ration in new[]{"full","economy"})
            {
                CloseModal();ReturnToCorridor();if(!PumpCheck(Model.LoadGame(source),"reload common manual decision for original policies"))yield break;double collected=D.F(Model.StoryPumpSnapshot(),"collected");string branch=(Bool(Model.StoryPumpSnapshot(),"done")?"prepared":"refused")+"_"+watch+"_"+ration;
                var control=new GameModel(Model.Content,Path.Combine(pumpCaptureDirectory,"isolated-profile","legacy-"+branch));control.NewGame();if(!PumpCheck(control.LoadGame(source),"legacy policy control loads same canister boundary"))yield break;Map(Get(control.State,"flags"))["story_pump_flow"]=false;var stock=Map(Get(control.State,"resources"));stock["water"]=D.F(stock,"water")-collected;
                if(!PumpCheck(control.Perform("ration",AfterTheKnock.C.Obj("mode",ration,"room","kitchen")).Ok&&control.Perform("opening_prepare",AfterTheKnock.C.Obj("watch",watch)).Ok,"original legacy ration/watch actions remain legal"))yield break;yield return PumpPolicies(ration,watch);if(pumpCaptureFailed)yield break;
                if(!PumpCheck(PumpEconomy(Model,-collected)==PumpEconomy(control),"original policies preserve costs except declared manual water: "+branch))yield break;if(!PumpCheck(control.Perform("read_book").Ok,"legacy night starts from same original decision"))yield break;yield return PumpBook();if(pumpCaptureFailed)yield break;
                if(!PumpCheck(PumpEconomy(Model,-collected)==PumpEconomy(control)&&Bool(Model.StoryWaterSnapshot(),"done")&&D.F(Map(Get(Model.State,"flags")),"story_water_lost")==0,"night has only declared manual gain, no double canister penalty: "+branch))yield break;
                string outcome=StoryPumpSystem.Outcome(Model.State),night=PumpSave("pump-night-"+branch),after=PumpEconomy(Model);if(!PumpCheck(Model.SaveGame(night)&&Model.LoadGame(night)&&StoryPumpSystem.Outcome(Model.State)==outcome,"manual night outcome survives real reload"))yield break;for(int i=0;i<3;i++)Model.Perform("clock");if(!PumpCheck(PumpEconomy(Model)==after,"night load/refresh never adds manual water twice"))yield break;
                OpenStoryPumpOutcome();if(!PumpCheck(modalUI.GetComponentsInChildren<Text>().Any(t=>t.text.Contains(outcome)),"saved manual supply outcome is visible"))yield break;yield return PumpFrame("pump_outcome_"+branch);outcomes++;
            }
            CloseModal();ReturnToCorridor();if(!PumpCheck(Model.LoadGame(initial),"empty-stock checkpoint restores"))yield break;Map(Get(Model.State,"resources"))["water"]=0d;yield return StoryPumpPrepare(PumpCheck);if(pumpCaptureFailed)yield break;
            if(!PumpCheck(D.F(Map(Get(Model.State,"resources")),"water")==1&&D.F(Model.StoryPumpSnapshot(),"collected")==1,"actual manual pump recovers one water from zero stock"))yield break;yield return StoryWaterPrepare(PumpCheck);if(pumpCaptureFailed)yield break;
            if(!PumpCheck(Bool(Model.StoryWaterSnapshot(),"done")&&D.F(Map(Get(Model.State,"resources")),"water")==1,"zero-stock manual water proceeds to separate actual canister preparation"))yield break;OpenStoryPumpOutcome();yield return PumpFrame("pump_zero_stock");
            yield return PumpLegacyDayFour(initial);if(pumpCaptureFailed)yield break;
            File.WriteAllText(Path.Combine(pumpCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",pumpCaptureFrames,"width",Screen.width,"height",Screen.height,"actualArtec",true,"stationaryCasting",true,"actualPointerHits",pumpPointerHits,"valveBlocks",true,"fourStrokes",true,"partialReload",true,"postponed",true,"explicitFinish",true,"explicitRefusal",true,"noAutoGain",true,"canisterPreserved",true,"zeroStock",true,"dayFourLegacy",true,"outcomes",outcomes,"legacyEquivalent",true,"isolatedProfile",true,"muted",CaptureAudioPolicy.Muted)));
            Debug.Log("STORY_PUMP_PLAYER_OK: rigid Artec casting, actual manual controls, four strokes, reload, explicit supply decisions, zero stock and eight legacy policy/watch outcomes");Application.Quit();
        }
        IEnumerator PumpLegacyDayFour(string initial)
        {
            CloseModal();ReturnToCorridor();if(!PumpCheck(Model.LoadGame(initial),"day-four legacy fixture restores"))yield break;Model.State["day"]=4;Map(Get(Model.State,"flags"))["opening_complete"]=true;
            if(!PumpCheck(Model.Perform("basement_unlock").Ok&&Model.Perform("power_route",AfterTheKnock.C.Obj("room","pump")).Ok,"original day-four unlock and powered route remain legal"))yield break;
            var control=new GameModel(Model.Content,Path.Combine(pumpCaptureDirectory,"isolated-profile","day-four-control"));control.NewGame();string path=PumpSave("pump-day-four-base");if(!PumpCheck(Model.SaveGame(path)&&control.LoadGame(path),"legacy day-four baseline saves"))yield break;Map(Get(control.State,"flags"))["story_pump_flow"]=false;
            SelectObject("pump");yield return PumpGuides();yield return new WaitForSecondsRealtime(.25f);if(!PumpCheck(modalKind=="item"&&FocusId=="pump"&&storyPumpStage==null,"day-four entry uses original electric pump interaction"))yield break;
            var button=CaptureButton("Choice: Удерживать рукоять");if(!PumpCheck(button!=null,"legacy pump exposes original hold control"))yield break;var rect=button.GetComponent<RectTransform>();var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
            if(!PumpCheck(hits.Count>0&&hits[0].gameObject==button.gameObject,"actual legacy pump hold button receives pointer"))yield break;ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerDownHandler);
            float deadline=Time.realtimeSinceStartup+12;while(Str(Model.InteractionSnapshot(),"status")!="ready"&&Time.realtimeSinceStartup<deadline)yield return null;ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerUpHandler);
            if(!PumpCheck(Str(Model.InteractionSnapshot(),"status")=="ready"&&control.Perform("room_action",AfterTheKnock.C.Obj("source","pump")).Ok,"legacy powered pump readies without manual episode actions")||!PumpClick("Equipment finish"))yield break;yield return null;
            if(!PumpCheck(PumpEconomy(Model)==PumpEconomy(control)&&Bool(Map(Get(Model.State,"flags")),"pump_bonus_4")&&!StoryPumpSystem.Resolved(Model.State),"original day-four electric bonus/costs remain separate and equivalent"))yield break;yield return PumpFrame("pump_day_four_legacy");
        }
    }
}
