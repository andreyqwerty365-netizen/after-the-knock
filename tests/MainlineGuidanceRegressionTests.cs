using System;
using System.Linq;
using System.Collections.Generic;
using AfterTheKnock;
public static class MainlineGuidanceRegressionTests
{
    static int checks,failures,serial;
    static void Check(bool value,string message){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+message);}}
    static GameModel Fresh(int minute=500)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline-guidance/"+(++serial));m.NewGame();
        m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("mainline_start");
        var f=C.M(m.State,"flags");f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["mainline_bunker_windows"]=true;
        m.State["day"]=2;m.State["minute"]=minute;m.State["visitor"]="";m.State["tasks"]=new List<object>();
        C.M(m.State,"mainline_state")["stage"]="early_facts";
        foreach(string id in new[]{"lev","nina"})C.Npc(m.State,id)["status"]="resident";
        C.Npc(m.State,"mark")["status"]="outside";f["mainline_contact_mark"]=false;f["visitor_identified_mark"]=false;
        foreach(string id in new[]{"lev","nina"})foreach(var clue in MainlineSystem.ClueOptions(m.State,m.MainlineSnapshot(),id))m.Perform("mainline_clue",C.Obj("npc",id,"clue",D.S(clue,"id"),"room",D.S(C.Npc(m.State,id),"location")));m.Perform("mainline_compare",C.Obj("room","infirmary"));
        return m;
    }
    public static int Main()
    {
        try
        {
            var m=Fresh();var s=m.MainlineSnapshot();string goal=D.S(s,"objective");
            Check(goal.Contains("20:00")&&goal.Contains("двер")&&goal.Contains("лазарет"),"goal gives meeting time, door and eventual infirmary");
            Check(!goal.Contains("Марк")&&!goal.Contains("ран"),"goal preserves unknown guest and injury");
            Check(D.B(s,"can_wait")&&D.I(s,"wait_minutes")==700,"plan has a real positive wait until the night meeting");
            Check(D.S(s,"step_hint").Contains("Дождаться"),"plan names the actionable waiting button");
            m.State["visitor"]="mark";s=m.MainlineSnapshot();
            Check(D.S(s,"next_room")=="door"&&D.S(s,"next_label").Contains("гост"),"waiting guest redirects primary button to door");
            Check(!D.B(s,"can_wait")&&D.I(s,"wait_minutes")==0,"guest cannot be skipped by waiting");
            Check(D.S(s,"objective").Contains("стук"),"goal acknowledges current guest instead of a future meeting");
            m=Fresh(1220);C.Npc(m.State,"mark")["status"]="refused";s=m.MainlineSnapshot();
            Check(D.S(s,"next_room")=="door"&&D.S(s,"next_label").Contains("переговор"),"refusal directs to the real cooperation recovery action");
            m=Fresh(1220);C.Npc(m.State,"mark")["status"]="resident";m.State["tasks"]=new List<object>{C.Obj("npc","nina")};s=m.MainlineSnapshot();
            Check(!D.B(s,"can_wait"),"blocked action does not offer a zero-minute wait");
            string before=Json.Stringify(m.State);var wait=m.Perform("mainline_wait");
            Check(!wait.Ok&&!wait.Message.Contains("уже доступно")&&wait.Message.Contains("Нина"),"blocked wait reports actual missing free participant");
            Check(before==Json.Stringify(m.State),"rejected wait is atomic");
            m.State["tasks"]=new List<object>();C.M(m.State,"resources")["medicine"]=0d;s=m.MainlineSnapshot();
            Check(D.S(s,"step_hint").Contains("припас"),"plan shows missing supplies rather than waiting");
            C.M(m.State,"resources")["medicine"]=5d;s=m.MainlineSnapshot();
            Check(D.S(s,"next_room")=="infirmary"&&D.S(s,"next_label").Contains("лазарет"),"available scene directs to infirmary");
            Check(m.Perform("mainline_action",C.Obj("stage","early_facts","action","check_early_facts","room","infirmary")).Ok,"actual infirmary action completes");
            Check(D.S(m.MainlineSnapshot(),"id")=="upper_route", "completion advances to upper route");
        }
        catch(Exception e){failures++;Console.WriteLine(e);}
        Console.WriteLine("Mainline guidance: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
