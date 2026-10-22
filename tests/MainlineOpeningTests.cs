using System;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;

public static class MainlineOpeningTests
{
    static int checks,failures;
    static void Check(bool value,string label){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(string id)
    {var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline-opening/"+id);m.NewGame();m.Perform("opening_start");return m;}
    static string Journal(GameModel m)=>string.Join("\n",C.L(m.State,"journal").Select(Json.Stringify));
    static void StartGenerator(GameModel m)
    {m.Perform("opening_check_water");m.Perform("opening_check_fuel");m.Perform("opening_generator_start");}
    static void Do(GameModel m,string action,Dictionary<string,object> payload=null)
    {var result=m.Perform(action,payload);Check(result.Ok,"canonical manual setup "+action+": "+result.Message);}
    static void StoryBlocked(GameModel m,string action,string reason)
    {string before=Json.Stringify(m.State);var result=m.Perform(action,C.Obj("npc","vera","choice","listen"));Check(!result.Ok&&result.Message.Contains(reason)&&before==Json.Stringify(m.State),action+" keeps the "+reason+" guard atomic");}
    static void PersonalStoriesInManualMainline()
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline-opening/story-original");m.NewGame();
        Do(m,"opening_start",C.Obj("manual_cycle",true));Do(m,"mainline_start");Do(m,"opening_arrive");
        StoryBlocked(m,"story_begin",OpeningSystem.Goal(m.State));StoryBlocked(m,"story_choice",OpeningSystem.Goal(m.State));
        Do(m,"conversation_question",C.Obj("npc","vera","topic","sit"));Do(m,"conversation_question",C.Obj("npc","vera","topic","plan"));
        Do(m,"opening_check_water");Do(m,"opening_check_fuel");Do(m,"opening_generator_start");Do(m,"opening_bunker_contact");
        Do(m,"radio");Do(m,"window");Do(m,"window_close",C.Obj("view","window"));Do(m,"window_close",C.Obj("view","neighbor"));
        Do(m,"ration",C.Obj("mode","economy"));Do(m,"opening_prepare",C.Obj("watch","player"));Do(m,"read_book");
        Check(D.S(m.State,"visitor")=="lev","story fixture reaches the actual required first guest");Do(m,"door_admit");
        Do(m,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));Do(m,"sleep_until",C.Obj("target","morning"));
        Check(D.S(m.State,"visitor")=="nina","story fixture reaches the actual required second guest");Do(m,"door_admit");
        Do(m,"sleep_until",C.Obj("target","morning"));
        Check(m.MainlineEnabled&&m.TimeCycleEnabled&&!OpeningSystem.Active(m.State)&&D.I(m.State,"day")==2&&m.Phase()=="Утро","real first-day preparation and repair reach a completed manual mainline opening");
        string progress=Json.Stringify(C.M(m.State,"mainline_state")),objective=D.S(F(m),"mainline_objective");
        Check(m.SaveGame("tests/artifacts/mainline-opening/story-morning.json"),"completed opening saves before the personal conversation");
        var loaded=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline-opening/story-loaded");loaded.NewGame();
        Check(loaded.LoadGame("tests/artifacts/mainline-opening/story-morning.json")&&loaded.MainlineEnabled&&loaded.TimeCycleEnabled,"personal conversation uses a real canonical save reload");
        var stories=C.L(loaded.Content,"character_stories").Select(D.Map).ToList();
        Check(stories.Count==16&&stories.Any(s=>D.S(s,"npc")=="vera"),"mainline save reload retains authored personal stories");
        Check(stories.SelectMany(s=>C.L(s,"scenes").Select(D.Map)).SelectMany(s=>C.L(s,"choices").Select(D.Map)).All(c=>C.M(c,"effects").Keys.All(k=>new[]{"npcs","resources","flags"}.Contains(k))&&C.M(C.M(c,"effects"),"flags").Keys.All(k=>!k.StartsWith("mainline_",StringComparison.Ordinal)&&!k.StartsWith("opening_",StringComparison.Ordinal)&&!new[]{"ending","ending_reason","player_departure","manual_cycle","cycle_phase","energy","energy_limit","energy_day","generator_started"}.Contains(k))),"personal story effects and finals cannot rewrite world endings, phase rules or mainline flags");
        var begin=loaded.Perform("story_begin",C.Obj("npc","vera"));
        Check(begin.Ok&&D.S(loaded.LastSceneResult,"id")=="vera_01"&&C.L(loaded.LastSceneResult,"choices").Select(D.Map).Any(c=>D.S(c,"id")=="listen"),"Vera's actual authored scene begins after mainline save reload");
        Check(loaded.SaveGame("tests/artifacts/mainline-opening/story-active.json"),"active authored personal scene saves");
        var resumed=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline-opening/story-resumed");resumed.NewGame();
        Check(resumed.LoadGame("tests/artifacts/mainline-opening/story-active.json")&&D.S(F(resumed),"story_active_vera")=="vera_01","active scene survives a second real reload");
        resumed.State["visitor"]="pavel";StoryBlocked(resumed,"story_begin","гостем");StoryBlocked(resumed,"story_choice","гостем");resumed.State["visitor"]="";
        F(resumed)["mainline_operation_active"]=true;StoryBlocked(resumed,"story_begin","операции");StoryBlocked(resumed,"story_choice","операции");F(resumed)["mainline_operation_active"]=false;
        int minute=D.I(resumed.State,"minute");F(resumed)["cycle_phase"]="night";resumed.State["minute"]=1320;StoryBlocked(resumed,"story_begin","Ночью");StoryBlocked(resumed,"story_choice","Ночью");F(resumed)["cycle_phase"]="morning";resumed.State["minute"]=minute;
        double energy=resumed.Energy;F(resumed)["energy"]=1d;StoryBlocked(resumed,"story_choice","Сил");F(resumed)["energy"]=energy;
        var choice=resumed.Perform("story_choice",C.Obj("npc","vera","choice","listen"));
        Check(choice.Ok&&D.B(F(resumed),"story_done_vera_vera_01")&&D.B(F(resumed),"story_path_vera_care")&&D.S(C.M(C.Npc(resumed.State,"vera"),"current_dialogue"),"topic")=="personal_story","Vera's actual choice commits the personal scene after reload");
        Check(resumed.Energy==energy-2&&progress==Json.Stringify(C.M(resumed.State,"mainline_state"))&&objective!=""&&objective==D.S(F(resumed),"mainline_objective")&&D.S(resumed.State,"ending")=="","personal conversation charges normal energy and preserves the mainline progress and current objective");
        foreach(string action in new[]{"leave","finale_begin"}){string before=Json.Stringify(resumed.State);Check(!resumed.Perform(action).Ok&&before==Json.Stringify(resumed.State),"personal story cannot bypass mainline "+action+" guard");}
    }
    public static int Main()
    {
        var m=Fresh("arrival");
        Check(D.I(m.State,"minute")==1220,"arrival takes place after sunset at 20:20");
        Check(!D.B(F(m),"generator_started")&&!FirstDaysSystem.PowerOn(m.State),"generator awaits the shown inspection and startup");
        string journal=Journal(m);
        foreach(string person in new[]{"Денис","Михаил Савин","Ольга Ершова","Сергей Никитин","Раиса Котова"})Check(journal.Contains(person),"bunker roster names "+person);
        Check(journal.Contains("Вернёмся")&&journal.Contains("автомастерской"),"initial promise remembers the close friend's shared history");
        string before=Json.Stringify(m.State);
        Check(!m.Perform("prologue_reply").Ok&&before==Json.Stringify(m.State),"reply cannot name the bunker before receiving the invitation");
        m.Perform("prologue_tune",C.Obj("value",.64));m.Perform("prologue_signal",C.Obj("seconds",1.5));
        Check(m.Perform("prologue_reply").Ok&&D.B(F(m),"opening_bunker_coordinates_shared"),"portable transceiver sends the bunker landmarks in a real reply");
        Check(Journal(m).Contains("переносной рации")&&Journal(m).Contains("Виктор"),"journal records the receiver of the disclosed location");
        before=Json.Stringify(m.State);Check(!m.Perform("opening_generator_start").Ok&&before==Json.Stringify(m.State),"generator cannot start before water and fuel checks");
        before=Json.Stringify(m.State);Check(!m.Perform("generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"})).Ok&&before==Json.Stringify(m.State),"the regular generator sequence cannot bypass arrival checks");
        Check(m.Perform("opening_check_water").Ok&&D.B(F(m),"opening_water_checked"),"water is inspected explicitly");
        before=Json.Stringify(m.State);Check(!m.Perform("opening_generator_start").Ok&&before==Json.Stringify(m.State),"water alone cannot skip the fuel inspection");
        Check(m.Perform("opening_check_fuel").Ok&&D.B(F(m),"opening_fuel_checked"),"fuel is inspected explicitly");
        var startup=m.Perform("opening_generator_start");
        Check(startup.Ok&&FirstDaysSystem.PowerOn(m.State)&&startup.Message.Contains("Двигатель")&&startup.Message.Contains("лампа"),"startup is shown through the engine and restored lamp");
        var contact=m.Perform("opening_bunker_contact");
        Check(contact.Ok&&D.I(F(m),"opening_bunker_contact_count")==1&&contact.Message.Contains("Денис")&&contact.Message.Contains("безопасность")&&contact.Message.Contains("не проверены"),"first two-way contact honestly reports incomplete safety and route checks");
        before=Json.Stringify(m.State);Check(!m.Perform("opening_bunker_contact").Ok&&before==Json.Stringify(m.State),"the next agreed radio window cannot be invented by repeating the same action");
        F(m)["opening_complete"]=true;m.State["day"]=2;m.State["minute"]=1220;
        contact=m.Perform("opening_bunker_contact");
        Check(contact.Ok&&D.I(F(m),"opening_bunker_contact_count")==2&&contact.Message.Contains("батареи"),"second agreed window explains the limited bunker batteries");
        m.State["day"]=3;m.State["minute"]=1220;
        contact=m.Perform("opening_bunker_contact");
        Check(contact.Ok&&D.B(F(m),"opening_bunker_contact_lost")&&D.I(F(m),"opening_bunker_contact_count")==2&&contact.Message.Contains("дорога назад осталась"),"shown failed attempt keeps physical return available");
        Check(m.SaveGame("tests/artifacts/mainline-opening/contact.json"),"radio history and checks save");
        var restored=Fresh("restored");
        Check(restored.LoadGame("tests/artifacts/mainline-opening/contact.json")&&D.B(F(restored),"opening_bunker_coordinates_shared")&&D.I(F(restored),"opening_bunker_contact_count")==2,"reload preserves promises, checks, and radio windows");
        var dry=Fresh("dry");dry.Perform("opening_check_water");dry.Perform("opening_check_fuel");C.M(dry.State,"resources")["fuel"]=0d;
        before=Json.Stringify(dry.State);Check(!dry.Perform("opening_generator_start").Ok&&before==Json.Stringify(dry.State),"empty tank cannot be bypassed by an old inspection flag");
        var topic=C.L(C.M(C.M(C.M(m.Content,"narrative"),"characters"),"vera"),"topics").Select(D.Map).First(t=>D.S(t,"id")=="bunker");
        Check(D.S(topic,"reply").Contains("раци")&&!D.S(topic,"reply").Contains("приёмника"),"Vera describes transmitting through the portable radio");
        F(m)["mainline_enabled"]=true;
        Check(OpeningSystem.ArrivalAt(m.State,m.Content,C.Obj("id","arrival_pavel_d5","day",5,"minute",1320,"type","visitor","npc","pavel"))==4*1440+1320,"mainline visitor days retain their authored schedule");
        var arrival=Fresh("event-gate");F(arrival)["mainline_enabled"]=true;
        var guest=C.Obj("id","arrival_lev_d1","day",1,"minute",1300,"type","visitor","npc","lev");
        Check(!OpeningSystem.AllowsEvent(arrival.State,guest),"mainline guests wait for the prologue");
        arrival.Perform("opening_arrive");Check(!OpeningSystem.AllowsEvent(arrival.State,guest),"arrival alone cannot skip preparations for the first visitors");
        F(arrival)["opening_prepared"]=true;Check(OpeningSystem.AllowsEvent(arrival.State,guest),"prepared arrival makes the first visitor available");
        PersonalStoriesInManualMainline();
        Console.WriteLine("MainlineOpeningTests: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
