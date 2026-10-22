using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class TimeCycleTests
{
    static int checks,failures,serial;
    static Dictionary<string,object> P(params object[] a)=>C.Obj(a);
    static void Check(bool value,string text){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+text);}}
    static GameModel Fresh(bool guided=false){var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/time-cycle/"+(++serial));m.NewGame();m.Perform("opening_start");m.Perform("opening_check_water");m.Perform("opening_check_fuel");m.Perform("opening_generator_start");m.Perform("opening_bunker_contact");m.Perform("opening_arrive");TimeCycleSystem.Begin(m.State,m.Content);if(!guided)EstablishedHousehold(m);return m;}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    // Independent cycle mechanics use an established household fixture; the
    // guided cases exercise the actual first day without a skip action.
    static void EstablishedHousehold(GameModel m){F(m)["opening_complete"]=true;}
    static void Clear(GameModel m){m.State["pending_event"]=P();m.State["visitor"]="";F(m)["opening_visitor_resolved"]=true;}
    static void Main()
    {
        var m=Fresh();Check(m.Phase()=="Вечер"&&D.I(m.State,"minute")==1220,"arrival starts the held evening phase after sunset at 20:20");
        Check(D.B(F(m),"opening_water_checked")&&D.B(F(m),"opening_fuel_checked")&&D.B(F(m),"opening_generator_start_shown")&&D.B(F(m),"opening_arrival_reported")&&m.Energy==10,"shown arrival checks, startup and report preserve the evening energy allocation");
        int now=C.Now(m.State);double fatigue=D.F(C.M(m.State,"player"),"fatigue");
        for(int i=0;i<10;i++){m.Perform("window");m.Perform("neighbor");m.Perform("radio");m.Perform("thermometer");}
        Check(C.Now(m.State)==now&&D.F(C.M(m.State,"player"),"fatigue")==fatigue,"observations are repeatable without time or fatigue costs");
        Check(m.Perform("read_book").Ok&&m.Phase()=="Ночь","book enters night in the established household fixture");
        Clear(m);string before=Json.Stringify(m.State);Check(!m.Perform("conversation_question",P("npc","vera","topic","plan")).Ok&&Json.Stringify(m.State)==before,"resident dialogue is atomically blocked at night");
        Check(!m.Perform("sleep",P("hours",4)).Ok,"arbitrary hour sleep removed in manual mode");
        Clear(m);Check(m.Perform("sleep_until",P("target","morning")).Ok&&m.Phase()=="Утро","sleep until morning reaches named phase");
        Clear(m);Check(m.Perform("sleep_until",P("target","evening")).Ok&&m.Phase()=="Вечер","daytime sleep reaches evening");
        Check(!m.Perform("sleep_until",P("target","night")).Ok,"evening to night requires book");
        m=Fresh();m.State["weather"]=P("id","acid_rain");F(m)["cycle_rain_forecast"]=true;
        double food=D.F(C.M(m.State,"resources"),"food"),residentHealth=D.F(C.Npc(m.State,"vera"),"health");m.Perform("read_book");
        Check(D.F(C.M(m.State,"resources"),"food")<food&&D.F(F(m),"house_condition")<100,"unobserved rain damages supplies and house");
        Check(D.F(C.Npc(m.State,"vera"),"health")<residentHealth,"rain can harm residents");
        var safe=Fresh();safe.Perform("window_close",P("view","window"));safe.Perform("window_close",P("view","neighbor"));safe.State["weather"]=P("id","acid_rain");F(safe)["cycle_rain_forecast"]=true;
        food=D.F(C.M(safe.State,"resources"),"food");safe.Perform("read_book");Check(D.F(C.M(safe.State,"resources"),"food")==food&&D.F(F(safe),"house_condition")==100,"closed windows prevent rain losses");
        var dark=Fresh();F(dark)["generator_started"]=true;double generator=D.F(dark.State,"generator");Check(dark.Perform("electric_lights",P("on",false)).Ok&&!D.B(F(dark),"electric_lights_on")&&D.F(dark.State,"generator")==generator,"electric switch leaves generator working");
        F(dark)["bandits_outside"]=true;dark.Perform("read_book");Check(D.S(C.M(dark.State,"pending_event"),"id")!="cycle_bandits","dark electric lights deter bandits");
        var lit=Fresh();F(lit)["first_night_generator_failed"]=true;F(lit)["generator_started"]=true;F(lit)["bandits_outside"]=true;lit.Perform("read_book");Check(D.S(C.M(lit.State,"pending_event"),"id")=="cycle_bandits","unobserved bandits demand supplies when light is on and generator remains powered");
        var unpowered=Fresh();F(unpowered)["generator_started"]=false;F(unpowered)["bandits_outside"]=true;unpowered.Perform("read_book");Check(D.S(C.M(unpowered.State,"pending_event"),"id")!="cycle_bandits","an unpowered electric circuit cannot reveal the house");
        Clear(safe);safe.State["minute"]=1199;int day=D.I(safe.State,"day");for(int i=0;i<5;i++)safe.Perform("wait",P("minutes",60));Check(safe.Phase()=="Ночь"&&D.I(safe.State,"day")==day,"night never switches automatically through repeated waiting");
        var loss=Fresh();C.M(loss.State,"player")["health"]=0;loss.Perform("window");Check(D.S(loss.State,"ending")=="house_lost","zero player health has a visible defeat");
        var energy=Fresh(true);double startEnergy=D.F(F(energy),"energy");Check(energy.Perform("conversation_question",P("npc","vera","topic","sit")).Ok&&D.F(F(energy),"energy")==startEnergy-1,"a conversation charges once per resident per day");
        energy.Perform("conversation_question",P("npc","vera","topic","house"));Check(D.F(F(energy),"energy")==startEnergy-1,"followup topics do not charge again");
        EstablishedHousehold(energy);F(energy)["energy"]=0d;before=Json.Stringify(energy.State);Check(!energy.Perform("generator_sequence",P("steps",new List<object>{"isolate","tighten","prime","start"})).Ok&&Json.Stringify(energy.State)==before,"exhausted work is atomically rejected");
        Check(energy.Perform("window").Ok&&energy.Perform("electric_lights",P("on",false)).Ok&&energy.Perform("read_book").Ok,"exhaustion never blocks observation protection or phase completion");
        Clear(energy);energy.Perform("sleep_until",P("target","morning"));Check(D.F(F(energy),"energy_limit")<10&&D.F(F(energy),"energy")==D.F(F(energy),"energy_limit"),"night damage reduces next daily allocation");
        double allocation=D.F(F(energy),"energy");Clear(energy);energy.Perform("sleep_until",P("target","evening"));Check(D.F(F(energy),"energy")==allocation,"daytime sleep cannot grant a second energy allocation");
        var repair=Fresh();F(repair)["house_condition"]=75d;F(repair)["room_damp"]=true;Check(repair.Perform("dry_room").Ok&&D.F(F(repair),"house_condition")==95&&!D.B(F(repair),"room_damp")&&D.F(F(repair),"energy")==7,"house damage can be repaired with a meaningful energy tradeoff");
        var healthLoss=Fresh();F(healthLoss)["house_condition"]=0d;healthLoss.Perform("window");Check(D.S(healthLoss.State,"ending")=="house_lost","ruined shelter has a visible defeat");
        var first=Fresh(true);first.Perform("conversation_question",P("npc","vera","topic","sit"));first.Perform("conversation_question",P("npc","vera","topic","plan"));
        Check(FirstDaysSystem.PowerOn(first.State)&&D.F(F(first),"energy")==9,"shown arrival startup and a single Vera conversation leave nine energy");
        first.Perform("radio");first.Perform("window");first.Perform("window_close",P("view","window"));first.Perform("window_close",P("view","neighbor"));first.Perform("ration",P("mode","economy"));first.Perform("opening_prepare",P("watch","player"));first.Perform("read_book");
        Check(D.S(first.State,"visitor")=="lev","first night brings Lev even with manually controlled phase");
        first.Perform("door_admit");Check(D.S(first.State,"visitor")=="nina","Nina follows Lev on the first night");first.Perform("door_admit");
        double repairEnergy=first.Energy;
        Check(first.Perform("generator_sequence",P("steps",new List<object>{"isolate","tighten","prime","start"})).Ok&&FirstDaysSystem.PowerOn(first.State)&&D.B(F(first),"first_night_generator_fixed")&&first.Energy==repairEnergy-3&&first.Energy==6,"guided manual generator repair after Lev's advice is charged exactly once");
        first.Perform("sleep_until",P("target","morning"));Check(first.Phase()=="Утро"&&first.Perform("conversation_question",P("npc","lev","topic","work")).Ok&&first.Perform("conversation_question",P("npc","nina","topic","work")).Ok,"all three early characters have playable initial dialogue by first morning");
        var held=Fresh(true);held.Perform("wait",P("minutes",360));held.Perform("wait",P("minutes",360));Check(held.Phase()=="Вечер"&&D.I(held.State,"minute")==1220&&D.S(held.State,"visitor")=="","elapsed time after sunset holds the arrival at 20:20 without night or visitors before the book");
        double afterRain=D.F(C.M(m.State,"resources"),"food");Clear(m);m.Perform("window");m.Perform("radio");Check(D.F(C.M(m.State,"resources"),"food")==afterRain,"rain damage is applied once per night rather than per observation");
        var overnight=Fresh();F(overnight)["opening_complete"]=true;overnight.Perform("read_book");Clear(overnight);double condition=D.F(F(overnight),"house_condition");overnight.Perform("sleep_until",P("target","morning"));
        Check(overnight.Phase()=="Утро"&&D.F(F(overnight),"house_condition")==condition&&D.F(F(overnight),"energy_limit")==8,"one rainy night cannot repeat its damage or energy penalty at the dawn boundary");
        var music=Fresh();music.Perform("wait",P("minutes",360));before=Json.Stringify(music.State);Check(!music.Perform("music").Ok&&Json.Stringify(music.State)==before,"music cannot restore sanity without its required time at the phase boundary");
        var save=Fresh();save.Perform("window_close",P("view","neighbor"));string path="tests/artifacts/time-cycle/saved.json";Check(save.SaveGame(path),"manual phase state saves");var loaded=Fresh();Check(loaded.LoadGame(path)&&loaded.Phase()=="Вечер"&&D.B(F(loaded),"neighbor_closed"),"manual phase and window persist");
        Console.WriteLine("TimeCycleTests: "+checks+" checks, "+failures+" failures");Environment.ExitCode=failures==0?0:1;
    }
}
