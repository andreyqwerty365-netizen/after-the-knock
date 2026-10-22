using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class DialogueContinuityRegressionTests
{
    static int checks,failures,serial;
    static void Check(bool ok,string message){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+message);}}
    static GameModel Fresh(Dictionary<string,object> content,string npc,int order,bool facts)
    {
        var m=new GameModel(content,"tests/artifacts/dialogue-continuity/case-"+(++serial));m.NewGame();m.State["day"]=4;
        C.Npc(m.State,npc)["status"]="resident";
        var f=C.M(m.State,"flags");f["mainline_early_facts"]=facts;
        for(int i=1;i<order;i++)f["story_done_"+npc+"_"+npc+"_0"+i]=true;
        f["narrative_hook_"+npc+"_0"+order]=true;
        return m;
    }
    static Dictionary<string,object> Scene(Dictionary<string,object> content,string npc,string id)
    {
        var story=C.L(content,"character_stories").Select(D.Map).First(s=>D.S(s,"npc")==npc);
        return C.L(story,"scenes").Select(D.Map).First(s=>D.S(s,"id")==id);
    }
    static void Continuity(Dictionary<string,object> content,string npc,int order,string source)
    {
        string id=npc+"_0"+order;
        var noFacts=Fresh(content,npc,order,false);
        var original=CharacterStorySystem.Begin(noFacts.State,content,npc);
        Check(D.S(original,"id")==id,source+" legacy scene id remains stable");
        string immutable=Json.Stringify(Scene(content,npc,id));
        foreach(string choiceId in new[]{"listen","act"})
        {
            var m=Fresh(content,npc,order,true);
            var presented=CharacterStorySystem.Begin(m.State,content,npc);
            Check(D.S(presented,"id")==id&&D.S(presented,"opening")!=D.S(original,"opening"),source+" "+npc+" reacts to already discussed facts");
            var shownChoice=C.L(presented,"choices").Select(D.Map).First(c=>D.S(c,"id")==choiceId);
            var baseChoice=C.L(original,"choices").Select(D.Map).First(c=>D.S(c,"id")==choiceId);
            Check(D.S(shownChoice,"npc_reply")!=D.S(baseChoice,"npc_reply")&&D.S(shownChoice,"result")!=D.S(baseChoice,"result"),source+" "+npc+" offers a new consequence, not the old confession");
            Check(Json.Stringify(C.M(shownChoice,"effects"))==Json.Stringify(C.M(baseChoice,"effects")),source+" text variant preserves authored effects");
            string save="tests/artifacts/dialogue-continuity/active-"+(++serial)+".json";
            Check(m.SaveGame(save),source+" active conditional scene saves");
            var loaded=Fresh(content,npc,order,false);Check(loaded.LoadGame(save),source+" active scene reloads");
            var resumed=CharacterStorySystem.Begin(loaded.State,content,npc);
            Check(D.S(resumed,"id")==id&&D.S(resumed,"opening")==D.S(presented,"opening"),source+" save retains scene and prior knowledge");
            var answer=CharacterStorySystem.Resolve(loaded.State,content,npc,choiceId);
            Check(D.B(answer,"ok")&&D.S(answer,"npc_reply")==D.S(shownChoice,"npc_reply")&&D.S(answer,"result")==D.S(shownChoice,"result"),source+" resolving uses the answer the player saw");
            Check(D.B(C.M(loaded.State,"flags"),"story_done_"+npc+"_"+id)&&D.S(answer,"next_scene")==D.S(baseChoice,"next"),source+" same completion flag and next scene");
            Check(Json.Stringify(Scene(content,npc,id))==immutable,source+" runtime variant does not mutate shared content");
        }
    }
    static void VariantGuards(Dictionary<string,object> content)
    {
        var fixture=D.Clone(content);var scene=Scene(fixture,"nina","nina_02");
        var variant=D.Map(C.L(scene,"variants").First());
        var m=Fresh(fixture,"nina",2,true);var f=C.M(m.State,"flags");
        variant["excludes"]=new List<object>{"nina_stretcher_count"};f["nina_stretcher_count"]=true;
        Check(D.S(CharacterStorySystem.ResolveScene(m.State,scene),"opening")==D.S(scene,"opening"),"an excluded fact prevents a text variant");
        variant["excludes"]=new List<object>();variant["requires"]=new List<object>{"mainline_early_facts","nina_stretcher_count"};f["nina_stretcher_count"]=false;
        Check(D.S(CharacterStorySystem.ResolveScene(m.State,scene),"opening")==D.S(scene,"opening"),"all prior facts must be present, not just one");
        f["nina_stretcher_count"]=true;
        Check(D.S(CharacterStorySystem.ResolveScene(m.State,scene),"opening")==D.S(variant,"opening"),"satisfied conditions select the authored variant");
    }
    public static int Main()
    {
        try
        {
            var content=GameContent.Load("Assets/StreamingAssets");
            Continuity(content,"nina",2,"merged");Continuity(content,"lev",3,"merged");
            VariantGuards(content);
            var raw=D.Clone(content);raw["character_stories"]=D.Get(D.Map(Json.Parse(File.ReadAllText("Assets/StreamingAssets/character-stories.json"))),"stories");
            Continuity(raw,"nina",2,"base");Continuity(raw,"lev",3,"base");
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        Console.WriteLine("Dialogue continuity: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
