using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class HorrorTests
{
    static int checks, failures;
    static Dictionary<string,object> content;
    static void Check(bool value,string label){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
    static GameModel New(bool events=false)
    {
        var data=D.Clone(content);if(!events)data["events"]=new List<object>();
        var m=new GameModel(data,Path.Combine("tests/artifacts/horror",Guid.NewGuid().ToString("N")));m.NewGame();return m;
    }
    static Dictionary<string,object> H(GameModel m)=>C.M(m.State,"horror_state");
    public static int Main()
    {
        content=GameContent.Load("Assets/StreamingAssets");
        Check(D.B(C.M(content,"horror"),"enabled"),"horror package is loaded into the campaign");
        var m=New();
        Check(D.S(H(m),"active")=="echo","first unexplained sound is present immediately");
        var veraReactions=C.M(C.M(C.M(content,"horror"),"npc_lines"),"vera");
        string echoReaction=D.S(veraReactions,"echo");
        Check(echoReaction!=""&&echoReaction!=D.S(veraReactions,"calm")&&D.S(CharacterStorySystem.ContextualFallback(m.State,content,"vera"),"opening")==echoReaction,"residents react to the current house anomaly rather than using the calm fallback");
        string before=Json.Stringify(m.State);
        Check(!m.Perform("countermeasure",C.Obj("method","radio")).Ok&&before==Json.Stringify(m.State),"a countermeasure requires listening first and refusal is atomic");
        int minute=D.I(m.State,"minute");
        Check(m.Perform("listen").Ok&&D.I(m.State,"minute")==minute+3&&D.B(H(m),"observed"),"listening reveals evidence in three game minutes");
        Check(C.L(m.State,"journal").Select(D.Map).Any(x=>D.S(x,"id").StartsWith("house_clue_")),"listening records a persistent actionable clue");
        before=Json.Stringify(m.State);
        Check(!m.Perform("listen").Ok&&before==Json.Stringify(m.State),"repeated listening cannot farm benefits or time");
        before=Json.Stringify(m.State);
        Check(!m.Perform("countermeasure",C.Obj("method","unknown")).Ok&&before==Json.Stringify(m.State),"unknown response is atomic");
        double threat=D.F(H(m),"pressure");
        Check(m.Perform("countermeasure",C.Obj("method","mirror")).Ok&&D.S(H(m),"active")=="echo"&&D.F(H(m),"pressure")>threat,"wrong hypothesis leaves the anomaly and increases pressure");
        threat=D.F(H(m),"pressure");
        Check(m.Perform("countermeasure",C.Obj("method","radio")).Ok&&D.S(H(m),"active")==""&&D.F(H(m),"pressure")<threat&&D.B(C.M(m.State,"flags"),"house_rule_echo"),"correct physical response resolves echo and teaches a house rule");
        before=Json.Stringify(m.State);Check(!m.Perform("countermeasure",C.Obj("method","radio")).Ok&&before==Json.Stringify(m.State),"resolved anomalies cannot be rewarded twice");
        string save=Path.Combine(Path.GetTempPath(),"atk-horror-"+Guid.NewGuid().ToString("N")+".json");
        try{Check(m.SaveGame(save),"horror progress saves");var other=New();Check(other.LoadGame(save)&&Json.Stringify(H(other))==Json.Stringify(H(m)),"horror state roundtrips including timers and pressure");m.State.Remove("horror_state");Check(m.SaveGame(save)&&other.LoadGame(save)&&H(other).Count>0,"old saves migrate without resetting campaign progress");}finally{if(File.Exists(save))File.Delete(save);if(File.Exists(save+".bak"))File.Delete(save+".bak");}
        m=New();m.Perform("wait",C.Obj("minutes",110));Check(D.S(H(m),"active")==""&&D.I(H(m),"missed")==1,"unanswered anomaly expires once, rather than draining every minute");
        int missed=D.I(H(m),"missed");m.Perform("sleep",C.Obj("hours",8));Check(D.I(H(m),"missed")<=missed+1,"sleep does not generate a cascade of new hazards");
        m=New();C.M(m.State,"resources")["materials"]=0d;before=Json.Stringify(m.State);Check(!m.Perform("ward").Ok&&before==Json.Stringify(m.State),"sealing requires materials and failure is atomic");
        C.M(m.State,"resources")["materials"]=2d;Check(m.Perform("ward").Ok&&D.F(C.M(m.State,"resources"),"materials")==1&&D.I(H(m),"sealed_until")>C.Now(m.State),"a physical seal spends one material and creates a calm window");
        before=Json.Stringify(m.State);Check(!m.Perform("ward").Ok&&before==Json.Stringify(m.State),"active seals cannot be stacked");
        var legacy=D.Map(Json.Parse(File.ReadAllText("Assets/StreamingAssets/content.json")));m=new GameModel(legacy,"tests/artifacts/horror-legacy");m.NewGame();before=Json.Stringify(m.State);Check(!m.State.ContainsKey("horror_state")&&!m.Perform("listen").Ok&&before==Json.Stringify(m.State),"legacy content retains its existing action and save behavior");
        var added=C.L(content,"events").Select(D.Map).Where(e=>D.S(e,"category")=="house_horror").ToList();
        Check(added.Count>=10,"ten authored house encounters are available");Check(added.Select(e=>D.S(e,"id")).Distinct().Count()==added.Count,"encounter IDs are unique");
        foreach(var e in added){Check(C.L(e,"choices").Count>=3,"three viable decisions: "+D.S(e,"id"));Check(C.L(e,"choices").Select(D.Map).All(c=>D.S(c,"result").Length>25),"every choice has a written consequence: "+D.S(e,"id"));}
        m=New();C.M(m.State,"flags")["house_rule_echo"]=true;m.State["pending_event"]=C.Obj("id","test_rule","choices",new List<object>{C.Obj("text","Use learned rule","requires",new List<object>{"house_rule_breath"},"effects",C.Obj("sanity",2)),C.Obj("text","Wait","effects",C.Obj())});before=Json.Stringify(m.State);Check(!m.Perform("choice",C.Obj("index",0)).Ok&&before==Json.Stringify(m.State),"story solutions gated by learned rules cannot be selected without evidence");
        m=New();C.M(m.Content,"campaign")["finale"]=C.Obj("start_day",14,"end_day",16,"routes",new List<object>{C.Obj("id","test_exit","requirements",C.Obj(),"title","Выход","description","Дверь снаружи.")});m.State["day"]=14;
        foreach(string rule in new[]{"echo","breath","reflection"})C.M(m.State,"flags")["house_rule_"+rule]=true;
        Check(m.Perform("leave",C.Obj("route","test_exit")).Ok&&D.S(m.State,"ending_text").Contains("больше нечем ответить"),"learned house rules pay off in the final narrative");
        Console.WriteLine("Horror checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}
