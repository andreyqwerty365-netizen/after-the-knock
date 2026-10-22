using System;
using AfterTheKnock;
public static class PrologueDoorTests
{
    static int failures;
    static void Need(bool ok,string label){if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    public static int Main()
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/prologue-door/save");m.NewGame();m.Perform("opening_start");
        Need(!m.Perform("prologue_open",C.Obj("delta",20d)).Ok,"locked door cannot be pulled open");
        m.Perform("prologue_latch",C.Obj("operation","pin"));m.Perform("prologue_latch",C.Obj("operation","turn","delta",55d));m.Perform("prologue_latch",C.Obj("operation","turn","delta",55d));m.Perform("prologue_latch",C.Obj("operation","slide"));
        Need(m.Perform("prologue_open",C.Obj("delta",20d)).Ok,"unlocked door responds to player pull");
        Need(D.F(C.M(m.State,"flags"),"opening_door_angle")==20,"pull stores physical door angle");
        string before=Json.Stringify(m.State);Need(!m.Perform("prologue_open",C.Obj("delta",double.NaN)).Ok&&before==Json.Stringify(m.State),"invalid pull is atomic");
        Need(m.Perform("prologue_open",C.Obj("delta",-10d)).Ok&&D.F(C.M(m.State,"flags"),"opening_door_angle")==10,"door follows reverse drag too");
        m.Perform("prologue_open",C.Obj("delta",55d));Need(D.F(C.M(m.State,"flags"),"opening_door_angle")==65,"door opens far enough for passage");
        Need(m.SaveGame("tests/artifacts/prologue-door/pulled.json"),"partial interaction saves");var loaded=new GameModel(m.Content,"unused");Need(loaded.LoadGame("tests/artifacts/prologue-door/pulled.json")&&D.F(C.M(loaded.State,"flags"),"opening_door_angle")==65,"continue restores opening angle");
        Console.WriteLine("PrologueDoor: "+failures+" failures");return failures==0?0:1;
    }
}
