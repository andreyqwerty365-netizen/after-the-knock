using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class MainlinePhysicalWorkTests
{
    static int checks,failures;
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    public static int Main()
    {
        var content=GameContent.Load("Assets/StreamingAssets");var model=new GameModel(content,Path.Combine(Path.GetTempPath(),"physical-work-"+Guid.NewGuid().ToString("N")));model.NewGame();
        var state=model.State;string originalStock=Json.Stringify(C.M(state,"resources"));MainlineSystem.Begin(state,content);C.M(state,"mainline_state")["stage"]="rescue_ready";
        Check(MainlineWorkSystem.Kind("rescue_ready","prepare_rescue")=="pack","rescue requires handling supplies");
        Check(MainlineWorkSystem.Kind("lantern_deliver","renew_missed_trial")=="","renewal is a conversation, not packing");
        Check(MainlineWorkSystem.Begin(state,"rescue_ready","prepare_rescue","storage")=="","work begins at the actual author place");
        Check(MainlineWorkSystem.Problem(state,"rescue_ready","prepare_rescue")!="","author completion blocked while work is unfinished");
        string before=Json.Stringify(state);Check(MainlineWorkSystem.Input(state,"rescue_ready","prepare_rescue","open",2)==false&&Json.Stringify(state)==before,"wrong input rejected without progress");
        Check(MainlineWorkSystem.Input(state,"rescue_ready","prepare_rescue","food",1),"ration moved into bag");
        Check(MainlineWorkSystem.Input(state,"rescue_ready","prepare_rescue","water",1),"water moved into bag");
        Check(!MainlineWorkSystem.Ready(state,"rescue_ready","prepare_rescue"),"medicine must also be packed");
        MainlineWorkSystem.Input(state,"rescue_ready","prepare_rescue","medicine",1);
        Check(MainlineWorkSystem.Ready(state,"rescue_ready","prepare_rescue"),"all authored supplies prepared");
        Check(MainlineWorkSystem.Problem(state,"rescue_ready","prepare_rescue")=="","final author choice becomes available");
        Check(Json.Stringify(C.M(state,"resources"))==originalStock,"moving items does not spend stock before commitment");
        C.M(state,"mainline_state")["stage"]="bunker_entrance";
        Check(!MainlineWorkSystem.Input(state,"rescue_ready","prepare_rescue","food",1),"stale stage input cannot mutate another stage");
        Check(MainlineWorkSystem.Begin(state,"bunker_entrance","reach_bunker","map")=="","journey begins");
        Check(!MainlineWorkSystem.Input(state,"bunker_entrance","reach_bunker","walk",10),"forged large elapsed time rejected");
        for(int i=0;i<30;i++)MainlineWorkSystem.Input(state,"bunker_entrance","reach_bunker","walk",.1);
        Check(MainlineWorkSystem.Ready(state,"bunker_entrance","reach_bunker"),"continuous physical travel completes");
        C.M(state,"mainline_state")["stage"]="denis_recording";MainlineWorkSystem.Begin(state,"denis_recording","hear_denis_recording","radio");
        MainlineWorkSystem.Input(state,"denis_recording","hear_denis_recording","tune",.2);Check(!MainlineWorkSystem.Ready(state,"denis_recording","hear_denis_recording"),"wrong frequency cannot unlock recording");
        MainlineWorkSystem.Input(state,"denis_recording","hear_denis_recording","tune",.68);Check(MainlineWorkSystem.Ready(state,"denis_recording","hear_denis_recording"),"recording requires the actual tuned dial");
        var live=new GameModel(content,Path.Combine(Path.GetTempPath(),"physical-live-"+Guid.NewGuid().ToString("N")));live.NewGame();live.Perform("opening_start",C.Obj("manual_cycle",true));live.Perform("mainline_start");
        live.State["day"]=13;live.State["minute"]=1200;live.State["generator"]=100d;
        var flags=C.M(live.State,"flags");flags["opening_complete"]=true;flags["opening_prologue_finished"]=true;flags["cycle_phase"]="night";flags["energy"]=10d;flags["energy_limit"]=10d;flags["energy_day"]=13;
        foreach(var ev in C.L(live.Content,"events").Select(D.Map))flags["event_"+D.S(ev,"id")]=true;
        foreach(var raw in C.L(MainlineSystem.Definition(live.Content),"arrivals")){var arrival=D.Map(raw);flags["event_"+D.S(arrival,"id")]=true;flags["campaign_arrival_"+D.S(arrival,"id")]=true;C.L(C.M(live.State,"campaign_state"),"claimed_arrivals").Add(D.S(arrival,"id"));}
        foreach(string id in new[]{"vera","nina","lev","pavel"}){var person=C.Npc(live.State,id);person["status"]="resident";person["location"]="bedroom";person["current_task"]="";}
        foreach(string resource in C.M(live.State,"resources").Keys.ToArray())C.M(live.State,"resources")[resource]=100d;
        C.M(live.State,"mainline_state")["stage"]="rescue_ready";
        foreach(var required in C.L(MainlineSystem.Stage(live.State,live.Content),"requires"))flags[Convert.ToString(required)]=true;
        var payload=C.Obj("stage","rescue_ready","action","prepare_rescue","room","storage");
        string atomic=Json.Stringify(live.State);var bad=C.Obj("stage","rescue_ready","action","prepare_rescue","room","kitchen");
        Check(!live.Perform("mainline_work_begin",bad).Ok&&Json.Stringify(live.State)==atomic,"wrong room begin is atomic");
        int now=C.Now(live.State);string stock=Json.Stringify(C.M(live.State,"resources"));
        Check(live.Perform("mainline_work_begin",payload).Ok,"production dispatcher begins work");
        Check(!live.Perform("mainline_action",payload).Ok,"production completion blocked before handling supplies");
        Check(live.Perform("mainline_work_input",C.Obj("stage","rescue_ready","action","prepare_rescue","input","food","value",1)).Ok,"production drag input accepted");
        Check(C.Now(live.State)==now&&Json.Stringify(C.M(live.State,"resources"))==stock&&live.Energy==10,"preparation costs no stock, time or energy");
        string save=Path.Combine(Path.GetTempPath(),"physical-progress-"+Guid.NewGuid().ToString("N")+".json");Check(live.SaveGame(save),"partial physical work saves");
        var restored=new GameModel(content,Path.Combine(Path.GetTempPath(),"physical-reload-"+Guid.NewGuid().ToString("N")));
        Check(restored.LoadGame(save)&&C.L(MainlineWorkSystem.Work(restored.State),"placed").Contains("food"),"partial work reloads without losing dragged item");
        Check(restored.Perform("mainline_work_begin",payload).Ok,"reopening work preserves progress");
        foreach(string piece in new[]{"water","medicine"})Check(restored.Perform("mainline_work_input",C.Obj("stage","rescue_ready","action","prepare_rescue","input",piece,"value",1)).Ok,"production remaining item: "+piece);
        double energy=restored.Energy;var finished=restored.Perform("mainline_action",payload);
        Check(finished.Ok&&D.S(C.M(restored.State,"mainline_state"),"stage")=="rescue_roles","physical completion commits original story once: "+finished.Message);
        Check(restored.Energy==energy-1&&C.Now(restored.State)>now,"authored completion spends visible energy and time once");
        int committedTime=C.Now(restored.State);double committedEnergy=restored.Energy;string committedStock=Json.Stringify(C.M(restored.State,"resources"));
        Check(restored.Perform("mainline_action",payload).Ok&&C.Now(restored.State)==committedTime&&restored.Energy==committedEnergy&&Json.Stringify(C.M(restored.State,"resources"))==committedStock,"repeated completed step cannot charge twice");
        restored.State["mainline_work_state"]=C.Obj();C.M(restored.State,"mainline_state")["stage"]="bunker_entrance";C.M(restored.State,"flags")["mainline_operation_active"]=true;
        Check(D.S(restored.MainlineSnapshot(),"step_hint").Contains("операции")&&!D.S(restored.MainlineSnapshot(),"step_hint").Contains("кухон"),"bunker guidance stays with the rescue group rather than house rooms");
        model.NewGame();MainlineSystem.Begin(model.State,content);C.M(model.State,"mainline_state")["stage"]="pavel_useful";
        var unseen=model.MainlineSnapshot();Check(!D.S(unseen,"title").Contains("Павел")&&!C.L(unseen,"actions").Select(D.Map).Any(a=>D.S(a,"text").Contains("Павл")),"overview title and buttons hide unknown visitor identity");
        Console.WriteLine("Mainline physical work: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
