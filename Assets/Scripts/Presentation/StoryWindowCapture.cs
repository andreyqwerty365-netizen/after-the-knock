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
        string storyWindowDirectory;bool storyWindowFailed;int storyWindowFrames;
        bool StoryWindowCheck(bool ok,string message)
        {
            if(ok)return true;if(storyWindowFailed)return false;storyWindowFailed=true;
            File.WriteAllText(Path.Combine(storyWindowDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"window",Model.WindowObservationSnapshot(),"modal",modalKind,"buttons",GetComponentsInChildren<Button>().Select(b=>(object)b.name).ToList())));
            CaptureBasementFrame(Path.Combine(storyWindowDirectory,"failure.png"));Debug.LogError("STORY_WINDOW_FAILED: "+message);Application.Quit(1);return false;
        }
        string StoryWindowSave(string name)=>Path.Combine(storyWindowDirectory,"isolated-profile",name+".json");
        bool StoryWindowClick(string name)
        {var b=CaptureButton(name);return StoryWindowCheck(b!=null&&b.IsInteractable()&&CaptureClick(b.gameObject),"actual pointer reaches "+name);}
        bool StoryWindowObserveClick()
        {var b=modalUI?.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name.StartsWith("Choice: Осмотреть двор",StringComparison.Ordinal));return StoryWindowCheck(b!=null&&b.IsInteractable()&&CaptureClick(b.gameObject),"actual original exterior observation button");}
        bool StoryWindowBlocked(string action,Dictionary<string,object> p)
        {string before=Json.Stringify(Model.State);var result=Model.Perform(action,p);return StoryWindowCheck(!result.Ok&&before==Json.Stringify(Model.State),"unobserved commitment rejects atomically: "+action);}
        IEnumerator StoryWindowFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.16f);Canvas.ForceUpdateCanvases();
            foreach(var b in modalUI==null?new Button[0]:modalUI.GetComponentsInChildren<Button>())
            {
                if(!b.name.StartsWith("Story window ",StringComparison.Ordinal)&&!b.name.StartsWith("Choice: Осмотреть двор",StringComparison.Ordinal)&&b.name!="Window latch"&&b.name!="Choice: Открыть журнал"&&b.name!="Choice: Отойти от окна")continue;
                var corners=new Vector3[4];b.GetComponent<RectTransform>().GetWorldCorners(corners);if(!StoryWindowCheck(corners.All(p=>p.x>=-1&&p.x<=Screen.width+1&&p.y>=-1&&p.y<=Screen.height+1),"window action remains inside actual screen: "+b.name))yield break;
            }
            string path=Path.Combine(storyWindowDirectory,name+".png");CaptureBasementFrame(path);var frame=new Texture2D(2,2);bool ok=frame.LoadImage(File.ReadAllBytes(path))&&frame.width==Screen.width&&frame.height==Screen.height;Destroy(frame);
            if(StoryWindowCheck(ok,"fresh actual Player frame "+name)){storyWindowFrames++;Debug.Log("STORY_WINDOW_FRAME_OK: "+name);}
        }
        IEnumerator StoryWindowPoint()
        {
            CloseModal();ReturnToCorridor();World.FocusPointForCapture("window");yield return new WaitForSecondsRealtime(.15f);Physics.SyncTransforms();var point=World.PickPoint(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f)));
            if(!StoryWindowCheck(point!=null&&point.Id=="window","real corridor ray reaches courtyard window"))yield break;SelectObject(point.Id);yield return null;
            for(int i=0;modalKind=="guide"&&i<4;i++){yield return new WaitForSecondsRealtime(.2f);var b=CaptureButton("Guide close")??CaptureButton("Guide continue");if(!StoryWindowCheck(b!=null&&CaptureClick(b.gameObject),"actual window introduction"))yield break;yield return null;}
            yield return new WaitForSecondsRealtime(.45f);StoryWindowCheck(modalKind=="exterior"&&exteriorScene!=null&&exteriorScene.ViewId=="window"&&modalUI.GetComponentInChildren<WindowSashGraphic>()!=null,"original moving exterior and physical sash remain active");
        }
        IEnumerator StoryWindowMap()
        {CloseModal();ReturnToCorridor();World.FocusPointForCapture("map");yield return new WaitForSecondsRealtime(.15f);SelectObject("map");yield return null;StoryWindowCheck(modalKind=="mainline","original map point opens author choices");}
        GameModel StoryWindowControl(string save,string name)
        {var m=new GameModel(Model.Content,Path.Combine(storyWindowDirectory,"isolated-profile","control-"+name));m.NewGame();if(!StoryWindowCheck(m.LoadGame(save),"legacy control loads "+name))return null;Map(Get(m.State,"flags"))["story_window_flow"]=false;return m;}
        IEnumerator CaptureStoryWindow(string directory)
        {
            storyWindowDirectory=directory;storyWindowFailed=false;storyWindowFrames=0;Directory.CreateDirectory(directory);var stack=new Stack<IEnumerator>();stack.Push(StoryWindowSteps());
            while(stack.Count>0&&!storyWindowFailed){bool next=false;object value=null;Exception error=null;try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){StoryWindowCheck(false,error.ToString());yield break;}if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        }
        IEnumerator StoryWindowSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyWindowWidth"),hi=Array.IndexOf(args,"-storyWindowHeight");if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=w;if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=h;
            if(!StoryWindowCheck(Array.IndexOf(args,"-captureDir")>=0,"isolated capture profile required"))yield break;GamePreferences.SetCaptureFloat("image_shake",.25f);Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            MainlinePresentationFixture.Opening(Model);MainlinePresentationFixture.Work(Model,"upper_route");Model.Content["events"]=new List<object>();Model.Content["horror"]=AfterTheKnock.C.Obj("enabled",false);
            var f=Map(Get(Model.State,"flags"));foreach(string key in new[]{"story_radio_flow","story_alarm_flow","story_record_flow","story_temperature_flow","story_mirror_flow","story_rats_flow"})f[key]=false;f["story_window_flow"]=true;f["story_item_flow"]=true;EventSystem.Weather(Model.State,Model.Content);TimeCycleSystem.Forecast(Model.State,Model.Content);BeginGame();
            var upper=AfterTheKnock.C.Obj("stage","upper_route","action","map_upper_route","room","map");yield return StoryWindowMap();if(!StoryWindowBlocked("mainline_action",upper)||!StoryWindowClick("Mainline action: upper_route:map_upper_route"))yield break;yield return null;
            if(!StoryWindowCheck(modalKind=="story_window_guide"&&mapInspectionMechanism==null,"window guide precedes physical map without starting or committing it"))yield break;yield return StoryWindowFrame("window_upper_guide");
            yield return StoryWindowPoint();if(storyWindowFailed)yield break;string free=StoryAlarmEconomy(Model);
            if(!StoryWindowCheck(!Bool(Model.WindowObservationSnapshot(),"has_observation")&&Bool(Model.WindowObservationSnapshot(),"window_closed"),"opening closed scene does not produce knowledge"))yield break;yield return StoryWindowFrame("window_unobserved_closed");
            var sash=modalUI.GetComponentInChildren<WindowSashGraphic>();if(!StoryWindowClick("Window latch"))yield break;yield return new WaitForSecondsRealtime(.18f);
            if(!StoryWindowCheck(sash.OpenAmount>.01f&&sash.OpenAmount<.99f&&!Bool(Model.WindowObservationSnapshot(),"has_observation"),"actual opening animation neither records nor finishes observation"))yield break;
            yield return new WaitForSecondsRealtime(.4f);if(!StoryWindowCheck(!sash.Closed&&sash.OpenAmount>.999f,"existing sash fully opens"))yield break;yield return StoryWindowFrame("window_unobserved_open");
            if(!StoryWindowObserveClick())yield break;yield return null;
            var observed=Model.WindowObservationSnapshot();if(!StoryWindowCheck(Bool(observed,"fresh")&&Str(observed,"sky")==Str(Map(Get(Model.State,"weather")),"window")&&Str(observed,"yard")==Str(Model.ExteriorSnapshot("window"),"description")&&StoryAlarmEconomy(Model)==free&&!Bool(Map(Get(Model.State,"flags")),"mainline_upper_route_available"),"single free original action records actual sky and near yard without an outing"))yield break;yield return StoryWindowFrame("window_observed_open");
            string history=Str(observed,"text");sash=modalUI.GetComponentInChildren<WindowSashGraphic>();if(!StoryWindowClick("Window latch"))yield break;yield return new WaitForSecondsRealtime(.55f);
            if(!StoryWindowCheck(sash.Closed&&sash.OpenAmount<.001f&&Bool(Model.WindowObservationSnapshot(),"fresh")&&Str(Model.WindowObservationSnapshot(),"text")==history,"closing actual sash preserves historical observation and current freshness"))yield break;yield return StoryWindowFrame("window_observed_closed");
            CloseModal();string observedSave=StoryWindowSave("window-upper-observed");if(!StoryWindowCheck(Model.SaveGame(observedSave)&&Model.LoadGame(observedSave),"observation and current closed sash roundtrip save/load"))yield break;yield return StoryWindowPoint();
            if(!StoryWindowCheck(Bool(Model.WindowObservationSnapshot(),"fresh")&&Str(Model.WindowObservationSnapshot(),"text")==history&&modalUI.GetComponentInChildren<WindowSashGraphic>().Closed,"reloaded observation retains history and actual closed scene"))yield break;yield return StoryWindowFrame("window_reloaded");
            yield return StoryWindowMap();if(!StoryWindowClick("Mainline action: upper_route:map_upper_route"))yield break;yield return new WaitForSecondsRealtime(.2f);
            if(!StoryWindowCheck(storyMapContext&&mapInspectionMechanism!=null&&MapPointerMove("clip",1),"fresh window observation reaches original physical early map clip"))yield break;yield return new WaitForSecondsRealtime(.25f);
            if(!StoryWindowCheck(MapPointerMove("first",1),"real first fold opens"))yield break;yield return new WaitForSecondsRealtime(.25f);if(!StoryWindowCheck(MapPointerMove("second",1),"real second fold opens"))yield break;yield return new WaitForSecondsRealtime(.25f);
            if(!StoryWindowCheck(MapPointerSelect("upper_trail"),"actual marker identifies upper trail"))yield break;yield return new WaitForSecondsRealtime(.2f);if(!StoryWindowCheck(MapPointerSelect("unchecked_supports")&&StoryItemSystem.Ready(Model.State,"map"),"actual marker separately identifies unverified supports"))yield break;yield return null;yield return StoryWindowFrame("window_map_ready");
            string mapReady=StoryWindowSave("window-map-ready");if(!StoryWindowCheck(Model.SaveGame(mapReady),"physical map saves at original price boundary"))yield break;var upperControl=StoryWindowControl(mapReady,"upper");if(upperControl==null||!StoryWindowCheck(upperControl.Perform("mainline_action",upper).Ok,"legacy physical upper route commits original cost"))yield break;
            if(!StoryWindowClick("Story item finish: map"))yield break;yield return null;
            if(!StoryWindowCheck(Str(Model.MainlineSnapshot(),"id")=="delayed_departure"&&StoryAlarmEconomy(Model)==StoryAlarmEconomy(upperControl)&&Bool(Map(Get(Model.State,"flags")),"mainline_upper_route_available"),"actual map commitment retains twenty-five minutes and original full economy"))yield break;yield return StoryWindowFrame("window_upper_result");
            CloseModal();string upperDone=StoryWindowSave("window-upper-done");if(!StoryWindowCheck(Model.SaveGame(upperDone),"completed upper route saves"))yield break;
            // The next authored night is the checkpoint; both independent decisions below are actual UI.
            Model.State["day"]=3;Model.State["minute"]=1230;f=Map(Get(Model.State,"flags"));f["cycle_phase"]="night";f["energy_day"]=3;f["energy"]=10d;EventSystem.Weather(Model.State,Model.Content);
            yield return StoryWindowMap();var choices=List(Get(Model.MainlineSnapshot(),"actions")).Select(Map).Select(a=>Str(a,"id")).ToArray();if(!StoryWindowCheck(choices.SequenceEqual(new[]{"delay_for_house","delay_without_confession"}),"both authored stay and go choices remain"))yield break;
            foreach(string choice in choices)if(!StoryWindowBlocked("mainline_action",AfterTheKnock.C.Obj("stage","delayed_departure","action",choice,"room","map")))yield break;
            if(!StoryWindowClick("Mainline action: delayed_departure:delay_without_confession"))yield break;yield return null;yield return StoryWindowFrame("window_route_guide");yield return StoryWindowPoint();free=StoryAlarmEconomy(Model);if(!StoryWindowObserveClick())yield break;yield return null;
            if(!StoryWindowCheck(Bool(Model.WindowObservationSnapshot(),"ready")&&StoryAlarmEconomy(Model)==free&&Str(Model.MainlineSnapshot(),"id")=="delayed_departure","single current-night observation is free and preserves both choices"))yield break;yield return StoryWindowFrame("window_route_ready");
            CloseModal();string routeReady=StoryWindowSave("window-route-ready");if(!StoryWindowCheck(Model.SaveGame(routeReady),"same route decision boundary saves"))yield break;
            foreach(string choice in choices)
            {
                CloseModal();if(!StoryWindowCheck(Model.LoadGame(routeReady),"restore route boundary "+choice))yield break;var control=StoryWindowControl(routeReady,choice);if(control==null||!StoryWindowCheck(control.Perform("mainline_action",AfterTheKnock.C.Obj("stage","delayed_departure","action",choice,"room","map")).Ok,"original route control commits "+choice))yield break;
                yield return StoryWindowMap();if(!StoryWindowClick("Mainline action: delayed_departure:"+choice))yield break;yield return DrivePhysicalMainlineCapture();yield return null;
                var actual=Map(Get(Model.State,"flags"));var old=Map(Get(control.State,"flags"));if(!StoryWindowCheck(StoryAlarmEconomy(Model)==StoryAlarmEconomy(control)&&new[]{"mainline_departure_delayed","mainline_hero_self_preservation","mainline_route_rehearsed"}.All(k=>Bool(actual,k)==Bool(old,k)),"actual original route decision preserves all economy and flags: "+choice))yield break;
                if(!StoryWindowCheck(Model.SaveGame(StoryWindowSave("window-branch-"+choice)),"route branch saves"))yield break;yield return StoryWindowFrame(choice=="delay_for_house"?"window_original_stay":"window_original_go");
            }
            // A real timed garden transition changes the nearby evidence while weather remains identical.
            CloseModal();if(!StoryWindowCheck(Model.LoadGame(routeReady),"restore before garden observation checkpoint"))yield break;Model.State["day"]=2;Model.State["minute"]=950;f=Map(Get(Model.State,"flags"));f["cycle_phase"]="morning";EventSystem.Weather(Model.State,Model.Content);yield return StoryWindowPoint();if(!StoryWindowObserveClick())yield break;yield return null;
            history=Str(Model.WindowObservationSnapshot(),"text");string weather=Json.Stringify(Get(Model.State,"weather"));string garden=Str(Model.ExteriorSnapshot("window"),"event_id");Model.State["minute"]=970;
            yield return StoryWindowPoint();if(!StoryWindowCheck(weather==Json.Stringify(Get(Model.State,"weather"))&&garden!=Str(Model.ExteriorSnapshot("window"),"event_id")&&!Bool(Model.WindowObservationSnapshot(),"fresh")&&Str(Model.WindowObservationSnapshot(),"text")==history,"real garden change invalidates knowledge independently of weather danger"))yield break;yield return StoryWindowFrame("window_garden_stale");
            if(!StoryWindowObserveClick())yield break;yield return null;history=Str(Model.WindowObservationSnapshot(),"text");Map(Get(Model.State,"weather"))["window"]=Str(Map(Get(Model.State,"weather")),"window")+" По ближнему краю стекла тянется новая полоса тумана.";
            yield return StoryWindowPoint();if(!StoryWindowCheck(!Bool(Model.WindowObservationSnapshot(),"fresh")&&Str(Model.WindowObservationSnapshot(),"text")==history,"changed sky words invalidate observation without changing binary danger"))yield break;yield return StoryWindowFrame("window_weather_stale");
            EventSystem.Weather(Model.State,Model.Content);if(!StoryWindowObserveClick())yield break;yield return null;history=Str(Model.WindowObservationSnapshot(),"text");Model.State["day"]=3;
            yield return StoryWindowPoint();if(!StoryWindowCheck(!Bool(Model.WindowObservationSnapshot(),"fresh")&&Str(Model.WindowObservationSnapshot(),"text")==history,"new day keeps prior history but requires a fresh observation"))yield break;yield return StoryWindowFrame("window_day_stale");
            CloseModal();if(!StoryWindowCheck(Model.LoadGame(observedSave),"restore ordinary legacy window"))yield break;Map(Get(Model.State,"flags"))["story_window_flow"]=false;yield return StoryWindowPoint();
            if(!StoryWindowCheck(CaptureButton("Story window return to map")==null&&CaptureButton("Choice: Открыть журнал")!=null&&CaptureButton("Window latch")!=null,"legacy window retains ordinary journal, observation and sash"))yield break;free=StoryAlarmEconomy(Model);if(!StoryWindowObserveClick())yield break;yield return null;if(!StoryWindowCheck(StoryAlarmEconomy(Model)==free,"legacy manual observation still costs no game time"))yield break;yield return StoryWindowFrame("window_legacy");
            File.WriteAllText(Path.Combine(storyWindowDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",storyWindowFrames,"width",Screen.width,"height",Screen.height,"actualWindow",true,"isolatedProfile",true,"observationReload",true,"physicalMap",true,"originalAlternatives",2,"legacyEquivalent",true,"gardenStaleness",true,"weatherStaleness",true,"dayStaleness",true,"bothSashPositions",true,"legacyOrdinary",true,"noAutoCommit",true)));
            Debug.Log("STORY_WINDOW_PLAYER_OK: real exterior and sash, explicit free observation and save/load, physical upper map with original price, both saved route choices, garden/sky/day staleness and ordinary legacy window");Application.Quit();
        }
    }
}
