using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class CisternInspectionTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(bool opt=true,bool talk=true)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.Combine(Path.GetTempPath(),"cistern-"+Guid.NewGuid().ToString("N")));m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true));
        m.Perform("opening_main_breaker_enable");if(opt)m.Perform("opening_cistern_inspection_enable");m.Perform("mainline_start");m.Perform("prologue_step",C.Obj("index",3));m.Perform("main_breaker_move",C.Obj("source","main_breaker","part","cover","value",1d));m.Perform("main_breaker_move",C.Obj("source","main_breaker","part","lever","value",1d));m.Perform("opening_arrive");
        if(talk){m.Perform("conversation_question",C.Obj("npc","vera","topic","sit"));m.Perform("conversation_question",C.Obj("npc","vera","topic","plan"));}return m;
    }
    static ActionResult Move(GameModel m,object value,string source="cistern")=>m.Perform("cistern_inspection_move",C.Obj("source",source,"part","lid","value",value));
    static ActionResult Observe(GameModel m,object value)=>m.Perform("cistern_inspection_observe",C.Obj("source","cistern","value",value));
    static int JournalCount(GameModel m)=>C.L(m.State,"journal").Select(D.Map).Count(e=>D.S(e,"id")=="opening_cistern_check");
    public static int Main()
    {
        var premature=Fresh(true,false);string prematureState=Json.Stringify(premature.State);Check(!Move(premature,1d).Ok&&!Observe(premature,1d).Ok&&!premature.Perform("opening_check_water").Ok&&prematureState==Json.Stringify(premature.State),"real prepare order retains Vera gate before water inspection");
        var m=Fresh();Check(D.B(F(m),"cistern_inspection_flow")&&D.I(F(m),"cistern_inspection_version")==1,"explicit opt-in selects persistent cistern inspection");
        Check(m.GetType().GetMethod("CisternInspectionSnapshot")!=null,"cistern UI snapshot is exposed through runtime contract");
        int minute=D.I(m.State,"minute");double energy=m.Energy;string stock=Json.Stringify(C.M(m.State,"resources")),before=Json.Stringify(m.State);
        Check(!m.Perform("opening_check_water").Ok&&before==Json.Stringify(m.State),"textual water action cannot bypass physical opt-in inspection");
        before=Json.Stringify(m.State);Check(!Observe(m,1d).Ok&&before==Json.Stringify(m.State),"closed lid rejects observation without state loss");
        Check(!Move(m,1d,"pump").Ok&&!Move(m,double.NaN).Ok&&!Move(m,-.1d).Ok&&!Observe(m,2d).Ok,"invalid source and gestures cannot corrupt inspection");
        Check(Move(m,.4d).Ok&&!Observe(m,.3d).Ok,"partial lid persists but still hides water");
        string save=Path.Combine(Path.GetTempPath(),"cistern-partial-"+Guid.NewGuid().ToString("N")+".json");
        try{Check(m.SaveGame(save),"partial lid is saved");var loaded=Fresh(false);Check(loaded.LoadGame(save)&&Math.Abs(D.F(F(loaded),"cistern_inspection_lid")-.4)<.001&&!D.B(F(loaded),"opening_water_checked"),"partial lid reload does not prematurely commit story");m=loaded;}
        finally{foreach(string suffix in new[]{"",".bak"})if(File.Exists(save+suffix))File.Delete(save+suffix);}
        Check(Move(m,1d).Ok&&Observe(m,.45d).Ok&&!m.Perform("opening_check_water").Ok,"brief interrupted observation preserves progress without story commit");
        Check(Observe(m,1d).Ok&&Move(m,0d).Ok&&!D.B(F(m),"opening_water_checked"),"closing after observation does not commit story on its own");
        try{m.SaveGame(save);var loaded=Fresh(false);Check(loaded.LoadGame(save)&&D.B(F(loaded),"cistern_inspection_observed")&&!D.B(F(loaded),"opening_water_checked")&&D.F(F(loaded),"cistern_inspection_lid")==0,"reload preserves observed closed cistern without automatic story completion");m=loaded;}
        finally{foreach(string suffix in new[]{"",".bak"})if(File.Exists(save+suffix))File.Delete(save+suffix);}
        Check(Move(m,1d).Ok&&Observe(m,1d).Ok&&m.Perform("opening_check_water").Ok&&D.B(F(m),"opening_water_checked")&&JournalCount(m)==1,"visible surface observation feeds the existing water story action once");
        Check(m.Perform("opening_check_water").Ok&&JournalCount(m)==1,"repeat water commit is idempotent");
        Check(Move(m,0d).Ok,"player may close inspection lid again");
        Check(Move(m,1d).Ok&&Move(m,0d).Ok&&JournalCount(m)==1,"checked cistern can reopen and close without repeating story");
        Check(minute==D.I(m.State,"minute")&&energy==m.Energy&&stock==Json.Stringify(C.M(m.State,"resources")),"hand movements and short observation cost no hidden game time supplies or energy");
        Check(OpeningSystem.NextStep(m.State)=="fuel"&&!D.B(F(m),"main_breaker_inspection_failed"),"water inspection preserves next fuel step and existing failure timing");
        Check(m.Perform("opening_check_fuel").Ok&&D.S(m.State,"visitor")=="lev"&&D.B(F(m),"main_breaker_inspection_failed"),"cistern commit integrates with existing fuel failure and Lev arrival");
        var legacy=Fresh(false);Check(legacy.Perform("opening_check_water").Ok&&!D.B(F(legacy),"cistern_inspection_flow"),"non-opt-in water action stays compatible with MainBreaker and legacy QA");
        Check(!legacy.Perform("opening_cistern_inspection_enable").Ok,"already checked water cannot retroactively change route");
        var empty=Fresh();C.M(empty.State,"resources")["water"]=0d;Move(empty,1d);Check(!Observe(empty,1d).Ok&&!empty.Perform("opening_check_water").Ok,"empty reserve never produces a false water observation");
        Console.WriteLine("CisternInspection: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
