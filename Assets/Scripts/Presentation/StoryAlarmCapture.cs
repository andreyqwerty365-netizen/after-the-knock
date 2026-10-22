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
        string storyAlarmDirectory;bool storyAlarmFailed;int storyAlarmFrames;
        bool StoryAlarmCheck(bool ok,string message)
        {
            if(ok)return true;if(storyAlarmFailed)return false;storyAlarmFailed=true;
            File.WriteAllText(Path.Combine(storyAlarmDirectory,"failure.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message,"state",Model.State,"clock",Model.AlarmClockSnapshot())));
            CaptureBasementFrame(Path.Combine(storyAlarmDirectory,"failure.png"));Debug.LogError("STORY_ALARM_FAILED: "+message);Application.Quit(1);return false;
        }
        bool StoryAlarmClick(string name)
        {var b=CaptureButton(name);return StoryAlarmCheck(b!=null&&b.IsInteractable()&&CaptureClick(b.gameObject),"actual pointer clicks "+name);}
        string StoryAlarmEconomy(GameModel m)=>StoryRadioEconomy(m)+"/"+Json.Stringify(AfterTheKnock.C.Obj("sanity",Get(m.State,"sanity"),"generator",Get(m.State,"generator"),"tasks",Get(m.State,"tasks")));
        string StoryAlarmSave(string name)=>Path.Combine(storyAlarmDirectory,"isolated-profile",name+".json");
        GameModel StoryAlarmControl(string save,string name)
        {
            var m=new GameModel(Model.Content,Path.Combine(storyAlarmDirectory,"isolated-profile","control-"+name));m.NewGame();
            if(!StoryAlarmCheck(m.LoadGame(save),"legacy control loads "+name))return null;Map(Get(m.State,"flags"))["story_alarm_flow"]=false;return m;
        }
        IEnumerator StoryAlarmFrame(string name)
        {
            yield return new WaitForSecondsRealtime(.2f);Canvas.ForceUpdateCanvases();string path=Path.Combine(storyAlarmDirectory,name+".png");CaptureBasementFrame(path);
            var t=new Texture2D(2,2);bool ok=t.LoadImage(File.ReadAllBytes(path))&&t.width==Screen.width&&t.height==Screen.height;Destroy(t);
            if(StoryAlarmCheck(ok,"fresh Player frame "+name)){storyAlarmFrames++;Debug.Log("STORY_ALARM_FRAME_OK: "+name);}
        }
        bool StoryAlarmBlocked(string action,Dictionary<string,object> p=null)
        {string before=Json.Stringify(Model.State);var r=Model.Perform(action,p);return StoryAlarmCheck(!r.Ok&&before==Json.Stringify(Model.State),"unprepared "+action+" rejected atomically");}
        bool StoryAlarmOpen()
        {
            OpenRoom("bedroom");var target=roomStage?.ObjectTarget("Будильник");
            if(!StoryAlarmCheck(target!=null&&target.Activate!=null,"bedroom has an actual clock target"))return false;target.Click();return StoryAlarmCheck(activeAlarmClock!=null,"actual bedroom clock opens its physical controls");
        }
        IEnumerator StoryAlarmPrepare(string target,string prefix)
        {
            string before=StoryAlarmEconomy(Model);int start=Int(Model.State,"minute");
            if(!StoryAlarmOpen())yield break;yield return ClockSettle();yield return StoryAlarmFrame(prefix+"_brief");
            if(!StoryAlarmCheck(ClockPointerMove("turn",1),"turn actual clock to rear"))yield break;yield return ClockSettle();
            if(!StoryAlarmCheck(ClockPointerMove("wind",.35f),"partial winding through real rear key"))yield break;yield return ClockSettle();
            yield return StoryAlarmFrame(prefix+"_partial");float wind=Float(Model.AlarmClockSnapshot(),"wind");CloseModal();
            string partial=StoryAlarmSave(prefix+"-partial");if(!StoryAlarmCheck(Model.SaveGame(partial)&&Model.LoadGame(partial),"partial clock saves and reloads "+target))yield break;
            if(!StoryAlarmOpen())yield break;yield return ClockSettle();if(!StoryAlarmCheck(Mathf.Abs(Float(Model.AlarmClockSnapshot(),"wind")-wind)<.00001f,"reopening preserves partial spring"))yield break;
            yield return StoryAlarmFrame(prefix+"_reloaded");if(!StoryAlarmCheck(ClockPointerMove("turn",1),"rear remains accessible after reload"))yield break;yield return ClockSettle();
            if(!StoryAlarmCheck(ClockPointerMove("wind",1),"finish winding with actual key"))yield break;yield return ClockSettle();
            float delta=Float(Model.AlarmClockSnapshot(),"target")-Float(Model.AlarmClockSnapshot(),"setting");if(!StoryAlarmCheck(ClockPointerMove("setting",delta),"set actual red hand for "+target))yield break;yield return ClockSettle();
            if(!StoryAlarmCheck(ClockPointerMove("turn",-1),"turn real clock to front"))yield break;yield return ClockSettle();
            if(!StoryAlarmCheck(ClockPointerMove("lever",1),"release real top lever for test"))yield break;float end=Time.realtimeSinceStartup+6;
            while(!Bool(Model.AlarmClockSnapshot(),"tested")&&Time.realtimeSinceStartup<end)yield return null;
            if(!StoryAlarmCheck(Bool(Model.AlarmClockSnapshot(),"tested")&&ClockPointerMove("lever",-1),"live hammer test finishes and lever returns"))yield break;yield return ClockSettle();
            if(!StoryAlarmCheck(StoryAlarmSystem.Ready(Model.State,target)&&StoryAlarmEconomy(Model)==before&&Int(Model.State,"minute")==start,"preparation is ready, free, and never sleeps automatically"))yield break;
            yield return StoryAlarmFrame(prefix+"_ready");if(!StoryAlarmCheck(Model.SaveGame(StoryAlarmSave(prefix+"-ready")),"armed clock checkpoint saves"))yield break;
            if(!StoryAlarmClick("Story alarm return to bed"))yield break;yield return null;
            StoryAlarmCheck(activeAlarmClock==null&&modalKind=="sleep"&&Int(Model.State,"minute")==start,"return button reaches the bed without automatically sleeping");
        }
        IEnumerator StoryAlarmPhysicalArm(string target,Func<bool,string,bool> check=null)
        {
            Func<bool,string,bool> need=check??((ok,message)=>{if(!ok)throw new InvalidOperationException(message);return ok;});
            if(!StoryAlarmSystem.Enabled(Model.State)||StoryAlarmSystem.Ready(Model.State,target))yield break;
            CloseModal();OpenRoom("bedroom");var roomClock=roomStage?.ObjectTarget("Будильник");if(!need(roomClock!=null&&roomClock.Activate!=null,"actual bedroom clock exists"))yield break;roomClock.Click();yield return ClockSettle();
            if(!need(activeAlarmClock!=null,"actual room clock opens"))yield break;
            if(AlarmClockSystem.Due(Model.State))
            {
                if(!need(ClockPointerMove("lever",-1),"stop previous due signal with physical lever"))yield break;yield return ClockSettle();CloseModal();OpenRoom("bedroom");roomStage.ObjectTarget("Будильник").Click();yield return ClockSettle();
            }
            string economy=StoryAlarmEconomy(Model);
            if(!need(ClockPointerMove("turn",1),"turn actual clock for winding"))yield break;yield return ClockSettle();
            if(!need(ClockPointerMove("wind",1),"wind actual spring"))yield break;yield return ClockSettle();
            float delta=Float(Model.AlarmClockSnapshot(),"target")-Float(Model.AlarmClockSnapshot(),"setting");if(!need(ClockPointerMove("setting",delta),"set actual wake-time hand"))yield break;yield return ClockSettle();
            if(!need(ClockPointerMove("turn",-1),"turn clock to signal lever"))yield break;yield return ClockSettle();if(!need(ClockPointerMove("lever",1),"release actual lever for bell test"))yield break;
            float end=Time.realtimeSinceStartup+6;while(!Bool(Model.AlarmClockSnapshot(),"tested")&&Time.realtimeSinceStartup<end)yield return null;
            if(!need(Bool(Model.AlarmClockSnapshot(),"tested")&&ClockPointerMove("lever",-1),"real elapsed bell test and returned lever arm clock"))yield break;yield return ClockSettle();
            if(!need(StoryAlarmSystem.Ready(Model.State,target)&&StoryAlarmEconomy(Model)==economy,"physical alarm is ready without time, energy, or resource cost"))yield break;CloseModal();
        }
        void StoryAlarmNightCheckpoint()
        {
            var f=Map(Get(Model.State,"flags"));f["cycle_phase"]="night";f["opening_visitor_resolved"]=true;f["lev_guide_admitted"]=true;f["first_night_generator_failed"]=true;f["first_night_generator_fixed"]=true;f["generator_started"]=true;f["generator_failed"]=false;
            Model.State["day"]=1;Model.State["minute"]=1220;Model.State["generator"]=100d;Model.State["visitor"]="";Model.State["pending_event"]=AfterTheKnock.C.Obj();Model.Content["events"]=new List<object>();
        }
        IEnumerator CaptureStoryAlarm(string dir)
        {
            storyAlarmDirectory=dir;storyAlarmFailed=false;storyAlarmFrames=0;Directory.CreateDirectory(dir);var stack=new Stack<IEnumerator>();stack.Push(StoryAlarmSteps());
            while(stack.Count>0&&!storyAlarmFailed)
            {
                bool more=false;object value=null;Exception error=null;try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){error=e;}
                if(error!=null){StoryAlarmCheck(false,error.ToString());yield break;}if(!more){stack.Pop();continue;}if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        IEnumerator StoryAlarmSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-storyAlarmWidth"),hi=Array.IndexOf(args,"-storyAlarmHeight");
            if(wi>=0&&wi+1<args.Length&&int.TryParse(args[wi+1],out int w))width=w;if(hi>=0&&hi+1<args.Length&&int.TryParse(args[hi+1],out int h))height=h;
            if(!StoryAlarmCheck(Array.IndexOf(args,"-captureDir")>=0,"isolated capture profile required"))yield break;Screen.SetResolution(width,height,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            Model.NewGame();Model.Content["events"]=new List<object>();Model.Content["horror"]=AfterTheKnock.C.Obj("enabled",false);Model.Perform("opening_start",AfterTheKnock.C.Obj("manual_cycle",true,"alarm_episodes",true));
            var f=Map(Get(Model.State,"flags"));foreach(string key in new[]{"opening_prologue_finished","opening_vera","opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported","opening_radio","opening_sky","window_closed","neighbor_closed","opening_ration"})f[key]=true;
            f["story_alarm_flow"]=true;f["night_preparation_flow"]=false;f["mainline_enabled"]=false;f["cycle_phase"]="evening";f["cycle_rain_forecast"]=false;Model.State["day"]=1;Model.State["minute"]=1000;Model.State["tasks"]=new List<object>();BeginGame();
            string watchBase=StoryAlarmSave("watch-base");if(!StoryAlarmCheck(Model.SaveGame(watchBase),"save common first-watch checkpoint"))yield break;
            foreach(string watch in new[]{"vera","player"})
            {
                CloseModal();if(!StoryAlarmCheck(Model.LoadGame(watchBase),"restore same watch decision checkpoint"))yield break;var control=StoryAlarmControl(watchBase,"watch-"+watch);if(control==null)yield break;
                if(!StoryAlarmCheck(control.Perform("opening_prepare",AfterTheKnock.C.Obj("watch",watch)).Ok,"original watch control commits "+watch))yield break;OpenRoom("bedroom");OpenOpeningPreparation();yield return new WaitForSecondsRealtime(.25f);
                if(!StoryAlarmClick("Opening watch: "+watch))yield break;yield return null;if(!StoryAlarmCheck(StoryAlarmEconomy(Model)==StoryAlarmEconomy(control),"original watch assignment costs and effects preserved "+watch))yield break;yield return StoryAlarmFrame("watch_"+watch);
            }
            CloseModal();Model.LoadGame(watchBase);Model.Perform("opening_prepare",AfterTheKnock.C.Obj("watch","vera"));OpenRoom("bedroom");OpenManualSleep();yield return StoryAlarmFrame("bed_clock_required");
            if(!StoryAlarmBlocked("read_book"))yield break;yield return StoryAlarmPrepare("morning","clock_morning");if(storyAlarmFailed)yield break;yield return StoryAlarmFrame("bed_morning_ready");
            CloseModal();StoryAlarmNightCheckpoint();string nightReady=StoryAlarmSave("night-ready");if(!StoryAlarmCheck(Model.SaveGame(nightReady),"same ready night state for both watch branches"))yield break;
            foreach(string watch in new[]{"vera","player"})
            {
                CloseModal();if(!StoryAlarmCheck(Model.LoadGame(nightReady),"restore ready night branch "+watch))yield break;
                if(watch=="player")
                {
                    var flags=Map(Get(Model.State,"flags"));flags["cycle_phase"]="evening";Model.State["minute"]=1190;Model.Perform("opening_prepare",AfterTheKnock.C.Obj("watch","player"));StoryAlarmNightCheckpoint();
                }
                string branch=StoryAlarmSave("night-"+watch);Model.SaveGame(branch);var control=StoryAlarmControl(branch,"sleep-"+watch);if(control==null)yield break;
                if(!StoryAlarmCheck(control.Perform("sleep_until",AfterTheKnock.C.Obj("target","morning")).Ok,"legacy night sleep completes "+watch))yield break;OpenRoom("bedroom");OpenManualSleep();yield return new WaitForSecondsRealtime(.25f);
                if(!StoryAlarmClick("Story alarm sleep: morning"))yield break;yield return null;
                if(!StoryAlarmCheck(Int(Model.State,"minute")==480&&Model.Phase()=="Утро"&&StoryAlarmEconomy(Model)==StoryAlarmEconomy(control),"night sleep retains original watched/unwatched consequences "+watch))yield break;yield return StoryAlarmFrame("night_sleep_"+watch);
            }
            CloseModal();if(AlarmClockSystem.Due(Model.State))Model.Perform("alarm_clock_dismiss",AfterTheKnock.C.Obj("source","alarm_clock"));
            OpenRoom("bedroom");OpenManualSleep();if(!StoryAlarmBlocked("sleep_until",AfterTheKnock.C.Obj("target","evening")))yield break;yield return StoryAlarmPrepare("evening","clock_evening");if(storyAlarmFailed)yield break;
            string dayReady=StoryAlarmSave("day-ready");if(!StoryAlarmCheck(Model.SaveGame(dayReady),"ready afternoon alarm saves"))yield break;var dayControl=StoryAlarmControl(dayReady,"day-sleep");if(dayControl==null)yield break;
            if(!StoryAlarmCheck(dayControl.Perform("sleep_until",AfterTheKnock.C.Obj("target","evening")).Ok,"original day rest control completes"))yield break;
            if(!StoryAlarmClick("Story alarm sleep: evening"))yield break;yield return null;
            if(!StoryAlarmCheck(Int(Model.State,"minute")==980&&Model.Phase()=="Вечер"&&StoryAlarmEconomy(Model)==StoryAlarmEconomy(dayControl)&&AlarmClockSystem.Due(Model.State),"16:20 signal and original day-rest effects coincide without extra energy"))yield break;yield return StoryAlarmFrame("day_sleep_done");
            File.WriteAllText(Path.Combine(storyAlarmDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",storyAlarmFrames,"width",Screen.width,"height",Screen.height,"isolatedProfile",true,"physicalClock",true,"partialReloads",2,"originalWatches",2,"legacyEquivalent",true,"noAutoSleep",true,"morningMinute",480,"eveningMinute",980)));
            Debug.Log("STORY_ALARM_PLAYER_OK: physical winding, both time settings, live signal tests, two partial reloads, original watch alternatives, watched/unwatched night rest and daytime rest match legacy effects, no automatic sleep");Application.Quit();
        }
    }
}

