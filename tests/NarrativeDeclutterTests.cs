using System;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;

public static class NarrativeDeclutterTests
{
    static int checks,failures,serial;
    static void Check(bool ok,string label)
    {checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Flags(GameModel model)=>C.M(model.State,"flags");
    static GameModel Fresh()
    {
        var model=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/narrative-declutter/"+(++serial));model.NewGame();
        model.State["day"]=3;model.State["minute"]=600;model.State["visitor"]="";
        foreach(string id in new[]{"vera","lev","nina","mark"})
        {var person=C.Npc(model.State,id);person["status"]="resident";person["location"]="infirmary";person["fatigue"]=10d;}
        return model;
    }
    static void EarlyFactsKeepOnlyNewConsequences()
    {
        var model=Fresh();model.State["day"]=1;model.State["minute"]=480;model.Perform("opening_start");
        Check(model.Perform("mainline_start").Ok,"mainline starts");
        Flags(model)["opening_complete"]=true;Flags(model)["opening_prologue_finished"]=true;
        model.State["day"]=3;model.State["minute"]=1200;
        C.M(model.State,"mainline_state")["stage"]="early_facts";Flags(model)["mainline_bunker_windows"]=true;
        var lev=model.Perform("mainline_clue",C.Obj("npc","lev","clue","weather_date","room","infirmary"));
        var nina=model.Perform("mainline_clue",C.Obj("npc","nina","clue","stretcher_count","room","infirmary"));
        Check(lev.Ok&&lev.Message.Contains("Устарела")&&nina.Ok&&nina.Message.Contains("пятеро"),"interviews still establish the actual corrected facts");
        Check(model.Perform("mainline_compare",C.Obj("room","infirmary")).Ok,"the player still compares both testimonies");
        var result=model.Perform("mainline_action",C.Obj("stage","early_facts","action","check_early_facts","room","infirmary"));
        Check(result.Ok,"the medical step still completes after the real interviews: "+result.Message);
        Check(!result.Message.Contains("Я носил её с собой")&&!result.Message.Contains("Я сказала „четыре“"),"medical consequence does not replay the two already-heard interviews");
        Check(result.Message.Contains("промывает")&&result.Message.Contains("Собака")&&D.B(Flags(model),"mainline_early_facts")&&D.S(C.M(model.State,"mainline_state"),"stage")=="upper_route","Mark's wound, treatment and next story stage survive the shorter narration");
    }
    static void CompletedNinaStoryOffersANewQuestion()
    {
        var model=Fresh();Flags(model)["story_done_nina_nina_02"]=true;Flags(model)["mainline_early_facts"]=true;
        var topic=NarrativeSystem.Topics(model.State,model.Content,"nina").FirstOrDefault(t=>D.S(t,"id")=="count");
        Check(topic!=null,"Nina's optional follow-up remains a player choice");
        var answer=NarrativeSystem.Answer(model.State,model.Content,"nina","count");
        Check(D.B(answer,"ok")&&!D.S(topic,"label").Contains("носилки или людей")&&!D.S(answer,"text").Contains("Людей получилось пятеро"),"after Nina's completed scene, the follow-up advances the search instead of reteaching the count");
        Check(D.B(Flags(model),"conversation_heard_nina_count"),"the new answer keeps ordinary one-time dialogue memory");
    }
    static void CompletedMarkConfessionOffersConsequences()
    {
        var model=Fresh();Flags(model)["story_done_mark_mark_03"]=true;
        Check(NarrativeSystem.Topics(model.State,model.Content,"mark").Any(t=>D.S(t,"id")=="gate"),"Mark's optional follow-up remains a player choice");
        var answer=NarrativeSystem.Answer(model.State,model.Content,"mark","gate");
        Check(D.B(answer,"ok")&&!D.S(answer,"text").Contains("Там была женщина с ребёнком")&&!D.S(answer,"text").Contains("В рапорте я этого не написал"),"after the confession, Mark discusses what to change instead of confessing the same event again");
        Check(D.B(Flags(model),"conversation_heard_mark_gate"),"Mark's follow-up is remembered once");
    }
    public static int Main()
    {
        try{EarlyFactsKeepOnlyNewConsequences();CompletedNinaStoryOffersANewQuestion();CompletedMarkConfessionOffersConsequences();}
        catch(Exception error){failures++;Console.WriteLine("FAIL exception: "+error.Message);}
        Console.WriteLine("Narrative declutter: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
