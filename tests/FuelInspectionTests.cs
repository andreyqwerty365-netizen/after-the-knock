using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class FuelInspectionTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Flags(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snapshot(GameModel m)
    {var method=m.GetType().GetMethod("FuelInspectionSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel New()
    {var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.Combine(Path.GetTempPath(),"fuel-inspection-"+Guid.NewGuid().ToString("N")));m.NewGame();return m;}
    static GameModel Start(bool opt=true)
    {
        var m=New();m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("opening_main_breaker_enable");m.Perform("opening_cistern_inspection_enable");
        if(opt)m.Perform("opening_fuel_inspection_enable");return m;
    }
    static GameModel Fresh(bool opt=true,bool vera=true,bool water=true)
    {
        var m=Start(opt);m.Perform("mainline_start");m.Perform("prologue_step",C.Obj("index",3));
        m.Perform("main_breaker_move",C.Obj("source","main_breaker","part","cover","value",1d));m.Perform("main_breaker_move",C.Obj("source","main_breaker","part","lever","value",1d));m.Perform("opening_arrive");
        if(vera){m.Perform("conversation_question",C.Obj("npc","vera","topic","sit"));m.Perform("conversation_question",C.Obj("npc","vera","topic","plan"));}
        if(water){m.Perform("cistern_inspection_move",C.Obj("source","cistern","part","lid","value",1d));m.Perform("cistern_inspection_observe",C.Obj("source","cistern","value",1d));m.Perform("opening_check_water");}return m;
    }
    static ActionResult Move(GameModel m,string part,object value,string source="fuel_inspection")=>m.Perform("fuel_inspection_move",C.Obj("source",source,"part",part,"value",value));
    static bool FinishGestures(GameModel m)=>Move(m,"cap",1d).Ok&&Move(m,"rod",1d).Ok&&Move(m,"rod",0d).Ok&&Move(m,"cap",0d).Ok;
    static int Journal(GameModel m,string id)=>C.L(m.State,"journal").Select(D.Map).Count(e=>D.S(e,"id")==id);
    static bool Reload(GameModel m,out GameModel loaded)
    {
        string path=Path.Combine(Path.GetTempPath(),"fuel-partial-"+Guid.NewGuid().ToString("N")+".json");loaded=New();
        try{return m.SaveGame(path)&&loaded.LoadGame(path);}finally{foreach(string suffix in new[]{"",".bak"})if(File.Exists(path+suffix))File.Delete(path+suffix);}
    }
    public static int Main()
    {
        var m=Start();Check(D.B(Flags(m),"fuel_inspection_flow")&&D.I(Flags(m),"fuel_inspection_version")==1,"fresh opt-in adds versioned physical fuel inspection after breaker and cistern enables");
        var s=Snapshot(m);Check(new[]{"enabled","version","cap","rod","observed","ready","checked","has_fuel"}.All(s.ContainsKey)&&D.B(s,"enabled")&&D.I(s,"version")==1&&!D.B(s,"ready")&&!D.B(s,"observed")&&!D.B(s,"checked")&&D.B(s,"has_fuel")&&D.F(s,"cap")==0&&D.F(s,"rod")==0,"UI snapshot exposes sealed initial tank and actual fuel reserve");
        string before=Json.Stringify(m.State);Check(!Move(m,"cap",1d).Ok&&!m.Perform("opening_check_fuel").Ok&&before==Json.Stringify(m.State),"prologue cannot skip entry with fuel gestures or commit");
        var beforeVera=Fresh(true,false,false);before=Json.Stringify(beforeVera.State);Check(!Move(beforeVera,"cap",1d).Ok&&before==Json.Stringify(beforeVera.State),"fuel gestures preserve Vera story gate");
        var beforeWater=Fresh(true,true,false);before=Json.Stringify(beforeWater.State);Check(!Move(beforeWater,"cap",1d).Ok&&!beforeWater.Perform("opening_check_fuel").Ok&&before==Json.Stringify(beforeWater.State),"water inspection remains before fuel with no early failure or visitor");

        m=Fresh();int minute=D.I(m.State,"minute");double energy=m.Energy;string stock=Json.Stringify(C.M(m.State,"resources"));before=Json.Stringify(m.State);
        Check(!m.Perform("opening_check_fuel").Ok&&before==Json.Stringify(m.State),"textual commit cannot bypass sealed unobserved tank");
        Check(!Move(m,"rod",.5d).Ok&&before==Json.Stringify(m.State),"sealed cap blocks rod without state changes");
        Check(!Move(m,"cap",1d,"generator").Ok&&!Move(m,"unknown",1d).Ok&&!Move(m,"cap",double.NaN).Ok&&!Move(m,"cap",double.PositiveInfinity).Ok&&!Move(m,"cap",-.1d).Ok&&!Move(m,"cap",1.1d).Ok&&!Move(m,"cap","1").Ok&&before==Json.Stringify(m.State),"invalid source part and non-finite gestures fail atomically");
        Check(Move(m,"cap",.52d).Ok&&!Move(m,"rod",.1d).Ok,"partly unscrewed cap persists but still blocks dipstick");
        Check(Reload(m,out var partialCap)&&Math.Abs(D.F(Snapshot(partialCap),"cap")-.52)<.001&&!D.B(Snapshot(partialCap),"checked"),"partial cap survives save reload without committing story");m=partialCap;
        Check(Move(m,"cap",.9d).Ok&&Move(m,"rod",.47d).Ok&&!D.B(Snapshot(m),"observed"),"unscrewed cap permits a partly withdrawn dipstick");
        Check(Reload(m,out var partialRod)&&Math.Abs(D.F(Snapshot(partialRod),"rod")-.47)<.001&&!D.B(Snapshot(partialRod),"observed"),"partial dipstick and observation state survive reload");m=partialRod;
        before=Json.Stringify(m.State);Check(!Move(m,"cap",0d).Ok&&before==Json.Stringify(m.State),"cap cannot close over a withdrawn dipstick");
        Check(Move(m,"rod",.979d).Ok&&!D.B(Snapshot(m),"observed")&&!m.Perform("opening_check_fuel").Ok,"near-full dipstick still has no readable observation");
        Check(Move(m,"rod",.98d).Ok&&D.B(Snapshot(m),"observed")&&!D.B(Snapshot(m),"ready")&&!D.B(Flags(m),"opening_fuel_checked")&&FirstDaysSystem.GeneratorRunning(m.State)&&D.S(m.State,"visitor")=="","full measurement records observation without fuel commit failure or Lev");
        Check(Move(m,"rod",.021d).Ok&&!Move(m,"cap",0d).Ok&&!D.B(Snapshot(m),"ready"),"dipstick must return through the final clearance before cap closes");
        Check(Move(m,"rod",.02d).Ok&&Move(m,"cap",.021d).Ok&&!D.B(Snapshot(m),"ready")&&!m.Perform("opening_check_fuel").Ok,"returned dipstick with unsealed cap cannot finish inspection");
        Check(Move(m,"cap",.02d).Ok&&D.B(Snapshot(m),"ready")&&D.B(Snapshot(m),"observed")&&!D.B(Snapshot(m),"checked"),"ready requires readable observation returned dipstick and sealed cap without automatic commit");
        Check(Reload(m,out var ready)&&D.B(Snapshot(ready),"ready")&&!D.B(Snapshot(ready),"checked")&&D.S(ready.State,"visitor")==""&&FirstDaysSystem.GeneratorRunning(ready.State),"reloading a safely sealed inspected tank does not advance story by itself");m=ready;
        double cap=D.F(Snapshot(m),"cap"),rod=D.F(Snapshot(m),"rod");Check(m.Perform("opening_fuel_inspection_enable").Ok&&D.F(Snapshot(m),"cap")==cap&&D.F(Snapshot(m),"rod")==rod&&D.B(Snapshot(m),"observed"),"repeated opt-in does not erase completed physical progress");
        Check(minute==D.I(m.State,"minute")&&energy==m.Energy&&stock==Json.Stringify(C.M(m.State,"resources")),"physical fuel inspection costs no game time energy or supplies");
        var result=m.Perform("opening_check_fuel");Check(result.Ok&&D.B(Snapshot(m),"checked")&&Journal(m,"opening_fuel_check")==1,"existing fuel commit records inspected tank exactly once");
        Check(D.B(Flags(m),"main_breaker_inspection_failed")&&!FirstDaysSystem.GeneratorRunning(m.State)&&D.S(m.State,"visitor")=="lev"&&result.Message.Contains("двигатель заглох"),"existing failure and Lev follow only the fully returned and sealed final inspection");
        before=Json.Stringify(m.State);Check(!Move(m,"cap",1d).Ok&&before==Json.Stringify(m.State),"required Lev story guard blocks further tank gestures");
        Flags(m)["mainline_enabled"]=false;before=Json.Stringify(m.State);Check(!Move(m,"cap",1d).Ok&&before==Json.Stringify(m.State),"opening Lev guard also holds without Mainline enabled");Flags(m)["mainline_enabled"]=true;
        Check(m.Perform("door_admit").Ok,"existing door action admits Lev without a new narrative route");
        result=m.Perform("opening_check_fuel");Check(result.Ok&&Journal(m,"opening_fuel_check")==1&&Journal(m,"first_night_generator_failure")==1&&!result.Message.Contains("двигатель заглох"),"repeated story commit adds no second fuel entry failure or failure message");
        Check(FinishGestures(m)&&D.B(Snapshot(m),"ready")&&Journal(m,"opening_fuel_check")==1,"checked tank can reopen and reseal after admitting Lev without duplicate story");

        var empty=Fresh();C.M(empty.State,"resources")["fuel"]=0d;Check(!D.B(Snapshot(empty),"has_fuel")&&FinishGestures(empty)&&D.B(Snapshot(empty),"ready"),"empty tank still permits an honest readable dipstick inspection");
        result=empty.Perform("opening_check_fuel");Check(result.Ok&&result.Message.Contains("топлива нет")&&D.F(C.M(empty.State,"resources"),"fuel")==0&&Journal(empty,"opening_fuel_check")==1,"empty measurement never fabricates fuel or changes existing story outcome");
        var legacy=Fresh(false);Check(!D.B(Snapshot(legacy),"enabled")&&legacy.Perform("opening_check_fuel").Ok&&Journal(legacy,"opening_fuel_check")==1,"saves without opt-in keep the existing textual fuel route");
        before=Json.Stringify(legacy.State);Check(!legacy.Perform("opening_fuel_inspection_enable").Ok&&before==Json.Stringify(legacy.State),"already inspected legacy tank cannot retroactively change route");
        var untouched=New();Check(!untouched.Perform("opening_fuel_inspection_enable").Ok,"opt-in requires a fresh authored opening profile");
        var begun=Start(false);begun.Perform("prologue_step",C.Obj("index",1));before=Json.Stringify(begun.State);Check(!begun.Perform("opening_fuel_inspection_enable").Ok&&before==Json.Stringify(begun.State),"already started older prologue preserves its original route");
        Console.WriteLine("FuelInspection: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
