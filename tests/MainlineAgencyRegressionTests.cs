using System;
using System.Linq;
using System.Collections.Generic;
using AfterTheKnock;

public static class MainlineAgencyRegressionTests
{
    static int checks,failures,serial;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(string stage="early_facts")
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline-agency/"+(++serial));m.NewGame();
        m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("mainline_start");F(m)["opening_complete"]=true;F(m)["opening_prologue_finished"]=true;
        m.State["day"]=5;m.State["minute"]=1200;F(m)["cycle_phase"]="night";C.M(m.State,"mainline_state")["stage"]=stage;
        foreach(var flag in C.L(MainlineSystem.Stage(m.State,m.Content),"requires"))F(m)[Convert.ToString(flag)]=true;
        foreach(string id in new[]{"lev","nina","mark","pavel"}){C.Npc(m.State,id)["status"]="resident";C.Npc(m.State,id)["current_task"]="";}
        foreach(var arrival in C.L(MainlineSystem.Definition(m.Content),"arrivals")){string id=D.S(D.Map(arrival),"id");C.L(C.M(m.State,"campaign_state"),"claimed_arrivals").Add(id);F(m)["campaign_arrival_"+id]=true;F(m)["event_"+id]=true;}
        if(stage=="early_facts"){ foreach(string id in new[]{"lev","nina"}) foreach(var clue in MainlineSystem.ClueOptions(m.State,m.MainlineSnapshot(),id)) Check(m.Perform("mainline_clue",C.Obj("npc",id,"clue",D.S(clue,"id"),"room",D.S(C.Npc(m.State,id),"location"))).Ok,"actual preliminary interview: "+id); Check(m.Perform("mainline_compare",C.Obj("room","infirmary")).Ok,"actual preliminary comparison"); }
        return m;
    }
    static Dictionary<string,object> P(GameModel m,string action,string room=null)=>C.Obj("stage",D.S(C.M(m.State,"mainline_state"),"stage"),"action",action,"room",room??D.S(MainlineSystem.Stage(m.State,m.Content),"room"));
    static void SupplyCooperation()
    {
        foreach(string guest in new[]{"lev","nina","mark","pavel"})
        {
            var m=Fresh(guest=="pavel"?"pavel_useful":"early_facts");m.State["visitor"]=guest;C.Npc(m.State,guest)["status"]="outside";
            var result=m.Perform("door_supply");Check(result.Ok,"supplies are a real non-resident option for "+guest);
            Check(!C.IsResident(C.Npc(m.State,guest)),guest+" receives aid without being settled inside");
            var step=m.Perform("mainline_action",P(m,guest=="pavel"?"put_pavel_on_accounts":"check_early_facts"));Check(step.Ok,"outside cooperation keeps authored stage reachable: "+guest+"; "+step.Message);
        }
    }
    static void RefusalRecovery()
    {
        var m=Fresh();m.State["visitor"]="mark";C.Npc(m.State,"mark")["status"]="outside";
        Check(m.Perform("door_refuse").Ok,"refusal is accepted after the tutorial");
        var stage=m.MainlineSnapshot();var contact=C.L(stage,"actions").Select(D.Map).FirstOrDefault(a=>D.S(a,"id")=="contact_mark");
        Check(contact!=null&&D.B(contact,"available"),"plan exposes a workable way to renew contact after refusal");
        if(contact==null)return;
        int at=C.Now(m.State);double food=D.F(C.M(m.State,"resources"),"food");
        Check(m.Perform("mainline_action",P(m,"contact_mark",D.S(contact,"room"))).Ok,"renewing contact actually works");
        Check(C.Now(m.State)>at&&D.F(C.M(m.State,"resources"),"food")<food,"renewing contact has visible time and supply cost");
        Check(!C.IsResident(C.Npc(m.State,"mark")),"renewal does not secretly admit the refused person");
        Check(m.Perform("mainline_action",P(m,"check_early_facts")).Ok,"renewed cooperation removes the story softlock");
        Check(m.SaveGame("tests/artifacts/mainline-agency/cooperation.json"),"new cooperation survives save validation");
        var loaded=Fresh();Check(loaded.LoadGame("tests/artifacts/mainline-agency/cooperation.json"),"cooperation save reloads");
    }
    static void IndoorPlan()
    {
        var m=Fresh();m.State["day"]=2;m.State["minute"]=500;F(m)["cycle_phase"]="morning";C.Npc(m.State,"mark")["status"]="outside";
        var stage=m.MainlineSnapshot();Check(!D.S(stage,"objective").Contains("Марк")&&!D.S(stage,"objective").Contains("ран"),"plan does not reveal the absent guest or his wound");
        string reason=D.S(D.Map(C.L(stage,"actions")[0]),"problem");Check(!reason.Contains("солнеч")&&!reason.Contains("Выходим"),"indoor work explains missing participants rather than outdoor sunlight");
        C.Npc(m.State,"mark")["status"]="resident";reason=D.S(D.Map(C.L(m.MainlineSnapshot(),"actions")[0]),"problem");
        Check(!reason.Contains("солнеч")&&!reason.Contains("Выходим"),"an indoor night schedule has an indoor explanation");
    }
    static void DepartureAgency()
    {
        var safe=Fresh("delayed_departure");var scout=Fresh("delayed_departure");safe.State["day"]=scout.State["day"]=3;
        Check(safe.Perform("mainline_action",P(safe,"delay_for_house")).Ok,"house preparation choice works");
        Check(scout.Perform("mainline_action",P(scout,"delay_without_confession")).Ok,"actual departure choice works with legacy ID");
        Check(D.B(F(safe),"mainline_departure_delayed")&&!D.B(F(scout),"mainline_departure_delayed"),"both departure choices no longer force postponement");
        Check(C.Now(safe.State)!=C.Now(scout.State)||Json.Stringify(C.M(safe.State,"resources"))!=Json.Stringify(C.M(scout.State,"resources")),"departure alternatives produce different mechanical consequences");
    }
    static void ContactAgency()
    {
        var honest=Fresh("bunker_windows");var candid=Fresh("bunker_windows");honest.State["day"]=candid.State["day"]=2;
        Check(honest.Perform("mainline_action",P(honest,"bunker_truth")).Ok&&candid.Perform("mainline_action",P(candid,"bunker_admit_fear")).Ok,"both radio answers are playable");
        Check(D.F(C.Npc(honest.State,"vera"),"trust")!=D.F(C.Npc(candid.State,"vera"),"trust")||D.F(ModernizationSystem.Entity(honest.State,"denis"),"trust")!=D.F(ModernizationSystem.Entity(candid.State,"denis"),"trust"),"radio answers affect relationships differently");
        var isolated=Fresh();isolated.State["visitor"]="nina";C.Npc(isolated.State,"nina")["status"]="outside";
        Check(isolated.Perform("door_isolate").Ok,"quarantine is a real alternative to ordinary admission");
        Check(isolated.Perform("mainline_action",P(isolated,"check_early_facts")).Ok,"quarantined helper can attend the controlled story consultation");
    }
    static void DelayConsequences()
    {
        var m=Fresh("bunker_windows");m.State["day"]=2;m.State["minute"]=1200;
        double health=D.F(ModernizationSystem.Entity(m.State,"denis"),"health");double trust=D.F(C.Npc(m.State,"vera"),"trust");
        MainlineSystem.Tick(m.State,m.Content);m.State["day"]=3;MainlineSystem.Tick(m.State,m.Content);
        Check(D.F(ModernizationSystem.Entity(m.State,"denis"),"health")<health||D.F(C.Npc(m.State,"vera"),"trust")<trust,"missed early obligations have a real consequence");
        string once=Json.Stringify(m.State);MainlineSystem.Tick(m.State,m.Content);Check(once==Json.Stringify(m.State),"a missed day is not charged every simulation tick");
        Check(C.L(m.State,"journal").Select(D.Map).Any(e=>D.S(e,"id").StartsWith("mainline_delay_")),"delay consequence is explained in the journal");
        m.State["day"]=5;MainlineSystem.Tick(m.State,m.Content);double weakened=D.F(ModernizationSystem.Entity(m.State,"denis"),"health");
        Check(m.Perform("mainline_action",P(m,"bunker_truth")).Ok&&D.F(ModernizationSystem.Entity(m.State,"denis"),"health")<35&&D.F(ModernizationSystem.Entity(m.State,"denis"),"health")<=weakened,"late first contact does not erase the accumulated harm");
    }
    static void WaitQuote()
    {
        var m=Fresh("pharmacy_hint");m.State["day"]=2;m.State["minute"]=500;F(m)["cycle_phase"]="morning";
        Check(D.I(m.MainlineSnapshot(),"wait_minutes")==2*1440+1200-500,"plan quotes the same scheduled wait used by the wait command");
    }
    static void RehearsalContinuity()
    {
        var m=Fresh("recording_dispute");F(m)["mainline_route_rehearsed"]=true;
        var choices=C.L(m.MainlineSnapshot(),"actions").Select(D.Map).ToList();
        Check(choices.All(a=>!D.S(a,"result").Contains("отказался от подготовленного выхода")&&!D.S(a,"result").Contains("собственной отменой выхода")),"later conversation respects the actual day-three departure");
        m=Fresh("upper_route_check");F(m)["mainline_route_rehearsed"]=true;
        Check(D.I(D.Map(C.L(m.MainlineSnapshot(),"actions")[0]),"duration")<90,"prior rehearsal saves time on the later detailed route inspection");
    }
    public static int Main()
    {
        try{SupplyCooperation();RefusalRecovery();IndoorPlan();DepartureAgency();ContactAgency();DelayConsequences();WaitQuote();RehearsalContinuity();}
        catch(Exception e){failures++;Console.WriteLine(e);}
        Console.WriteLine("Mainline agency regression checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}
