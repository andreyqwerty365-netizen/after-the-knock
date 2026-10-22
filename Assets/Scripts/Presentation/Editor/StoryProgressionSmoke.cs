#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class StoryProgressionSmoke
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static int checks;
        static Dictionary<string,object> Obj(params object[] pairs){var result=new Dictionary<string,object>();for(int i=0;i<pairs.Length;i+=2)result[(string)pairs[i]]=pairs[i+1];return result;}
        static void Need(bool value,string message){checks++;if(!value)throw new InvalidOperationException("STORY_PROGRESSION_UI_FAIL: "+message);}
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(Private).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static object Field(ShelterView view,string name)=>typeof(ShelterView).GetField(name,Private).GetValue(view);
        static GameObject Modal(ShelterView view)=>(GameObject)Field(view,"modalUI");
        static string Texts(ShelterView view)=>string.Join("\n",Modal(view).GetComponentsInChildren<Text>(true).Select(t=>t.text));
        static void NoMinutes(ShelterView view,string where)=>Need(!Regex.IsMatch(Texts(view),@"\b\d+\s*мин|\b\d{1,2}:\d\d\b"),where+" has no clock or duration prices: "+Texts(view));
        static void Household(ShelterView view)
        {
            // Independent household fixture; real assignment and transition controls.
            var model=view.Model;var state=model.State;var flags=D.Map(D.Get(state,"flags"));
            state["day"]=2;state["minute"]=980;state["visitor"]="";state["pending_event"]=Obj();state["tasks"]=new List<object>();
            flags["cycle_phase"]="evening";flags["opening_complete"]=true;flags["opening_prologue_finished"]=true;flags["opening_visitor_resolved"]=true;flags["first_morning_observed"]=true;flags["cinematic_day_2"]=true;
            var vera=D.Map(D.Get(D.Map(D.Get(state,"npcs")),"vera"));vera["status"]="resident";vera["location"]="kitchen";vera["current_task"]="";vera["health"]=100d;vera["fatigue"]=10d;vera["trust"]=70d;vera["hunger"]=70d;
            var stock=D.Map(D.Get(state,"resources"));stock["food"]=20d;stock["water"]=20d;
            view.BeginGame();view.OpenRoom("kitchen");var stage=view.GetComponentInChildren<RoomStage>();
            string before=Json.Stringify(state);stage.ObjectTarget("Печь").Click();Need(Json.Stringify(state)==before,"stove inspection is free");NoMinutes(view,"stove");
            var cook=Modal(view).GetComponentsInChildren<Button>(true).Single(b=>b.name=="Room assignment: cook:vera");
            Need(cook.IsInteractable()&&cook.GetComponentInChildren<Text>().text.Contains("переход"),"real cooking control promises completion at transition");
            double food=D.F(stock,"food"),water=D.F(stock,"water"),hunger=D.F(vera,"hunger"),energy=model.Energy;int day=D.I(state,"day"),minute=D.I(state,"minute");
            cook.onClick.Invoke();Need(D.List(D.Get(state,"tasks")).Count==1&&D.S(vera,"current_task")=="cook","real stove button creates cooking task");
            Need(D.F(stock,"food")==food-1&&D.F(stock,"water")==water-1,"cooking charges actual recipe once");
            Need(D.I(state,"day")==day&&D.I(state,"minute")==minute,"assignment does not advance story calendar");
            stage.ObjectTarget("Печь").Click();NoMinutes(view,"busy cooking status");Need(Texts(view).Contains("Завершится при следующем переходе"),"busy task states its completion boundary");
            view.OpenMainlinePlan();NoMinutes(view,"plan");
            var transition=Modal(view).GetComponentsInChildren<Button>(true).Single(b=>b.name=="Story progression advance");Need(transition.IsInteractable(),"actual plan allows finishing the resident task");transition.onClick.Invoke();
            Need(D.List(D.Get(state,"tasks")).Count==0&&D.S(vera,"current_task")==""&&D.B(flags,"warm_meal")&&D.F(vera,"hunger")<hunger,"actual transition completes meal and frees cook");
            Need(D.I(state,"day")==day&&D.I(state,"minute")==minute&&model.Energy<=energy,"household completion cannot farm a new morning or energy");
            Need(D.F(stock,"food")==food-1&&D.F(stock,"water")==water-1,"task completion neither duplicates recipe cost nor creates stock");
            // The prayer-book control must describe a task-only boundary honestly.
            Need(model.Perform("assign",Obj("npc","vera","task","cook","room","kitchen")).Ok,"second real cooking assignment for prayer control");
            Need(model.Perform("story_prayer_begin",Obj("source","prayer_book")).Ok,"begin actual evening reading");
            for(int page=0;page<3;page++)Need(model.Perform("story_prayer_page",Obj("page",page)).Ok,"read actual prayer page "+page);
            Need(model.Perform("story_prayer_finish").Ok,"finish actual reading");
            Call(view,"OpenStoryPrayer");var prayer=Modal(view).GetComponentsInChildren<Button>(true).Single(b=>b.name=="Story prayer confirm night");
            Need(prayer.GetComponentInChildren<Text>().text=="Завершить поручения","prayer button describes pending chores instead of promising night");
            energy=model.Energy;prayer.onClick.Invoke();
            Need(D.List(D.Get(state,"tasks")).Count==0&&model.Phase()=="Вечер"&&D.I(state,"day")==day&&D.I(state,"minute")==minute&&model.Energy==energy,"one real prayer button click finishes chores without implicit phase or energy change");
            Need(!((Text)Field(view,"noticeText")).text.Contains("прерван"),"successful chores do not claim an interruption");
            view.OpenHouseInvestigation();NoMinutes(view,"story house investigation");
            Need(Texts(view).Contains("следующей части суток"),"investigation explains the actual story boundary");
            Call(view,"RenderObject","clock");NoMinutes(view,"clock progression view");Need(Modal(view).GetComponentsInChildren<Button>(true).Any(b=>b.name=="Story progression advance"),"clock uses the same story transition");
            Call(view,"OpenAlarmClock");NoMinutes(view,"bedside clock");
            var time=(Text)Field(view,"timeText");Need(!Regex.IsMatch(time.text,@"\d{1,2}:\d\d"),"HUD has phase, not minutes");
            // Prepare the real power switch and record mechanism, then commit via its UI.
            flags["generator_started"]=true;flags["generator_failed"]=false;state["generator"]=80d;stock["fuel"]=10d;
            Need(model.Perform("main_breaker_move",Obj("source","main_breaker","part","cover","value",1d)).Ok,"record fixture opens physical switch cover");
            Need(model.Perform("main_breaker_move",Obj("source","main_breaker","part","lever","value",1d)).Ok,"record fixture connects actual power switch");
            Call(view,"OpenRecordPlayer","music");NoMinutes(view,"record player");
            foreach(string part in new[]{"disc","power","arm","needle"})Need(model.Perform("record_player_move",Obj("source","record_player","part",part,"value",1d)).Ok,"record mechanism prepares "+part);
            Call(view,"SyncRecordPlayer");Call(view,"RefreshRecordHint");
            var rest=Modal(view).GetComponentsInChildren<Button>(true).Single(b=>b.name=="Story record rest");
            Need(rest.IsInteractable()&&rest.GetComponentInChildren<Text>().text.Contains("1 энергии"),"music rest button shows its actual energy price");
            state["sanity"]=60d;energy=model.Energy;rest.onClick.Invoke();
            Need(model.Energy==energy-1&&D.F(state,"sanity")==66&&D.I(state,"minute")==minute,"real music confirmation spends energy, grants calm and keeps story phase");
            Need(!Texts(view).Contains("прерван")&&!Texts(view).Contains("0 мин"),"completed music rest is not falsely reported interrupted at zero minutes");NoMinutes(view,"completed record rest");
        }
        static void Migration(ShelterView view)
        {
            var model=view.Model;model.NewGame();Need(model.Perform("opening_start",Obj("manual_cycle",true)).Ok,"legacy manual opening created");Need(model.Perform("mainline_start").Ok,"legacy story created");
            var flags=D.Map(D.Get(model.State,"flags"));flags["opening_prologue_finished"]=true;flags["mainline_contract_signed"]=true;
            D.Map(D.Get(model.State,"resources"))["medicine"]=7d;
            Need(!model.StoryProgressionEnabled&&model.SaveSlot(1),"old story saved through actual slot API");
            Call(view,"OpenSaveSlots",false);var load=Modal(view).GetComponentsInChildren<Button>(true).First(b=>b.GetComponentInChildren<Text>().text.StartsWith("Слот 1 ·"));load.onClick.Invoke();
            Need(model.StoryProgressionEnabled&&D.B(D.Map(D.Get(model.State,"flags")),"mainline_contract_signed")&&D.F(D.Map(D.Get(model.State,"resources")),"medicine")==7,"actual slot button migrates without losing decisions or stock");
            model.NewGame();model.Perform("opening_start",Obj("manual_cycle",true));model.Perform("mainline_start");flags=D.Map(D.Get(model.State,"flags"));flags["opening_prologue_finished"]=true;flags["retained_test_decision"]=true;Need(model.SaveGame(),"legacy file saved in isolated profile");Call(view,"LoadLegacySave");
            Need(model.StoryProgressionEnabled&&D.B(D.Map(D.Get(model.State,"flags")),"retained_test_decision"),"legacy continuation migrates through its actual handler");
        }
        public static void Run()
        {
            GameObject root=null;bool success=false;checks=0;float previous=AudioListener.volume;AudioListener.volume=0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Story progression headless acceptance");var view=root.AddComponent<ShelterView>();typeof(ShelterView).GetMethod("Start",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);
                Call(view,"PrepareAuthoredPrologue");Need(view.Model.StoryProgressionEnabled,"ordinary authored new-game entry enables story progression");
                Need(StoryAlarmSystem.Enabled(view.Model.State)&&StoryHatchSystem.Enabled(view.Model.State)&&StoryPrayerSystem.Enabled(view.Model.State),"normal physical story features remain enabled");
                Call(view,"OpenFirstDaysPlan");NoMinutes(view,"ordinary opening plan");
                var line=D.Map(D.Get(view.Model.State,"mainline_state"));string original=D.S(line,"stage");line["stage"]="pavel_useful";Need(((string)Call(view,"QuotedActionLabel",Obj("id","check_supplies"),"mainline_action")).Contains("1 энергии"),"authored work quote shows actual option energy");line["stage"]=original;
                Household(view);Migration(view);success=true;Debug.Log("STORY_PROGRESSION_UI_OK: "+checks+" checks; actual new game, cooking, plan transition, phase HUD and both save continuation handlers; muted isolated profile");
            }
            catch(Exception error){Debug.LogException(error);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);AudioListener.volume=previous;}
            EditorApplication.Exit(success?0:1);
        }
    }
}
#endif

