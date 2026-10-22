using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class StoryNeighborTests
{
    static int checks,failures;static readonly List<string> dirs=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snap(GameModel m){var method=m.GetType().GetMethod("NeighborObservationSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(bool enabled=true,string stage="upper_route")
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-neighbor-"+Guid.NewGuid().ToString("N"));dirs.Add(dir);var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);m.Perform("opening_start",C.Obj("manual_cycle",true,"neighbor_episodes",enabled));m.Perform("mainline_start");
        foreach(string flag in new[]{"opening_complete","opening_prologue_finished","opening_neighbor_seen","mainline_early_facts","mainline_upper_route_available","generator_started","window_closed","neighbor_closed"})F(m)[flag]=true;
        F(m)["cycle_phase"]="night";F(m)["cycle_rain_forecast"]=false;F(m)["electric_lights_on"]=false;m.State["day"]=2;m.State["minute"]=1200;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();m.State["generator"]=100d;
        foreach(string id in new[]{"vera","lev","nina","mark","pavel"})C.Npc(m.State,id)["status"]="resident";
        C.M(m.State,"mainline_state")["stage"]=stage;EventSystem.Weather(m.State,m.Content);RoomPlacementSystem.Normalize(m.State,m.Content);return m;
    }
    static void At(GameModel m,int day,int minute){m.State["day"]=day;m.State["minute"]=minute;F(m)["cycle_phase"]=minute>=1200||minute<480?"night":"morning";EventSystem.Weather(m.State,m.Content);ExteriorSystem.Tick(m.State,m.Content);}
    static ActionResult Begin(GameModel m)=>m.Perform("interaction_begin",C.Obj("kind","neighbor_signal"));
    static ActionResult Pulse(GameModel m,double seconds)=>m.Perform("interaction_input",C.Obj("operation","pulse","seconds",seconds));
    static ActionResult Hold(GameModel m)=>m.Perform("story_neighbor_wait",C.Obj("source","neighbor"));
    static ActionResult Finish(GameModel m)=>m.Perform("interaction_finish",C.Obj("session",D.S(m.InteractionSnapshot(),"id")));
    static void Prepare(GameModel m){Begin(m);Pulse(m,.65);Pulse(m,.22);Pulse(m,.65);}
    static ActionResult Commit(GameModel m,string choice)=>m.Perform("mainline_action",C.Obj("stage",D.S(C.M(m.State,"mainline_state"),"stage"),"action",choice,"room","map"));
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("day",m.State["day"],"minute",m.State["minute"],"resources",m.State["resources"],"player",m.State["player"],"npcs",m.State["npcs"],"energy",m.Energy,"generator",m.State["generator"],"sanity",m.State["sanity"]));
    static void Rejected(GameModel m,string action,Dictionary<string,object> p,string name){string before=Json.Stringify(m.State);Check(!m.Perform(action,p).Ok&&before==Json.Stringify(m.State),name);}
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(Snap(m),"enabled")&&!D.B(Snap(m),"has_observation")&&D.S(Snap(m),"text")=="","new story starts without unread neighbor knowledge");
            string before=Json.Stringify(m.State);m.ExteriorSnapshot("neighbor");Snap(m);Check(before==Json.Stringify(m.State),"opening scene or snapshot cannot record the signal");
            Rejected(m,"interaction_begin",C.Obj("kind","neighbor_signal"),"physical answer needs an actual observation");Rejected(m,"story_neighbor_wait",C.Obj("source","neighbor"),"cannot decide to leave an unread request unanswered");
            Rejected(m,"mainline_action",C.Obj("stage","upper_route","action","map_upper_route","room","map"),"map episode first directs to neighbor window");
            string economy=Economy(m),actual=D.S(m.ExteriorSnapshot("neighbor"),"description");Check(m.Perform("neighbor").Ok&&m.ActionDuration("neighbor")==0&&Economy(m)==economy,"explicit neighbor observation keeps original free manual cycle");
            Check(D.B(Snap(m),"fresh")&&D.S(Snap(m),"text")==actual&&D.B(Snap(m),"needs_response")&&!D.B(Snap(m),"ready"),"actual request is read but response decision is still separate");
            Rejected(m,"neighbor_signal",C.Obj(),"direct action cannot bypass the physical light rhythm");Rejected(m,"opening_greet",C.Obj(),"old greeting cannot replace the real response");
            Rejected(m,"story_neighbor_wait",C.Obj("source","window"),"wrong source cannot decide the response");
            Check(Hold(m).Ok&&D.B(Snap(m),"ready")&&!D.B(C.M(m.State,"exterior"),"neighbor_signaled")&&Economy(m)==economy,"explicit choice to wait is free and does not pretend an answer");
            Check(Begin(m).Ok,"choosing to wait still allows a later timely answer");Check(!Pulse(m,.35).Ok&&D.I(m.InteractionSnapshot(),"pulse_index")==0&&Economy(m)==economy,"wrong rhythm resets handwork without charging");Check(Pulse(m,.65).Ok,"first real light pulse prepares a partial answer");
            int autoSlot=D.I(C.M(m.State,"modernization"),"next_auto_slot",1)-1;if(autoSlot==0)autoSlot=3;var autoCopy=Fresh();Check(autoCopy.LoadGame(Path.Combine(dirs[0],"auto-"+autoSlot+".save.json"))&&D.I(autoCopy.InteractionSnapshot(),"pulse_index")==1,"each accepted pulse durably autosaves handwork");
            string path=Path.Combine(dirs[0],"partial.json");Check(m.SaveGame(path),"partial light rhythm is a valid save");var loaded=Fresh();Check(loaded.LoadGame(path)&&D.I(loaded.InteractionSnapshot(),"pulse_index")==1&&D.B(Snap(loaded),"fresh"),"partial pulse and observation survive real save/load");m=loaded;
            Check(Pulse(m,.22).Ok&&Pulse(m,.65).Ok&&D.S(m.InteractionSnapshot(),"status")=="ready"&&Economy(m)==economy&&!D.B(C.M(m.State,"exterior"),"neighbor_signaled"),"correct rhythm is ready without auto committing time or fuel");
            path=Path.Combine(dirs[dirs.Count-1],"ready.json");Check(m.SaveGame(path),"ready signal saves at original cost boundary");var control=Fresh(false);Check(control.LoadGame(path),"legacy control loads same boundary");F(control)["story_neighbor_flow"]=false;int now=C.Now(m.State);double fuel=D.F(C.M(m.State,"resources"),"fuel");
            string session=D.S(m.InteractionSnapshot(),"id");var reply=Finish(m);var oldReply=Finish(control);Check(reply.Ok&&oldReply.Ok&&Economy(m)==Economy(control)&&C.Now(m.State)==now+20&&D.F(C.M(m.State,"resources"),"fuel")==fuel-1,"physical response preserves original twenty minutes and one fuel");
            Check(reply.Message.Contains("выключател")&&!reply.Message.Contains("переносной"),"new reply describes the actual wall switch instead of an absent portable lamp");
            Check(C.L(m.State,"journal").Select(D.Map).Where(j=>D.S(j,"id")=="neighbor_answered").All(j=>!D.S(j,"text").Contains("переносной")),"canonical response journal matches the actual mechanism");
            Check(D.B(C.M(m.State,"exterior"),"neighbor_signaled")&&D.B(Snap(m),"ready")&&D.S(Snap(m),"decision")=="answered"&&!D.B(C.M(m.State,"exterior"),"outcome_applied"),"response is recorded without awarding the later outcome early");
            economy=Economy(m);Check(m.Perform("interaction_finish",C.Obj("session",session)).Ok&&Economy(m)==economy,"replaying completed physical signal does not charge twice");
            Rejected(m,"interaction_begin",C.Obj("kind","neighbor_signal"),"answered request does not demand a new lamp pass");
            double water=D.F(C.M(m.State,"resources"),"water");At(m,3,970);Check(D.F(C.M(m.State,"resources"),"water")==water+2&&D.B(F(m),"neighbor_safe"),"original delayed answer outcome gives two water");
            water=D.F(C.M(m.State,"resources"),"water");ExteriorSystem.Tick(m.State,m.Content);Check(D.F(C.M(m.State,"resources"),"water")==water,"safe outcome reward is applied once");
            Check(!D.B(Snap(m),"fresh"),"old request is not a newly observed outcome");m.Perform("neighbor");Check(D.B(Snap(m),"ready")&&D.S(Snap(m),"stage")=="neighbor_safe"&&D.S(Snap(m),"text")==D.S(m.ExteriorSnapshot("neighbor"),"description"),"explicit followup records actual safe scene");
            m=Fresh();m.Perform("neighbor");Hold(m);double sanity=D.F(m.State,"sanity");At(m,3,970);Check(D.F(m.State,"sanity")==sanity-5&&D.B(F(m),"neighbor_burned"),"leaving the request unanswered keeps original minus-five sanity consequence");
            m.Perform("neighbor");Check(D.B(Snap(m),"ready")&&D.S(Snap(m),"stage")=="neighbor_burned"&&!D.B(Snap(m),"needs_response"),"late map episode accepts observed outcome without impossible mandatory answer");
            sanity=D.F(m.State,"sanity");ExteriorSystem.Tick(m.State,m.Content);Check(D.F(m.State,"sanity")==sanity,"unanswered outcome penalty is applied once");
            foreach(string choice in new[]{"delay_for_house","delay_without_confession"})
            {
                m=Fresh(true,"delayed_departure");At(m,3,1200);Rejected(m,"mainline_action",C.Obj("stage","delayed_departure","action",choice,"room","map"),"both alternatives wait for observed aftermath: "+choice);m.Perform("neighbor");
                path=Path.Combine(dirs[dirs.Count-1],choice+".json");m.SaveGame(path);control=Fresh(false);Check(control.LoadGame(path),"original route control loads");F(control)["story_neighbor_flow"]=false;now=C.Now(m.State);
                Check(Commit(m,choice).Ok&&Commit(control,choice).Ok&&Economy(m)==Economy(control)&&C.Now(m.State)==now+(choice=="delay_for_house"?30:70),"route alternative retains original outcome and economy: "+choice);
                Check(D.S(m.LastSceneResult,"text").Contains(D.S(Snap(m),"text")),"route result uses only the observed neighbor facts: "+choice);
            }
            m=Fresh();At(m,1,1200);m.Perform("neighbor");Check(D.B(Snap(m),"fresh")&&!D.B(Snap(m),"needs_response"),"quiet first-day house creates no response obligation");Rejected(m,"interaction_begin",C.Obj("kind","neighbor_signal"),"quiet house has no premature light response");
            m=Fresh();At(m,3,950);m.Perform("neighbor");Rejected(m,"interaction_begin",C.Obj("kind","neighbor_signal"),"incomplete twenty-minute interval before signal deadline cannot be charged");
            m=Fresh();At(m,2,978);m.Perform("neighbor");Rejected(m,"interaction_begin",C.Obj("kind","neighbor_signal"),"manual phase boundary cannot grant a partly free signal");
            m=Fresh();At(m,3,940);m.Perform("neighbor");Prepare(m);now=C.Now(m.State);Check(Finish(m).Ok&&C.Now(m.State)==now+20&&D.B(C.M(m.State,"exterior"),"neighbor_signaled"),"exactly twenty minutes before the original deadline accepts the complete answer");
            m=Fresh();m.Perform("neighbor");Prepare(m);At(m,3,950);m.Perform("neighbor");Rejected(m,"interaction_finish",C.Obj("session",D.S(m.InteractionSnapshot(),"id")),"finish rechecks deadline and rolls back commit marker atomically");
            m=Fresh();m.Perform("neighbor");Begin(m);m.State["pending_event"]=C.Obj("id","pending");Rejected(m,"interaction_input",C.Obj("operation","pulse","seconds",.65d),"pending event cannot mutate prepared signal handwork");
            m=Fresh();string resetDir=dirs[dirs.Count-1];m.Perform("neighbor");Begin(m);Pulse(m,.65);Check(!Pulse(m,.8).Ok&&D.I(m.InteractionSnapshot(),"pulse_index")==0,"wrong second pulse resets previously accepted rhythm");autoSlot=D.I(C.M(m.State,"modernization"),"next_auto_slot",1)-1;if(autoSlot==0)autoSlot=3;autoCopy=Fresh();Check(autoCopy.LoadGame(Path.Combine(resetDir,"auto-"+autoSlot+".save.json"))&&D.I(autoCopy.InteractionSnapshot(),"pulse_index")==0,"autosave retains rejected-rhythm reset instead of reviving cancelled progress");
            m=Fresh();m.Perform("neighbor");F(m)["neighbor_closed"]=false;Check(D.B(Snap(m),"fresh"),"sash movement does not erase observed request");At(m,3,650);Check(!D.B(Snap(m),"fresh"),"smoke and next day require a fresh observation");
            m=Fresh();m.Perform("neighbor");Check(!D.B(m.WindowObservationSnapshot(),"fresh")&&!D.B(m.TemperatureSnapshot(),"has_window")&&!D.B(m.RatsSnapshot(),"has_window"),"neighbor view cannot replace courtyard weather evidence");
            m=Fresh(false);Check(Begin(m).Ok,"legacy request retains original physical availability without a new observation gate");
            m=Fresh();m.State["ending"]="house_lost";Rejected(m,"neighbor",C.Obj(),"ending cannot acquire neighbor knowledge");
            m=Fresh();m.State["pending_event"]=C.Obj("id","pending");Rejected(m,"neighbor",C.Obj(),"pending event cannot acquire neighbor knowledge");Rejected(m,"interaction_begin",C.Obj("kind","neighbor_signal"),"pending event cannot prepare a light response");
        }
        finally {foreach(string dir in dirs)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryNeighbor: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
