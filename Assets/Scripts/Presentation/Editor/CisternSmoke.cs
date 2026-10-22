#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public static class CisternSmoke
    {
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        public static void Run()
        {
            GameObject root=null;string save=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Cistern acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");Call(view,"PrepareAuthoredPrologue");Call(view,"ShowPrologueScene",3);
                if(EventSystem.current==null)typeof(EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<EventSystem>(),null);
                Need(D.B(view.Model.CisternInspectionSnapshot(),"enabled"),"fresh authored route enables physical cistern");
                Need((bool)Call(view,"BreakerPointerMove","cover",1f)&&(bool)Call(view,"BreakerPointerMove","lever",1f),"existing breaker connects the house");
                Call(view,"FinishAuthoredPrologue");Call(view,"OpenCisternInspection");
                Need(root.GetComponentsInChildren<CisternPartInput>().Length==0,"Vera conversation gates inspection");
                Need(view.Model.Perform("conversation_question",new System.Collections.Generic.Dictionary<string,object>{{"npc","vera"},{"topic","sit"}}).Ok&&view.Model.Perform("conversation_question",new System.Collections.Generic.Dictionary<string,object>{{"npc","vera"},{"topic","plan"}}).Ok,"existing conversation reaches water step");
                var position=view.World.Eye.transform.position;var rotation=view.World.Eye.transform.rotation;float fov=view.World.Eye.fieldOfView;
                view.SelectObject("pump");var cistern=view.World.Cistern;
                Need(cistern!=null&&cistern.Lid!=null&&cistern.Water!=null&&cistern.Lid!=cistern.Water,"separate hinged lid and visible water installed");
                Need(root.GetComponentsInChildren<CisternPartInput>().Length==2&&cistern.InspectionLight.enabled,"physical lid and observation controls active");
                Need(cistern.Lid.GetComponentsInChildren<MeshRenderer>().Max(r=>r.bounds.size.x)>.52f,"metal lid covers the entire hollow neck");
                Need(cistern.Surfaces.OfType<MeshCollider>().All(c=>c.sharedMesh.isReadable),"runtime CPU geometry available for actual rays");
                var lid=root.GetComponentsInChildren<CisternPartInput>().Single(i=>!i.Observation);
                lid.OnPointerDown(new PointerEventData(EventSystem.current){position=Vector2.zero,button=PointerEventData.InputButton.Left});Need(!lid.PointerActivated,"blank screen cannot move the lid");
                Need(!(bool)Call(view,"CisternPointerObserve",.8f),"closed metal lid physically occludes water");
                Need((bool)Call(view,"CisternPointerMove",.42f)&&Math.Abs(D.F(view.Model.CisternInspectionSnapshot(),"lid")-.42)<.01,"real drag saves partial opening");
                save=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".runtime","cistern-smoke-"+Guid.NewGuid().ToString("N")+".json"));
                Need(view.Model.SaveGame(save),"partial lid saved");Call(view,"CloseModal");
                view.World.Points.Remove("cistern");UnityEngine.Object.DestroyImmediate(cistern.gameObject);
                Need(view.Model.LoadGame(save),"partial lid reloaded");view.SelectObject("cistern");
                cistern=view.World.Cistern;Need(cistern!=null,"loading creates fresh geometry for the saved partial hinge");
                Need(Math.Abs(D.F(view.Model.CisternInspectionSnapshot(),"lid")-.42)<.01&&(bool)Call(view,"CisternPointerMove",1f),"reopened hinge projection permits full opening");
                Need((bool)Call(view,"CisternPointerObserve",.3f)&&D.F(view.Model.CisternInspectionSnapshot(),"progress")>.3&&!D.B(view.Model.CisternInspectionSnapshot(),"checked"),"brief real observation persists without premature story commit");
                Need((bool)Call(view,"CisternPointerObserve",.8f)&&D.B(view.Model.CisternInspectionSnapshot(),"checked")&&OpeningSystem.NextStep(view.Model.State)=="fuel"&&FirstDaysSystem.PowerOn(view.Model.State),"completed surface inspection commits existing water step and keeps power");
                Need((bool)Call(view,"CisternPointerMove",-1f),"lid closes after observation");Call(view,"CloseModal");
                Need(Vector3.Distance(position,view.World.Eye.transform.position)<.001f&&Quaternion.Angle(rotation,view.World.Eye.transform.rotation)<.01f&&Math.Abs(fov-view.World.Eye.fieldOfView)<.001f&&!cistern.InspectionLight.enabled,"camera restored and temporary light disabled");
                UnityEngine.Object.DestroyImmediate(root);root=null;Debug.Log("CISTERN_SMOKE_OK: actual lid and water rays, occlusion, partial reload, interrupted observation, existing story commit, camera");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally
            {
                if(root!=null)UnityEngine.Object.DestroyImmediate(root);
                if(save!=null)foreach(string suffix in new[]{"",".bak"})if(File.Exists(save+suffix))File.Delete(save+suffix);
            }
        }
    }
}
#endif
