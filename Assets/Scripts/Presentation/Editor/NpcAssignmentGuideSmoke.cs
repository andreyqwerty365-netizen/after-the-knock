#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock {
 public static class NpcAssignmentGuideSmoke {
  static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException("NPC_GUIDE_FAIL: "+message);}
  static object Call(ShelterView view,string method,params object[] args)=>typeof(ShelterView).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,args);
  static Transform Modal(ShelterView view)=>((GameObject)typeof(ShelterView).GetField("modalUI",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view)).transform;
  static Button Named(ShelterView view,string name)=>Modal(view).GetComponentsInChildren<Button>(true).SingleOrDefault(b=>b.name==name);
  public static void Run(){GameObject root=null;bool success=false;float previousVolume=AudioListener.volume;AudioListener.volume=0;try{
   EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("NPC guide acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");
   string profile=(string)typeof(GameModel).GetField("saveDirectory",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view.Model);
   Need(!string.Equals(System.IO.Path.GetFullPath(profile),System.IO.Path.GetFullPath(Application.persistentDataPath),StringComparison.OrdinalIgnoreCase),"Editor acceptance must use an isolated save profile before any gameplay action");view.BeginGame();
   var flags=D.Map(D.Get(view.Model.State,"flags"));flags["opening_profile"]=true;flags["opening_complete"]=true;flags.Remove("guide_read_cooking");view.OpenRoom("kitchen");Call(view,"OpenStove");
   Need(Named(view,"Guide close")==null&&Named(view,"Room assignment: cook:vera")!=null,"cooking opens its assignee choices without a forced handbook");Need(!D.B(flags,"guide_read_cooking"),"opening the action does not mark optional instructions read");
   Call(view,"ShowMechanicGuide","cooking",new Action(()=>{Call(view,"OpenStove");}));Need(Named(view,"Guide close")!=null,"the cooking chapter remains available on request");Named(view,"Guide close").onClick.Invoke();
   Need(D.B(flags,"guide_read_cooking"),"acknowledgement records actual reading");Need(Named(view,"Room assignment: cook:vera")!=null,"the optional chapter returns to the same assignee choices");
   MechanicGuideSystem.Read(view.Model.State,"rest");view.OpenRoom("kitchen");Call(view,"OpenNarrativeAssignments","vera");var rest=Named(view,"Resident assignment: rest");Need(rest!=null,"rest is listed in assignments section");rest.onClick.Invoke();
   Need(Named(view,"Confirm resident assignment: vera:rest")!=null,"remote assignment preserves chosen Vera and rest");Named(view,"Confirm resident assignment: vera:rest").onClick.Invoke();
   Need(D.List(D.Get(view.Model.State,"tasks")).Select(D.Map).Any(t=>D.S(t,"npc")=="vera"&&D.S(t,"task")=="rest"&&D.S(t,"room")=="bedroom"),"Vera really rests in bedroom without reselecting her");
   Debug.Log("NPC_ASSIGNMENT_GUIDE_RUNTIME_OK");success=true;
  }catch(Exception ex){Debug.LogException(ex);}finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);AudioListener.volume=previousVolume;}EditorApplication.Exit(success?0:1);}
 }
}
#endif
