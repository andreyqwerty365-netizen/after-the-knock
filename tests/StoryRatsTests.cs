using System;
using System.Collections.Generic;
using System.IO;
using AfterTheKnock;
public static class StoryRatsTests
{
    static int checks,failures;static readonly List<string> dirs=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snap(GameModel m){var method=m.GetType().GetMethod("RatsSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(string purpose="route",bool enabled=true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-rats-"+Guid.NewGuid().ToString("N"));dirs.Add(dir);var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);m.Perform("opening_start",C.Obj("manual_cycle",true,"rats_episodes",enabled));m.Perform("mainline_start");
        foreach(string key in new[]{"opening_complete","opening_prologue_finished","opening_vera","mainline_upper_route_available","mainline_pharmacy_verified","generator_started","window_closed","neighbor_closed"})F(m)[key]=true;
        F(m)["cycle_phase"]=purpose=="weather"?"evening":"night";m.State["day"]=purpose=="weather"?1:purpose=="stocks"?5:3;m.State["minute"]=purpose=="weather"?1000:1200;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();m.State["generator"]=100d;
        foreach(string id in new[]{"vera","lev","nina","pavel","mark"}){C.Npc(m.State,id)["status"]="resident";F(m)["visitor_identified_"+id]=true;}
        C.M(m.State,"mainline_state")["stage"]=purpose=="stocks"?"pavel_useful":purpose=="route"?"delayed_departure":"viktor_visit";EventSystem.Weather(m.State,m.Content);RoomPlacementSystem.Normalize(m.State,m.Content);return m;
    }
    static ActionResult Area(GameModel m,string area)=>m.Perform("story_rats_check",C.Obj("source","rats","area",area));
    static void Prepare(GameModel m){Area(m,"lower");Area(m,"upper");}
    static ActionResult Compare(GameModel m)=>m.Perform("story_rats_compare",C.Obj("source","rats"));
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("day",m.State["day"],"minute",m.State["minute"],"resources",m.State["resources"],"player",m.State["player"],"npcs",m.State["npcs"],"energy",m.Energy,"generator",m.State["generator"],"sanity",m.State["sanity"]));
    static ActionResult Commit(GameModel m,string choice)=>m.Perform("mainline_action",C.Obj("stage",D.S(C.M(m.State,"mainline_state"),"stage"),"action",choice,"room",choice=="put_pavel_on_accounts"?"storage":"map"));
    static void Inventory(GameModel m){m.Perform("mainline_work_begin",C.Obj("stage","pavel_useful","action","put_pavel_on_accounts","room","storage"));foreach(string piece in new[]{"food","water","medicine"})m.Perform("mainline_work_input",C.Obj("stage","pavel_useful","action","put_pavel_on_accounts","input",piece,"value",1));}
    static void Rejected(GameModel m,string action,Dictionary<string,object> p,string name){string before=Json.Stringify(m.State);Check(!m.Perform(action,p).Ok&&before==Json.Stringify(m.State),name);}
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(F(m),"story_rats_flow")&&!D.B(Snap(m),"has_observation")&&D.S(Snap(m),"text")=="","opt-in starts without revealing unread animal behavior");
            foreach(string choice in new[]{"delay_for_house","delay_without_confession"})Rejected(m,"mainline_action",C.Obj("stage","delayed_departure","action",choice,"room","map"),"both original route choices need current observation: "+choice);
            Rejected(m,"rats",C.Obj(),"observation needs both viewing positions first");Rejected(m,"story_rats_check",C.Obj("source","radio","area","lower"),"wrong prop cannot prepare rats observation");Rejected(m,"story_rats_check",C.Obj("source","rats","area","sky"),"unknown viewing position rejected");
            string economy=Economy(m);Area(m,"lower");Check(D.B(Snap(m),"lower")&&!D.B(Snap(m),"prepared")&&Economy(m)==economy,"first free check does not complete preparation or consume time");
            string path=Path.Combine(dirs[0],"partial.json");m.SaveGame(path);var loaded=Fresh();Check(loaded.LoadGame(path)&&D.B(Snap(loaded),"lower")&&!D.B(Snap(loaded),"upper"),"partial preparation survives real save/load");m=loaded;Area(m,"upper");Check(D.B(Snap(m),"prepared")&&!D.B(Snap(m),"has_observation")&&Economy(m)==economy,"preparation does not silently observe or charge");
            path=Path.Combine(dirs[dirs.Count-1],"prepared.json");m.SaveGame(path);var legacy=Fresh("route",false);legacy.LoadGame(path);F(legacy)["story_rats_flow"]=false;int now=C.Now(m.State);
            Check(m.ActionDuration("rats")==45&&m.Perform("rats").Ok&&legacy.Perform("rats").Ok&&C.Now(m.State)==now+45&&Economy(m)==Economy(legacy),"explicit observation retains original forty-five minutes and all ordinary economy");
            Check(D.B(Snap(m),"fresh")&&D.S(Snap(m),"text")==D.S(C.M(m.State,"weather"),"rats"),"result records actual current animal behavior, not packaged journal template");
            Check(!D.B(Snap(m),"ready"),"rats alone do not decide route safety");Rejected(m,"story_rats_compare",C.Obj("source","rats"),"route comparison requires actual fresh window observation");m.Perform("window");economy=Economy(m);Check(Compare(m).Ok&&D.B(Snap(m),"ready")&&Economy(m)==economy,"explicit window comparison is free and unlocks decision without radio");
            path=Path.Combine(dirs[dirs.Count-1],"route-ready.json");m.SaveGame(path);loaded=Fresh();Check(loaded.LoadGame(path)&&D.B(Snap(loaded),"ready"),"confirmed comparison survives save/load");
            foreach(string choice in new[]{"delay_for_house","delay_without_confession"})
            {m.LoadGame(path);legacy=Fresh("route",false);legacy.LoadGame(path);F(legacy)["story_rats_flow"]=false;now=C.Now(m.State);Check(Commit(m,choice).Ok&&Commit(legacy,choice).Ok&&Economy(m)==Economy(legacy)&&C.Now(m.State)==now+(choice=="delay_for_house"?30:70),"original branch cost and consequences preserved: "+choice);Check(D.B(F(m),"mainline_departure_delayed")==D.B(F(legacy),"mainline_departure_delayed")&&D.B(F(m),"mainline_route_rehearsed")==D.B(F(legacy),"mainline_route_rehearsed"),"original branch flags preserved: "+choice);}
            m=Fresh("stocks");Rejected(m,"mainline_action",C.Obj("stage","pavel_useful","action","put_pavel_on_accounts","room","storage"),"Pavel needs observed facts before accounting");Prepare(m);m.Perform("rats");Check(D.B(Snap(m),"ready"),"stock accounting uses fresh rats facts without an unrelated mandatory window trip");Inventory(m);path=Path.Combine(dirs[dirs.Count-1],"stocks.json");m.SaveGame(path);legacy=Fresh("stocks",false);legacy.LoadGame(path);F(legacy)["story_rats_flow"]=false;now=C.Now(m.State);Check(Commit(m,"put_pavel_on_accounts").Ok&&Commit(legacy,"put_pavel_on_accounts").Ok&&Economy(m)==Economy(legacy)&&C.Now(m.State)==now+15,"Pavel inventory retains original fifteen minutes and food/water reward exactly");
            m=Fresh("weather");Prepare(m);m.Perform("rats");Check(D.S(Snap(m),"text")==D.S(C.M(m.State,"weather"),"rats")&&D.S(Snap(m),"text").Contains("Миска"),"clear weather does not reuse the template claiming all rats already left the floor");string old=D.S(Snap(m),"text");m.State["minute"]=1080;EventSystem.Weather(m.State,m.Content);Check(!D.B(Snap(m),"fresh")&&D.S(Snap(m),"text")==old,"weather change marks history stale without silently replacing animal behavior");
            Prepare(m);m.Perform("rats");Check(D.S(Snap(m),"text")==D.S(C.M(m.State,"weather"),"rats")&&D.S(Snap(m),"text")!=old,"fresh storm observation records new actual behavior");m.State["day"]=2;Check(!D.B(Snap(m),"fresh"),"yesterday observation cannot certify a new day");
            m=Fresh();m.State["weather"]=C.Obj("id","warm_danger","day",3,"minute",1200,"rats","Крысы остаются у крошек.","danger",true,"window","Красный край облаков.");m.Content["weather"]=new List<object>{D.Clone(C.M(m.State,"weather"))};Prepare(m);m.Perform("rats");m.Perform("window");Compare(m);Check(D.B(Snap(m),"ready")&&D.B(C.M(m.State,"weather"),"danger")&&Commit(m,"delay_without_confession").Ok,"animal behavior neither proves safety nor removes original risky choice");
            m=Fresh("weather");F(m)["opening_complete"]=false;string goal=OpeningSystem.NextStep(m.State);var plan=m.Perform("conversation_question",C.Obj("npc","vera","topic","plan"));Check(plan.Ok&&!plan.Message.Contains("плинтус")&&StoryRatsSystem.Guide(m.State).Contains("плинтус"),"opening plan defers optional rat instructions to the local observation");Check(OpeningSystem.NextStep(m.State)==goal&&!D.B(Snap(m),"has_observation"),"optional introduction does not add a first-night duty or invent an observation");
            m=Fresh("route",false);Check(m.Perform("rats").Ok&&Commit(m,"delay_for_house").Ok,"legacy observation and route still work without new preparation");
            foreach(string phase in new[]{"morning","evening","night"}){m=Fresh("weather");F(m)["cycle_phase"]=phase;m.State["minute"]=phase=="morning"?979:phase=="evening"?1199:419;Prepare(m);Rejected(m,"rats",C.Obj(),"phase boundary cannot create a completed forty-five-minute observation for free: "+phase);Check(!D.B(Snap(m),"has_observation"),"phase boundary does not invent fresh animal behavior: "+phase);}
            m=Fresh("weather");m.State["minute"]=1155;Prepare(m);Rejected(m,"rats",C.Obj(),"forty-four remaining minutes cannot pay the full observation interval");
            m=Fresh("weather");m.State["minute"]=1154;Prepare(m);now=C.Now(m.State);Check(m.Perform("rats").Ok&&D.B(Snap(m),"fresh")&&C.Now(m.State)==now+45,"exactly forty-five remaining minutes permit the full observation");
            m=Fresh();F(m)["story_temperature_flow"]=true;Check(StoryRatsSystem.CanBegin(m.State,m.Content),"rats guidance remains reachable while separate temperature preparation is missing");Prepare(m);m.Perform("rats");m.Perform("window");Compare(m);Rejected(m,"mainline_action",C.Obj("stage","delayed_departure","action","delay_for_house","room","map"),"rats comparison does not bypass existing temperature requirement");m.Perform("story_temperature_read",C.Obj("source","thermometer"));m.Perform("story_temperature_compare",C.Obj("source","thermometer"));Check(Commit(m,"delay_for_house").Ok,"both preparations together permit the original route decision");
            m=Fresh("weather");C.M(m.State,"weather")["rats"]="";Prepare(m);Rejected(m,"rats",C.Obj(),"unreadable animal behavior is not invented or charged");
            foreach(string guard in new[]{"pending","ending","operation"}){m=Fresh();if(guard=="pending")m.State["pending_event"]=C.Obj("id","blocked");else if(guard=="ending")m.State["ending"]="house_lost";else F(m)["mainline_operation_active"]=true;Rejected(m,"story_rats_check",C.Obj("source","rats","area","lower"),guard+" still prevents observation preparation");}
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{foreach(string dir in dirs)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryRats: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
