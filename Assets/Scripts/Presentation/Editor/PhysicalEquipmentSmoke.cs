#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class PhysicalEquipmentSmoke
    {
        static System.Collections.Generic.Dictionary<string,object> Obj(params object[] fields){var result=new System.Collections.Generic.Dictionary<string,object>();for(int i=0;i<fields.Length;i+=2)result[(string)fields[i]]=fields[i+1];return result;}
        static void Need(bool value,string label){if(!value)throw new InvalidOperationException(label);}
        static object Call(ShelterView view,string method,params object[] arguments){return typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==method&&m.GetParameters().Length==arguments.Length).Invoke(view,arguments);}
        static void Drain(IEnumerator action){while(action.MoveNext()){} }
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var root=new GameObject("Physical equipment acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.BeginGame();view.Model.Perform("tutorial_start");
                if(UnityEngine.EventSystems.EventSystem.current==null)typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(),null);
                view.ReturnToCorridor();view.OpenRoom("basement");Call(view,"OpenItemInteraction","generator");
                root.GetComponentsInChildren<Button>().Single(b=>b.name=="Choice: Проверить крепление").onClick.Invoke();
                var lever=root.GetComponentsInChildren<PhysicalEquipmentInput>().Single(i=>i.name=="Physical breaker drag input");Physics.SyncTransforms();var empty=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=Vector2.zero};lever.OnPointerDown(empty);Need(!lever.PointerActivated,"empty screen cannot operate the real breaker");
                UnityEngine.Object.DestroyImmediate(lever.HitShape);lever.HitShape=PhysicalEquipmentInput.ControlShape(lever.Target);Need(lever.HitShape!=null,"destroyed Unity collider is recreated before the control is rebuilt");
                Need((bool)Call(view,"PhysicalBreakerPull"),"downward pointer drag isolates generator");Need(!view.Model.Perform("interaction_input",Obj("operation","tool","tool","wrench")).Ok,"tool cannot appear before pickup");
                Call(view,"CloseModal");Need((bool)Call(view,"ToolboxPickupForSmoke"),"actual toolbox parts reveal and supply wrench");Call(view,"CloseModal");Need(D.B(D.Map(D.Get(view.Model.State,"flags")),"generator_wrench_owned"),"physical toolbox pickup takes wrench");
                Need(!view.World.Basement.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Wrench handle"||r.transform.GetComponentsInParent<Transform>().Any(t=>t.name=="Poly Haven / combination_wrench")).Any(r=>r.enabled),"picked wrench disappears from table");
                Call(view,"OpenItemInteraction","generator");Drain((IEnumerator)Call(view,"PhysicalWrenchStroke",false));Need(D.F(view.Model.InteractionSnapshot(),"tightening")==0,"backward physical rotation cannot tighten");
                for(int i=0;i<6;i++)Drain((IEnumerator)Call(view,"PhysicalWrenchStroke",true));Need(D.F(view.Model.InteractionSnapshot(),"tightening")>=240,"actual bolt drag and release regrips finish fastening");
                for(int i=0;i<5;i++)Need((bool)Call(view,"PhysicalPress","Physical primer input"),"mesh primer accepts actual click");Need(D.F(view.Model.InteractionSnapshot(),"pressure")>.58,"primer increases pressure");Need((bool)Call(view,"PhysicalPress","Physical starter input")&&FirstDaysSystem.PowerOn(view.Model.State),"physical starter commits working generator");
                Call(view,"OpenItemInteraction","radio");var radio=root.GetComponentsInChildren<PhysicalEquipmentInput>().Single(i=>i.name=="House radio physical dial input");Need(radio.Target.name.Contains("spindle")&&radio.GetComponent<ItemRotationInput>()?.Pivot==radio.Target,"house uses the same physical spindle input as the bunker");
                Need(view.World.Eye.transform.position.x>radio.Target.position.x+.5f,"house radio camera faces front panel from corridor side");Need((bool)Call(view,"PhysicalRadioTune",(float)D.F(view.Model.InteractionSnapshot(),"frequency")),"pointer turns actual radio dial");
                for(int i=0;i<120;i++){Call(view,"PhysicalRadioTune",(float)D.F(view.Model.InteractionSnapshot(),"frequency"));view.Model.Perform("interaction_tick",Obj("seconds",.1d));}Call(view,"UpdateItemState");Need(D.S(view.Model.InteractionSnapshot(),"status")=="ready","small pointer corrections complete drifting signal");Need(root.GetComponentsInChildren<Text>().Single(t=>t.name=="Complete house broadcast").text.Contains("затоплена"),"complete coherent broadcast is readable");
                Call(view,"CloseModal");view.Model.State["day"]=2;view.Model.State["minute"]=610;D.Map(D.Get(view.Model.State,"flags"))["opening_sky"]=true;Call(view,"OpenItemInteraction","neighbor_signal");
                var guide=root.GetComponentsInChildren<Button>().SingleOrDefault(b=>b.name=="Guide continue");if(guide!=null)guide.onClick.Invoke();
                var signal=root.GetComponentsInChildren<PhysicalEquipmentInput>().Single(i=>i.name=="Physical neighbor signal input");Need(signal.Target.name=="Signal switch rocker","signal operates actual switch mesh");
                foreach(float seconds in new[]{2f,1f,2f}){signal.Press();Need(view.World.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Generator chandelier pool")).All(l=>l.enabled),"held wall switch flashes existing house lights");signal.Released(seconds);}
                Need(D.S(view.Model.InteractionSnapshot(),"status")=="ready","physical signal accepts 2 1 2 second rhythm");Need(!root.GetComponentsInChildren<Image>().Any(i=>i.name=="Neighbor signal view"),"signal has no placeholder artwork overlay");
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("PHYSICAL_EQUIPMENT_SMOKE_OK: mesh ray filtering, downward breaker, table pickup/disappearance, bolt rotation, primer, frontal radio tracking/full broadcast, real signal switch 2/1/2");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
#endif
