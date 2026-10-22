using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class ModernizationPersistenceTests
{
    static int checks, failures;
    static readonly string Root="tests/artifacts/modernization-persistence";
    static void Check(bool condition,string message){checks++;if(!condition){failures++;Console.WriteLine("FAIL: "+message);}}
    static GameModel Fresh()
    {
        var content=GameContent.Load("Assets/StreamingAssets");content["events"]=new List<object>();content["horror"]=C.Obj("enabled",false);
        var model=new GameModel(content,Path.Combine(Root,Guid.NewGuid().ToString("N")));model.NewGame();model.Perform("tutorial_start");return model;
    }
    static ActionResult Input(GameModel model,string operation,params object[] values)
    {var payload=C.Obj("operation",operation);for(int i=0;i<values.Length;i+=2)payload[(string)values[i]]=values[i+1];return model.Perform("interaction_input",payload);}
    static void PrepareGenerator(GameModel model)
    {
        Input(model,"diagnose","fault",D.S(model.InteractionSnapshot(),"fault"));Input(model,"isolate");ToolboxTestFixture.Open(model).Perform("interaction_pickup_wrench",C.Obj("source","basement_tools"));Input(model,"tool","tool","wrench");
        for(int i=0;i<6;i++){Input(model,"turn","delta",45d);Input(model,"regrip");}
        Input(model,"fuel_valve");Input(model,"load","circuit","corridor");for(int i=0;i<6;i++)Input(model,"pump");Input(model,"start");
    }
    static void CommitCallbackRoundTrip()
    {
        var model=Fresh();Check(model.Perform("interaction_begin",C.Obj("kind","generator")).Ok,"generator begins for callback save");PrepareGenerator(model);
        string session=D.S(model.InteractionSnapshot(),"id"),path=Path.Combine(Root,"commit-callback.json");bool callbackSaved=false;
        model.Changed+=()=>{if(FirstDaysSystem.PowerOn(model.State)&&D.S(model.InteractionSnapshot(),"status")=="completed")callbackSaved=model.SaveGame(path);};
        Check(model.Perform("interaction_finish",C.Obj("session",session)).Ok&&callbackSaved,"Changed callback can save the already committed generator");
        var envelope=SaveStore.Read(path);Check(D.I(envelope,"schema")==2&&C.L(C.M(C.M(envelope,"state"),"interaction_state"),"completed").Contains(session),"schema 2 commit marker exists in callback save");
        var restored=Fresh();Check(restored.LoadGame(path),"callback save reloads");int time=C.Now(restored.State);string resources=Json.Stringify(C.M(restored.State,"resources"));
        Check(restored.Perform("interaction_finish",C.Obj("session",session)).Ok&&C.Now(restored.State)==time&&Json.Stringify(C.M(restored.State,"resources"))==resources,"reloaded committed session cannot charge resources or time twice");
        Check(restored.Perform("interaction_begin",C.Obj("kind","generator")).Ok&&D.S(restored.InteractionSnapshot(),"id")!=session,"new maintenance uses a fresh session after restored commit");
        string active=D.S(restored.InteractionSnapshot(),"id"),before=Json.Stringify(restored.InteractionSnapshot());
        Check(restored.Perform("interaction_finish",C.Obj("session",session)).Ok&&Json.Stringify(restored.InteractionSnapshot())==before,"replayed old callback cannot complete a new active operation");
        Check(D.S(restored.InteractionSnapshot(),"id")==active,"new session identity survives old completion replay");
    }
    static void RadioReadySaveRoundTrip()
    {
        var model=Fresh();model.Perform("interaction_begin",C.Obj("kind","generator"));PrepareGenerator(model);model.Perform("interaction_finish",C.Obj("session",D.S(model.InteractionSnapshot(),"id")));
        Check(model.Perform("interaction_begin",C.Obj("kind","radio")).Ok,"radio begins with restored power");double frequency=D.F(model.InteractionSnapshot(),"frequency");Input(model,"tune","value",frequency);
        int time=C.Now(model.State);model.Perform("interaction_tick",C.Obj("seconds",.1d));frequency=D.F(model.InteractionSnapshot(),"frequency");Check(C.Now(model.State)==time&&D.F(model.InteractionSnapshot(),"stability")>0&&D.F(model.InteractionSnapshot(),"stability")<1,"partial tuning accumulates without advancing game time");
        string path=Path.Combine(Root,"radio-partial.json");Check(model.SaveGame(path),"partial radio saves");var restored=Fresh();Check(restored.LoadGame(path),"partial radio reloads");
        Check(D.F(restored.InteractionSnapshot(),"frequency")==frequency&&D.F(restored.InteractionSnapshot(),"stability")==D.F(model.InteractionSnapshot(),"stability"),"radio frequency and hold progress remain exact after reload");
        Track(restored);Check(D.S(restored.InteractionSnapshot(),"status")=="ready","restored radio resumes its remaining hold");
        string session=D.S(restored.InteractionSnapshot(),"id");Check(restored.Perform("interaction_cancel").Ok&&restored.SaveGame(path),"ready radio can close and save without charging time");
        var paused=Fresh();Check(paused.LoadGame(path)&&paused.InteractionSnapshot().Count==0,"closed ready radio restores outside interaction view");
        Check(paused.Perform("interaction_begin",C.Obj("kind","radio")).Ok&&D.S(paused.InteractionSnapshot(),"id")==session&&D.S(paused.InteractionSnapshot(),"status")=="ready","reopening ready radio retains session and does not require retuning");
        Check(paused.Perform("interaction_finish",C.Obj("session",session)).Ok&&paused.SaveGame(path),"restored ready radio commits and saves");
        var committed=Fresh();Check(committed.LoadGame(path),"committed radio reloads");time=C.Now(committed.State);int entries=C.L(committed.State,"journal").Count;
        Check(committed.Perform("interaction_finish",C.Obj("session",session)).Ok&&C.Now(committed.State)==time&&C.L(committed.State,"journal").Count==entries,"reloaded radio completion cannot duplicate journal observations or time");
    }
    static void NormalRepairKeepsExistingCost()
    {
        var model=Fresh();model.Perform("interaction_begin",C.Obj("kind","generator"));PrepareGenerator(model);model.Perform("interaction_finish",C.Obj("session",D.S(model.InteractionSnapshot(),"id")));
        string path=Path.Combine(Root,"maintenance-baseline.json");Check(model.SaveGame(path),"maintenance baseline saves after first startup");var direct=Fresh();Check(direct.LoadGame(path),"direct repair control restores identical baseline");
        model.Perform("interaction_begin",C.Obj("kind","generator"));PrepareGenerator(model);string session=D.S(model.InteractionSnapshot(),"id");
        Check(model.Perform("interaction_finish",C.Obj("session",session)).Ok&&direct.Perform("repair").Ok,"normal interactive and direct repair both succeed");
        Check(C.Now(model.State)==C.Now(direct.State)&&Json.Stringify(C.M(model.State,"resources"))==Json.Stringify(C.M(direct.State,"resources")),"normal interactive repair preserves existing time and resource costs including hourly consumption");
        Check(D.B(C.M(model.State,"flags"),"generator_repaired")&&model.SaveGame(path),"normal repaired state and completion marker save together");var restored=Fresh();Check(restored.LoadGame(path),"normal maintenance reloads");
        int time=C.Now(restored.State);string resources=Json.Stringify(C.M(restored.State,"resources"));
        Check(restored.Perform("interaction_finish",C.Obj("session",session)).Ok&&C.Now(restored.State)==time&&Json.Stringify(C.M(restored.State,"resources"))==resources,"normal maintenance replay after restore never charges again");
    }
    static void ReturnKeepsOrdinaryVisitorQueued()
    {
        var model=Fresh();Check(model.Perform("expedition_prepare",C.Obj("npc","vera","password","Медная чашка","detail","cup")).Ok,"Vera prepares before colliding return");
        Check(model.Perform("expedition",C.Obj("npc","vera")).Ok,"Vera leaves before visitor collision");
        foreach(var task in C.L(model.State,"tasks").Select(D.Map)){task["complication"]=true;task["finish_at"]=C.Now(model.State)+1;task["midpoint"]=C.Now(model.State);}
        model.Perform("wait",C.Obj("minutes",2));Check(D.S(model.ReturningEncounter(),"character_id")=="vera","Vera occupies locked-door return encounter");
        model.State["minute"]=1200;C.M(model.Content,"campaign")["arrivals"]=new List<object>();
        model.Content["events"]=new List<object>{C.Obj("id","qa_colliding_visitor","type","visitor","npc","lev","day",1,"minute",1200,"text","Лев ждёт у крыльца.","deadline",180)};
        model.Perform("wait",C.Obj("minutes",1));
        Check(D.S(model.State,"visitor")==""&&!D.B(C.M(model.State,"flags"),"event_qa_colliding_visitor"),"ordinary arrival stays queued while return encounter occupies the door");
        Check(D.S(model.ReturningEncounter(),"character_id")=="vera","ordinary visitor never hides or overwrites active return");
        string path=Path.Combine(Root,"return-collision.json");Check(model.SaveGame(path),"active return and queued ordinary arrival save");var restored=Fresh();restored.Content["events"]=D.Clone(model.Content)["events"];
        Check(restored.LoadGame(path)&&D.S(restored.State,"visitor")==""&&D.S(restored.ReturningEncounter(),"character_id")=="vera","door serialization survives reload");
        Check(restored.Perform("return_admit").Ok&&D.S(restored.State,"visitor")=="lev"&&restored.ReturningEncounter().Count==0,"resolving return exposes waiting ordinary visitor exactly once");
    }
    static void Track(GameModel m){for(int i=0;i<120&&D.S(m.InteractionSnapshot(),"status")!="ready";i++){m.Perform("interaction_input",C.Obj("operation","tune","value",D.F(m.InteractionSnapshot(),"frequency")));m.Perform("interaction_tick",C.Obj("seconds",.1d));}}
    public static int Main()
    {
        Directory.CreateDirectory(Root);try{CommitCallbackRoundTrip();RadioReadySaveRoundTrip();NormalRepairKeepsExistingCost();ReturnKeepsOrdinaryVisitorQueued();}catch(Exception error){failures++;Console.WriteLine("FAIL exception: "+error);}
        Console.WriteLine("Modernization persistence checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}
