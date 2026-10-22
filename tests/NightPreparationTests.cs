using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class NightPreparationTests
{
    static int checks,failures;
    static readonly List<string> folders=new List<string>();
    const string Fuel="opening_night_fuel",Rations="opening_night_rations";
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(bool episode=true)
    {
        string folder=Path.Combine(Path.GetTempPath(),"night-preparation-"+Guid.NewGuid().ToString("N"));folders.Add(folder);
        var content=GameContent.Load("Assets/StreamingAssets");content["events"]=new List<object>();content["horror"]=C.Obj("enabled",false);
        var m=new GameModel(content,folder);m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true,"night_preparation",episode));
        foreach(string key in new[]{"opening_prologue_finished","opening_vera","opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported","opening_radio","opening_sky","window_closed","neighbor_closed"})F(m)[key]=true;
        return m;
    }
    static bool Finish(GameModel m,string kind)=>m.Perform("night_preparation_finish",C.Obj("kind",kind)).Ok;
    static bool Skip(GameModel m,string kind)=>m.Perform("night_preparation_skip",C.Obj("kind",kind)).Ok;
    static bool Move(GameModel m,string type,string part,double value)=>m.Perform(type+"_move",C.Obj("source",type,"part",part,"value",value)).Ok;
    static void FuelReady(GameModel m)
    {
        m.Perform("fuel_transfer_enable",C.Obj("id",Fuel));Move(m,"fuel_transfer","cap",1);Move(m,"fuel_transfer","filter",1);Move(m,"fuel_transfer","tilt",.5);
        for(int i=0;i<41;i++)m.Perform("fuel_transfer_tick",C.Obj("source","fuel_transfer","tilt",.5d,"dt",.1d));
        Move(m,"fuel_transfer","tilt",0);Move(m,"fuel_transfer","cap",0);
    }
    static void RationsReady(GameModel m,bool correct=true)
    {
        m.Perform("ration_crate_enable",C.Obj("id",Rations));Move(m,"ration_crate","latch_left",1);Move(m,"ration_crate","latch_right",1);Move(m,"ration_crate","lid",1);
        for(int i=0;i<3;i++)m.Perform("ration_crate_place",C.Obj("source","ration_crate","index",i,"bin",i==(correct?2:0)?"reject":"stock"));
        Move(m,"ration_crate","lid",0);Move(m,"ration_crate","latch_left",0);Move(m,"ration_crate","latch_right",0);
    }
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("resources",C.M(m.State,"resources"),"energy",m.Energy,"minute",D.I(m.State,"minute"),"day",D.I(m.State,"day")));
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(F(m),"night_preparation_flow"),"fresh opted-in story enables the episode");
            var guided=Fresh();var answer=guided.Perform("conversation_question",C.Obj("npc","vera","topic","plan"));
            Check(answer.Ok&&answer.Message.Contains("фильтр")&&D.S(C.M(C.Npc(guided.State,"vera"),"current_dialogue"),"text").Contains("фильтр")&&C.L(guided.State,"journal").Select(D.Map).Any(x=>D.S(x,"id")=="conversation_vera_plan"&&D.S(x,"text").Contains("фильтр")),"Vera's actual on-screen reply and remembered journal both contain the preparation lead");
            Check(OpeningSystem.NextStep(m.State)=="night_fuel"&&OpeningSystem.Goal(m.State).Contains("фильтр"),"guide directs to reserve fuel with a reason");
            Check(OpeningSystem.Checklist(m.State).Any(x=>D.S(x,"id")=="night_preparation_fuel"&&!D.B(x,"done"))&&OpeningSystem.Checklist(m.State).Any(x=>D.S(x,"id")=="night_preparation_rations"&&!D.B(x,"done")),"plan lists both preparation jobs without completing them remotely");
            string before=Json.Stringify(m.State);Check(!Finish(m,"fuel")&&!m.Perform("ration",C.Obj("mode","full")).Ok&&!m.Perform("opening_prepare",C.Obj("watch","vera")).Ok&&!m.Perform("read_book").Ok&&Json.Stringify(m.State)==before,"unfinished episode cannot be bypassed and failures are atomic");
            Check(m.Perform("fuel_transfer_enable",C.Obj("id",Fuel)).Ok,"real fuel mechanism accepts opening context without a day job");
            before=Json.Stringify(m.State);Check(!m.Perform("fuel_transfer_enable",C.Obj("id",Rations)).Ok&&!m.Perform("ration_crate_enable",C.Obj("id",Fuel)).Ok&&Json.Stringify(m.State)==before,"physical entry points cannot accept the other preparation context");
            Move(m,"fuel_transfer","cap",.4);string save=Path.Combine(folders.Last(),"partial.json");m.SaveGame(save);var loaded=Fresh();Check(loaded.LoadGame(save)&&D.F(loaded.FuelTransferSnapshot(),"cap")==.4,"partial preparation survives save load");
            string economy=Economy(m);FuelReady(m);Check(Finish(m,"fuel")&&D.B(F(m),"night_preparation_fuel_done")&&D.B(m.FuelTransferSnapshot(),"done")&&Economy(m)==economy,"filtered reserve completes once without creating resources time or energy costs");
            before=Json.Stringify(m.State);Check(!Finish(m,"fuel")&&!Skip(m,"fuel")&&Json.Stringify(m.State)==before,"completed reserve cannot be rewarded again or replaced with refusal");
            Check(OpeningSystem.NextStep(m.State)=="night_rations","guide now directs to physical rations");
            RationsReady(m,false);before=Json.Stringify(m.State);Check(!Finish(m,"rations")&&Json.Stringify(m.State)==before,"damaged package cannot silently enter the night reserve");
            Move(m,"ration_crate","latch_left",1);Move(m,"ration_crate","latch_right",1);Move(m,"ration_crate","lid",1);
            for(int i=0;i<3;i++)m.Perform("ration_crate_place",C.Obj("source","ration_crate","index",i,"bin",""));
            for(int i=0;i<3;i++)m.Perform("ration_crate_place",C.Obj("source","ration_crate","index",i,"bin",i==2?"reject":"stock"));
            Move(m,"ration_crate","lid",0);Move(m,"ration_crate","latch_left",0);Move(m,"ration_crate","latch_right",0);
            Check(Finish(m,"rations")&&D.B(m.RationCrateSnapshot(),"done")&&Economy(m)==economy,"safe rations are physical and have no extra economic reward");
            Check(OpeningSystem.NextStep(m.State)=="ration"&&m.Perform("ration",C.Obj("mode","minimum")).Ok&&D.S(m.State,"ration")=="minimum","original ration policy remains a separate choice");
            Check(m.Perform("opening_prepare",C.Obj("watch","player")).Ok&&D.B(F(m),"opening_player_watch"),"player can take the first shift");
            Check(m.Perform("opening_prepare",C.Obj("watch","vera")).Ok&&!D.B(F(m),"opening_player_watch")&&TaskSystem.HasWatch(m.State),"Vera remains an alternative and reassigning does not reset preparation");
            economy=Economy(m);Check(m.Perform("read_book").Ok&&D.B(F(m),"night_preparation_applied")&&D.B(F(m),"first_night_generator_failed"),"actual night transition applies preparation while keeping authored engine failure");
            Check(C.L(m.State,"journal").Select(D.Map).Any(j=>D.S(j,"id")=="night_preparation_outcome"),"night result is recorded for the player");
            double food=D.F(C.M(m.State,"resources"),"food"),fuel=D.F(C.M(m.State,"resources"),"fuel");m.Perform("clock");Check(D.F(C.M(m.State,"resources"),"food")==food&&D.F(C.M(m.State,"resources"),"fuel")==fuel,"result does not charge repeatedly during night updates");
            m=Fresh();RationsReady(m);Check(Finish(m,"rations")&&OpeningSystem.NextStep(m.State)=="night_fuel","preparation in a different order is retained");
            m=Fresh();Check(!Skip(m,"invalid"),"unknown refusal cannot mutate progress");Check(Skip(m,"fuel")&&Skip(m,"rations"),"explicit refusal keeps progression available without doing the gestures");
            var untrained=Fresh();untrained.Perform("ration_crate_enable",C.Obj("id",Rations));Skip(untrained,"rations");Check(!D.B(F(untrained),"ration_crate_mastered"),"refusing an opened crate does not falsely record that the player learned sorting");
            m.Perform("ration",C.Obj("mode","full"));m.Perform("opening_prepare",C.Obj("watch","player"));food=D.F(C.M(m.State,"resources"),"food");fuel=D.F(C.M(m.State,"resources"),"fuel");Check(m.Perform("read_book").Ok&&D.F(C.M(m.State,"resources"),"food")==food-1&&D.F(C.M(m.State,"resources"),"fuel")==fuel-1,"announced food and fuel losses apply once on the real night transition");
            save=Path.Combine(folders.Last(),"night.json");m.SaveGame(save);loaded=Fresh();Check(loaded.LoadGame(save)&&D.B(F(loaded),"night_preparation_applied"),"night outcome survives reload");food=D.F(C.M(loaded.State,"resources"),"food");fuel=D.F(C.M(loaded.State,"resources"),"fuel");loaded.Perform("clock");Check(D.F(C.M(loaded.State,"resources"),"food")==food&&D.F(C.M(loaded.State,"resources"),"fuel")==fuel,"reload never reapplies losses");
            m=Fresh();F(m)["opening_prepared"]=true;F(m)["opening_ration"]=true;F(m)["opening_night_plan"]="vera";Check(!OpeningSystem.PreparationReady(m.State)&&!m.Perform("read_book").Ok,"stale prepared flags do not bypass physical episode");
            m=Fresh(false);m.Perform("ration",C.Obj("mode","economy"));Check(m.Perform("opening_prepare",C.Obj("watch","vera")).Ok&&!D.B(F(m),"night_preparation_flow"),"existing stories without opt-in keep their original preparation");
            m=Fresh();F(m)["opening_vera"]=false;before=Json.Stringify(m.State);Check(!m.Perform("fuel_transfer_enable",C.Obj("id",Fuel)).Ok&&!Skip(m,"rations")&&Json.Stringify(m.State)==before,"episode cannot disclose or complete before Vera introduces it");
            m=Fresh();C.M(m.State,"resources")["food"]=0d;C.M(m.State,"resources")["fuel"]=0d;F(m)["energy"]=0d;
            Check(Skip(m,"fuel")&&Skip(m,"rations")&&m.Perform("ration",C.Obj("mode","economy")).Ok&&m.Perform("opening_prepare",C.Obj("watch","vera")).Ok&&m.Perform("read_book").Ok&&D.F(C.M(m.State,"resources"),"food")==0&&D.F(C.M(m.State,"resources"),"fuel")==0,"zero resources and zero energy never trap the player or make resources negative");
        }
        finally{foreach(string folder in folders)if(Directory.Exists(folder))Directory.Delete(folder,true);}
        Console.WriteLine("NightPreparationTests: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
