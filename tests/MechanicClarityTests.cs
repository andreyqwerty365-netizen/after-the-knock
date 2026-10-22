using System;
using System.IO;
using System.Collections.Generic;
using AfterTheKnock;
public static class MechanicClarityTests
{
    static int checks,failures;
    static void Check(bool condition,string message){checks++;if(!condition){failures++;Console.WriteLine("FAIL: "+message);}}
    static GameModel New(){var c=GameContent.Load("Assets/StreamingAssets");c["events"]=new List<object>();var m=new GameModel(c,Path.Combine(Path.GetTempPath(),"clarity-"+Guid.NewGuid().ToString("N")));m.NewGame();m.Perform("tutorial_start");return m;}
    static void Input(GameModel m,string operation,params object[] fields){var p=C.Obj("operation",operation);for(int i=0;i<fields.Length;i+=2)p[(string)fields[i]]=fields[i+1];Check(m.Perform("interaction_input",p).Ok,"generator input "+operation);}
    static void Track(GameModel m){for(int i=0;i<120&&D.S(m.InteractionSnapshot(),"status")!="ready";i++){m.Perform("interaction_input",C.Obj("operation","tune","value",D.F(m.InteractionSnapshot(),"frequency")));m.Perform("interaction_tick",C.Obj("seconds",.1d));}}
    public static int Main()
    {
        var m=New();m.Perform("interaction_begin",C.Obj("kind","generator"));
        Input(m,"diagnose","fault","fastening");Input(m,"isolate");ToolboxTestFixture.Open(m).Perform("interaction_pickup_wrench",C.Obj("source","basement_tools"));Input(m,"tool","tool","wrench");
        for(int i=0;i<6;i++){Input(m,"turn","delta",45d);Input(m,"regrip");}for(int i=0;i<5;i++)Input(m,"pump");Input(m,"start");
        Check(m.Perform("interaction_finish",C.Obj("session",D.S(m.InteractionSnapshot(),"id"))).Ok,"first generator repair commits");
        double condition=D.F(m.State,"generator");Check(condition==100&&D.B(C.M(m.State,"flags"),"generator_repaired"),"first completed repair restores full condition");
        int minute=C.Now(m.State);m.Perform("interaction_begin",C.Obj("kind","generator"));Check(D.F(m.State,"generator")==condition&&C.Now(m.State)==minute,"reopening generator never damages it or advances time");m.Perform("interaction_cancel");
        m.Perform("interaction_begin",C.Obj("kind","radio"));double frequency=D.F(m.InteractionSnapshot(),"frequency");Track(m);frequency=D.F(m.InteractionSnapshot(),"frequency");
        Check(D.S(m.InteractionSnapshot(),"status")=="ready","radio locks after clean signal");
        Check(m.Perform("interaction_input",C.Obj("operation","tune","value",frequency+.001)).Ok&&D.S(m.InteractionSnapshot(),"status")=="ready","dial remains usable after radio signal locks");
        Check(m.Perform("interaction_input",C.Obj("operation","tune","value",0d)).Ok&&D.S(m.InteractionSnapshot(),"status")=="ready"&&D.F(m.InteractionSnapshot(),"stability")==1,"moving away from station preserves the completed report");
        Track(m);frequency=D.F(m.InteractionSnapshot(),"frequency");m.Perform("interaction_begin",C.Obj("kind","generator"));m.Perform("interaction_begin",C.Obj("kind","radio"));
        Check(D.S(m.InteractionSnapshot(),"status")=="ready","switching to another object preserves ready radio");
        string before=Json.Stringify(m.State);Check(!m.Perform("assign",C.Obj("npc","vera","task","cook","room","bedroom")).Ok&&before==Json.Stringify(m.State),"bedroom cannot start cooking and rejected command is atomic");
        Check(!m.Perform("ration",C.Obj("mode","full","room","storage")).Ok,"rations belong to kitchen");
        Check(m.Perform("assign",C.Obj("npc","vera","task","rest","room","bedroom")).Ok,"bedroom offers rest");
        m=New();Check(m.Perform("assign",C.Obj("npc","vera","task","rest","room","infirmary")).Ok&&D.S(C.Npc(m.State,"vera"),"location")=="infirmary","resting on medical couch keeps resident in infirmary");
        string save=Path.Combine(Path.GetTempPath(),"clarity-rest-"+Guid.NewGuid().ToString("N")+".json");
        try{Check(m.SaveGame(save),"couch rest saves");var loaded=New();Check(loaded.LoadGame(save)&&D.S(C.Npc(loaded.State,"vera"),"location")=="infirmary","couch rest location survives save load");}finally{if(File.Exists(save))File.Delete(save);if(File.Exists(save+".bak"))File.Delete(save+".bak");}
        Console.WriteLine("Mechanic clarity: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
