using System;
using System.Collections.Generic;
using System.IO;
using AfterTheKnock;
public static class StoryTemperatureTests
{
    static int checks,failures;static readonly List<string> dirs=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snap(GameModel m){var method=m.GetType().GetMethod("TemperatureSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(bool route=false,bool enabled=true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-temperature-"+Guid.NewGuid().ToString("N"));dirs.Add(dir);var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);m.Perform("opening_start",C.Obj("manual_cycle",true,"temperature_episodes",enabled));m.Perform("mainline_start");
        F(m)["opening_complete"]=true;F(m)["opening_prologue_finished"]=true;F(m)["mainline_upper_route_available"]=true;F(m)["generator_started"]=true;F(m)["cycle_phase"]=route?"night":"evening";F(m)["window_closed"]=true;F(m)["neighbor_closed"]=true;F(m)["cycle_rain_forecast"]=false;
        m.State["day"]=route?3:1;m.State["minute"]=route?1200:1000;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();m.State["generator"]=100d;C.Npc(m.State,"vera")["status"]="resident";C.Npc(m.State,"lev")["status"]="resident";C.Npc(m.State,"nina")["status"]="resident";C.M(m.State,"mainline_state")["stage"]=route?"delayed_departure":"viktor_visit";EventSystem.Weather(m.State,m.Content);RoomPlacementSystem.Normalize(m.State,m.Content);return m;
    }
    static ActionResult Read(GameModel m)=>m.Perform("story_temperature_read",C.Obj("source","thermometer"));
    static ActionResult Compare(GameModel m)=>m.Perform("story_temperature_compare",C.Obj("source","thermometer"));
    static ActionResult Commit(GameModel m,string choice)=>m.Perform("mainline_action",C.Obj("stage","delayed_departure","action",choice,"room","map"));
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("day",m.State["day"],"minute",m.State["minute"],"resources",m.State["resources"],"player",m.State["player"],"npcs",m.State["npcs"],"energy",m.Energy,"generator",m.State["generator"],"sanity",m.State["sanity"]));
    static void Rejected(GameModel m,string action,Dictionary<string,object> p,string name){string before=Json.Stringify(m.State);Check(!m.Perform(action,p).Ok&&before==Json.Stringify(m.State),name);}
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(F(m),"story_temperature_flow")&&!D.B(Snap(m),"has_reading"),"new story opts in without revealing unread temperature");
            Rejected(m,"read_book",C.Obj(),"night preparation requires actual temperature comparison");Rejected(m,"story_temperature_compare",C.Obj("source","thermometer"),"cannot compare unmeasured thermometer");Rejected(m,"story_temperature_read",C.Obj("source","radio"),"wrong source cannot forge measurement");
            string economy=Economy(m);Check(Read(m).Ok&&D.F(Snap(m),"value")==12&&D.B(Snap(m),"fresh")&&Economy(m)==economy,"actual numeric clear-weather reading is twelve, not packaged seven-degree template, and costs nothing");
            Check(!D.B(Snap(m),"ready"),"temperature alone is insufficient for decision");Rejected(m,"story_temperature_compare",C.Obj("source","thermometer"),"need a real current view from window");
            m.Perform("window");economy=Economy(m);Check(Compare(m).Ok&&D.B(Snap(m),"ready")&&Economy(m)==economy,"real window plus reading gives free explicit comparison even without powered radio");
            Check(D.S(Snap(m),"advice").Contains("сводк")&&D.S(Snap(m),"advice").Contains("не"),"missing radio is disclosed; temperature is not certification of safety");
            int notes=C.L(m.State,"journal").Count;Read(m);Compare(m);Check(C.L(m.State,"journal").Count==notes&&Economy(m)==economy,"repeated reading and comparison do not grant rewards or duplicate same-time records");
            m.Perform("radio");Check(Compare(m).Ok&&D.B(F(m),"story_temperature_radio_used"),"explicit re-comparison incorporates a radio report received after first comparison");
            notes=C.L(m.State,"journal").Count;Compare(m);Check(C.L(m.State,"journal").Count==notes,"unchanged repeated comparison remains idempotent after adding radio");
            string path=Path.Combine(dirs[0],"ready.json");Check(m.SaveGame(path),"reading and comparison save");var loaded=Fresh();Check(loaded.LoadGame(path)&&D.F(Snap(loaded),"value")==12&&D.B(Snap(loaded),"ready"),"fresh load preserves numeric measurement and exact comparison context");
            Check(m.Perform("read_book").Ok,"comparison permits original prayer-book transition");
            foreach(bool playerWatch in new[]{false,true})
            {
                m=Fresh();F(m)["opening_player_watch"]=playerWatch;m.Perform("window");Read(m);Compare(m);m.Perform("radio");Compare(m);
                path=Path.Combine(dirs[dirs.Count-1],"night-watch.json");m.SaveGame(path);var legacy=Fresh(false,false);legacy.LoadGame(path);F(legacy)["story_temperature_flow"]=false;
                var transition=m.Perform("read_book");var original=legacy.Perform("read_book");
                Check(transition.Ok&&original.Ok&&Economy(m)==Economy(legacy)&&D.B(F(m),"opening_player_watch")==playerWatch&&transition.Message.Contains("и сводкой"),"both night-watch plans preserve original transition and report subsequently included radio: "+playerWatch);
            }
            m=Fresh();Read(m);m.State["minute"]=1080;EventSystem.Weather(m.State,m.Content);Check(!D.B(Snap(m),"fresh")&&D.F(Snap(m),"value")==12,"weather change marks history stale without silently changing twelve to seven");Read(m);Check(D.F(Snap(m),"value")==7&&D.F(Snap(m),"previous")==12&&D.F(Snap(m),"delta")==-5,"new observation records actual five-degree fall");
            m.Perform("window");m.Perform("radio");Check(Compare(m).Ok&&D.B(Snap(m),"has_radio")&&D.B(Snap(m),"ready"),"fresh actual radio joins window and cold reading");
            m.State["day"]=2;Check(!D.B(Snap(m),"fresh")&&!D.B(Snap(m),"ready"),"yesterday measurement cannot authorize new-day decision");
            m=Fresh(true);foreach(string choice in new[]{"delay_for_house","delay_without_confession"})Rejected(m,"mainline_action",C.Obj("stage","delayed_departure","action",choice,"room","map"),"both original departure options require same current reading: "+choice);
            m.Perform("window");m.Perform("radio");Read(m);Compare(m);path=Path.Combine(dirs[dirs.Count-1],"route.json");m.SaveGame(path);
            foreach(string choice in new[]{"delay_for_house","delay_without_confession"})
            {
                m.LoadGame(path);var legacy=Fresh(true,false);legacy.LoadGame(path);F(legacy)["story_temperature_flow"]=false;int before=C.Now(m.State);
                Check(Commit(m,choice).Ok&&Commit(legacy,choice).Ok&&Economy(m)==Economy(legacy)&&C.Now(m.State)==before+(choice=="delay_for_house"?30:70),"original time, stocks, fatigue and NPC consequences preserved: "+choice);
                Check(D.B(F(m),"mainline_departure_delayed")==D.B(F(legacy),"mainline_departure_delayed")&&D.B(F(m),"mainline_route_rehearsed")==D.B(F(legacy),"mainline_route_rehearsed"),"original branch flags unchanged: "+choice);
            }
            m=Fresh(true);m.Perform("window");Read(m);Compare(m);path=Path.Combine(dirs[dirs.Count-1],"phase.json");m.SaveGame(path);F(m)["cycle_phase"]="morning";Check(!D.B(Snap(m),"fresh"),"phase change invalidates old measurement and comparison");
            m=Fresh(true);m.State["weather"]=C.Obj("id","warm_danger","temperature",18d,"danger",true,"window","Низко идут тучи.");m.Perform("window");Read(m);Compare(m);Check(D.B(Snap(m),"ready")&&Commit(m,"delay_without_confession").Ok,"warmth neither certifies safety nor removes original risk-taking departure choice");
            m=Fresh(false,false);Check(m.Perform("thermometer").Ok&&m.Perform("read_book").Ok&&!D.B(F(m),"story_temperature_flow"),"legacy thermometer and night transition remain available");
            foreach(string guard in new[]{"pending","ending","operation"}){m=Fresh();if(guard=="pending")m.State["pending_event"]=C.Obj("id","blocked");else if(guard=="ending")m.State["ending"]="death";else F(m)["mainline_operation_active"]=true;Rejected(m,"story_temperature_read",C.Obj("source","thermometer"),guard+" still blocks measurement");}
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{foreach(string dir in dirs)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryTemperature: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
