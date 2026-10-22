using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class FirstHourTests
{
    static int checks,failures;
    static void Check(bool condition,string label){checks++;if(!condition){failures++;Console.WriteLine("FAIL: "+label);}}
    static GameModel Fresh(string suffix="") { var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/first-hour/"+suffix);m.NewGame();return m; }
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static void StartGenerator(GameModel m)
    {m.Perform("opening_check_water");m.Perform("opening_check_fuel");m.Perform("opening_generator_start");m.Perform("opening_bunker_contact");}
    static bool FirstKnock(GameModel m)
    {m.Perform("opening_arrive");if(D.S(m.State,"visitor")=="")m.Perform("wait",C.Obj("minutes",1));return D.S(m.State,"visitor")=="lev"&&D.B(F(m),"first_night_generator_failed");}
    static void Ready(GameModel m)
    {
        if(m.ConversationOptions("vera").Any(t=>D.S(t,"id")=="sit"))m.Perform("conversation_question",C.Obj("npc","vera","topic","sit"));
        m.Perform("conversation_question",C.Obj("npc","vera","topic","plan"));
        StartGenerator(m);
        m.Perform("radio");m.Perform("window");m.Perform("neighbor");m.Perform("opening_greet");
        if(m.TimeCycleEnabled){m.Perform("window_close",C.Obj("view","window"));m.Perform("window_close",C.Obj("view","neighbor"));}
        m.Perform("ration",C.Obj("mode","economy"));m.Perform("opening_prepare",C.Obj("watch","vera"));
    }
    public static int Main()
    {
        var m=Fresh();
        Check(m.Perform("opening_start").Ok,"authored first hour starts through the real model");
        if(!D.B(F(m),"opening_profile")){Console.WriteLine("FirstHour: "+checks+" checks, "+failures+" failures");return 1;}
        Check(D.I(m.State,"minute")==1220&&!FirstDaysSystem.PowerOn(m.State),"arrival is after sunset with the engine awaiting an explicit startup");
        Check(D.S(C.Npc(m.State,"vera"),"location")=="kitchen"&&FirstDaysSystem.Goal(m.State).Contains("рации"),"companion is placed and the initial purpose completes the radio prologue");
        var before=Json.Stringify(m.State);Check(!m.Perform("opening_prepare",C.Obj("watch","vera")).Ok&&before==Json.Stringify(m.State),"night preparation cannot skip light and weather atomically");
        before=Json.Stringify(m.State);Check(!m.Perform("expedition",C.Obj("npc","vera")).Ok&&before==Json.Stringify(m.State),"unlearned expedition cannot remove the only companion");
        Check(m.Perform("conversation_question",C.Obj("npc","vera","topic","sit")).Ok,"join Vera before the practical conversation");
        Check(m.Perform("conversation_question",C.Obj("npc","vera","topic","plan")).Ok&&D.B(F(m),"opening_vera"),"practical question introduces the house with durable progress");
        before=Json.Stringify(m.State);Check(!m.Perform("conversation_question",C.Obj("npc","vera","topic","invented")).Ok&&before==Json.Stringify(m.State),"unknown dialogue option does not mutate state");
        int at=C.Now(m.State);Check(!m.Perform("conversation_question",C.Obj("npc","vera","topic","plan")).Ok&&C.Now(m.State)==at,"repeating an asked question does not consume time or duplicate rewards");
        Check(m.Perform("mirror").Ok&&!D.B(F(m),"opening_reflection_checked"),"ordinary early mirror is a baseline rather than forced anomaly");
        double sanity=D.F(m.State,"sanity");m.Perform("mirror");Check(D.F(m.State,"sanity")==sanity,"baseline mirror does not tax sanity repeatedly");
        Ready(m);Check(D.B(F(m),"opening_prepared")&&TaskSystem.HasWatch(m.State),"preparation creates actual Vera watch duty");
        Check(FirstKnock(m)&&C.M(m.State,"pending_event").Count==0,"prepared arrival delivers just the authored human visitor after sunset");
        Check(!FirstDaysSystem.PowerOn(m.State)&&D.B(F(m),"first_night_generator_failed"),"generator first breaks after the shown arrival startup");
        before=Json.Stringify(m.State);Check(!m.Perform("generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"})).Ok&&before==Json.Stringify(m.State),"night repair awaits the guide without mutating state");
        Check(m.QuestionOptions().Any(q=>D.S(q,"id")=="world")&&m.QuestionOptions().Any(q=>D.S(q,"id")=="night"),"first guest accepts questions about outside world and nocturnal travel");
        Check(m.Perform("door_question",C.Obj("question","world")).Ok&&D.S(C.M(C.M(m.State,"visitor_questions"),"lev"),"last_answer").Contains("бункер"),"world revelation is available at the locked door");
        string save="tests/artifacts/first-hour/at-door.json";Check(m.SaveGame(save),"new door questions and first-hour state validate and save");var loaded=Fresh("loaded");Check(loaded.LoadGame(save)&&D.S(loaded.State,"visitor")=="lev"&&D.B(F(loaded),"opening_prepared"),"loading preserves active encounter and tutorial progress");
        m.Perform("wait",C.Obj("minutes",360));Check(D.S(m.State,"visitor")=="lev","reading and investigating first encounter cannot lose guest to a deadline");
        foreach(string decision in new[]{"door_admit","door_isolate","door_supply","door_refuse"})
        {
            m=Fresh(decision);m.Perform("opening_start");Ready(m);FirstKnock(m);
            if(decision!="door_admit"){before=Json.Stringify(m.State);Check(!m.Perform(decision).Ok&&before==Json.Stringify(m.State),decision+" cannot reject or isolate the first guide");}
            Check(m.Perform("door_admit").Ok&&D.B(F(m),"opening_visitor_resolved")&&D.B(F(m),"lev_guide_admitted"),decision+" admits Lev as the first ally");
            Check(m.Perform("generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"})).Ok&&FirstDaysSystem.PowerOn(m.State)&&D.B(F(m),"first_night_generator_fixed"),decision+" permits repair during the guided first night");
            Check(D.S(m.State,"visitor")==""&&!D.B(F(m),"opening_complete"),decision+" leaves room for reflection and morning");
            Check(m.Perform("mirror").Ok&&!D.B(F(m),"opening_reflection_checked"),decision+" leaves the first-night mirror ordinary");
            Check(!m.Perform("opening_cover").Ok,decision+" does not invent a reason to cover the mirror before a narrative lead");
            Check(m.Perform("next_morning").Ok&&D.I(m.State,"day")==2&&D.B(F(m),"opening_complete")&&D.B(F(m),"first_morning_observed"),decision+" reaches playable morning with visible aftermath");
            Check(D.S(C.Npc(m.State,"vera"),"location")=="kitchen"&&D.S(C.M(C.Npc(m.State,"vera"),"current_dialogue"),"topic")=="first_morning",decision+" puts the rested companion at the visible breakfast consequence");
            Check(!FirstDaysSystem.Goal(m.State).Contains("Расспроси")&&D.S(m.State,"ending")=="",decision+" never requires an unavailable guest afterwards");
            Check(m.Perform("conversation_question",C.Obj("npc","vera","topic","reflection_lead")).Ok&&m.Perform("mirror").Ok&&D.B(F(m),"opening_reflection_checked"),decision+" introduces reflection checking through Vera on day two");
            var second=Fresh(decision+"-second");second.Perform("opening_start",C.Obj("manual_cycle",true));second.Perform("opening_arrive");Ready(second);second.Perform("read_book");second.Perform("door_admit");
            Check(D.S(second.State,"visitor")=="nina",decision+" follows the mandatory guide with the second visitor");
            Check(second.Perform(decision).Ok&&D.S(second.State,"visitor")=="",decision+" is available again for the following visitor");
        }
        m=Fresh("player-watch");m.Perform("opening_start");StartGenerator(m);m.Perform("conversation_question",C.Obj("npc","vera","topic","sit"));m.Perform("conversation_question",C.Obj("npc","vera","topic","plan"));m.Perform("radio");m.Perform("window");m.Perform("ration",C.Obj("mode","minimum"));
        Check(m.Perform("opening_prepare",C.Obj("watch","player")).Ok&&!TaskSystem.HasWatch(m.State),"player may take first watch while Vera rests");
        FirstKnock(m);m.Perform("door_admit");m.Perform("generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));m.Perform("opening_reflection_defer");Check(m.Perform("next_morning").Ok&&D.B(F(m),"opening_complete"),"optional mirror deferral cannot block morning");
        m=Fresh("skip");m.Perform("opening_start");Check(m.Perform("opening_skip").Ok&&D.B(F(m),"opening_complete")&&D.B(F(m),"generator_started"),"experienced player may skip guidance into a viable household");
        var ordinary=Fresh("ordinary");Check(!D.B(F(ordinary),"opening_profile")&&D.I(ordinary.State,"minute")==480,"quickplay and existing campaign API retain their original state");
        Console.WriteLine("FirstHour: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
