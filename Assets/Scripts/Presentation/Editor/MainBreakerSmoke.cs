#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class MainBreakerSmoke
    {
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var root=new GameObject("Main breaker acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");Call(view,"PrepareAuthoredPrologue");Call(view,"ShowPrologueScene",3);
                if(UnityEngine.EventSystems.EventSystem.current==null)typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(),null);
                var box=view.World.MainBreaker;Need(box!=null&&box.Cover!=null&&box.Lever!=null&&box.Surfaces.Count>0,"separate metal cover and rigid lever installed");
                Need(root.GetComponent<ProtagonistVoicePlayer>().ActiveClipId=="","changed arrival does not play an obsolete narration");
                Need(box.Surfaces.OfType<MeshCollider>().All(c=>c.sharedMesh.isReadable),"original cover CPU geometry works in Player");
                Need(root.GetComponentsInChildren<MainBreakerPartInput>().Length==2&&!root.GetComponentsInChildren<UnityEngine.UI.Button>().Any(b=>b.name=="Prologue arrival switch"),"new arrival uses two physical controls");
                Need(!(bool)Call(view,"BreakerPointerMove","lever",1f),"closed cover physically occludes lever");
                foreach(var pair in new[]{("cover",.46f),("cover",1f),("lever",.4f),("lever",1f)})Need((bool)Call(view,"BreakerPointerMove",pair.Item1,pair.Item2),"pointer reaches "+pair.Item1);
                Need(FirstDaysSystem.PowerOn(view.Model.State)&&D.B(view.Model.MainBreakerSnapshot(),"first_on"),"full lever supplies first power");
                Need((bool)Call(view,"BreakerPointerMove","lever",-1f),"lever disconnects before entry");
                Need(!root.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Prologue continue").interactable,"entry waits for actual connection");
                Call(view,"SkipAuthoredPrologue");Need(view.MovementEnabled&&FirstDaysSystem.PowerOn(view.Model.State)&&OpeningSystem.NextStep(view.Model.State)=="vera","skip of animations reconnects and preserves inspection");
                Call(view,"PrepareAuthoredPrologue");Call(view,"ShowPrologueScene",3);
                foreach(string part in new[]{"cover","lever"})Need((bool)Call(view,"BreakerPointerMove",part,1f),"fresh normal route "+part);
                Call(view,"FinishAuthoredPrologue");Need(view.MovementEnabled&&OpeningSystem.NextStep(view.Model.State)=="vera","entry preserves house inspection");
                var position=view.World.Eye.transform.position;var rotation=view.World.Eye.transform.rotation;float fov=view.World.Eye.fieldOfView;view.SelectObject("main_breaker");
                Need((bool)Call(view,"BreakerPointerMove","lever",-1f)&&!FirstDaysSystem.PowerOn(view.Model.State),"physical lever disconnects live engine");Call(view,"CloseModal");
                Need(Vector3.Distance(position,view.World.Eye.transform.position)<.001f&&Quaternion.Angle(rotation,view.World.Eye.transform.rotation)<.01f&&Math.Abs(fov-view.World.Eye.fieldOfView)<.001f,"camera restored");
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("MAIN_BREAKER_SMOKE_OK: original hinged cover, rigid lever, actual pointer, physical occlusion, power, house entry, restoration");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
#endif
