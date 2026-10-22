using System;
using System.Collections.Generic;
using System.IO;
using AfterTheKnock;
public static class StoryPrayerTests
{
    static int checks,failures;static readonly List<string> dirs=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snap(GameModel m){var method=m.GetType().GetMethod("PrayerBookSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(bool route=false,bool enabled=true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-prayer-"+Guid.NewGuid().ToString("N"));dirs.Add(dir);var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);m.Perform("opening_start",C.Obj("manual_cycle",true,"prayer_episodes",enabled));m.Perform("mainline_start");
        F(m)["opening_complete"]=true;F(m)["opening_prologue_finished"]=true;F(m)["mainline_upper_route_available"]=true;F(m)["generator_started"]=true;F(m)["cycle_phase"]=route?"night":"evening";F(m)["window_closed"]=true;F(m)["neighbor_closed"]=true;F(m)["cycle_rain_forecast"]=false;
        m.State["day"]=3;m.State["minute"]=route?1200:1080;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();m.State["generator"]=100d;C.Npc(m.State,"vera")["status"]="resident";C.Npc(m.State,"lev")["status"]="resident";C.Npc(m.State,"nina")["status"]="resident";C.M(m.State,"mainline_state")["stage"]=route?"delayed_departure":"viktor_visit";
        foreach(string resource in new List<string>(C.M(m.State,"resources").Keys))C.M(m.State,"resources")[resource]=100d;
        EventSystem.Weather(m.State,m.Content);RoomPlacementSystem.Normalize(m.State,m.Content);return m;
    }
    static ActionResult Begin(GameModel m)=>m.Perform("story_prayer_begin",C.Obj("source","prayer_book"));
    static ActionResult Page(GameModel m,int page)=>m.Perform("story_prayer_page",C.Obj("page",page));
    static ActionResult Finish(GameModel m)=>m.Perform("story_prayer_finish");
    static void Read(GameModel m){Begin(m);for(int i=0;i<3;i++)Page(m,i);Finish(m);}
    static ActionResult Commit(GameModel m,string choice)=>m.Perform("mainline_action",C.Obj("stage","delayed_departure","action",choice,"room","map"));
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("day",m.State["day"],"minute",m.State["minute"],"resources",m.State["resources"],"player",m.State["player"],"npcs",m.State["npcs"],"energy",m.Energy,"generator",m.State["generator"],"sanity",m.State["sanity"]));
    static void Rejected(GameModel m,string action,Dictionary<string,object> p,string name){string before=Json.Stringify(m.State);Check(!m.Perform(action,p).Ok&&before==Json.Stringify(m.State),name);}
    static GameModel Control(GameModel m){string path=Path.Combine(dirs[dirs.Count-1],"control.json");Check(m.SaveGame(path),"valid decision save");var old=Fresh();Check(old.LoadGame(path),"identical legacy checkpoint loads");F(old)["story_prayer_flow"]=false;return old;}
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(F(m),"story_prayer_flow")&&!D.B(Snap(m),"ready")&&D.S(Snap(m),"text")=="","new story has no unread knowledge");
            string untouched=Json.Stringify(m.State);Snap(m);Check(untouched==Json.Stringify(m.State),"snapshot cannot read the book");
            Rejected(m,"read_book",C.Obj(),"night cannot start by bypassing physical reading");
            Rejected(m,"story_prayer_begin",C.Obj("source","radio"),"wrong object cannot begin prayer reading");
            Rejected(m,"story_prayer_finish",C.Obj(),"unopened book cannot complete");
            string economy=Economy(m);Check(Begin(m).Ok&&Economy(m)==economy&&!D.B(Snap(m),"ready"),"opening is free and reveals no completed reading");
            Rejected(m,"story_prayer_page",C.Obj("page",2),"cannot skip unread pages");
            Rejected(m,"story_prayer_page",C.Obj("page",.5),"fractional page is invalid");
            Check(Page(m,0).Ok&&D.I(Snap(m),"pages_read")==1,"settled first page records one page");
            Rejected(m,"story_prayer_finish",C.Obj(),"partial reading cannot unlock night");
            Check(Page(m,1).Ok&&D.I(Snap(m),"pages_read")==2&&!D.B(Snap(m),"ready"),"second page keeps decision locked");
            string path=Path.Combine(dirs[dirs.Count-1],"partial.json");Check(m.SaveGame(path),"partial reading saves");var loaded=Fresh();Check(loaded.LoadGame(path)&&D.I(Snap(loaded),"pages_read")==2,"partial reading survives load");m=loaded;
            Check(Begin(m).Ok&&Page(m,1).Ok&&D.I(Snap(m),"pages_read")==2,"reopening resumes and repeated visible page does not skip");
            Check(Page(m,2).Ok&&!D.B(Snap(m),"ready"),"all pages still require final completion callback");
            Check(Finish(m).Ok&&D.B(Snap(m),"ready")&&m.Phase()=="Вечер"&&Economy(m)==economy,"completed reading is free and never starts night automatically");
            Check(D.S(Snap(m),"text").Contains("страх")&&D.S(Snap(m),"consequence").Contains("дежур"),"record connects fear and people to separate practical preparation");
            int notes=C.L(m.State,"journal").Count;Read(m);Check(C.L(m.State,"journal").Count==notes&&Economy(m)==economy,"rereading gives no duplicate reward or journal");
            var control=Control(m);var result=m.Perform("read_book");var old=control.Perform("read_book");Check(result.Ok&&old.Ok&&Economy(m)==Economy(control)&&m.Phase()=="Ночь","explicit night choice preserves all legacy time and economy");
            Check(result.Message.Contains("молитв")&&D.B(Snap(m),"ready"),"night outcome acknowledges reading and keeps same shift preparation");
            m.State["day"]=4;m.State["minute"]=60;F(m)["cycle_phase"]="night";Check(D.B(Snap(m),"ready"),"same night through midnight keeps reading valid");
            m.State["minute"]=480;F(m)["cycle_phase"]="morning";Check(!D.B(Snap(m),"ready")&&D.S(Snap(m),"text")!="","morning leaves history without current night readiness");Rejected(m,"story_prayer_begin",C.Obj("source","prayer_book"),"morning does not create night preparation");
            m.State["minute"]=1080;F(m)["cycle_phase"]="evening";Check(!D.B(Snap(m),"ready"),"next evening needs new reading");m.State["visitor"]="";F(m)["mainline_host_waiting"]=false;var restart=Begin(m);Check(restart.Ok&&D.I(Snap(m),"pages_read")==0,"new shift starts new progress: "+restart.Message);
            foreach(string choice in new[]{"delay_for_house","delay_without_confession"})
            {
                m=Fresh(true);Rejected(m,"mainline_action",C.Obj("stage","delayed_departure","action",choice,"room","map"),"departure alternative needs real reading: "+choice);economy=Economy(m);Read(m);Check(D.B(Snap(m),"ready")&&Economy(m)==economy,"night reading prepares departure without advancing time");control=Control(m);result=Commit(m,choice);old=Commit(control,choice);Check(result.Ok&&old.Ok&&Economy(m)==Economy(control),"original alternative and economy preserved: "+choice);Check(result.Message.Contains("молитв")&&D.S(C.M(m.State,"mainline_state"),"stage")=="host_first","story outcome acknowledges separate choice and follows original stage");
            }
            m=Fresh(false,false);Check(!D.B(Snap(m),"enabled")&&m.Perform("read_book").Ok,"legacy evening transition is untouched");
            m=Fresh();m.State["ending"]="host_takeover";Rejected(m,"story_prayer_begin",C.Obj("source","prayer_book"),"no reading after ending");
            m=Fresh();m.State["pending_event"]=C.Obj("id","test");Rejected(m,"story_prayer_begin",C.Obj("source","prayer_book"),"pending event retains priority");
        }
        catch(Exception e){failures++;Console.WriteLine(e);}
        finally{foreach(string dir in dirs)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryPrayer: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
