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
        string hatchCaptureDirectory;bool hatchCaptureFailed;int hatchCaptureFrames,hatchPointerHits;StoryHatchInput heldHatch;PointerEventData heldHatchPointer;
        bool HatchCheck(bool ok,string message)
        {
            if(ok)return true;if(hatchCaptureFailed)return false;hatchCaptureFailed=true;Directory.CreateDirectory(hatchCaptureDirectory);
            File.WriteAllText(Path.Combine(hatchCaptureDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"snapshot",Model.StoryHatchSnapshot(),"modal",modalKind)));
            storyHatchStage?.Render();CaptureBasementFrame(Path.Combine(hatchCaptureDirectory,"failure.png"));Debug.LogError("STORY_HATCH_FAILED: "+message);Application.Quit(1);return false;
        }
        bool HatchClick(string name){var b=CaptureButton(name);return HatchCheck(b!=null&&b.IsInteractable()&&CaptureClick(b.gameObject),"actual button pointer clicks "+name);}
        string HatchSave(string name)=>Path.Combine(hatchCaptureDirectory,"isolated-profile",name+".json");
        bool HatchBlocked(string action,Dictionary<string,object> payload=null){string before=Json.Stringify(Model.State);return HatchCheck(!Model.Perform(action,payload).Ok&&Json.Stringify(Model.State)==before,"unprepared action fails atomically: "+action);}
        string HatchAccess()=>Json.Stringify(AfterTheKnock.C.Obj("unlocked",Get(Map(Get(Model.State,"flags")),"basement_unlocked"),"route",Get(Map(Get(Model.State,"flags")),"route_known"),"open",Get(Map(Get(Model.State,"flags")),"service_hatch_open")));
        IEnumerator HatchFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.15f);Canvas.ForceUpdateCanvases();if(!HatchCheck(CaptureAudioPolicy.Muted,"capture output remains muted"))yield break;
            foreach(var b in modalUI==null?new Button[0]:modalUI.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Story hatch ",StringComparison.Ordinal)).ToArray())
            {var corners=new Vector3[4];b.GetComponent<RectTransform>().GetWorldCorners(corners);if(!HatchCheck(corners.All(c=>c.x>=-1&&c.x<=Screen.width+1&&c.y>=-1&&c.y<=Screen.height+1),"hatch fixed decision fits actual screen: "+b.name))yield break;}
            if(storyHatchStage!=null&&!HatchCheck(new[]{"upper","lower","handle"}.All(part=>storyHatchStage.OnScreen(part)),"all physical inspection parts fit render viewport"))yield break;
            storyHatchStage?.Render();string path=Path.Combine(hatchCaptureDirectory,name+".png");CaptureBasementFrame(path);var image=new Texture2D(2,2);bool valid=image.LoadImage(File.ReadAllBytes(path))&&image.width==Screen.width&&image.height==Screen.height;Destroy(image);
            if(HatchCheck(valid,"fresh actual Player frame: "+name)){hatchCaptureFrames++;Debug.Log("STORY_HATCH_FRAME_OK: "+name);}
        }
        IEnumerator HatchOpen(Func<bool,string,bool> need,Action continuation=null)
        {
            CloseModal();ReturnToCorridor();var physicalSource=World.Basement.transform.Find("Sealed technical hatch");if(!need(physicalSource!=null,"existing rectangular hatch is present in basement"))yield break;
            var feet=World.Basement.transform.TransformPoint(new Vector3(5.05f,BasementWorld.Floor+.04f,13.3f));var direction=physicalSource.GetComponent<Renderer>().bounds.center-(feet+Vector3.up*1.64f);
            World.PlacePlayer(feet,Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,-Mathf.Atan2(direction.y,new Vector2(direction.x,direction.z).magnitude)*Mathf.Rad2Deg);
            yield return new WaitForSecondsRealtime(.18f);Physics.SyncTransforms();var point=World.PickPoint(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f,0)));
            if(!need(point!=null&&point.Id=="basement_hatch","actual basement ray reaches rectangular technical hatch"))yield break;SelectObject(point.Id);yield return null;if(continuation!=null)hatchContinuation=continuation;
            var source=World.Basement.transform.Find("Sealed technical hatch");need(storyHatchStage!=null&&source!=null&&storyHatchStage.SourceMaterial==source.GetComponent<Renderer>().sharedMaterial&&Vector3.Distance(storyHatchStage.Plate.localScale,source.lossyScale)<.001f,"RT uses actual rectangular hatch dimensions and original material");
        }
        bool HatchPress(string part,Func<bool,string,bool> need,out StoryHatchInput input,out PointerEventData pointer)
        {
            input=modalUI?.GetComponentsInChildren<StoryHatchInput>().FirstOrDefault(i=>i.Part==part);pointer=null;if(!need(input!=null&&storyHatchStage!=null,"actual hatch control exists: "+part))return false;
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=storyHatchStage.ScreenPoint(part),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
            if(!need(input.IsRaycastLocationValid(pointer.position,null)&&hits.Count>0&&hits[0].gameObject==input.gameObject,"actual UI ray and collider reach hatch "+part))return false;
            hatchPointerHits++;pointer.pressPosition=pointer.position;pointer.pointerPressRaycast=hits[0];pointer.pointerPress=input.gameObject;pointer.pointerDrag=input.gameObject;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);return need(input.PointerActivated,"actual hatch pointer down activates "+part);
        }
        bool HatchInspect(string part,Func<bool,string,bool> need)
        {if(!HatchPress(part,need,out var input,out var pointer))return false;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);return need(Bool(Model.StoryHatchSnapshot(),part),"physical inspection records "+part+" evidence");}
        IEnumerator HatchPull(Func<bool,string,bool> need)
        {
            if(!HatchPress("handle",need,out var input,out var pointer))yield break;heldHatch=input;heldHatchPointer=pointer;
            if(storyHatchStage.HandleValue>=.95f){need(heldHatch.PointerActivated,"reloaded tension resumes only through actual handle pointer");yield break;}
            var origin=pointer.position;var plate=storyHatchStage.Plate.localToWorldMatrix;var handle=storyHatchStage.Handle.position;pointer.dragging=true;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
            for(int i=1;i<=12;i++){pointer.position=origin+storyHatchStage.PullMovement(1)*i/12f;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);yield return null;if(!need(storyHatchStage.Plate.localToWorldMatrix==plate,"technical hatch plate never opens or rotates"))yield break;}
            need(storyHatchStage.HandleValue>=.95f&&Vector3.Distance(storyHatchStage.Handle.position,handle)>.02f&&Vector3.Distance(storyHatchStage.Handle.position,handle)<.08f,"real handle moves only through its short tension travel");
        }
        void HatchRelease(){if(heldHatch!=null){ExecuteEvents.Execute(heldHatch.gameObject,heldHatchPointer,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(heldHatch.gameObject,heldHatchPointer,ExecuteEvents.endDragHandler);}heldHatch=null;heldHatchPointer=null;}
        IEnumerator StoryHatchPhysicalPrepare(Func<bool,string,bool> need,Action continuation=null)
        {
            if(!StoryHatchSystem.Enabled(Model.State))yield break;if(StoryHatchSystem.Ready(Model.State)){if(storyHatchStage!=null){var next=CaptureButton("Story hatch continue");if(need(next!=null&&next.IsInteractable()&&CaptureClick(next.gameObject),"fresh recorded hatch returns to original decision"))yield return null;}yield break;}
            if(storyHatchStage==null){OpenStoryHatch(continuation);yield return null;}if(!need(storyHatchStage!=null,"real rectangular hatch scene is open"))yield break;
            // A continuation may have opened the scene in this same pointer event.
            yield return null;Canvas.ForceUpdateCanvases();storyHatchStage.Render();Physics.SyncTransforms();
            if(!Bool(Model.StoryHatchSnapshot(),"upper")&&!HatchInspect("upper",need))yield break;if(!Bool(Model.StoryHatchSnapshot(),"lower")&&!HatchInspect("lower",need))yield break;
            if(Float(Model.StoryHatchSnapshot(),"progress")<3)
            {
                yield return HatchPull(need);float deadline=Time.realtimeSinceStartup+6;var plate=storyHatchStage.Plate.localToWorldMatrix;
                while(Float(Model.StoryHatchSnapshot(),"progress")<3&&Time.realtimeSinceStartup<deadline){if(!need(storyHatchStage.Plate.localToWorldMatrix==plate,"plate remains sealed during three-second physical hold"))yield break;yield return null;}HatchRelease();yield return null;
            }
            var record=CaptureButton("Story hatch record");if(!need(StoryHatchSystem.Prepared(Model.State)&&Float(Model.StoryHatchSnapshot(),"handle")<=.05f&&!StoryHatchSystem.Ready(Model.State)&&record!=null&&record.IsInteractable()&&CaptureClick(record.gameObject),"released handle and both inspections require separate actual recording"))yield break;yield return null;
            var finish=CaptureButton("Story hatch continue");if(!need(StoryHatchSystem.Ready(Model.State)&&finish!=null&&finish.IsInteractable()&&CaptureClick(finish.gameObject),"fresh observation returns without choosing original action"))yield break;yield return null;
        }
        void HatchFixture(bool bandit=false)
        {
            CloseModal();ReturnToCorridor();Model.NewGame();Model.Content["events"]=new List<object>();Model.Content["horror"]=AfterTheKnock.C.Obj("enabled",false);Model.Perform("opening_start",AfterTheKnock.C.Obj("manual_cycle",true,"hatch_episodes",true,"bolt_episodes",bandit));
            if(bandit)Model.Perform("mainline_start");var f=Map(Get(Model.State,"flags"));foreach(string key in new[]{"opening_prologue_finished","opening_vera","opening_vera_known","opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported","opening_radio","opening_sky","window_closed","neighbor_closed","opening_visitor_resolved"})f[key]=true;
            f["opening_complete"]=bandit;f["cycle_phase"]=bandit?"night":"evening";f["cycle_rain_forecast"]=false;f["energy"]=10d;f["energy_day"]=bandit?8:1;f["night_preparation_flow"]=false;f["mainline_host_waiting"]=false;
            Model.State["day"]=bandit?8:1;Model.State["minute"]=bandit?1200:1100;Model.State["visitor"]="";Model.State["pending_event"]=AfterTheKnock.C.Obj();Model.State["tasks"]=new List<object>();Model.State["generator"]=100d;foreach(string resource in Map(Get(Model.State,"resources")).Keys.ToArray())Map(Get(Model.State,"resources"))[resource]=100d;
            if(bandit){Map(Get(Model.State,"mainline_state"))["stage"]="bandit_stand";foreach(string id in new[]{"vera","lev","nina","mark","pavel"})Npc(id)["status"]="resident";foreach(var flag in List(Get(MainlineSystem.Stage(Model.State,Model.Content),"requires")))f[Convert.ToString(flag)]=true;}
            EventSystem.Weather(Model.State,Model.Content);RoomPlacementSystem.Normalize(Model.State,Model.Content);BeginGame();
        }
        IEnumerator HatchGuides()
        {for(int i=0;modalKind=="guide"&&i<4;i++){yield return new WaitForSecondsRealtime(.2f);var button=CaptureButton("Guide close")??CaptureButton("Guide continue");if(!HatchCheck(button!=null&&CaptureClick(button.gameObject),"actual mechanic introduction acknowledges"))yield break;yield return null;}}
        bool HatchRoomPointer(string label,string inputName="Room artwork")
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();var target=roomStage?.ObjectTarget(label);var input=GetComponentsInChildren<MonoBehaviour>().FirstOrDefault(i=>(i is RoomObjectInput||i is PrayerBookInput)&&i.name==inputName);if(!HatchCheck(target!=null&&input!=null,"actual room input/target exists: "+label))return false;
            var rect=input.GetComponent<RectTransform>();var image=input.GetComponent<RawImage>();
            // RoomStage.PointerRay maps displayed UV through the current crop. Held book pages use uncropped UV.
            var crop=input is RoomObjectInput&&image!=null?image.uvRect:new Rect(0,0,1,1);
            if(!HatchCheck(crop.width>0&&crop.height>0,"room pointer projection has a valid displayed crop"))return false;
            var canvas=input.GetComponentInParent<Canvas>();var uiCamera=canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            var bounds=target.Bounds;Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;var candidates=new List<Vector2>();
            var center=roomStage.Eye.WorldToViewportPoint(bounds.center);if(center.z>0)candidates.Add(center);
            for(int i=0;i<8;i++)
            {
                var uv=roomStage.Eye.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                if(uv.z<=0)continue;min=Vector2.Min(min,uv);max=Vector2.Max(max,uv);
            }
            min=Vector2.Max(new Vector2(crop.xMin,crop.yMin),min);max=Vector2.Min(new Vector2(crop.xMax,crop.yMax),max);
            if(min.x<=max.x&&min.y<=max.y)for(int y=0;y<31;y++)for(int x=0;x<31;x++)candidates.Add(new Vector2(Mathf.Lerp(min.x,max.x,(x+.5f)/31),Mathf.Lerp(min.y,max.y,(y+.5f)/31)));
            int tested=0,exposed=0;var objectHits=new HashSet<string>();var uiHits=new HashSet<string>();var blockers=new HashSet<string>();
            foreach(var cameraUV in candidates)
            {
                var displayed=new Vector2((cameraUV.x-crop.x)/crop.width,(cameraUV.y-crop.y)/crop.height);if(displayed.x<0||displayed.x>1||displayed.y<0||displayed.y>1)continue;
                var world=rect.TransformPoint(new Vector3(rect.rect.xMin+displayed.x*rect.rect.width,rect.rect.yMin+displayed.y*rect.rect.height,0));var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(uiCamera,world),button=PointerEventData.InputButton.Left};
                var actual=input is RoomObjectInput room?room.Pick(pointer.position,uiCamera):((PrayerBookInput)input).Pick(pointer.position,uiCamera);tested++;objectHits.Add(actual==null?"none":actual.Label+" / "+actual.name);
                var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);uiHits.Add(hits.Count==0?"none":hits[0].gameObject.name);
                if(actual!=target){if(input is RoomObjectInput&&roomStage.PointerRay(pointer.position,uiCamera,out var ray)&&roomStage.RaycastVisible(ray,out var hit))blockers.Add(hit.collider.name);continue;}exposed++;
                if(hits.Count==0||hits[0].gameObject!=input.gameObject)continue;pointer.pointerPressRaycast=hits[0];pointer.pressPosition=pointer.position;
                Debug.Log("STORY_HATCH_ROOM_POINTER_OK: target="+label+" actual="+actual.name+" pointer="+pointer.position+" cameraUV="+cameraUV+" crop="+crop+" sample="+tested);
                return HatchCheck(ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerClickHandler),"actual room collider pointer dispatches "+label);
            }
            Debug.Log("STORY_HATCH_ROOM_POINTER_MISS: target="+label+" bounds="+bounds+" center="+center+" crop="+crop+" rect="+rect.rect+" tested="+tested+" exposed="+exposed+" objectHits="+string.Join(",",objectHits.Take(8))+" uiHits="+string.Join(",",uiHits.Take(8))+" blockers="+string.Join(",",blockers.Take(8)));
            return HatchCheck(false,"actual room collider pointer cannot reach "+label+"; tested="+tested+" exposed="+exposed+" crop="+crop+" blockers="+string.Join(",",blockers.Take(5)));
        }
        IEnumerator HatchNightPolicies(string ration,string watch)
        {
            ReturnToCorridor();OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.2f);if(!HatchRoomPointer("Пайки"))yield break;yield return null;yield return HatchGuides();var button=GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name.StartsWith("Choice: "+RationName(ration),StringComparison.Ordinal));if(!HatchCheck(button!=null&&CaptureClick(button.gameObject),"actual original ration remains selectable: "+ration))yield break;yield return null;
            ReturnToCorridor();OpenRoom("bedroom");yield return new WaitForSecondsRealtime(.2f);if(!HatchRoomPointer("Дежурство"))yield break;yield return null;yield return HatchGuides();if(!HatchClick("Opening watch: "+watch))yield break;yield return null;
        }
        IEnumerator HatchReadBook()
        {
            ReturnToCorridor();OpenRoom("bedroom");yield return new WaitForSecondsRealtime(.2f);if(!HatchRoomPointer("Молитвенник"))yield break;yield return new WaitForSecondsRealtime(.9f);if(!HatchRoomPointer("Правая страница","Prayer book physical page input"))yield break;
            float deadline=Time.realtimeSinceStartup+8;while(Model.Phase()!="Ночь"&&Time.realtimeSinceStartup<deadline)yield return null;HatchCheck(Model.Phase()=="Ночь","actual prayer-book page starts original night after separate hatch record");
        }
        IEnumerator CaptureStoryHatch(string directory)
        {
            hatchCaptureDirectory=directory;hatchCaptureFailed=false;hatchCaptureFrames=hatchPointerHits=0;Directory.CreateDirectory(directory);var stack=new Stack<IEnumerator>();stack.Push(StoryHatchSteps());
            while(stack.Count>0&&!hatchCaptureFailed){bool more=false;object value=null;Exception error=null;try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){HatchCheck(false,error.ToString());yield break;}if(!more){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        }
        IEnumerator StoryHatchSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyHatchWidth"),hi=Array.IndexOf(args,"-storyHatchHeight");if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=w;if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=h;
            if(!HatchCheck(Array.IndexOf(args,"-captureDir")>=0&&CaptureAudioPolicy.Muted,"isolated muted capture required"))yield break;Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            HatchFixture();string initial=HatchSave("hatch-initial");if(!HatchCheck(Model.SaveGame(initial)&&Model.LoadGame(initial),"save/load canonical initial boundary before economy checks"))yield break;string economy=StoryBoltEconomy(Model),access=HatchAccess();
            yield return HatchOpen(HatchCheck);if(hatchCaptureFailed)yield break;yield return HatchFrame("hatch_closed");if(!HatchBlocked("story_hatch_record")||!HatchBlocked("read_book"))yield break;
            if(!HatchInspect("upper",HatchCheck))yield break;yield return HatchFrame("hatch_upper");if(!HatchInspect("lower",HatchCheck))yield break;yield return HatchFrame("hatch_lower");
            yield return HatchPull(HatchCheck);yield return new WaitForSecondsRealtime(1);if(!HatchCheck(Float(Model.StoryHatchSnapshot(),"progress")>0&&Float(Model.StoryHatchSnapshot(),"progress")<3&&!StoryHatchSystem.Ready(Model.State),"partial actual tension is not a certified observation"))yield break;yield return HatchFrame("hatch_tension_partial");
            string partial=HatchSave("hatch-partial");if(!HatchCheck(Model.SaveGame(partial),"partial physically held tension saves"))yield break;HatchRelease();
            if(!HatchCheck(Float(Model.StoryHatchSnapshot(),"progress")==0,"early physical release resets incomplete continuous hold")||!HatchClick("Story hatch postpone"))yield break;yield return null;
            if(!HatchCheck(Model.LoadGame(partial)&&StoryBoltEconomy(Model)==economy,"saved held tension and inspections roundtrip without economy changes"))yield break;yield return HatchOpen(HatchCheck);yield return HatchFrame("hatch_partial_reload");
            if(!HatchCheck(Bool(Model.StoryHatchSnapshot(),"upper")&&Bool(Model.StoryHatchSnapshot(),"lower")&&Float(Model.StoryHatchSnapshot(),"handle")>=.95f&&Float(Model.StoryHatchSnapshot(),"progress")>0,"fresh RT restores inspected parts and actual saved tension without certifying it"))yield break;
            yield return HatchPull(HatchCheck);float deadline=Time.realtimeSinceStartup+6;while(Float(Model.StoryHatchSnapshot(),"progress")<3&&Time.realtimeSinceStartup<deadline)yield return null;if(!HatchCheck(Float(Model.StoryHatchSnapshot(),"progress")>=3&&!StoryHatchSystem.Ready(Model.State)&&!CaptureButton("Story hatch record").IsInteractable(),"full tension while held cannot certify without releasing"))yield break;yield return HatchFrame("hatch_tension_ready");HatchRelease();yield return null;yield return HatchFrame("hatch_released");
            if(!HatchCheck(StoryHatchSystem.Prepared(Model.State)&&!StoryHatchSystem.Ready(Model.State)&&StoryBoltEconomy(Model)==economy&&HatchAccess()==access,"completed physical inspection opens no route, spends nothing and awaits explicit record")||!HatchClick("Story hatch record"))yield break;yield return null;
            if(!HatchCheck(StoryHatchSystem.Ready(Model.State)&&StoryBoltEconomy(Model)==economy&&HatchAccess()==access&&Str(Model.StoryHatchSnapshot(),"text").Length>0,"separate record saves only evidence"))yield break;yield return HatchFrame("hatch_recorded");string recorded=HatchSave("hatch-recorded");if(!HatchCheck(Model.SaveGame(recorded),"fresh recorded common boundary saves"))yield break;
            if(!HatchClick("Story hatch original route"))yield break;yield return null;if(!HatchCheck(HatchAccess()==access&&modalKind!="story_hatch","separate old route plan remains reachable without granting route access"))yield break;yield return HatchFrame("hatch_original_route");
            CloseModal();if(!HatchCheck(Model.LoadGame(recorded),"fresh observation restores for midnight check"))yield break;Map(Get(Model.State,"flags"))["cycle_phase"]="night";Model.State["minute"]=1438;string oldText=Str(Model.StoryHatchSnapshot(),"text");Model.State["day"]=2;Model.State["minute"]=2;
            if(!HatchCheck(StoryHatchSystem.Ready(Model.State),"midnight remains the same night shift"))yield break;OpenStoryHatch();yield return HatchFrame("hatch_midnight");
            CloseModal();Map(Get(Model.State,"weather"))["id"]="hatch_changed_weather";if(!HatchCheck(!StoryHatchSystem.Ready(Model.State)&&Str(Model.StoryHatchSnapshot(),"text")==oldText,"changed weather expires freshness while retaining old evidence text"))yield break;OpenStoryHatch();yield return HatchFrame("hatch_stale_weather");
            CloseModal();OpenRoom("bedroom");OpenManualSleep();yield return null;if(!HatchBlocked("sleep_until",AfterTheKnock.C.Obj("target","morning")))yield break;yield return HatchFrame("hatch_sleep_guard");if(!HatchClick("Story hatch night prepare"))yield break;yield return null;
            yield return StoryHatchPhysicalPrepare(HatchCheck,OpenManualSleep);if(hatchCaptureFailed)yield break;OpenStoryHatch();yield return HatchFrame("hatch_reobserved");CloseModal();Map(Get(Model.State,"flags"))["cycle_phase"]="evening";Model.State["minute"]=1100;if(!HatchCheck(!StoryHatchSystem.Ready(Model.State),"following evening requires a new shift observation"))yield break;OpenStoryHatch();yield return HatchFrame("hatch_stale_shift");CloseModal();
            int nightAlternatives=0;foreach(string watch in new[]{"vera","player"})
            {
                if(!HatchCheck(Model.LoadGame(recorded),"same recorded evening restores for original night choice"))yield break;yield return HatchNightPolicies(watch=="vera"?"full":"economy",watch);if(hatchCaptureFailed)yield break;string night=HatchSave("hatch-night-ready-"+watch);if(!HatchCheck(Model.SaveGame(night),"original night policy boundary saves"))yield break;
                var control=new GameModel(Model.Content,Path.Combine(hatchCaptureDirectory,"isolated-profile","night-control-"+watch));control.NewGame();if(!HatchCheck(control.LoadGame(night),"legacy night control restores identical policy"))yield break;Map(Get(control.State,"flags"))["story_hatch_flow"]=false;
                if(!HatchCheck(control.Perform("read_book").Ok,"original legacy read_book remains legal"))yield break;yield return HatchReadBook();if(hatchCaptureFailed)yield break;if(!HatchCheck(StoryBoltEconomy(Model)==StoryBoltEconomy(control)&&StoryHatchSystem.Ready(Model.State),"actual night start keeps full original economy and same-shift observation"))yield break;yield return HatchFrame("hatch_night_started_"+watch);
                OpenRoom("bedroom");OpenManualSleep();yield return null;if(!HatchCheck(StoryHatchSystem.Problem(Model.State,"sleep_until")=="","fresh same-shift hatch permits original sleep choice"))yield break;
                string label=watch=="player"?"Choice: Спать без дежурного до утра":"Choice: Спать до утра";if(!HatchCheck(control.Perform("sleep_until",AfterTheKnock.C.Obj("target","morning")).Ok,"original guarded/unguarded legacy sleep remains legal")||!HatchClick(label))yield break;yield return null;
                if(!HatchCheck(StoryBoltEconomy(Model)==StoryBoltEconomy(control),"actual sleep retains original watched/unwatched costs and outcome"))yield break;yield return HatchFrame("hatch_night_sleep_"+watch);nightAlternatives++;
            }
            int banditAlternatives=0;foreach(string action in new[]{"hold_against_bandits","defend_bandit_entry"})
            {
                HatchFixture(true);string fixture=HatchSave("hatch-bandit-base-"+action);if(!HatchCheck(Model.SaveGame(fixture)&&Model.LoadGame(fixture),"bandit boundary canonicalizes before physical actions"))yield break;var payload=AfterTheKnock.C.Obj("stage","bandit_stand","action",action,"room","door");if(!HatchBlocked("mainline_action",payload))yield break;
                ReturnToCorridor();World.FocusPointForCapture("door");SelectObject("door");yield return new WaitForSecondsRealtime(.35f);yield return HatchGuides();if(!HatchClick("Mainline action: bandit_stand:"+action))yield break;yield return null;
                if(!HatchCheck(modalKind=="story_hatch_guide"&&Str(Model.MainlineSnapshot(),"id")=="bandit_stand","original bandit button guides to hatch without selecting outcome"))yield break;yield return HatchFrame(action=="hold_against_bandits"?"hatch_bandit_hold_guard":"hatch_bandit_defend_guard");if(!HatchClick("Story hatch mainline inspect"))yield break;yield return null;
                yield return StoryHatchPhysicalPrepare(HatchCheck);if(hatchCaptureFailed)yield break;if(!HatchClick("Mainline action: bandit_stand:"+action))yield break;yield return null;yield return StoryBoltPhysicalPrepare("closed",false,HatchCheck);if(hatchCaptureFailed)yield break;
                if(!HatchCheck(MainlineWorkSystem.Ready(Model.State,"bandit_stand",action),"previous real bolt and original door work are still required"))yield break;yield return HatchFrame(action=="hold_against_bandits"?"hatch_bandit_hold_ready":"hatch_bandit_defend_ready");double energy=Model.Energy;string ready=HatchSave("hatch-bandit-ready-"+action);if(!HatchCheck(Model.SaveGame(ready),"physically prepared original bandit decision saves"))yield break;
                var control=new GameModel(Model.Content,Path.Combine(hatchCaptureDirectory,"isolated-profile","bandit-control-"+action));control.NewGame();if(!HatchCheck(control.LoadGame(ready),"original bandit control reloads"))yield break;Map(Get(control.State,"flags"))["story_hatch_flow"]=false;if(!HatchCheck(control.Perform("mainline_action",payload).Ok,"legacy original bandit answer remains legal")||!HatchClick("Physical mainline finish"))yield break;yield return null;
                if(!HatchCheck(StoryBoltEconomy(Model)==StoryBoltEconomy(control)&&Math.Abs(Model.Energy-energy+1)<.001&&Str(Model.MainlineSnapshot(),"id")=="mark_departure","actual original bandit alternative retains full economy and exactly one energy"))yield break;yield return HatchFrame(action=="hold_against_bandits"?"hatch_bandit_hold_result":"hatch_bandit_defend_result");banditAlternatives++;
            }
            CloseModal();if(!HatchCheck(Model.LoadGame(initial),"legacy hatch boundary restores"))yield break;Map(Get(Model.State,"flags"))["cycle_phase"]="morning";Model.State["minute"]=480;access=HatchAccess();SelectObject("basement_hatch");yield return null;if(!HatchCheck(storyHatchStage==null&&modalKind!="story_hatch"&&HatchAccess()==access,"opted-in hatch retains original route plan during daytime"))yield break;CloseModal();Map(Get(Model.State,"flags"))["cycle_phase"]="evening";Model.State["minute"]=1100;Map(Get(Model.State,"flags"))["story_hatch_flow"]=false;access=HatchAccess();SelectObject("basement_hatch");yield return null;if(!HatchCheck(storyHatchStage==null&&modalKind!="story_hatch"&&HatchAccess()==access,"legacy rectangular hatch still opens only its original plan"))yield break;yield return HatchFrame("hatch_legacy");
            File.WriteAllText(Path.Combine(hatchCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",hatchCaptureFrames,"width",Screen.width,"height",Screen.height,"actualRectangularHatch",true,"originalMaterial",true,"actualPointerHits",hatchPointerHits,"plateNeverOpens",true,"partialReload",true,"explicitRecord",true,"oldObservation",true,"weatherStaleness",true,"shiftStaleness",true,"midnightFresh",true,"noRouteGrant",true,"originalRouteSeparate",true,"nightAlternatives",nightAlternatives,"banditAlternatives",banditAlternatives,"originalBanditEnergy",1,"legacyEquivalent",true,"isolatedProfile",true,"muted",CaptureAudioPolicy.Muted)));
            Debug.Log("STORY_HATCH_PLAYER_OK: actual sealed rectangle, real inspections and tension, explicit evidence, reload/staleness, original nights and both bandit decisions");Application.Quit();
        }
    }
}
