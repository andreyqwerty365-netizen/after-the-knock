#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class DialogueReadinessSmoke
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static int checks,failures;
        static Dictionary<string,object> Obj(params object[] pairs){var result=new Dictionary<string,object>();for(int i=0;i<pairs.Length;i+=2)result[(string)pairs[i]]=pairs[i+1];return result;}
        static void Need(bool ok,string label){checks++;if(!ok){failures++;Debug.Log("DIALOGUE_READINESS_FAIL: "+label);}}
        static void Set(ShelterView view,string name,object value)=>typeof(ShelterView).GetField(name,Private).SetValue(view,value);
        static object Get(ShelterView view,string name)=>typeof(ShelterView).GetField(name,Private).GetValue(view);
        static IEnumerator Routine(ShelterView view,string name,params object[] args)=>(IEnumerator)typeof(ShelterView).GetMethod(name,Private).Invoke(view,args);
        static void ReadAll(ShelterView view){for(int i=0;i<100&&(view.DialogueTyping||view.DialogueHasNext);i++)view.AdvanceDialogue();}
        static void ActionReply(ShelterView view)
        {
            var state=view.Model.State;state["pending_event"]=Obj();
            typeof(ShelterView).GetMethods(Private).Single(m=>m.Name=="CloseModal"&&m.GetParameters().Length==0).Invoke(view,null);
            var flags=D.Map(D.Get(state,"flags"));flags["narrative_hook_vera_01"]=true;
            var begin=view.Model.Perform("story_begin",Obj("npc","vera"));Need(begin.Ok,"real personal story starts for the action/event regression");
            if(!begin.Ok)return;
            view.OpenNpc("vera");ReadAll(view);
            string active=D.S(flags,"story_active_vera");
            var story=D.List(D.Get(view.Model.Content,"character_stories")).Select(D.Map).First(s=>D.S(s,"npc")=="vera");
            var scene=CharacterStorySystem.ResolveScene(state,D.List(D.Get(story,"scenes")).Select(D.Map).First(s=>D.S(s,"id")==active));
            var choice=D.List(D.Get(scene,"choices")).Select(D.Map).First(c=>D.I(c,"time_cost",55)>0);
            state["pending_event"]=Obj();
            D.List(D.Get(view.Model.Content,"events")).Add(Obj("id","dialogue_action_event","type","incident","day",D.I(state,"day"),"minute",D.I(state,"minute")+1,"title","Стук трубы","text","Снизу донёсся короткий стук.","choices",new List<object>{Obj("text","Записать наблюдение","effects",Obj())}));
            IEnumerator tracked=null;bool trackingWaited=false;
            Action observe=()=>{if((bool)Get(view,"pendingDialogueEvent")&&tracked==null){tracked=Routine(view,"ShowEventAfterDialogue");trackingWaited=tracked.MoveNext();}};
            view.Model.Changed+=observe;
            try
            {
                view.Act("story_choice",Obj("npc","vera","choice",D.S(choice,"id")));
                Need(tracked!=null&&trackingWaited&&(string)Get(view,"modalKind")=="npc","Act defers the event while its reply is being produced through Changed/Refresh");
                Need(((string)Get(view,"dialogueSource")).Contains(D.S(choice,"npc_reply")),"the actual action's NPC reply remains on screen before the event");
                Need((bool)Get(view,"pendingDialogueEvent"),"the action leaves its house event deferred until reading and confirmation");
                if(tracked!=null)
                {
                    var finalReply=(GameObject)Get(view,"modalUI");ReadAll(view);
                    Need(tracked.MoveNext()&&ReferenceEquals(finalReply,Get(view,"modalUI")),"the gate follows the final action reply after all synchronous notifications");
                    var next=finalReply.GetComponentsInChildren<Button>(true).SingleOrDefault(b=>b.name=="Pending event continue");
                    Need(next!=null,"the actual action reply exposes explicit continuation after reading");
                    if(next!=null){Need(tracked.MoveNext()&&ReferenceEquals(finalReply,Get(view,"modalUI")),"the action reply remains until confirmation");next.onClick.Invoke();Need(!tracked.MoveNext()&&(string)Get(view,"modalKind")=="event","confirmation releases the actual action's event");}
                }
            }
            finally{view.Model.Changed-=observe;}
        }
        static GameObject Child(string name,Transform parent){var obj=new GameObject(name,typeof(RectTransform));obj.transform.SetParent(parent,false);return obj;}
        static void Responses(ShelterView view,Transform root)
        {
            var answers=Child("Unread response options",root);answers.SetActive(false);
            Set(view,"typingActive",true);Set(view,"dialoguePages",new List<string>{"Первая страница","Последняя страница"});Set(view,"dialoguePage",0);
            var after=Routine(view,"AfterTyping",answers);
            Need(after.MoveNext()&&!answers.activeSelf,"response choices stay hidden during typing");
            Set(view,"typingActive",false);
            Need(after.MoveNext()&&!answers.activeSelf,"response choices stay hidden while another page is unread");
            Set(view,"dialoguePage",1);
            Need(after.MoveNext()&&!answers.activeSelf,"final page retains its one-frame layout pause");
            Need(!after.MoveNext()&&answers.activeSelf,"response choices become available after the final page");
            var eventAnswers=Child("Pending event response options",root);eventAnswers.SetActive(false);Set(view,"pendingDialogueEvent",true);
            after=Routine(view,"AfterTyping",eventAnswers);after.MoveNext();after.MoveNext();
            Need(!eventAnswers.activeSelf,"ordinary answers are withheld when a house event awaits acknowledgement");
            Set(view,"pendingDialogueEvent",false);
            UnityEngine.Object.DestroyImmediate(answers);UnityEngine.Object.DestroyImmediate(eventAnswers);
        }
        static void EventAcknowledgement(ShelterView view,GameModel model,Transform root)
        {
            var modal=Child("Read reply before house event",root);var body=Child("Reply body",modal.transform);
            Set(view,"modalUI",modal);Set(view,"modalBody",body.transform as RectTransform);Set(view,"modalKind","object");Set(view,"playing",true);Set(view,"pendingDialogueEvent",true);
            Set(view,"typingActive",false);Set(view,"dialoguePages",new List<string>{"Полная последняя реплика"});Set(view,"dialoguePage",0);
            model.State["pending_event"]=Obj("id","read_gate_probe","title","Проверочное событие");
            var after=Routine(view,"ShowEventAfterDialogue");
            Need(after.MoveNext(),"a completed reply is not immediately replaced by a pending event");
            Need(!modal.GetComponentsInChildren<Button>(true).Any(b=>b.name=="Pending event continue"),"continuation waits for synchronous model notifications to finish");
            Need(after.MoveNext(),"the final reply awaits explicit continuation after notifications settle");
            var next=modal.GetComponentsInChildren<Button>(true).FirstOrDefault(b=>b.name=="Pending event continue");
            Need(next!=null,"the completed reply offers explicit continuation");
            if(next!=null)
            {
                for(int i=0;i<3;i++)Need(after.MoveNext()&&ReferenceEquals(Get(view,"modalUI"),modal),"reading time does not replace the reply");
                // The event is cleared here so this isolated coroutine test never constructs the world/event artwork.
                model.State["pending_event"]=Obj();next.onClick.Invoke();
                Need(!after.MoveNext()&&!(bool)Get(view,"pendingDialogueEvent"),"explicit continuation releases the pending event gate");
            }
            model.State["pending_event"]=Obj();Set(view,"modalUI",null);Set(view,"modalBody",null);Set(view,"pendingDialogueEvent",false);Set(view,"playing",false);
            UnityEngine.Object.DestroyImmediate(modal);
        }
        public static void Run()
        {
            checks=failures=0;float previousVolume=AudioListener.volume;AudioListener.volume=0;
            var root=new GameObject("Headless dialogue readiness verification",typeof(RectTransform));
            try
            {
                var view=root.AddComponent<ShelterView>();view.enabled=false;
                Set(view,"bodyFont",Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
                var model=new GameModel(GameContent.Load(Application.streamingAssetsPath),Path.GetFullPath(".runtime/dialogue-readiness-profile"));model.NewGame();
                Set(view,"<Model>k__BackingField",model);
                Responses(view,root.transform);EventAcknowledgement(view,model,root.transform);
                if(failures>0)throw new InvalidOperationException("Dialogue readiness: "+failures+" failed / "+checks+" checks");
                Debug.Log("DIALOGUE_READINESS_OK: "+checks+" checks, no rendering, no player profile access");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);AudioListener.volume=previousVolume;}
        }
        public static void RunConversation()
        {
            checks=failures=0;float previousVolume=AudioListener.volume;AudioListener.volume=0;
            var root=new GameObject("Headless actual conversation verification");
            try
            {
                var view=root.AddComponent<ShelterView>();root.SendMessage("Start");view.BeginGame();
                view.Model.Perform("opening_start",Obj("manual_cycle",true));view.Model.Perform("mainline_start");
                var state=view.Model.State;var flags=D.Map(D.Get(state,"flags"));state["day"]=2;state["minute"]=480;flags["cycle_phase"]="morning";
                flags["opening_complete"]=true;flags["opening_visitor_resolved"]=true;flags["first_morning_observed"]=true;flags["cinematic_day_2"]=true;
                var vera=D.Map(D.Get(D.Map(D.Get(state,"npcs")),"vera"));vera["status"]="resident";vera["location"]="kitchen";
                view.OpenNpc("vera");var modal=(GameObject)Get(view,"modalUI");string source=(string)Get(view,"dialogueSource");
                var responses=modal.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Resident response options").gameObject;
                var reveal=Routine(view,"AfterTyping",responses);Set(view,"typingActive",true);
                Need(reveal.MoveNext()&&!responses.activeSelf,"actual resident response controls wait for reading");
                ReadAll(view);Need(!view.DialogueTyping&&!view.DialogueHasNext&&source.EndsWith(view.CurrentDialogueText)&&view.CurrentDialogueText.Length>0,"actual dialogue retains its complete final page");
                Need(reveal.MoveNext()&&!responses.activeSelf,"actual resident response layout settles before enabling choices");
                Need(!reveal.MoveNext()&&responses.activeSelf,"actual resident responses are available after reading");
                state["pending_event"]=Obj("id","dialogue_readiness_event","type","incident","title","Стук трубы","text","Снизу донёсся короткий стук.","choices",new List<object>{Obj("text","Записать наблюдение","effects",Obj())});
                // Drive the coroutine explicitly in Edit Mode instead of also
                // scheduling a second copy through Refresh's live coroutine hook.
                Set(view,"pendingDialogueEvent",true);view.OpenNpc("vera");modal=(GameObject)Get(view,"modalUI");ReadAll(view);
                var eventGate=Routine(view,"ShowEventAfterDialogue");Need(eventGate.MoveNext(),"actual reply awaits acknowledgement when an event is pending");
                Need(eventGate.MoveNext(),"actual reply continuation is created after the synchronous action settles");
                var next=modal.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Pending event continue");
                for(int i=0;i<3;i++)Need(eventGate.MoveNext()&&ReferenceEquals(Get(view,"modalUI"),modal),"actual reply survives reading time before the event");
                next.onClick.Invoke();Need(!eventGate.MoveNext()&&(string)Get(view,"modalKind")=="event","acknowledgement opens the actual pending event");
                ActionReply(view);
                if(failures>0)throw new InvalidOperationException("Actual conversation readiness: "+failures+" failed / "+checks+" checks");
                Debug.Log("DIALOGUE_CONVERSATION_OK: "+checks+" checks, actual NPC, response controls and event transition, isolated profile");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);AudioListener.volume=previousVolume;}
        }
    }
}
#endif
