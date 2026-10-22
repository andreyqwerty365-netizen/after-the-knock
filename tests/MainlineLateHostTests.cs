using System;
using System.Linq;
using System.Collections.Generic;
using AfterTheKnock;
public static class MainlineLateHostTests
{
    static int checks,failures;
    static void Check(bool ok,string text){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+text);}}
    static GameModel Fresh(string id,int? minute=null)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/late-host/"+Guid.NewGuid().ToString("N"));m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("mainline_start");
        C.M(m.State,"mainline_state")["stage"]=id;var s=MainlineSystem.Stage(m.State,m.Content);var a=C.L(s,"actions").Select(D.Map).First();
        m.State["day"]=Math.Max(D.I(s,"day_min"),D.I(a,"at_day"));m.State["minute"]=minute??(id=="enforce_contract"?108:Math.Max(1200,D.I(a,"at_minute")));m.State["visitor"]="";m.State["tasks"]=new List<object>();var f=C.M(m.State,"flags");f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["cycle_phase"]="night";
        foreach(string key in C.M(m.State,"resources").Keys.ToList())C.M(m.State,"resources")[key]=100d;
        foreach(string person in new[]{"vera","lev","nina","mark","pavel"}){var n=C.Npc(m.State,person);n["status"]="resident";n["location"]="kitchen";n["current_task"]="";}
        foreach(var person in C.L(s,"residents").Concat(C.L(a,"residents")))MainlineSystem.UpdatePerson(m.State,Convert.ToString(person),C.Obj("status","resident","location","kitchen","current_task",""));
        foreach(string person in new[]{"denis","mikhail","olga"})MainlineSystem.UpdatePerson(m.State,person,C.Obj("status","resident","location","bedroom","current_task",""));
        foreach(var required in C.L(s,"requires").Concat(C.L(a,"requires")))f[Convert.ToString(required)]=true;
        f["mainline_trial_deadline"]=C.Now(m.State)+60;f["mainline_return_deadline"]=13*1440+120;
        return m;
    }
    static ActionResult Apply(GameModel m,string action=null)
    {
        var s=MainlineSystem.Stage(m.State,m.Content);var a=MainlineSystem.Options(m.State,s).First(x=>action==null||D.S(x,"id")==action);
        string stageId=D.S(s,"id"),actionId=D.S(a,"id"),kind=MainlineWorkSystem.Kind(stageId,actionId);
        if(kind!=""){
            Check(MainlineWorkSystem.Begin(m.State,stageId,actionId,"door")=="","actual host handover starts");
            foreach(string piece in MainlineWorkSystem.Pieces(stageId,kind))Check(MainlineWorkSystem.Input(m.State,stageId,actionId,piece,1),"physical host piece is placed: "+piece);
        }
        return m.Perform("mainline_action",C.Obj("stage",D.S(s,"id"),"action",D.S(a,"id"),"room","door"));
    }
    public static int Main()
    {
        try{
            foreach(string id in new[]{"mimic_warning","lantern_offer","lantern_deliver","host_admission","pavel_fear","rescue_contract","enforce_contract","pavel_evidence","after_round"}){
                var m=Fresh(id);var s=MainlineSystem.Stage(m.State,m.Content);
                Check(MainlineSystem.WorldHost(m.State,s),id+" is a real host encounter");
                MainlineSystem.Tick(m.State,m.Content);Check(D.B(C.M(m.State,"flags"),"mainline_host_waiting"),id+" exposes pending knock");
                Check(D.S(m.State,"ending")=="",id+" cannot finish without an answer");
                var result=Apply(m);Check(result.Ok,id+" retains the authored decision: "+result.Message);
                var next=m.MainlineSnapshot();Check(!D.B(C.M(m.State,"flags"),"mainline_host_waiting")||D.S(next,"id")!=id&&D.B(next,"world_host")&&C.L(next,"actions").Select(D.Map).Any(a=>D.B(a,"available")),id+" consumes its own knock and only exposes a valid next meeting");
            }
            var final=Fresh("after_round",1100);var waited=final.Perform("mainline_wait");Check(waited.Ok,"clock waits for final knock");
            Check(D.S(final.State,"ending")==""&&D.S(C.M(final.State,"mainline_state"),"stage")=="after_round","waiting never confirms the final answer");
            MainlineSystem.Tick(final.State,final.Content);Check(D.S(final.State,"ending")=="","idle ticks preserve pending final knock");
            Check(Apply(final).Ok&&D.S(final.State,"ending")=="mainline_round","explicit final door answer ends the authored round");
            int now=C.Now(final.State);string before=Json.Stringify(final.State);Apply(final);Check(C.Now(final.State)==now&&before==Json.Stringify(final.State),"repeat final answer cannot spend time or effects twice");
            var expired=Fresh("lantern_deliver");C.M(expired.State,"flags")["mainline_trial_deadline"]=C.Now(expired.State)-1;
            Check(MainlineSystem.WorldHost(expired.State,MainlineSystem.Stage(expired.State,expired.Content)),"missed lantern delivery still exposes the host and renewal choice");
            Check(Apply(expired,"renew_missed_trial").Ok,"renewal choice survives the host presentation");
            var visitor=Fresh("mimic_warning");visitor.State["visitor"]="nina";Check(!MainlineSystem.WorldHost(visitor.State,MainlineSystem.Stage(visitor.State,visitor.Content)),"host cannot replace another waiting guest");
            Check(MainlineSystem.Problem(visitor.State,"wait")!="","a normal guest still requires an answer before waiting");
            var pause=Fresh("lantern_deliver");MainlineSystem.Tick(pause.State,pause.Content);
            foreach(string command in new[]{"wait","sleep","sleep_until","read_book","mainline_work_begin","mainline_work_input"})Check(MainlineSystem.Problem(pause.State,command)=="","authored host permits deliberate pause or real handover: "+command);
            pause.State["visitor"]="nina";Check(MainlineSystem.Problem(pause.State,"wait")!="","pending host flag cannot bypass a real NPC encounter");
            var deferred=Fresh("lantern_deliver");MainlineSystem.Tick(deferred.State,deferred.Content);int pausedAt=C.Now(deferred.State);
            Check(deferred.Perform("mainline_host_defer").Ok,"player explicitly defers a known host knock");
            Check(!MainlineSystem.RequiredGuest(deferred.State)&&D.B(C.M(deferred.State,"flags"),"mainline_host_waiting"),"deferral preserves the knock without repeatedly interrupting rest");
            Check(deferred.Perform("sleep_until",C.Obj("target","morning")).Ok&&C.Now(deferred.State)>pausedAt+1,"intentional rest progresses beyond a single minute");
            Check(deferred.Perform("sleep_until",C.Obj("target","evening")).Ok,"deferral permits ordinary daytime rest");
            Check(deferred.Perform("read_book").Ok,"deferred meeting can be revisited after the real next sunset");
            Check(Apply(deferred,"renew_missed_trial").Ok&&!D.B(C.M(deferred.State,"flags"),"mainline_host_deferred"),"answering the deferred meeting clears deferral for the next encounter");
            var handover=Fresh("lantern_deliver");MainlineSystem.Tick(handover.State,handover.Content);int handoverTime=C.Now(handover.State);string stock=Json.Stringify(C.M(handover.State,"resources"));
            Check(MainlineWorkSystem.Begin(handover.State,"lantern_deliver","deliver_journal_page","door")=="","pending host accepts the physical handover session");
            Check(MainlineSystem.WorldHost(handover.State,MainlineSystem.Stage(handover.State,handover.Content)),"pending host remains visible during unfinished handover");
            MainlineSystem.Tick(handover.State,handover.Content);Check(D.B(C.M(handover.State,"flags"),"mainline_host_waiting"),"unfinished handover cannot consume the knock on a tick");
            Check(C.Now(handover.State)==handoverTime&&stock==Json.Stringify(C.M(handover.State,"resources")),"preparing the physical handover spends no time or resources");
        }catch(Exception e){failures++;Console.WriteLine(e);}
        Console.WriteLine("Late host checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}
