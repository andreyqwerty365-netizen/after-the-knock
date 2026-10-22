using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class NeighborSignalCostRegressionTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static void Truth(string text,string label,bool story)
    {
        Check(text.Contains("1 топливо"),label+" shows the fuel cost");
        Check(!text.Contains("энерги"),label+" invents no energy expense");
        Check(story?!text.Contains("минут")&&!text.Contains(" мин"):text.Contains("20 минут"),label+" matches actual mode duration");
    }
    static ActionResult Do(GameModel m,string action,Dictionary<string,object> p=null)
    {var r=m.Perform(action,p);Check(r.Ok,action+": "+r.Message);return r;}
    static GameModel Fresh(string directory,bool story)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),directory);m.NewGame();m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);
        Do(m,"opening_start",C.Obj("manual_cycle",true,"story_progression",story,"neighbor_episodes",true));Do(m,"mainline_start");
        var f=C.M(m.State,"flags");foreach(string flag in new[]{"opening_complete","opening_prologue_finished","opening_neighbor_seen","mainline_early_facts","mainline_upper_route_available","generator_started","window_closed","neighbor_closed"})f[flag]=true;
        f["cycle_phase"]="night";f["cycle_rain_forecast"]=false;f["electric_lights_on"]=false;m.State["day"]=2;m.State["minute"]=1200;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();m.State["generator"]=100d;
        foreach(string id in new[]{"vera","lev","nina","mark","pavel"})C.Npc(m.State,id)["status"]="resident";
        C.M(m.State,"mainline_state")["stage"]="upper_route";EventSystem.Weather(m.State,m.Content);RoomPlacementSystem.Normalize(m.State,m.Content);return m;
    }
    public static int Exercise(GameModel m,bool story,string savePath)
    {
        int now=C.Now(m.State),journalCount=C.L(m.State,"journal").Count;double fuel=D.F(C.M(m.State,"resources"),"fuel"),energy=m.Energy;
        Check(StoryProgressionSystem.Enabled(m.State)==story,"mode matches scenario");
        Console.WriteLine("BEFORE now="+now+" fuel="+fuel+" energy="+energy+" stage="+D.S(m.MainlineSnapshot(),"id"));
        Truth(StoryNeighborSystem.Guide(m.State,m.Content),"guide",story);
        Truth(Do(m,"neighbor").Message,"observation result",story);
        Truth(D.S(m.NeighborObservationSnapshot(),"consequence"),"pending consequence",story);
        Truth(Do(m,"story_neighbor_wait",C.Obj("source","neighbor")).Message,"wait result",story);
        Truth(D.S(C.L(m.State,"journal").Select(D.Map).Last(j=>D.S(j,"id").StartsWith("story_neighbor_wait_")),"text"),"wait journal",story);
        Check(!D.B(C.M(m.State,"exterior"),"neighbor_signaled")&&C.Now(m.State)==now&&m.Energy==energy&&D.F(C.M(m.State,"resources"),"fuel")==fuel,"wait keeps answer and resources untouched");
        Do(m,"interaction_begin",C.Obj("kind","neighbor_signal"));Do(m,"interaction_input",C.Obj("operation","pulse","seconds",.65d));
        Check(m.SaveGame(savePath),"partial real pulse saves");
        Check(m.LoadGame(savePath)&&D.I(m.InteractionSnapshot(),"pulse_index")==1,"partial real pulse resumes through SaveStore");
        foreach(double pulse in new[]{.22d,.65d})Do(m,"interaction_input",C.Obj("operation","pulse","seconds",pulse));
        Check(C.Now(m.State)==now&&m.Energy==energy&&D.F(C.M(m.State,"resources"),"fuel")==fuel,"all gestures are free");
        string session=D.S(m.InteractionSnapshot(),"id");var result=Do(m,"interaction_finish",C.Obj("session",session));
        Console.WriteLine("RESULT "+result.Message);
        Truth(result.Message,"finished actual result",story);Truth(D.S(m.NeighborObservationSnapshot(),"consequence"),"answered consequence",story);
        Check(C.Now(m.State)==now+(story?0:20)&&m.Energy==energy&&D.F(C.M(m.State,"resources"),"fuel")==fuel-1,"completion spends exactly one fuel with truthful time and zero energy");
        Check(D.B(C.M(m.State,"exterior"),"neighbor_signaled")&&!D.B(C.M(m.State,"exterior"),"outcome_applied"),"answer preserves delayed outcome");
        foreach(var j in C.L(m.State,"journal").Skip(journalCount).Select(D.Map))
            Check(!D.S(j,"text").Contains("энерги")&&(!story||!D.S(j,"text").Contains("20 минут")),"new journal entry invents no time or energy: "+D.S(j,"id"));
        Do(m,"interaction_finish",C.Obj("session",session));
        Check(C.Now(m.State)==now+(story?0:20)&&m.Energy==energy&&D.F(C.M(m.State,"resources"),"fuel")==fuel-1,"repeated completion cannot charge twice");
        Check(m.SaveGame(savePath)&&m.LoadGame(savePath),"answered state survives SaveStore");Truth(D.S(m.NeighborObservationSnapshot(),"consequence"),"loaded consequence",story);
        Console.WriteLine("AFTER now="+C.Now(m.State)+" fuel="+D.F(C.M(m.State,"resources"),"fuel")+" energy="+m.Energy);
        Console.WriteLine("Neighbor signal cost: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
    public static int Main()
    {
        string dir=Path.Combine(Path.GetTempPath(),"neighbor-signal-cost-"+Guid.NewGuid().ToString("N"));
        try {Exercise(Fresh(Path.Combine(dir,"story"),true),true,Path.Combine(dir,"story.json"));Exercise(Fresh(Path.Combine(dir,"legacy"),false),false,Path.Combine(dir,"legacy.json"));}
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        return failures==0?0:1;
    }
}
