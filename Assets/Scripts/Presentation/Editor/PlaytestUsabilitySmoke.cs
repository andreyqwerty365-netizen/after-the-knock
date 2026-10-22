#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class PlaytestUsabilitySmoke
    {
        static int checks,failures;
        static void Need(bool condition,string message){checks++;if(!condition){failures++;Debug.LogError("PLAYTEST_USABILITY_FAIL: "+message);}}
        static object Call(object target,string name,params object[] args)=>target.GetType().GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(target,args);
        public static void Run()
        {
            var preferences=GamePreferences.Capture();GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Playtest usability verification");var view=root.AddComponent<ShelterView>();Call(view,"Start");
                var model=new GameModel(GameContent.Load(Application.streamingAssetsPath),Path.Combine(Directory.GetCurrentDirectory(),".runtime/playtest-fixes/editor-profile",Guid.NewGuid().ToString("N")));model.NewGame();
                typeof(ShelterView).GetProperty("Model").GetSetMethod(true).Invoke(view,new object[]{model});
                Call(view,"PrepareAuthoredPrologue");Call(view,"ShowAuthoredPrologueScene",1);Canvas.ForceUpdateCanvases();
                var status=root.GetComponentsInChildren<Text>(true).Single(t=>t.name=="Playable prologue feedback");
                Need(status.text.Contains("стопор")&&status.text.Contains("вверх"),"first door operation is explained before the player guesses");
                var input=root.GetComponentInChildren<PrologueDoorInput>();var stage=root.GetComponentInChildren<BunkerPrologueStage>();
                var events=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.ScreenBounds(stage.Door.Pin).center,button=PointerEventData.InputButton.Left};
                input.OnPointerDown(events);Need(status.text.Contains("вверх"),"door hover/grip hint reaches the visible caption");input.OnPointerUp(events);
                Call(view,"CloseModal");view.BeginGame();
                var body=(RectTransform)Call(view,"Overlay","usability_long_plan",850f);
                for(int i=0;i<24;i++)Call(view,"Paragraph",body,"Длинный план: пункт "+i,21);
                Canvas.ForceUpdateCanvases();var scroll=root.GetComponentInChildren<ScrollRect>();
                var indicator=scroll.GetComponents<Component>().FirstOrDefault(c=>c.GetType().Name=="ReadingScrollIndicator");
                Need(indicator!=null,"long plans have a persistent scrolling affordance");
                if(indicator!=null){Call(indicator,"Refresh");Need(root.GetComponentsInChildren<Text>().Any(t=>t.name=="Continue reading hint"&&t.text.Contains("колесо")),"overflow hint is visible");Need(scroll.verticalScrollbar!=null&&scroll.verticalScrollbar.gameObject.activeSelf,"overflow has a visible scrollbar");}
                model.Perform("opening_start",D.Map(Json.Parse("{\"manual_cycle\":true}")));
                bool hasQuote=typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Any(m=>m.Name=="EnergyLabel");
                string quote=hasQuote?Convert.ToString(Call(view,"EnergyLabel","story_choice",D.Map(Json.Parse("{\"npc\":\"vera\"}")))):"";
                Need(quote.Contains("2")&&quote.Contains("энерг"),"personal choice quotes its actual energy price");
                Call(view,"ShowMechanicGuide","rest",null);
                Need(!root.GetComponentsInChildren<Text>(true).Any(t=>t.text.Contains("Время меняется только при завершении смены")),"handbook no longer contradicts timed actions");
                model.NewGame();TimeCycleSystem.Begin(model.State,model.Content);model.State["day"]=2;model.State["minute"]=480;
                Call(view,"RenderNarrativeNpc","vera");
                var questions=root.GetComponentsInChildren<Button>(true).Where(b=>b.name.StartsWith("Conversation question: ")).ToList();Need(questions.Count>0&&questions.All(b=>b.GetComponentInChildren<Text>().text.Contains("1 энергии")),"first conversation's visible questions quote one energy");
                var topic=model.ConversationOptions("vera").First();double energy=model.Energy;var reply=model.Perform("conversation_question",D.Map(Json.Parse("{\"npc\":\"vera\",\"topic\":\""+D.S(topic,"id")+"\"}")));
                Need(reply.Ok&&Math.Abs(model.Energy-energy+1)<.001,"visible conversation quote matches the actual debit");Call(view,"RenderNarrativeNpc","vera");
                questions=root.GetComponentsInChildren<Button>(true).Where(b=>b.name.StartsWith("Conversation question: ")).ToList();Need(questions.Count>0&&questions.All(b=>b.GetComponentInChildren<Text>().text.Contains("0 энергии")),"follow-up questions display the free remainder of the day's conversation");
                model.State["visitor"]="nina";model.State["minute"]=1200;D.Map(D.Get(model.State,"flags"))["cycle_phase"]="night";D.Map(D.Get(model.State,"flags"))["mainline_enabled"]=true;
                Call(view,"RenderExterior","door");Call(view,"CompleteTyping");typeof(ShelterView).GetField("visitorDecisionPage",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(view,true);Call(view,"RenderExterior","door");
                var decisions=root.GetComponentsInChildren<Button>(true).Select(b=>b.GetComponentInChildren<Text>().text.Trim(' ','›')).ToList();
                Need(decisions.Contains("Отказать")&&decisions.Contains("В изоляцию")&&decisions.Contains("Дать припасы"),"later mainline guests expose all real door decisions");
                D.Map(D.Get(model.State,"flags"))["mainline_enabled"]=false;model.State["visitor"]="";view.OpenRoom("kitchen");MechanicGuideSystem.Read(model.State,"rations");Call(view,"RationDialog");
                double mealFood=D.F(D.Map(D.Get(D.Map(D.Get(model.Content,"campaign")),"balance")),"food_per_person_meal",1)*.7;
                Need(root.GetComponentsInChildren<Text>(true).Any(t=>t.text.Contains(mealFood.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+" еды")),"ration price uses the actual authored food rate rather than default numbers");
                MainlineSystem.Begin(model.State,model.Content);string previousResult="Уже прочитанный результат предыдущего решения.";
                D.Map(D.Get(model.State,"mainline_state"))["last_text"]=previousResult;view.OpenMainlinePlan();
                Need(!root.GetComponentsInChildren<Text>().Any(t=>t.text.Contains(previousResult)),"current plan does not force the player to reread the previous result");
                var previous=root.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Choice: Предыдущее решение");
                Need(previous!=null,"previous result stays available on demand");
                if(previous!=null){previous.onClick.Invoke();Need(root.GetComponentsInChildren<Text>().Any(t=>t.text.Contains(previousResult)),"optional recap preserves the full previous result");}
                D.Map(D.Get(model.State,"mainline_state"))["stage"]="recording_dispute";view.OpenMainlinePlan();Canvas.ForceUpdateCanvases();
                Need(root.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("Choice: Дождаться назначенного времени · ",StringComparison.Ordinal)),"waiting displays its changing price before confirmation");
                var waiting=(Button)Call(view,"MainlineCaptureButton","Choice: Дождаться назначенного времени");
                Need(waiting!=null&&waiting.interactable&&waiting.name.StartsWith("Choice: Дождаться назначенного времени · ",StringComparison.Ordinal),"player capture selects the actual priced waiting control");
                Debug.Log("PLAYTEST_USABILITY_SMOKE_OK: "+checks+" checks, "+failures+" failures");
                if(failures>0)throw new Exception("Playtest usability regressions: "+failures);
            }
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);GamePreferences.Restore(preferences);}
        }
    }
}
#endif
