using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class MainBreakerTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(bool manual=true,bool mainline=true)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.Combine(Path.GetTempPath(),"main-breaker-"+Guid.NewGuid().ToString("N")));
        m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",manual));if(mainline)m.Perform("mainline_start");return m;
    }
    static ActionResult Move(GameModel m,string part,object value,string source="main_breaker")=>m.Perform("main_breaker_move",C.Obj("source",source,"part",part,"value",value));
    static bool Running(GameModel m){var method=typeof(FirstDaysSystem).GetMethod("GeneratorRunning");return method!=null&&(bool)method.Invoke(null,new object[]{m.State});}
    static void Do(GameModel m,string action,Dictionary<string,object> p=null){var r=m.Perform(action,p);Check(r.Ok,action+": "+r.Message);}
    static int FailureCount(GameModel m)=>C.L(m.State,"journal").Select(D.Map).Count(e=>D.S(e,"id")=="first_night_generator_failure");
    static void PhysicalRepair(GameModel m)
    {
        Do(m,"interaction_begin",C.Obj("kind","generator"));Do(m,"interaction_input",C.Obj("operation","diagnose","fault","fastening"));
        Do(m,"interaction_input",C.Obj("operation","isolate"));ToolboxTestFixture.Open(m);Do(m,"interaction_pickup_wrench",C.Obj("source","basement_tools"));
        Do(m,"interaction_input",C.Obj("operation","tool","tool","wrench"));
        for(int i=0;i<6;i++){Do(m,"interaction_input",C.Obj("operation","turn","delta",45d));Do(m,"interaction_input",C.Obj("operation","regrip"));}
        for(int i=0;i<6;i++)Do(m,"interaction_input",C.Obj("operation","pump"));Do(m,"interaction_input",C.Obj("operation","start"));
        Do(m,"interaction_finish",C.Obj("session",D.S(m.InteractionSnapshot(),"id")));
    }
    public static int Main()
    {
        var m=Fresh();int minute=D.I(m.State,"minute");string stock=Json.Stringify(C.M(m.State,"resources"));double energy=m.Energy;
        Do(m,"opening_main_breaker_enable");Check(D.B(F(m),"main_breaker_flow")&&D.I(F(m),"main_breaker_version")==1,"fresh opening explicitly selects versioned breaker flow");
        Check(D.B(F(m),"generator_started")&&Running(m)&&!FirstDaysSystem.PowerOn(m.State),"engine already runs before house breaker connects lamps");
        string before=Json.Stringify(m.State);Check(!Move(m,"lever",1d).Ok&&Json.Stringify(m.State)==before,"closed cover rejects lever atomically");
        Check(!Move(m,"cover",1d,"wrong").Ok&&!Move(m,"cover",double.NaN).Ok&&!Move(m,"cover",1.01d).Ok&&!Move(m,"unknown",0d).Ok,"invalid gestures do not corrupt progress");
        Check(Move(m,"cover",.45d).Ok,"cover accepts partial gesture");
        string save=Path.Combine(Path.GetTempPath(),"main-breaker-partial-"+Guid.NewGuid().ToString("N")+".json");
        try{Check(m.SaveGame(save),"partial cover saves");var loaded=Fresh();Check(loaded.LoadGame(save)&&Math.Abs(D.F(F(loaded),"main_breaker_cover")-.45)<.001&&D.B(F(loaded),"main_breaker_flow"),"partial cover reload preserves versioned route");m=loaded;}
        finally{foreach(string suffix in new[]{"",".bak"})if(File.Exists(save+suffix))File.Delete(save+suffix);}
        Check(!Move(m,"lever",.3d).Ok&&Move(m,"cover",1d).Ok&&Move(m,"lever",.4d).Ok&&!FirstDaysSystem.PowerOn(m.State),"cover opens before partial lever with no premature light");
        Check(!m.Perform("opening_arrive").Ok,"new prologue cannot exit before first power connection");
        Check(Move(m,"lever",1d).Ok&&FirstDaysSystem.PowerOn(m.State)&&D.B(F(m),"opening_prologue_switch")&&D.B(F(m),"main_breaker_first_on"),"full lever connects existing engine and shows first illumination");
        double condition=D.F(m.State,"generator");Check(Move(m,"lever",0d).Ok&&Running(m)&&!FirstDaysSystem.PowerOn(m.State)&&D.F(m.State,"generator")==condition,"manual OFF disconnects house without stopping motor");
        Check(Move(m,"lever",1d).Ok&&Running(m)&&FirstDaysSystem.PowerOn(m.State)&&D.F(m.State,"generator")==condition,"ON reconnects same running motor without a new start or repair");
        Check(D.I(m.State,"minute")==minute&&stock==Json.Stringify(C.M(m.State,"resources"))&&m.Energy==energy,"all breaker gestures preserve time supplies and energy");
        Check(m.GetType().GetMethod("MainBreakerSnapshot")!=null,"UI snapshot is exposed without a compile-only red test");
        Do(m,"opening_arrive");Check(!D.B(F(m),"opening_arrival_reported")&&OpeningSystem.NextStep(m.State)=="vera","new flow leaves prologue before report and retains Vera inspection");
        Do(m,"conversation_question",C.Obj("npc","vera","topic","sit"));Do(m,"conversation_question",C.Obj("npc","vera","topic","plan"));
        Check(!D.B(F(m),"first_night_generator_failed"),"talking to Vera alone does not break generator");
        Do(m,"opening_check_water");Check(!D.B(F(m),"first_night_generator_failed"),"first basement check still preserves first light");
        Check(!OpeningSystem.Goal(m.State).Contains("перед запуском"),"new inspection goal describes an already running engine");
        minute=D.I(m.State,"minute");var inspection=m.Perform("opening_check_fuel");Check(inspection.Ok,"fuel inspection completes");
        string inspectionText=inspection.Message.ToLowerInvariant();Check(!inspectionText.Contains("выключенного двигателя")&&inspectionText.Contains("двигатель заглох")&&inspectionText.Contains("лампы")&&inspectionText.Contains("стуч"),"last inspection directly reports one engine failure and knocking guide");
        Check(D.B(F(m),"main_breaker_inspection_failed")&&!FirstDaysSystem.PowerOn(m.State)&&D.S(m.State,"visitor")=="lev"&&D.I(m.State,"minute")==minute,"last inspection triggers one failure and existing guide without a timer");
        Check(!Running(m),"real generator failure stops engine independently of connected breaker");
        Check(m.Phase()=="Вечер"&&!D.B(F(m),"opening_prepared"),"guide arrival preserves inspection phase and preparation tasks");
        before=Json.Stringify(m.State);Check(!m.Perform("opening_generator_start").Ok&&Json.Stringify(m.State)==before,"legacy startup cannot bypass guided repair");
        Do(m,"door_question",C.Obj("question","world"));Do(m,"door_admit");
        Check(D.B(F(m),"lev_guide_admitted")&&OpeningSystem.NextStep(m.State)=="repair"&&D.S(m.State,"visitor")=="","existing Lev advice unlocks repair without a second guest interrupting inspection");
        Check(OpeningSystem.Goal(m.State).Contains("сервисный выключатель генератора"),"repair goal distinguishes local service switch from house breaker");
        var repeatInspection=m.Perform("opening_check_fuel");Check(repeatInspection.Ok&&!repeatInspection.Message.ToLowerInvariant().Contains("двигатель заглох")&&FailureCount(m)==1,"repeat inspection does not replay first failure result");
        Check(Move(m,"lever",0d).Ok&&Move(m,"lever",1d).Ok&&!FirstDaysSystem.PowerOn(m.State),"breaker off-on does not repair failed engine after answering guide");
        PhysicalRepair(m);Check(FirstDaysSystem.PowerOn(m.State)&&D.B(F(m),"first_night_generator_fixed"),"existing physical generator repair restores house supply");
        Check(!m.Perform("read_book").Ok,"early guide admission cannot bypass remaining first-night preparation");
        Do(m,"opening_bunker_contact");Do(m,"radio");Do(m,"window");Do(m,"window_close",C.Obj("view","window"));Do(m,"window_close",C.Obj("view","neighbor"));Do(m,"ration",C.Obj("mode","economy"));Do(m,"opening_prepare",C.Obj("watch","player"));Do(m,"read_book");
        Check(FirstDaysSystem.PowerOn(m.State)&&FailureCount(m)==1,"subsequent nightfall does not repeat first failure");
        var legacy=Fresh(false,false);Check(!D.B(F(legacy),"main_breaker_flow"),"existing opening remains legacy without opt-in");
        Do(legacy,"prologue_step",C.Obj("index",3));before=Json.Stringify(legacy.State);Check(!legacy.Perform("opening_main_breaker_enable").Ok&&before==Json.Stringify(legacy.State),"already started legacy prologue cannot change routes");
        Do(legacy,"opening_check_water");Do(legacy,"opening_check_fuel");Do(legacy,"opening_generator_start");Check(FirstDaysSystem.PowerOn(legacy.State)&&!D.B(F(legacy),"main_breaker_flow"),"legacy first start still works unchanged");
        var skipped=Fresh(false,false);Do(skipped,"opening_main_breaker_enable");Do(skipped,"opening_skip");Check(!OpeningSystem.Active(skipped.State)&&FirstDaysSystem.PowerOn(skipped.State),"existing nonmanual skip leaves powered playable house in new route");
        var animationSkip=Fresh();Do(animationSkip,"opening_main_breaker_enable");Check(!animationSkip.Perform("opening_skip").Ok,"manual first-day skip remains forbidden");
        Check(Move(animationSkip,"cover",1d).Ok&&Move(animationSkip,"lever",1d).Ok&&animationSkip.Perform("opening_arrive").Ok&&OpeningSystem.Active(animationSkip.State)&&OpeningSystem.NextStep(animationSkip.State)=="vera"&&!D.B(F(animationSkip),"opening_water_checked"),"presentation skip uses cover lever arrive and retains real inspection chapter");
        var premature=Fresh();Do(premature,"opening_main_breaker_enable");Move(premature,"cover",1d);Move(premature,"lever",1d);Do(premature,"opening_arrive");Do(premature,"conversation_question",C.Obj("npc","vera","topic","sit"));Do(premature,"conversation_question",C.Obj("npc","vera","topic","plan"));Do(premature,"opening_check_water");Do(premature,"opening_check_fuel");
        F(premature)["cycle_phase"]="night";premature.State["visitor"]="";OpeningSystem.RecoverPrematureNight(premature.State);Check(D.B(F(premature),"first_night_generator_failed")&&!FirstDaysSystem.PowerOn(premature.State),"legacy recovery cannot erase new inspection failure");
        var offHour=Fresh(false,false);Do(offHour,"opening_main_breaker_enable");offHour.State["minute"]=600;double fuel=D.F(C.M(offHour.State,"resources"),"fuel"),wear=D.F(offHour.State,"generator");Do(offHour,"wait",C.Obj("minutes",60));
        Check(Running(offHour)&&!FirstDaysSystem.PowerOn(offHour.State)&&D.F(C.M(offHour.State,"resources"),"fuel")<fuel&&D.F(offHour.State,"generator")<wear,"disconnected running engine still consumes fuel and wears during actual hour");
        var maintenance=Fresh(false,false);Do(maintenance,"opening_main_breaker_enable");Do(maintenance,"opening_skip");maintenance.State["minute"]=600;maintenance.State["generator"]=60d;Move(maintenance,"cover",1d);Move(maintenance,"lever",0d);
        double materials=D.F(C.M(maintenance.State,"resources"),"materials");Do(maintenance,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));
        Check(D.F(C.M(maintenance.State,"resources"),"materials")==materials-2&&Running(maintenance)&&!FirstDaysSystem.PowerOn(maintenance.State),"OFF cannot turn operating engine maintenance into free initial startup");
        Console.WriteLine("MainBreaker: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
