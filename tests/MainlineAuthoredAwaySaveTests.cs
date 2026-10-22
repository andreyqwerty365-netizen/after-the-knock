using System;
using System.Linq;
using System.Collections.Generic;
using AfterTheKnock;
public static class MainlineAuthoredAwaySaveTests
{
    static int checks,failures,serial;
    static void Check(bool ok,string msg){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+msg);}}
    static GameModel Fresh(string stage,int day)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline-away/"+(++serial));m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("mainline_start");
        m.State["day"]=day;m.State["minute"]=1200;m.State["visitor"]="";m.State["tasks"]=new List<object>();var f=C.M(m.State,"flags");f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["cycle_phase"]="night";
        C.M(m.State,"mainline_state")["stage"]=stage;
        foreach(string id in new[]{"vera","lev","nina","mark","pavel"}){var n=C.Npc(m.State,id);n["status"]="resident";n["current_task"]="";n["location"]="bedroom";}
        foreach(string key in C.M(m.State,"resources").Keys.ToList())C.M(m.State,"resources")[key]=100d;
        foreach(var arrival in C.L(MainlineSystem.Definition(m.Content),"arrivals")){var a=D.Map(arrival);f["event_"+D.S(a,"id")]=true;f["campaign_arrival_"+D.S(a,"id")]=true;C.L(C.M(m.State,"campaign_state"),"claimed_arrivals").Add(D.S(a,"id"));}
        return m;
    }
    static bool Apply(GameModel m)
    {
        var stage=MainlineSystem.Stage(m.State,m.Content);foreach(var r in C.L(stage,"requires"))C.M(m.State,"flags")[Convert.ToString(r)]=true;
        var a=C.L(stage,"actions").Select(D.Map).First();var result=m.Perform("mainline_action",C.Obj("stage",D.S(stage,"id"),"action",D.S(a,"id"),"room",D.S(a,"room",D.S(stage,"room"))));Check(result.Ok,"real author action: "+D.S(stage,"id")+"; "+result.Message);return result.Ok;
    }
    static void Roundtrip(GameModel m,string label)
    {
        string file="tests/artifacts/mainline-away/"+label+".json";Check(m.SaveGame(file),"save after "+label);
        var restored=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline-away/restored-"+label);restored.NewGame();bool loaded=restored.LoadGame(file);Check(loaded,"load after "+label);
        if(loaded){Check(D.S(restored.MainlineSnapshot(),"id")==D.S(m.MainlineSnapshot(),"id"),"same stage after "+label);foreach(string id in new[]{"vera","mark"})Check(D.S(C.Npc(restored.State,id),"status")==D.S(C.Npc(m.State,id),"status"),"same actor status after "+label+": "+id);}
    }
    public static int Main()
    {
        try{
            var vera=Fresh("vera_pharmacy",4);if(Apply(vera)){Check(D.S(C.Npc(vera.State,"vera"),"status")=="away"&&C.L(vera.State,"tasks").Count==0,"Vera is genuinely away without a generic expedition task");Roundtrip(vera,"vera_pharmacy");}
            if(Apply(vera)){Roundtrip(vera,"pharmacy_return");C.Npc(vera.State,"vera")["status"]="away";C.Npc(vera.State,"vera")["current_task"]="";C.Npc(vera.State,"vera")["location"]="pharmacy";Check(!vera.SaveGame("tests/artifacts/mainline-away/illegal-after-return.json"),"past departure cannot authorize away after a later authored return");}
            var mark=Fresh("mark_departure",8);if(Apply(mark))Roundtrip(mark,"mark_departure");
            mark.State["day"]=8;mark.State["minute"]=1200;
            foreach(string label in new[]{"mark_return","mark_quarantine","mark_body"})if(Apply(mark))Roundtrip(mark,label);
            if(Apply(mark)){C.Npc(mark.State,"mark")["status"]="away";C.Npc(mark.State,"mark")["current_task"]="";Check(!mark.SaveGame("tests/artifacts/mainline-away/illegal-after-death.json"),"past departure cannot authorize away after a later authored death");}
            var illegal=Fresh("vera_pharmacy",4);C.Npc(illegal.State,"vera")["status"]="away";C.Npc(illegal.State,"vera")["location"]="pharmacy";Check(!illegal.SaveGame("tests/artifacts/mainline-away/illegal-away.json"),"arbitrary away actor without a completed authored action is rejected");
            illegal=Fresh("mark_departure",8);if(Apply(illegal)){C.Npc(illegal.State,"nina")["status"]="away";C.Npc(illegal.State,"nina")["current_task"]="";Check(!illegal.SaveGame("tests/artifacts/mainline-away/illegal-other-actor.json"),"Mark departure cannot authorize Nina away");}
            illegal=Fresh("vera_pharmacy",4);if(Apply(illegal)){C.M(illegal.State,"flags")["mainline_vera_pharmacy_departed"]=false;Check(!illegal.SaveGame("tests/artifacts/mainline-away/illegal-unconfirmed-departure.json"),"completion key without the applied departure effect is rejected");}
        }catch(Exception e){failures++;Console.WriteLine(e);}
        Console.WriteLine("Mainline authored-away save: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
