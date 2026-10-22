using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class StoryWindowTests
{
    static int checks,failures;static readonly List<string> dirs=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snap(GameModel m){var method=m.GetType().GetMethod("WindowObservationSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(string stage="upper_route",bool enabled=true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-window-"+Guid.NewGuid().ToString("N"));dirs.Add(dir);var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);m.Perform("opening_start",C.Obj("manual_cycle",true,"window_episodes",enabled));m.Perform("mainline_start");
        foreach(string flag in new[]{"opening_complete","opening_prologue_finished","mainline_early_facts","mainline_upper_route_available","generator_started","window_closed","neighbor_closed"})F(m)[flag]=true;
        F(m)["cycle_phase"]="night";F(m)["cycle_rain_forecast"]=false;F(m)["electric_lights_on"]=false;m.State["day"]=stage=="upper_route"?2:3;m.State["minute"]=1200;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();m.State["generator"]=100d;
        foreach(string id in new[]{"vera","lev","nina","mark","pavel"})C.Npc(m.State,id)["status"]="resident";
        C.M(m.State,"mainline_state")["stage"]=stage;EventSystem.Weather(m.State,m.Content);RoomPlacementSystem.Normalize(m.State,m.Content);return m;
    }
    static ActionResult Commit(GameModel m,string choice)=>m.Perform("mainline_action",C.Obj("stage",D.S(C.M(m.State,"mainline_state"),"stage"),"action",choice,"room","map"));
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("day",m.State["day"],"minute",m.State["minute"],"resources",m.State["resources"],"player",m.State["player"],"npcs",m.State["npcs"],"energy",m.Energy,"generator",m.State["generator"],"sanity",m.State["sanity"]));
    static void Rejected(GameModel m,string action,Dictionary<string,object> p,string name){string before=Json.Stringify(m.State);Check(!m.Perform(action,p).Ok&&before==Json.Stringify(m.State),name);}
    static GameModel Control(GameModel m,string path){Check(m.SaveGame(path),"checkpoint is valid before legacy comparison");var control=Fresh();Check(control.LoadGame(path),"legacy comparison uses the same real checkpoint");F(control)["story_window_flow"]=false;return control;}
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(Snap(m),"enabled")&&!D.B(Snap(m),"has_observation")&&D.S(Snap(m),"text")=="","new story starts without recorded window knowledge");
            Check(D.S(Snap(m),"guide").Contains("Лев"),"Lev directs the map episode to the actual window");
            Rejected(m,"mainline_action",C.Obj("stage","upper_route","action","map_upper_route","room","map"),"map decision needs an explicit observation");
            string before=Json.Stringify(m.State);m.ExteriorSnapshot("window");Snap(m);Check(before==Json.Stringify(m.State),"opening window and report snapshots cannot manufacture observation");
            Check(m.Perform("window_open",C.Obj("view","window")).Ok&&!D.B(Snap(m),"has_observation"),"opening sash is not observation");m.Perform("window_close",C.Obj("view","window"));
            string expectedYard=D.S(m.ExteriorSnapshot("window"),"description"),expectedSky=D.S(C.M(m.State,"weather"),"window"),economy=Economy(m);int now=C.Now(m.State);
            Check(m.ActionDuration("window")==0&&m.Perform("window").Ok&&C.Now(m.State)==now&&Economy(m)==economy,"one explicit observation keeps original free manual-cycle economy");
            Check(D.B(Snap(m),"fresh")&&D.B(Snap(m),"ready")&&D.S(Snap(m),"yard")==expectedYard&&D.S(Snap(m),"sky")==expectedSky,"observed facts are actual garden and sky, not a packaged clear-weather template");
            Check(D.S(Snap(m),"text").Contains(expectedYard)&&D.S(Snap(m),"text").Contains(expectedSky),"report preserves both sources verbatim");
            Check(D.S(Snap(m),"consequence").Contains("опор"),"map advice keeps the unseen supports unverified");
            int records=C.L(m.State,"journal").Count;m.Perform("window");Check(C.L(m.State,"journal").Count==records,"same-moment repeated observation does not duplicate journal evidence");
            string path=Path.Combine(dirs[0],"window.json");var legacy=Control(m,path);var loaded=Fresh();Check(loaded.LoadGame(path)&&D.B(Snap(loaded),"fresh")&&D.S(Snap(loaded),"text")==D.S(Snap(m),"text"),"real save and load retain observed facts");
            now=C.Now(m.State);Check(Commit(m,"map_upper_route").Ok&&Commit(legacy,"map_upper_route").Ok&&Economy(m)==Economy(legacy)&&C.Now(m.State)==now+25,"map action retains original twenty-five minutes and all economy");
            Check(D.S(m.LastSceneResult,"text").Contains(expectedSky)&&D.S(m.LastSceneResult,"text").Contains("окн"),"map result explains which seen facts were used");
            foreach(string choice in new[]{"delay_for_house","delay_without_confession"})
            {
                m=Fresh("delayed_departure");Check(D.S(Snap(m),"guide").Contains("Вера"),"Vera directs both route alternatives to the window");Rejected(m,"mainline_action",C.Obj("stage","delayed_departure","action",choice,"room","map"),"route alternative waits for evidence: "+choice);
                m.Perform("window");path=Path.Combine(dirs[dirs.Count-1],choice+".json");legacy=Control(m,path);now=C.Now(m.State);
                Check(Commit(m,choice).Ok&&Commit(legacy,choice).Ok&&Economy(m)==Economy(legacy)&&C.Now(m.State)==now+(choice=="delay_for_house"?30:70),"original alternative cost and economy retained: "+choice);
                Check(D.B(F(m),"mainline_departure_delayed")==D.B(F(legacy),"mainline_departure_delayed")&&D.B(F(m),"mainline_route_rehearsed")==D.B(F(legacy),"mainline_route_rehearsed"),"original route outcome flags retained: "+choice);
                Check(D.S(m.LastSceneResult,"text").Contains(D.S(Snap(m),"sky"))&&D.S(m.LastSceneResult,"text").Contains(choice=="delay_for_house"?"резерв":"опор"),"outcome connects observation to chosen consequence: "+choice);
            }
            m=Fresh();m.Perform("window");string old=D.S(Snap(m),"text");m.State["day"]=3;Check(!D.B(Snap(m),"fresh")&&D.S(Snap(m),"text")==old,"next day retains labelled history without ready evidence");
            m=Fresh();m.Perform("window");F(m)["cycle_phase"]="morning";Check(!D.B(Snap(m),"fresh"),"phase change invalidates observation");
            m=Fresh();m.Perform("window");C.M(m.State,"weather")["window"]="Новые капли на стекле.";Check(!D.B(Snap(m),"fresh"),"changed sky invalidates even the same weather identifier");
            Rejected(m,"mainline_action",C.Obj("stage","upper_route","action","map_upper_route","room","map"),"changed sky cannot reuse an old observation for commitment");
            m=Fresh();m.Perform("window");var garden=C.L(C.M(m.Content,"exterior"),"garden").Select(D.Map).First(e=>D.S(e,"id")==D.S(m.ExteriorSnapshot("window"),"event_id"));garden["description"]="Новые следы у забора.";garden["night_description"]="Новые следы у забора.";Check(!D.B(Snap(m),"fresh"),"changed garden facts invalidate even the same weather");
            Rejected(m,"mainline_action",C.Obj("stage","upper_route","action","map_upper_route","room","map"),"changed garden cannot reuse an old observation for commitment");
            m=Fresh();m.Perform("window");F(m)["bandits_outside"]=true;Check(!D.B(Snap(m),"fresh"),"new visible threat requires a fresh look");
            m=Fresh();m.Perform("window");Check(m.Perform("window_open",C.Obj("view","window")).Ok&&D.B(Snap(m),"fresh")&&!D.B(Snap(m),"window_closed"),"moving the sash changes live status without erasing observed facts");
            m=Fresh("delayed_departure");m.State["weather"]=C.Obj("id","window_danger","day",3,"minute",1200,"window","У забора темнеет красная полоса осадков.","danger",true);m.Content["weather"]=new List<object>{D.Clone(C.M(m.State,"weather"))};m.Perform("window");Check(D.B(C.M(m.State,"weather"),"danger")&&Commit(m,"delay_without_confession").Ok&&D.B(C.M(m.State,"weather"),"danger"),"observation does not turn real sustained weather risk into a new prohibition");
            m=Fresh("upper_route",false);Check(Commit(m,"map_upper_route").Ok&&!D.B(Snap(m),"enabled"),"legacy story remains playable without the new flag");
            m=Fresh();F(m)["story_item_flow"]=true;Check(StoryWindowSystem.CanBegin(m.State,m.Content),"window guidance remains available before original map preparation");m.Perform("window");Rejected(m,"mainline_action",C.Obj("stage","upper_route","action","map_upper_route","room","map"),"fresh window does not bypass original physical map preparation");
            m=Fresh();m.State["day"]=1;Check(!StoryWindowSystem.CanBegin(m.State,m.Content),"guidance preserves original episode availability day");
            m=Fresh("delayed_departure");F(m)["story_temperature_flow"]=true;F(m)["story_rats_flow"]=true;m.Perform("story_temperature_read",C.Obj("source","thermometer"));m.Perform("story_rats_check",C.Obj("source","rats","area","lower"));m.Perform("story_rats_check",C.Obj("source","rats","area","upper"));m.Perform("rats");m.Perform("window");
            Check(D.B(Snap(m),"ready")&&D.B(m.TemperatureSnapshot(),"has_window")&&D.B(m.RatsSnapshot(),"has_window"),"single explicit window observation serves window, thermometer and rats");
            m.Perform("story_temperature_compare",C.Obj("source","thermometer"));m.Perform("story_rats_compare",C.Obj("source","rats"));Check(Commit(m,"delay_for_house").Ok,"original independent comparisons and decision still work together");
            m=Fresh();m.State["ending"]="house_lost";Rejected(m,"window",C.Obj(),"ending cannot acquire new evidence");
            m=Fresh();m.State["pending_event"]=C.Obj("id","pending");Rejected(m,"window",C.Obj(),"pending event cannot acquire new evidence");
            m=Fresh();F(m)["mainline_operation_active"]=true;Rejected(m,"window",C.Obj(),"operation cannot remotely acquire evidence at home");
        }
        finally {foreach(string dir in dirs)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryWindow: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
