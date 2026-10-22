using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class StoryWaterTests
{
    static int checks,failures;static readonly List<string> dirs=new List<string>();
    static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snap(GameModel m){var method=m.GetType().GetMethod("StoryWaterSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(bool enabled=true,bool supplies=false)
    {
        string dir=Path.Combine(Path.GetTempPath(),"story-water-"+Guid.NewGuid().ToString("N"));dirs.Add(dir);var c=GameContent.Load("Assets/StreamingAssets");c["events"]=new List<object>();c["horror"]=C.Obj("enabled",false);
        var m=new GameModel(c,dir);m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true,"water_episodes",enabled,"night_preparation",supplies));
        foreach(string flag in new[]{"opening_prologue_finished","opening_vera","opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported","opening_radio","opening_sky","window_closed","neighbor_closed"})F(m)[flag]=true;
        return m;
    }
    static bool Begin(GameModel m)=>m.Perform("story_water_begin",C.Obj("source","water_canister")).Ok;
    static bool Move(GameModel m,string part,double value)=>m.Perform("story_water_move",C.Obj("source","water_canister","part",part,"value",value)).Ok;
    static bool Tick(GameModel m,double tilt=.5,double dt=.1)=>m.Perform("story_water_tick",C.Obj("source","water_canister","tilt",tilt,"dt",dt)).Ok;
    static void Prepare(GameModel m)
    {Begin(m);Move(m,"cap",1);Move(m,"filter",1);Move(m,"tilt",.5);for(int i=0;i<41;i++)Tick(m);Move(m,"tilt",0);Move(m,"cap",0);}
    static bool Night(GameModel m,string watch="vera",string ration="economy")
    {return m.Perform("ration",C.Obj("mode",ration)).Ok&&m.Perform("opening_prepare",C.Obj("watch",watch)).Ok&&m.Perform("read_book").Ok;}
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(F(m),"story_water_flow"),"new opt-in enabled");
            Check(!OpeningSystem.PreparationReady(m.State)&&OpeningSystem.NextStep(m.State)=="night_water"&&OpeningSystem.Goal(m.State).Contains("вод"),"water reserve is an actual preparation goal");
            Check(OpeningSystem.Checklist(m.State).Any(x=>D.S(x,"id")=="story_water"&&!D.B(x,"done")),"checklist points to unresolved reserve");
            string before=Json.Stringify(m.State);Check(!m.Perform("story_water_finish").Ok&&Json.Stringify(m.State)==before,"cannot complete without physical preparation");
            Check(!m.Perform("read_book").Ok,"night blocked until water decision");
            before=Json.Stringify(m.State);Check(!m.Perform("story_water_begin",C.Obj("source","fuel_transfer")).Ok&&Json.Stringify(m.State)==before,"wrong source rejected atomically");
            Check(Begin(m),"begin real canister");Check(!Move(m,"tilt",.5),"cannot pour through closed cap");
            Tick(m);Check(D.F(Snap(m),"progress")==0,"hold alone does not fill reserve");
            Move(m,"cap",1);Check(!Move(m,"tilt",.5),"cloth required before pouring");Move(m,"filter",1);Move(m,"tilt",.5);
            before=Json.Stringify(m.State);Check(!Tick(m,.5,1)&&Json.Stringify(m.State)==before,"large frame rejected");
            Check(!Tick(m,double.NaN)&&!Tick(m,.5,double.PositiveInfinity)&&!Move(m,"cap",double.NaN),"nonfinite controls rejected");
            for(int i=0;i<12;i++)Tick(m);double partial=D.F(Snap(m),"progress");Check(partial>.25&&partial<.4,"physical pour records partial progress");
            Check(!Move(m,"cap",0)&&!Move(m,"filter",0),"cap and cloth cannot move while tilted");
            string file=Path.Combine(dirs.Last(),"partial.json");m.SaveGame(file);var loaded=Fresh();Check(loaded.LoadGame(file)&&Math.Abs(D.F(Snap(loaded),"progress")-partial)<.00001&&D.F(Snap(loaded),"tilt")==.5,"partial pour survives actual save load");
            m=loaded;Check(Begin(m)&&Math.Abs(D.F(Snap(m),"progress")-partial)<.00001,"reopening does not reset work");
            for(int i=0;i<35;i++)Tick(m);Check(!D.B(Snap(m),"ready"),"full reserve still requires upright closed canister");Move(m,"tilt",0);Check(!D.B(Snap(m),"ready"),"open cap not finished");Move(m,"cap",0);Check(D.B(Snap(m),"ready")&&!D.B(Snap(m),"done"),"ready does not auto commit");
            var stock=Json.Stringify(C.M(m.State,"resources"));double energy=m.Energy;int now=C.Now(m.State);Check(m.Perform("story_water_finish").Ok&&D.B(Snap(m),"done"),"explicit finish commits reserve");
            Check(stock==Json.Stringify(C.M(m.State,"resources"))&&energy==m.Energy&&now==C.Now(m.State),"preparation costs no resources energy or time");
            Check(D.S(F(m),"story_water_preparation_text").Length>0,"preparation consequence is stored independently from transient scene feedback");
            before=Json.Stringify(m.State);Check(!m.Perform("story_water_finish").Ok&&!m.Perform("story_water_skip").Ok&&!Begin(m)&&Json.Stringify(m.State)==before,"completed decision cannot be repeated or changed");
            Check(OpeningSystem.NextStep(m.State)=="ration","water decision releases original ration choice");
            foreach(string watch in new[]{"vera","player"})foreach(string ration in new[]{"economy","full"})foreach(bool skip in new[]{false,true})
            {
                var test=Fresh();var control=Fresh(false);if(skip)Check(test.Perform("story_water_skip").Ok,"explicit skip allowed");else{Prepare(test);Check(test.Perform("story_water_finish").Ok,"physical reserve finishes");}
                double startWater=D.F(C.M(test.State,"resources"),"water");Check(Night(test,watch,ration)&&Night(control,watch,ration),"original ration and watch choices remain available");
                Check(Math.Abs(D.F(C.M(control.State,"resources"),"water")-D.F(C.M(test.State,"resources"),"water")-(skip?1:0))<.00001,"only declared skip water loss differs from control");
                Check(C.Now(test.State)==C.Now(control.State)&&test.Energy==control.Energy&&C.M(test.State,"resources").Where(x=>x.Key!="water").All(x=>D.F(C.M(control.State,"resources"),x.Key)==Convert.ToDouble(x.Value)),"original timing energy and other resources preserved");
                Check(D.B(F(test),"story_water_applied")&&D.F(F(test),"story_water_lost")== (skip?1:0)&&D.S(F(test),"story_water_outcome").Length>0,"night records clear actual consequence");
                file=Path.Combine(dirs.Last(),"night.json");test.SaveGame(file);var restored=Fresh();restored.LoadGame(file);double after=D.F(C.M(restored.State,"resources"),"water");restored.Perform("clock");Check(D.F(C.M(restored.State,"resources"),"water")==after,"night consequence not repeated after load");
            }
            m=Fresh();C.M(m.State,"resources")["water"]=0d;F(m)["energy"]=0d;Check(m.Perform("story_water_skip").Ok&&Night(m)&&D.F(C.M(m.State,"resources"),"water")==0&&D.F(F(m),"story_water_lost")==0,"zero water and zero energy cannot trap player or create negative stock");
            m=Fresh();m.Perform("story_water_skip");m.Perform("ration",C.Obj("mode","economy"));m.Perform("opening_prepare",C.Obj("watch","vera"));C.M(m.State,"resources")["water"]=.4d;Check(m.Perform("read_book").Ok&&D.F(F(m),"story_water_lost")==.4d&&D.F(C.M(m.State,"resources"),"water")==0,"partial water reserve loses only what exists");
            string firstOutcome=D.S(F(m),"story_water_outcome");m.State["day"]=2;m.State["minute"]=1199;m.State["visitor"]="";F(m)["cycle_phase"]="evening";F(m)["opening_complete"]=true;double lost=D.F(F(m),"story_water_lost");var later=m.Perform("read_book");Check(later.Ok&&!later.Message.Contains(firstOutcome)&&D.F(F(m),"story_water_lost")==lost,"later nights neither repeat the first outcome nor apply its loss again");
            m=Fresh(true,true);Check(m.Perform("fuel_transfer_enable",C.Obj("id",NightPreparationSystem.FuelJob)).Ok,"water and fuel jobs coexist");m.Perform("fuel_transfer_move",C.Obj("source","fuel_transfer","part","cap","value",.5d));string fuelState=Json.Stringify(m.FuelTransferSnapshot());Prepare(m);Check(fuelState==Json.Stringify(m.FuelTransferSnapshot()),"water controls do not mutate physical fuel work");Check(m.Perform("story_water_finish").Ok&&!OpeningSystem.PreparationReady(m.State)&&OpeningSystem.NextStep(m.State)=="night_fuel","water completion does not bypass fuel and ration preparation");
            Check(m.Perform("night_preparation_skip",C.Obj("kind","fuel")).Ok&&m.Perform("night_preparation_skip",C.Obj("kind","rations")).Ok&&Night(m)&&D.B(F(m),"night_preparation_applied")&&D.B(F(m),"story_water_applied"),"combined flow reaches original night with independent decisions");
            m=Fresh();F(m)["opening_water_checked"]=false;before=Json.Stringify(m.State);Check(!Begin(m)&&!m.Perform("story_water_skip").Ok&&Json.Stringify(m.State)==before,"unknown cistern cannot be used before arrival check");
            m=Fresh();F(m)["opening_vera"]=false;before=Json.Stringify(m.State);Check(!Begin(m)&&!m.Perform("story_water_skip").Ok&&Json.Stringify(m.State)==before,"no preparation before introduction");
            m=Fresh();m.State["visitor"]="lev";before=Json.Stringify(m.State);Check(!Begin(m)&&!m.Perform("story_water_skip").Ok&&Json.Stringify(m.State)==before,"visitor blocks unrelated preparation atomically");
            m=Fresh();F(m)["cycle_phase"]="morning";m.State["day"]=2;m.State["minute"]=500;before=Json.Stringify(m.State);Check(!Begin(m)&&!m.Perform("story_water_skip").Ok&&Json.Stringify(m.State)==before,"first-night preparation cannot repeat next morning");
            m=Fresh(false);Check(!D.B(Snap(m),"enabled")&&OpeningSystem.NextStep(m.State)=="ration"&&Night(m),"old opt-out stories retain original route");
        }
        finally{foreach(string dir in dirs)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("StoryWater: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
