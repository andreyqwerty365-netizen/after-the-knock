using System;
using System.Collections.Generic;
using AfterTheKnock;
public static class GoalNarrativeTests
{
    static int checks,failures;
    static void Check(bool value,string reason){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+reason);}}
    public static int Main()
    {
        var flags=new Dictionary<string,object>{{"tutorial_active",true},{"tutorial_vera",true},{"generator_started",true}};
        var state=new Dictionary<string,object>{{"flags",flags},{"day",1}};
        string goal=FirstDaysSystem.Goal(state);Check(goal=="Надо проверить соседний дом. Посмотрю из окна у входной двери.","neighbor goal motivates observation without claiming an unseen lamp");
        flags["opening_profile"]=true;flags["opening_prologue_finished"]=true;flags["opening_vera"]=true;flags["generator_started"]=false;
        goal=OpeningSystem.Goal(state);Check(goal.Contains("вод")&&goal.Contains("генератор")&&goal.Contains("подвал")&&!goal.Contains("пахнет"),"water goal explains the cellar location and the available check without unseen sensory knowledge");
        flags["opening_water_checked"]=true;flags["opening_fuel_checked"]=true;
        goal=OpeningSystem.Goal(state);Check(goal.Contains("генератор")&&goal.Contains("подвал")&&!goal.Contains("пахнет"),"after real supply checks the generator goal describes the available action");
        flags["generator_started"]=true;goal=OpeningSystem.Goal(state);Check(goal.Contains("радио")&&goal.Contains("бункер")&&goal.Contains("отчёт"),"after power the protagonist first fulfills the promised bunker report");
        flags["opening_arrival_reported"]=true;goal=OpeningSystem.Goal(state);Check(goal.Contains("радио")&&goal.Contains("сводк")&&!goal.Contains("загорелось"),"after the bunker report the protagonist seeks a radio bulletin without an unseen observation");
        flags["opening_radio"]=true;goal=OpeningSystem.Goal(state);Check(goal.Contains("окно")&&!goal.Contains("туман"),"after radio the protagonist verifies the exterior rather than asserting an unseen mist");
        Console.WriteLine("Goal narrative: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
