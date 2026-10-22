using System;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;

public static class OpeningWatchHintRegressionTests
{
    static int checks,failures;
    const string Artifacts="tests/artifacts/gameplay-fixes-20261011/sleep";
    static void Check(bool condition,string label){checks++;if(!condition){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static void Act(GameModel m,string action,Dictionary<string,object> payload=null)
    {var result=m.Perform(action,payload);Check(result.Ok,action+": "+result.Message);}
    static GameModel RepairedNight(string watch)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),Artifacts+"/"+watch);m.NewGame();
        Act(m,"opening_start");Act(m,"opening_check_water");Act(m,"opening_check_fuel");
        Act(m,"opening_generator_start");Act(m,"opening_bunker_contact");Act(m,"opening_arrive");
        TimeCycleSystem.Begin(m.State,m.Content);
        Act(m,"conversation_question",C.Obj("npc","vera","topic","sit"));
        Act(m,"conversation_question",C.Obj("npc","vera","topic","plan"));
        Act(m,"radio");Act(m,"window");Act(m,"window_close",C.Obj("view","window"));
        Act(m,"window_close",C.Obj("view","neighbor"));Act(m,"ration",C.Obj("mode","economy"));
        Act(m,"opening_prepare",C.Obj("watch",watch));Act(m,"read_book");
        Check(D.S(m.State,"visitor")=="lev","first real knock is Lev for "+watch);Act(m,"door_admit");
        Check(D.S(m.State,"visitor")=="nina","Nina follows Lev for "+watch);Act(m,"door_admit");
        Act(m,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));
        Check(OpeningSystem.NextStep(m.State)=="night_rest","night_rest after the actual guest and repair flow for "+watch);
        return m;
    }
    public static int Main()
    {
        var player=RepairedNight("player");var vera=RepairedNight("vera");
        string goal=OpeningSystem.Goal(player.State);
        Check(goal.Contains("Дежурство на мне")&&goal.Contains("без присмотра"),"player night_rest explains that sleep gives up the chosen personal watch");
        Check(goal.Contains("прерв")&&goal.Contains("пайк"),"player sleep advice names the interrupted watch and risk to food");
        Check(goal!=OpeningSystem.Goal(vera.State),"personal and companion night watch have distinct sleep advice");
        string before=Json.Stringify(player.State),warning=OpeningSystem.SleepWatchWarning(player.State);
        Check(warning.Contains("без присмотра")&&goal.Contains(warning),"goal uses the shared warning shown by the sleep choice");
        Check(Json.Stringify(player.State)==before,"reading sleep advice never changes the selected watch or advances time");
        Check(OpeningSystem.SleepWatchWarning(vera.State)=="","a real companion watch allows normal sleep advice");
        Act(player,"assign",C.Obj("npc","vera","task","watch","room","bedroom"));
        F(player)["opening_player_watch"]=true;
        Check(OpeningSystem.SleepWatchWarning(player.State)=="","a real guard suppresses the warning even if the personal-plan flag is stale");
        Act(player,"opening_prepare",C.Obj("watch","player"));
        Check(OpeningSystem.SleepWatchWarning(player.State)==warning,"returning to a personal watch restores its warning");
        string save=Artifacts+"/personal-watch-save.json";
        Check(player.SaveGame(save),"personal watch before sleep saves");
        var loaded=new GameModel(GameContent.Load("Assets/StreamingAssets"),Artifacts+"/loaded");
        Check(loaded.LoadGame(save)&&OpeningSystem.SleepWatchWarning(loaded.State)==warning,"loading retains the personal-watch warning");
        double playerFood=D.F(C.M(player.State,"resources"),"food"),veraFood=D.F(C.M(vera.State,"resources"),"food");
        Act(player,"sleep_until",C.Obj("target","morning"));Act(vera,"sleep_until",C.Obj("target","morning"));
        Check(player.Phase()=="Утро"&&vera.Phase()=="Утро","sleep still reaches the morning anchor with either plan");
        Check(D.B(F(player),"night_theft")&&!D.B(F(vera),"night_theft"),"unguarded sleep still risks theft while a real watch protects supplies");
        Check(Math.Abs((playerFood-D.F(C.M(player.State,"resources"),"food"))-(veraFood-D.F(C.M(vera.State,"resources"),"food"))-2)<.001,"personal sleep retains the existing two-food theft difference");
        Check(OpeningSystem.SleepWatchWarning(player.State)=="","the first-night warning ends after morning");
        Console.WriteLine("OpeningWatchHintRegression: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
