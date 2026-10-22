using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class StoryHatchTests
{
    static int checks,failures;static readonly List<string> dirs=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snap(GameModel m){var method=m.GetType().GetMethod("StoryHatchSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(bool bandit=false,bool enabled=true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-hatch-"+Guid.NewGuid().ToString("N"));dirs.Add(dir);var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);m.Perform("opening_start",C.Obj("manual_cycle",true,"hatch_episodes",enabled));if(bandit)m.Perform("mainline_start");
        foreach(string flag in new[]{"opening_complete","opening_prologue_finished","opening_vera","generator_started","window_closed","neighbor_closed"})F(m)[flag]=true;
        F(m)["cycle_rain_forecast"]=false;F(m)["cycle_phase"]=bandit?"night":"evening";F(m)["energy"]=10d;F(m)["energy_day"]=8;
        m.State["day"]=8;m.State["minute"]=bandit?1200:1080;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();m.State["generator"]=100d;foreach(string r in C.M(m.State,"resources").Keys.ToArray())C.M(m.State,"resources")[r]=100d;
        if(bandit){C.M(m.State,"mainline_state")["stage"]="bandit_stand";foreach(string id in new[]{"vera","lev","nina","mark","pavel"})C.Npc(m.State,id)["status"]="resident";foreach(var flag in C.L(MainlineSystem.Stage(m.State,m.Content),"requires"))F(m)[Convert.ToString(flag)]=true;F(m)["mainline_host_waiting"]=false;}
        EventSystem.Weather(m.State,m.Content);RoomPlacementSystem.Normalize(m.State,m.Content);return m;
    }
    static ActionResult Begin(GameModel m)=>m.Perform("story_hatch_begin",C.Obj("source","basement_hatch"));
    static ActionResult Move(GameModel m,double delta)=>m.Perform("story_hatch_move",C.Obj("source","basement_hatch","delta",delta));
    static ActionResult Part(GameModel m,string part)=>m.Perform("story_hatch_inspect",C.Obj("source","basement_hatch","part",part));
    static void Prepare(GameModel m){Begin(m);Part(m,"upper");Part(m,"lower");for(int i=0;i<5;i++)Move(m,.2);for(int i=0;i<31;i++)m.Perform("story_hatch_hold",C.Obj("source","basement_hatch","seconds",.1));for(int i=0;i<5;i++)Move(m,-.2);}
    static void Record(GameModel m){Prepare(m);Check(m.Perform("story_hatch_record").Ok,"complete inspection records explicitly");}
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("day",m.State["day"],"minute",m.State["minute"],"resources",m.State["resources"],"player",m.State["player"],"npcs",m.State["npcs"],"entities",m.State["entities"],"energy",m.Energy,"generator",m.State["generator"],"sanity",m.State["sanity"],"ending",m.State["ending"]));
    static void Reject(GameModel m,string action,Dictionary<string,object> p,string name){string before=Json.Stringify(m.State);Check(!m.Perform(action,p).Ok&&before==Json.Stringify(m.State),name);}
    static GameModel Reload(GameModel m){string path=Path.Combine(dirs[dirs.Count-1],"boundary.json");Check(m.SaveGame(path),"save boundary");var loaded=Fresh();Check(loaded.LoadGame(path),"load boundary");return loaded;}
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(Snap(m),"enabled")&&!D.B(Snap(m),"ready"),"new opt-in has no hatch proof");string before=Json.Stringify(m.State);Snap(m);Check(before==Json.Stringify(m.State),"snapshot never inspects hatch");
            Reject(m,"read_book",C.Obj(),"night needs hatch inspection");Reject(m,"story_hatch_record",C.Obj(),"record cannot bypass inspection");Reject(m,"story_hatch_begin",C.Obj("source","map"),"wrong source rejects");
            string economy=Economy(m);Check(Begin(m).Ok,"begin real hatch");Reject(m,"story_hatch_inspect",C.Obj("source","map","part","upper"),"part needs hatch source");Reject(m,"story_hatch_inspect",C.Obj("source","basement_hatch","part","route"),"unknown part rejects");
            Part(m,"upper");Check(Move(m,.2).Ok,"partial handle pull");m=Reload(m);Check(D.B(Snap(m),"upper")&&Math.Abs(D.F(Snap(m),"handle")-.2)<.001&&!D.B(Snap(m),"ready"),"partial travel survives load without readiness");
            Begin(m);Reject(m,"story_hatch_move",C.Obj("source","basement_hatch","delta",double.NaN),"NaN rejects");Reject(m,"story_hatch_move",C.Obj("source","basement_hatch","delta",1),"teleport rejects");Reject(m,"story_hatch_hold",C.Obj("source","basement_hatch","seconds",.1),"hold needs full pull and both details");
            Part(m,"lower");for(int i=0;i<4;i++)Move(m,.2);Reject(m,"story_hatch_hold",C.Obj("source","basement_hatch","seconds",3d),"oversized hold rejects");for(int i=0;i<10;i++)m.Perform("story_hatch_hold",C.Obj("source","basement_hatch","seconds",.1));Check(!D.B(Snap(m),"prepared"),"short hold incomplete");
            Move(m,-.2);Check(D.F(Snap(m),"progress")==0,"releasing before three seconds resets partial hold");Move(m,.2);for(int i=0;i<31;i++)m.Perform("story_hatch_hold",C.Obj("source","basement_hatch","seconds",.1));Reject(m,"story_hatch_record",C.Obj(),"handle must return home");for(int i=0;i<5;i++)Move(m,-.2);Check(D.B(Snap(m),"prepared")&&!D.B(Snap(m),"ready"),"physical preparation does not auto record");Check(m.Perform("story_hatch_record").Ok&&D.B(Snap(m),"ready"),"explicit fresh observation");Check(!D.B(F(m),"basement_unlocked")&&!D.B(F(m),"route_known")&&!D.B(F(m),"service_hatch_open"),"inspection never unlocks route or hatch");
            Move(m,.2);Check(!D.B(Snap(m),"ready"),"pulling again requires returning handle before decision");Reject(m,"read_book",C.Obj(),"recorded check cannot bypass currently pulled handle");Move(m,-.2);Check(D.B(Snap(m),"ready"),"returning handle retains unchanged inspection");
            m=Reload(m);var control=Reload(m);F(control)["story_hatch_flow"]=false;var result=m.Perform("read_book");Check(result.Ok&&control.Perform("read_book").Ok&&Economy(m)==Economy(control)&&result.Message.Contains("лаз"),"night result preserves economy and explains check");Check(D.B(Snap(m),"ready"),"evening proof survives start of same night");m.State["day"]=9;m.State["minute"]=60;F(m)["cycle_phase"]="night";Check(D.B(Snap(m),"ready"),"same shift survives midnight");F(m)["room_damp"]=true;Check(!D.B(Snap(m),"ready"),"dampness change invalidates old check");Record(m);Check(D.S(Snap(m),"text").Contains("влаж"),"observation reflects actual damp flag");m.State["minute"]=1080;F(m)["cycle_phase"]="evening";Check(!D.B(Snap(m),"ready"),"new shift needs fresh inspection");
            m=Fresh();m.State["minute"]=480;F(m)["cycle_phase"]="morning";Reject(m,"story_hatch_begin",C.Obj("source","basement_hatch"),"morning cannot prepare next shift");Check(m.Perform("sleep_until",C.Obj("target","evening")).Ok,"daytime rest unchanged");
            m=Fresh();m=Reload(m);economy=Economy(m);Record(m);Check(Economy(m)==economy,"whole physical inspection is free");int count=C.L(m.State,"journal").Count;Check(m.Perform("story_hatch_record").Ok&&C.L(m.State,"journal").Count==count,"record is idempotent");
            F(m)["cycle_phase"]="night";m.State["minute"]=1200;control=Reload(m);F(control)["story_hatch_flow"]=false;Check(m.Perform("sleep_until",C.Obj("target","morning")).Ok&&control.Perform("sleep_until",C.Obj("target","morning")).Ok&&Economy(m)==Economy(control),"night sleep preserves original consequences");
            m=Fresh();F(m)["cycle_phase"]="night";m.State["minute"]=1200;Reject(m,"sleep_until",C.Obj("target","morning"),"unchecked night cannot sleep");
            foreach(string choice in new[]{"hold_against_bandits","defend_bandit_entry"})
            {
                m=Fresh(true);var p=C.Obj("stage","bandit_stand","action",choice,"room","door");Reject(m,"mainline_action",p,"bandit choice requires hatch: "+choice);Reject(m,"mainline_work_begin",p,"hatch needed before door work: "+choice);Record(m);Check(m.Perform("mainline_work_begin",p).Ok,"original work begins after check");for(int i=0;i<31;i++)m.Perform("mainline_work_input",C.Obj("stage","bandit_stand","action",choice,"input","hold","value",.1));m=Reload(m);control=Reload(m);F(control)["story_hatch_flow"]=false;result=m.Perform("mainline_action",p);Check(result.Ok&&control.Perform("mainline_action",p).Ok&&Economy(m)==Economy(control)&&D.S(m.MainlineSnapshot(),"id")=="mark_departure","authored bandit choice and costs preserved: "+choice);Check(result.Message.Contains("лаз"),"bandit result uses predecision inspection");Check(!D.B(Snap(m),"ready"),"new story stage invalidates old observation");
            }
            m=Fresh();m.State["visitor"]="mark";Reject(m,"story_hatch_begin",C.Obj("source","basement_hatch"),"visitor priority retained");m=Fresh();m.State["pending_event"]=C.Obj("id","test");Reject(m,"story_hatch_begin",C.Obj("source","basement_hatch"),"pending event retained");m=Fresh();F(m)["mainline_operation_active"]=true;Reject(m,"story_hatch_begin",C.Obj("source","basement_hatch"),"operation retained");m=Fresh();m.State["ending"]="host_takeover";Reject(m,"story_hatch_begin",C.Obj("source","basement_hatch"),"ending retained");
            m=Fresh(false,false);Reject(m,"story_hatch_begin",C.Obj("source","basement_hatch"),"legacy interaction opt-out");Check(m.Perform("read_book").Ok,"legacy night choice unchanged");
        }
        catch(Exception e){failures++;Console.WriteLine(e);}
        finally{foreach(string dir in dirs)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryHatch: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
