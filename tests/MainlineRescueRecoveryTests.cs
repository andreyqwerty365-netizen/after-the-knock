using System;using System.Collections.Generic;using System.Linq;using AfterTheKnock;
public static class MainlineRescueRecoveryTests
{
    static int checks,failures,serial;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static string Id(GameModel m)=>D.S(C.M(m.State,"mainline_state"),"stage");
    // Explicit fixture for scheduler boundaries. Natural checkpoint coverage is logged separately.
    static GameModel Fresh(int day,int minute,string stage="rescue_departure")
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/p1-fixes-20261012/core/profiles/"+(++serial));m.NewGame();
        m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("mainline_start");
        m.State["day"]=day;m.State["minute"]=minute;m.State["visitor"]="";m.State["tasks"]=new List<object>();
        F(m)["opening_complete"]=true;F(m)["opening_prologue_finished"]=true;F(m)["cycle_phase"]=minute>=1200||minute<480?"night":"morning";
        C.M(m.State,"mainline_state")["stage"]=stage;
        foreach(var source in C.L(MainlineSystem.Definition(m.Content),"stages").Select(D.Map))foreach(var required in C.L(source,"requires"))F(m)[Convert.ToString(required)]=true;
        foreach(string id in new[]{"vera","lev","nina","pavel"}){var n=C.Npc(m.State,id);n["status"]="resident";n["current_task"]="";n["location"]="bedroom";}
        foreach(string resource in C.M(m.State,"resources").Keys.ToList())C.M(m.State,"resources")[resource]=100d;
        foreach(var raw in C.L(MainlineSystem.Definition(m.Content),"arrivals")){string id=D.S(D.Map(raw),"id");F(m)["event_"+id]=true;F(m)["campaign_arrival_"+id]=true;C.L(C.M(m.State,"campaign_state"),"claimed_arrivals").Add(id);}
        F(m)["mainline_return_deadline"]=13*1440+120;F(m)["mainline_protection_until"]=13*1440+1200;F(m)["mainline_pavel_protection_until"]=13*1440+1200;
        return m;
    }
    static ActionResult Act(GameModel m){var s=MainlineSystem.Stage(m.State,m.Content);var a=MainlineSystem.Options(m.State,s)[0];return m.Perform("mainline_action",C.Obj("stage",D.S(s,"id"),"action",D.S(a,"id"),"room",D.S(a,"room",D.S(s,"room"))));}
    static void SameNight()
    {
        var m=Fresh(13,1321);int now=C.Now(m.State),deadline=D.I(F(m),"mainline_return_deadline");Check(Act(m).Ok&&C.Now(m.State)==now,"minute-late start preserves current clock");Check(D.I(F(m),"mainline_return_deadline")==deadline,"minute-late start preserves agreed deadline");
        m=Fresh(13,1333);string before=Json.Stringify(m.State);Check(!Act(m).Ok&&before==Json.Stringify(m.State),"22:13 still refuses before all effects");
    }
    static void Recovery(int day,int minute,int meetingDay)
    {
        var m=Fresh(day,minute);int deadline=D.I(F(m),"mainline_return_deadline");string before=Json.Stringify(m.State);Check(!Act(m).Ok&&before==Json.Stringify(m.State),"missed window cannot start on old agreement "+day+":"+minute);
        var snap=m.MainlineSnapshot();Check(D.B(snap,"can_wait")&&D.I(snap,"wait_minutes")>0,"missed window offers clock recovery "+day+":"+minute);
        Check(D.S(snap,"objective").Contains("соглас")||D.S(snap,"step_hint").Contains("соглас"),"guidance names new agreement before recovery");
        var wait=m.Perform("mainline_wait");Check(wait.Ok,"clock recovery succeeds: "+wait.Message);Check(Id(m)=="rescue_contract","recovery requires a new contract");
        Check(D.I(m.State,"day")==meetingDay&&D.I(m.State,"minute")==1320,"recovery reaches next 22:00 without rewinding");
        Check(!D.B(F(m),"mainline_rescue_contract_agreed"),"waiting does not silently renew agreement");Check(D.I(F(m),"mainline_return_deadline")==deadline,"waiting never silently extends agreed deadline");
        int at=C.Now(m.State);Check(Act(m).Ok&&Id(m)=="rescue_departure","new contract explicitly commits recovery");
        Check(D.I(F(m),"mainline_return_deadline")==at+240,"new agreement grants its own four-hour window");Check(D.I(F(m),"mainline_protection_until")==meetingDay*1440+1200,"new agreement protects until following day 20:00");
        string path=".runtime/p1-fixes-20261012/core/recovered-"+day+"-"+minute+".json";Check(m.SaveGame(path),"rescue_departure renewed agreement saves");
        var restored=Fresh(13,1320);Check(restored.LoadGame(path)&&Id(restored)=="rescue_departure","rescue_departure renewed agreement reloads");m=restored;
        Check(Act(m).Ok&&C.Now(m.State)==at,"renewed start keeps actual meeting time");Check(Act(m).Ok&&C.Now(m.State)==at+60,"renewed route still takes a full hour");
        while(Id(m)!="rescue_return"&&D.S(m.State,"ending")==""){if(!Act(m).Ok){Check(false,"renewed route blocked at "+Id(m));return;}}
        Check(Act(m).Ok&&C.Now(m.State)==at+228,"renewed rescue returns in 3h48 without old absolute-time block");
        Check(D.I(F(m),"mainline_rescue_return_day")==meetingDay+1,"renewed return records the actual calendar day");
        Check(D.I(F(m),"mainline_return_deadline")==at+240,"route never moves renewed deadline");
    }
    static void EarlyAndStrict()
    {
        var m=Fresh(13,1319);int now=C.Now(m.State);Check(!Act(m).Ok&&C.Now(m.State)==now,"earliest departure remains 22:00");Check(m.Perform("mainline_wait").Ok&&C.Now(m.State)==now+1&&Id(m)=="rescue_departure","early wait does not enter recovery");Check(Act(m).Ok,"early wait enables normal start");
        m=Fresh(14,121,"rescue_return");F(m)["mainline_operation_active"]=true;F(m)["mainline_rescue_started"]=true;string before=Json.Stringify(m.State);Check(!Act(m).Ok&&before==Json.Stringify(m.State),"actual missed return remains strict and atomic");
        m=Fresh(14,480);before=Json.Stringify(m.State);Check(!Act(m).Ok&&before==Json.Stringify(m.State),"daylight departure still refuses atomically");
    }
    public static int Main(){try{SameNight();Recovery(13,1333,14);Recovery(14,480,14);Recovery(15,1200,15);EarlyAndStrict();}catch(Exception e){failures++;Console.WriteLine(e);}Console.WriteLine("Rescue recovery: "+checks+" checks, "+failures+" failures");return failures==0?0:1;}
}
