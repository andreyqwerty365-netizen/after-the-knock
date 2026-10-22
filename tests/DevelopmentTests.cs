using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class DevelopmentTests
{
    static int checks, failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> content;
    static GameModel New(){var c=D.Clone(content);c["events"]=new List<object>();var m=new GameModel(c,Path.Combine(Path.GetTempPath(),"atk-development-"+Guid.NewGuid().ToString("N")));m.NewGame();return m;}
    static void Admit(GameModel m,string id){m.State["minute"]=1200;m.State["visitor"]=id;C.M(m.State,"flags")["visitor_until"]=C.Now(m.State)+180;Check(m.Perform("door_admit").Ok,"admit "+id);}
    public static int Main()
    {
        content=GameContent.Load("Assets/StreamingAssets");
        Check(D.I(C.M(C.M(content,"campaign"),"rules"),"resident_capacity")==9,"campaign admits nine residents including Vera");
        Check(C.L(C.M(content,"horror"),"anomalies").Count==9,"nine authored anomaly families");
        Check(C.L(content,"events").Select(D.Map).Count(x=>D.S(x,"category")=="social_conflict")==8,"eight connected social conflicts");
        Check(C.L(content,"events").Select(D.Map).Count(x=>D.S(x,"category")=="chapter_climax")==4,"four once-only chapter climaxes");
        var m=New();foreach(string id in new[]{"lev","nina","mark","asya","tamara","ilya","pavel","arkady"})Admit(m,id);
        var live=C.M(m.State,"npcs").Values.Select(D.Map).Where(C.IsResident).ToList();
        Check(live.Count==9,"nine live residents");
        Check(live.All(n=>D.S(n,"room_slot")!=""),"every resident has an authored persistent slot");
        Check(live.Select(n=>D.S(n,"location")+"/"+D.S(n,"room_slot")).Distinct().Count()==9,"resident slots never overlap");
        foreach(var limit in new Dictionary<string,int>{{"kitchen",4},{"bedroom",6},{"infirmary",3},{"storage",3}})Check(live.Count(n=>D.S(n,"location")==limit.Key)<=limit.Value,"room capacity "+limit.Key);
        m.State["visitor"]="savva";string before=Json.Stringify(m.State);Check(!m.Perform("door_admit").Ok&&before==Json.Stringify(m.State),"tenth admission refuses atomically");
        m.State["visitor"]="";m.State["day"]=2;m.State["minute"]=480;Check(m.Perform("assign",C.Obj("npc","lev","task","cook")).Ok&&D.S(C.Npc(m.State,"lev"),"location")=="kitchen","cooking chooses a kitchen slot");
        string stable=D.S(C.Npc(m.State,"lev"),"room_slot");RoomPlacementSystem.Normalize(m.State,m.Content);Check(D.S(C.Npc(m.State,"lev"),"room_slot")==stable,"unrelated normalization preserves a working resident's place");
        C.Npc(m.State,"pavel")["status"]="isolated";RoomPlacementSystem.Normalize(m.State,m.Content);
        Check(D.S(C.Npc(m.State,"pavel"),"location")=="storage"&&C.M(m.State,"npcs").Values.Select(D.Map).Where(n=>D.S(n,"status")=="resident").All(n=>D.S(n,"location")!="storage"),"isolation removes ordinary workers from storage");
        Check(RoomPlacementSystem.Problem(m.State,m.Content,"arkady","storage")!="","explain why work beside isolated residents is unavailable");
        C.Npc(m.State,"pavel")["status"]="away";C.Npc(m.State,"arkady")["status"]="dead";RoomPlacementSystem.Normalize(m.State,m.Content);
        Check(!C.Npc(m.State,"pavel").ContainsKey("room_slot")&&!C.Npc(m.State,"arkady").ContainsKey("room_slot"),"away and dead residents lose rendered slots");
        C.Npc(m.State,"pavel")["status"]="resident";C.Npc(m.State,"arkady")["status"]="resident";RoomPlacementSystem.Normalize(m.State,m.Content);
        var positions=live.ToDictionary(n=>D.S(n,"id"),n=>D.S(n,"room_slot"));
        string save=Path.Combine(Path.GetTempPath(),"atk-development-save-"+Guid.NewGuid().ToString("N")+".json");
        try{Check(m.SaveGame(save),"save crowded house");var other=New();Check(other.LoadGame(save),"load crowded house");Check(positions.All(p=>D.S(C.Npc(other.State,p.Key),"room_slot")==p.Value),"save preserves slot assignment");}finally{if(File.Exists(save))File.Delete(save);if(File.Exists(save+".bak"))File.Delete(save+".bak");}
        m=New();before=Json.Stringify(m.State);Check(!m.Perform("basement_unlock").Ok&&before==Json.Stringify(m.State),"basement cannot unlock before day four");m.State["day"]=4;Check(m.Perform("basement_unlock").Ok&&D.B(C.M(m.State,"flags"),"basement_unlocked"),"pump inspection opens basement without any named NPC");
        m=New();Admit(m,"nina");m.State["minute"]=480;C.Npc(m.State,"vera")["health"]=40;
        Check(m.Perform("assign",C.Obj("npc","nina","task","treat","target","vera")).Ok&&D.S(C.Npc(m.State,"vera"),"location")=="infirmary"&&D.S(C.Npc(m.State,"nina"),"location")=="infirmary","patient and medic occupy separate infirmary places during treatment");
        m=New();Check(m.Perform("inspect_clue",C.Obj("source","radio")).Ok,"inspect physical clue");
        var clues=C.L(m.State,"journal").Select(D.Map).Where(e=>D.S(e,"id").StartsWith("evidence_")).ToList();Check(clues.Count==1,"physical inspection records one clue");
        before=Json.Stringify(m.State);Check(!m.Perform("compare_evidence",C.Obj("first","missing","second","missing2")).Ok&&before==Json.Stringify(m.State),"missing evidence comparison is atomic");
        m.State["day"]=2;Check(m.Perform("inspect_clue",C.Obj("source","radio")).Ok,"later observation creates distinct clue");clues=C.L(m.State,"journal").Select(D.Map).Where(e=>D.S(e,"id").StartsWith("evidence_")).ToList();
        Check(clues.Count==2&&m.Perform("compare_evidence",C.Obj("first",D.S(clues[0],"id"),"second",D.S(clues[1],"id"))).Ok,"compare two actual observations");
        before=Json.Stringify(m.State);Check(!m.Perform("confront",C.Obj("npc","outside","evidence",clues.Count>0?D.S(clues[0],"id"):"missing")).Ok&&before==Json.Stringify(m.State),"unavailable confrontation is atomic");
        Check(m.Perform("confront",C.Obj("npc","vera","evidence",D.S(clues[0],"id"))).Ok,"linked clues can be presented to a living resident");before=Json.Stringify(m.State);Check(!m.Perform("confront",C.Obj("npc","vera","evidence",D.S(clues[0],"id"))).Ok&&before==Json.Stringify(m.State),"testimony cannot award trust twice");
        m=New();m.State["day"]=10;double retainedFood=D.F(C.M(m.State,"resources"),"food");m.State.Remove("development_state");DevelopmentSystem.Initialize(m.State,m.Content,true);
        Check(D.F(C.M(m.State,"resources"),"food")==retainedFood&&D.S(C.Npc(m.State,"vera"),"status")=="resident","migration preserves stock and resident status");Check(D.B(C.M(m.State,"flags"),"event_"+D.S(C.L(C.M(content,"development"),"events").Select(D.Map).First(e=>D.I(e,"day")<10),"id")),"migration does not replay past new scenes");
        m=New();m.State["day"]=9;m.Perform("listen");m.Perform("countermeasure",C.Obj("method","radio"));string last="echo";
        for(int i=0;i<9;i++){var h=C.M(m.State,"horror_state");h["active"]="";h["next_at"]=C.Now(m.State);m.Perform("wait",C.Obj("minutes",1));string next=D.S(h,"active");Check(next!=""&&next!=last,"director avoids immediate repetition "+i);last=next;}
        m=New();var job=m.DayJobs().First(x=>C.M(x,"reward").ContainsKey("food"));double food=D.F(C.M(m.State,"resources"),"food");
        Check(m.Perform("day_job",C.Obj("id",D.S(job,"id"),"helper","vera")).Ok,"a free resident can help a production job");
        Check(D.F(C.M(m.State,"resources"),"food")>food,"helper productivity is tied to real work and costs");
        before=Json.Stringify(m.State);Check(!m.Perform("day_job",C.Obj("id",D.S(job,"id"),"helper","vera")).Ok&&before==Json.Stringify(m.State),"completed helper job cannot be farmed");
        m=New();var social=C.L(content,"events").Select(D.Map).First(e=>D.S(e,"category")=="social_conflict");m.State["pending_event"]=D.Clone(social);Check(m.Perform("choice",C.Obj("index",0)).Ok,"peaceful conflict branch resolves");
        Check(C.L(C.M(m.State,"development_state"),"aftermath").Count==1,"choice creates saved delayed consequence");double trust=D.F(C.Npc(m.State,"vera"),"trust");m.Perform("wait",C.Obj("minutes",180));Check(D.F(C.Npc(m.State,"vera"),"trust")>trust,"peaceful aftermath changes resident trust later");trust=D.F(C.Npc(m.State,"vera"),"trust");m.Perform("wait",C.Obj("minutes",180));Check(D.F(C.Npc(m.State,"vera"),"trust")==trust,"aftermath applied once");
        Console.WriteLine("Development checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}
