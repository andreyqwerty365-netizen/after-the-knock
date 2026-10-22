using System;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class CampaignIntegrationTests
{
    static int checks,failures;
    static void Check(bool ok,string message){checks++;if(!ok){failures++;Console.WriteLine("FAIL "+message);}}
    public static int Main()
    {
        var content=GameContent.Load("Assets/StreamingAssets");content["events"]=new System.Collections.Generic.List<object>();
        content["campaign"]=C.Obj("chapters",new System.Collections.Generic.List<object>(),"rules",C.Obj(),"daily_work",new System.Collections.Generic.List<object>{C.Obj("day",1,"offers",new System.Collections.Generic.List<object>{C.Obj("id","water","title","Вода","duration",180,"cost",C.Obj(),"reward",C.Obj("water",3),"completion","Вода собрана.")})},"finale",C.Obj("start_day",12,"end_day",14,"routes",new System.Collections.Generic.List<object>{C.Obj("id","alone","requirements",C.Obj())}));
        content["pacing"]=C.Obj("enabled",true,"action_minutes",C.Obj("talk",45));
        var model=new GameModel(content,Path.Combine(Path.GetTempPath(),"atk-campaign-tests"));model.NewGame();
        Check(model.Perform("day_job",C.Obj("id","water")).Ok,"day job usable");Check(D.I(model.State,"minute")==660,"day job advances three hours");
        Check(!model.Perform("day_job",C.Obj("id","water")).Ok,"day job cannot be farmed");
        model.State["minute"]=1170;string before=Json.Stringify(model.State);Check(!model.Perform("repair").Ok&&Json.Stringify(model.State)==before,"night-crossing job is atomic");
        model.State["minute"]=800;Check(model.Perform("story_begin",C.Obj("npc","vera")).Ok,"personal scene starts");
        var active=D.S(C.M(model.State,"flags"),"story_active_vera");var story=C.L(content,"character_stories").Select(D.Map).First(x=>D.S(x,"npc")=="vera");var scene=C.L(story,"scenes").Select(D.Map).First(x=>D.S(x,"id")==active);
        var choice=D.Map(C.L(scene,"choices")[0]);Check(model.Perform("story_choice",C.Obj("npc","vera","choice",D.S(choice,"id"))).Ok,"personal choice resolves");
        Check(D.I(model.State,"minute")>800,"story choice spends time");Check(!model.Perform("leave").Ok,"finale cannot happen on day one");
        Check(model.SaveGame()&&model.LoadGame(),"campaign and stories save/load");
        var watchContent=GameContent.Load("Assets/StreamingAssets");watchContent["events"]=new System.Collections.Generic.List<object>();var guardModel=new GameModel(watchContent,Path.Combine(Path.GetTempPath(),"atk-watch-tests"));guardModel.NewGame();guardModel.State["minute"]=1200;guardModel.State["visitor"]="stranger";C.M(guardModel.State,"flags")["visitor_until"]=C.Now(guardModel.State)+180;C.M(guardModel.State,"flags")["door_questions"]=0;
        Check(guardModel.Perform("door_admit").Ok&&guardModel.Perform("assign",C.Obj("npc","vera","task","watch")).Ok,"night visitor can be admitted with a guard");
        Check(guardModel.Perform("sleep",C.Obj("hours",8)).Ok&&D.S(guardModel.State,"ending")=="","normal eight-hour sleep stays protected by the night watch");
        Console.WriteLine("Campaign integration: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
