using System;
using System.IO;
using AfterTheKnock;

public static class OpeningPlayabilityTests
{
    static int checks,failures;
    static void Check(bool ok,string label,string actual="")
    {checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label+(actual==""?"":" | actual: "+actual));}}
    static void Perform(GameModel model,string action,params object[] pairs)
    {
        var result=model.Perform(action,C.Obj(pairs));
        if(!result.Ok)throw new InvalidOperationException("Fixture command "+action+": "+result.Message);
    }
    // Same opening switches as PrepareAuthoredPrologue. Public commands stand in
    // for visual gestures here; this core fixture is not a natural Player test.
    static GameModel Fresh(bool physical)
    {
        string scratch=Path.GetFullPath(Path.Combine(".runtime","opening-playability","core-"+Guid.NewGuid().ToString("N")));
        var model=new GameModel(GameContent.Load("Assets/StreamingAssets"),scratch);model.NewGame();
        Perform(model,"opening_start","story_progression",true,"manual_cycle",true,"night_preparation",true,
            "radio_episodes",physical,"alarm_episodes",physical,"record_episodes",physical,
            "temperature_episodes",physical,"mirror_episodes",physical,"rats_episodes",physical,
            "window_episodes",physical,"neighbor_episodes",physical,"peephole_episodes",physical,
            "prayer_episodes",physical,"bolt_episodes",physical,"water_episodes",physical,
            "pump_episodes",physical,"hatch_episodes",physical);
        Perform(model,"opening_main_breaker_enable");
        if(physical){Perform(model,"opening_cistern_inspection_enable");Perform(model,"opening_fuel_inspection_enable");}
        Perform(model,"mainline_start","item_episodes",true);
        Perform(model,"prologue_step","index",3);
        Perform(model,"main_breaker_move","source","main_breaker","part","cover","value",1d);
        Perform(model,"main_breaker_move","source","main_breaker","part","lever","value",1d);
        Perform(model,"opening_arrive");
        Perform(model,"conversation_question","npc","vera","topic","sit");
        Perform(model,"conversation_question","npc","vera","topic","plan");
        return model;
    }
    static void Water(GameModel model,bool physical)
    {
        if(physical)
        {
            Perform(model,"cistern_inspection_move","source","cistern","part","lid","value",1d);
            Perform(model,"cistern_inspection_observe","source","cistern","value",1d);
        }
        Perform(model,"opening_check_water");
    }
    static void NoInventedRequest(GameModel model,string expected)
    {
        string goal=OpeningSystem.Goal(model.State);
        Check(OpeningSystem.NextStep(model.State)==expected,"read-only goal fixture selects "+expected);
        Check(!goal.Contains("Вера просила")&&!goal.Contains("как договорились"),
            expected+" goal states the task without attributing an unheard request",goal);
    }
    public static int Main()
    {
        try
        {
            var physical=Fresh(true);
            Check(OpeningSystem.NextStep(physical.State)=="water","actual current opening reaches water after Vera");
            string water=OpeningSystem.Goal(physical.State);
            Check(water.Contains("цистерн")&&water.Contains("крышк")&&!water.Contains("выберу"),
                "physical water goal directs to cistern lid instead of a legacy menu choice",water);
            string before=Json.Stringify(physical.State);
            Check(!physical.Perform("opening_check_water").Ok&&before==Json.Stringify(physical.State),
                "physical water still cannot be committed before surface inspection");
            Water(physical,true);
            Check(OpeningSystem.NextStep(physical.State)=="fuel","physical water inspection advances to fuel only");
            string fuel=OpeningSystem.Goal(physical.State);
            Check(fuel.Contains("бак")&&fuel.Contains("щуп")&&!fuel.Contains("выберу"),
                "physical fuel goal describes the tank and dipstick instead of a legacy menu choice",fuel);

            var legacy=Fresh(false);
            string legacyWater=OpeningSystem.Goal(legacy.State);
            Check(legacyWater.Contains("выберу")&&!legacyWater.Contains("крышк"),
                "non-opt-in water goal retains its available textual inspection",legacyWater);
            Water(legacy,false);
            string legacyFuel=OpeningSystem.Goal(legacy.State);
            Check(legacyFuel.Contains("выберу")&&!legacyFuel.Contains("щуп"),
                "non-opt-in fuel goal retains its available textual inspection",legacyFuel);
            Perform(legacy,"opening_check_fuel");
            Check(D.B(C.M(legacy.State,"flags"),"opening_fuel_checked"),"non-opt-in fuel command remains compatible");

            // Goal rendering is a state query: project later prerequisite states
            // explicitly here instead of pretending this is a played walkthrough.
            var later=Fresh(true);var f=C.M(later.State,"flags");
            foreach(string key in new[]{"opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported","opening_radio","opening_sky"})f[key]=true;
            NoInventedRequest(later,"temperature");
            f["story_temperature_flow"]=false;f["window_closed"]=true;f["neighbor_closed"]=true;
            NoInventedRequest(later,"night_fuel");
            f["night_preparation_fuel_done"]=true;f["night_preparation_rations_done"]=true;
            NoInventedRequest(later,"night_pump");
            f["story_pump_done"]=true;NoInventedRequest(later,"night_water");
            Check(!NightPreparationSystem.Guide(later.State).Contains("Вера просила"),
                "night preparation guide gives present instructions without an invented previous request");
        }
        catch(Exception error){Console.WriteLine("FIXTURE_ERROR: "+error);return 2;}
        Console.WriteLine("OpeningPlayability: "+checks+" checks, "+failures+" failures");
        return failures==0?0:1;
    }
}
