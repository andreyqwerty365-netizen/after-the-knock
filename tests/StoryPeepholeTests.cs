using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class StoryPeepholeTests
{
    static int checks,failures;static readonly List<string> dirs=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snap(GameModel m){var method=m.GetType().GetMethod("PeepholeObservationSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(bool enabled=true,string kind="visitor")
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-peephole-"+Guid.NewGuid().ToString("N"));dirs.Add(dir);var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);m.Perform("opening_start",C.Obj("manual_cycle",true,"peephole_episodes",enabled));if(kind=="host")m.Perform("mainline_start");
        F(m)["opening_complete"]=true;F(m)["opening_prologue_finished"]=true;F(m)["generator_started"]=true;F(m)["window_closed"]=true;F(m)["neighbor_closed"]=true;F(m)["cycle_rain_forecast"]=false;F(m)["cycle_phase"]="night";F(m)["visitor_until"]=100000;F(m)["door_questions"]=0;F(m)["campaign_encounter"]="arrival_mark_d2";F(m)["campaign_meeting"]=1;
        m.State["day"]=5;m.State["minute"]=1200;m.State["visitor"]=kind=="visitor"?"mark":"";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();m.State["generator"]=100d;foreach(string resource in C.M(m.State,"resources").Keys.ToArray())C.M(m.State,"resources")[resource]=100d;
        if(kind=="returning")
        {
            var prep=C.Obj("password","Синяя чашка","detail","cup","detail_answer","У ручки чашки трещина.","prepared_at",C.Now(m.State)-90,"used",true,"in_use",true);
            C.M(m.State,"modernization")["returning"]=C.Obj("id","return_mark_test","entity_id","mark","character_id","mark","at",C.Now(m.State),"preparation",prep,"asked",new List<object>(),"last_answer","","tutorial",false,"borrowed_password",false,"recalled",false,"report_paid",false,"reckless",false);
        }
        if(kind=="host")
        {
            F(m)["mainline_world_flow"]=true;F(m)["mainline_host_waiting"]=true;F(m)["mainline_host_deferred"]=false;m.State["day"]=3;C.M(m.State,"mainline_state")["stage"]="host_first";var stage=MainlineSystem.Stage(m.State,m.Content);
            foreach(var flag in C.L(stage,"requires").Concat(C.L(MainlineSystem.Options(m.State,stage).First(),"requires")))F(m)[Convert.ToString(flag)]=true;
            foreach(string id in new[]{"vera","lev"})C.Npc(m.State,id)["status"]="resident";
        }
        EventSystem.Weather(m.State,m.Content);RoomPlacementSystem.Normalize(m.State,m.Content);return m;
    }
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("day",m.State["day"],"minute",m.State["minute"],"resources",m.State["resources"],"player",m.State["player"],"npcs",m.State["npcs"],"entities",m.State["entities"],"energy",m.Energy,"generator",m.State["generator"],"sanity",m.State["sanity"],"ending",m.State["ending"]));
    static void Rejected(GameModel m,string action,Dictionary<string,object> p,string name){string before=Json.Stringify(m.State);Check(!m.Perform(action,p).Ok&&before==Json.Stringify(m.State),name);}
    static GameModel Control(GameModel m,string path){Check(m.SaveGame(path),"decision checkpoint is a valid real save");var control=Fresh(false,"empty");Check(control.LoadGame(path),"legacy control loads identical checkpoint");F(control)["story_peephole_flow"]=false;return control;}
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(Snap(m),"enabled")&&!D.B(Snap(m),"has_observation")&&D.S(Snap(m),"text")=="","new story has no unread porch knowledge");
            string before=Json.Stringify(m.State);m.ExteriorSnapshot("door");Snap(m);Check(before==Json.Stringify(m.State),"opening or refreshing doorway is not observation");
            foreach(string action in new[]{"door_admit","door_refuse","door_isolate","door_supply"})Rejected(m,action,C.Obj(),"visitor decision requires explicit porch observation: "+action);
            Check(m.Perform("door_question").Ok&&!D.B(Snap(m),"fresh"),"questions through a closed door remain possible without visual proof");
            string economy=Economy(m),visible=D.S(C.Npc(m.State,"mark"),"door_text");int now=C.Now(m.State);Check(m.ActionDuration("door_peek")==0&&m.Perform("door_peek").Ok&&Economy(m)==economy&&C.Now(m.State)==now,"explicit peephole observation preserves free manual-cycle economy");
            Check(D.B(Snap(m),"fresh")&&D.S(Snap(m),"kind")=="visitor"&&D.S(Snap(m),"text").Contains(visible),"observation records real visible porch material for this visitor");
            Check(!D.B(F(m),"visitor_identified_mark")&&!D.S(Snap(m),"text").Contains("origin"),"looking does not identify or expose a hidden origin");
            Check(m.Perform("door_question").Ok&&D.B(Snap(m),"fresh"),"asking another question does not invalidate the same observed visit");
            string path=Path.Combine(dirs[0],"observed.json");Check(m.SaveGame(path),"observed porch saves");var loaded=Fresh();Check(loaded.LoadGame(path)&&D.B(Snap(loaded),"fresh")&&D.S(Snap(loaded),"text")==D.S(Snap(m),"text"),"observed visit survives real save/load");
            foreach(string action in new[]{"door_admit","door_refuse","door_isolate","door_supply"})
            {
                m=Fresh();m.Perform("door_peek");path=Path.Combine(dirs[dirs.Count-1],action+".json");var control=Control(m,path);now=C.Now(m.State);var result=m.Perform(action);var old=control.Perform(action);
                Check(result.Ok&&old.Ok&&Economy(m)==Economy(control)&&C.Now(m.State)==C.Now(control.State),"original visitor choice and full economy retained: "+action);
                Check(result.Message.Contains(D.S(Snap(m),"text"))&&D.S(m.State,"visitor")=="","visitor consequence refers to the observed facts: "+action);
                m.State["visitor"]="mark";C.Npc(m.State,"mark")["status"]="outside";Check(!D.B(Snap(m),"fresh"),"resolved visit cannot authorize a repeated identical caller: "+action);
            }
            m=Fresh();m.Perform("door_peek");F(m)["campaign_meeting"]=2;Check(!D.B(Snap(m),"fresh"),"new meeting of the same character needs a new look");
            m=Fresh();m.Perform("door_peek");m.State["visitor"]="nina";Check(!D.B(Snap(m),"fresh"),"another caller cannot reuse porch knowledge");
            m=Fresh();m.State["minute"]=1438;m.Perform("door_peek");Check(m.Perform("door_question").Ok&&D.I(m.State,"day")==6&&D.B(Snap(m),"fresh"),"same visitor questioned across midnight keeps the same night observation");
            m=Fresh(true,"empty");Check(m.Perform("door_peek").Ok&&D.S(Snap(m),"kind")=="empty","empty porch can be observed honestly");m.State["visitor"]="mark";Check(!D.B(Snap(m),"fresh"),"an empty-porch observation cannot admit a later visitor");
            m=Fresh();C.Npc(m.State,"mark")["door_text"]="";m.Perform("door_peek");Check(D.B(Snap(m),"fresh")&&D.S(Snap(m),"text").Contains("крыльце"),"visitor with a missing authored description still has an honest observable figure");
            foreach(string action in new[]{"return_admit","return_refuse","return_isolate"})
            {
                m=Fresh(true,"returning");Rejected(m,action,C.Obj(),"returning decision needs the real porch: "+action);Check(m.Perform("return_question",C.Obj("question","password")).Ok,"return password can be asked before visual observation");
                m.Perform("door_peek");Check(D.B(Snap(m),"fresh")&&D.S(Snap(m),"kind")=="returning"&&!D.S(Snap(m),"text").Contains("origin"),"returning porch is not falsely empty or a hidden-origin verdict");
                path=Path.Combine(dirs[dirs.Count-1],action+".json");var control=Control(m,path);var result=m.Perform(action);Check(result.Ok&&control.Perform(action).Ok&&Economy(m)==Economy(control),"original returning choice preserves costs, entities and reward: "+action);
            }
            m=Fresh(true,"returning");Check(m.Perform("return_wait").Ok,"returning caller can be asked to wait without peeking");
            m=Fresh(true,"returning");m.Perform("door_peek");C.M(C.M(m.State,"modernization"),"returning")["at"]=C.Now(m.State)+30;Check(!D.B(Snap(m),"fresh"),"renewed returning encounter needs new observation");
            m=Fresh(true,"host");Check(D.B(m.MainlineSnapshot(),"world_host"),"authored host remains physically visible before observation");var stage=MainlineSystem.Stage(m.State,m.Content);string hostAction=D.S(MainlineSystem.Options(m.State,stage).First(),"id");
            Rejected(m,"mainline_action",C.Obj("stage","host_first","action",hostAction,"room","door"),"authored host cannot bypass porch observation");m.Perform("door_peek");Check(D.B(Snap(m),"fresh")&&D.S(Snap(m),"kind")=="host"&&!D.S(Snap(m),"text").Contains("пустое крыльцо"),"authored host has an honest occupied porch");
            path=Path.Combine(dirs[dirs.Count-1],"host.json");var hostControl=Control(m,path);var hostArgs=C.Obj("stage","host_first","action",hostAction,"room","door");Check(m.Perform("mainline_action",hostArgs).Ok&&hostControl.Perform("mainline_action",hostArgs).Ok&&Economy(m)==Economy(hostControl),"authored host meeting preserves original outcome and economy");
            m=Fresh(true,"host");Check(m.Perform("mainline_host_defer").Ok,"stepping away from authored host remains available without observation");
            m=Fresh(true,"host");C.Npc(m.State,"lev")["status"]="refused";F(m)["visitor_identified_lev"]=true;F(m)["mainline_contact_lev"]=false;var contact=m.Perform("mainline_action",C.Obj("stage","host_first","action","contact_lev","room","door"));Check(contact.Ok&&!contact.Message.Contains("Через глазок перед решением"),"service-path cooperation is not falsely reported as an unperformed peephole visit");
            m=Fresh();m.State["visitor"]="host";Rejected(m,"door_admit",C.Obj(),"host takeover cannot skip observation");m.Perform("door_peek");Check(m.Perform("door_admit").Ok&&D.S(m.State,"ending")=="host_takeover","original dangerous admission remains possible after observation");
            m=Fresh(false);Check(m.Perform("door_refuse").Ok&&!D.B(Snap(m),"enabled"),"legacy visitor choice remains playable without new gate");
            m=Fresh();m.State["ending"]="house_lost";Rejected(m,"door_peek",C.Obj(),"ending cannot acquire porch evidence");
            m=Fresh();m.State["pending_event"]=C.Obj("id","pending");Rejected(m,"door_peek",C.Obj(),"pending event cannot acquire porch evidence");
        }
        finally {foreach(string dir in dirs)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryPeephole: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
