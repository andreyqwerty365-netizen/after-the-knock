#if UNITY_EDITOR
using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Reflection;
using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class FiveCorrectionsSmoke
    {
        static int checks,failures;const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static Dictionary<string,object> P(params object[] pairs){var p=new Dictionary<string,object>();for(int i=0;i<pairs.Length;i+=2)p[(string)pairs[i]]=pairs[i+1];return p;}
        static void Need(bool value,string message){checks++;if(!value){failures++;Debug.LogError("FIVE_CORRECTIONS_FAIL: "+message);}}
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(Private).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static object Field(ShelterView view,string name)=>typeof(ShelterView).GetField(name,Private).GetValue(view);
        static Dictionary<string,object> F(GameModel m)=>D.Map(D.Get(m.State,"flags"));
        static GameObject Modal(ShelterView view)=>(GameObject)Field(view,"modalUI");
        static string Texts(ShelterView view)=>string.Join("\n",Modal(view).GetComponentsInChildren<Text>(true).Select(t=>t.text));
        static GameModel Fixture(ShelterView view)
        {
            var model=new GameModel(GameContent.Load(Application.streamingAssetsPath),Path.Combine(Directory.GetCurrentDirectory(),".runtime/player-fixes-five-20261018/ui",Guid.NewGuid().ToString("N")));model.NewGame();
            Need(model.Perform("opening_start",P("manual_cycle",true,"story_progression",true)).Ok,"story opening starts");Need(model.Perform("mainline_start").Ok,"mainline starts");
            model.State["day"]=2;model.State["minute"]=980;model.State["visitor"]="";model.State["pending_event"]=P();
            var flags=F(model);flags["opening_complete"]=true;flags["opening_prologue_finished"]=true;flags["cycle_phase"]="evening";flags["first_morning_observed"]=true;flags["cinematic_day_2"]=true;flags["energy"]=8d;
            D.Map(D.Get(model.State,"mainline_state"))["stage"]="upper_route";model.Content["events"]=new List<object>();
            typeof(ShelterView).GetProperty("Model").GetSetMethod(true).Invoke(view,new object[]{model});view.BeginGame();return model;
        }
        static void Prices(ShelterView view)
        {
            var model=Fixture(view);Call(view,"OpenRiskForecast","echo");
            var button=Modal(view).GetComponentsInChildren<Button>(true).Single(b=>b.GetComponentInChildren<Text>().text.StartsWith("Провести проверку"));
            Need(button.GetComponentInChildren<Text>().text.Contains("1 энергии"),"risk confirmation discloses actual energy price");
            double energy=model.Energy,sanity=D.F(model.State,"sanity"),pressure=D.F(D.Map(D.Get(model.State,"horror_state")),"pressure");int now=D.I(model.State,"minute");
            button.onClick.Invoke();Need(model.Energy==energy-1&&D.F(model.State,"sanity")==sanity-2&&D.F(D.Map(D.Get(model.State,"horror_state")),"pressure")==Math.Min(75,pressure+5),"actual risk button retains its cost and consequences");
            Need(D.I(model.State,"minute")==now&&model.Phase()=="Вечер","risk never restores minute advancement");
            Call(view,"OpenAuthoredInvestigation","generator");
            var observe=Modal(view).GetComponentsInChildren<Button>(true).Single(b=>b.GetComponentInChildren<Text>().text.StartsWith("Осмотреть признаки"));observe.onClick.Invoke();
            button=Modal(view).GetComponentsInChildren<Button>(true).Single(b=>b.GetComponentInChildren<Text>().text.StartsWith("Выполнить проверку"));
            Need(button.GetComponentInChildren<Text>().text.Contains("1 энергии"),"physical investigation confirmation discloses actual price");energy=model.Energy;
            button.onClick.Invoke();Need(model.Energy==energy-1&&D.B(model.InvestigationSnapshot("generator"),"probed")&&D.I(model.State,"minute")==now,"real investigation button commits existing effect and energy cost without minutes");
        }
        static void LateNarrative(ShelterView view)
        {
            var model=Fixture(view);model.State["day"]=14;model.State["minute"]=480;F(model)["cycle_phase"]="morning";
            D.Map(D.Get(model.State,"mainline_state"))["stage"]="rescue_departure";
            Need(!(bool)Call(view,"MorningCinematic",13),"mainline day14 before rescue does not announce an unavailable exit choice");
            if((bool)Field(view,"cinematicActive"))Call(view,"FinishCinematicCard");
            model.State["day"]=15;D.Map(D.Get(model.State,"mainline_state"))["stage"]="morning_recovery";
            Need(D.S(model.MainlineSnapshot(),"title")=="Утро после возвращения","active late chapter uses the rescue event rather than a fixed calendar date");
            bool shown=(bool)Call(view,"MorningCinematic",15);Need(shown,"first morning after a delayed rescue has its own narration");
            if(shown)
            {
                string text=(string)Field(view,"cinematicFullText");Need(!text.Contains("выбрать путь")&&text.Contains("вернулись")&&text.Contains("ранен"),"rescue narration matches actual care objective");
                Call(view,"FinishCinematicCard");Need(!(bool)Call(view,"MorningCinematic",15),"completed rescue narration cannot repeat in the same morning");
                string path=Path.GetFullPath(".runtime/player-fixes-five-20261018/ui/cinematic.save.json");Need(model.SaveGame(path)&&model.LoadGame(path),"story narration state roundtrips through normal save validation");
                Need(!(bool)Call(view,"MorningCinematic",15),"save reload does not replay completed rescue narration");
            }
            model=Fixture(view);model.State["day"]=14;model.State["minute"]=480;F(model)["cycle_phase"]="morning";F(model)["cinematic_day_14"]=true;
            D.Map(D.Get(model.State,"mainline_state"))["stage"]="morning_recovery";
            shown=(bool)Call(view,"MorningCinematic",14);Need(shown,"old day14 cinematic flag does not suppress the corrected event narration");if(shown)Call(view,"FinishCinematicCard");
            model=Fixture(view);F(model)["mainline_enabled"]=false;F(model)["story_progression"]=false;model.State["day"]=14;model.State["minute"]=480;
            shown=(bool)Call(view,"MorningCinematic",13);Need(shown&&((string)Field(view,"cinematicFullText")).Contains("выбрать путь"),"legacy exit campaign retains its existing narration");if(shown)Call(view,"FinishCinematicCard");
        }
        public static void Run()
        {
            checks=failures=0;var preferences=GamePreferences.Capture();float volume=AudioListener.volume;bool paused=AudioListener.pause;GameObject root=null;
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;PlayerPrefs.SetFloat("volume_master",0);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Five corrections headless acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");Prices(view);LateNarrative(view);
                if(failures>0)throw new InvalidOperationException("Five corrections: "+checks+" checks; "+failures+" failures");
                Debug.Log("FIVE_CORRECTIONS_SMOKE_OK: "+checks+" checks; actual price buttons and story-event cinematics, save/load, legacy; muted without graphics");
            }
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);GamePreferences.Restore(preferences);AudioListener.volume=volume;AudioListener.pause=paused;}
        }
    }
}
#endif
