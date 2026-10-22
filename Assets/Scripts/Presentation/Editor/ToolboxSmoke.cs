#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public static class ToolboxSmoke
    {
        static object Call(ShelterView view,string name,params object[] args){return typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);}
        static void Need(bool ok,string text){if(!ok)throw new InvalidOperationException(text);}
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var root=new GameObject("Toolbox acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.BeginGame();view.Model.Perform("tutorial_start");view.ReturnToCorridor();
                if(UnityEngine.EventSystems.EventSystem.current==null)typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(),null);
                var box=view.World.Basement.Toolbox;Need(box!=null&&box.Left!=null&&box.Right!=null&&box.Lid!=null&&box.Tray!=null&&box.Wrench!=null,"original separated meshes installed");
                Need(view.World.Points["basement_tools"].transform==box.transform&&box.Wrench.IsChildOf(box.transform),"visible box owns interaction and contains original wrench");
                Need(box.Surfaces.Count>0&&box.Surfaces.All(s=>s.sharedMesh.isReadable),"moving colliders retain CPU mesh data in Player");
                var position=view.World.Eye.transform.position;var rotation=view.World.Eye.transform.rotation;float fov=view.World.Eye.fieldOfView;
                Call(view,"OpenToolboxInteraction");var input=root.GetComponentsInChildren<ToolboxPartInput>().Single(i=>i.name=="Toolbox input: lid");input.OnPointerDown(new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=Vector2.zero});Need(!input.PointerActivated,"blank screen is not a control");
                Need(!view.Model.Perform("interaction_pickup_wrench",new System.Collections.Generic.Dictionary<string,object>{{"source","basement_tools"}}).Ok,"hidden key cannot bypass box");
                foreach(string part in new[]{"left","right","lid","tray"})Need((bool)Call(view,"ToolboxPointerMove",part,part=="lid"||part=="tray"?1f:0f),"actual raycast and UI pointer reach "+part);
                float trayBottom=box.Tray.GetComponentsInChildren<MeshRenderer>().Min(r=>r.bounds.min.y);Need(Mathf.Abs(trayBottom-box.transform.position.y)<.005f&&box.Tray.position.x>box.transform.position.x,"removed tray rests on free workbench surface");
                Need((bool)Call(view,"ToolboxPointerMove","lid",-1f)&&D.F(view.Model.ToolboxSnapshot(),"lid")>=.75,"physical preview stops above raised tray");Need((bool)Call(view,"ToolboxPointerMove","lid",1f),"lid can reopen after soft stop");Need((bool)Call(view,"ToolboxPointerMove","wrench",0f),"actual exposed key pointer");
                Need(D.B(view.Model.ToolboxSnapshot(),"owned")&&!box.Wrench.GetComponentsInChildren<Renderer>().Any(r=>r.enabled),"physical sequence hides only picked up wrench");
                Call(view,"CloseModal");Need(Vector3.Distance(position,view.World.Eye.transform.position)<.001&&Quaternion.Angle(rotation,view.World.Eye.transform.rotation)<.01&&Math.Abs(fov-view.World.Eye.fieldOfView)<.001,"camera returns exactly after close");Need(!root.GetComponentsInChildren<Light>().Any(l=>l.name=="Toolbox inspection light"&&l.enabled),"inspection light ends with the toolbox view");
                foreach(string clip in new[]{"latch","lid","tray","wrench_pickup"})Need(Resources.Load<AudioClip>("Audio/Toolbox/"+clip)!=null,"recorded clip present: "+clip);
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("TOOLBOX_SMOKE_OK: original meshes, contained wrench, hidden pickup gate, actual pointer targets, saved movement sequence, audio, camera restoration");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif
