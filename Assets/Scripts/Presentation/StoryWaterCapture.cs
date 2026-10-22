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
        string waterCaptureDirectory;bool waterCaptureFailed;int waterCaptureFrames,waterActualHits;
        FuelTransferInput heldWater;PointerEventData heldWaterPointer;
        bool WaterCheck(bool ok,string message)
        {
            if(ok)return true;if(waterCaptureFailed)return false;waterCaptureFailed=true;
            Directory.CreateDirectory(waterCaptureDirectory);File.WriteAllText(Path.Combine(waterCaptureDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"snapshot",Model.StoryWaterSnapshot(),"modal",modalKind)));
            CaptureBasementFrame(Path.Combine(waterCaptureDirectory,"failure.png"));Debug.LogError("STORY_WATER_FAILED: "+message);Application.Quit(1);return false;
        }
        bool WaterClick(string name){var b=CaptureButton(name);return WaterCheck(b!=null&&b.IsInteractable()&&CaptureClick(b.gameObject),"real pointer clicks "+name);}
        string WaterSave(string name)=>Path.Combine(waterCaptureDirectory,"isolated-profile",name+".json");
        IEnumerator WaterSettle(){float deadline=Time.realtimeSinceStartup+4;while(activeWaterTransfer!=null&&!activeWaterTransfer.IsSettled&&Time.realtimeSinceStartup<deadline)yield return null;yield return new WaitForSecondsRealtime(.12f);}
        FuelTransferInput WaterInput(string part)=>modalUI?.GetComponentsInChildren<FuelTransferInput>().FirstOrDefault(i=>i.Part==part);
        PointerEventData WaterPointer(FuelTransferInput input)
        {
            if(input==null)return null;Physics.SyncTransforms();foreach(var i in modalUI.GetComponentsInChildren<FuelTransferInput>())i.UpdateProjection();Canvas.ForceUpdateCanvases();
            bool destination=input.Part.EndsWith("_destination");var bounds=input.HitShape.bounds;
            for(int y=0;y<(destination?1:17);y++)for(int x=0;x<(destination?1:17);x++)
            {
                var world=destination?activeWaterTransfer.transform.TransformPoint(activeWaterTransfer.DropPosition(input.Part.Substring(0,input.Part.Length-12))):bounds.center+input.Eye.transform.right*bounds.extents.magnitude*(x-8)*.08f+input.Eye.transform.up*bounds.extents.magnitude*(y-8)*.08f;
                var p=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.Eye.WorldToScreenPoint(world),button=PointerEventData.InputButton.Left};
                if(!input.IsRaycastLocationValid(p.position,null))continue;var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(p,hits);
                if(hits.Count>0&&hits[0].gameObject==input.gameObject){waterActualHits++;return p;}
            }
            Debug.Log("WATER_POINTER_MISS: "+input.Part+" "+bounds+" "+Screen.width+"x"+Screen.height);return null;
        }
        bool WaterPointerClick(string part)
        {
            var input=WaterInput(part);var p=WaterPointer(input);if(p==null)return false;ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerUpHandler);return true;
        }
        bool WaterVisible(string part)
        {
            var input=WaterInput(part);if(!WaterCheck(input!=null&&WaterPointer(input)!=null,"actual water control is reachable: "+part))return false;
            var bounds=input.HitShape.bounds;Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
            for(int i=0;i<8;i++){var p=World.Eye.WorldToScreenPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(!WaterCheck(p.z>0,"water part is in front of camera: "+part))return false;min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            var panel=modalUI.transform.Find("Water preparation instructions") as RectTransform;if(!WaterCheck(panel!=null,"water instructions exist"))return false;var corners=new Vector3[4];panel.GetWorldCorners(corners);
            Vector2 a=RectTransformUtility.WorldToScreenPoint(null,corners[0]),b=RectTransformUtility.WorldToScreenPoint(null,corners[2]);
            return WaterCheck(min.x>=0&&min.y>=0&&max.x<=Screen.width&&max.y<=Screen.height&&!Rect.MinMaxRect(min.x,min.y,max.x,max.y).Overlaps(Rect.MinMaxRect(a.x,a.y,b.x,b.y)),"water part fits viewport outside instructions: "+part+" "+Rect.MinMaxRect(min.x,min.y,max.x,max.y));
        }
        bool WaterPointerMove(string part,float amount,bool keep=false)
        {
            var input=WaterInput(part);var p=WaterPointer(input);if(p==null)return false;
            ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.beginDragHandler);
            Vector2 origin=p.position,center=input.Eye.WorldToScreenPoint(input.Target.position),radial=origin-center;float angle=Mathf.Atan2(radial.y,radial.x),radius=Mathf.Max(28,radial.magnitude);
            if(part=="cap"){p.position=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.dragHandler);}
            for(int i=1;i<=72;i++){float a=angle+amount*Mathf.PI*2*i/72;p.position=part=="cap"?center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius:origin+Vector2.right*amount*Mathf.Max(80,Screen.height*.20f)*i/72;ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.dragHandler);}
            if(keep){heldWater=input;heldWaterPointer=p;}else{ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerUpHandler);}return true;
        }
        void WaterRelease(){if(heldWater!=null){ExecuteEvents.Execute(heldWater.gameObject,heldWaterPointer,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(heldWater.gameObject,heldWaterPointer,ExecuteEvents.pointerUpHandler);}heldWater=null;heldWaterPointer=null;}
        IEnumerator WaterFrame(string name)
        {
            yield return WaterSettle();Canvas.ForceUpdateCanvases();
            foreach(var b in modalUI==null?new Button[0]:modalUI.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Story water ",StringComparison.Ordinal)).ToArray())
            {
                var corners=new Vector3[4];b.GetComponent<RectTransform>().GetWorldCorners(corners);if(!WaterCheck(corners.All(c=>c.x>=-1&&c.x<=Screen.width+1&&c.y>=-1&&c.y<=Screen.height+1),"water choice fits viewport: "+b.name))yield break;
            }
            string path=Path.Combine(waterCaptureDirectory,name+".png");CaptureBasementFrame(path);var t=new Texture2D(2,2);bool valid=t.LoadImage(File.ReadAllBytes(path))&&t.width==Screen.width&&t.height==Screen.height;Destroy(t);
            if(WaterCheck(valid,"fresh actual frame "+name)){waterCaptureFrames++;Debug.Log("STORY_WATER_FRAME_OK: "+name);}
        }
        IEnumerator WaterOpen(Func<bool,string,bool> check)
        {
            CloseModal();ReturnToCorridor();World.SyncCistern(Model.CisternInspectionSnapshot());World.FocusPointForCapture("cistern");
            var focusedPosition=World.Eye.transform.position;var focusedRotation=World.Eye.transform.rotation;var focusedPoint=World.PickPoint(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f,0)));
            yield return new WaitForSecondsRealtime(.18f);Physics.SyncTransforms();
            var point=World.PickPoint(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f,0)));
            if(point==null||point.Id!="cistern")
            {
                Physics.Raycast(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f,0)),out var obstruction,2.7f,~((1<<RoomStage.StageLayer)|(1<<28)),QueryTriggerInteraction.Ignore);
                Debug.Log("WATER_ACCESS_DIAGNOSTIC: initial="+(focusedPoint==null?"none":focusedPoint.Id)+" now="+(point==null?"none":point.Id)+" obstruction="+(obstruction.collider==null?"none":obstruction.collider.name)+" moved="+Vector3.Distance(focusedPosition,World.Eye.transform.position)+" rotated="+Quaternion.Angle(focusedRotation,World.Eye.transform.rotation)+" camera="+World.Eye.transform.position);
            }
            if(!check(point!=null&&point.Id=="cistern","actual first-person ray reaches checked cistern"))yield break;
            SelectObject(point.Id);yield return WaterSettle();check(activeWaterTransfer!=null&&modalKind=="story_water","checked cistern opens dedicated water mechanism");
        }
        // Also exercised by FirstHourCapture: no model moves or state shortcuts in this physical routine.
        IEnumerator StoryWaterPrepare(Func<bool,string,bool> check)
        {
            if(!StoryWaterSystem.Enabled(Model.State)||StoryWaterSystem.Resolved(Model.State))yield break;
            yield return WaterOpen(check);if(activeWaterTransfer==null)yield break;
            if(!check(WaterPointerMove("cap",1),"water cap turns through real circular pointer"))yield break;yield return WaterSettle();
            if(!check(WaterPointerClick("cap_destination"),"actual pointer puts water cap on table"))yield break;yield return WaterSettle();
            if(!check(WaterPointerClick("filter"),"actual pointer picks up clean cloth"))yield break;yield return WaterSettle();
            if(!check(WaterPointerClick("filter_destination"),"actual pointer seats cloth in funnel"))yield break;yield return WaterSettle();
            if(!check(WaterPointerMove("tilt",.55f,true),"actual pointer tilts water canister"))yield break;
            float deadline=Time.realtimeSinceStartup+8;while(Float(Model.StoryWaterSnapshot(),"progress")<1&&Time.realtimeSinceStartup<deadline)yield return null;WaterRelease();yield return WaterSettle();
            if(!check(Float(Model.StoryWaterSnapshot(),"progress")>=1&&WaterPointerMove("tilt",-1),"actual water flow reaches mark and pointer returns canister"))yield break;yield return WaterSettle();
            if(!check(WaterPointerClick("cap"),"actual pointer picks up parked water cap"))yield break;yield return WaterSettle();
            if(!check(WaterPointerClick("cap_destination"),"actual pointer seats water cap on nozzle"))yield break;yield return WaterSettle();
            if(!check(WaterPointerMove("cap",-1),"actual pointer tightens water cap"))yield break;yield return WaterSettle();
            var finish=CaptureButton("Story water finish");if(!check(Bool(Model.StoryWaterSnapshot(),"ready")&&!StoryWaterSystem.Resolved(Model.State)&&finish!=null&&finish.IsInteractable()&&CaptureClick(finish.gameObject),"physical water readiness requires separate pointer confirmation"))yield break;
            yield return null;check(Bool(Model.StoryWaterSnapshot(),"done"),"explicit confirmation records prepared water");CloseModal();
        }
        bool WaterRoomPoint(string label)
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();var target=roomStage?.ObjectTarget(label);var input=GetComponentsInChildren<RoomObjectInput>().FirstOrDefault(i=>i.name=="Room artwork");
            if(!WaterCheck(target!=null&&input!=null,"real room target exists: "+label))return false;var rect=input.GetComponent<RectTransform>();
            var bounds=target.Bounds;Vector2 min=Vector2.one,max=Vector2.zero;
            for(int i=0;i<8;i++){var p=roomStage.Eye.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(p.z<=0)continue;min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            min=Vector2.Max(Vector2.zero,min);max=Vector2.Min(Vector2.one,max);
            for(int y=0;y<=26;y++)for(int x=0;x<=26;x++)
            {
                var uv=new Vector2(Mathf.Lerp(min.x,max.x,x/26f),Mathf.Lerp(min.y,max.y,y/26f));var w=rect.TransformPoint(new Vector3(rect.rect.xMin+uv.x*rect.rect.width,rect.rect.yMin+uv.y*rect.rect.height,0));var p=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,w),button=PointerEventData.InputButton.Left};
                if(input.Pick(p.position)!=target)continue;var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(p,hits);if(hits.Count==0||hits[0].gameObject!=input.gameObject)continue;return WaterCheck(ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerClickHandler),"actual room raycast dispatches "+label);
            }
            return WaterCheck(false,"real room pointer cannot reach "+label);
        }
        string WaterEconomy(GameModel m,double waterAdjustment=0)
        {
            var resources=Map(Json.Parse(Json.Stringify(Get(m.State,"resources"))));resources["water"]=Math.Round(D.F(resources,"water")+waterAdjustment,6);
            return Json.Stringify(AfterTheKnock.C.Obj("resources",resources,"day",Int(m.State,"day"),"minute",Int(m.State,"minute"),"energy",m.Energy,"player",Get(m.State,"player"),"npcs",Get(m.State,"npcs"),"generator",Get(m.State,"generator"),"sanity",Get(m.State,"sanity"),"tasks",Get(m.State,"tasks")));
        }
        bool WaterBlocked(string action,Dictionary<string,object> p=null){string before=Json.Stringify(Model.State);var r=Model.Perform(action,p);return WaterCheck(!r.Ok&&before==Json.Stringify(Model.State),"unready action fails atomically: "+action);}
        IEnumerator CaptureStoryWater(string dir)
        {
            waterCaptureDirectory=dir;waterCaptureFailed=false;waterCaptureFrames=waterActualHits=0;Directory.CreateDirectory(dir);var stack=new Stack<IEnumerator>();stack.Push(StoryWaterSteps());
            while(stack.Count>0&&!waterCaptureFailed){bool more=false;object value=null;Exception error=null;try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){WaterCheck(false,error.ToString());yield break;}if(!more){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        }
        IEnumerator StoryWaterSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyWaterWidth"),hi=Array.IndexOf(args,"-storyWaterHeight");if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=w;if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=h;
            if(!WaterCheck(Array.IndexOf(args,"-captureDir")>=0&&CaptureAudioPolicy.Muted,"isolated muted capture required"))yield break;Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            Model.NewGame();Model.Content["events"]=new List<object>();Model.Content["horror"]=AfterTheKnock.C.Obj("enabled",false);
            if(!WaterCheck(Model.Perform("opening_start",AfterTheKnock.C.Obj("manual_cycle",true,"water_episodes",true)).Ok,"new story explicitly opts into water episode"))yield break;
            if(!WaterCheck(Model.Perform("opening_cistern_inspection_enable").Ok,"fixture installs the same physical cistern as the new prologue"))yield break;
            // Prior arrival and window actions have their own full first-hour capture; start at their boundary.
            var f=Map(Get(Model.State,"flags"));foreach(string key in new[]{"opening_prologue_finished","opening_vera","opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported","opening_radio","opening_sky","window_closed","neighbor_closed"})f[key]=true;
            f["night_preparation_flow"]=false;f["mainline_enabled"]=false;f["cycle_phase"]="evening";f["cycle_rain_forecast"]=false;Model.State["day"]=1;Model.State["minute"]=1000;Model.State["tasks"]=new List<object>();BeginGame();
            string initial=WaterSave("water-initial");if(!WaterCheck(Model.SaveGame(initial)&&Model.LoadGame(initial)&&StoryWaterSystem.CanPrepare(Model.State),"isolated unprepared evening saves and normalizes resident placement through normal load"))yield break;string economy=WaterEconomy(Model),fuel=Json.Stringify(Model.FuelTransferSnapshot());
            yield return WaterOpen(WaterCheck);if(waterCaptureFailed)yield break;yield return WaterFrame("water_closed");
            if(!WaterVisible("cap")||!WaterVisible("filter")||!WaterVisible("tilt"))yield break;
            if(!WaterCheck(!WaterPointerMove("tilt",.55f),"sealed water canister blocks tilt")||!WaterBlocked("story_water_finish")||!WaterBlocked("read_book"))yield break;
            if(!WaterCheck(WaterPointerMove("cap",1),"actual circular pointer opens water cap"))yield break;yield return WaterSettle();
            if(!WaterCheck(activeWaterTransfer.CarriedPart=="cap"&&activeWaterTransfer.Part("cap").localPosition.y>.6f,"cap is physically raised above water canister"))yield break;yield return WaterFrame("water_cap_in_hand");
            if(!WaterCheck(WaterPointerClick("cap_destination"),"actual pointer parks water cap"))yield break;yield return WaterSettle();
            var capPose=activeWaterTransfer.Part("cap").localPosition;string partial=WaterSave("water-partial");CloseModal();if(!WaterCheck(Model.SaveGame(partial),"real partial water state saves"))yield break;Destroy(waterTransfer.gameObject);yield return null;
            if(!WaterCheck(Model.LoadGame(partial),"real partial water save reloads"))yield break;yield return WaterOpen(WaterCheck);yield return WaterFrame("water_partial_reload");
            if(!WaterCheck(Float(Model.StoryWaterSnapshot(),"cap")==1&&Vector3.Distance(activeWaterTransfer.Part("cap").localPosition,capPose)<.002f&&!Bool(Model.StoryWaterSnapshot(),"done"),"fresh mechanism restores partial cap transform without certification"))yield break;
            if(!WaterCheck(WaterPointerClick("filter"),"pointer picks up dedicated clean water cloth"))yield break;yield return WaterSettle();if(!WaterCheck(WaterPointerClick("filter_destination"),"pointer places cloth in water funnel"))yield break;yield return WaterSettle();yield return WaterFrame("water_cloth");
            if(!WaterCheck(WaterPointerMove("tilt",.55f,true),"pointer previews physical water tilt"))yield break;
            if(!WaterCheck(Float(Model.StoryWaterSnapshot(),"tilt")==0&&!Bool(Model.StoryWaterSnapshot(),"ready")&&!CaptureButton("Story water finish").IsInteractable(),"uncommitted visual tilt cannot finish episode"))yield break;
            yield return new WaitForSecondsRealtime(1.8f);if(!WaterCheck(activeWaterTransfer.ActualTilt>.27f&&activeWaterTransfer.ActualTilt<.8f&&Float(Model.StoryWaterSnapshot(),"progress")>0&&Float(Model.StoryWaterSnapshot(),"progress")<1,"real intermediate water stream advances only while held in safe physical range"))yield break;
            var waterVolume=activeWaterTransfer.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r=>r.name.Contains("Actual recovered fuel"));if(!WaterCheck(waterVolume!=null&&waterVolume.sharedMaterial.color.b>waterVolume.sharedMaterial.color.r,"dedicated water volume uses its own blue water material"))yield break;yield return WaterFrame("water_pouring");
            float deadline=Time.realtimeSinceStartup+8;while(Float(Model.StoryWaterSnapshot(),"progress")<1&&Time.realtimeSinceStartup<deadline)yield return null;WaterRelease();yield return WaterSettle();
            if(!WaterCheck(Float(Model.StoryWaterSnapshot(),"progress")>=1&&WaterPointerMove("tilt",-1),"full water measure returns upright through actual pointer"))yield break;yield return WaterSettle();
            if(!WaterCheck(WaterPointerClick("cap"),"pointer lifts parked water cap"))yield break;yield return WaterSettle();if(!WaterCheck(WaterPointerClick("cap_destination"),"pointer seats water cap"))yield break;yield return WaterSettle();
            if(!WaterCheck(WaterPointerMove("cap",-1),"pointer screws water cap closed"))yield break;yield return WaterSettle();yield return WaterFrame("water_ready");
            if(!WaterCheck(Bool(Model.StoryWaterSnapshot(),"ready")&&!StoryWaterSystem.Resolved(Model.State)&&WaterEconomy(Model)==economy&&Json.Stringify(Model.FuelTransferSnapshot())==fuel,"closed water ready state is free, leaves fuel unchanged, and awaits explicit decision"))yield break;
            if(!WaterClick("Story water skip preview"))yield break;yield return null;yield return WaterFrame("water_refusal_preview");if(!WaterCheck(!StoryWaterSystem.Resolved(Model.State)&&WaterEconomy(Model)==economy,"refusal preview commits nothing")||!WaterClick("Story water refusal postpone"))yield break;yield return null;
            if(!WaterCheck(!StoryWaterSystem.Resolved(Model.State)&&Bool(Model.StoryWaterSnapshot(),"ready")&&activeWaterTransfer==null,"postponement preserves prepared work without deciding"))yield break;yield return WaterFrame("water_postponed");
            yield return WaterOpen(WaterCheck);if(!WaterClick("Story water finish"))yield break;yield return null;yield return WaterFrame("water_done");
            if(!WaterCheck(Bool(Model.StoryWaterSnapshot(),"done")&&WaterEconomy(Model)==economy,"only explicit finish records prepared water for later night"))yield break;CloseModal();string done=WaterSave("water-done");if(!WaterCheck(Model.SaveGame(done),"prepared water branch saves"))yield break;
            if(!WaterCheck(Model.LoadGame(initial),"explicit refusal uses original unprepared boundary"))yield break;yield return WaterOpen(WaterCheck);if(!WaterClick("Story water skip preview"))yield break;yield return null;if(!WaterClick("Story water refuse"))yield break;yield return null;
            if(!WaterCheck(Bool(Model.StoryWaterSnapshot(),"skipped")&&WaterEconomy(Model)==economy,"separate explicit refusal preserves stock until night"))yield break;yield return WaterFrame("water_refused");CloseModal();string refused=WaterSave("water-refused");if(!WaterCheck(Model.SaveGame(refused),"explicit refusal branch saves"))yield break;
            int outcomes=0;foreach(string source in new[]{done,refused})foreach(string watch in new[]{"player","vera"})foreach(string ration in new[]{"full","economy"})
            {
                CloseModal();ReturnToCorridor();if(!WaterCheck(Model.LoadGame(source),"reload same water decision for policy and watch"))yield break;bool skipped=Bool(Model.StoryWaterSnapshot(),"skipped");string branch=(skipped?"refused":"prepared")+"_"+watch+"_"+ration;
                var control=new GameModel(Model.Content,Path.Combine(waterCaptureDirectory,"isolated-profile","control-"+branch));control.NewGame();if(!WaterCheck(control.LoadGame(source),"legacy economic control reloads same boundary"))yield break;Map(Get(control.State,"flags"))["story_water_flow"]=false;
                if(!WaterCheck(control.Perform("ration",AfterTheKnock.C.Obj("mode",ration,"room","kitchen")).Ok&&control.Perform("opening_prepare",AfterTheKnock.C.Obj("watch",watch)).Ok,"legacy original policy and watch remain legal"))yield break;
                yield return WaterPolicyAndWatch(ration,watch);if(waterCaptureFailed)yield break;
                if(!WaterCheck(WaterEconomy(Model)==WaterEconomy(control),"water adds zero time, energy or policy/watch costs before night: "+branch))yield break;
                double expectedLoss=skipped?Math.Min(1,D.F(Map(Get(Model.State,"resources")),"water")):0;
                if(!WaterCheck(control.Perform("read_book").Ok,"legacy read_book begins original night"))yield break;yield return WaterReadBook();if(waterCaptureFailed)yield break;
                if(!WaterCheck(WaterEconomy(Model,expectedLoss)==WaterEconomy(control),"night effects match original except explicitly declared water loss: "+branch))yield break;
                string outcome=StoryWaterSystem.Outcome(Model.State);string night=WaterSave("water-night-"+branch);if(!WaterCheck(Model.SaveGame(night)&&Model.LoadGame(night)&&StoryWaterSystem.Outcome(Model.State)==outcome,"night outcome and one-shot loss survive reload: "+branch))yield break;
                string after=WaterEconomy(Model);for(int i=0;i<3;i++)Model.Perform("clock");if(!WaterCheck(WaterEconomy(Model)==after,"night reload and repeated refresh cannot charge water twice: "+branch))yield break;
                OpenStoryWaterOutcome();if(!WaterCheck(modalUI.GetComponentsInChildren<Text>().Any(t=>t.text.Contains(outcome)),"saved actual water outcome is visible: "+branch))yield break;yield return WaterFrame("water_outcome_"+branch);outcomes++;
            }
            CloseModal();ReturnToCorridor();if(!WaterCheck(Model.LoadGame(initial),"zero-stock boundary restores"))yield break;Map(Get(Model.State,"resources"))["water"]=0d;SelectObject("water_canister");yield return null;
            if(!WaterCheck(modalKind=="story_water_refusal"&&!StoryWaterSystem.Resolved(Model.State),"empty stock exposes explicit refusal without silently skipping")||!WaterClick("Story water refuse"))yield break;yield return null;
            if(!WaterCheck(Bool(Model.StoryWaterSnapshot(),"skipped")&&Float(Map(Get(Model.State,"resources")),"water")==0,"empty-stock explicit refusal unblocks preparation without creating or spending water"))yield break;yield return WaterFrame("water_empty_refused");
            CloseModal();ReturnToCorridor();if(!WaterCheck(Model.LoadGame(initial),"legacy check restores arrival boundary"))yield break;Map(Get(Model.State,"flags"))["story_water_flow"]=false;SelectObject("cistern");yield return new WaitForSecondsRealtime(.2f);
            if(!WaterCheck(activeWaterTransfer==null&&modalKind!="story_water","legacy cistern retains ordinary inspection"))yield break;yield return WaterFrame("water_legacy");
            File.WriteAllText(Path.Combine(waterCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",waterCaptureFrames,"width",Screen.width,"height",Screen.height,"actualMechanism",true,"actualPointerHits",waterActualHits,"isolatedProfile",true,"muted",CaptureAudioPolicy.Muted,"partialReload",true,"previewCannotFinish",true,"postponed",true,"explicitDone",true,"explicitRefusal",true,"emptyStockRefusal",true,"viewportControls",true,"outcomes",outcomes,"legacyEquivalent",true,"noAutoCommit",true)));
            Debug.Log("STORY_WATER_PLAYER_OK: actual water controls, reload, preview, postpone, explicit decisions and eight original policy/watch outcomes");Application.Quit();
        }
        IEnumerator WaterPolicyAndWatch(string ration,string watch)
        {
            ReturnToCorridor();OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.2f);if(!WaterRoomPoint("Пайки"))yield break;yield return null;yield return FirstHourReadGuide();
            var button=GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name.StartsWith("Choice: "+RationName(ration),StringComparison.Ordinal));if(!WaterCheck(button!=null&&button.IsInteractable()&&CaptureClick(button.gameObject),"real original ration choice: "+ration))yield break;yield return null;
            ReturnToCorridor();OpenRoom("bedroom");yield return new WaitForSecondsRealtime(.2f);if(!WaterRoomPoint("Дежурство"))yield break;yield return null;yield return FirstHourReadGuide();if(!WaterClick("Opening watch: "+watch))yield break;yield return null;
            WaterCheck(Str(Model.State,"ration")==ration&&Bool(Map(Get(Model.State,"flags")),"opening_player_watch")== (watch=="player"),"actual ration and watch persist separately");
        }
        IEnumerator WaterReadBook()
        {
            ReturnToCorridor();OpenRoom("bedroom");yield return new WaitForSecondsRealtime(.2f);if(!WaterRoomPoint("Молитвенник"))yield break;yield return new WaitForSecondsRealtime(.9f);
            // The original book has its own page input, rather than a synthetic read_book call.
            var input=GetComponentsInChildren<PrayerBookInput>().FirstOrDefault(i=>i.name=="Prayer book physical page input");var target=roomStage?.ObjectTarget("Правая страница");
            if(!WaterCheck(input!=null&&target!=null,"actual prayer book page exists"))yield break;
            var rect=input.GetComponent<RectTransform>();bool clicked=false;
            for(int y=1;y<20&&!clicked;y++)for(int x=1;x<20&&!clicked;x++)
            {
                var w=rect.TransformPoint(new Vector3(rect.rect.xMin+rect.rect.width*x/20f,rect.rect.yMin+rect.rect.height*y/20f,0));var p=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,w),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(p,hits);
                if(input.Pick(p.position)==target&&hits.Count>0&&hits[0].gameObject==input.gameObject)clicked=ExecuteEvents.Execute(input.gameObject,p,ExecuteEvents.pointerClickHandler);
            }
            if(!WaterCheck(clicked,"real page pointer begins original night"))yield break;float deadline=Time.realtimeSinceStartup+10;while(Model.Phase()!="Ночь"&&Time.realtimeSinceStartup<deadline)yield return null;WaterCheck(Model.Phase()=="Ночь","actual book transitions to night");
        }
    }
}
