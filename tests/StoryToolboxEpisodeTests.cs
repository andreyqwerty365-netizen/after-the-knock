using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class StoryToolboxEpisodeTests
{
    static int checks,failures;
    static readonly List<string> folders=new List<string>();
    static void Check(bool ok,string text){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+text);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(bool flow=true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-toolbox-"+Guid.NewGuid().ToString("N"));folders.Add(dir);
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true,"night_preparation",flow));
        foreach(string flag in new[]{"opening_vera","opening_water_checked","opening_fuel_checked","opening_arrival_reported","opening_radio","opening_sky","opening_ration","opening_prepared","opening_prologue_finished","opening_visitor_resolved","lev_guide_admitted","first_night_generator_failed"})F(m)[flag]=true;
        F(m)["generator_started"]=false;F(m)["cycle_phase"]="night";F(m)["energy"]=10d;
        m.State["day"]=1;m.State["minute"]=1230;m.State["generator"]=0d;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();
        C.Npc(m.State,"lev")["status"]="resident";C.Npc(m.State,"lev")["location"]="basement";return m;
    }
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("resources",C.M(m.State,"resources"),"day",m.State["day"],"minute",m.State["minute"],"energy",m.Energy));
    static ActionResult Move(GameModel m,string part,object value)=>m.Perform("interaction_toolbox",C.Obj("source","basement_tools","part",part,"value",value));
    static ActionResult Input(GameModel m,string operation,params object[] values)=>m.Perform("interaction_input",C.Obj(new object[]{"operation",operation}.Concat(values).ToArray()));
    static void Open(GameModel m){Move(m,"left",true);Move(m,"right",true);Move(m,"lid",1d);Move(m,"tray",1d);}
    static void Secure(GameModel m){Move(m,"tray",0d);Move(m,"lid",0d);Move(m,"left",false);Move(m,"right",false);}
    static void Ready(GameModel m)
    {
        m.Perform("interaction_begin",C.Obj("kind","generator"));Input(m,"diagnose","fault","fastening");Input(m,"isolate");Input(m,"tool","tool","wrench");
        for(int i=0;i<6;i++){Input(m,"turn","delta",45d);Input(m,"regrip");}
        for(int i=0;i<5;i++)Input(m,"pump");Input(m,"start");
    }
    static ActionResult Finish(GameModel m)=>m.Perform("interaction_finish",C.Obj("session",D.S(m.InteractionSnapshot(),"id")));
    public static int Main()
    {
        try
        {
            var m=Fresh();string before=Economy(m);
            Check(m.Perform("interaction_story_toolbox").Ok&&D.B(F(m),"story_toolbox_briefed"),"Lev introduces actual toolbox in current night repair");
            Check(Economy(m)==before,"guidance does not spend time, energy or supplies");
            int notes=C.L(m.State,"journal").Count;m.Perform("interaction_story_toolbox");Check(C.L(m.State,"journal").Count==notes,"repeated guidance does not duplicate its note");
            string unchanged=Json.Stringify(m.State);Check(!m.Perform("generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"})).Ok&&Json.Stringify(m.State)==unchanged,"original direct action cannot bypass physical story repair");
            Check(!m.Perform("interaction_pickup_wrench",C.Obj("source","basement_tools")).Ok,"hidden wrench cannot be taken");
            m.Perform("interaction_begin",C.Obj("kind","generator"));Input(m,"diagnose","fault","fastening");Input(m,"isolate");
            Check(!Input(m,"tool","tool","wrench").Ok,"repair needs the real toolbox wrench");
            Move(m,"left",true);Check(!Move(m,"lid",1d).Ok,"second latch remains necessary");Move(m,"right",true);Move(m,"lid",.4d);
            string save=Path.Combine(folders[0],"partial.json");Check(m.SaveGame(save),"partial box and generator session save");
            var restored=Fresh();Check(restored.LoadGame(save)&&Math.Abs(D.F(restored.ToolboxSnapshot(),"lid")-.4)<.001&&D.B(restored.InteractionSnapshot(),"isolated")&&D.B(F(restored),"story_toolbox_briefed"),"fresh model restores partial box, lead and isolated generator");m=restored;
            Move(m,"lid",1d);Check(!m.Perform("interaction_pickup_wrench",C.Obj("source","basement_tools")).Ok,"tray still hides wrench");Move(m,"tray",1d);
            Check(!m.Perform("interaction_pickup_wrench",C.Obj("source","generator")).Ok,"wrong source cannot award wrench");
            Check(m.Perform("interaction_pickup_wrench",C.Obj("source","basement_tools")).Ok&&D.B(F(m),"generator_wrench_owned"),"exposed actual wrench equips repairs");
            Ready(m);Check(D.S(m.InteractionSnapshot(),"status")=="ready","original tool, turns, pressure and start remain required");
            before=Economy(m);Check(!Finish(m).Ok&&Economy(m)==before&&D.S(m.InteractionSnapshot(),"status")=="ready"&&!D.B(F(m),"first_night_generator_fixed"),"open toolbox blocks commit without costs and preserves ready work");
            Check(!Move(m,"lid",0d).Ok&&!Move(m,"left",false).Ok,"tray and lid must be returned in physical order");Secure(m);
            Check(Economy(m)==before,"returning tray, lid and both latches is free");
            string prepared=Path.Combine(folders[0],"ready.json");m.SaveGame(prepared);var legacy=Fresh(false);legacy.LoadGame(prepared);F(legacy)["night_preparation_flow"]=false;
            int minute=D.I(m.State,"minute");double energy=m.Energy;
            Check(Finish(legacy).Ok&&Finish(m).Ok&&Economy(m)==Economy(legacy)&&D.I(m.State,"minute")==minute+5&&m.Energy==energy-3&&D.F(m.State,"generator")==100&&D.B(F(m),"first_night_generator_fixed"),"explicit repair preserves original five minutes, three energy and restored supply");
            Check(D.B(F(m),"story_toolbox_repaired")&&Json.Stringify(C.L(m.State,"journal")).Contains("story_toolbox_result"),"repair consequence is recorded once");
            before=Economy(m);Finish(m);Check(Economy(m)==before,"repeated completed repair never bills again");
            foreach(var branch in new[]{m,legacy}){F(branch)["opening_complete"]=true;F(branch)["cycle_phase"]="evening";branch.State["day"]=2;branch.State["minute"]=1100;branch.State["visitor"]="";branch.State["pending_event"]=C.Obj();}
            foreach(string route in new[]{"corridor","infirmary","pump"})
            {
                // Each power choice starts without the unrelated event raised by the previous branch.
                foreach(var branch in new[]{m,legacy}){F(branch)["basement_unlocked"]=true;branch.State["pending_event"]=C.Obj();branch.State["visitor"]="";}
                Check(m.Perform("power_route",C.Obj("room",route)).Ok&&legacy.Perform("power_route",C.Obj("room",route)).Ok&&D.S(F(m),"power_route")==route&&Economy(m)==Economy(legacy),"original power routing preserved: "+route);
            }
            Check(!m.Perform("interaction_story_toolbox").Ok,"completed episode rejects stale preparation");
            var owned=Fresh();F(owned)["generator_wrench_owned"]=true;Ready(owned);Check(Finish(owned).Ok,"an existing wrench and secured box require no new pickup");
            var old=Fresh(false);F(old)["generator_wrench_owned"]=true;Open(old);Ready(old);Check(Finish(old).Ok,"legacy first repair keeps original open-box behavior");
            var later=Fresh();F(later)["first_night_generator_fixed"]=true;later.State["day"]=4;later.State["minute"]=600;F(later)["opening_complete"]=true;
            Check(!later.Perform("interaction_story_toolbox").Ok,"ordinary later maintenance does not start the first-repair episode");
        }
        finally{foreach(string folder in folders)if(Directory.Exists(folder))Directory.Delete(folder,true);}
        Console.WriteLine("StoryToolboxEpisodeTests: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
