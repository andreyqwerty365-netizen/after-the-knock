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
        string storyPrayerDirectory;bool storyPrayerFailed;int storyPrayerFrames;
        bool StoryPrayerCheck(bool ok,string message)
        {
            if(ok)return true;if(storyPrayerFailed)return false;storyPrayerFailed=true;
            File.WriteAllText(Path.Combine(storyPrayerDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"prayer",Model.PrayerBookSnapshot(),"modal",modalKind,"buttons",GetComponentsInChildren<Button>().Select(b=>(object)b.name).ToList())));
            CaptureBasementFrame(Path.Combine(storyPrayerDirectory,"failure.png"));Debug.LogError("STORY_PRAYER_FAILED: "+message);Application.Quit(1);return false;
        }
        string StoryPrayerSave(string name)=>Path.Combine(storyPrayerDirectory,"isolated-profile",name+".json");
        string StoryPrayerEconomy(GameModel model)=>StoryAlarmEconomy(model)+"|"+Json.Stringify(Get(model.State,"entities"))+"|"+Str(model.State,"ending");
        bool StoryPrayerClick(string name)
        {var b=CaptureButton(name);return StoryPrayerCheck(b!=null&&b.IsInteractable()&&CaptureClick(b.gameObject),"actual pointer reaches "+name);}
        bool StoryPrayerBlocked(string action,Dictionary<string,object> p=null)
        {string state=Json.Stringify(Model.State);return StoryPrayerCheck(!Model.Perform(action,p).Ok&&state==Json.Stringify(Model.State),"unread action rejects atomically: "+action);}
        bool StoryPrayerModalReady()
        {return !transitioning&&modalUI!=null&&modalUI.GetComponentsInParent<CanvasGroup>().All(g=>g.alpha>=.999f)&&modalUI.GetComponentsInChildren<CanvasGroup>().Where(g=>g.gameObject.activeInHierarchy).All(g=>g.alpha>=.999f);}
        IEnumerator StoryPrayerWait(Func<bool> ready,string reason,float seconds=8)
        {float until=Time.realtimeSinceStartup+seconds;while(!ready()&&Time.realtimeSinceStartup<until&&!storyPrayerFailed)yield return null;StoryPrayerCheck(ready(),reason);}
        IEnumerator StoryPrayerFrame(string name,bool turning=false)
        {
            if(modalUI!=null)yield return StoryPrayerWait(StoryPrayerModalReady,"visible modal settles: "+name);
            if(!turning&&roomStage?.PrayerBook!=null)yield return StoryPrayerWait(()=>!roomStage.PrayerBook.IsTurning,"actual book settles before frame "+name);
            Canvas.ForceUpdateCanvases();
            foreach(var b in modalUI==null?new Button[0]:modalUI.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Story prayer ",StringComparison.Ordinal)).ToArray())
            {var corners=new Vector3[4];b.GetComponent<RectTransform>().GetWorldCorners(corners);if(!StoryPrayerCheck(corners.All(p=>p.x>=-1&&p.x<=Screen.width+1&&p.y>=-1&&p.y<=Screen.height+1),"prayer action fits screen: "+b.name))yield break;}
            string path=Path.Combine(storyPrayerDirectory,name+".png");CaptureBasementFrame(path);var pixels=new Texture2D(2,2);bool valid=pixels.LoadImage(File.ReadAllBytes(path))&&pixels.width==Screen.width&&pixels.height==Screen.height;Destroy(pixels);
            if(StoryPrayerCheck(valid,"actual Player PNG "+name)){storyPrayerFrames++;Debug.Log("STORY_PRAYER_FRAME_OK: "+name);}yield return null;
        }
        GameModel StoryPrayerControl(string checkpoint,string name)
        {
            var control=new GameModel(Model.Content,Path.Combine(storyPrayerDirectory,"isolated-profile","control-"+name));control.NewGame();
            if(!StoryPrayerCheck(control.LoadGame(checkpoint),"legacy control loads identical valid save: "+name))return null;
            Map(Get(control.State,"flags"))["story_prayer_flow"]=false;return control;
        }
        void StoryPrayerFixture(bool route=false,bool enabled=true)
        {
            CloseModal();ReturnToCorridor();Model.NewGame();Model.Content["events"]=new List<object>();Model.Content["horror"]=AfterTheKnock.C.Obj("enabled",false);
            if(!StoryPrayerCheck(Model.Perform("opening_start",AfterTheKnock.C.Obj("manual_cycle",true,"prayer_episodes",enabled)).Ok&&Model.Perform("mainline_start").Ok,"real opening opt-in starts isolated prayer story"))return;
            var f=Map(Get(Model.State,"flags"));foreach(string key in new[]{"opening_complete","opening_prologue_finished","mainline_upper_route_available","generator_started","window_closed","neighbor_closed"})f[key]=true;
            foreach(string key in new[]{"cycle_rain_forecast","night_preparation_flow","story_alarm_flow","story_temperature_flow","story_window_flow","story_neighbor_flow","story_rats_flow","story_radio_flow","mainline_host_waiting","mainline_host_deferred"})f[key]=false;
            f["cycle_phase"]=route?"night":"evening";f["energy"]=10d;f["energy_day"]=3;
            Model.State["day"]=3;Model.State["minute"]=route?1200:1080;Model.State["visitor"]="";Model.State["pending_event"]=AfterTheKnock.C.Obj();Model.State["tasks"]=new List<object>();Model.State["generator"]=100d;
            Map(Get(Model.State,"mainline_state"))["stage"]=route?"delayed_departure":"viktor_visit";
            foreach(string id in new[]{"vera","lev","nina"})Npc(id)["status"]="resident";
            foreach(string resource in Map(Get(Model.State,"resources")).Keys.ToArray())Map(Get(Model.State,"resources"))[resource]=100d;
            EventSystem.Weather(Model.State,Model.Content);RoomPlacementSystem.Normalize(Model.State,Model.Content);BeginGame();
        }
        bool StoryPrayerBookPointer()
        {
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();var input=roomUI.GetComponentInChildren<RoomObjectInput>();var target=roomStage.ObjectTarget("Молитвенник");if(!StoryPrayerCheck(input!=null&&target!=null,"existing physical prayer book has room input"))return false;
            var rect=input.GetComponent<RectTransform>();var uv=roomStage.Eye.WorldToViewportPoint(target.GetComponent<Renderer>().bounds.center);var world=rect.TransformPoint(new Vector3(rect.rect.xMin+uv.x*rect.rect.width,rect.rect.yMin+uv.y*rect.rect.height,0));
            var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,world),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
            if(!StoryPrayerCheck(hits.Count>0&&hits[0].gameObject==input.gameObject&&input.Pick(pointer.position)==target,"actual room pointer hits existing prayer book"))return false;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerClickHandler);return true;
        }
        IEnumerator StoryPrayerOpenBook()
        {
            if(currentRoomId!="bedroom"){ReturnToCorridor();OpenRoom("bedroom");}
            yield return StoryPrayerWait(()=>!transitioning&&roomUI!=null&&roomUI.GetComponents<CanvasGroup>().All(g=>g.alpha>=.999f),"bedroom is visible before physical pickup");
            if(!StoryPrayerBookPointer())yield break;yield return StoryPrayerWait(()=>modalKind=="story_prayer"&&StoryPrayerModalReady(),"physical book opens story card");
        }
        IEnumerator StoryPrayerBegin()
        {
            if(!StoryPrayerClick("Story prayer read"))yield break;
            yield return StoryPrayerWait(()=>modalKind=="prayer_book"&&roomStage.PrayerBook.IsOpen&&!roomStage.PrayerBook.IsTurning&&StoryPrayerModalReady(),"actual book lift settles");
        }
        IEnumerator StoryPrayerFinish()
        {
            var book=roomStage.PrayerBook;if(!StoryPrayerCheck(PrayerPageClick(book,true),"actual page pointer starts automatic reading"))yield break;
            yield return StoryPrayerWait(()=>book.PageIndex==2&&book.IsTurning&&!book.TurningLeaf.gameObject.activeSelf,"last actual spread settles before completion");
            if(!StoryPrayerCheck(!Bool(Model.PrayerBookSnapshot(),"ready"),"last spread alone does not mark completion"))yield break;
            yield return StoryPrayerWait(()=>modalKind=="story_prayer"&&Bool(Model.PrayerBookSnapshot(),"ready")&&!book.IsTurning&&StoryPrayerModalReady(),"automatic reading finishes into separate decision card");
        }
        IEnumerator StoryPrayerMap()
        {
            CloseModal();ReturnToCorridor();World.FocusPointForCapture("map");Physics.SyncTransforms();var point=World.PickPoint(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f)));
            if(!StoryPrayerCheck(point!=null&&point.Id=="map","actual first-person ray reaches original map"))yield break;SelectObject(point.Id);
            yield return StoryPrayerWait(()=>modalKind=="mainline"&&StoryPrayerModalReady(),"original map action card settles");
        }
        IEnumerator CaptureStoryPrayer(string directory)
        {
            storyPrayerDirectory=directory;storyPrayerFailed=false;storyPrayerFrames=0;Directory.CreateDirectory(directory);Directory.CreateDirectory(Path.Combine(directory,"isolated-profile"));var stack=new Stack<IEnumerator>();stack.Push(StoryPrayerSteps());
            while(stack.Count>0&&!storyPrayerFailed){bool next=false;object value=null;Exception error=null;try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){StoryPrayerCheck(false,error.ToString());yield break;}if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        }
        IEnumerator StoryPrayerSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyPrayerWidth"),hi=Array.IndexOf(args,"-storyPrayerHeight");if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=w;if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=h;
            if(!StoryPrayerCheck(Array.IndexOf(args,"-captureDir")>=0,"isolated capture profile is required"))yield break;Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return StoryPrayerWait(()=>Screen.width==width&&Screen.height==height,"actual requested resolution is active");
            StoryPrayerFixture();string free=StoryPrayerEconomy(Model);if(!StoryPrayerBlocked("read_book"))yield break;yield return StoryPrayerOpenBook();
            if(!StoryPrayerCheck(!Bool(Model.PrayerBookSnapshot(),"ready")&&Int(Model.PrayerBookSnapshot(),"pages_read")==0&&Str(Model.PrayerBookSnapshot(),"text")=="","physical pickup never grants reading knowledge"))yield break;yield return StoryPrayerFrame("prayer_unread");
            yield return StoryPrayerBegin();var book=roomStage.PrayerBook;
            if(!StoryPrayerCheck(book.PageIndex==0&&Int(Model.PrayerBookSnapshot(),"pages_read")==1&&StoryPrayerEconomy(Model)==free,"settled first prayer is recorded freely"))yield break;yield return StoryPrayerFrame("prayer_first_page");
            if(!StoryPrayerCheck(PrayerPageClick(book,true),"right-page pointer starts original automatic sequence"))yield break;
            yield return StoryPrayerWait(()=>book.PageIndex==1&&book.IsTurning&&Int(Model.PrayerBookSnapshot(),"pages_read")==2,"actual second prayer settles during automatic reading");yield return StoryPrayerFrame("prayer_partial_second",true);
            if(!StoryPrayerClick("Choice: Положить книгу"))yield break;yield return null;
            if(!StoryPrayerCheck(!book.IsOpen&&!book.IsTurning&&!Bool(Model.PrayerBookSnapshot(),"ready")&&StoryPrayerEconomy(Model)==free&&Model.Phase()=="Вечер","real cancellation preserves partial pages without commitment"))yield break;
            string partial=StoryPrayerSave("prayer-partial");if(!StoryPrayerCheck(Model.SaveGame(partial)&&Model.LoadGame(partial)&&Int(Model.PrayerBookSnapshot(),"pages_read")==2,"valid isolated partial save reloads exactly two pages"))yield break;BeginGame();yield return StoryPrayerOpenBook();yield return StoryPrayerBegin();book=roomStage.PrayerBook;
            if(!StoryPrayerCheck(book.PageIndex==1&&PrayerPageText(book.RightPage).Contains("О ТЕХ, КТО РЯДОМ")&&Int(Model.PrayerBookSnapshot(),"pages_read")==2,"reloaded physical book resumes actual second prayer"))yield break;yield return StoryPrayerFrame("prayer_partial_reloaded");
            if(!StoryPrayerCheck(PrayerPageClick(book,true),"resumed actual page pointer finishes remaining prayer"))yield break;
            yield return StoryPrayerWait(()=>book.PageIndex==2&&book.IsTurning&&!book.TurningLeaf.gameObject.activeSelf,"last spread really settles before final reading delay");
            if(!StoryPrayerCheck(!Bool(Model.PrayerBookSnapshot(),"ready")&&Model.Phase()=="Вечер","final spread has not committed night or readiness early"))yield break;yield return StoryPrayerFrame("prayer_last_page",true);
            yield return StoryPrayerWait(()=>modalKind=="story_prayer"&&Bool(Model.PrayerBookSnapshot(),"ready")&&!book.IsTurning&&StoryPrayerModalReady(),"full reading opens ready card");
            if(!StoryPrayerCheck(Model.Phase()=="Вечер"&&StoryPrayerEconomy(Model)==free&&CaptureButton("Story prayer confirm night")!=null,"completed actual reading grants no night, time, energy or supplies"))yield break;yield return StoryPrayerFrame("prayer_evening_ready");
            string night=StoryPrayerSave("prayer-night-ready");if(!StoryPrayerCheck(Model.SaveGame(night),"ready evening saves original night boundary"))yield break;var control=StoryPrayerControl(night,"night");if(control==null||!StoryPrayerCheck(control.Perform("read_book").Ok,"legacy night action succeeds from identical save"))yield break;
            if(!StoryPrayerClick("Story prayer confirm night"))yield break;yield return null;
            if(!StoryPrayerCheck(Model.Phase()=="Ночь"&&StoryPrayerEconomy(Model)==StoryPrayerEconomy(control)&&Bool(Model.PrayerBookSnapshot(),"ready"),"explicit actual night button preserves complete legacy economy and same-shift preparation"))yield break;yield return StoryPrayerFrame("prayer_night_started");
            StoryPrayerFixture(true);yield return StoryPrayerMap();string[] branches={"delay_for_house","delay_without_confession"};
            if(!StoryPrayerCheck(List(Get(Model.MainlineSnapshot(),"actions")).Select(Map).Select(a=>Str(a,"id")).SequenceEqual(branches),"original map retains both authored departure alternatives"))yield break;
            foreach(string branch in branches)if(!StoryPrayerBlocked("mainline_action",AfterTheKnock.C.Obj("stage","delayed_departure","action",branch,"room","map")))yield break;
            if(!StoryPrayerClick("Mainline action: delayed_departure:delay_without_confession"))yield break;yield return StoryPrayerWait(()=>modalKind=="story_prayer_guide"&&StoryPrayerModalReady(),"original map decision explains physical prayer preparation");yield return StoryPrayerFrame("prayer_route_guidance");
            if(!StoryPrayerClick("Story prayer go to bedroom"))yield break;yield return StoryPrayerWait(()=>currentRoomId=="bedroom"&&!transitioning&&roomUI!=null,"actual map guidance opens bedroom through existing door path");
            free=StoryPrayerEconomy(Model);yield return StoryPrayerOpenBook();yield return StoryPrayerBegin();yield return StoryPrayerFinish();
            if(!StoryPrayerCheck(Model.Phase()=="Ночь"&&StoryPrayerEconomy(Model)==free&&CaptureButton("Story prayer return to map")!=null,"night reading freely prepares original choice without taking it"))yield break;yield return StoryPrayerFrame("prayer_route_ready");
            if(!StoryPrayerClick("Story prayer return to map"))yield break;yield return null;yield return StoryPrayerMap();
            if(!StoryPrayerCheck(branches.All(id=>CaptureButton("Mainline action: delayed_departure:"+id)!=null&&CaptureButton("Mainline action: delayed_departure:"+id).IsInteractable()),"prepared actual map exposes both original clickable decisions"))yield break;yield return StoryPrayerFrame("prayer_route_choices");
            CloseModal();string route=StoryPrayerSave("prayer-route-ready");if(!StoryPrayerCheck(Model.SaveGame(route),"common real read route boundary saves"))yield break;
            foreach(string branch in branches)
            {
                CloseModal();if(!StoryPrayerCheck(Model.LoadGame(route),"reload identical prepared route boundary "+branch))yield break;control=StoryPrayerControl(route,branch);var p=AfterTheKnock.C.Obj("stage","delayed_departure","action",branch,"room","map");if(control==null||!StoryPrayerCheck(control.Perform("mainline_action",p).Ok,"legacy original alternative succeeds "+branch))yield break;
                yield return StoryPrayerMap();yield return FinishFeedbackDialogue();yield return ReadLateHostPages();if(!StoryPrayerClick("Mainline action: delayed_departure:"+branch))yield break;yield return DrivePhysicalMainlineCapture();yield return null;
                var actual=Map(Get(Model.State,"flags"));var old=Map(Get(control.State,"flags"));if(!StoryPrayerCheck(StoryPrayerEconomy(Model)==StoryPrayerEconomy(control)&&Str(Model.MainlineSnapshot(),"id")=="host_first"&&new[]{"mainline_departure_delayed","mainline_hero_self_preservation","mainline_route_rehearsed"}.All(key=>Bool(actual,key)==Bool(old,key)),"actual original UI choice preserves complete costs, time and outcome "+branch))yield break;
                if(!StoryPrayerCheck(Model.SaveGame(StoryPrayerSave("prayer-branch-"+branch)),"original UI branch result saves "+branch))yield break;yield return StoryPrayerFrame(branch=="delay_for_house"?"prayer_original_stay":"prayer_original_go");
            }
            CloseModal();if(!StoryPrayerCheck(Model.LoadGame(route),"ready route snapshot reloads for shift lifetime"))yield break;string history=Str(Model.PrayerBookSnapshot(),"text");var flags=Map(Get(Model.State,"flags"));Model.State["day"]=4;Model.State["minute"]=60;flags["cycle_phase"]="night";EventSystem.Weather(Model.State,Model.Content);yield return StoryPrayerOpenBook();
            if(!StoryPrayerCheck(Bool(Model.PrayerBookSnapshot(),"ready")&&Str(Model.PrayerBookSnapshot(),"text")==history,"same night across midnight preserves genuine readiness and history"))yield break;yield return StoryPrayerFrame("prayer_midnight_ready");
            CloseModal();Model.State["minute"]=480;flags["cycle_phase"]="morning";yield return StoryPrayerOpenBook();if(!StoryPrayerCheck(!Bool(Model.PrayerBookSnapshot(),"ready")&&Str(Model.PrayerBookSnapshot(),"text")==history&&CaptureButton("Story prayer read")==null,"morning keeps recorded history without requiring reading"))yield break;yield return StoryPrayerFrame("prayer_morning_history");
            CloseModal();Model.State["minute"]=1080;flags["cycle_phase"]="evening";yield return StoryPrayerOpenBook();if(!StoryPrayerCheck(!Bool(Model.PrayerBookSnapshot(),"ready")&&Int(Model.PrayerBookSnapshot(),"pages_read")==0&&Str(Model.PrayerBookSnapshot(),"text")==history,"new evening needs new preparation without deleting history"))yield break;yield return StoryPrayerFrame("prayer_next_evening_stale");
            CloseModal();string stale=StoryPrayerSave("prayer-history");if(!StoryPrayerCheck(Model.SaveGame(stale)&&Model.LoadGame(stale)&&Str(Model.PrayerBookSnapshot(),"text")==history&&!Bool(Model.PrayerBookSnapshot(),"ready"),"saved stale history reloads without fabricated readiness"))yield break;
            StoryPrayerFixture(false,false);OpenRoom("bedroom");yield return StoryPrayerWait(()=>roomUI.GetComponents<CanvasGroup>().All(g=>g.alpha>=.999f),"legacy bedroom is visible");if(!StoryPrayerBookPointer())yield break;book=roomStage.PrayerBook;yield return StoryPrayerWait(()=>book.IsOpen&&!book.IsTurning,"legacy book lifts into original first prayer");
            if(!StoryPrayerCheck(modalKind=="prayer_book"&&book.PageIndex==0&&CaptureButton("Story prayer read")==null&&!Bool(Model.PrayerBookSnapshot(),"enabled"),"legacy physical pickup uses unchanged original reading flow"))yield break;
            string legacy=StoryPrayerSave("prayer-legacy");if(!StoryPrayerCheck(Model.SaveGame(legacy),"legacy automatic boundary saves"))yield break;control=StoryPrayerControl(legacy,"legacy");if(control==null||!StoryPrayerCheck(control.Perform("read_book").Ok,"legacy automatic control succeeds"))yield break;
            if(!StoryPrayerCheck(PrayerPageClick(book,true),"legacy actual page pointer starts automatic final sequence"))yield break;yield return StoryPrayerWait(()=>!book.IsOpen&&!book.IsTurning&&Model.Phase()=="Ночь","legacy automatic reading still starts night once");
            if(!StoryPrayerCheck(StoryPrayerEconomy(Model)==StoryPrayerEconomy(control),"legacy physical reading retains original automatic economy"))yield break;yield return StoryPrayerFrame("prayer_legacy_night");
            File.WriteAllText(Path.Combine(storyPrayerDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",storyPrayerFrames,"width",Screen.width,"height",Screen.height,"actualPrayerBook",true,"isolatedProfile",true,"partialReload",true,"resumedSecondPage",true,"explicitNight",true,"originalAlternatives",2,"legacyEquivalent",true,"sameNightMidnight",true,"morningHistory",true,"nextEveningStale",true,"legacyAutomatic",true,"noAutoCommit",true)));
            Debug.Log("STORY_PRAYER_PLAYER_OK: actual book and page pointers; partial cancel/reload/resume; explicit night; both original UI alternatives and legacy economy; midnight lifetime, saved history and unchanged legacy automatic reading");Application.Quit();
        }
    }
}
