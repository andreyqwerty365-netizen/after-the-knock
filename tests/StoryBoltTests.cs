using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class StoryBoltTests
{
    static int checks,failures;static readonly List<string> dirs=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snap(GameModel m){var method=m.GetType().GetMethod("DoorBoltSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(string kind="visitor",bool enabled=true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-bolt-"+Guid.NewGuid().ToString("N"));dirs.Add(dir);var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);m.Perform("opening_start",C.Obj("manual_cycle",true,"bolt_episodes",enabled));if(kind=="bandit")m.Perform("mainline_start");
        foreach(string flag in new[]{"opening_complete","opening_prologue_finished","generator_started","window_closed","neighbor_closed"})F(m)[flag]=true;
        F(m)["cycle_rain_forecast"]=false;F(m)["cycle_phase"]=kind=="night"?"evening":"night";F(m)["visitor_until"]=100000;F(m)["door_questions"]=0;F(m)["campaign_encounter"]="arrival_mark_d2";F(m)["campaign_meeting"]=1;F(m)["energy"]=10d;F(m)["energy_day"]=8;
        m.State["day"]=8;m.State["minute"]=kind=="night"?1080:1200;m.State["visitor"]=kind=="visitor"?"mark":kind=="host"?"host":"";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();m.State["generator"]=100d;foreach(string resource in C.M(m.State,"resources").Keys.ToArray())C.M(m.State,"resources")[resource]=100d;
        if(kind=="returning")C.M(m.State,"modernization")["returning"]=C.Obj("id","return_mark_test","entity_id","mark","character_id","mark","at",C.Now(m.State),"preparation",C.Obj("password","Синяя чашка","detail","cup","detail_answer","Трещина у ручки.","prepared_at",C.Now(m.State)-90,"used",true,"in_use",true),"asked",new List<object>(),"last_answer","","tutorial",false,"borrowed_password",false,"recalled",false,"report_paid",false,"reckless",false);
        if(kind=="bandit")
        {C.M(m.State,"mainline_state")["stage"]="bandit_stand";foreach(string id in new[]{"vera","lev","nina","mark","pavel"})C.Npc(m.State,id)["status"]="resident";foreach(var flag in C.L(MainlineSystem.Stage(m.State,m.Content),"requires"))F(m)[Convert.ToString(flag)]=true;F(m)["mainline_host_waiting"]=false;}
        EventSystem.Weather(m.State,m.Content);RoomPlacementSystem.Normalize(m.State,m.Content);return m;
    }
    static ActionResult Begin(GameModel m)=>m.Perform("story_bolt_begin",C.Obj("source","door_bolt"));
    static ActionResult Catch(GameModel m,bool up)=>m.Perform("story_bolt_catch",C.Obj("up",up));
    static ActionResult Slide(GameModel m,double delta)=>m.Perform("story_bolt_slide",C.Obj("delta",delta));
    static void Hold(GameModel m,int ticks=31){for(int i=0;i<ticks;i++)m.Perform("story_bolt_check",C.Obj("seconds",.1));}
    static void Prepare(GameModel m,bool closed){Begin(m);Catch(m,true);for(int i=0;i<5;i++)Slide(m,closed?.2:-.2);Catch(m,false);Hold(m);}
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("day",m.State["day"],"minute",m.State["minute"],"resources",m.State["resources"],"player",m.State["player"],"npcs",m.State["npcs"],"entities",m.State["entities"],"energy",m.Energy,"generator",m.State["generator"],"sanity",m.State["sanity"],"ending",m.State["ending"]));
    static void Reject(GameModel m,string action,Dictionary<string,object> p,string name){string before=Json.Stringify(m.State);Check(!m.Perform(action,p).Ok&&before==Json.Stringify(m.State),name);}
    static GameModel Control(GameModel m){string path=Path.Combine(dirs[dirs.Count-1],"control.json");Check(m.SaveGame(path),"real decision boundary saves");var old=Fresh("empty",false);Check(old.LoadGame(path),"identical legacy decision boundary loads");F(old)["story_bolt_flow"]=false;return old;}
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(Snap(m),"enabled")&&!D.B(Snap(m),"closed_ready")&&!D.B(Snap(m),"open_ready"),"new story has no unearned bolt proof");string before=Json.Stringify(m.State);Snap(m);Check(before==Json.Stringify(m.State),"opening snapshot does not move or check bolt");
            foreach(string action in new[]{"door_admit","door_isolate","door_refuse","door_supply"})Reject(m,action,C.Obj(),"decision needs appropriate physical bolt position: "+action);
            Check(m.Perform("door_question").Ok,"questions remain available before bolt preparation");Reject(m,"story_bolt_begin",C.Obj("source","radio"),"wrong object cannot begin");string economy=Economy(m);Check(Begin(m).Ok&&Economy(m)==economy,"bolt preparation is free");
            Reject(m,"story_bolt_slide",C.Obj("delta",.2),"keeper blocks sliding");Reject(m,"story_bolt_catch",C.Obj("up","true"),"keeper requires actual boolean direction");Catch(m,true);Reject(m,"story_bolt_slide",C.Obj("delta",2d),"oversized gesture rejects atomically");Check(Slide(m,.2).Ok&&Math.Abs(D.F(Snap(m),"position")-.2)<.001,"actual horizontal movement saves partial travel");Catch(m,false);Reject(m,"story_bolt_check",C.Obj("seconds",.1),"middle position cannot be checked as locked or released");
            string partial=Path.Combine(dirs[dirs.Count-1],"partial.json");Check(m.SaveGame(partial),"partial bolt travel saves");var loaded=Fresh();Check(loaded.LoadGame(partial)&&Math.Abs(D.F(Snap(loaded),"position")-.2)<.001&&!D.B(Snap(loaded),"closed_ready"),"partial travel and keeper survive real load without proof");m=loaded;Begin(m);Catch(m,true);for(int i=0;i<4;i++)Slide(m,.2);Catch(m,false);Hold(m,10);Check(!D.B(Snap(m),"closed_ready"),"short pull check is incomplete");Hold(m,21);Check(D.B(Snap(m),"closed_ready")&&D.B(Snap(m),"night_ready"),"fully seated bolt and lowered keeper require complete check");
            Catch(m,true);Catch(m,false);Check(!D.B(Snap(m),"closed_ready")&&!D.B(Snap(m),"night_ready"),"lifting and lowering keeper without sliding still invalidates proof");Hold(m);Check(D.B(Snap(m),"closed_ready"),"same closed position requires three-second recheck after touching keeper");
            Reject(m,"door_admit",C.Obj(),"secured bolt does not silently open for admission");Reject(m,"story_bolt_check",C.Obj("seconds",double.NaN),"nonfinite hold cannot forge readiness");
            foreach(string action in new[]{"door_refuse","door_supply","door_admit","door_isolate"})
            {m=Fresh();Prepare(m,action=="door_refuse"||action=="door_supply");var old=Control(m);var result=m.Perform(action);var prior=old.Perform(action);Check(result.Ok&&prior.Ok&&Economy(m)==Economy(old),"original decision and full economy preserved: "+action);Check(result.Message.ToLowerInvariant().Contains("засов"),"result explains actual bolt consequence: "+action);}
            m=Fresh();Prepare(m,true);F(m)["campaign_meeting"]=2;Check(!D.B(Snap(m),"closed_ready"),"same face on next visit needs new check");Begin(m);Hold(m);Check(D.B(Snap(m),"closed_ready"),"unchanged closed position can be rechecked for new visit");m.State["visitor"]="nina";Check(!D.B(Snap(m),"closed_ready"),"different visitor invalidates meeting proof");
            foreach(string action in new[]{"return_admit","return_isolate","return_refuse"})
            {m=Fresh("returning");Reject(m,action,C.Obj(),"return decision requires bolt: "+action);Check(m.Perform("return_question",C.Obj("question","password")).Ok,"return password remains accessible");Prepare(m,action=="return_refuse");var old=Control(m);Check(m.Perform(action).Ok&&old.Perform(action).Ok&&Economy(m)==Economy(old),"original returning result and economy preserved: "+action);}
            m=Fresh("night");Reject(m,"read_book",C.Obj(),"night requires physical securing");Prepare(m,true);var nightOld=Control(m);Check(m.Perform("read_book").Ok&&nightOld.Perform("read_book").Ok&&Economy(m)==Economy(nightOld)&&D.B(Snap(m),"night_ready"),"night transition preserves original economy and physical closure");m.State["day"]=9;m.State["minute"]=60;F(m)["cycle_phase"]="night";Check(D.B(Snap(m),"night_ready"),"night closure remains valid through midnight");m.State["minute"]=1080;F(m)["cycle_phase"]="evening";Check(!D.B(Snap(m),"night_ready")&&D.F(Snap(m),"position")>.999,"next shift preserves position but requires fresh check");
            m=Fresh("empty");Reject(m,"sleep_until",C.Obj("target","morning"),"night rest requires securing after a visitor");Prepare(m,true);Prepare(m,false);Reject(m,"sleep_until",C.Obj("target","morning"),"released bolt must be closed again before sleep");Prepare(m,true);var sleepOld=Control(m);Check(m.Perform("sleep_until",C.Obj("target","morning")).Ok&&sleepOld.Perform("sleep_until",C.Obj("target","morning")).Ok&&Economy(m)==Economy(sleepOld),"secured night rest preserves original unattended-night consequences");
            m=Fresh("empty");m.State["minute"]=480;F(m)["cycle_phase"]="morning";Prepare(m,true);m.State["minute"]=1080;F(m)["cycle_phase"]="evening";Check(!D.B(Snap(m),"night_ready"),"morning check cannot silently prepare next evening");
            foreach(string choice in new[]{"hold_against_bandits","defend_bandit_entry"})
            {m=Fresh("bandit");var p=C.Obj("stage","bandit_stand","action",choice,"room","door");Reject(m,"mainline_action",p,"bandit choice needs bolt: "+choice);Check(m.Perform("mainline_work_begin",p).Ok,"original door work can begin before bolt proof");Prepare(m,true);Check(MainlineWorkSystem.Ready(m.State,"bandit_stand",choice),"real bolt check also prepares original three-second work");var old=Control(m);var result=m.Perform("mainline_action",p);Check(result.Ok&&old.Perform("mainline_action",p).Ok&&Economy(m)==Economy(old)&&D.S(m.MainlineSnapshot(),"id")=="mark_departure","both original bandit alternatives and energy preserved: "+choice);}
            m=Fresh("bandit");m.State["visitor"]="mark";Check(Begin(m).Ok,"required mainline guest allows preparing the real door bolt");
            m=Fresh("host");Reject(m,"door_admit",C.Obj(),"dangerous admission cannot bypass bolt");Prepare(m,false);Check(m.Perform("door_admit").Ok&&D.S(m.State,"ending")=="host_takeover","original dangerous host ending remains possible after deliberate release");
            m=Fresh("visitor",false);Check(m.Perform("door_refuse").Ok,"legacy decision is unchanged without opt-in");m=Fresh();m.State["pending_event"]=C.Obj("id","test");Reject(m,"story_bolt_begin",C.Obj("source","door_bolt"),"pending event retains priority");m=Fresh();m.State["ending"]="host_takeover";Reject(m,"story_bolt_begin",C.Obj("source","door_bolt"),"no bolt interaction after ending");
        }
        catch(Exception e){failures++;Console.WriteLine(e);}
        finally{foreach(string dir in dirs)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryBolt: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
