using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class CharacterStoryTests
{
    static int checks, failures, serial;
    static Dictionary<string,object> content;
    static Dictionary<string,object> M(object value) { return (Dictionary<string,object>)value; }
    static List<object> L(object value) { return (List<object>)value; }

    public static int Main()
    {
        try
        {
            content=D.Map(Json.Parse(File.ReadAllText("Assets/StreamingAssets/content.json")));
            var payload=D.Map(Json.Parse(File.ReadAllText("Assets/StreamingAssets/character-stories.json")));
            content["character_stories"]=D.Get(payload,"stories");
            Check(L(content["character_stories"]).Count==16,"real story payload contains all 16 NPCs");
            DailyAndOutsider();
            AtomicResources();
            BranchReachable("care");
            BranchReachable("action");
        }
        catch(Exception e) { failures++;Console.WriteLine("FAIL exception: "+e); }
        Console.WriteLine("Character story checks: "+checks+"; failures: "+failures);
        return failures==0?0:1;
    }

    static void Check(bool ok,string message) { checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+message);} }
    static GameModel Fresh()
    {
        string dir=Path.Combine("tests/artifacts/character-stories","case"+(++serial));Directory.CreateDirectory(dir);
        string collection=Path.Combine(dir,"endings.collection.json");if(File.Exists(collection))File.Delete(collection);
        var model=new GameModel(content,dir);model.NewGame();return model;
    }
    static Dictionary<string,object> Npc(GameModel m,string id) { return M(M(m.State["npcs"])[id]); }
    static Dictionary<string,object> Flags(GameModel m) { return M(m.State["flags"]); }

    static void DailyAndOutsider()
    {
        var outsider=Fresh();outsider.State["visitor"]="lev";
        Check(CharacterStorySystem.Available(outsider.State,content,"lev").Count==0,"outside visitor cannot start a personal story at the door");
        var blocked=CharacterStorySystem.Begin(outsider.State,content,"lev");
        Check(!D.B(blocked,"ok"),"Begin rejects an outside visitor");
        Flags(outsider)["story_active_lev"]="lev_01";var before=Json.Stringify(outsider.State);
        var resolution=CharacterStorySystem.Resolve(outsider.State,content,"lev","listen");
        Check(!D.B(resolution,"ok")&&Json.Stringify(outsider.State)==before,"Resolve rejects a nonresident atomically even when a stale scene id exists");

        var model=Fresh();var first=CharacterStorySystem.Begin(model.State,content,"vera");
        Check(D.S(first,"id")=="vera_01","first available Vera scene begins");
        Check(D.S(CharacterStorySystem.Begin(model.State,content,"vera"),"id")=="vera_01","reopening an active scene returns the same scene");
        var solved=CharacterStorySystem.Resolve(model.State,content,"vera","listen");
        Check(D.B(solved,"ok")&&!D.B(solved,"completed"),"ordinary story choice resolves without completing the arc");
        var fallback=CharacterStorySystem.Begin(model.State,content,"vera");
        Check(D.B(fallback,"fallback")&&D.I(fallback,"time_cost",-1)==0&&D.I(Flags(model),"story_fallback_day_vera")==D.I(model.State,"day"),"second scene request that day returns a zero-time fallback");
        Check(D.B(Flags(model),"story_done_vera_vera_01"),"scene completion uses a scalar save flag");
    }

    static void AtomicResources()
    {
        var cloned=D.Map(Json.Parse(Json.Stringify(content)));
        var story=L(cloned["character_stories"]).Select(D.Map).First(x=>D.S(x,"npc")=="vera");
        var scene=L(story["scenes"]).Select(D.Map).First(x=>D.S(x,"id")=="vera_01");
        var choice=L(scene["choices"]).Select(D.Map).First(x=>D.S(x,"id")=="listen");
        M(M(choice["effects"])["resources"])["materials"]=-1;
        var model=Fresh();M(model.State["resources"])["materials"]=0d;
        CharacterStorySystem.Begin(model.State,cloned,"vera");string before=Json.Stringify(model.State);
        var result=CharacterStorySystem.Resolve(model.State,cloned,"vera","listen");
        Check(!D.B(result,"ok")&&D.S(result,"result").Contains("не хватает"),"choice requiring unavailable resources is rejected");
        Check(Json.Stringify(model.State)==before,"unaffordable resolution leaves the full state unchanged");
    }

    static void BranchReachable(string branch)
    {
        var model=Fresh();
        for(int stage=1;stage<=5;stage++)
        {
            if(stage>1)model.State["day"]=D.I(model.State,"day")+1;
            var scene=CharacterStorySystem.Begin(model.State,content,"vera");
            Check(D.S(scene,"id")=="vera_"+stage.ToString("00"),branch+" route opens Vera stage "+stage);
            string choice=branch=="care"?"listen":"act";
            var result=CharacterStorySystem.Resolve(model.State,content,"vera",choice);
            Check(D.B(result,"ok")&&!D.B(result,"completed"),branch+" route resolves Vera stage "+stage);
        }
        model.State["day"]=D.I(model.State,"day")+1;
        var available=CharacterStorySystem.Available(model.State,content,"vera");
        string expected="vera_ending_"+branch;
        Check(available.Count==1&&D.S(available[0],"id")==expected,branch+" choice reaches its exclusive ending scene");
        var ending=CharacterStorySystem.Begin(model.State,content,"vera");
        var close=CharacterStorySystem.Resolve(model.State,content,"vera","close");
        Check(D.B(close,"ok")&&D.B(close,"completed")&&D.S(ending,"id")==expected,branch+" ending completes with authored NPC reply");
        Check(D.S(close,"npc_reply")!=""&&CharacterStorySystem.Available(model.State,content,"vera").Count==0,"completed route does not reopen");

        string save="tests/artifacts/character-stories/"+branch+".save.json";
        Check(model.SaveGame(save),branch+" story progress saves");
        var restored=new GameModel(content,Path.Combine("tests/artifacts/character-stories","reload-"+branch));restored.NewGame();
        Check(restored.LoadGame(save),branch+" story progress loads");
        Check(D.B(Flags(restored),"story_done_vera_vera_ending_"+branch)&&D.B(Flags(restored),"story_ending_vera_"+branch),branch+" story scalar flags survive save/load");
    }
}
