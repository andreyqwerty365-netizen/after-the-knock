using System;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class OpeningConversationClarityTests
{
    static int checks,failures;
    static void Check(bool value,string name){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+name);}}
    static void Do(GameModel model,string action,params object[] args)
    {var result=model.Perform(action,C.Obj(args));if(!result.Ok)throw new Exception(action+": "+result.Message);}
    static GameModel Fresh()
    {
        var model=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.GetFullPath(".runtime/opening-playability/conversation-"+Guid.NewGuid().ToString("N")));
        model.NewGame();
        Do(model,"opening_start","story_progression",true,"manual_cycle",true,"night_preparation",true,
            "radio_episodes",true,"alarm_episodes",true,"record_episodes",true,"temperature_episodes",true,
            "mirror_episodes",true,"rats_episodes",true,"window_episodes",true,"neighbor_episodes",true,
            "peephole_episodes",true,"prayer_episodes",true,"bolt_episodes",true,"water_episodes",true,
            "pump_episodes",true,"hatch_episodes",true);
        Do(model,"opening_main_breaker_enable");Do(model,"opening_cistern_inspection_enable");Do(model,"opening_fuel_inspection_enable");
        Do(model,"mainline_start","item_episodes",true);Do(model,"prologue_step","index",3);
        Do(model,"main_breaker_move","source","main_breaker","part","cover","value",1d);
        Do(model,"main_breaker_move","source","main_breaker","part","lever","value",1d);
        Do(model,"opening_arrive");Do(model,"conversation_question","npc","vera","topic","sit");return model;
    }
    public static int Main()
    {
        try
        {
            var model=Fresh();
            Check(OpeningSystem.NextStep(model.State)=="vera","first conversation is the active task");
            var result=model.Perform("conversation_question",C.Obj("npc","vera","topic","plan"));
            Check(result.Ok,"Vera explains the first task");
            string text=result.Message;
            Check(text.Contains("цистерн")&&text.Contains("бункер"),"reply connects checking water to the people waiting in the bunker");
            Check(text.Length<950,"first reply fits a short conversation rather than a mechanics manual (actual "+text.Length+")");
            foreach(string later in new[]{"молитвенник","технический лаз","плинтус","фильтр","Перед канистрой","фиксатор"})
                Check(text.IndexOf(later,StringComparison.OrdinalIgnoreCase)<0,"first plan defers unrelated instruction: "+later);
            Check(OpeningSystem.NextStep(model.State)=="water","hearing the plan opens the real next task only");
            var flags=C.M(model.State,"flags");
            Check(D.B(flags,"conversation_heard_vera_plan")&&D.B(flags,"opening_vera"),"knowledge and opening progression are preserved");
            string current=D.S(C.M(C.Npc(model.State,"vera"),"current_dialogue"),"text");
            Check(current==text,"displayed reply matches the result");
            Check(C.L(model.State,"journal").Select(D.Map).Any(entry=>D.S(entry,"id")=="conversation_vera_plan"&&D.S(entry,"text")==text),"journal remembers the same concise reply");
            Check(!NarrativeSystem.Topics(model.State,model.Content,"vera").Any(topic=>D.S(topic,"id")=="plan"),"reopening cannot repeat the required lesson");
            Check(model.SaveGame(),"save current conversation");
            Check(model.LoadGame(),"reload current conversation");
            Check(OpeningSystem.NextStep(model.State)=="water"&&D.S(NarrativeSystem.CurrentDialogue(model.State,model.Content,"vera"),"text")==text,"load preserves the reply and next task");
            Check(StoryWaterSystem.Guide(model.State).Length>0&&NightPreparationSystem.Guide(model.State).Contains("фильтр"),"deferred practical guidance remains available at its own interaction");
        }
        catch(Exception error){Console.WriteLine("FIXTURE_ERROR: "+error);return 2;}
        Console.WriteLine("OpeningConversationClarityTests: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
