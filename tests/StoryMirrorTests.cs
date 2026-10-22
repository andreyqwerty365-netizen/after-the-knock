using System;
using System.Collections.Generic;
using System.IO;
using AfterTheKnock;
public static class StoryMirrorTests
{
    static int checks,failures;static readonly List<string> dirs=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snap(GameModel m){var method=m.GetType().GetMethod("MirrorSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(bool enabled=true,bool lead=true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-mirror-"+Guid.NewGuid().ToString("N"));dirs.Add(dir);var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);m.Perform("opening_start",C.Obj("manual_cycle",true,"mirror_episodes",enabled));m.Perform("mainline_start");
        F(m)["opening_complete"]=false;F(m)["opening_vera"]=true;F(m)["opening_prologue_finished"]=true;F(m)["opening_visitor_resolved"]=true;F(m)["opening_prepared"]=true;F(m)["radio_checked"]=true;F(m)["generator_started"]=true;F(m)["cycle_phase"]="morning";F(m)["reflection_narrative_lead"]=lead;
        m.State["day"]=2;m.State["minute"]=480;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();m.State["generator"]=100d;C.Npc(m.State,"vera")["status"]="resident";C.Npc(m.State,"lev")["status"]="resident";C.M(m.State,"mainline_state")["stage"]="viktor_visit";EventSystem.Weather(m.State,m.Content);RoomPlacementSystem.Normalize(m.State,m.Content);return m;
    }
    static ActionResult Begin(GameModel m)=>m.Perform("story_mirror_begin",C.Obj("source","mirror_probe"));
    static ActionResult Tick(GameModel m,double seconds)=>m.Perform("story_mirror_tick",C.Obj("source","mirror_probe","seconds",seconds));
    static void Finish(GameModel m){Begin(m);for(int i=0;i<14;i++)Tick(m,.1);}
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("day",m.State["day"],"minute",m.State["minute"],"resources",m.State["resources"],"player",m.State["player"],"npcs",m.State["npcs"],"energy",m.Energy,"generator",m.State["generator"],"sanity",m.State["sanity"]));
    static void Rejected(GameModel m,string action,Dictionary<string,object> p,string name){string before=Json.Stringify(m.State);Check(!m.Perform(action,p).Ok&&before==Json.Stringify(m.State),name);}
    public static int Main()
    {
        try
        {
            var m=Fresh(true,false);Check(D.B(F(m),"story_mirror_flow")&&!D.B(Snap(m),"ready")&&!D.B(Snap(m),"recorded"),"new episode opts in without inventing an observation");
            Rejected(m,"story_mirror_begin",C.Obj("source","mirror_probe"),"before Vera's lead the night does not gain an unexplained mirror duty");
            var leadResult=m.Perform("conversation_question",C.Obj("npc","vera","topic","reflection_lead"));Check(leadResult.Ok&&OpeningSystem.ReflectionReady(m.State),"actual Vera conversation introduces mirror inspection: "+leadResult.Message);
            Rejected(m,"mirror",C.Obj(),"recording conclusion needs a completed physical comparison");Check(D.F(Snap(m),"record_sanity_cost")==2,"anticipated original sanity consequence is visible before confirmation");
            Rejected(m,"conversation_question",C.Obj("npc","vera","topic","reflection"),"discussion cannot assert player saw a delay before recording it");
            Rejected(m,"story_mirror_begin",C.Obj("source","radio"),"wrong prop cannot forge mirror evidence");
            Rejected(m,"story_mirror_tick",C.Obj("source","mirror_probe","seconds",.2),"elapsed time cannot precede actual lamp test");
            string economy=Economy(m);Check(Begin(m).Ok&&Tick(m,.2).Ok&&D.F(Snap(m),"progress")>0&&!D.B(Snap(m),"ready")&&Economy(m)==economy,"partial physical comparison is free and not a completed observation");
            double progress=D.F(Snap(m),"progress");Begin(m);Check(D.F(Snap(m),"progress")==progress,"repeated begin does not erase partial evidence");
            foreach(double bad in new[]{-1d,double.NaN,double.PositiveInfinity,2d})Rejected(m,"story_mirror_tick",C.Obj("source","mirror_probe","seconds",bad),"invalid elapsed input rejected atomically: "+bad);
            string path=Path.Combine(dirs[0],"partial.json");Check(m.SaveGame(path),"partial mirror experiment saves");var loaded=Fresh();Check(loaded.LoadGame(path)&&D.F(Snap(loaded),"progress")==progress&&!D.B(Snap(loaded),"ready"),"partial real save/load preserves uncertainty without automatic completion");
            m=loaded;economy=Economy(m);Finish(m);Check(D.B(Snap(m),"ready")&&!D.B(Snap(m),"recorded")&&Economy(m)==economy,"finished lamp comparison does not automatically record or charge");
            path=Path.Combine(dirs[dirs.Count-1],"ready.json");m.SaveGame(path);var legacy=Fresh(false);legacy.LoadGame(path);F(legacy)["story_mirror_flow"]=false;int now=C.Now(m.State);
            Check(m.Perform("mirror").Ok&&legacy.Perform("mirror").Ok&&Economy(m)==Economy(legacy)&&C.Now(m.State)==now+2&&D.B(Snap(m),"recorded"),"recording preserves original two minutes and sanity consequences");
            Check(m.Perform("conversation_question",C.Obj("npc","vera","topic","reflection")).Ok,"recorded first-hand evidence unlocks original Vera discussion");
            foreach(string choice in new[]{"opening_cover","opening_reflection_defer"})
            {
                m=Fresh();economy=Economy(m);var result=m.Perform(choice);Check(result.Ok&&Economy(m)==economy&&!D.B(Snap(m),"recorded")&&result.Message.Contains("не провер"),"original optional decision remains possible before proof with honest consequence: "+choice);
                Check(D.B(F(m),"opening_reflection_deferred")&&D.B(F(m),"opening_mirror_covered")== (choice=="opening_cover"),"original cloth/defer flags preserved: "+choice);
                if(choice=="opening_cover"){Rejected(m,"story_mirror_begin",C.Obj("source","mirror_probe"),"cloth prevents looking through covered glass");Check(m.Perform("opening_uncover").Ok&&!D.B(Snap(m),"covered")&&Begin(m).Ok,"uncover restores original ability to inspect");}
            }
            m=Fresh();Finish(m);m.Perform("mirror");m.Perform("opening_cover");path=Path.Combine(dirs[dirs.Count-1],"covered.json");m.SaveGame(path);loaded=Fresh();Check(loaded.LoadGame(path)&&D.B(Snap(loaded),"covered")&&D.B(Snap(loaded),"recorded"),"covered mirror and recorded evidence persist together");
            m=Fresh();Finish(m);var deferred=m.Perform("opening_reflection_defer");Check(deferred.Ok&&!D.B(Snap(m),"recorded")&&deferred.Message.Contains("не запис"),"deferring a completed but unrecorded experiment never claims a journal record exists");
            m=Fresh(false);Check(m.Perform("mirror").Ok&&m.Perform("opening_cover").Ok&&!D.B(F(m),"story_mirror_flow"),"legacy mirror and optional choice remain unchanged");
            foreach(string guard in new[]{"pending","ending","operation"}){m=Fresh();if(guard=="pending")m.State["pending_event"]=C.Obj("id","blocked");else if(guard=="ending")m.State["ending"]="house_lost";else F(m)["mainline_operation_active"]=true;Rejected(m,"story_mirror_begin",C.Obj("source","mirror_probe"),guard+" still blocks mirror input");}
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{foreach(string dir in dirs)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryMirror: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
