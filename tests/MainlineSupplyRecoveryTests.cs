using System;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;

public static class MainlineSupplyRecoveryTests
{
    static int checks, failures;
    static void Check(bool ok,string message){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+message);}}
    public static int Main()
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/p1-fixes-20261012/core/supply-profile");
        m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("mainline_start");
        m.State["day"]=13;m.State["minute"]=960;m.State["visitor"]="";m.State["tasks"]=new List<object>();
        var flags=C.M(m.State,"flags");flags["opening_complete"]=true;flags["opening_prologue_finished"]=true;flags["cycle_phase"]="evening";flags["energy"]=11d;
        foreach(var raw in C.L(MainlineSystem.Definition(m.Content),"arrivals"))
        {
            var a=D.Map(raw);flags["event_"+D.S(a,"id")]=true;flags["campaign_arrival_"+D.S(a,"id")]=true;
            C.L(C.M(m.State,"campaign_state"),"claimed_arrivals").Add(D.S(a,"id"));
        }
        foreach(string id in new[]{"vera","lev","nina","mark","pavel"})
        {var n=C.Npc(m.State,id);n["status"]="resident";n["current_task"]="";n["location"]="bedroom";}
        foreach(string key in C.M(m.State,"resources").Keys.ToList())C.M(m.State,"resources")[key]=100d;
        CampaignSystem.OnAdvance(m.State,m.Campaign,C.Now(m.State));
        C.M(m.State,"resources")["food"]=0d;
        foreach(string id in new[]{"pavel_useful","lantern_page","recording_dispute","paperwork_room","rescue_ready"})
        {
            C.M(m.State,"mainline_state")["stage"]=id;
            Check(m.DayJobs().Any(j=>D.F(C.M(j,"reward"),"food")>0),"food source remains available at "+id);
        }
        var stage=MainlineSystem.Stage(m.State,m.Content);
        foreach(var required in C.L(stage,"requires"))C.M(m.State,"flags")[Convert.ToString(required)]=true;
        var shortage=new GameModel(m.Content,".runtime/p1-fixes-20261012/core/supply-shortage");shortage.State.Clear();
        foreach(var pair in D.Clone(m.State))shortage.State[pair.Key]=pair.Value;
        shortage.State["minute"]=1200;
        string before=Json.Stringify(shortage.State);
        var blocked=shortage.Perform("mainline_action",C.Obj("stage","rescue_ready","action","prepare_rescue","room","storage"));
        Check(!blocked.Ok&&blocked.Message.Contains("припас")&&Json.Stringify(shortage.State)==before,"missing food refuses rescue preparation atomically: "+blocked.Message);
        var job=m.DayJobs().First(j=>D.F(C.M(j,"reward"),"food")>0);string jobId=D.S(job,"id");
        int now=C.Now(m.State);double energy=D.F(C.M(m.State,"flags"),"energy");
        var work=m.Perform("day_job",C.Obj("id",jobId));
        Check(work.Ok,"actual food source work succeeds: "+work.Message);
        Check(D.F(C.M(m.State,"resources"),"food")>=3,"source yields enough food after elapsed-time consumption");
        Check(C.Now(m.State)>now&&D.F(C.M(m.State,"flags"),"energy")<energy,"food work spends time and energy");
        Check(!m.DayJobs().Any(j=>D.S(j,"id")==jobId),"food source cannot be repeated");
        m.Perform("mainline_wait");
        var result=m.Perform("mainline_action",C.Obj("stage","rescue_ready","action","prepare_rescue","room","storage"));
        Check(result.Ok&&D.S(C.M(m.State,"mainline_state"),"stage")=="rescue_roles","food recovery unblocks actual rescue preparation: "+result.Message);
        string save=".runtime/p1-fixes-20261012/core/supply-recovered.json";
        Check(m.SaveGame(save),"recovered state saves");
        var loaded=new GameModel(m.Content,".runtime/p1-fixes-20261012/core/supply-reload");
        Check(loaded.LoadGame(save)&&D.S(C.M(loaded.State,"mainline_state"),"stage")==D.S(C.M(m.State,"mainline_state"),"stage"),"recovered story state reloads");
        Console.WriteLine("MAINLINE_SUPPLY_RECOVERY: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
