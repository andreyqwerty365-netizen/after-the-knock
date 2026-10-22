#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace AfterTheKnock
{
    public static class RecordPlayerSmoke
    {
        static object Call(ShelterView v,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(v,args);
        static System.Collections.Generic.Dictionary<string,object> State(ShelterView v)=>(System.Collections.Generic.Dictionary<string,object>)typeof(GameModel).GetMethod("RecordPlayerSnapshot").Invoke(v.Model,null);
        static void Need(bool value,string text){if(!value)throw new InvalidOperationException(text);}
        public static void RunKnobDirection()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Record knob direction regression");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.Model.NewGame();view.Model.Content["events"]=new System.Collections.Generic.List<object>();view.Model.State["day"]=2;view.Model.State["minute"]=1000;Call(view,"RenderObject","music");var actor=root.GetComponentsInChildren<RecordPlayerMechanism>().Single();
                foreach(string part in new[]{"power","volume"})
                {
                    var control=root.GetComponentsInChildren<RecordPartInput>().Single(i=>i.Part==part);var mark=control.Target.GetComponentsInChildren<Transform>().Single(t=>t.name.EndsWith("position mark"));actor.PreviewPart(part,0);Vector2 before=view.World.Eye.WorldToScreenPoint(mark.position);actor.PreviewPart(part,.125f);Vector2 after=view.World.Eye.WorldToScreenPoint(mark.position);Debug.Log("RECORD_KNOB_SCREEN_DIRECTION: "+part+" rightDragDelta="+(after-before));Need(after.x>before.x+.01f,"Rightward knob gesture must move the front index mark RIGHT on screen: "+part);actor.CancelPreview();
                }
                Debug.Log("RECORD_KNOB_DIRECTION_OK: motor and volume front marks follow rightward pointer movement");UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
        static void Frame(ShelterView v,string name)
        {
            var target=new RenderTexture(1920,1080,24);target.Create();var previous=RenderTexture.active;var old=v.World.Eye.targetTexture;Texture2D pixels=null;
            try{v.World.Eye.targetTexture=target;v.World.Eye.Render();RenderTexture.active=target;pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,1920,1080),0,0);pixels.Apply();string dir=System.IO.Path.GetFullPath("tests/artifacts/record-editor");System.IO.Directory.CreateDirectory(dir);System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,name+".png"),pixels.EncodeToPNG());}
            finally{v.World.Eye.targetTexture=old;RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(target);if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);}
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Record player acceptance");var v=root.AddComponent<ShelterView>();Call(v,"Start");v.Model.NewGame();v.Model.Content["events"]=new System.Collections.Generic.List<object>();v.Model.State["day"]=2;v.Model.State["minute"]=1000;Call(v,"RenderObject","music");
                var field=typeof(ShelterView).GetField("activeRecordPlayer",BindingFlags.Instance|BindingFlags.NonPublic);var actor=field?.GetValue(v) as Component;Need(actor!=null,"music action has a physical record, platter and separately moving tonearm");
                if(UnityEngine.EventSystems.EventSystem.current==null)typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(),null);
                if(UnityEngine.EventSystems.RaycasterManager.GetRaycasters().Count==0)foreach(var raycaster in root.GetComponentsInChildren<UnityEngine.UI.GraphicRaycaster>())typeof(UnityEngine.EventSystems.BaseRaycaster).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(raycaster,null);
                Frame(v,"01_empty");
                Need((bool)Call(v,"RecordControlsVisible"),"whole record and every physical control remain on screen outside the instructions panel");
                Need((bool)Call(v,"RecordPointerClick","disc"),"whole record accepts an ordinary click through the EventSystem");
                Need(((RecordPlayerMechanism)actor).Part("disc").localPosition.y>.17f,"ordinary record click lifts it for placement, without a circular gesture or exact-centre drag");
                Need((bool)Call(v,"RecordControlsVisible"),"held-stage hint fits its own rectangle while destinations stay visible");
                Need((bool)Call(v,"RecordPointerClick","platter")&&D.F(State(v),"disc")==1,"clicking the broad platter destination seats the held record");
                Need((bool)Call(v,"RecordPointerPlace",false),"record can return before the remaining regression");
                Need((bool)Call(v,"RecordPointerDropAway"),"dropping away from both physical destinations returns the record without committing");
                Need(!(bool)Call(v,"RecordPointerMove","needle",1f),"empty platter blocks needle drop");Need((bool)Call(v,"RecordPointerPlace",true),"actual pointer places record on spindle");
                Need((bool)Call(v,"RecordPointerMove","power",1f)&&(bool)Call(v,"RecordPointerMove","arm",1f),"actual power knob and lifted arm move");
                Need((bool)Call(v,"RecordPointerMove","needle",1f)&&D.B(State(v),"charged")&&D.B(State(v),"playing"),"needle contact activates original music effect once");
                Frame(v,"02_contact");
                Need(!(bool)Call(v,"RecordPointerMove","arm",-1f),"lowered needle cannot sweep across vinyl");bool muted=(bool)Call(v,"RecordPointerMove","volume",-1f);Debug.Log("RECORD_VOLUME_DIAGNOSTIC: pointer="+muted+" state="+Json.Stringify(State(v)));Need(muted&&!D.B(State(v),"playing"),"actual volume knob can mute");
                Need((bool)Call(v,"RecordPointerMove","needle",-1f)&&(bool)Call(v,"RecordPointerMove","arm",-1f)&&(bool)Call(v,"RecordPointerMove","power",-1f),"raise park stop sequence");
                Need((bool)Call(v,"RecordPointerPlace",false)&&D.F(State(v),"disc")==0&&!D.B(State(v),"charged"),"stopped lifted player releases record");
                var valid=actor.GetType().GetMethod("CheckClearances");Need(valid!=null&&(bool)valid.Invoke(actor,null),"record placement path and raised tonearm sweep have measured clearance");Need((bool)actor.GetType().GetMethod("CheckEnvironmentClearance").Invoke(actor,null),"table rests on floor, clear of doors and wall panelling");Call(v,"CloseModal");
                var savedFlags=D.Map(D.Get(v.Model.State,"flags"));savedFlags["record_player_power"]=.95d;savedFlags["record_player_arm"]=.95d;savedFlags["record_player_needle"]=.95d;savedFlags["record_player_disc"]=1d;((RecordPlayerMechanism)actor).Apply(State(v));
                Need((float)actor.GetType().GetField("rpm",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(actor)>33&&(float)actor.GetType().GetField("arm",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(actor)==1&&(float)actor.GetType().GetField("cue",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(actor)==1,"valid saved .95 detents reach motor speed and physical needle contact");savedFlags["record_player_needle"]=.05d;((RecordPlayerMechanism)actor).Apply(State(v));Need(((RecordPlayerMechanism)actor).IsReady("arm"),"saved raised .05 cue permits an arm gesture");
                Debug.Log("RECORD_PLAYER_SMOKE_OK: real EventSystem click pickup, broad platter placement, off-centre drag, wrong-drop return, visible controls, horizontal knobs, original effect once, safe removal and sampled clearance");UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
