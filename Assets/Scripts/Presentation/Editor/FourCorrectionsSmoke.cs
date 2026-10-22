#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class FourCorrectionsSmoke
    {
        static int checks;
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static void Need(bool value,string message){checks++;if(!value)throw new InvalidOperationException("FOUR_CORRECTIONS_FAIL: "+message);}
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(Private).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static GameObject Modal(ShelterView view)=>(GameObject)typeof(ShelterView).GetField("modalUI",Private).GetValue(view);
        public static void Run()
        {
            PersonalWatchSmoke.Run();
            var preferences=GamePreferences.Capture();float volume=AudioListener.volume;bool paused=AudioListener.pause;GameObject root=null;checks=0;
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;PlayerPrefs.SetFloat("volume_master",0);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Four corrections headless verification");
                var view=root.AddComponent<ShelterView>();Call(view,"Start");Call(view,"PrepareAuthoredPrologue");
                Need(view.Model.StoryProgressionEnabled,"normal new-game entry uses story progression");
                foreach(int day in new[]{1,2})
                {
                    view.Model.State["day"]=day;
                    foreach(var chapter in MechanicGuideSystem.Chapters)
                    {
                        Call(view,"ShowMechanicGuide",chapter.Id,null);
                        string text=string.Join("\n",Modal(view).GetComponentsInChildren<Text>(true).Select(t=>t.text));
                        Need(!Regex.IsMatch(text,@"минут|\b\d{1,2}:\d\d\b",RegexOptions.IgnoreCase),"actual guide has no obsolete clock/duration promises: day "+day+" "+chapter.Id+" "+text);
                        var expected=MechanicGuideSystem.Chapter(view.Model.State,chapter.Id);
                        Need(text.Contains(expected.Steps)&&text.Contains(expected.Result),"actual guide renders state-aware rules: "+chapter.Id);
                        Modal(view).GetComponentsInChildren<Button>(true).Single(b=>b.name=="Guide close").onClick.Invoke();
                        Need(D.B(D.Map(D.Get(view.Model.State,"flags")),"guide_read_"+chapter.Id),"actual close button records introduction: "+chapter.Id);
                    }
                }
                Debug.Log("FOUR_CORRECTIONS_SMOKE_OK: "+checks+" checks; all actual handbook chapters and personal-watch Button.onClick; muted, no graphics");
            }
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);GamePreferences.Restore(preferences);AudioListener.volume=volume;AudioListener.pause=paused;}
        }
    }
}
#endif
