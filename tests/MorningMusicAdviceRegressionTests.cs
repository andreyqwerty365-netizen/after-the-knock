using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class MorningMusicAdviceRegressionTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(string dir,bool story=true)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);
        m.Perform("opening_start",C.Obj("manual_cycle",true,"story_progression",story,"record_episodes",true));m.Perform("mainline_start");
        var f=F(m);f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["cycle_phase"]="morning";f["generator_started"]=true;f["main_breaker_lever"]=1d;f["main_breaker_first_on"]=true;
        m.State["day"]=2;m.State["minute"]=480;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["generator"]=100d;m.State["sanity"]=60d;
        C.M(m.State,"mainline_state")["stage"]="early_facts";C.Npc(m.State,"vera")["status"]="resident";return m;
    }
    static Dictionary<string,object> Entry(GameModel m)=>C.L(m.State,"journal").Select(D.Map).First(e=>D.S(e,"id")=="first_morning_after_lev");
    public static int Main()
    {
        string dir=Path.Combine(Path.GetTempPath(),"morning-music-"+Guid.NewGuid().ToString("N"));
        try
        {
            foreach(string choice in new[]{"admit","refuse","help","isolate"})
            {
                var m=Fresh(Path.Combine(dir,choice));C.M(C.M(m.State,"campaign_state"),"outcomes")["lev"]=choice;
                string stock=Json.Stringify(C.M(m.State,"resources"));MorningAftermathSystem.Tick(m.State);
                string line=D.S(F(m),"first_morning_vera_line");
                Check(line.StartsWith(MorningAftermathSystem.Text(choice))&&!line.Contains("восстановить силы"),"original choice observation has truthful musical advice: "+choice);
                Check(line.Contains("успоко")&&line.Contains("1 энергии"),"advice describes calm and energy cost: "+choice);
                Check(D.S(Entry(m),"text")==line&&D.S(Entry(m),"content")==line&&D.S(C.M(C.M(m.State,"modernization"),"world_changes"),"first_visitor_decision")==choice&&stock==Json.Stringify(C.M(m.State,"resources")),"journal and scene preserve choice without charging effects: "+choice);
                F(m)["opening_complete"]=false;F(m)["opening_visitor_resolved"]=true;OpeningSystem.Tick(m.State,m.Content);
                Check(D.S(C.M(C.Npc(m.State,"vera"),"current_dialogue"),"text")==line,"actual morning greeting inherits corrected advice: "+choice);
                string path=Path.Combine(dir,choice+".json");m.SaveGame(path);var loaded=Fresh(Path.Combine(dir,choice+"-load"));
                Check(loaded.LoadGame(path)&&D.S(F(loaded),"first_morning_vera_line")==line&&D.S(Entry(loaded),"text")==line,"advice survives save/load: "+choice);
            }
            var music=Fresh(Path.Combine(dir,"music"));Check(music.Perform("story_record_begin",C.Obj("source","record_player","purpose","music")).Ok,"musical record can be selected");music.Perform("record_player_enable");
            foreach(string part in new[]{"disc","power","arm","needle"})Check(music.Perform("record_player_move",C.Obj("source","record_player","part",part,"value",1d)).Ok,"physical music setup: "+part);
            double energy=music.Energy,sanity=D.F(music.State,"sanity"),fatigue=D.F(C.M(music.State,"player"),"fatigue");int now=C.Now(music.State);
            Check(music.Perform("music").Ok&&music.Energy==energy-1&&D.F(music.State,"sanity")==sanity+6&&D.F(C.M(music.State,"player"),"fatigue")==fatigue&&C.Now(music.State)==now,"real music costs one energy and adds six sanity without recovering fatigue or advancing time");
            var old=Fresh(Path.Combine(dir,"old"));C.M(C.M(old.State,"campaign_state"),"outcomes")["lev"]="refuse";MorningAftermathSystem.Tick(old.State);
            string current=D.S(F(old),"first_morning_vera_line"),bad=current.Substring(0,current.IndexOf("Вера: «После такой ночи",StringComparison.Ordinal))+"Вера: «После такой ночи можно перевести дух у проигрывателя. Возьми музыкальную пластинку и проверь иглу. Музыка поможет восстановить силы; сон и дежурство решим отдельно».";
            F(old)["first_morning_vera_line"]=bad;Entry(old)["text"]=bad;Entry(old)["content"]=bad;C.Npc(old.State,"vera")["current_dialogue"]=C.Obj("topic","first_morning","text",bad);
            string history=Json.Stringify(C.Obj("resources",old.State["resources"],"campaign",old.State["campaign_state"],"changes",C.M(C.M(old.State,"modernization"),"world_changes"),"energy",old.Energy));int count=C.L(old.State,"journal").Count;
            string oldPath=Path.Combine(dir,"old-advice.json");Check(old.SaveGame(oldPath),"old incorrect advice remains a valid save");
            var migrated=Fresh(Path.Combine(dir,"old-migrated"));
            Check(migrated.LoadGame(oldPath)&&D.S(F(migrated),"first_morning_vera_line")==current&&D.S(Entry(migrated),"text")==current&&D.S(Entry(migrated),"content")==current&&D.S(C.M(C.Npc(migrated.State,"vera"),"current_dialogue"),"text")==current,"loading immediately repairs the old advice before the next tick or UI greeting");
            Check(C.L(migrated.State,"journal").Count==count&&history==Json.Stringify(C.Obj("resources",migrated.State["resources"],"campaign",migrated.State["campaign_state"],"changes",C.M(C.M(migrated.State,"modernization"),"world_changes"),"energy",migrated.Energy)),"load migration preserves choices and effects without duplicate records");
            MorningAftermathSystem.Tick(old.State);
            Check(!D.S(F(old),"first_morning_vera_line").Contains("восстановить силы")&&D.S(F(old),"first_morning_vera_line")==current&&D.S(Entry(old),"text")==current&&D.S(Entry(old),"content")==current&&D.S(C.M(C.Npc(old.State,"vera"),"current_dialogue"),"text")==current,"old saved original advice is repaired in all inherited surfaces");
            Check(C.L(old.State,"journal").Count==count&&history==Json.Stringify(C.Obj("resources",old.State["resources"],"campaign",old.State["campaign_state"],"changes",C.M(C.M(old.State,"modernization"),"world_changes"),"energy",old.Energy)),"repair adds no duplicate journal or consequence");
            string once=Json.Stringify(old.State);MorningAftermathSystem.Tick(old.State);Check(once==Json.Stringify(old.State),"advice repair is idempotent");
            F(old)["first_morning_vera_line"]="Авторская строка: музыка поможет восстановить силы.";string custom=Json.Stringify(old.State);MorningAftermathSystem.Tick(old.State);Check(custom==Json.Stringify(old.State),"custom authored greeting is not rewritten");
            var legacy=Fresh(Path.Combine(dir,"legacy"),false);C.M(C.M(legacy.State,"campaign_state"),"outcomes")["lev"]="help";MorningAftermathSystem.Tick(legacy.State);
            Check(D.S(F(legacy),"first_morning_vera_line").Contains("двадцать минут"),"legacy music advice retains real duration");
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("Morning music advice: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
