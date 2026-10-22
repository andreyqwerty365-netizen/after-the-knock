using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class StoryPumpTests
{
    static int checks,failures;static readonly List<string> dirs=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snap(GameModel m){var method=m.GetType().GetMethod("StoryPumpSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(bool enabled=true,bool water=false)
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-pump-"+Guid.NewGuid().ToString("N"));dirs.Add(dir);var c=GameContent.Load("Assets/StreamingAssets");c["events"]=new List<object>();c["horror"]=C.Obj("enabled",false);
        var m=new GameModel(c,dir);m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true,"pump_episodes",enabled,"water_episodes",water));
        foreach(string flag in new[]{"opening_prologue_finished","opening_vera","opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported","opening_radio","opening_sky","window_closed","neighbor_closed"})F(m)[flag]=true;
        return m;
    }
    static bool Begin(GameModel m)=>m.Perform("story_pump_begin",C.Obj("source","pump")).Ok;
    static bool Move(GameModel m,string part,double delta)=>m.Perform("story_pump_move",C.Obj("source","pump","part",part,"delta",delta)).Ok;
    static void Travel(GameModel m,string part,bool up){for(int i=0;i<6;i++)Move(m,part,up?.2:-.2);}
    static void Strokes(GameModel m,int count){for(int i=0;i<count;i++){Travel(m,"lever",true);Travel(m,"lever",false);}}
    static void Ready(GameModel m){Begin(m);Travel(m,"valve",true);Strokes(m,4);Travel(m,"valve",false);}
    static bool Night(GameModel m,string watch="vera",string ration="economy")=>m.Perform("ration",C.Obj("mode",ration)).Ok&&m.Perform("opening_prepare",C.Obj("watch",watch)).Ok&&m.Perform("read_book").Ok;
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(F(m),"story_pump_flow"),"fresh prologue explicitly enables pump");
            Check(OpeningSystem.NextStep(m.State)=="night_pump"&&OpeningSystem.Goal(m.State).Contains("насос"),"current preparation goal points to pump");
            Check(OpeningSystem.Checklist(m.State).Any(x=>D.S(x,"id")=="story_pump"&&!D.B(x,"done")),"checklist records unresolved pump");
            string before=Json.Stringify(m.State);Check(!m.Perform("story_pump_finish").Ok&&!m.Perform("story_pump_move",C.Obj("source","pump","part","lever","delta",.2d)).Ok&&Json.Stringify(m.State)==before,"cannot finish or move before physical begin");
            Check(!m.Perform("read_book").Ok,"night waits for explicit pump decision");
            before=Json.Stringify(m.State);Check(!m.Perform("story_pump_begin",C.Obj("source","generator")).Ok&&Json.Stringify(m.State)==before,"wrong source rejected atomically");
            var stock=Json.Stringify(C.M(m.State,"resources"));int now=C.Now(m.State);double energy=m.Energy;
            Check(Begin(m),"external manual pump available before day four");Check(!D.B(F(m),"basement_unlocked"),"manual use does not unlock investigation under stairs");Check(!Move(m,"lever",.2),"closed valve blocks strokes");
            before=Json.Stringify(m.State);Check(!Move(m,"lever",1)&&!Move(m,"valve",double.NaN)&&!Move(m,"valve",double.PositiveInfinity)&&!Move(m,"valve",0)&&Json.Stringify(m.State)==before,"invalid and oversize movements rejected without mutation");
            Travel(m,"valve",true);for(int i=0;i<20;i++){Move(m,"lever",.2);Move(m,"lever",-.2);}Check(D.I(Snap(m),"strokes")==0,"small repeated movements cannot fake full strokes");
            Travel(m,"lever",true);Check(D.B(Snap(m),"primed")&&D.I(Snap(m),"strokes")==0,"downstroke must return before it counts");
            string primedFile=Path.Combine(dirs.Last(),"lower-stop.json");m.SaveGame(primedFile);var primedLoad=Fresh();Check(primedLoad.LoadGame(primedFile)&&D.B(Snap(primedLoad),"primed")&&D.I(Snap(primedLoad),"strokes")==0,"pending lower stop survives save load");m=primedLoad;
            Travel(m,"lever",false);Check(D.I(Snap(m),"strokes")==1,"full down and return counts once");
            Strokes(m,1);Move(m,"lever",.2);Move(m,"lever",.2);string file=Path.Combine(dirs.Last(),"partial.json");m.SaveGame(file);var loaded=Fresh();Check(loaded.LoadGame(file)&&D.I(Snap(loaded),"strokes")==2&&Math.Abs(D.F(Snap(loaded),"lever")-.4)<.00001,"partial stroke and completed strokes survive actual save load");m=loaded;
            Check(Begin(m)&&D.I(Snap(m),"strokes")==2,"reopening retains progress");Travel(m,"lever",true);Travel(m,"lever",false);Strokes(m,1);Check(D.I(Snap(m),"strokes")==4&&!D.B(Snap(m),"ready"),"four strokes still require valve closure");
            Travel(m,"valve",false);Check(D.B(Snap(m),"ready")&&!D.B(Snap(m),"done"),"ready does not auto collect or commit");
            Check(Json.Stringify(C.M(m.State,"resources"))==stock&&now==C.Now(m.State)&&energy==m.Energy,"physical preparation is free and produces no automatic reward");
            Check(m.Perform("story_pump_finish").Ok&&D.B(Snap(m),"done")&&D.F(Snap(m),"collected")==1,"explicit completion adds one measured accessible water");
            Check(D.F(C.M(m.State,"resources"),"water")==D.F(D.Map(Json.Parse(stock)),"water")+1&&now==C.Now(m.State)&&energy==m.Energy,"only declared water changes at finish");
            Check(!D.B(F(m),"pump_bonus_1")&&!D.B(F(m),"basement_unlocked")&&!C.L(m.State,"journal").Select(D.Map).Any(e=>D.S(e,"id")=="evidence_pump_1"),"new manual episode never consumes daily electric bonus or evidence");
            before=Json.Stringify(m.State);Check(!m.Perform("story_pump_finish").Ok&&!m.Perform("story_pump_skip").Ok&&!Begin(m)&&Json.Stringify(m.State)==before,"one explicit decision and one reward only");
            file=Path.Combine(dirs.Last(),"done.json");m.SaveGame(file);loaded=Fresh();Check(loaded.LoadGame(file)&&D.B(Snap(loaded),"done")&&!loaded.Perform("story_pump_finish").Ok,"reward cannot be farmed by reload");
            foreach(bool skip in new[]{false,true})foreach(string watch in new[]{"vera","player"})foreach(string ration in new[]{"economy","full"})
            {
                var test=Fresh();var control=Fresh(false);if(skip)Check(test.Perform("story_pump_skip").Ok,"explicit refusal allowed");else{Ready(test);Check(test.Perform("story_pump_finish").Ok,"prepared pump separately committed");}
                Check(Night(test,watch,ration)&&Night(control,watch,ration),"original ration and watch alternatives reach night");
                Check(Math.Abs(D.F(C.M(test.State,"resources"),"water")-D.F(C.M(control.State,"resources"),"water")-(skip?0:1))<.00001,"night water differs only by declared collected unit");
                Check(C.Now(test.State)==C.Now(control.State)&&test.Energy==control.Energy&&C.M(test.State,"resources").Where(x=>x.Key!="water").All(x=>D.F(C.M(control.State,"resources"),x.Key)==Convert.ToDouble(x.Value)),"original time energy and other stocks preserved");
                Check(D.B(F(test),"story_pump_applied")&&D.S(F(test),"story_pump_outcome").Length>0,"actual night consequence recorded");
            }
            m=Fresh(true,true);before=Json.Stringify(m.State);Check(!m.Perform("story_water_begin",C.Obj("source","water_canister")).Ok&&Json.Stringify(m.State)==before,"pump decision precedes canister work");
            m.Perform("story_pump_skip");Check(m.Perform("story_water_begin",C.Obj("source","water_canister")).Ok&&OpeningSystem.NextStep(m.State)=="night_water","refusal still permits existing-water canister choice");
            m=Fresh(true,true);C.M(m.State,"resources")["water"]=0d;F(m)["energy"]=0d;Ready(m);Check(m.Perform("story_pump_finish").Ok&&D.F(C.M(m.State,"resources"),"water")==1&&m.Energy==0&&m.Perform("story_water_begin",C.Obj("source","water_canister")).Ok,"manual line reserve recovers one water without power energy or unlocking");
            m=Fresh(true,true);F(m)["night_preparation_flow"]=true;Ready(m);m.Perform("story_pump_finish");m.Perform("story_water_begin",C.Obj("source","water_canister"));
            foreach(string part in new[]{"cap","filter"})m.Perform("story_water_move",C.Obj("source","water_canister","part",part,"value",1d));m.Perform("story_water_move",C.Obj("source","water_canister","part","tilt","value",.5d));for(int i=0;i<41;i++)m.Perform("story_water_tick",C.Obj("source","water_canister","tilt",.5d,"dt",.1d));foreach(string part in new[]{"tilt","cap"})m.Perform("story_water_move",C.Obj("source","water_canister","part",part,"value",0d));
            Check(m.Perform("story_water_finish").Ok&&m.Perform("night_preparation_skip",C.Obj("kind","fuel")).Ok&&m.Perform("night_preparation_skip",C.Obj("kind","rations")).Ok&&Night(m)&&D.B(F(m),"story_pump_applied")&&D.B(F(m),"story_water_applied")&&D.B(F(m),"night_preparation_applied"),"pump canister and original reserves reach the same night together");
            var guideModel=Fresh();F(guideModel)["night_preparation_flow"]=true;var rationsReply=guideModel.Perform("night_preparation_skip",C.Obj("kind","rations"));Check(rationsReply.Ok&&rationsReply.Message.Contains("насос"),"after ration-crate decision Vera points to the pending pump");
            guideModel=Fresh();F(guideModel)["night_preparation_flow"]=true;F(guideModel)["opening_water_checked"]=false;rationsReply=guideModel.Perform("night_preparation_skip",C.Obj("kind","rations"));Check(rationsReply.Ok&&rationsReply.Message.Contains("После осмотра цистерны")&&!rationsReply.Message.Contains("уже проверенной воды"),"early crate decision does not pretend water was checked");
            string firstNightOutcome=D.S(F(m),"story_pump_outcome");file=Path.Combine(dirs.Last(),"night.json");m.SaveGame(file);loaded=Fresh();loaded.LoadGame(file);double nightStock=D.F(C.M(loaded.State,"resources"),"water");loaded.Perform("clock");Check(D.F(C.M(loaded.State,"resources"),"water")==nightStock&&D.F(Snap(loaded),"collected")==1,"night load never repeats pump gain");
            loaded.State["day"]=2;loaded.State["minute"]=1199;loaded.State["visitor"]="";F(loaded)["cycle_phase"]="evening";F(loaded)["opening_complete"]=true;var laterNight=loaded.Perform("read_book");Check(laterNight.Ok&&!laterNight.Message.Contains(firstNightOutcome)&&D.F(Snap(loaded),"collected")==1,"later nights do not repeat the first pump report");
            m=Fresh();C.M(m.State,"resources")["water"]=99999.6d;Ready(m);Check(m.Perform("story_pump_finish").Ok&&Math.Abs(D.F(Snap(m),"collected")-.4)<.00001&&D.F(C.M(m.State,"resources"),"water")==100000,"record actual amount at stock cap");
            foreach(string missing in new[]{"opening_vera","opening_prologue_finished","opening_water_checked"}){m=Fresh();F(m)[missing]=false;before=Json.Stringify(m.State);Check(!Begin(m)&&!m.Perform("story_pump_skip").Ok&&Json.Stringify(m.State)==before,"unintroduced source rejected: "+missing);}
            m=Fresh();m.State["visitor"]="lev";before=Json.Stringify(m.State);Check(!Begin(m)&&!m.Perform("story_pump_skip").Ok&&Json.Stringify(m.State)==before,"visitor blocks unrelated pump preparation");
            m=Fresh();m.State["day"]=2;F(m)["cycle_phase"]="evening";before=Json.Stringify(m.State);Check(!Begin(m)&&!m.Perform("story_pump_skip").Ok&&Json.Stringify(m.State)==before,"first-night reward cannot repeat on later day");
            m=Fresh(false);Check(!D.B(Snap(m),"enabled")&&OpeningSystem.NextStep(m.State)=="ration"&&Night(m),"existing stories without opt-in retain original preparation");
        }
        finally{foreach(string dir in dirs)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryPump: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
