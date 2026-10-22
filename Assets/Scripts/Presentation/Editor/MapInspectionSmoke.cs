#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace AfterTheKnock
{
    public static class MapInspectionSmoke
    {
        static System.Collections.Generic.Dictionary<string,object> M(System.Collections.Generic.Dictionary<string,object> value,string key)=>D.Map(D.Get(value,key));
        static System.Collections.Generic.List<object> L(System.Collections.Generic.Dictionary<string,object> value,string key)=>D.List(D.Get(value,key));
        static object Call(ShelterView v,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(v,args);
        static System.Collections.Generic.Dictionary<string,object> State(ShelterView v)=>(System.Collections.Generic.Dictionary<string,object>)typeof(GameModel).GetMethod("MapInspectionSnapshot").Invoke(v.Model,null);
        static void Need(bool value,string text){if(!value)throw new InvalidOperationException(text);}
        public static void Run()
        {
            GameObject root=null;string save=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Physical map acceptance");var v=root.AddComponent<ShelterView>();Call(v,"Start");v.Model.NewGame();
                v.Model.State["day"]=14;foreach(var resource in M(v.Model.State,"resources").Keys.ToArray())M(v.Model.State,"resources")[resource]=100d;
                foreach(var route in L(M(v.Model.Campaign,"finale"),"routes").Select(D.Map))foreach(var flag in L(M(route,"requirements"),"flags"))M(v.Model.State,"flags")[Convert.ToString(flag)]=true;
                v.Model.State["generator"]=90d;M(v.Model.State,"weather")["danger"]=false;Call(v,"RenderObject","map");
                var actor=typeof(ShelterView).GetField("mapInspectionMechanism",BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(v) as Component;Need(actor!=null,"route map uses an actual folding sheet, clip and draggable marker");
                if(UnityEngine.EventSystems.EventSystem.current==null)typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(),null);
                Need(!(bool)Call(v,"MapPointerMove","first",1f),"clip blocks paper opening");Need((bool)Call(v,"MapPointerMove","clip",1f)&&(bool)Call(v,"MapPointerMove","first",.38f),"real pointer opens clip and partial first fold");Need(!(bool)Call(v,"MapPointerMove","second",1f),"first fold blocks second");
                save=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".runtime","map-smoke-"+Guid.NewGuid().ToString("N")+".json"));Need(v.Model.SaveGame(save),"partial fold saves");Call(v,"CloseModal");UnityEngine.Object.DestroyImmediate(actor.gameObject);Need(v.Model.LoadGame(save),"map reloads");Call(v,"RenderObject","map");Need(Math.Abs(D.F(State(v),"first")-.38)<.03,"partial fold preserved on fresh geometry");
                Need((bool)Call(v,"MapPointerMove","first",1f)&&(bool)Call(v,"MapPointerMove","second",1f),"both actual folds open");Need((bool)Call(v,"MapPointerSelect","boardwalk")&&D.S(State(v),"route")=="boardwalk","dragged marker chooses existing route");
                Need(D.S(v.Model.State,"ending")==""&&v.Model.FinaleSnapshot().Count==0,"marker does not trigger departure");Need((bool)Call(v,"MapPointerSelect","service_hatch")&&D.S(State(v),"route")=="service_hatch","route can be changed physically");
                Need(!(bool)Call(v,"MapPointerMove","first",-1f),"second fold must close first");Need((bool)Call(v,"MapPointerMove","second",-1f)&&!(bool)Call(v,"MapPointerSelect","boardwalk"),"folded map blocks marker");Call(v,"CloseModal");
                Debug.Log("MAP_INSPECTION_SMOKE_OK: real clip and two folds, sequential gates, partial fresh reload, marker route choice without departure, reverse folds");UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);if(save!=null)foreach(string suffix in new[]{"",".bak"})if(File.Exists(save+suffix))File.Delete(save+suffix);}
        }
    }
}
#endif
