using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class StoryRadioEpisodeTests
{
    static int checks,failures;
    static readonly List<string> folders=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(bool second=false,bool enabled=true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-radio-"+Guid.NewGuid().ToString("N"));folders.Add(dir);
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();m.Perform("opening_start",C.Obj("manual_cycle",true,"radio_episodes",enabled));
        foreach(string flag in new[]{"opening_prologue_finished","opening_vera","opening_water_checked","opening_fuel_checked","generator_started"})F(m)[flag]=true;
        m.State["generator"]=100d;m.State["minute"]=1230;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();F(m)["cycle_phase"]=second?"night":"evening";F(m)["energy"]=10d;F(m)["main_breaker_lever"]=1d;F(m)["main_breaker_first_on"]=true;
        if(second){m.Perform("mainline_start");F(m)["opening_complete"]=true;F(m)["opening_arrival_reported"]=true;F(m)["opening_bunker_contact_day"]=1;F(m)["opening_bunker_contact_count"]=1;m.State["day"]=2;C.M(m.State,"mainline_state")["stage"]="bunker_windows";}
        return m;
    }
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("day",m.State["day"],"minute",m.State["minute"],"resources",C.M(m.State,"resources"),"energy",m.Energy));
    static string People(GameModel m)=>Json.Stringify(D.Get(m.State,"npcs"));
    static ActionResult Begin(GameModel m,string episode)=>m.Perform("story_radio_begin",C.Obj("episode",episode,"source","radio"));
    static void Listen(GameModel m,int steps=400)
    {for(int i=0;i<steps&&D.S(m.InteractionSnapshot(),"status")!="ready";i++){m.Perform("interaction_input",C.Obj("operation","tune","value",D.F(m.InteractionSnapshot(),"frequency")));m.Perform("interaction_tick",C.Obj("seconds",.1d));}}
    static ActionResult Commit(GameModel m,string action)=>m.Perform("mainline_action",C.Obj("stage","bunker_windows","action",action,"room","radio"));
    public static int Main()
    {
        try
        {
            var first=Fresh();Check(D.B(F(first),"story_radio_flow"),"new story explicitly opts into radio episodes");
            string unchanged=Json.Stringify(first.State);Check(!first.Perform("opening_bunker_contact").Ok&&Json.Stringify(first.State)==unchanged,"first report cannot bypass tuning and reception");
            string economy=Economy(first);Check(Begin(first,"opening_contact").Ok,"Vera starts first actual receiver session");
            var op=first.InteractionSnapshot();string firstId=D.S(op,"id");Check(D.S(op,"kind")=="radio"&&D.S(op,"story_episode")=="opening_contact","story uses a distinct ordinary radio mechanism session");
            Check(Economy(first)==economy&&!D.B(F(first),"opening_arrival_reported"),"starting receiver spends nothing and grants no report");
            first.Perform("interaction_input",C.Obj("operation","tune","value",D.F(op,"frequency")));first.Perform("interaction_tick",C.Obj("seconds",.1d));
            Check(D.F(first.InteractionSnapshot(),"stability")>0&&D.S(first.InteractionSnapshot(),"status")!="ready","a correct frequency alone is insufficient; reception accumulates");
            double partial=D.F(first.InteractionSnapshot(),"stability");first.Perform("interaction_input",C.Obj("operation","tune","value",0d));first.Perform("interaction_tick",C.Obj("seconds",1d));
            Check(D.F(first.InteractionSnapshot(),"stability")==partial,"weak signal pauses without erasing received words");
            string save=Path.Combine(folders[0],"partial.json");Check(first.SaveGame(save),"partial first reception saves");var reloaded=Fresh();Check(reloaded.LoadGame(save)&&D.S(reloaded.InteractionSnapshot(),"id")==firstId&&D.F(reloaded.InteractionSnapshot(),"stability")==partial,"fresh model restores correct scope, tuning and partial reception");first=reloaded;
            int notes=C.L(first.State,"journal").Count;Check(Begin(first,"opening_contact").Ok&&D.S(first.InteractionSnapshot(),"id")==firstId&&C.L(first.State,"journal").Count==notes,"returning preserves session and does not duplicate guidance");
            unchanged=Json.Stringify(first.State);Check(!Begin(first,"bunker_windows").Ok&&Json.Stringify(first.State)==unchanged,"wrong episode is rejected without mutation");
            Listen(first);Check(D.S(first.InteractionSnapshot(),"status")=="ready"&&Economy(first)==economy&&!D.B(F(first),"opening_arrival_reported"),"complete reception remains free and needs explicit authored confirmation");
            unchanged=Json.Stringify(first.State);Check(!first.Perform("interaction_finish",C.Obj("session",firstId)).Ok&&Json.Stringify(first.State)==unchanged,"generic weather finish cannot commit story session");
            string ready=Path.Combine(folders[0],"ready.json");first.SaveGame(ready);var original=Fresh(false,false);original.LoadGame(ready);F(original)["story_radio_flow"]=false;
            Check(first.Perform("opening_bunker_contact").Ok&&original.Perform("opening_bunker_contact").Ok&&Economy(first)==Economy(original)&&People(first)==People(original)&&D.I(F(first),"opening_bunker_contact_count")==1,"first authored report preserves original cost and people");
            Check(D.B(F(first),"story_radio_committed_opening_contact")&&Json.Stringify(C.L(first.State,"journal")).Contains("story_radio_result_opening_contact"),"first reception and its consequence are recorded");
            economy=Economy(first);first.Perform("opening_bunker_contact");Check(Economy(first)==economy&&D.I(F(first),"opening_bunker_contact_count")==1,"repeated first report cannot charge or count again");
            first.Perform("mainline_start");F(first)["opening_complete"]=true;first.State["day"]=2;F(first)["cycle_phase"]="night";first.State["visitor"]="";first.State["pending_event"]=C.Obj();
            Check(Begin(first,"bunker_windows").Ok&&D.S(first.InteractionSnapshot(),"id")!=firstId&&D.F(first.InteractionSnapshot(),"stability")==0,"actual second episode uses a fresh scope after the completed first report");
            Check(!Commit(first,"bunker_truth").Ok,"first episode reception cannot satisfy the second exchange");
            string both=Path.Combine(folders[0],"both-scopes.json");Check(first.SaveGame(both),"both receiver scopes serialize together");var bothRestored=Fresh(true);Check(bothRestored.LoadGame(both)&&D.S(bothRestored.InteractionSnapshot(),"story_episode")=="bunker_windows"&&D.B(F(bothRestored),"story_radio_committed_opening_contact"),"fresh load preserves two separate scoped receiver operations");
            var migrated=Fresh(true,false);F(migrated).Remove("story_radio_flow");F(migrated)["story_item_flow"]=true;string migration=Path.Combine(folders[0],"migration.json");migrated.SaveGame(migration);Check(migrated.LoadGame(migration)&&D.B(F(migrated),"story_radio_flow"),"existing new-story item saves migrate to radio episodes");
            var optedOut=Fresh(true,false);Check(F(optedOut).ContainsKey("story_radio_flow")&&!D.B(F(optedOut),"story_radio_flow"),"explicit legacy startup persists disabled radio mode");F(optedOut)["story_item_flow"]=true;F(optedOut)["story_radio_flow"]=false;string optout=Path.Combine(folders[0],"optout.json");optedOut.SaveGame(optout);Check(optedOut.LoadGame(optout)&&!D.B(F(optedOut),"story_radio_flow")&&Commit(optedOut,"bunker_truth").Ok,"loading respects explicit legacy radio mode rather than migrating it");
            foreach(string action in new[]{"bunker_truth","bunker_admit_fear"})
            {
                var m=Fresh(true);unchanged=Json.Stringify(m.State);Check(!Commit(m,action).Ok&&Json.Stringify(m.State)==unchanged,"second story choice cannot bypass reception: "+action);
                Check(Begin(m,"bunker_windows").Ok,"second receiver opens before choosing answer: "+action);economy=Economy(m);Listen(m);
                Check(D.S(m.InteractionSnapshot(),"status")=="ready"&&!D.B(F(m),"mainline_bunker_windows")&&Economy(m)==economy,"second reception does not choose answer or spend time");
                string prepared=Path.Combine(folders[0],action+".json");m.SaveGame(prepared);var control=Fresh(true,false);control.LoadGame(prepared);F(control)["story_radio_flow"]=false;
                int minute=D.I(m.State,"minute");Check(Commit(m,action).Ok&&Commit(control,action).Ok&&Economy(m)==Economy(control)&&People(m)==People(control)&&D.I(m.State,"minute")==minute+20&&D.S(C.M(m.State,"mainline_state"),"stage")=="early_facts","original second choice retains time, stock, trust and fatigue: "+action);
                Check(D.B(F(m),"story_radio_committed_bunker_windows")&&Json.Stringify(C.L(m.State,"journal")).Contains("story_radio_result_bunker_windows"),"second consequence recorded: "+action);
                Check(!Begin(m,"bunker_windows").Ok,"stale second receiver cannot reopen after stage advancement");
            }
            var second=Fresh(true);second.Perform("interaction_begin",C.Obj("kind","radio"));Check(D.S(second.InteractionSnapshot(),"story_episode")=="bunker_windows","ordinary radio entry chooses the current story scope");
            var directFirst=Fresh();Check(directFirst.Perform("interaction_begin",C.Obj("kind","radio")).Ok&&D.S(directFirst.InteractionSnapshot(),"story_episode")=="opening_contact","ordinary radio entry is permitted for the first current story scope");
            var oldEntry=Fresh(true);unchanged=Json.Stringify(oldEntry.State);Check(!oldEntry.Perform("opening_bunker_contact").Ok&&Json.Stringify(oldEntry.State)==unchanged,"old second-report command cannot reveal reply before reception or bypass its two authored choices");
            Begin(oldEntry,"bunker_windows");Listen(oldEntry);unchanged=Json.Stringify(oldEntry.State);Check(!oldEntry.Perform("opening_bunker_contact").Ok&&Json.Stringify(oldEntry.State)==unchanged,"full second reception still requires an authored answer rather than old automatic report");
            // A fully received weather report is deliberately not proof of the separate bunker exchange.
            var weather=Fresh(true,false);weather.Perform("interaction_begin",C.Obj("kind","radio"));Listen(weather);F(weather)["story_radio_flow"]=true;
            Check(!Commit(weather,"bunker_truth").Ok&&Begin(weather,"bunker_windows").Ok&&D.F(weather.InteractionSnapshot(),"stability")==0,"ready ordinary weather reception cannot satisfy story contact");
            F(weather)["story_radio_flow"]=false;weather.Perform("interaction_begin",C.Obj("kind","radio"));Check(D.S(weather.InteractionSnapshot(),"story_episode")==""&&D.S(weather.InteractionSnapshot(),"status")=="ready","ordinary weather reception is preserved separately");
            var legacy=Fresh(false,false);Check(legacy.Perform("opening_bunker_contact").Ok,"legacy first report retains original behavior");var legacySecond=Fresh(true,false);Check(Commit(legacySecond,"bunker_truth").Ok,"legacy second report retains original behavior");
            var early=Fresh(true);early.State["day"]=1;Check(!Begin(early,"bunker_windows").Ok,"second session retains day-two gate");early.State["day"]=2;early.State["visitor"]="mark";Check(!Begin(early,"bunker_windows").Ok,"visitor decision is not bypassed by receiver");
            var recording=Fresh(true);recording.State["day"]=9;C.M(recording.State,"mainline_state")["stage"]="denis_recording";Check(!Begin(recording,"bunker_windows").Ok&&!D.B(F(recording),"mainline_recording_heard"),"Host playback is not silently turned into live radio evidence");
        }
        finally{foreach(var dir in folders)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryRadioEpisodeTests: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
