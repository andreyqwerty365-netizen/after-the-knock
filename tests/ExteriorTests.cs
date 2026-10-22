using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AfterTheKnock;

public static class ExteriorTests
{
    static int checks,failures,serial;
    static Dictionary<string,object> content;
    static Dictionary<string,object> P(params object[] a){var m=new Dictionary<string,object>();for(int i=0;i<a.Length;i+=2)m[(string)a[i]]=a[i+1];return m;}
    static void Check(bool c,string text){checks++;if(!c){failures++;Console.WriteLine("FAIL: "+text);}}
    static GameModel Fresh(Dictionary<string,object> package=null){var m=new GameModel(package??content,Path.Combine(".runtime/exterior-tests","case"+(++serial)));m.NewGame();return m;}
    static int Now(GameModel m){return (D.I(m.State,"day")-1)*1440+D.I(m.State,"minute");}
    static void Until(GameModel m,int target)
    {
        int guard=0;while(Now(m)<target&&D.S(m.State,"ending")==""&&guard++<200)
        {var e=D.Map(D.Get(m.State,"pending_event"));if(e.Count>0){int index=D.S(e,"id")=="expedition_warning"?1:0;if(!m.Perform("choice",P("index",index)).Ok){Check(false,"timeline choice must resolve");return;}}else m.Perform("wait",P("minutes",Math.Min(60,target-Now(m))));}
        Check(guard<200&&Now(m)>=target,"timeline reaches boundary without soft lock");
    }
    static Dictionary<string,object> Snapshot(GameModel m,string id)
    {
        var method=typeof(GameModel).GetMethod("ExteriorSnapshot");Check(method!=null,"GameModel offers read-only ExteriorSnapshot");return method==null?P():D.Map(method.Invoke(m,new object[]{id}));
    }
    static List<Dictionary<string,object>> Options(GameModel m)
    {
        var method=typeof(GameModel).GetMethod("QuestionOptions");Check(method!=null,"GameModel exposes individually addressable visitor questions");return method==null?new List<Dictionary<string,object>>():method.Invoke(m,null) as List<Dictionary<string,object>>??new List<Dictionary<string,object>>();
    }
    static void Questions()
    {
        var m=Fresh();Until(m,1220);var replies=new List<string>();
        foreach(string question in new[]{"route","weather","companion"}){var r=m.Perform("door_question",P("question",question));Check(r.Ok,"first visitor answers explicit question "+question);replies.Add(r.Message);}
        Check(replies.Distinct().Count()==3&&replies.All(x=>x.Length>45),"three question topics have distinct expressive replies");
        string before=Json.Stringify(m.State);Check(!m.Perform("door_question",P("question","route")).Ok&&Json.Stringify(m.State)==before,"repeated question is rejected atomically");
        Check(!m.Perform("door_question",P("question","bogus")).Ok&&Json.Stringify(m.State)==before,"unknown question cannot consume time");
        var options=Options(m);Check(options.All(x=>!D.B(x,"asked"))&&!options.Any(x=>new[]{"route","weather","home","shelter","companion"}.Contains(D.S(x,"id"))),"asked questions disappear and remaining branches stay available");
        string questionSave=".runtime/exterior-tests/questions.save.json";Check(m.SaveGame(questionSave),"save asked topic ledger");var questionCopy=Fresh();Check(questionCopy.LoadGame(questionSave)&&!Options(questionCopy).Any(x=>D.S(x,"id")=="companion"),"asked topic ledger survives loading");Check(D.S(Snapshot(questionCopy,"door"),"last_question")=="companion"&&D.S(Snapshot(questionCopy,"door"),"last_answer")==replies.Last(),"expressive last answer survives loading");
        Check(m.Perform("door_admit").Ok&&Options(m).Count==0,"all questions do not deadlock admission");
        var legacy=Fresh();Until(legacy,1220);Check(legacy.Perform("door_question").Ok&&legacy.Perform("door_question").Ok&&!legacy.Perform("door_question").Ok,"legacy two-question API preserved");
        foreach(string id in new[]{"lev","nina","mark","stranger"})
        {var visitor=Fresh();visitor.State["visitor"]=id;D.Map(visitor.State["flags"])["visitor_until"]=Now(visitor)+300;D.Map(visitor.State["flags"])["door_questions"]=0;Check(Options(visitor).Count>=3,id+" has specific question choices");foreach(string q in new[]{"route","weather","companion"})Check(visitor.Perform("door_question",P("question",q)).Ok,id+" accepts "+q);}
    }
    static void ReadOnlyViews()
    {
        var m=Fresh();string before=Json.Stringify(m.State);foreach(string id in new[]{"door","window","neighbor"})
        {var s=Snapshot(m,id);if(s.Count==0)continue;foreach(string key in new[]{"view_id","art","title","description","event_id","portrait_id","mood","night"})Check(s.ContainsKey(key),id+" snapshot has "+key);Check(D.S(s,"art").StartsWith("Art/Exterior/"),"canonical exterior art path");Check(!D.B(s,"night"),"day view at new game");s["description"]="caller mutation";}
        Check(Json.Stringify(m.State)==before,"view rendering and returned-map edits are read-only");m.State["minute"]=1320;Check(D.B(Snapshot(m,"window"),"night"),"night changes view presentation flag");
        m.State["visitor"]="lev";Check(D.S(Snapshot(m,"door"),"portrait_id")=="lev","peephole snapshot exposes current visitor portrait");
    }
    static void GardenAndNeighbor()
    {
        var garden=Fresh();Until(garden,990);Check(D.S(Snapshot(garden,"window"),"art")=="Art/Exterior/garden_watcher","authored garden visitor appears with time");
        Check(garden.Perform("window").Ok&&D.List(garden.State["journal"]).Any(x=>D.S(D.Map(x),"id").StartsWith("exterior_window_")),"observing garden records discovered clue");
        var ignored=Fresh();Check(D.S(Snapshot(ignored,"neighbor"),"art")=="Art/Exterior/neighbor","neighbor starts as ordinary lit house");Until(ignored,2040);
        Check(D.S(Snapshot(ignored,"neighbor"),"art")=="Art/Exterior/neighbor_signal","second day house asks for signal");Check(ignored.Perform("neighbor").Ok,"second-window observation action supported");
        Until(ignored,3480);Check(D.S(Snapshot(ignored,"neighbor"),"art")=="Art/Exterior/neighbor_smoke","third day smoke has separate story state");Until(ignored,3840);
        Check(D.S(Snapshot(ignored,"neighbor"),"art")=="Art/Exterior/neighbor_burned","unanswered signal changes house outcome");
        var helped=Fresh();Until(helped,2040);Check(helped.Perform("neighbor_signal").Ok,"responding to active neighbor request is accepted");string before=Json.Stringify(helped.State);Check(!helped.Perform("neighbor_signal").Ok&&Json.Stringify(helped.State)==before,"repeat response is atomic");
        string path=".runtime/exterior-tests/signal.save.json";Check(helped.SaveGame(path),"save exterior signal consequence");var restored=Fresh();Check(restored.LoadGame(path),"load exterior signal consequence");Until(restored,3840);
        Check(D.S(Snapshot(restored,"neighbor"),"art")=="Art/Exterior/neighbor_safe","answered signal survives load and yields safe outcome");
        Check(D.F(D.Map(restored.State["resources"]),"water")>D.F(D.Map(ignored.State["resources"]),"water"),"helpful response has meaningful resource consequence");
        var early=Fresh();before=Json.Stringify(early.State);Check(!early.Perform("neighbor_signal").Ok&&Json.Stringify(early.State)==before,"signal action gated before request");
        double water=D.F(D.Map(restored.State["resources"]),"water");restored.Perform("wait",P("minutes",30));Check(D.F(D.Map(restored.State["resources"]),"water")==water,"neighbor outcome resource reward applies once");
    }
    static void SaveValidation()
    {
        var m=Fresh();Until(m,1220);m.Perform("door_question",P("question","route"));string path=".runtime/exterior-tests/invalid-upgrade-"+Guid.NewGuid().ToString("N")+".json";m.SaveGame(path);var original=D.Map(Json.Parse(File.ReadAllText(path)));var bad=D.Clone(original);D.Map(D.Map(D.Map(bad["state"])["visitor_questions"])["lev"])["asked"]=P("route",true);File.WriteAllText(path,Json.Stringify(bad));string before=Json.Stringify(m.State);
        Check(!m.LoadGame(path)&&Json.Stringify(m.State)==before,"malformed asked ledger rejected atomically");
        bad=D.Clone(original);D.Map(D.Map(bad["state"])["exterior"])["neighbor_signaled"]="yes";File.WriteAllText(path,Json.Stringify(bad));Check(!m.LoadGame(path)&&Json.Stringify(m.State)==before,"malformed exterior signal rejected atomically");
        bad=D.Clone(original);var oldState=D.Map(bad["state"]);oldState.Remove("exterior");oldState.Remove("visitor_questions");File.WriteAllText(path,Json.Stringify(bad));var old=Fresh();Check(old.LoadGame(path)&&Options(old).Count>=3&&D.S(Snapshot(old,"neighbor"),"art")=="Art/Exterior/neighbor","old saves upgrade with clean external and question state");
    }
    public static int Main()
    {
        try{content=D.Map(Json.Parse(File.ReadAllText("Assets/StreamingAssets/content.json")));Questions();ReadOnlyViews();GardenAndNeighbor();SaveValidation();}catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        Console.WriteLine("Exterior checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}


