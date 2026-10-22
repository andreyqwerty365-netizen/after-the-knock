using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock.EditorTools
{
    public static class NeighborSignalCostSmoke
    {
        static int checks;
        static int Now(GameModel model)=>(D.I(model.State,"day",1)-1)*1440+D.I(model.State,"minute");
        static Dictionary<string,object> Part(GameModel model,string name)=>D.Map(D.Get(model.State,name));
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        static void Need(bool ok,string label){checks++;if(!ok)throw new InvalidOperationException("NEIGHBOR_SIGNAL_COST_SMOKE_FAIL: "+label);}
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(Hidden).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static GameObject Modal(ShelterView view)=>(GameObject)typeof(ShelterView).GetField("modalUI",Hidden).GetValue(view);
        static Button Button(ShelterView view,string name)=>Modal(view).GetComponentsInChildren<Button>(true).Single(b=>b.name==name);
        static void Click(ShelterView view,string name){var button=Button(view,name);Need(button.IsInteractable(),"real button enabled: "+name);button.onClick.Invoke();}
        static void Cost(ShelterView view,string label)
        {
            string text=string.Join("\n",Modal(view).GetComponentsInChildren<Text>(true).Select(t=>t.text));
            Need(text.Contains("1 топливо")&&!text.Contains("минут")&&!text.Contains(" мин")&&!text.Contains("энерги"),label+" shows exactly fuel without fictional time or energy");
        }
        static void Pulse(ShelterView view,float seconds)
        {
            var control=Modal(view).GetComponentsInChildren<PhysicalEquipmentInput>(true).Single(i=>i.name=="Physical neighbor signal input");
            control.Press();control.Released(seconds);
        }
        public static void Run()
        {
            GameObject root=null;checks=0;float volume=AudioListener.volume;bool paused=AudioListener.pause;var preferences=GamePreferences.Capture();
            try
            {
                AudioListener.volume=0;AudioListener.pause=true;PlayerPrefs.SetFloat("volume_master",0);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Neighbor signal truthful cost");
                var view=root.AddComponent<ShelterView>();Call(view,"Start");
                Need(view.Model.LoadGame(".runtime/story-progression-20261018/natural-physical-early_facts.json"),"natural early_facts checkpoint loads without state edits");
                view.BeginGame();Need(view.Model.StoryProgressionEnabled,"actual story progression is active");
                int now=Now(view.Model);double energy=view.Model.Energy,fuel=D.F(Part(view.Model,"resources"),"fuel");
                Call(view,"RenderExterior","neighbor");
                var observe=Modal(view).GetComponentsInChildren<Button>(true).Single(b=>b.name.StartsWith("Choice: Понаблюдать за домом",StringComparison.Ordinal));Need(observe.IsInteractable(),"actual observation button exists");observe.onClick.Invoke();
                Call(view,"RenderExterior","neighbor");Cost(view,"neighbor window guide, consequence and label");
                Need(Button(view,"Neighbor signal").GetComponentInChildren<Text>().text=="Ответить светом · 1 топливо","actual signal button states exact expense");
                Click(view,"Story neighbor wait");Need(!D.B(Part(view.Model,"exterior"),"neighbor_signaled"),"actual wait button leaves request unanswered");
                Call(view,"RenderExterior","neighbor");Click(view,"Neighbor signal");Cost(view,"physical signal guide and completion footer");
                Pulse(view,.65f);Need(D.I(view.Model.InteractionSnapshot(),"pulse_index")==1,"actual switch handler accepts first pulse");
                Click(view,"Choice: Отложить · сохранить шаги");Call(view,"RenderExterior","neighbor");Click(view,"Neighbor signal");
                Need(D.I(view.Model.InteractionSnapshot(),"pulse_index")==1,"actual postpone and reopen retain pulse");Pulse(view,.22f);Pulse(view,.65f);
                Need(Now(view.Model)==now&&view.Model.Energy==energy&&D.F(Part(view.Model,"resources"),"fuel")==fuel,"actual gestures and postpone remain free");
                string session=D.S(view.Model.InteractionSnapshot(),"id");Click(view,"Equipment finish");
                Need(Now(view.Model)==now&&view.Model.Energy==energy&&D.F(Part(view.Model,"resources"),"fuel")==fuel-1,"actual finish button spends one fuel with zero energy and time");
                Need(D.B(Part(view.Model,"exterior"),"neighbor_signaled")&&!D.B(Part(view.Model,"exterior"),"outcome_applied"),"real answer defers original neighbor outcome");
                Call(view,"RenderExterior","neighbor");Cost(view,"answered consequence");
                Need(view.Model.Perform("interaction_finish",new Dictionary<string,object>{{"session",session}}).Ok&&D.F(Part(view.Model,"resources"),"fuel")==fuel-1,"completed session replay cannot charge twice");
                Debug.Log("NEIGHBOR_SIGNAL_COST_SMOKE_OK: "+checks+" checks; natural save, real observation/wait/signal/finish buttons, switch callbacks, pause/resume; muted, no graphics");
            }
            finally {if(root!=null)UnityEngine.Object.DestroyImmediate(root);GamePreferences.Restore(preferences);AudioListener.volume=volume;AudioListener.pause=paused;}
        }
    }
}
