using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class PlayabilityPhaseRegressionTests
{
    static int checks,failures,serial;
    static void Check(bool ok,string text){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+text);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static bool Do(GameModel m,string action,Dictionary<string,object> args=null)
    {var r=m.Perform(action,args);Check(r.Ok,action+": "+r.Message);return r.Ok;}
    // Actual opening actions create day two; only the optional physical item episodes
    // are outside this focused clock regression. No clock or stage is patched here.
    static GameModel Morning()
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/playability-phase/profile-"+(++serial));m.NewGame();
        Do(m,"opening_start",C.Obj("manual_cycle",true));Do(m,"mainline_start");
        foreach(string op in new[]{"pin","turn","turn","slide"})Do(m,"prologue_latch",C.Obj("operation",op,"delta",55));
        Do(m,"prologue_open",C.Obj("delta",55));Do(m,"prologue_tune",C.Obj("value",.64));Do(m,"prologue_signal",C.Obj("seconds",1.5));Do(m,"prologue_reply");Do(m,"opening_arrive");
        Do(m,"conversation_question",C.Obj("npc","vera","topic","sit"));Do(m,"conversation_question",C.Obj("npc","vera","topic","plan"));
        foreach(string a in new[]{"opening_check_water","opening_check_fuel","opening_generator_start","opening_bunker_contact","radio","window"})Do(m,a);
        Do(m,"window_close",C.Obj("view","window"));Do(m,"window_close",C.Obj("view","neighbor"));Do(m,"ration",C.Obj("mode","economy"));Do(m,"opening_prepare",C.Obj("watch","player"));Do(m,"read_book");
        while(D.S(m.State,"visitor")!="")Do(m,"door_admit");
        Do(m,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));
        if(D.I(m.State,"minute")<1320)Do(m,"wait",C.Obj("minutes",1320-D.I(m.State,"minute")));
        while(D.S(m.State,"visitor")!="")Do(m,"door_admit");
        Do(m,"sleep_until",C.Obj("target","morning"));
        Check(D.I(m.State,"day")==2&&D.I(m.State,"minute")==480&&D.S(m.MainlineSnapshot(),"id")=="bunker_windows"&&m.Phase()=="Утро","opening reaches the real second morning and first mainline appointment");
        return m;
    }
    static void Radio(GameModel m)=>Do(m,"mainline_action",C.Obj("stage","bunker_windows","action","bunker_truth","room","radio"));
    static GameModel Reload(GameModel m,string name)
    {
        string path="tests/artifacts/playability-phase/"+name+".json";Check(m.SaveGame(path),name+" saves");
        var loaded=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/playability-phase/restored-"+name);loaded.NewGame();Check(loaded.LoadGame(path),name+" loads");return loaded;
    }
    static void MorningBoundary()
    {
        var m=Morning();Do(m,"wait",C.Obj("minutes",360));Do(m,"wait",C.Obj("minutes",130));Radio(m);
        Check(D.I(m.State,"minute")==990&&m.Phase()=="Вечер","a 16:10 radio appointment ending at 16:30 enters the evening");
        double energy=m.Energy;var loaded=Reload(m,"afternoon");Check(loaded.Phase()=="Вечер"&&loaded.Energy==energy,"reload keeps the reached evening without granting energy again");m=loaded;
        int now=C.Now(m.State);var same=m.Perform("sleep_until",C.Obj("target","evening"));Check(!same.Ok&&C.Now(m.State)==now,"sleep until the evening cannot skip an extra day after the appointment");
        Do(m,"read_book");Check(D.I(m.State,"day")==2&&D.I(m.State,"minute")==1200&&m.Phase()=="Ночь"&&D.S(m.State,"visitor")=="mark","the book reaches Mark on the same night");
        Do(m,"door_admit");Check(D.S(C.Npc(m.State,"mark"),"status")=="resident","Mark can be admitted after the afternoon boundary");
    }
    static void EveningBoundary()
    {
        var m=Morning();Do(m,"sleep_until",C.Obj("target","evening"));Do(m,"wait",C.Obj("minutes",210));Radio(m);
        Check(D.I(m.State,"minute")==1210&&m.Phase()=="Ночь"&&D.S(m.State,"visitor")=="mark","a 19:50 appointment reaching the knock enters night");
        m=Reload(m,"night");Check(m.Phase()=="Ночь","night survives reload");Do(m,"door_refuse");
    }
    static void ScheduledWaitAndMorning()
    {
        var m=Morning();Radio(m);Do(m,"mainline_wait");Check(D.I(m.State,"minute")==1200&&m.Phase()=="Ночь"&&D.S(m.State,"visitor")=="mark","scheduled waiting synchronizes an interrupted night arrival");Do(m,"door_admit");
        // A non-night-only radio appointment may straddle 08:00. This scheduler
        // boundary fixture isolates the existing per-day Morning guard.
        C.M(m.State,"mainline_state")["stage"]="bunker_windows";m.State["day"]=3;m.State["minute"]=470;F(m)["cycle_phase"]="night";F(m)["energy_day"]=2;F(m)["energy"]=2d;
        Radio(m);double energy=m.Energy;Check(D.I(m.State,"minute")==490&&m.Phase()=="Утро"&&D.I(F(m),"energy_day")==3&&energy>2,"a story action reaching 08:00 restores the new morning once");
        F(m)["energy"]=energy-1;TimeCycleSystem.Morning(m.State);Check(m.Energy==energy-1,"another Morning call cannot replenish energy twice");
    }
    static void RecoverExistingSave()
    {
        var m=Morning();Radio(m);
        // The old release wrote this valid-but-unplayable state after interrupted sleep.
        m.State["minute"]=1200;F(m)["cycle_phase"]="morning";m.State["visitor"]="mark";F(m)["visitor_until"]=C.Now(m.State)+180;F(m)["door_questions"]=0;F(m)["energy"]=3d;
        string path="tests/artifacts/playability-phase/old-stuck.json";Check(SaveStore.Write(path,C.Obj("schema",SaveStore.Schema,"state",m.State)),"legacy inconsistent save is written");
        var loaded=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/playability-phase/legacy-loaded");loaded.NewGame();Check(loaded.LoadGame(path),"legacy inconsistent save loads");
        Check(loaded.Phase()=="Ночь"&&loaded.Energy==3,"loading repairs the phase without replaying morning energy");Do(loaded,"door_admit");
    }
    static void ManualBoundariesStayManual()
    {
        var m=Morning();Do(m,"wait",C.Obj("minutes",360));Do(m,"wait",C.Obj("minutes",360));Check(D.I(m.State,"minute")==979&&m.Phase()=="Утро","ordinary waiting still holds the manual morning boundary");
        Do(m,"sleep_until",C.Obj("target","evening"));Do(m,"wait",C.Obj("minutes",360));Check(D.I(m.State,"minute")==1199&&m.Phase()=="Вечер","ordinary waiting still requires the book to start night");
        Do(m,"read_book");Do(m,"door_admit");Do(m,"wait",C.Obj("minutes",360));Do(m,"wait",C.Obj("minutes",360));Check(D.I(m.State,"minute")==419&&m.Phase()=="Ночь","ordinary night waiting still requires a morning sleep transition");
    }
    static void NightForecast()
    {
        foreach(bool rain in new[]{false,true})
        {
            var m=Morning();Check(D.B(F(m),"cycle_rain_forecast")&&D.S(C.M(m.State,"weather"),"id")=="clearing","the first rainy night's forecast is stale on the second morning");
            if(rain)
            {
                var next=D.Clone(C.L(m.Content,"weather").Select(D.Map).First(w=>D.S(w,"id")=="acid_rain"));next["day"]=2;next["minute"]=1260;C.L(m.Content,"weather").Add(next);
            }
            Do(m,"window_open",C.Obj("view","window"));Radio(m);double condition=D.F(F(m),"house_condition");Do(m,"mainline_wait");
            Check(D.I(m.State,"minute")==1200&&m.Phase()=="Ночь","the clock waits directly from morning to the next night's visitor");
            Check(D.B(F(m),"cycle_rain_forecast")==rain,"the new night uses its own weather forecast, rain="+rain);
            Check(D.F(F(m),"house_condition")==condition-(rain?15:0),"stale rain cannot damage a clear night, and real incoming rain still damages an open window, rain="+rain);
        }
        // Recovery and story actions can synchronize after midnight. A forecast
        // for the following evening must not be mistaken for this same night.
        var midnight=Morning();midnight.State["day"]=3;midnight.State["minute"]=60;F(midnight)["cycle_phase"]="night";F(midnight)["window_closed"]=false;
        var future=D.Clone(C.L(midnight.Content,"weather").Select(D.Map).First(w=>D.S(w,"id")=="acid_rain"));future["day"]=3;future["minute"]=1260;C.L(midnight.Content,"weather").Add(future);
        double before=D.F(F(midnight),"house_condition");TimeCycleSystem.SynchronizeMainlinePhase(midnight.State,midnight.Content);TimeCycleSystem.Tick(midnight.State,midnight.Content);
        Check(!D.B(F(midnight),"cycle_rain_forecast")&&D.F(F(midnight),"house_condition")==before,"after midnight, next evening's rain is outside the current night's forecast");
    }
    public static int Main()
    {
        Directory.CreateDirectory("tests/artifacts/playability-phase");
        try{MorningBoundary();EveningBoundary();ScheduledWaitAndMorning();RecoverExistingSave();ManualBoundariesStayManual();NightForecast();}catch(Exception e){Check(false,e.ToString());}
        Console.WriteLine("Playability phase regression: "+checks+" checks; "+failures+" failures");return failures==0?0:1;
    }
}
