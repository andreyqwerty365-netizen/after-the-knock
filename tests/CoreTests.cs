using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class CoreTests
{
    static int checks, failures, serial;
    static Dictionary<string, object> content;
    public static int Main()
    {
        try { content=M(Json.Parse(File.ReadAllText("Assets/StreamingAssets/content.json"))); Actions(); Tasks(); Sleep(); Story(); Saving(); DataDriven(); RegressionEdges(); HostIntrusion(); JournalMetadata(); PresentationMigration(); }
        catch(Exception e) { failures++; Console.WriteLine("FAIL exception: "+e); }
        Console.WriteLine("Core checks: "+checks+"; failures: "+failures); return failures==0?0:1;
    }
    static Dictionary<string,object> M(object v) { return (Dictionary<string,object>)v; }
    static List<object> L(object v) { return (List<object>)v; }
    static double N(Dictionary<string,object> m,string k) { return Convert.ToDouble(m[k]); }
    static bool B(Dictionary<string,object> m,string k) { return m.ContainsKey(k)&&Convert.ToBoolean(m[k]); }
    static string S(Dictionary<string,object> m,string k) { return Convert.ToString(m[k]); }
    static Dictionary<string,object> P(params object[] a) { var m=new Dictionary<string,object>(); for(int i=0;i<a.Length;i+=2)m[(string)a[i]]=a[i+1];return m; }
    static void Check(bool c,string text) { checks++;if(!c){failures++;Console.WriteLine("FAIL: "+text);} }
    static GameModel Fresh(Dictionary<string,object> c=null)
    {
        string dir=Path.Combine("tests/artifacts/core","case"+(++serial)); Directory.CreateDirectory(dir);
        string collection=Path.Combine(dir,"endings.collection.json");if(File.Exists(collection))File.Delete(collection);
        var m=new GameModel(c??content,dir);m.NewGame();return m;
    }
    static Dictionary<string,object> Npc(GameModel m,string id) { return M(M(m.State["npcs"])[id]); }
    static Dictionary<string,object> F(GameModel m) { return M(m.State["flags"]); }
    static Dictionary<string,object> R(GameModel m) { return M(m.State["resources"]); }
    static int Now(GameModel m) { return (int)(N(m.State,"day")-1)*1440+(int)N(m.State,"minute"); }
    static void Until(GameModel m,int target)
    {
        int guard=0;while(Now(m)<target&&S(m.State,"ending")==""&&guard++<100){var e=M(m.State["pending_event"]);if(e.Count>0)m.Perform("choice",P("index",S(e,"id")=="expedition_warning"?1:0));else m.Perform("wait",P("minutes",Math.Min(60,target-Now(m))));}Check(guard<100,"time loop progresses");
    }
    static void Actions()
    {
        var m=Fresh();Check(Now(m)==480&&S(Npc(m,"vera"),"status")=="resident","starts at 08:00 with Vera");string before=Json.Stringify(m.State);
        Check(!m.Perform("bad").Ok&&Json.Stringify(m.State)==before,"unknown action atomic");Check(!m.Perform("wait",P("minutes",-1)).Ok&&Json.Stringify(m.State)==before,"negative wait atomic");
        Check(S(Npc(m,"vera"),"location")=="bedroom","Vera has a visible room assignment at game start");Check(m.Perform("clock").Ok&&Now(m)==485&&m.ClockText()=="08:05"&&m.Phase()=="День","clock action/time/phase");Until(m,1220);
        Check(S(m.State,"visitor")=="lev","scheduled Lev visitor arrives at night");Check(m.Perform("door_question").Ok&&L(m.State["journal"]).Count>0,"testimony enters journal");
        m.Perform("window");Check(L(m.State["journal"]).Any(x=>S(M(x),"kind")=="contradiction"),"incompatible evidence creates contradiction");
        Check(m.Perform("door_admit").Ok&&S(Npc(m,"lev"),"status")=="resident"&&S(Npc(m,"lev"),"location")=="kitchen"&&S(m.State,"visitor")=="","admit joins group and assigns room");R(m)["materials"]=0;before=Json.Stringify(m.State);
        Check(!m.Perform("repair").Ok&&Json.Stringify(m.State)==before,"unaffordable repair atomic");Check(!m.Perform("ration",P("mode","bad")).Ok&&Json.Stringify(m.State)==before,"invalid ration atomic");
    }
    static void Tasks()
    {
        var m=Fresh();double initial=N(m.State,"generator");Check(m.Perform("assign",P("npc","vera","task","repair")).Ok,"assign repair");Check(Now(m)==485&&L(m.State["tasks"]).Count==1,"task starts asynchronously");
        Check(!m.Perform("assign",P("npc","vera","task","cook")).Ok,"busy NPC rejected");Until(m,750);Check(L(m.State["tasks"]).Count==0&&N(m.State,"generator")>initial&&B(F(m),"generator_repaired"),"parallel repair completes");
        var skilled=Fresh();Npc(skilled,"lev")["status"]="resident";skilled.Perform("assign",P("npc","lev","task","repair"));var tired=Fresh();Npc(tired,"vera")["fatigue"]=80;tired.Perform("assign",P("npc","vera","task","repair"));
        Check(N(M(L(skilled.State["tasks"])[0]),"finish_at")<N(M(L(tired.State["tasks"])[0]),"finish_at"),"skills/fatigue affect duration");
        Npc(m,"vera")["health"]=35;m.Perform("assign",P("npc","vera","task","treat"));Until(m,930);Check(N(Npc(m,"vera"),"health")>35,"treatment heals");Check(m.Perform("ration",P("mode","minimum")).Ok,"minimum ration valid");
    }
    static void Sleep()
    {
        var m=Fresh();double food=N(R(m),"food");m.Perform("sleep",P("hours",8));Check(Now(m)==960&&B(F(m),"slept"),"sleep advances full world");Check(S(m.State,"visitor")=="","daytime has no visitor arrivals");Check(N(R(m),"food")<food,"sleep consumes food");Until(m,1200);Check(S(m.State,"visitor")=="lev","visitor arrives at night");m.Perform("door_refuse");Until(m,1220);
        Check(B(F(m),"generator_failed")&&N(m.State,"generator")<=20,"unrepaired generator deadline");Check(S(M(m.State["weather"]),"id")=="acid_rain","weather anomaly");
        var guard=Fresh();Until(guard,1081);guard.Perform("assign",P("npc","vera","task","watch"));Until(guard,1200);guard.Perform("sleep",P("hours",7));Check(S(guard.State,"visitor")=="lev","night watch keeps arriving guest until awakening");
        var ration=Fresh();ration.Perform("ration",P("mode","minimum"));double health=N(Npc(ration,"vera"),"health");ration.Perform("sleep",P("hours",8));Check(N(Npc(ration,"vera"),"health")<health,"minimum rations cost health");
    }
    static void Story()
    {
        var m=Fresh();Check(m.Perform("expedition",P("npc","vera")).Ok&&S(Npc(m,"vera"),"status")=="away","expedition starts");m.Perform("wait",P("minutes",120));Check(S(M(m.State["pending_event"]),"id")=="expedition_warning","expedition complication interrupts");string before=Json.Stringify(m.State);
        Check(!m.Perform("repair").Ok&&Json.Stringify(m.State)==before,"event blocks action");Check(!m.Perform("choice",P("index",99)).Ok&&Json.Stringify(m.State)==before,"invalid choice atomic");m.Perform("choice",P("index",1));Until(m,850);
        Check(S(Npc(m,"vera"),"status")=="resident"&&B(F(m),"route_known"),"automated return learns route");Check(!m.Perform("leave").Ok,"evacuation requires preparation");m.Perform("repair");m.Perform("radio");m.Perform("talk",P("npc","vera"));
        double power=N(m.State,"generator");m.State["generator"]=0d;string powerless=Json.Stringify(m.State);Check(!m.Perform("leave").Ok&&Json.Stringify(m.State)==powerless,"departure requires present working generator");m.State["generator"]=power;
        Check(m.Perform("leave").Ok&&S(m.State,"ending")=="evacuation","prepared group evacuation ending");Check(!m.Perform("wait").Ok,"ending blocks actions");int count=L(m.State["collection"]).Count;m.NewGame();Check(S(m.State,"ending")==""&&L(m.State["collection"]).Count==count,"new game retains ending collection");
        string transfer="tests/artifacts/core/collection-transfer.json";m.SaveGame(transfer);string importDir="tests/artifacts/core/imported-collection";Directory.CreateDirectory(importDir);string importCollection=Path.Combine(importDir,"endings.collection.json");if(File.Exists(importCollection))File.Delete(importCollection);var imported=new GameModel(content,importDir);imported.NewGame();Check(imported.LoadGame(transfer),"import save containing an earned ending");var reopened=new GameModel(content,importDir);reopened.NewGame();Check(L(reopened.State["collection"]).Count==count,"imported collection persists across process restart");
        var doom=Fresh();foreach(var resource in R(doom).Keys.ToList())R(doom)[resource]=10000d;Until(doom,2820);Check(S(doom.State,"visitor")=="stranger","stranger arrives after the earlier night visitor");doom.Perform("door_admit");doom.Perform("sleep",P("hours",8));Check(S(doom.State,"ending")=="house_lost"&&S(doom.State,"ending_reason")=="intrusion","admitted stranger wins during unwatched night");
        Check(L(doom.State["log"]).Cast<string>().Any(x=>x.Contains("Вы впустили портниху без дежурства")),"stranger ending journal records the unchecked admission");
        var recall=Fresh();recall.Perform("expedition",P("npc","vera"));recall.Perform("wait",P("minutes",120));recall.Perform("choice",P("index",0));Until(recall,760);Check(!B(F(recall),"route_known")&&S(Npc(recall,"vera"),"status")=="resident","recalled expedition has no route");
    }
    static void Saving()
    {
        var m=Fresh();m.Perform("expedition",P("npc","vera"));m.Perform("wait",P("minutes",120));string path="tests/artifacts/core/pending.save.json";Check(m.SaveGame(path),"save pending expedition");var copy=Fresh();Check(copy.LoadGame(path),"load valid save");
        Check(Json.Stringify(copy.State["pending_event"])==Json.Stringify(m.State["pending_event"])&&Json.Stringify(copy.State["tasks"])==Json.Stringify(m.State["tasks"]),"load preserves tasks and choices");copy.Perform("choice",P("index",1));Until(copy,860);Check(B(F(copy),"route_known"),"restored task finishes");
        string before=Json.Stringify(copy.State);File.WriteAllText("tests/artifacts/core/bad.save.json","{\"schema\":1,\"state\":{\"day\":-3}}");Check(!copy.LoadGame("tests/artifacts/core/bad.save.json")&&Json.Stringify(copy.State)==before,"invalid save atomic");
        var corrupt=M(Json.Parse(File.ReadAllText(path)));M(M(corrupt["state"])["npcs"])["vera"]=P();File.WriteAllText("tests/artifacts/core/bad.save.json",Json.Stringify(corrupt));Check(!copy.LoadGame("tests/artifacts/core/bad.save.json")&&Json.Stringify(copy.State)==before,"malformed nested NPC rejected");
        Check(!copy.LoadGame("tests/artifacts/core/missing.json")&&Json.Stringify(copy.State)==before,"missing save atomic");Check(!copy.SaveGame(Path.Combine(path,"impossible")),"save IO errors return false");
    }
    static void DataDriven()
    {
        var package=M(Json.Parse(Json.Stringify(content)));L(package["events"]).Clear();L(package["events"]).Add(P("id","custom_event","day",1,"minute",500,"type","resource","title","Test","text","Test","choices",new List<object>{P("text","Pay","effects",P("resources",P("materials",-3),"flags",P("custom_done",true)))}));
        var m=Fresh(package);m.Perform("wait",P("minutes",30));Check(S(M(m.State["pending_event"]),"id")=="custom_event","JSON controls schedule");R(m)["materials"]=0;string before=Json.Stringify(m.State);Check(!m.Perform("choice",P("index",0)).Ok&&Json.Stringify(m.State)==before,"JSON choice price validated");R(m)["materials"]=5;m.Perform("choice",P("index",0));Check(N(R(m),"materials")==2&&B(F(m),"custom_done"),"JSON effects applied once");
    }
    static void RegressionEdges()
    {
        var m=Fresh();F(m)["player_departure"]=false;string before=Json.Stringify(m.State);Check(!m.Perform("leave").Ok&&Json.Stringify(m.State)==before,"failed departure preserves preexisting flags");
        var deprived=Fresh();M(deprived.State["player"])["health"]=5;R(deprived)["food"]=0;R(deprived)["water"]=0;deprived.Perform("sleep",P("hours",8));
        Check(S(deprived.State,"ending")=="house_lost"&&D.S(deprived.State,"ending_reason")=="deprivation"&&L(deprived.State["collection"]).Count==0,"survival death has truthful text and does not unlock stranger card");
        var bad=Fresh();bad.Perform("expedition",P("npc","vera"));bad.Perform("wait",P("minutes",120));string path="tests/artifacts/core/malformed-choice-"+Guid.NewGuid().ToString("N")+".json";bad.SaveGame(path);var save=M(Json.Parse(File.ReadAllText(path)));M(L(M(M(save["state"])["pending_event"])["choices"])[0])["effects"]=P("resources",P("materials",P("wrong",1)));File.WriteAllText(path,Json.Stringify(save));
        before=Json.Stringify(m.State);Check(!m.LoadGame(path)&&Json.Stringify(m.State)==before,"malformed saved choice effects rejected atomically");
        var clinical=Fresh();Npc(clinical,"nina")["status"]="resident";Npc(clinical,"vera")["health"]=5;clinical.State["minute"]=715;R(clinical)["food"]=0;R(clinical)["water"]=0;clinical.Perform("assign",P("npc","nina","task","treat","target","vera"));
        Check(S(Npc(clinical,"vera"),"status")=="dead"&&L(clinical.State["tasks"]).Count==0&&S(Npc(clinical,"nina"),"current_task")=="","treatment cancels if its patient dies before completion");
        string clinicalPath="tests/artifacts/core/clinical.json";Check(clinical.SaveGame(clinicalPath)&&Fresh().LoadGame(clinicalPath),"cancelled treatment leaves a loadable consistent save");
    }
    static void HostIntrusion()
    {
        var m=Fresh();foreach(string id in new[]{"lev","nina","stranger"})F(m)["event_"+id+"_arrival"]=true;
        Until(m,2819);Check(m.Perform("wait",P("minutes",1)).Ok&&S(m.State,"visitor")=="host","Host arrives on day two at 23:00 after original visitor slots");
        int at=Now(m);string before=Json.Stringify(m.State);Check(!m.Perform("door_isolate").Ok&&Now(m)==at&&S(m.State,"visitor")=="host"&&Json.Stringify(m.State)==before,"Host refuses isolation without ending or leaving");
        foreach(string topic in new[]{"route","weather","companion"})Check(m.Perform("door_question",P("question",topic)).Ok,"Host answers distinct door question: "+topic);
        Check(S(Npc(m,"host"),"location")=="outside","Host remains at door while questioned");
        Check(m.Perform("door_admit").Ok&&S(m.State,"ending")=="host_takeover"&&S(m.State,"ending_reason")=="intrusion"&&S(m.State,"ending_title")=="Хозяин вернулся","Admitting host triggers his separate intrusion ending");
        Check(L(m.State["collection"]).Cast<object>().Any(x=>S(M(x),"id")=="host_takeover"),"Host takeover unlocks its own ending card");
        string path="tests/artifacts/core/host-ending.save.json";var endedCopy=Fresh();Check(m.SaveGame(path)&&endedCopy.LoadGame(path)&&S(endedCopy.State,"ending")=="host_takeover","Host ending state survives save/load");

        var refused=Fresh();foreach(string id in new[]{"lev","nina","stranger"})F(refused)["event_"+id+"_arrival"]=true;Until(refused,2819);refused.Perform("wait",P("minutes",1));
        Check(refused.Perform("door_refuse").Ok&&S(refused.State,"ending")==""&&S(refused.State,"visitor")=="","Ordinary refusal sends host away without a game over");

        var old=Fresh();Npc(old,"vera")["trust"]=39d;string oldPath="tests/artifacts/core/pre-host-roster.save.json";old.SaveGame(oldPath);
        var envelope=M(Json.Parse(File.ReadAllText(oldPath)));var oldState=M(envelope["state"]);M(oldState["npcs"]).Remove("host");M(oldState["visitor_questions"]).Remove("host");File.WriteAllText(oldPath,Json.Stringify(envelope));
        var restored=Fresh();Check(restored.LoadGame(oldPath)&&S(Npc(restored,"host"),"status")=="outside"&&N(Npc(restored,"vera"),"trust")==39,"Pre-host save migrates with host outside and old progress intact");
    }
    static void JournalMetadata()
    {
        var m=Fresh();m.State["visitor"]="lev";m.Perform("door_question");m.Perform("window");m.Perform("mirror");
        var entries=L(m.State["journal"]).Select(M).ToList();
        Check(entries.All(e=>e.ContainsKey("content")&&e.ContainsKey("confidence")&&e.ContainsKey("related_entities")&&e.ContainsKey("contradictions")&&e.ContainsKey("discovered_at")),"all runtime knowledge carries full information schema");
        var observation=entries.First(e=>S(e,"id")=="observation_window");var template=L(content["journal"]).Select(M).First(e=>S(e,"id")=="observation_window");
        Check(D.S(observation,"confidence")==S(template,"confidence")&&Json.Stringify(D.Get(observation,"related_entities"))==Json.Stringify(template["related_entities"]),"template confidence and related entities survive discovery");
        Check(D.S(observation,"content")==S(observation,"text")&&D.I(D.Map(D.Get(observation,"discovered_at")),"day")==1&&D.I(D.Map(D.Get(observation,"discovered_at")),"minute")==500,"knowledge aliases text and records actual discovery moment");
        var contradiction=entries.First(e=>S(e,"kind")=="contradiction");var linked=D.List(D.Get(contradiction,"contradictions"));
        Check(linked.Count==2&&linked.Contains("lev_claim")&&linked.Contains("observation_window"),"generated contradiction links both real source entries");
        Check(D.List(D.Get(observation,"contradictions")).Contains("lev_claim")&&D.List(D.Get(entries.First(e=>S(e,"id")=="lev_claim"),"contradictions")).Contains("observation_window"),"conflicting sources cross-reference each other");
    }
    static void PresentationMigration()
    {
        var legacyContent=D.Clone(content);foreach(var e in L(legacyContent["events"]))if(S(M(e),"id")=="lev_arrival")M(e)["minute"]=1200;var source=Fresh(legacyContent);Until(source,1195);source.Perform("wait",P("minutes",5));if(M(source.State["pending_event"]).Count>0)source.Perform("choice",P("index",0));Check(source.Perform("door_question",P("question","route")).Ok&&source.Perform("assign",P("npc","vera","task","watch")).Ok,"migration fixture has live visitor ledger and active task");
        var vera=Npc(source,"vera");vera["health"]=57d;vera["fatigue"]=63d;vera["trust"]=41d;vera["hunger"]=29d;M(vera["skills"])["observation"]=3d;
        var stranger=Npc(source,"stranger");stranger["status"]="isolated";stranger["location"]="storage";stranger["health"]=78d;stranger["fatigue"]=26d;M(stranger["flags"])["visited"]=true;
        string expected=Json.Stringify(source.State);string path="tests/artifacts/core/old-presentation.save.json";Check(source.SaveGame(path),"save runtime state before presentation migration");
        var envelope=M(Json.Parse(File.ReadAllText(path)));var saved=M(envelope["state"]);var oldStranger=M(M(saved["npcs"])["stranger"]);
        oldStranger["name"]="Человек в светлом пальто";oldStranger["role"]="Незнакомец";oldStranger["description"]="Его светлое пальто сухое.";oldStranger["door_text"]="Незнакомец улыбается.";oldStranger["question_text"]="Он уже отвечал.";oldStranger["portrait"]=P("clothes","pale_coat","hair","smooth");oldStranger["reactions"]=P("admitted","Теперь я сам закрою.");oldStranger["dialogue"]=new List<object>{P("text","Я пришёл к вам.","topic","route","claim","boardwalk_safe")};
        M(M(saved["npcs"])["vera"])["description"]="Молодая женщина с короткими волосами.";File.WriteAllText(path,Json.Stringify(envelope));
        var restored=Fresh();Check(restored.LoadGame(path),"old appearance save remains valid");
        var template=L(content["npcs"]).Select(M).First(x=>S(x,"id")=="stranger");var current=Npc(restored,"stranger");
        Check(new[]{"name","role","description","door_text","question_text","portrait","reactions","dialogue"}.All(k=>Json.Stringify(current[k])==Json.Stringify(template[k])),"old stranger appearance and gendered dialogue refresh from current content");
        Check(S(Npc(restored,"vera"),"description")==S(L(content["npcs"]).Select(M).First(x=>S(x,"id")=="vera"),"description"),"appearance migration applies to all stable NPC IDs");
        Check(Json.Stringify(restored.State)==expected,"appearance migration preserves full runtime state including stats status skills tasks resources ledger and journals");
        Check(N(Npc(restored,"vera"),"health")==57&&N(Npc(restored,"vera"),"fatigue")==63&&S(Npc(restored,"vera"),"current_task")=="watch"&&S(current,"status")=="isolated"&&S(current,"location")=="storage","migration preserves changed NPC condition and live assignments");
        M(current["portrait"])["clothes"]="caller edit";Check(Json.Stringify(template["portrait"])==Json.Stringify(L(restored.Content["npcs"]).Select(M).First(x=>S(x,"id")=="stranger")["portrait"]),"refreshed presentation metadata does not alias content templates");
    }
}
