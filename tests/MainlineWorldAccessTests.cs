using System;
using System.Linq;
using System.Collections.Generic;
using AfterTheKnock;
public static class MainlineWorldAccessTests
{
    static int checks,failures,serial;
    static void Check(bool ok,string msg){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+msg);}}
    static GameModel Fresh(string stage,int day=3,int minute=1200)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline-world/"+(++serial));m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("mainline_start");
        var f=C.M(m.State,"flags");f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["mainline_upper_route_available"]=true;f["mainline_host_met"]=true;
        m.State["day"]=day;m.State["minute"]=minute;m.State["visitor"]="";m.State["tasks"]=new List<object>();C.M(m.State,"mainline_state")["stage"]=stage;
        foreach(string id in new[]{"vera","lev","nina","mark"})C.Npc(m.State,id)["status"]="resident";
        return m;
    }
    public static int Main()
    {
        try{
            var m=Fresh("host_first");var s=m.MainlineSnapshot();Check(D.B(s,"world_host"),"authored first host meeting exposes a real door encounter");
            Check(D.S(s,"step_hint").Contains("Подойдите")&&!D.S(s,"step_hint").Contains("выберите доступное действие"),"plan directs to the world rather than executing from B");
            string before=Json.Stringify(m.State);Check(!m.Perform("mainline_action",C.Obj("stage","host_first","action","hear_host","room","map")).Ok,"wrong place rejected");Check(before==Json.Stringify(m.State),"rejection has no time or stock effects");
            int at=C.Now(m.State);Check(m.Perform("mainline_action",C.Obj("stage","host_first","action","hear_host","room","door")).Ok,"single authored door completion");Check(C.Now(m.State)==at+15,"host commitment spends fifteen minutes once");
            at=C.Now(m.State);before=Json.Stringify(C.M(m.State,"resources"));int completed=C.L(C.M(m.State,"mainline_state"),"completed").Count;Check(m.Perform("mainline_action",C.Obj("stage","host_first","action","hear_host","room","door")).Ok,"repeat already completed is acknowledged");Check(at==C.Now(m.State)&&before==Json.Stringify(C.M(m.State,"resources"))&&completed==C.L(C.M(m.State,"mainline_state"),"completed").Count,"repeat does not spend stock or time");
            m=Fresh("pharmacy_hint",4);Check(D.B(m.MainlineSnapshot(),"world_host"),"second authored host meeting uses same physical door");m.State["visitor"]="mark";Check(!D.B(m.MainlineSnapshot(),"world_host"),"real guest blocks host visual instead of overlapping");
            m=Fresh("host_first");C.M(m.State,"flags")["cycle_phase"]="night";Check(m.Perform("sleep_until",C.Obj("target","morning")).Ok&&D.I(m.State,"minute")<=1201&&D.B(C.M(m.State,"flags"),"mainline_host_waiting"),"sleep is interrupted by the authored host knock instead of skipping his entire night");
            Check(m.Perform("mainline_action",C.Obj("stage","host_first","action","hear_host","room","door")).Ok&&!D.B(C.M(m.State,"flags"),"mainline_host_waiting"),"door conversation clears the sleep interruption without a legacy admission");
            m=Fresh("host_first",3,450);Check(!D.B(m.MainlineSnapshot(),"world_host"),"daylight door artwork window cannot show host at 07:30");Check(D.I(m.MainlineSnapshot(),"wait_minutes")>0,"dawn directs to next sunset");
            m=Fresh("early_facts",2);C.M(m.State,"flags")["mainline_bunker_windows"]=true;Check(!m.Perform("mainline_action",C.Obj("stage","early_facts","action","check_early_facts","room","infirmary")).Ok,"medical ending cannot invent unasked interviews");
            Check(m.Perform("mainline_clue",C.Obj("npc","lev","clue","weather_date","room",D.S(C.Npc(m.State,"lev"),"location"))).Ok,"player asks Lev");
            Check(!m.Perform("mainline_compare",C.Obj("room","infirmary")).Ok,"one interview cannot complete comparison");
            Check(m.Perform("mainline_clue",C.Obj("npc","nina","clue","stretcher_count","room",D.S(C.Npc(m.State,"nina"),"location"))).Ok,"player asks Nina");
            Check(m.Perform("mainline_compare",C.Obj("room","infirmary")).Ok,"two actual interviews enable comparison");
            Check(m.Perform("mainline_action",C.Obj("stage","early_facts","action","check_early_facts","room","infirmary")).Ok,"prepared medical act progresses story");
        }catch(Exception e){failures++;Console.WriteLine(e);}
        Console.WriteLine("Mainline world access: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
