using System;
using System.IO;
using System.Collections.Generic;
using AfterTheKnock;
public static class InteractionTests
{
    static int checks,failures;
    static void Check(bool value,string label){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
    static GameModel New(){var c=GameContent.Load("Assets/StreamingAssets");c["events"]=new List<object>();var m=new GameModel(c,Path.Combine(Path.GetTempPath(),"interaction-"+Guid.NewGuid().ToString("N")));m.NewGame();m.Perform("tutorial_start");return m;}
    static ActionResult Input(GameModel m,string operation,params object[] values){var p=C.Obj("operation",operation);for(int i=0;i<values.Length;i+=2)p[(string)values[i]]=values[i+1];return m.Perform("interaction_input",p);}
    static Dictionary<string,object> Snapshot(GameModel m){return m.InteractionSnapshot();}
    static void Prepare(GameModel m){Input(m,"diagnose","fault",D.S(Snapshot(m),"fault"));Input(m,"isolate");ToolboxTestFixture.Open(m).Perform("interaction_pickup_wrench",C.Obj("source","basement_tools"));Input(m,"tool","tool","wrench");for(int i=0;i<6;i++){Input(m,"turn","delta",45d);Input(m,"regrip");}Input(m,"fuel_valve");Input(m,"load","circuit","corridor");for(int i=0;i<6;i++)Input(m,"pump");Input(m,"start");}
    static void Track(GameModel m){for(int i=0;i<120&&D.S(m.InteractionSnapshot(),"status")!="ready";i++){m.Perform("interaction_input",C.Obj("operation","tune","value",D.F(m.InteractionSnapshot(),"frequency")));m.Perform("interaction_tick",C.Obj("seconds",.1d));}}
    public static int Main()
    {
        var m=New();int now=C.Now(m.State);double fuel=D.F(C.M(m.State,"resources"),"fuel");
        Check(m.Perform("interaction_begin",C.Obj("kind","generator")).Ok,"begin generator");
        Check(!Input(m,"start").Ok&&C.Now(m.State)==now,"unsafe start refuses without cost");
        Input(m,"diagnose","fault",D.S(Snapshot(m),"fault"));Input(m,"isolate");ToolboxTestFixture.Open(m).Perform("interaction_pickup_wrench",C.Obj("source","basement_tools"));Input(m,"tool","tool","wrench");
        Input(m,"turn","delta",-45d);Check(D.F(Snapshot(m),"tightening")==0,"backward wrench never tightens");
        Input(m,"turn","delta",45d);Input(m,"turn","delta",45d);Check(D.F(Snapshot(m),"tightening")==60,"stroke limit requires regrip");
        string before=Json.Stringify(m.State);Check(!Input(m,"turn","delta",double.NaN).Ok&&Json.Stringify(m.State)==before,"nonfinite input is atomic");
        Check(m.Perform("interaction_cancel").Ok&&C.Now(m.State)==now&&D.F(C.M(m.State,"resources"),"fuel")==fuel,"cancel costs nothing");
        Check(m.Perform("interaction_begin",C.Obj("kind","generator")).Ok&&D.F(Snapshot(m),"tightening")==60,"resume retains steps");
        Prepare(m);Check(D.S(Snapshot(m),"status")=="ready","manual preparation makes ready");string session=D.S(Snapshot(m),"id");
        Check(m.Perform("interaction_finish",C.Obj("session",session)).Ok&&FirstDaysSystem.PowerOn(m.State),"finish commits startup through core");
        int after=C.Now(m.State);fuel=D.F(C.M(m.State,"resources"),"fuel");Check(m.Perform("interaction_finish",C.Obj("session",session)).Ok&&C.Now(m.State)==after&&D.F(C.M(m.State,"resources"),"fuel")==fuel,"double finish is idempotent");
        m.Perform("interaction_begin",C.Obj("kind","generator"));Input(m,"diagnose","fault",D.S(Snapshot(m),"fault"));Input(m,"isolate");Input(m,"pump");double pressure=D.F(Snapshot(m),"pressure");m.Perform("interaction_tick",C.Obj("seconds",2d));Check(D.F(Snapshot(m),"pressure")<pressure,"pressure falls without pumping");
        m.Perform("interaction_cancel");m.Perform("interaction_begin",C.Obj("kind","radio"));Check(!m.Perform("interaction_finish",C.Obj("session",D.S(Snapshot(m),"id"))).Ok,"untuned radio cannot finish");
        Track(m);Check(D.F(Snapshot(m),"stability")>=1,"correct tuned signal held steadily");
        session=D.S(Snapshot(m),"id");Check(m.Perform("interaction_finish",C.Obj("session",session)).Ok,"radio uses same committed session foundation");after=C.Now(m.State);m.Perform("interaction_finish",C.Obj("session",session));Check(C.Now(m.State)==after,"radio time commits once");
        m.Perform("interaction_begin",C.Obj("kind","generator"));Input(m,"pump");string save=Path.Combine(Path.GetTempPath(),"interaction-save-"+Guid.NewGuid().ToString("N")+".json");
        try{Check(m.SaveGame(save),"save unfinished operation");var loaded=New();Check(loaded.LoadGame(save)&&Json.Stringify(loaded.InteractionSnapshot())==Json.Stringify(Snapshot(m)),"load preserves unfinished steps exactly");}finally{if(File.Exists(save))File.Delete(save);if(File.Exists(save+".bak"))File.Delete(save+".bak");}
        m=New();m.Perform("interaction_begin",C.Obj("kind","generator"));Prepare(m);C.M(m.State,"resources")["fuel"]=0d;before=Json.Stringify(m.State);Check(!m.Perform("interaction_finish",C.Obj("session",D.S(Snapshot(m),"id"))).Ok&&before==Json.Stringify(m.State),"unavailable resource finish rolls back atomically");
        m=New();m.Perform("interaction_begin",C.Obj("kind","generator"));Prepare(m);m.Perform("interaction_finish",C.Obj("session",D.S(Snapshot(m),"id")));
        C.M(C.M(m.State,"modernization"),"variants")["generator"]="line_overload";m.Perform("interaction_begin",C.Obj("kind","generator"));Input(m,"diagnose","fault","overload");Input(m,"isolate");Input(m,"load","circuit","infirmary");for(int i=0;i<5;i++)Input(m,"pump");Input(m,"start");
        Check(m.Perform("interaction_finish",C.Obj("session",D.S(Snapshot(m),"id"))).Ok&&D.S(C.M(m.State,"flags"),"power_route")=="infirmary","overload repair commits the chosen remaining circuit");
        Console.WriteLine("Interaction: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
