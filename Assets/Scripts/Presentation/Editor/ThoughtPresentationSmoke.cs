#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class ThoughtPresentationSmoke
    {
        static int checks;
        static void Need(bool value,string message){checks++;if(!value)throw new InvalidOperationException("THOUGHT_UI_FAIL: "+message);}
        static Dictionary<string,object> Obj(params object[] pairs){var result=new Dictionary<string,object>();for(int i=0;i<pairs.Length;i+=2)result[(string)pairs[i]]=pairs[i+1];return result;}
        static Dictionary<string,object> M(Dictionary<string,object> source,string key)=>D.Map(D.Get(source,key));
        static Dictionary<string,object> Npc(Dictionary<string,object> state,string id)=>M(M(state,"npcs"),id);
        static List<object> L(Dictionary<string,object> source,string key)=>D.List(D.Get(source,key));
        static int Now(Dictionary<string,object> state)=>(D.I(state,"day")-1)*1440+D.I(state,"minute");
        static ThoughtSequence Sequence(ShelterView view)=>(ThoughtSequence)typeof(ShelterView).GetField("thoughts",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static GameObject Modal(ShelterView view)=>(GameObject)typeof(ShelterView).GetField("modalUI",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static string ModalKind(ShelterView view)=>(string)typeof(ShelterView).GetField("modalKind",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static object Field(ShelterView view,string name)=>typeof(ShelterView).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static IEnumerator Steps(IEnumerator routine)
        {
            var stack=new Stack<IEnumerator>();stack.Push(routine);
            while(stack.Count>0){var current=stack.Peek();if(!current.MoveNext()){stack.Pop();continue;}if(current.Current is IEnumerator nested)stack.Push(nested);else yield return current.Current;}
        }
        static Button CookButton(ShelterView view)
        {
            var button=Modal(view).GetComponentsInChildren<Button>(true).SingleOrDefault(b=>b.name=="Room assignment: cook:vera");
            Need(button!=null&&button.gameObject.activeInHierarchy,"the actual stove exposes Vera's cooking assignment directly");return button;
        }
        static void CookingAssignment(ShelterView view)
        {
            var state=view.Model.State;var vera=Npc(state,"vera");var stock=M(state,"resources");
            state["minute"]=980;state["visitor"]="";state["pending_event"]=Obj();state["tasks"]=new List<object>();
            // Isolate household work from unrelated scheduled story incidents.
            var events=D.Get(view.Model.Content,"events");view.Model.Content["events"]=new List<object>();
            TimeCycleSystem.Begin(state,view.Model.Content);vera["location"]="kitchen";vera["current_task"]="";vera["health"]=100d;vera["fatigue"]=10d;vera["trust"]=70d;vera["hunger"]=70d;stock["food"]=20d;stock["water"]=20d;
            try
            {
                var stage=view.GetComponentInChildren<RoomStage>();string before=Json.Stringify(state);stage.ObjectTarget("Печь").Click();
                var cook=CookButton(view);Need(ModalKind(view)=="room_task"&&cook.IsInteractable(),"a healthy local resident can cook in the manual evening without a tutorial gate");
                Need(Json.Stringify(state)==before,"opening the stove spends no time, energy or supplies");
                Need(Modal(view).GetComponentsInChildren<Text>(true).Any(t=>t.text.Contains("Расход:")),"cooking states its resource cost before commitment");
                var duration=Regex.Match(cook.GetComponentInChildren<Text>().text,@" · (\d+) мин$");Need(duration.Success,"the assignment displays the promised cooking duration");
                double food=D.F(stock,"food"),water=D.F(stock,"water");cook.onClick.Invoke();
                var task=L(state,"tasks").Select(D.Map).SingleOrDefault(t=>D.S(t,"npc")=="vera"&&D.S(t,"task")=="cook");
                Need(task!=null&&D.S(vera,"current_task")=="cook"&&D.S(vera,"location")=="kitchen","clicking the actual button creates one real cooking task for Vera in the kitchen");
                Need(D.I(task,"finish_at")-D.I(task,"start_at")==int.Parse(duration.Groups[1].Value),"the actual task duration matches what the player accepted");
                Need(Math.Abs(D.F(stock,"food")-(food-1))<.000001&&Math.Abs(D.F(stock,"water")-(water-1))<.000001,"the current recipe charges one food and one water exactly once");
                stage.ObjectTarget("Печь").Click();Need(!CookButton(view).IsInteractable(),"a busy cook cannot be assigned again");
                string busy=Json.Stringify(state);Need(!view.Model.Perform("assign",Obj("npc","vera","task","cook","room","kitchen")).Ok&&Json.Stringify(state)==busy,"a duplicate assignment is rejected without spending resources or time");
                Call(view,"CloseModal");double hunger=D.F(vera,"hunger");int remaining=D.I(task,"finish_at")-Now(state);
                Need(remaining>0&&remaining<360&&!D.B(M(state,"flags"),"warm_meal"),"the meal is not granted before the cooking task finishes");
                Need(view.Model.Perform("wait",Obj("minutes",remaining)).Ok,"normal game time advances to the promised cooking completion");
                Need(!L(state,"tasks").Select(D.Map).Any(t=>D.S(t,"npc")=="vera")&&D.S(vera,"current_task")==""&&D.B(M(state,"flags"),"warm_meal")&&D.F(vera,"hunger")<hunger,"cooking really completes, frees Vera and reduces hunger");
                Need(D.F(stock,"food")<=food-1&&D.F(stock,"water")<=water-1,"cooking does not manufacture food or water");
                stock["food"]=0d;stage.ObjectTarget("Печь").Click();before=Json.Stringify(state);
                Need(!CookButton(view).IsInteractable(),"the cooking button is disabled when ingredients are missing");
                Need(!view.Model.Perform("assign",Obj("npc","vera","task","cook","room","kitchen")).Ok&&Json.Stringify(state)==before,"missing ingredients are also rejected by the model without partial effects");
                Call(view,"CloseModal");stock["food"]=20d;
            }
            finally{view.Model.Content["events"]=events;}
        }
        static Button DialogueButton(ShelterView view,string name)
        {
            var button=Modal(view).GetComponentsInChildren<Button>(true).SingleOrDefault(b=>b.name==name);
            // A real response may be on a later measured page. Reach it through
            // the player's navigation instead of clicking an inactive control.
            for(int i=0;button!=null&&!button.gameObject.activeInHierarchy&&i<40;i++)
            {
                var next=Modal(view).GetComponentsInChildren<Button>().SingleOrDefault(b=>b.name=="Conversation response next"&&b.IsInteractable());
                if(next==null)break;next.onClick.Invoke();Canvas.ForceUpdateCanvases();
            }
            Need(button!=null&&button.gameObject.activeInHierarchy&&button.IsInteractable(),"read conversation exposes its actual button: "+name);return button;
        }
        static void ReadNpcDialogue(ShelterView view,string source,bool alreadyRead=false)
        {
            Canvas.ForceUpdateCanvases();Call(view,"RefreshConversationTextFit");
            var modal=Modal(view);var reveal=modal.GetComponentsInChildren<DialogueRevealInput>(true).SingleOrDefault();
            Need(reveal!=null&&(string)Field(view,"dialogueSource")==source,"the actual NPC dialogue retains the complete authored source");
            Need(alreadyRead?!view.DialogueTyping&&!view.DialogueHasNext:view.DialogueTyping&&view.CurrentDialogueText.Length<reveal.FullText.Length,alreadyRead?"a previously read reply does not restart its typewriter":"a new NPC reply starts the real dialogue reveal");
            var actions=modal.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Resident response options").gameObject;
            Need(!actions.activeSelf,"NPC response choices wait while the real dialogue is typing");
            var after=Steps((IEnumerator)Call(view,"AfterResidentReply",actions,(string)Field(view,"conversationShownReply")));Need(after.MoveNext()&&!actions.activeSelf,"the real resident reply coroutine withholds answers until reading and layout settle");
            for(int page=0;page<40&&(view.DialogueTyping||view.DialogueHasNext);page++)view.AdvanceDialogue();
            var pages=(List<string>)Field(view,"dialoguePages");
            Need(string.Concat(pages)==source&&!view.DialogueTyping&&!view.DialogueHasNext&&view.CurrentDialogueText==pages.Last().Trim(),"actual dialogue pagination preserves every character and finishes on its final page");
            if(!alreadyRead)Need(after.MoveNext()&&!actions.activeSelf,"choices retain their one-frame pause after the final page");
            Need(!after.MoveNext()&&actions.activeSelf,"the real reveal coroutine exposes choices after reading and its pause");Canvas.ForceUpdateCanvases();
            Need((string)Field(view,"conversationReadReply")== (string)Field(view,"conversationShownReply"),"the actual resident coroutine records the completed reply as read");
        }
        static void MainlineMorningConversation(ShelterView view)
        {
            view.ReturnToCorridor();view.Model.NewGame();
            Need(view.Model.Perform("opening_start",Obj("manual_cycle",true)).Ok&&view.Model.Perform("mainline_start").Ok,"full mainline and manual opening start through the real model");
            var state=view.Model.State;var flags=M(state,"flags");string morning=MorningAftermathSystem.Text("admit");
            state["day"]=2;state["minute"]=480;state["visitor"]="";state["pending_event"]=Obj();state["tasks"]=new List<object>();
            flags["opening_complete"]=true;flags["opening_visitor_resolved"]=true;flags["opening_first_morning_vera_placed"]=true;flags["first_morning_observed"]=true;flags["first_morning_vera_line"]=morning;flags["cinematic_day_2"]=true;
            flags["conversation_heard_vera_sit"]=true;flags["conversation_heard_vera_plan"]=true;flags["conversation_last_vera"]="plan";
            flags["cycle_phase"]="morning";flags["energy"]=10d;flags["energy_limit"]=10d;flags["energy_day"]=2;flags["generator_started"]=true;flags["radio_checked"]=true;flags["radio_day"]=2;
            M(M(state,"campaign_state"),"outcomes")["lev"]="admit";
            var vera=Npc(state,"vera");vera["status"]="resident";vera["location"]="kitchen";vera["current_task"]="";vera["health"]=100d;vera["fatigue"]=20d;vera["current_dialogue"]=Obj("text",morning,"topic","first_morning");
            NarrativeSystem.StampCurrentDialogue(state,"vera");
            Need(view.Model.MainlineEnabled&&view.Model.TimeCycleEnabled&&!OpeningSystem.Active(state)&&view.Model.Phase()=="Утро","fixture retains the completed mainline opening and actual second morning");
            view.OpenNpc("vera");ReadNpcDialogue(view,morning);
            Need(!Modal(view).GetComponentsInChildren<Button>(true).Any(b=>b.name=="Choice: Личная история"),"personal scenes are offered directly without an empty intermediate menu");var reflection=DialogueButton(view,"Conversation question: reflection_lead");reflection.onClick.Invoke();
            var current=M(Npc(state,"vera"),"current_dialogue");string reflectionText=D.S(current,"text");
            Need(D.S(current,"question_id")=="reflection_lead"&&OpeningSystem.ReflectionReady(state),"actual reflection question performs and records its narrative introduction");ReadNpcDialogue(view,reflectionText);
            flags=M(state,"flags");flags["cycle_phase"]="night";state["minute"]=1320;string nightSnapshot=Json.Stringify(state);view.OpenNpc("vera");
            Need(ModalKind(view)=="night_resident"&&Modal(view).GetComponentsInChildren<DialogueRevealInput>(true).Length==0&&!Modal(view).GetComponentsInChildren<Button>(true).Any(b=>b.name.StartsWith("Conversation question: ")||b.name.StartsWith("Choice: Обсудить: ")||b.name.StartsWith("Story answer: "))&&Json.Stringify(state)==nightSnapshot,"mainline routing preserves the real night-conversation guard without changing progress");
            var nightPortrait=Modal(view).GetComponentsInChildren<Image>().FirstOrDefault(i=>i.name=="Conversation illustration");
            Need(nightPortrait!=null&&nightPortrait.sprite!=null&&nightPortrait.sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.RoomPath("vera")),"resting resident retains the correct portrait behind the night-conversation guard");
            flags["cycle_phase"]="morning";state["minute"]=480;view.OpenNpc("vera");ReadNpcDialogue(view,reflectionText,true);
            int before=Now(state);
            var begin=Modal(view).GetComponentsInChildren<Button>(true).FirstOrDefault(b=>b.name.StartsWith("Choice: Обсудить: "));Need(begin!=null,"full mainline preserves a direct authored personal-scene offer after the first morning");DialogueButton(view,begin.name).onClick.Invoke();Need(Now(state)==before,"opening the actual personal scene spends no game time");
            string active=D.S(M(state,"flags"),"story_active_vera");var scene=view.Model.LastSceneResult;
            Need(active.Length>0&&D.S(scene,"id")==active,"actual personal-scene button performs story_begin while mainline remains active");ReadNpcDialogue(view,D.S(scene,"opening"));
            Npc(state,"vera")["current_dialogue"]=Obj();view.OpenNpc("vera");
            ReadNpcDialogue(view,D.S(scene,"opening"),true);
            var choice=L(scene,"choices").Select(D.Map).First(c=>D.S(c,"id")=="listen");before=Now(state);DialogueButton(view,"Story answer: listen").onClick.Invoke();
            current=M(Npc(state,"vera"),"current_dialogue");Need(D.B(M(state,"flags"),"story_done_vera_"+active)&&D.S(current,"topic")=="personal_story"&&D.S(current,"text")==D.S(choice,"npc_reply")&&Now(state)==before+D.I(choice,"time_cost",55),"actual personal answer records its reply, progress and authored time without bypassing mainline");ReadNpcDialogue(view,D.S(choice,"npc_reply"));
        }
        public static void Run()
        {
            GameObject root=null;bool success=false;checks=0;float previousVolume=AudioListener.volume;AudioListener.volume=0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Room thoughts acceptance");var view=root.AddComponent<ShelterView>();root.SendMessage("Start");view.BeginGame();view.OpenRoom("kitchen");
                var queue=Sequence(view);Need(queue.Count==1,"first room entry queues a single protagonist thought");
                view.ShowThought("Я проверю дверь.");Need(queue.Count==2,"public thought API appends without replacing the room thought");
                var curtain=root.GetComponentsInChildren<RectTransform>(true).Single(t=>t.name=="Protagonist thought curtain");Need(curtain.anchorMin==Vector2.one&&!curtain.GetComponent<CanvasGroup>().blocksRaycasts,"thought curtain lives at top right and never blocks object clicks");
                var stage=root.GetComponentInChildren<RoomStage>();stage.ObjectTarget("Печь").SetHover(true);Need(queue.Count==2&&MechanicGuideSystem.NeedsIntroduction(view.Model.State,"cooking"),"hover does not dump a mechanic or mark it learned");stage.ObjectTarget("Печь").Click();Need(ModalKind(view)=="room_task"&&CookButton(view)!=null,"first stove use opens actual assignment choices immediately");
                queue.Advance(.1,true);Need(queue.Count==2&&MechanicGuideSystem.NeedsIntroduction(view.Model.State,"cooking"),"opening an action neither queues a mechanic lecture nor pretends the optional handbook was read");
                Need(!root.GetComponentsInChildren<Button>().Any(b=>b.name=="Choice: Размер пайков за столом"),"stove offers cooking without ration controls");
                Need(!root.GetComponentsInChildren<Button>().Any(b=>b.name=="Guide continue"||b.name.StartsWith("Hotspot: ")),"no modal tutorial prerequisite or floating labels remain");
                view.ReturnToCorridor();Need(queue.Count==0,"leaving the room clears the thought lifecycle");view.OpenRoom("kitchen");Need(queue.Count==0,"revisiting the room does not repeat its first-entry thought");
                CookingAssignment(view);
                TimeCycleSystem.Begin(view.Model.State,view.Model.Content);view.OpenRoom("bedroom");stage=root.GetComponentInChildren<RoomStage>();stage.ObjectTarget("Кровать").Click();
                Need(!root.GetComponentsInChildren<Button>().Any(b=>b.name.Contains("Выбрать дежурного")||b.name.Contains("Убрать воду")),"manual sleep menu contains neither watch nor room repair");
                stage.ObjectTarget("Дежурство").Click();Need(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Choice: Я останусь у двери"),"notebook supports the player staying on watch");
                var flags=D.Map(D.Get(view.Model.State,"flags"));flags["house_condition"]=85d;flags["room_damp"]=true;stage.SetState(view.Model.State);
                var floor=stage.ObjectTarget("Уборка");Need(floor!=null&&floor.gameObject.activeSelf&&floor.GetComponent<Collider>().enabled,"damaged room exposes work on its visible wet floor");
                floor.Click();Need(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Choice: Убрать воду и восстановить комнату"),"cleanup is available from the floor");
                flags["tutorial_active"]=true;flags["tutorial_vera"]=true;flags["generator_started"]=true;flags["opening_complete"]=true;
                root.SendMessage("RefreshFirstDaysHUD");var hudHint=root.GetComponentsInChildren<Text>(true).Single(t=>t.name=="First days quiet guidance");string goal=FirstDaysSystem.Goal(view.Model.State);
                Need(hudHint.text.Contains("Посмотреть на соседний дом")&&hudHint.text.Contains(GamePreferences.KeyLabel("plan")+" — план")&&hudHint.rectTransform.anchorMin==Vector2.one,"compact HUD retains the concrete early task, actual plan shortcut and top-right placement");
                Need(goal=="Надо проверить соседний дом. Посмотрю из окна у входной двери."&&!goal.Contains("горит лампа"),"neighbor goal motivates a check without claiming its unseen result");
                MainlineMorningConversation(view);
                success=true;Debug.Log("THOUGHT_UI_SMOKE_OK: "+checks+" checks; real cooking assignment/cost/completion and blocked cases; FIFO thoughts; full mainline/manual dialogue reveal, reflection, personal story and night guard");
            }
            catch(Exception error){Debug.LogException(error);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);AudioListener.volume=previousVolume;}
            EditorApplication.Exit(success?0:1);
        }
    }
}
#endif
