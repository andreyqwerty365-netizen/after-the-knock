using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class PlaytestUsabilityRegressionTests
{
    static int failures,checks;
    static void Need(bool value,string message){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+message);}}
    static GameModel Fresh(string root){var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),root);m.NewGame();m.Content["events"]=new List<object>();return m;}
    static void Ending(string root,string cause,string expected,string excluded)
    {
        var m=Fresh(root);C.M(m.State,"player")["health"]=0d;C.M(m.State,"flags")["deprivation_cause"]=cause;
        m.State["minute"]=900;EventSystem.Tick(m.State,m.Content,false);
        string text=D.S(m.State,"ending_text");
        Need(text.Contains(expected)&&!text.Contains(excluded),"ending explains "+cause+" without inventing another shortage");
    }
    public static int Main()
    {
        string root=Path.Combine("tests/artifacts/playtest-fixes-20261012/usability",Guid.NewGuid().ToString("N"));
        Ending(root,"food","Голод","Воды не осталось");Ending(root,"water","Жажда","Еды не осталось");
        Ending(root,"food_water","Голод и жажда","Воды не осталось");Ending(root,"","Раны","Воды не осталось");
        var m=Fresh(root);JournalSystem.Note(m.State,"Проверил цистерну.");Need(m.AutoSave(),"first autosave writes");
        JournalSystem.Note(m.State,"Запустил генератор.");Need(m.AutoSave(),"second autosave writes at the same game minute");
        var slots=m.SlotSnapshot(true).Select(D.Map).ToList();
        Need(slots.Count(s=>D.B(s,"latest"))==1&&D.I(slots.SingleOrDefault(s=>D.B(s,"latest"))??C.Obj(),"slot")==2,"latest autosave is identifiable when game timestamps match");
        Need(D.S(slots[1],"saved_at_utc")!=""&&D.S(slots[1],"context").Contains("Запустил генератор"),"slot includes real write time and remembered progress");
        Need(m.LoadAutoSlot(1),"older autosave reloads");Need(m.AutoSave(),"saving after a rewind writes safely");
        slots=m.SlotSnapshot(true).Select(D.Map).ToList();Need(slots.Count(s=>D.B(s,"latest"))==1,"a rewind still leaves exactly one latest autosave");
        m=Fresh(root);m.State["visitor"]="mark";C.Npc(m.State,"mark")["door_identifies"]=true;
        Need(NarrativeSystem.VisitorName(m.State,"mark")==D.S(C.Npc(m.State,"mark"),"name"),"spoken introduction displays the visitor's name");
        var question=C.Obj("id","identity","identifies",true);
        Need(!NarrativeSystem.DoorQuestionAllowed(m.State,"mark",question),"already introduced visitor is not asked for his name again");
        C.Npc(m.State,"mark")["door_identifies"]=false;
        Need(NarrativeSystem.DoorQuestionAllowed(m.State,"mark",question),"an unnamed visitor can still be asked for his name");
        m=Fresh(root);m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("mainline_start");C.M(m.State,"flags")["opening_complete"]=true;m.State["day"]=2;m.State["minute"]=1200;
        var action=C.L(MainlineSystem.Stage(m.State,m.Content),"actions").Select(D.Map).First();action["set_day"]=3;action["set_minute"]=1200;
        var quote=C.L(m.MainlineSnapshot(),"actions").Select(D.Map).First();
        Need(D.I(quote,"quote_minutes",-1)==1440,"fixed-time story actions quote the actual clock advance, including skipped phases");
        Console.WriteLine("PLAYTEST_USABILITY_REGRESSION: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
