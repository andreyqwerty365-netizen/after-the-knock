using System;
using System.Linq;
using System.Collections.Generic;
using AfterTheKnock;
public static class NarrationKnowledgeRegressionTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Flags(GameModel model)=>C.M(model.State,"flags");
    static void Do(GameModel model,string action,Dictionary<string,object> payload=null)
    {var result=model.Perform(action,payload);if(!result.Ok)throw new Exception(action+": "+result.Message);}
    static GameModel AtFirstKnock()
    {
        var model=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/narration-knowledge-regression");model.NewGame();Do(model,"opening_start");
        Do(model,"conversation_question",C.Obj("npc","vera","topic","sit"));Do(model,"conversation_question",C.Obj("npc","vera","topic","plan"));
        Do(model,"opening_check_water");Do(model,"opening_check_fuel");Do(model,"opening_generator_start");Do(model,"opening_bunker_contact");
        Do(model,"radio");Do(model,"window");Do(model,"neighbor");
        if(model.TimeCycleEnabled){Do(model,"window_close",C.Obj("view","window"));Do(model,"window_close",C.Obj("view","neighbor"));}
        Do(model,"ration",C.Obj("mode","economy"));Do(model,"opening_prepare",C.Obj("watch","vera"));Do(model,"opening_arrive");
        if(D.S(model.State,"visitor")=="")Do(model,"wait",C.Obj("minutes",1));return model;
    }
    static bool Followup(GameModel model)=>model.ConversationOptions("lev").Any(t=>D.S(t,"id")=="followup_02");
    public static int Main()
    {
        try
        {
            var model=AtFirstKnock();
            Check(D.S(model.State,"visitor")=="lev"&&!FirstDaysSystem.PowerOn(model.State),"real first arrival follows mandatory engine failure");
            Do(model,"door_peek");
            var answer=model.Perform("door_question",C.Obj("question","mechanic"));
            Check(answer.Ok&&!answer.Message.Contains("Слышу тяжёлый удар под ровным рокотом"),"first-arrival reply does not claim to hear a running engine");
            Check(!answer.Message.Contains("Он у вас стационарный, под лестницей"),"sound diagnosis does not present exact layout as personal observation");
            Do(model,"door_admit");
            Check(!D.B(Flags(model),"generator_wrench_owned")&&!OpeningSystem.Goal(model.State).Contains("возьму гаечный ключ у ящика"),"repair goal searches for a needed tool before asserting its location");
            Do(ToolboxTestFixture.Open(model),"interaction_pickup_wrench",C.Obj("source","basement_tools"));
            Check(D.B(Flags(model),"generator_wrench_owned")&&!OpeningSystem.Goal(model.State).Contains("поищу"),"after pickup the goal knows ownership instead of asking to search again");

            model=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/narration-knowledge-companion");model.NewGame();model.State["day"]=2;model.State["minute"]=600;
            C.Npc(model.State,"lev")["status"]="resident";C.Npc(model.State,"lev")["location"]="kitchen";
            Flags(model)["story_done_lev_lev_01"]=true;
            string before=Json.Stringify(model.State);
            Check(!Followup(model),"finishing engine scene alone does not establish a previous companion story");
            Check(Json.Stringify(model.State)==before,"checking unearned dialogue knowledge does not mutate the save");
            Flags(model)["conversation_heard_lev_companion"]=true;
            Check(Followup(model),"previous home companion story permits its followup");
            Flags(model)["conversation_heard_lev_companion"]=false;
            C.M(C.M(model.State,"visitor_questions"),"lev")["asked"]=new List<object>{"companion"};
            Check(Followup(model),"previous doorway companion story also permits its followup, including old saves");
        }
        catch(Exception error){failures++;Console.WriteLine("FAIL exception: "+error.Message);}
        Console.WriteLine("Narration knowledge regressions: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
