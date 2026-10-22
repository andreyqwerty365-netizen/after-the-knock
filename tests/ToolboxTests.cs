using System;
using System.IO;
using System.Collections.Generic;
using AfterTheKnock;
public static class ToolboxTests
{
    static int checks, failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static GameModel New(){var c=GameContent.Load("Assets/StreamingAssets");c["events"]=new List<object>();var m=new GameModel(c,Path.Combine(Path.GetTempPath(),"toolbox-"+Guid.NewGuid().ToString("N")));m.NewGame();m.Perform("tutorial_start");return m;}
    static ActionResult Move(GameModel m,string part,object value){return m.Perform("interaction_toolbox",C.Obj("source","basement_tools","part",part,"value",value));}
    static ActionResult Take(GameModel m){return m.Perform("interaction_pickup_wrench",C.Obj("source","basement_tools"));}
    public static int Main()
    {
        var m=New();int minute=D.I(m.State,"minute");string resources=Json.Stringify(C.M(m.State,"resources"));
        Check(!Take(m).Ok,"closed toolbox prevents taking hidden wrench");
        Check(!Move(m,"lid",1d).Ok,"both closed latches hold lid");
        Check(Move(m,"left",true).Ok&&!Move(m,"lid",1d).Ok,"one released latch is insufficient");
        Check(!Move(m,"right","yes").Ok&&!Move(m,"lid",double.NaN).Ok&&!Move(m,"tray",2d).Ok,"invalid physical input does not corrupt saved state");
        Check(Move(m,"right",true).Ok&&Move(m,"lid",.45d).Ok,"released latches allow partial lid movement");
        Check(!Move(m,"tray",1d).Ok&&!Move(m,"left",false).Ok,"tray and latches respect partly raised lid");
        string save=Path.Combine(Path.GetTempPath(),"toolbox-save-"+Guid.NewGuid().ToString("N")+".json");
        try {m.SaveGame(save);var loaded=New();Check(loaded.LoadGame(save)&&Math.Abs(D.F(C.M(loaded.State,"flags"),"toolbox_lid")-.45d)<.001,"unfinished lid and latches survive real save reload");m=loaded;}
        finally {foreach(string suffix in new[]{"",".bak"})if(File.Exists(save+suffix))File.Delete(save+suffix);}
        Check(Move(m,"lid",1d).Ok&&!Take(m).Ok,"open lid still leaves wrench beneath tray");
        Check(Move(m,"tray",.4d).Ok&&!Take(m).Ok,"partial tray lift does not reveal accessible wrench");
        Check(Move(m,"tray",1d).Ok&&Take(m).Ok&&D.B(C.M(m.State,"flags"),"generator_wrench_owned"),"player removes tray and takes existing story wrench");
        Check(Take(m).Ok,"repeated pickup remains idempotent");
        Check(!Move(m,"lid",0d).Ok&&Move(m,"tray",0d).Ok&&Move(m,"lid",0d).Ok&&Move(m,"left",false).Ok&&Move(m,"right",false).Ok,"tray must return before lid and latches can close");
        Check(D.I(m.State,"minute")==minute&&Json.Stringify(C.M(m.State,"resources"))==resources,"soft mistakes and hand motions cost no hidden time or supplies");
        m.Perform("interaction_begin",C.Obj("kind","generator"));m.Perform("interaction_input",C.Obj("operation","isolate"));Check(m.Perform("interaction_input",C.Obj("operation","tool","tool","wrench")).Ok,"physical pickup feeds existing generator mechanic");
        var opening=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.Combine(Path.GetTempPath(),"toolbox-opening-"+Guid.NewGuid().ToString("N")));opening.NewGame();opening.Perform("opening_start",C.Obj("manual_cycle",true));
        Check(!Move(opening,"left",true).Ok,"toolbox preserves first-day story order");
        Console.WriteLine("Toolbox: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
