#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class StoryEvolutionSmoke
    {
        static System.Collections.Generic.Dictionary<string,object> Map(System.Collections.Generic.Dictionary<string,object> value,string key)=>D.Map(D.Get(value,key));
        static System.Collections.Generic.List<object> List(System.Collections.Generic.Dictionary<string,object> value,string key)=>D.List(D.Get(value,key));
        static int Now(System.Collections.Generic.Dictionary<string,object> state)=>(D.I(state,"day",1)-1)*1440+D.I(state,"minute",480);
        const BindingFlags Instance=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        static object Call(ShelterView view,string method,params object[] args)=>typeof(ShelterView).GetMethods(Instance).Single(x=>x.Name==method&&x.GetParameters().Length==args.Length).Invoke(view,args);
        static void Need(bool value,string text){if(!value)throw new Exception("STORY_EVOLUTION_SMOKE_FAIL: "+text);}
        static void Click(GameObject root,string name){var b=root.GetComponentsInChildren<Button>().SingleOrDefault(x=>x.name==name);Need(b!=null&&b.interactable,"actual choice available: "+name);b.onClick.Invoke();Canvas.ForceUpdateCanvases();}
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Story evolution acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");
                var model=new GameModel(GameContent.Load(Application.streamingAssetsPath),Path.Combine(Directory.GetCurrentDirectory(),".runtime","story-smoke",Guid.NewGuid().ToString("N")));model.NewGame();MainlineSystem.Begin(model.State,model.Content);Map(model.State,"flags")["opening_prologue_finished"]=true;
                typeof(ShelterView).GetProperty("Model").GetSetMethod(true).Invoke(view,new object[]{model});view.BeginGame();MainlinePresentationFixture.Work(model,"dated_evidence");
                var point=view.World.Points["radio"];view.World.Eye.transform.position=point.transform.position+Vector3.back*.8f;Physics.SyncTransforms();
                var stage=model.MainlineSnapshot();var option=List(stage,"actions").Select(D.Map).First(x=>D.S(x,"id")=="compare_dated_evidence");Need(view.TryOpenStoryEvolution(stage,option,"radio"),"source desk replaces automatic matching");
                Need(!root.GetComponentsInChildren<Button>().Single(x=>x.name=="Physical mainline finish").interactable,"unread evidence cannot commit");
                string[] ids={"journal","order","report","reply"};
                for(int i=0;i<ids.Length;i++){Click(root,"Story read: "+ids[i]);Need(root.GetComponentsInChildren<Text>().Any(x=>x.text.Contains("День "+(i==0?2:i==1?5:i==2?6:7))),"source date shown inside the actual fragment");Click(root,"Story place: "+ids[i]+":"+i);}
                Click(root,"Story conclusion: forged");Need(!root.GetComponentsInChildren<Button>().Single(x=>x.name=="Physical mainline finish").interactable,"wrong conclusion stays recoverable");
                Click(root,"Story conclusion: old_and_known");Need(root.GetComponentsInChildren<Button>().Single(x=>x.name=="Physical mainline finish").interactable,"limited proof enables authored commitment");
                Click(root,"Physical mainline finish");Need(D.S(Map(model.State,"mainline_state"),"stage")=="host_admission","actual UI reaches the canonical confession");
                Call(view,"CloseModal",true);model.NewGame();MainlineSystem.Begin(model.State,model.Content);Map(model.State,"flags")["opening_prologue_finished"]=true;MainlinePresentationFixture.Work(model,"mark_departure");model.State["day"]=6;
                var entry=List(Map(model.Content,"house_memory"),"entries").Select(D.Map).First(x=>D.S(x,"id")=="mark_small_help");foreach(var flag in List(entry,"requires"))Map(model.State,"flags")[Convert.ToString(flag)]=true;Map(model.State,"flags")["mainline_mark_dead"]=false;
                string room=D.S(Map(Map(model.State,"npcs"),"mark"),"location");Call(view,"OpenRoom",room);Canvas.ForceUpdateCanvases();Click(root,"House memory overview: "+room);Click(root,"House entry: mark_small_help");
                int before=Now(model.State);Click(root,"House choice: mark_small_help:carry");Need(D.B(Map(model.State,"flags"),"house_memory_mark_helped")&&Now(model.State)==before+1,"optional human scene commits visible minute and memory");
                Debug.Log("STORY_EVOLUTION_SMOKE_OK: actual source fragments, chronology choices, recoverable false claim, canonical commit and room memory UI");
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);return;}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
            EditorApplication.Exit(0);
        }
    }
}
#endif

