using System;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;

public static class CharacterStoryIsolationTests
{
    static int checks,failures,serial;
    static void Check(bool ok,string label)
    {checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Flags(GameModel model)=>C.M(model.State,"flags");
    static string GameplayState(GameModel model)
    {
        var snapshot=D.Clone(model.State);
        // Successful model actions rotate autosave slots even when gameplay does not advance.
        C.M(snapshot,"modernization").Remove("next_auto_slot");return Json.Stringify(snapshot);
    }
    static GameModel Fresh(string npc,string status="resident")
    {
        var model=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/character-story-isolation/case"+(++serial));
        model.NewGame();
        model.Perform("opening_start",C.Obj("manual_cycle",true));model.Perform("mainline_start");
        var flags=Flags(model);flags["opening_complete"]=true;flags["opening_prologue_finished"]=true;
        flags["first_morning_observed"]=true;flags["generator_started"]=true;flags["generator_repaired"]=true;
        model.State["day"]=3;model.State["minute"]=480;flags["cycle_phase"]="morning";
        flags["energy"]=10d;flags["energy_limit"]=10d;flags["energy_day"]=3;
        C.M(model.State,"horror_state")["active"]="";C.M(model.State,"horror_state")["next_at"]=1000000;
        foreach(var arrival in C.L(MainlineSystem.Definition(model.Content),"arrivals").Select(D.Map).Where(a=>D.I(a,"day")<=3))
        {string id=D.S(arrival,"id");C.L(C.M(model.State,"campaign_state"),"claimed_arrivals").Add(id);flags["event_"+id]=true;}
        var person=ModernizationSystem.Entity(model.State,npc);person["status"]=status;person["location"]=status=="isolated"?"storage":"kitchen";
        person["health"]=100d;person["fatigue"]=20d;person["current_task"]="";
        return model;
    }
    static void DoorConversation(string npc)
    {
        var model=Fresh(npc,"isolated");
        string expected=D.S(CharacterStorySystem.Definition(model.State,model.Content,npc),"fallback_isolated");
        Check(expected.Contains("двер"),npc+" has an authored conversation through the door");
        string before=GameplayState(model);
        Check(CharacterStorySystem.Available(model.State,model.Content,npc).Count==0,npc+" isolation hides physical personal scenes");
        var scene=CharacterStorySystem.Begin(model.State,model.Content,npc);
        Check(D.B(scene,"ok")&&D.B(scene,"fallback")&&D.S(scene,"opening")==expected,npc+" begins the authored isolated fallback");
        Check(C.L(scene,"choices").Count==0&&D.I(scene,"time_cost",-1)==0,npc+" door conversation offers no physical action or time cost");
        Check(GameplayState(model)==before,npc+" fallback does not consume a day, resources or personal progress");
        var repeated=model.Perform("story_begin",C.Obj("npc",npc));
        Check(repeated.Ok&&D.B(model.LastSceneResult,"fallback")&&GameplayState(model)==before,npc+" repeated model conversation is still free and leaves progress unchanged");
        Check(model.Perform("entity_release",C.Obj("entity",npc)).Ok,npc+" can leave isolation through the real game action");
        var resumed=model.Perform("story_begin",C.Obj("npc",npc));
        Check(resumed.Ok&&D.S(model.LastSceneResult,"id")==npc+"_01"&&!D.B(model.LastSceneResult,"fallback"),npc+" may start the physical scene on the same day after release");
    }
    static void SuspendedScene()
    {
        var model=Fresh("mark");
        Check(model.Perform("story_begin",C.Obj("npc","mark")).Ok&&D.S(Flags(model),"story_active_mark")=="mark_01","resident Mark starts a genuine personal scene");
        var mark=ModernizationSystem.Entity(model.State,"mark");mark["status"]="isolated";mark["location"]="storage";
        string before=Json.Stringify(model.State);
        var fallback=CharacterStorySystem.Begin(model.State,model.Content,"mark");
        Check(D.B(fallback,"fallback")&&Json.Stringify(model.State)==before,"quarantining an active scene preserves it and shows only the door conversation");
        var blocked=CharacterStorySystem.Resolve(model.State,model.Content,"mark","act");
        Check(!D.B(blocked,"ok")&&D.S(blocked,"result")==D.S(fallback,"opening"),"direct stale choice is rejected with the existing isolated dialogue");
        Check(Json.Stringify(model.State)==before,"rejected direct stale choice changes no resources, clock or story state");
        var modelBlocked=model.Perform("story_choice",C.Obj("npc","mark","choice","act"));
        Check(!modelBlocked.Ok&&Json.Stringify(model.State)==before,"the GameModel wrapper also rejects stale isolated choice without side effects");
        Check(model.Perform("entity_release",C.Obj("entity","mark")).Ok,"Mark can be released while his scene is suspended");
        var resumed=model.Perform("story_begin",C.Obj("npc","mark"));
        Check(resumed.Ok&&D.S(model.LastSceneResult,"id")=="mark_01"&&D.S(Flags(model),"story_active_mark")=="mark_01","release resumes the original scene despite its existing daily marker");
        Check(model.Perform("story_choice",C.Obj("npc","mark","choice","act")).Ok&&D.B(Flags(model),"story_done_mark_mark_01"),"resumed physical choice can complete only after release");
    }
    static void ScopedCopy()
    {
        var model=Fresh("mark");string copyId="copy_mark_isolated";
        var copy=D.Clone(ModernizationSystem.Entity(model.State,"mark"));copy["id"]=copyId;copy["entity_id"]=copyId;copy["character_id"]="mark";
        copy["origin"]="copy";copy["status"]="isolated";copy["location"]="storage";C.M(model.State,"entities")[copyId]=copy;
        string before=Json.Stringify(model.State);
        Check(CharacterStorySystem.Available(model.State,model.Content,copyId).Count==0,"an isolated copy also has no physical scenes");
        var fallback=CharacterStorySystem.Begin(model.State,model.Content,copyId);
        Check(D.B(fallback,"fallback")&&D.S(fallback,"npc")==copyId&&Json.Stringify(model.State)==before,"an isolated copy receives a free fallback without touching genuine progress");
        Check(model.Perform("entity_release",C.Obj("entity",copyId)).Ok,"the isolated copy can be released independently");
        var scene=CharacterStorySystem.Begin(model.State,model.Content,copyId);
        Check(D.S(scene,"id")==copyId+"_01"&&!Flags(model).ContainsKey("story_active_mark"),"released copy starts its own scene while genuine Mark stays unplayed");
    }
    public static int Main()
    {
        try{DoorConversation("mark");DoorConversation("nina");SuspendedScene();ScopedCopy();}
        catch(Exception exception){failures++;Console.WriteLine("FAIL exception: "+exception);}
        Console.WriteLine("CharacterStoryIsolation: "+checks+" checks, "+failures+" failures");
        return failures==0?0:1;
    }
}
