using System;
using System.Collections.Generic;
using System.IO;
using AfterTheKnock;
public static class StoryRecordPlayerTests
{
    static int checks,failures;static readonly List<string> folders=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(bool enabled=true,bool host=true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-record-"+Guid.NewGuid().ToString("N"));folders.Add(dir);var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);
        m.Perform("opening_start",C.Obj("manual_cycle",true,"record_episodes",enabled));m.Perform("mainline_start");F(m)["opening_complete"]=true;F(m)["opening_prologue_finished"]=true;F(m)["mainline_mark_dead"]=true;F(m)["generator_started"]=true;F(m)["cycle_phase"]="evening";F(m)["main_breaker_lever"]=1d;F(m)["main_breaker_first_on"]=true;
        m.State["day"]=9;m.State["minute"]=1000;m.State["generator"]=100d;m.State["visitor"]="";m.State["tasks"]=new List<object>();m.State["pending_event"]=C.Obj();m.State["sanity"]=60d;C.Npc(m.State,"vera")["status"]="resident";C.Npc(m.State,"nina")["status"]="resident";C.M(m.State,"mainline_state")["stage"]=host?"denis_recording":"viktor_visit";RoomPlacementSystem.Normalize(m.State,m.Content);return m;
    }
    static ActionResult Begin(GameModel m,string purpose,string source="record_player")=>m.Perform("story_record_begin",C.Obj("source",source,"purpose",purpose));
    static ActionResult Move(GameModel m,string part,double value)=>m.Perform("record_player_move",C.Obj("source","record_player","part",part,"value",value));
    static ActionResult Tick(GameModel m,object dt)=>m.Perform("story_record_tick",C.Obj("source","record_player","dt",dt));
    static ActionResult Commit(GameModel m)=>m.Perform("mainline_action",C.Obj("stage","denis_recording","action","hear_denis_recording","room","radio"));
    static void Prepare(GameModel m,string purpose){Begin(m,purpose);m.Perform("record_player_enable");foreach(string part in new[]{"disc","power","arm","needle"})Move(m,part,1);}
    static void Listen(GameModel m,int steps=21){for(int i=0;i<steps;i++)Tick(m,.1d);}
    static void Remove(GameModel m){Move(m,"needle",0);Move(m,"arm",0);Move(m,"power",0);Move(m,"disc",0);}
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("day",m.State["day"],"minute",m.State["minute"],"resources",m.State["resources"],"player",m.State["player"],"npcs",m.State["npcs"],"energy",m.Energy,"sanity",m.State["sanity"],"generator",m.State["generator"]));
    static void Rejected(GameModel m,string action,Dictionary<string,object> p,string name){string before=Json.Stringify(m.State);Check(!m.Perform(action,p).Ok&&before==Json.Stringify(m.State),name);}
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(F(m),"story_record_flow"),"new story explicitly enables record episodes");
            var unopened=new GameModel(m.Content,"unused-record-snapshot");unopened.RecordPlayerSnapshot();Check(unopened.State.Count==0,"record snapshot remains read-only before new game");
            Rejected(m,"mainline_action",C.Obj("stage","denis_recording","action","hear_denis_recording","room","radio"),"raw authored action cannot bypass player");
            Rejected(m,"music",C.Obj(),"raw rest requires actual music record even before physical enable");
            C.M(m.State,"mainline_work_state")["stage"]="denis_recording";C.M(m.State,"mainline_work_state")["action"]="hear_denis_recording";C.M(m.State,"mainline_work_state")["kind"]="radio";C.M(m.State,"mainline_work_state")["progress"]=1d;
            Rejected(m,"mainline_action",C.Obj("stage","denis_recording","action","hear_denis_recording","room","radio"),"old tuned channel cannot bypass required physical playback");
            Rejected(m,"story_record_begin",C.Obj("purpose","host","source","radio"),"wrong source rejected atomically");
            Rejected(m,"story_record_begin",C.Obj("purpose","other","source","record_player"),"unknown record source rejected atomically");
            string economy=Economy(m);Check(Begin(m,"host").Ok,"host record briefing is available in actual episode");Prepare(m,"host");
            Check(D.S(m.RecordPlayerSnapshot(),"story_source")=="host"&&Economy(m)==economy&&!D.B(F(m),"mainline_recording_heard"),"physical host setup is free and gives no premature facts or music bonus");
            Check(Tick(m,.1d).Ok&&D.F(m.RecordPlayerSnapshot(),"story_progress")>0&&!D.B(m.RecordPlayerSnapshot(),"story_ready"),"physical playback needs actual elapsed listening");
            double partial=D.F(m.RecordPlayerSnapshot(),"story_progress");Move(m,"volume",0);Listen(m);Check(D.F(m.RecordPlayerSnapshot(),"story_progress")==partial&&!Commit(m).Ok,"muted record cannot supply missing words");Move(m,"volume",.5d);
            m.State["generator"]=0d;Listen(m);Check(D.F(m.RecordPlayerSnapshot(),"story_progress")==partial&&!Commit(m).Ok,"loss of actual house power pauses required recording");m.State["generator"]=100d;
            Move(m,"needle",0);Listen(m);Check(D.F(m.RecordPlayerSnapshot(),"story_progress")==partial,"raised needle pauses actual listening");Move(m,"needle",1);
            string path=Path.Combine(folders[0],"partial.json");Check(m.SaveGame(path),"partial host listening saves");var loaded=Fresh();Check(loaded.LoadGame(path)&&D.S(loaded.RecordPlayerSnapshot(),"story_source")=="host"&&D.F(loaded.RecordPlayerSnapshot(),"story_progress")==partial,"fresh load restores correct disc and partial words");m=loaded;
            int notes=C.L(m.State,"journal").Count;Check(Begin(m,"host").Ok&&C.L(m.State,"journal").Count==notes&&D.F(m.RecordPlayerSnapshot(),"story_progress")==partial,"return preserves listening without duplicated briefing");
            Listen(m);Check(D.B(m.RecordPlayerSnapshot(),"story_ready")&&!D.B(F(m),"mainline_recording_heard")&&Economy(m)==economy,"full playback still awaits separate authored confirmation and grants no rest effect");
            Rejected(m,"music",C.Obj(),"host disc cannot invoke musical rest");
            Rejected(m,"story_record_begin",C.Obj("purpose","music","source","record_player"),"installed host disc cannot magically become music");
            path=Path.Combine(folders[folders.Count-1],"ready.json");m.SaveGame(path);var legacy=Fresh(false);legacy.LoadGame(path);F(legacy)["story_record_flow"]=false;C.M(legacy.State,"mainline_work_state").Clear();legacy.Perform("mainline_work_begin",C.Obj("stage","denis_recording","action","hear_denis_recording","room","radio"));legacy.Perform("mainline_work_input",C.Obj("stage","denis_recording","action","hear_denis_recording","input","tune","value",.68d));
            int before=C.Now(m.State);Check(Commit(m).Ok&&Commit(legacy).Ok&&C.Now(m.State)==before+10&&Economy(m)==Economy(legacy),"host authored completion keeps original ten minutes and all economic and NPC effects");
            Check(D.B(F(m),"mainline_recording_heard")&&D.I(F(m),"mainline_recording_claimed_day")==9&&D.S(C.M(m.State,"mainline_state"),"stage")=="recording_dispute","record source and unverified day-nine claim retain original stage flags");
            string savedRecord=D.S(D.Map(C.L(m.State,"journal").Find(x=>D.S(D.Map(x),"id")=="mainline_denis_recording:hear_denis_recording")),"text");Check(savedRecord.Contains("пластинку")&&!savedRecord.Contains("обычное устройство"),"persistent authored journal agrees with actual player medium");
            economy=Economy(m);Commit(m);Check(Economy(m)==economy,"repeat story completion cannot charge again");
            foreach(string choice in new[]{"cling_to_recording","agree_to_check_source"})
            {m.LoadGame(path);legacy.LoadGame(path);F(legacy)["story_record_flow"]=false;C.M(legacy.State,"mainline_work_state")["stage"]="denis_recording";C.M(legacy.State,"mainline_work_state")["action"]="hear_denis_recording";C.M(legacy.State,"mainline_work_state")["kind"]="radio";C.M(legacy.State,"mainline_work_state")["progress"]=1d;Commit(m);Commit(legacy);var p=C.Obj("stage","recording_dispute","action",choice,"room","kitchen");Check(m.Perform("mainline_action",p).Ok&&legacy.Perform("mainline_action",p).Ok&&Economy(m)==Economy(legacy)&&D.S(C.M(m.State,"mainline_state"),"stage")=="viktor_visit","original reply remains unchanged: "+choice);}
            m.LoadGame(path);Remove(m);Check(Begin(m,"music").Ok&&D.S(m.RecordPlayerSnapshot(),"story_source")=="music","physical removal permits switching to actual music disc");Prepare(m,"music");double sanity=D.F(m.State,"sanity");before=C.Now(m.State);Check(m.Perform("music").Ok&&C.Now(m.State)==before+20&&D.F(m.State,"sanity")==sanity+6,"separate explicit musical rest has original twenty minutes and six sanity");
            Rejected(m,"music",C.Obj(),"same music record cannot duplicate rest reward");Move(m,"volume",.3d);Move(m,"needle",0);Move(m,"needle",1);Rejected(m,"music",C.Obj(),"volume and needle toggles cannot farm reward");
            foreach(object dt in new object[]{-.1d,.11d,double.NaN,double.PositiveInfinity,".1",true,null})Rejected(m,"story_record_tick",C.Obj("source","record_player","dt",dt),"invalid elapsed listening rejected: "+(dt??"null"));
            m=Fresh(true,false);Rejected(m,"story_record_begin",C.Obj("purpose","host","source","record_player"),"recording cannot be invented outside its actual episode");
            Prepare(m,"music");m.State["minute"]=1190;Rejected(m,"music",C.Obj(),"explicit rest preserves insufficient phase-time restriction without charging disc");Check(!D.B(m.RecordPlayerSnapshot(),"charged"),"failed late rest leaves musical disc uncharged");
            foreach(string gate in new[]{"pending","ending","operation"}){m=Fresh();Prepare(m,"host");if(gate=="pending")m.State["pending_event"]=C.Obj("id","blocked");else if(gate=="ending")m.State["ending"]="death";else F(m)["mainline_operation_active"]=true;Rejected(m,"story_record_tick",C.Obj("source","record_player","dt",.1d),gate+" still blocks physical listening");Rejected(m,"story_record_begin",C.Obj("source","record_player","purpose","host"),gate+" still blocks source selection");}
            m=Fresh();m.State["day"]=2;m.State["minute"]=480;C.M(C.M(m.State,"campaign_state"),"outcomes")["lev"]="admit";F(m).Remove("first_morning_observed");MorningAftermathSystem.Tick(m.State);Check(D.S(F(m),"first_morning_vera_line").Contains("проигрывателя"),"Vera actually directs to musical rest in first-morning dialogue");
            m=Fresh(false,false);Check(m.Perform("music").Ok&&!D.B(F(m),"record_player_flow"),"legacy direct rest remains available without enabling new story");
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{foreach(string folder in folders)if(Directory.Exists(folder))Directory.Delete(folder,true);}
        Console.WriteLine("StoryRecordPlayer: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
