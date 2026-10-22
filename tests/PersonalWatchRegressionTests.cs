using System;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;

public static class PersonalWatchRegressionTests
{
    static int checks,failures;
    const string Root=".runtime/personal-watch-20261018";
    static void Need(bool value,string label){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Flags(GameModel m)=>C.M(m.State,"flags");
    static bool Personal(GameModel m)=>D.B(Flags(m),"player_watch");
    static void Act(GameModel m,string action,Dictionary<string,object> payload=null){var r=m.Perform(action,payload);Need(r.Ok,action+": "+r.Message);}
    static GameModel Night()
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),Root+"/profile");m.NewGame();
        TimeCycleSystem.Begin(m.State,m.Content);StoryProgressionSystem.Enable(m.State,m.Content);
        m.State["day"]=2;m.State["minute"]=1200;Flags(m)["cycle_phase"]="night";Flags(m)["opening_complete"]=true;
        m.Content["events"]=new List<object>();return m;
    }
    public static int Main()
    {
        var m=Night();Act(m,"assign",C.Obj("npc","vera","task","watch","room","bedroom"));
        var vera=ModernizationSystem.Entity(m.State,"vera");double fatigue=D.F(vera,"fatigue"),energy=m.Energy;
        int now=C.Now(m.State);string stock=Json.Stringify(C.M(m.State,"resources"));Flags(m)["player_watch_test_choice"]="kept";
        Act(m,"take_watch");
        Need(Personal(m),"the chosen personal shift is persisted in model state");
        Need(!C.L(m.State,"tasks").Select(D.Map).Any(t=>D.S(t,"task")=="watch"),"taking the shift removes the old NPC watch");
        Need(!TaskSystem.Busy(m.State,"vera")&&D.S(vera,"current_task")=="","the relieved guard is available again");
        Need(D.F(vera,"fatigue")==fatigue,"handoff gives no finish fatigue to the relieved guard");
        Need(C.Now(m.State)==now&&m.Energy==energy&&Json.Stringify(C.M(m.State,"resources"))==stock,"handoff spends no minutes, energy or supplies");
        Need(D.S(Flags(m),"player_watch_test_choice")=="kept","handoff preserves previous choices");
        Act(m,"take_watch");Need(Personal(m)&&D.F(vera,"fatigue")==fatigue,"repeating personal watch does not complete the cancelled shift");
        Need(!TaskSystem.HasWatch(m.State),"a personal watch does not pretend to be an NPC protecting a sleeping player");
        string save=Root+"/personal.save.json";Need(m.SaveGame(save),"personal shift saves");
        var loaded=new GameModel(GameContent.Load("Assets/StreamingAssets"),Root+"/loaded");Need(loaded.LoadGame(save)&&Personal(loaded),"loading keeps the personal shift");
        Need(!TaskSystem.Busy(loaded.State,"vera")&&D.S(Flags(loaded),"player_watch_test_choice")=="kept","loading keeps the release and previous choices");
        StoryProgressionSystem.FinishTasks(m.State,m.Content,true);Need(D.F(vera,"fatigue")==fatigue,"the relieved shift cannot charge fatigue at morning completion");
        vera["health"]=10d;Need(!m.Perform("assign",C.Obj("npc","vera","task","watch","room","bedroom")).Ok&&Personal(m),"rejected replacement preserves personal duty");
        vera["health"]=90d;Act(m,"assign",C.Obj("npc","vera","task","watch","room","bedroom"));
        Need(!Personal(m)&&TaskSystem.HasWatch(m.State),"a successful NPC watch takes over personal duty");
        Act(m,"take_watch");
        // This authored stage waits for day three, allowing the real morning boundary.
        m.State["mainline_state"]=C.Obj("stage","delayed_departure");Act(m,"story_advance");
        Need(D.I(m.State,"day")==3&&m.Phase()=="Утро"&&!Personal(m),"the real next-morning boundary ends the personal shift");
        var group=Night();
        ModernizationSystem.Entity(group.State,"lev")["status"]="resident";ModernizationSystem.Entity(group.State,"nina")["status"]="resident";
        Act(group,"assign",C.Obj("npc","vera","task","watch","room","bedroom"));Act(group,"assign",C.Obj("npc","lev","task","watch","room","bedroom"));Act(group,"assign",C.Obj("npc","nina","task","rest","room","bedroom"));
        Act(group,"take_watch");Need(!TaskSystem.HasWatch(group.State)&&!TaskSystem.Busy(group.State,"vera")&&!TaskSystem.Busy(group.State,"lev"),"personal duty releases every assigned NPC guard");
        Need(TaskSystem.Busy(group.State,"nina")&&D.S(ModernizationSystem.Entity(group.State,"nina"),"current_task")=="rest","handoff preserves unrelated resident assignments");
        var blocked=Night();Act(blocked,"assign",C.Obj("npc","vera","task","watch","room","bedroom"));
        blocked.State["pending_event"]=C.Obj("id","test","choices",new List<object>());
        Need(!blocked.Perform("take_watch").Ok&&TaskSystem.HasWatch(blocked.State)&&!Personal(blocked),"pending decisions reject the handoff without releasing the NPC");
        blocked.State["pending_event"]=C.Obj();Flags(blocked)["opening_profile"]=true;Flags(blocked)["opening_complete"]=false;
        Need(!blocked.Perform("take_watch").Ok&&TaskSystem.HasWatch(blocked.State),"the dedicated opening_prepare choice remains required in the prologue");
        var legacy=Night();Flags(legacy)["story_progression"]=false;Act(legacy,"take_watch");legacy.State["minute"]=1320;
        double food=D.F(C.M(legacy.State,"resources"),"food");EventSystem.Tick(legacy.State,legacy.Content,true);
        Need(D.B(Flags(legacy),"night_theft")&&D.F(C.M(legacy.State,"resources"),"food")==food-2,"personal duty does not protect supplies after the player goes to sleep under legacy rules");
        Console.WriteLine("PersonalWatchRegression: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
