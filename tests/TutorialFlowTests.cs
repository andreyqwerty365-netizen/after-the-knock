using System;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;

public static class TutorialFlowTests
{
    static int checks,failures,serial;
    static void Check(bool value,string label){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(bool mainline=false)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/tutorial-flow/"+(++serial));m.NewGame();
        Check(m.Perform("opening_start",C.Obj("manual_cycle",true)).Ok,"start guided arrival");
        if(mainline)Check(m.Perform("mainline_start").Ok,"start mainline");
        Check(m.Perform("opening_arrive").Ok,"reach the house");return m;
    }
    static void Do(GameModel m,string action,Dictionary<string,object> args=null)
    {var r=m.Perform(action,args);Check(r.Ok,action+": "+r.Message);}
    static void Blocked(GameModel m,string action,Dictionary<string,object> args=null)
    {string before=Json.Stringify(m.State);var r=m.Perform(action,args);Check(!r.Ok&&before==Json.Stringify(m.State),action+" refuses missing mandatory steps atomically");}
    static void SkipBlocked(GameModel m,string stage)
    {string before=Json.Stringify(m.State),goal=OpeningSystem.Goal(m.State);var r=m.Perform("opening_skip");Check(!r.Ok&&goal!=""&&r.Message.Contains(goal)&&before==Json.Stringify(m.State),"manual opening cannot be skipped "+stage+" and retains its current goal and full state");}
    static void Prepare(GameModel m,string watch)
    {
        Do(m,"conversation_question",C.Obj("npc","vera","topic","sit"));Do(m,"conversation_question",C.Obj("npc","vera","topic","plan"));
        Do(m,"opening_check_water");Do(m,"opening_check_fuel");Do(m,"opening_generator_start");Do(m,"opening_bunker_contact");
        Do(m,"radio");Do(m,"window");Do(m,"window_close",C.Obj("view","window"));Do(m,"window_close",C.Obj("view","neighbor"));
        Do(m,"ration",C.Obj("mode","economy"));Do(m,"opening_prepare",C.Obj("watch",watch));
    }
    public static int Main()
    {
        var prologue=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/tutorial-flow/skip-prologue");prologue.NewGame();Do(prologue,"opening_start",C.Obj("manual_cycle",true));SkipBlocked(prologue,"before the prologue");
        var skipPreparation=Fresh();SkipBlocked(skipPreparation,"before mandatory house preparation");
        foreach(var command in new[]{C.Obj("action","room_action","source","storage"),C.Obj("action","room_action","source","kitchen"),C.Obj("action","inspect_clue","source","storage"),C.Obj("action","interaction_begin","kind","storage"),C.Obj("action","interaction_begin","kind","infirmary"),C.Obj("action","assign","npc","vera","task","watch","room","bedroom"),C.Obj("action","ration","mode","full")})
        {
            var early=Fresh();string before=Json.Stringify(early.State);var result=early.Perform(D.S(command,"action"),command);
            Check(!result.Ok&&before==Json.Stringify(early.State)&&result.Message.Contains(OpeningSystem.Goal(early.State)),"premature active mechanic is rejected with the current step: "+D.S(command,"action"));
        }
        var m=Fresh();Blocked(m,"read_book");Blocked(m,"sleep_until",C.Obj("target","morning"));
        Check(D.S(m.State,"visitor")==""&&!OpeningSystem.Checklist(m.State).Any(t=>D.S(t,"id")=="night_visitor"),"no tutorial visitor task before a real knock");
        Do(m,"conversation_question",C.Obj("npc","vera","topic","sit"));Do(m,"conversation_question",C.Obj("npc","vera","topic","plan"));
        Check(OpeningSystem.Goal(m.State).Contains("цистерн")&&OpeningSystem.Goal(m.State).Contains("подвал"),"water check names its actual location");
        Blocked(m,"read_book");Do(m,"opening_check_water");
        Check(OpeningSystem.Goal(m.State).Contains("топлив")&&!OpeningSystem.Goal(m.State).Contains("цистерн"),"completed water check advances to fuel alone");
        Blocked(m,"read_book");Do(m,"opening_check_fuel");Do(m,"opening_generator_start");Blocked(m,"read_book");
        Check(OpeningSystem.Goal(m.State).Contains("бункер"),"promised arrival report has its own step");
        Do(m,"opening_bunker_contact");Do(m,"radio");Do(m,"window");
        Blocked(m,"read_book");Do(m,"window_close",C.Obj("view","window"));Blocked(m,"read_book");
        Check(OpeningSystem.Goal(m.State).Contains("входной двери")&&OpeningSystem.Goal(m.State).Contains("окно соседнего дома")&&OpeningSystem.Goal(m.State).Contains("Закрыть окно"),"closing the first window points to the second window");
        Do(m,"window_close",C.Obj("view","neighbor"));Do(m,"ration",C.Obj("mode","economy"));Do(m,"opening_prepare",C.Obj("watch","player"));
        Do(m,"window_open",C.Obj("view","window"));Blocked(m,"read_book");Do(m,"window_close",C.Obj("view","window"));
        Do(m,"window_open",C.Obj("view","neighbor"));Blocked(m,"read_book");Do(m,"window_close",C.Obj("view","neighbor"));Do(m,"read_book");
        Check(D.S(m.State,"visitor")=="lev","complete preparation causes the real first knock");
        Do(m,"door_admit");if(D.S(m.State,"visitor")!="")Do(m,"door_refuse");
        Blocked(m,"sleep_until",C.Obj("target","morning"));
        SkipBlocked(m,"while the first-night generator still needs repair");
        Do(m,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));Do(m,"sleep_until",C.Obj("target","morning"));
        Check(D.I(m.State,"day")==2&&D.B(F(m),"opening_complete")&&FirstDaysSystem.PowerOn(m.State),"actual first-night repair reaches the first morning");

        foreach(string watch in new[]{"player","vera"})
        {
            m=Fresh(true);Prepare(m,watch);Do(m,"read_book");
            Check(!OpeningSystem.Checklist(m.State).Any(t=>D.S(t,"id")=="night_visitor")||D.S(m.State,"visitor")!="","night checklist only asks for an existing visitor");
            if(D.S(m.State,"visitor")=="")
            {Check(!OpeningSystem.Goal(m.State).Contains("разберусь с гостем"),"waiting for the authored knock never invents a guest");Do(m,"wait",C.Obj("minutes",80));}
            Check(D.S(m.State,"visitor")=="lev",watch+" watch meets the guide");Do(m,"door_admit");
            Do(m,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));
            Do(m,"sleep_until",C.Obj("target","morning"));
            Check(D.S(m.State,"visitor")=="nina",watch+" watch is awakened by the mandatory second guest");Do(m,"door_admit");Do(m,"sleep_until",C.Obj("target","morning"));
            Check(D.I(m.State,"day")==2&&D.B(F(m),"opening_complete")&&D.F(F(m),"house_condition")==100,watch+" watch finishes without skipping guests or rain damage");
        }
        var legacy=Fresh(true);OpeningSystem.FirstNightFailure(legacy.State);F(legacy)["cycle_phase"]="night";
        string brokenSave="tests/artifacts/tutorial-flow/premature-night.json";Check(legacy.SaveGame(brokenSave),"legacy premature-night state remains a valid save fixture");
        string stock=Json.Stringify(C.M(legacy.State,"resources"));var recovered=Fresh(true);Check(recovered.LoadGame(brokenSave),"load the old skipped tutorial");
        Check(TimeCycleSystem.Phase(recovered.State)=="evening"&&!D.B(F(recovered),"first_night_generator_failed")&&stock==Json.Stringify(C.M(recovered.State,"resources")),"old premature night recovers its unfinished preparation without losing supplies");
        Prepare(recovered,"player");Do(recovered,"read_book");if(D.S(recovered.State,"visitor")=="")Do(recovered,"wait",C.Obj("minutes",80));Check(D.S(recovered.State,"visitor")=="lev","recovered legacy tutorial produces the real guide instead of a ghost objective");
        var physical=Fresh();Do(physical,"conversation_question",C.Obj("npc","vera","topic","sit"));Do(physical,"conversation_question",C.Obj("npc","vera","topic","plan"));Do(physical,"opening_check_water");Do(physical,"opening_check_fuel");
        Do(ToolboxTestFixture.Open(physical),"interaction_pickup_wrench",C.Obj("source","basement_tools"));
        if(physical.Perform("interaction_begin",C.Obj("kind","generator")).Ok)
        {
            Do(physical,"interaction_input",C.Obj("operation","diagnose","fault","fastening"));Do(physical,"interaction_input",C.Obj("operation","isolate"));Do(physical,"interaction_input",C.Obj("operation","tool","tool","wrench"));
            for(int i=0;i<6;i++){Do(physical,"interaction_input",C.Obj("operation","turn","delta",45d));Do(physical,"interaction_input",C.Obj("operation","regrip"));}
            for(int i=0;i<6;i++)Do(physical,"interaction_input",C.Obj("operation","pump"));Do(physical,"interaction_input",C.Obj("operation","start"));
            Do(physical,"interaction_finish",C.Obj("session",D.S(physical.InteractionSnapshot(),"id")));
        }
        Check(D.B(F(physical),"generator_started")&&D.B(F(physical),"opening_generator_start_shown")&&OpeningSystem.NextStep(physical.State)=="bunker_contact","physical initial startup commits the shown startup and advances to the promised report");
        Do(physical,"opening_bunker_contact");Do(physical,"interaction_begin",C.Obj("kind","radio"));bool reception=true;
        for(int i=0;i<150&&D.S(physical.InteractionSnapshot(),"status")!="ready";i++)
        {
            reception&=physical.Perform("interaction_input",C.Obj("operation","tune","value",D.F(physical.InteractionSnapshot(),"frequency"))).Ok;
            reception&=physical.Perform("interaction_tick",C.Obj("seconds",.1d)).Ok;
        }
        var broadcast=physical.Perform("interaction_finish",C.Obj("session",D.S(physical.InteractionSnapshot(),"id")));
        Check(reception&&broadcast.Ok&&OpeningSystem.NextStep(physical.State)=="sky"&&broadcast.Message.Contains("оба окна"),"physical tuning receives the warning and advances to the sky observation");
        Do(physical,"interaction_begin",C.Obj("kind","window"));Do(physical,"interaction_input",C.Obj("operation","hold","seconds",2d));Do(physical,"interaction_input",C.Obj("operation","hold","seconds",2d));Do(physical,"interaction_finish",C.Obj("session",D.S(physical.InteractionSnapshot(),"id")));
        Check(OpeningSystem.NextStep(physical.State)=="window_close","physical sky observation advances to closing the kitchen window");
        Do(physical,"window_close",C.Obj("view","window"));Check(OpeningSystem.NextStep(physical.State)=="neighbor_close","physical radio/sky path still requires the corridor window separately");
        var authored=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/tutorial-flow/authored-prologue");authored.NewGame();Do(authored,"opening_start",C.Obj("manual_cycle",true));
        Blocked(authored,"opening_check_water");Do(authored,"prologue_tune",C.Obj("value",.64d));Do(authored,"prologue_signal",C.Obj("seconds",1.5d));Do(authored,"prologue_reply");Do(authored,"prologue_step",C.Obj("index",3));
        Do(authored,"opening_check_water");Do(authored,"opening_check_fuel");Do(authored,"opening_generator_start");Do(authored,"opening_bunker_contact");Do(authored,"opening_arrive");
        Check(D.B(F(authored),"opening_arrival_reported")&&OpeningSystem.NextStep(authored.State)=="vera","actual authored prologue startup reaches Vera's first conversation");
        Console.WriteLine("TutorialFlowTests: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
