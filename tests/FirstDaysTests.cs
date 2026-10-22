using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;
public static class FirstDaysTests
{
    static int checks,failures;
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static GameModel New(){var c=GameContent.Load("Assets/StreamingAssets");c["events"]=new List<object>();var m=new GameModel(c,Path.Combine(Path.GetTempPath(),"atk-first-days-"+Guid.NewGuid().ToString("N")));m.NewGame();return m;}
    static Dictionary<string,object> Sequence()=>C.Obj("steps",new List<object>{"isolate","tighten","prime","start"});
    static double Treatment(string route,bool powered=true)
    {
        var m=New();m.Perform("tutorial_start");if(powered)m.Perform("generator_sequence",Sequence());C.M(m.State,"flags")["power_route"]=route;
        C.Npc(m.State,"nina")["status"]="resident";C.Npc(m.State,"nina")["location"]="infirmary";C.Npc(m.State,"vera")["health"]=20d;
        Check(m.Perform("assign",C.Obj("npc","nina","task","treat","target","vera")).Ok,"treatment assignment "+route+powered);
        m.State["minute"]=700;TaskSystem.Finish(m.State,m.Content);return D.F(C.Npc(m.State,"vera"),"health");
    }
    public static int Main()
    {
        var m=New();Check(m.Perform("tutorial_start").Ok,"new illustrated story starts guided introduction");
        Check(D.B(C.M(m.State,"flags"),"tutorial_active")&&!D.B(C.M(m.State,"flags"),"generator_started"),"new arrival begins without electric light");
        string before=Json.Stringify(m.State);Check(!m.Perform("generator_sequence",C.Obj("steps",new List<object>{"start"})).Ok&&before==Json.Stringify(m.State),"wrong generator sequence costs no supplies or time");
        double fuel=D.F(C.M(m.State,"resources"),"fuel");Check(m.Perform("generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"})).Ok,"complete tactile sequence starts generator");
        Check(D.B(C.M(m.State,"flags"),"generator_started")&&D.F(C.M(m.State,"resources"),"fuel")==fuel,"first start is available without repair supplies");
        Check(m.Perform("neighbor").Ok&&D.B(C.M(m.State,"flags"),"tutorial_neighbor"),"neighbor observation advances guided steps");
        Check(m.Perform("radio").Ok&&D.B(C.M(m.State,"flags"),"tutorial_radio"),"radio observation advances guided steps");
        Check(m.Perform("power_route",C.Obj("room","infirmary")).Ok&&D.S(C.M(m.State,"flags"),"power_route")=="infirmary","player can direct power to infirmary");
        before=Json.Stringify(m.State);Check(!m.Perform("power_route",C.Obj("room","outside")).Ok&&before==Json.Stringify(m.State),"invalid power circuit refuses atomically");
        Check(!m.Perform("patrol_check",C.Obj("room","bedroom","count",99)).Ok,"patrol counts actual people rather than a fixed answer");
        Check(m.Perform("patrol_check",C.Obj("room","kitchen","count",1)).Ok,"Vera waits at kitchen table and is counted during physical patrol");
        Check(m.Perform("risky_test",C.Obj("test","echo")).Ok&&D.B(C.M(m.State,"flags"),"risk_echo"),"voluntary echo experiment records consequences");
        before=Json.Stringify(m.State);Check(!m.Perform("risky_test",C.Obj("test","echo")).Ok&&before==Json.Stringify(m.State),"repeat experiment cannot farm knowledge");
        string save=Path.Combine(Path.GetTempPath(),"atk-first-days-save-"+Guid.NewGuid().ToString("N")+".json");
        try{Check(m.SaveGame(save),"save new guided mechanics");var other=New();Check(other.LoadGame(save)&&D.B(C.M(other.State,"flags"),"generator_started")&&D.S(C.M(other.State,"flags"),"power_route")=="infirmary","saved generator and circuit survive load");}finally{if(File.Exists(save))File.Delete(save);if(File.Exists(save+".bak"))File.Delete(save+".bak");}
        before=Json.Stringify(m.State);Check(!m.Perform("tutorial_start").Ok&&before==Json.Stringify(m.State),"starting tutorial twice never resets electricity or progress");
        var existing=New();existing.State["day"]=5;before=Json.Stringify(existing.State);Check(!existing.Perform("tutorial_start").Ok&&before==Json.Stringify(existing.State),"old save cannot be reset to a new arrival");
        m=New();m.Perform("tutorial_start");Check(m.Perform("talk",C.Obj("npc","vera")).Ok&&D.B(C.M(m.State,"flags"),"tutorial_vera"),"campaign talk advances Vera tutorial step");
        var repair=New();repair.Perform("tutorial_start");repair.Perform("generator_sequence",Sequence());repair.State["minute"]=1100;before=Json.Stringify(repair.State);Check(!repair.Perform("generator_sequence",Sequence()).Ok&&before==Json.Stringify(repair.State),"late repair sequence refuses without consuming costs");
        repair.State["minute"]=600;C.M(repair.State,"resources")["materials"]=0d;before=Json.Stringify(repair.State);Check(!repair.Perform("generator_sequence",Sequence()).Ok&&before==Json.Stringify(repair.State),"repair sequence missing supplies is atomic");
        C.M(repair.State,"resources")["materials"]=4d;fuel=D.F(C.M(repair.State,"resources"),"fuel");Check(repair.Perform("generator_sequence",Sequence()).Ok&&D.F(C.M(repair.State,"resources"),"materials")==2&&D.F(C.M(repair.State,"resources"),"fuel")<fuel-1,"started generator sequence applies real repair costs and time");
        Check(Treatment("infirmary")==Treatment("corridor")+3,"infirmary power grants exactly three extra health");
        Check(Treatment("infirmary",false)==Treatment("corridor",false),"unpowered infirmary grants no health bonus");
        m=New();m.Perform("tutorial_start");m.Perform("generator_sequence",Sequence());m.State["day"]=4;C.M(m.State,"flags")["basement_unlocked"]=true;m.Perform("power_route",C.Obj("room","pump"));double water=D.F(C.M(m.State,"resources"),"water");
        Check(m.Perform("inspect_clue",C.Obj("source","pump")).Ok&&D.F(C.M(m.State,"resources"),"water")==water+1,"powered pump inspection yields one actual water");
        before=Json.Stringify(m.State);Check(!m.Perform("room_action",C.Obj("source","pump")).Ok&&before==Json.Stringify(m.State),"second pump inspection cannot farm water");
        m.State["day"]=5;water=D.F(C.M(m.State,"resources"),"water");Check(m.Perform("inspect_clue",C.Obj("source","pump")).Ok&&D.F(C.M(m.State,"resources"),"water")==water+1,"pump bonus renews on next day");
        m=New();m.Perform("tutorial_start");m.State["day"]=4;C.M(m.State,"flags")["basement_unlocked"]=true;C.M(m.State,"flags")["power_route"]="pump";water=D.F(C.M(m.State,"resources"),"water");Check(m.Perform("inspect_clue",C.Obj("source","pump")).Ok&&D.F(C.M(m.State,"resources"),"water")==water,"unpowered pump yields no bonus");
        m=New();m.Perform("tutorial_start");int now=C.Now(m.State);double sanity=D.F(m.State,"sanity"),pressure=D.F(C.M(m.State,"horror_state"),"pressure");Check(m.Perform("risky_test",C.Obj("test","silence")).Ok&&C.Now(m.State)>now&&D.F(m.State,"sanity")<sanity&&D.F(C.M(m.State,"horror_state"),"pressure")>pressure,"voluntary test consumes time and increases real risk");
        m=New();m.Perform("tutorial_start");C.Npc(m.State,"lev")["status"]="isolated";C.Npc(m.State,"lev")["location"]="storage";C.Npc(m.State,"nina")["status"]="away";C.Npc(m.State,"nina")["location"]="storage";Check(m.Perform("patrol_check",C.Obj("room","storage","count",1)).Ok,"patrol counts isolated visible people and excludes absent residents");
        m=New();m.Perform("tutorial_start");m.Perform("window");m.Perform("thermometer");Check(D.B(C.M(m.State,"flags"),"tutorial_sky")&&D.B(C.M(m.State,"flags"),"tutorial_temperature"),"weather observations create durable tutorial progress");
        var baseline=New();Check(FirstDaysSystem.PowerOn(baseline.State),"optional tutorial preserves electricity in ordinary new games");
        m=New();m.Perform("tutorial_start");m.State["minute"]=1200;before=Json.Stringify(m.State);Check(!m.Perform("generator_sequence",Sequence()).Ok&&before==Json.Stringify(m.State),"nighttime start refuses atomically");
        m=New();m.Perform("tutorial_start");C.M(m.State,"resources")["fuel"]=0d;before=Json.Stringify(m.State);Check(!m.Perform("generator_sequence",Sequence()).Ok&&before==Json.Stringify(m.State),"empty generator tank cannot start engine");
        m=New();m.Perform("tutorial_start");var flags=C.M(m.State,"flags");foreach(string k in new[]{"generator_started","tutorial_neighbor","tutorial_radio","tutorial_vera","tutorial_patrol","tutorial_visitor","tutorial_power","tutorial_experiment"})flags[k]=true;m.State["day"]=3;
        Check(FirstDaysSystem.Goal(m.State).Contains("небо"),"third day still cues weather evidence until observation");
        m=New();m.Perform("tutorial_start");m.Perform("ration",C.Obj("mode","economy"));m.Perform("room_action",C.Obj("source","storage"));Check(D.B(C.M(m.State,"flags"),"tutorial_ration")&&D.B(C.M(m.State,"flags"),"tutorial_supplies"),"household actions record useful orientation progress");
        m=New();m.Perform("tutorial_start");fuel=D.F(C.M(m.State,"resources"),"fuel");double condition=D.F(m.State,"generator");TaskSystem.Hourly(m.State,false,m.Content);Check(D.F(C.M(m.State,"resources"),"fuel")==fuel&&D.F(m.State,"generator")==condition,"engine stopped at arrival neither consumes fuel nor deteriorates");
        m.State["day"]=4;Check(FirstDaysSystem.Goal(m.State)==""&&FirstDaysSystem.Checklist(m.State).Count==0,"orientation cues stop after first three days");
        m=New();m.Perform("tutorial_start");m.State["day"]=2;Check(FirstDaysSystem.Checklist(m.State).Any(x=>D.S(x,"id")=="tutorial_treatment"&&D.B(x,"optional")),"treatment orientation remains optional without a medic");
        m=New();m.Perform("tutorial_start");Check(m.Perform("radio").Ok&&!D.B(C.M(m.State,"flags"),"radio_checked"),"unstarted engine cannot confirm an operating transmitter");
        m=New();m.Perform("tutorial_start");m.Perform("generator_sequence",Sequence());C.M(m.State,"resources")["fuel"]=0d;before=Json.Stringify(m.State);Check(!m.Perform("power_route",C.Obj("room","infirmary")).Ok&&before==Json.Stringify(m.State),"routing empty-tank electricity is refused atomically");
        m=New();m.Perform("tutorial_start");Check(m.Perform("story_begin",C.Obj("npc","vera")).Ok&&D.B(C.M(m.State,"flags"),"tutorial_vera"),"physical campaign conversation advances Vera orientation");
        Console.WriteLine("FirstDays: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
