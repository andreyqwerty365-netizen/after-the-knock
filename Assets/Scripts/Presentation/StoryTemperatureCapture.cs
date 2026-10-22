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
        string temperatureCaptureDirectory;bool temperatureCaptureFailed;int temperatureCaptureFrames;
        bool TemperatureCheck(bool ok,string message)
        {
            if(ok)return true;if(temperatureCaptureFailed)return false;temperatureCaptureFailed=true;
            File.WriteAllText(Path.Combine(temperatureCaptureDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"snapshot",Model.TemperatureSnapshot(),"modal",modalKind,"buttons",GetComponentsInChildren<Button>().Select(b=>(object)b.name).ToList())));
            CaptureBasementFrame(Path.Combine(temperatureCaptureDirectory,"failure.png"));Debug.LogError("STORY_TEMPERATURE_FAILED: "+message);Application.Quit(1);return false;
        }
        bool TemperatureClick(string name)
        {var button=CaptureButton(name);return TemperatureCheck(button!=null&&button.IsInteractable()&&CaptureClick(button.gameObject),"real pointer clicks "+name);}
        string TemperatureSave(string name)=>Path.Combine(temperatureCaptureDirectory,"isolated-profile",name+".json");
        bool TemperatureBlocked(string action,Dictionary<string,object> p=null)
        {string before=Json.Stringify(Model.State);var result=Model.Perform(action,p);return TemperatureCheck(!result.Ok&&before==Json.Stringify(Model.State),"unprepared action rejected atomically: "+action);}
        IEnumerator TemperatureFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.2f);Canvas.ForceUpdateCanvases();
            if(modalKind=="story_temperature")
            {
                var thermometer=World.Thermometer;
                if(!TemperatureCheck(thermometer!=null&&Mathf.Abs(thermometer.Temperature-Float(Map(Get(Model.State,"weather")),"temperature"))<.001f,"physical Meshy thermometer follows current weather"))yield break;
                var bottom=World.Eye.WorldToViewportPoint(thermometer.transform.TransformPoint(new Vector3(0,0,.02f)));
                var top=World.Eye.WorldToViewportPoint(thermometer.transform.TransformPoint(new Vector3(0,.43f,.02f)));
                if(!TemperatureCheck(bottom.z>0&&bottom.x>.05f&&top.x<.48f&&bottom.y>0&&top.y<1&&top.y-bottom.y>.5f,"full physical thermometer stays visible beside reading controls"))yield break;
            }
            foreach(var button in modalUI==null?new Button[0]:modalUI.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Story temperature ",StringComparison.Ordinal)).ToArray())
            {
                var rt=button.GetComponent<RectTransform>();var corners=new Vector3[4];rt.GetWorldCorners(corners);
                if(!TemperatureCheck(corners.All(c=>c.x>=-1&&c.x<=Screen.width+1&&c.y>=-1&&c.y<=Screen.height+1),"thermometer action fits actual viewport: "+button.name))yield break;
            }
            string path=Path.Combine(temperatureCaptureDirectory,name+".png");CaptureBasementFrame(path);var t=new Texture2D(2,2);bool ok=t.LoadImage(File.ReadAllBytes(path))&&t.width==Screen.width&&t.height==Screen.height;
            if(ok&&modalKind=="story_temperature")
            {
                var bulb=World.Thermometer.GetComponentsInChildren<Transform>().First(p=>p.name=="ThermometerBulb");var pixel=World.Eye.WorldToScreenPoint(bulb.position);int red=0;
                for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++){var c=t.GetPixel(Mathf.Clamp((int)pixel.x+x,0,t.width-1),Mathf.Clamp((int)pixel.y+y,0,t.height-1));if(c.r>c.g*1.3f&&c.r>c.b*1.3f&&c.r>.15f)red++;}
                if(red==0)
                {
                    var renderers=World.Thermometer.GetComponentsInChildren<Renderer>();
                    File.WriteAllText(Path.Combine(temperatureCaptureDirectory,"render-diagnostic.json"),Json.Stringify(renderers.Select(r=>(object)AfterTheKnock.C.Obj("name",r.name,"material",r.sharedMaterial.name,"shader",r.sharedMaterial.shader.name,"keywords",string.Join(",",r.sharedMaterial.shaderKeywords),"color",r.sharedMaterial.color.ToString("F3"),"position",r.transform.position.ToString("F4"),"bounds",r.bounds.ToString("F4"))).ToList()));
                    foreach(var renderer in renderers)if(renderer.name.StartsWith("Glass",StringComparison.Ordinal))renderer.enabled=false;
                    CaptureBasementFrame(Path.Combine(temperatureCaptureDirectory,"diagnostic-without-glass.png"));
                    foreach(var renderer in renderers)if(renderer.name=="ThermometerBody")renderer.enabled=false;
                    CaptureBasementFrame(Path.Combine(temperatureCaptureDirectory,"diagnostic-liquid-only.png"));
                    foreach(var renderer in renderers)renderer.enabled=true;
                }
                ok=TemperatureCheck(red>0,"red liquid is visible through glass in actual Player pixels");
            }
            Destroy(t);
            if(TemperatureCheck(ok,"fresh Player frame "+name)){temperatureCaptureFrames++;Debug.Log("STORY_TEMPERATURE_FRAME_OK: "+name);}
        }
        IEnumerator TemperatureOpen(Func<bool,string,bool> check=null)
        {
            Func<bool,string,bool> need=check??((ok,message)=>TemperatureCheck(ok,message));
            CloseModal();ReturnToCorridor();World.FocusPointForCapture("thermometer");yield return new WaitForSecondsRealtime(.18f);Physics.SyncTransforms();
            var point=World.PickPoint(World.Eye.ViewportPointToRay(new Vector3(.5f,.5f)));
            if(!need(point!=null&&point.Id=="thermometer","actual first-person ray reaches thermometer"))yield break;
            SelectObject(point.Id);yield return null;
            for(int i=0;modalKind=="guide"&&i<4;i++){yield return new WaitForSecondsRealtime(.2f);var b=CaptureButton("Guide close")??CaptureButton("Guide continue");if(!need(b!=null&&CaptureClick(b.gameObject),"read actual thermometer introduction"))yield break;yield return null;}
            yield return new WaitForSecondsRealtime(.12f);need(modalKind=="story_temperature","actual wall thermometer opens its reading controls");
        }
        IEnumerator TemperatureWindow(Func<bool,string,bool> check=null)
        {
            Func<bool,string,bool> need=check??((ok,message)=>TemperatureCheck(ok,message));
            if(!need(CaptureButton("Story temperature window")!=null&&CaptureClick(CaptureButton("Story temperature window").gameObject),"thermometer guides toward real window"))yield break;
            for(int i=0;modalKind=="guide"&&i<4;i++){yield return new WaitForSecondsRealtime(.2f);var b=CaptureButton("Guide close")??CaptureButton("Guide continue");if(!need(b!=null&&CaptureClick(b.gameObject),"read actual window introduction"))yield break;yield return null;}
            yield return new WaitForSecondsRealtime(.4f);
            // Guiding never takes the observation; the exterior's original action does.
            if(!need(modalKind=="exterior"&&FocusId=="window","actual exterior view opens"))yield break;
            var inspect=GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name.StartsWith("Choice: Осмотреть двор",StringComparison.Ordinal));
            if(!need(inspect!=null&&CaptureClick(inspect.gameObject),"actual exterior inspection confirms weather evidence"))yield break;yield return null;
        }
        IEnumerator TemperatureReadAndCompare(Func<bool,string,bool> check=null)
        {
            Func<bool,string,bool> need=check??((ok,message)=>{if(!ok)throw new InvalidOperationException(message);return ok;});
            if(!StoryTemperatureSystem.Enabled(Model.State)||Bool(Model.TemperatureSnapshot(),"ready"))yield break;
            yield return TemperatureOpen(need);var read=CaptureButton("Story temperature read");if(!need(read!=null&&CaptureClick(read.gameObject),"actual thermometer read confirms measured temperature"))yield break;yield return null;
            if(!Bool(Model.TemperatureSnapshot(),"has_window")){yield return TemperatureWindow(need);yield return TemperatureOpen(need);}
            var compare=CaptureButton("Story temperature compare");if(!need(compare!=null&&compare.interactable&&CaptureClick(compare.gameObject),"actual thermometer comparison uses fresh exterior evidence"))yield break;yield return null;
            if(!need(Bool(Model.TemperatureSnapshot(),"ready"),"temperature comparison is ready"))yield break;CloseModal();yield return null;
        }
        IEnumerator CaptureStoryTemperature(string directory)
        {
            temperatureCaptureDirectory=directory;temperatureCaptureFailed=false;temperatureCaptureFrames=0;Directory.CreateDirectory(directory);
            var stack=new Stack<IEnumerator>();stack.Push(StoryTemperatureSteps());
            while(stack.Count>0&&!temperatureCaptureFailed){bool next=false;object value=null;Exception error=null;try{next=stack.Peek().MoveNext();if(next)value=stack.Peek().Current;}catch(Exception e){error=e;}if(error!=null){TemperatureCheck(false,error.ToString());yield break;}if(!next){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;}
        }
        IEnumerator StoryTemperatureSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyTemperatureWidth"),hi=Array.IndexOf(args,"-storyTemperatureHeight");
            if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=w;if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=h;
            if(!TemperatureCheck(Array.IndexOf(args,"-captureDir")>=0,"isolated profile required"))yield break;Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            MainlinePresentationFixture.Opening(Model);Model.Content["events"]=new List<object>();Model.Content["horror"]=AfterTheKnock.C.Obj("enabled",false);
            var f=Map(Get(Model.State,"flags"));f["story_temperature_flow"]=true;f["opening_complete"]=false;f["cycle_phase"]="evening";f["opening_vera"]=true;f["opening_radio"]=true;f["opening_sky"]=true;
            f["mainline_enabled"]=true;f["night_preparation_flow"]=false;f["story_alarm_flow"]=false;f["opening_ration"]=true;f["window_closed"]=true;f["neighbor_closed"]=true;
            f["opening_prepared"]=true;f["opening_player_watch"]=false;Model.State["day"]=1;Model.State["minute"]=1000;Model.State["visitor"]="";Model.State["pending_event"]=AfterTheKnock.C.Obj();Model.State["tasks"]=new List<object>();
            EventSystem.Weather(Model.State,Model.Content);BeginGame();string economy=StoryAlarmEconomy(Model);yield return TemperatureOpen();if(temperatureCaptureFailed)yield break;
            if(!TemperatureCheck(!Bool(Model.TemperatureSnapshot(),"has_reading"),"opening the wall thermometer does not silently measure")||!TemperatureBlocked("read_book"))yield break;yield return TemperatureFrame("temperature_night_brief");
            if(!TemperatureClick("Story temperature read"))yield break;yield return null;
            if(!TemperatureCheck(Bool(Model.TemperatureSnapshot(),"fresh")&&!Bool(Model.TemperatureSnapshot(),"ready")&&StoryAlarmEconomy(Model)==economy,"reading is exact and free but comparison still needed"))yield break;yield return TemperatureFrame("temperature_night_read");
            CloseModal();string partial=TemperatureSave("temperature-partial");if(!TemperatureCheck(Model.SaveGame(partial)&&Model.LoadGame(partial),"partial reading roundtrips real save/load"))yield break;yield return TemperatureOpen();
            if(!TemperatureCheck(Bool(Model.TemperatureSnapshot(),"fresh")&&!Bool(Model.TemperatureSnapshot(),"ready"),"reloaded reading retains evidence without certification"))yield break;yield return TemperatureFrame("temperature_night_reloaded");
            if(!TemperatureBlocked("story_temperature_compare",AfterTheKnock.C.Obj("source","thermometer")))yield break;
            yield return TemperatureWindow();if(temperatureCaptureFailed)yield break;yield return TemperatureFrame("temperature_night_window");yield return TemperatureOpen();
            if(!TemperatureClick("Story temperature compare"))yield break;yield return null;
            if(!TemperatureCheck(Bool(Model.TemperatureSnapshot(),"ready")&&StoryAlarmEconomy(Model)==economy,"real comparison is free and does not start night automatically"))yield break;yield return TemperatureFrame("temperature_night_ready");
            string nightReady=TemperatureSave("temperature-night-ready");CloseModal();if(!TemperatureCheck(Model.SaveGame(nightReady),"first-night ready snapshot saves"))yield break;
            // Only travel to the next authored episode is a checkpoint. Both decisions use real UI.
            MainlinePresentationFixture.Opening(Model);MainlinePresentationFixture.Host(Model,"host_first");f=Map(Get(Model.State,"flags"));f["story_temperature_flow"]=true;f["story_alarm_flow"]=false;f["mainline_host_waiting"]=false;f["mainline_host_deferred"]=false;f["cycle_phase"]="night";
            Map(Get(Model.State,"mainline_state"))["stage"]="delayed_departure";Model.State["day"]=3;Model.State["minute"]=1230;Model.State["visitor"]="";Model.State["pending_event"]=AfterTheKnock.C.Obj();Model.State["tasks"]=new List<object>();Model.State["mainline_work_state"]=AfterTheKnock.C.Obj();EventSystem.Weather(Model.State,Model.Content);
            yield return TemperatureMap();var choices=List(Get(Model.MainlineSnapshot(),"actions")).Select(Map).Select(a=>Str(a,"id")).ToArray();
            if(!TemperatureCheck(choices.SequenceEqual(new[]{"delay_for_house","delay_without_confession"}),"both authored route alternatives remain"))yield break;
            foreach(string branch in choices)if(!TemperatureBlocked("mainline_action",AfterTheKnock.C.Obj("stage","delayed_departure","action",branch,"room","map")))yield break;
            if(!TemperatureClick("Mainline action: delayed_departure:delay_without_confession"))yield break;yield return null;yield return TemperatureFrame("temperature_route_guidance");
            yield return TemperatureOpen();if(!TemperatureCheck(!Bool(Model.TemperatureSnapshot(),"ready"),"new night needs its own fresh comparison"))yield break;yield return TemperatureFrame("temperature_route_unread");
            yield return TemperatureReadAndCompare(TemperatureCheck);if(temperatureCaptureFailed)yield break;yield return TemperatureOpen();yield return TemperatureFrame("temperature_route_ready");
            CloseModal();string routeReady=TemperatureSave("temperature-route-ready");if(!TemperatureCheck(Model.SaveGame(routeReady),"common ready route decision saves"))yield break;
            foreach(string branch in choices)
            {
                CloseModal();if(!TemperatureCheck(Model.LoadGame(routeReady),"reload same route boundary "+branch))yield break;
                var control=new GameModel(Model.Content,Path.Combine(temperatureCaptureDirectory,"isolated-profile","control-"+branch));control.NewGame();if(!TemperatureCheck(control.LoadGame(routeReady),"legacy route control reloads"))yield break;Map(Get(control.State,"flags"))["story_temperature_flow"]=false;
                var p=AfterTheKnock.C.Obj("stage","delayed_departure","action",branch,"room","map");if(!TemperatureCheck(control.Perform("mainline_action",p).Ok,"legacy route decision commits "+branch))yield break;
                yield return TemperatureMap();if(!TemperatureClick("Mainline action: delayed_departure:"+branch))yield break;yield return DrivePhysicalMainlineCapture();yield return null;
                var actual=Map(Get(Model.State,"flags"));var old=Map(Get(control.State,"flags"));
                if(!TemperatureCheck(Str(Model.MainlineSnapshot(),"id")=="host_first"&&StoryAlarmEconomy(Model)==StoryAlarmEconomy(control)&&new[]{"mainline_departure_delayed","mainline_hero_self_preservation","mainline_route_rehearsed"}.All(k=>Bool(actual,k)==Bool(old,k)),"actual original choice preserves full economy and flags "+branch))yield break;
                if(!TemperatureCheck(Model.SaveGame(TemperatureSave("temperature-branch-"+branch)),"branch save "+branch))yield break;yield return TemperatureFrame(branch=="delay_for_house"?"temperature_original_stay":"temperature_original_go");
            }
            CloseModal();if(!TemperatureCheck(Model.LoadGame(routeReady),"reload route snapshot for weather ageing"))yield break;Model.State["day"]=5;Model.State["minute"]=1200;EventSystem.Weather(Model.State,Model.Content);yield return TemperatureOpen();
            if(!TemperatureCheck(!Bool(Model.TemperatureSnapshot(),"fresh")&&!Bool(Model.TemperatureSnapshot(),"ready"),"old temperature cannot certify later storm"))yield break;yield return TemperatureFrame("temperature_weather_changed");
            yield return TemperatureReadAndCompare(TemperatureCheck);if(temperatureCaptureFailed)yield break;
            if(!TemperatureCheck(Bool(Model.TemperatureSnapshot(),"ready")&&Bool(Map(Get(Model.State,"weather")),"danger"),"comparison records dangerous weather without declaring safe passage"))yield break;
            // Recreate the first rain check with an open sash; the prior closed-window inspection already consumed this night's one-shot.
            Map(Get(Model.State,"flags")).Remove("cycle_rain_done_5");double house=Float(Map(Get(Model.State,"flags")),"house_condition");Model.Perform("window_open",AfterTheKnock.C.Obj("view","window"));Model.Perform("clock");
            if(!TemperatureCheck(Float(Map(Get(Model.State,"flags")),"house_condition")<house,"opening window under observed acid rain keeps original damage"))yield break;
            CloseModal();if(!TemperatureCheck(Model.LoadGame(routeReady),"reload for ordinary legacy thermometer"))yield break;Map(Get(Model.State,"flags"))["story_temperature_flow"]=false;Model.Perform("thermometer");yield return TemperatureOpenLegacy();yield return TemperatureFrame("temperature_legacy");
            File.WriteAllText(Path.Combine(temperatureCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",temperatureCaptureFrames,"width",Screen.width,"height",Screen.height,"actualThermometer",true,"isolatedProfile",true,"partialReloads",1,"originalAlternatives",2,"legacyEquivalent",true,"weatherStaleness",true,"windowDamage",true,"noAutoCommit",true)));
            Debug.Log("STORY_TEMPERATURE_PLAYER_OK: actual reading and exterior comparison, partial reload, first-night guidance, both original route decisions, stale later weather, rain danger and legacy thermometer");Application.Quit();
        }
        IEnumerator TemperatureMap()
        {CloseModal();ReturnToCorridor();World.FocusPointForCapture("map");yield return new WaitForSecondsRealtime(.2f);SelectObject("map");yield return new WaitForSecondsRealtime(.2f);TemperatureCheck(modalKind=="mainline","actual map exposes original route alternatives");}
        IEnumerator TemperatureOpenLegacy()
        {CloseModal();ReturnToCorridor();World.FocusPointForCapture("thermometer");SelectObject("thermometer");yield return null;TemperatureCheck(modalKind=="object"&&CaptureButton("Choice: Снять показание")!=null,"legacy ordinary thermometer still has original heading and action");}
    }
}
