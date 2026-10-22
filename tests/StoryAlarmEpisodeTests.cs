using System;
using System.Collections.Generic;
using System.IO;
using AfterTheKnock;
public static class StoryAlarmEpisodeTests
{
    static int checks,failures;static readonly List<string> folders=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(bool story=true,string phase="night")
    {
        var dir=Path.Combine(Path.GetTempPath(),"story-alarm-"+Guid.NewGuid().ToString("N"));folders.Add(dir);
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();
        m.Perform("opening_start",C.Obj("manual_cycle",true,"alarm_episodes",story));
        F(m)["opening_complete"]=true;F(m)["cycle_phase"]=phase;F(m)["window_closed"]=true;F(m)["neighbor_closed"]=true;
        m.State["day"]=4;m.State["minute"]=phase=="morning"?480:phase=="evening"?1000:1230;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();
        return m;
    }
    static ActionResult Begin(GameModel m,string target,string source="alarm_clock")=>m.Perform("story_alarm_begin",C.Obj("target",target,"source",source));
    static ActionResult Move(GameModel m,string part,double value)=>m.Perform("alarm_clock_move",C.Obj("source","alarm_clock","part",part,"value",value));
    static void Arm(GameModel m,string target)
    {Begin(m,target);m.Perform("alarm_clock_enable");Move(m,"wind",1);Move(m,"setting",target=="morning"?2d/3d:13d/36d);Move(m,"lever",1);for(int i=0;i<9;i++)m.Perform("alarm_clock_tick",C.Obj("source","alarm_clock","lever",1d,"dt",.1d));Move(m,"lever",0);}
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("day",m.State["day"],"minute",m.State["minute"],"resources",m.State["resources"],"player",m.State["player"],"npcs",m.State["npcs"],"energy",m.Energy,"sanity",m.State["sanity"],"generator",m.State["generator"],"tasks",m.State["tasks"]));
    static void Rejected(GameModel m,string action,Dictionary<string,object> p,string name){string before=Json.Stringify(m.State);Check(!m.Perform(action,p).Ok&&Json.Stringify(m.State)==before,name);}
    static void Act(GameModel m,string action,Dictionary<string,object> p=null){var r=m.Perform(action,p);if(!r.Ok)throw new Exception(action+": "+r.Message);}
    static GameModel FirstNight(string watch)
    {
        var m=Fresh(false);m.NewGame();Act(m,"opening_start");Act(m,"opening_check_water");Act(m,"opening_check_fuel");Act(m,"opening_generator_start");Act(m,"opening_bunker_contact");Act(m,"opening_arrive");TimeCycleSystem.Begin(m.State,m.Content);
        Act(m,"conversation_question",C.Obj("npc","vera","topic","sit"));Act(m,"conversation_question",C.Obj("npc","vera","topic","plan"));Act(m,"radio");Act(m,"window");Act(m,"window_close",C.Obj("view","window"));Act(m,"window_close",C.Obj("view","neighbor"));Act(m,"ration",C.Obj("mode","economy"));
        F(m)["story_alarm_flow"]=true;Act(m,"opening_prepare",C.Obj("watch",watch));Arm(m,"morning");Act(m,"read_book");Act(m,"door_admit");Act(m,"door_admit");Act(m,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));return m;
    }
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(F(m),"story_alarm_flow"),"new authored game explicitly enables story alarm");
            Rejected(m,"sleep_until",C.Obj("target","morning"),"raw night sleep requires physical alarm without spending anything");
            Rejected(m,"story_alarm_begin",C.Obj("target","night","source","alarm_clock"),"invalid target rejected atomically");
            Rejected(m,"story_alarm_begin",C.Obj("target","morning","source","radio"),"source cannot impersonate bedside alarm");
            string economy=Economy(m);Check(Begin(m,"morning").Ok,"night morning briefing begins");m.Perform("alarm_clock_enable");
            Move(m,"wind",.4d);Move(m,"setting",.5d);Check(Economy(m)==economy,"briefing and adjustments have no world, people or resource costs");
            var path=Path.Combine(folders[0],"partial.json");Check(m.SaveGame(path),"partial story clock saves");var loaded=Fresh();Check(loaded.LoadGame(path)&&D.F(loaded.AlarmClockSnapshot(),"wind")==.4d&&D.I(loaded.AlarmClockSnapshot(),"target_minute")==480,"partial story clock and target restore");
            int notes=C.L(m.State,"journal").Count;Check(Begin(m,"morning").Ok&&D.F(m.AlarmClockSnapshot(),"wind")==.4d&&C.L(m.State,"journal").Count==notes,"return preserves progress without duplicate briefing");
            Arm(m,"morning");Check(D.B(m.AlarmClockSnapshot(),"ready")&&D.I(m.AlarmClockSnapshot(),"due_at")==6240&&Economy(m)==economy,"night signal armed for next 08:00 without automatic sleep");
            var legacy=Fresh(false);legacy.State.Clear();foreach(var pair in D.Clone(m.State))legacy.State[pair.Key]=pair.Value;F(legacy)["story_alarm_flow"]=false;
            Check(m.Perform("sleep_until",C.Obj("target","morning")).Ok&&legacy.Perform("sleep_until",C.Obj("target","morning")).Ok&&Economy(m)==Economy(legacy),"night sleep has exactly original costs and recovery");
            Check(D.B(m.AlarmClockSnapshot(),"ringing")&&Json.Stringify(C.L(m.State,"journal")).Contains("story_alarm_result_"),"actual morning signal has understandable journal consequence");
            Rejected(m,"story_alarm_begin",C.Obj("target","evening","source","alarm_clock"),"ringing clock must be stopped before retargeting");
            Check(m.Perform("alarm_clock_dismiss",C.Obj("source","alarm_clock")).Ok&&Begin(m,"evening").Ok&&D.I(m.AlarmClockSnapshot(),"target_minute")==980,"day rest selects actual 16:20 anchor after stopping morning alarm");
            Move(m,"wind",1);Move(m,"setting",2d/3d);Rejected(m,"alarm_clock_move",C.Obj("source","alarm_clock","part","lever","value",1d),"eight is wrong when actual selected rest ends 16:20");
            Rejected(m,"sleep_until",C.Obj("target","evening"),"changing target needs another real signal test");
            Arm(m,"evening");Check(Math.Abs(D.F(m.AlarmClockSnapshot(),"target")-13d/36d)<.000001&&D.I(m.AlarmClockSnapshot(),"due_at")==6740,"day signal uses same twelve-hour hand but next 16:20 deadline");
            legacy.State.Clear();foreach(var pair in D.Clone(m.State))legacy.State[pair.Key]=pair.Value;F(legacy)["story_alarm_flow"]=false;Check(m.Perform("sleep_until",C.Obj("target","evening")).Ok&&legacy.Perform("sleep_until",C.Obj("target","evening")).Ok&&Economy(m)==Economy(legacy),"day rest preserves original fatigue and does not grant new energy");
            m=Fresh(true,"evening");Rejected(m,"read_book",C.Obj(),"night shift also requires morning signal before book");Arm(m,"morning");Check(m.Perform("read_book").Ok,"armed morning clock allows original book transition");
            foreach(string target in new[]{"morning","evening"}){m=Fresh(true,target=="morning"?"night":"morning");Arm(m,target);path=Path.Combine(folders[folders.Count-1],"armed.json");m.SaveGame(path);loaded=Fresh();Check(loaded.LoadGame(path)&&D.B(loaded.AlarmClockSnapshot(),"ready")&&D.I(loaded.AlarmClockSnapshot(),"due_at")==D.I(m.AlarmClockSnapshot(),"due_at"),target+" armed deadline survives fresh load");}
            m=Fresh(false);Check(!D.B(F(m),"story_alarm_flow")&&m.Perform("sleep_until",C.Obj("target","morning")).Ok,"legacy story preserves sleep without clock");
            m=Fresh();Arm(m,"morning");m.State["visitor"]="nina";Rejected(m,"sleep_until",C.Obj("target","morning"),"clock never bypasses guest at door");
            m=Fresh();Arm(m,"morning");m.State["pending_event"]=C.Obj("id","blocked");Rejected(m,"story_alarm_begin",C.Obj("target","morning","source","alarm_clock"),"pending story choice still blocks physical briefing");
            var player=FirstNight("player");var vera=FirstNight("vera");Check(OpeningSystem.SleepWatchWarning(player.State)!=""&&OpeningSystem.SleepWatchWarning(vera.State)=="","clock preserves original personal-watch warning and companion watch");
            double pf=D.F(C.M(player.State,"resources"),"food"),vf=D.F(C.M(vera.State,"resources"),"food");Act(player,"sleep_until",C.Obj("target","morning"));Act(vera,"sleep_until",C.Obj("target","morning"));
            Check(D.B(F(player),"night_theft")&&!D.B(F(vera),"night_theft")&&Math.Abs((pf-D.F(C.M(player.State,"resources"),"food"))-(vf-D.F(C.M(vera.State,"resources"),"food"))-2)<.001,"prepared alarm never replaces guard: original two-ration theft difference retained");
            Check(player.Phase()=="Утро"&&vera.Phase()=="Утро","both original watch choices still reach morning");
            m=Fresh();Arm(m,"evening");Check(D.B(m.AlarmClockSnapshot(),"ready")&&D.I(m.AlarmClockSnapshot(),"target_minute")==980,"existing raw night-to-evening rest remains preparable");
            legacy.State.Clear();foreach(var pair in D.Clone(m.State))legacy.State[pair.Key]=pair.Value;F(legacy)["story_alarm_flow"]=false;Act(m,"sleep_until",C.Obj("target","evening"));Act(legacy,"sleep_until",C.Obj("target","evening"));Check(Economy(m)==Economy(legacy),"existing raw night-to-evening choice retains original effects");
            m=Fresh();m.State["day"]=1;m.State["minute"]=480;Act(m,"mainline_start");F(m)["opening_prologue_finished"]=true;F(m)["mainline_upper_route_available"]=true;F(m)["mainline_host_met"]=true;C.M(m.State,"mainline_state")["stage"]="host_first";m.State["day"]=3;m.State["minute"]=1200;foreach(string id in new[]{"vera","lev","nina","mark"})C.Npc(m.State,id)["status"]="resident";Arm(m,"morning");int beforeRest=C.Now(m.State);Act(m,"sleep_until",C.Obj("target","morning"));
            Check(C.Now(m.State)<=beforeRest+1&&D.B(F(m),"mainline_host_waiting"),"real authored Host knock interrupts prepared sleep: before="+beforeRest+" after="+C.Now(m.State)+" waiting="+D.B(F(m),"mainline_host_waiting"));
            Check(D.B(m.AlarmClockSnapshot(),"armed")&&!D.B(m.AlarmClockSnapshot(),"ringing")&&Json.Stringify(C.L(m.State,"journal")).Contains("до назначенного подъёма"),"interrupted rest retains armed clock and explains incomplete sleep");
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{foreach(string dir in folders)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryAlarmEpisode: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
