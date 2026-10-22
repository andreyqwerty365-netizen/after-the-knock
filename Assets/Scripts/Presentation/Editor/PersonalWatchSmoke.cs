#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class PersonalWatchSmoke
    {
        static int checks,failures;
        static void Need(bool value,string text){checks++;if(!value){failures++;Debug.LogError("PERSONAL_WATCH_FAIL: "+text);}}
        static object Call(object target,string name,params object[] args)=>target.GetType().GetMethods(BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(target,args);
        static Dictionary<string,object> P(string json)=>D.Map(Json.Parse(json));
        public static void Run()
        {
            var preferences=GamePreferences.Capture();float volume=AudioListener.volume;bool paused=AudioListener.pause;GameObject root=null;
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;PlayerPrefs.SetFloat("volume_master",0);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Personal watch verification");var view=root.AddComponent<ShelterView>();Call(view,"Start");
                string directory=Path.Combine(Directory.GetCurrentDirectory(),".runtime/personal-watch-20261018/ui",Guid.NewGuid().ToString("N"));
                var model=new GameModel(GameContent.Load(Application.streamingAssetsPath),directory);model.NewGame();
                TimeCycleSystem.Begin(model.State,model.Content);StoryProgressionSystem.Enable(model.State,model.Content);
                model.State["day"]=2;model.State["minute"]=1200;D.Map(D.Get(model.State,"flags"))["cycle_phase"]="night";
                model.Content["events"]=new List<object>();Need(model.Perform("assign",P("{\"npc\":\"vera\",\"task\":\"watch\",\"room\":\"bedroom\"}")).Ok,"NPC watch is genuinely assigned first");
                typeof(ShelterView).GetProperty("Model").GetSetMethod(true).Invoke(view,new object[]{model});view.BeginGame();
                typeof(ShelterView).GetField("currentRoomId",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(view,"bedroom");
                Call(view,"OpenRoomTask","watch","bedroom");Canvas.ForceUpdateCanvases();
                var button=root.GetComponentsInChildren<Button>(true).SingleOrDefault(b=>b.name=="Take personal watch");
                Need(button!=null&&button.interactable,"room offers the real personal-watch button");
                int minute=D.I(model.State,"minute");double energy=model.Energy;double fatigue=D.F(model.Entities().Single(n=>D.S(n,"entity_id")=="vera"),"fatigue");
                if(button!=null)button.onClick.Invoke();
                Need(model.PlayerWatch,"actual Button.onClick assigns the personal shift in Core");
                Need(!((List<object>)D.Get(model.State,"tasks")).Select(D.Map).Any(t=>D.S(t,"task")=="watch"),"actual click removes the NPC shift");
                Need(D.S(model.Entities().Single(n=>D.S(n,"entity_id")=="vera"),"current_task")==""&&D.F(model.Entities().Single(n=>D.S(n,"entity_id")=="vera"),"fatigue")==fatigue,"actual click releases the guard without fatigue");
                Need(D.I(model.State,"minute")==minute&&model.Energy==energy,"actual click keeps the current time and energy");
                Call(view,"OpenRoomTask","watch","bedroom");
                Need(root.GetComponentsInChildren<Text>(true).Any(t=>t.text.Contains("Эту смену держу я")),"reopening confirms the current personal shift");
                var latest=model.SlotSnapshot(true).Select(D.Map).Single(s=>D.B(s,"latest"));
                var loaded=new GameModel(GameContent.Load(Application.streamingAssetsPath),directory);Need(loaded.LoadAutoSlot(D.I(latest,"slot"))&&loaded.PlayerWatch,"click reaches the normal autosave path");
                Debug.Log("PERSONAL_WATCH_SMOKE_OK: "+checks+" checks, "+failures+" failures");
                if(failures>0)throw new Exception("Personal watch failures: "+failures);
            }
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);GamePreferences.Restore(preferences);AudioListener.volume=volume;AudioListener.pause=paused;}
        }
    }
}
#endif
