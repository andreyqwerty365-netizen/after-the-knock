#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class OutcomeSpeechSmoke
    {
        static int checks;
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static void Need(bool value,string message){checks++;if(!value)throw new InvalidOperationException("OUTCOME_SPEECH_FAIL: "+message);}
        static object Call(ShelterView view,string method,params object[] args)
        {
            var found=typeof(ShelterView).GetMethods(Private|BindingFlags.Public).SingleOrDefault(candidate=>candidate.Name==method&&candidate.GetParameters().Length==args.Length);
            Need(found!=null,"presentation entry exists: "+method);return found.Invoke(view,args);
        }
        static GameObject Modal(ShelterView view)=>(GameObject)typeof(ShelterView).GetField("modalUI",Private).GetValue(view);
        static Dictionary<string,object> Map(Dictionary<string,object> value,string key)=>D.Map(D.Get(value,key));
        static bool Active(ShelterView view)
        {
            var property=typeof(ShelterView).GetProperty("DialogueSpeechActive",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            return property!=null&&(bool)property.GetValue(view);
        }
        static string Economy(ShelterView view)
        {
            var state=view.Model.State;var result=new Dictionary<string,object>();
            foreach(string key in new[]{"day","minute","resources","generator","sanity","player","tasks","visitor","ending"})result[key]=D.Get(state,key);
            return Json.Stringify(result);
        }
        static string Visible(ShelterView view)=>Modal(view)==null?"":string.Join("\n",Modal(view).GetComponentsInChildren<Text>().Select(text=>text.text));
        static void Finish(ShelterView view)
        {
            Need(Active(view),"fresh result uses the shared speech lifecycle");
            string economics=Economy(view);int safety=100;
            while(Active(view)&&safety-->0)Call(view,"AdvanceDialogue");
            Need(!Active(view)&&safety>0,"manual reading consumes every block without a second timer");
            Need(Modal(view)==null,"the result clears its text and returns to gameplay");
            Need(Economy(view)==economics,"reading the committed result cannot spend time or resources again");
        }
        static void FreshResult(ShelterView view,string method,params object[] args)
        {
            string before=Economy(view);Call(view,method,args);
            Need(Economy(view)==before,"rendering outcome has no additional economic effects: "+method);
            Need(!Visible(view).Contains("FINAL_RESULT_MARKER"),"the last block is not stacked beneath the first: "+method);
            Finish(view);
        }
        static void AutoFinish(ShelterView view)
        {
            Need(Active(view),"automatic reading starts on the shared speech lifecycle");
            string before=Economy(view);int safety=100;
            while(Active(view)&&safety-->0)
            {
                if(view.DialogueTyping)view.AdvanceDialogue();
                Call(view,"TickDialogueSpeech",120f);
            }
            Need(safety>0&&!Active(view)&&Modal(view)==null,"automatic completion clears the final result without selecting any action");
            Need(Economy(view)==before,"automatic completion changes no gameplay costs or effects");
        }
        static void ChoiceExplanation(ShelterView view,string method,string choice,string skippedFlag,params object[] args)
        {
            string before=Economy(view);Call(view,method,args);
            Need(Active(view),"decision explanation is sequential: "+method);
            int safety=100;while(Active(view)&&safety-->0){if(view.DialogueTyping)view.AdvanceDialogue();Call(view,"TickDialogueSpeech",120f);}
            Need(safety>0&&!Active(view)&&Modal(view)!=null,"finishing an explanation keeps the real decision open");
            Need(Modal(view).GetComponentsInChildren<Button>().Any(button=>button.name==choice&&button.IsInteractable()),"the confirmation is still an explicit player choice: "+choice);
            Need(Economy(view)==before&&!D.B(Map(view.Model.State,"flags"),skippedFlag),"reading cannot confirm a refusal or spend supplies");
            Call(view,"CloseModal");
        }
        static void PersistentChoiceSpeech(ShelterView view,string choice)
        {
            Need(Active(view),"fresh encounter/stage uses sequential speech");string before=Economy(view);int safety=100;
            while(Active(view)&&safety-->0){if(view.DialogueTyping)view.AdvanceDialogue();Call(view,"TickDialogueSpeech",120f);}
            Need(safety>0&&Modal(view)!=null,"finishing the speech preserves the encounter/stage");
            Need(Modal(view).GetComponentsInChildren<Button>().Any(button=>button.name==choice&&button.IsInteractable()),"real story choice remains available: "+choice);
            Need(Economy(view)==before,"speech cannot execute an encounter or finale decision");
        }
        public static void Run()
        {
            GameObject root=null;float oldVolume=AudioListener.volume;bool success=false;
            try
            {
                AudioListener.volume=0;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Outcome speech acceptance");var view=root.AddComponent<ShelterView>();root.SendMessage("Start");view.BeginGame();
                string speech="Я закончил проверку и записал, что увидел.\n\nВера: «Теперь проверим следующий предмет».\n\nFINAL_RESULT_MARKER — это последняя отдельная реплика.";
                FreshResult(view,"ShowMainlineResult","Проверка",speech);
                FreshResult(view,"ShowHouseOutcome",speech+" Дом.");
                FreshResult(view,"ShowStoryPumpResult",speech+" Насос.");
                FreshResult(view,"ShowStoryWaterResult",speech+" Вода.");
                view.Model.LastSceneResult["text"]=speech+" Кампания.";
                FreshResult(view,"ShowCampaignOutcome");
                FreshResult(view,"InspectDevelopment","unknown_outcome_smoke_source");
                FreshResult(view,"ShowWorldMainlineClueResult","vera",speech+" Уточнение.");
                Call(view,"ShowHouseOutcome",speech+" Автоматическое чтение.");AutoFinish(view);
                string beforeRefusal=Economy(view);Call(view,"HouseAction","unknown_outcome_smoke_action",false);
                Need(Economy(view)==beforeRefusal,"a refused house action remains atomic");Finish(view);
                ChoiceExplanation(view,"OpenStoryPumpRefusal","Story pump refuse","story_pump_skipped");
                ChoiceExplanation(view,"OpenStoryWaterRefusal","Story water refuse","story_water_skipped");
                ChoiceExplanation(view,"OpenNightPreparationRefusal","Night preparation refuse: fuel","night_preparation_fuel_skipped","fuel");
                ChoiceExplanation(view,"OpenNightPreparationRefusal","Night preparation refuse: rations","night_preparation_rations_skipped","rations");

                var flags=Map(view.Model.State,"flags");flags["story_pump_done"]=true;flags["story_water_done"]=true;
                flags["story_pump_outcome"]="STALE_PUMP_HISTORY "+speech;flags["story_water_outcome"]="STALE_WATER_HISTORY "+speech;
                Call(view,"OpenStoryPumpOutcome");Need(!Visible(view).Contains("STALE_PUMP_HISTORY")&&!Active(view),"revisiting a prepared pump shows a short current status");
                Call(view,"OpenStoryWaterOutcome");Need(!Visible(view).Contains("STALE_WATER_HISTORY")&&!Active(view),"revisiting prepared water does not replay the old result");
                flags["night_preparation_flow"]=true;flags["night_preparation_applied"]=true;flags["night_preparation_outcome"]="STALE_NIGHT_PREPARATION "+speech;
                Call(view,"OpenNightPreparationSummary");Need(!Visible(view).Contains("STALE_NIGHT_PREPARATION")&&!Active(view),"completed preparation summary lists current costs without replaying old speech");

                flags["mainline_enabled"]=true;
                Map(view.Model.State,"npcs")["outcome_smoke_person"]=new Dictionary<string,object>{{"id","outcome_smoke_person"},{"name","Свидетель"},{"status","resident"},{"role","Житель"},{"current_task",""},{"current_dialogue",new Dictionary<string,object>{{"text","STALE_MAINLINE_HISTORY "+speech}}}};
                Need((bool)Call(view,"RenderMainlinePerson","outcome_smoke_person"),"fallback mainline person renders its current status");
                Need(!Visible(view).Contains("STALE_MAINLINE_HISTORY")&&!Active(view),"resident revisit cannot turn an old action result into fresh speech");
                flags["mainline_enabled"]=false;

                Call(view,"FirstDaysAction","clock",null);
                Need(D.B(flags,"clock_seen"),"the real first-days action committed its clock observation");Finish(view);

                var modernization=Map(view.Model.State,"modernization");
                modernization["returning"]=new Dictionary<string,object>{{"id","outcome_return"},{"entity_id","vera"},{"character_id","vera"},{"asked",new List<object>{"password"}},{"last_answer",speech+" Возвращение."}};
                string oldIntroduction=D.S(view.Model.ReturningEncounter(),"text");
                Call(view,"ShowReturningEncounter");Need(!Visible(view).Contains(oldIntroduction),"a new answer replaces the encounter introduction instead of stacking beneath it");
                PersistentChoiceSpeech(view,"Returning action: return_admit");
                Need(Map(modernization,"returning").Count>0,"reading cannot resolve the returning encounter");
                Call(view,"ShowReturningEncounter");Need(!Active(view)&&!Visible(view).Contains("FINAL_RESULT_MARKER"),"reopening the returning encounter does not repeat its consumed answer");
                modernization["returning"]=new Dictionary<string,object>();

                var route=D.Map(D.List(D.Get(Map(Map(view.Model.Content,"modernization"),"finale"),"routes")).First());
                modernization["finale"]=new Dictionary<string,object>{{"route",D.S(route,"id")},{"status","active"},{"completed",new List<object>()},{"last_text","STALE_FINALE_COMPLETION"}};
                var stage=Map(view.Model.FinaleSnapshot(),"stage");
                string progress=Json.Stringify(Map(modernization,"finale"));
                Call(view,"ShowFinaleStage");Need(!Visible(view).Contains("STALE_FINALE_COMPLETION"),"a finale stage never stacks the previous completion under its new text");
                PersistentChoiceSpeech(view,"Choice: "+D.S(stage,"completion","Выполнить"));
                Need(Json.Stringify(Map(modernization,"finale"))==progress,"automatic reading does not commit a finale step");
                success=true;Debug.Log("OUTCOME_SPEECH_SMOKE_OK: "+checks+" checks; shared sequential results, automatic return, preserved economy and short completed-object revisits");
            }
            catch(Exception error){Debug.LogException(error);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);AudioListener.volume=oldVolume;}
            EditorApplication.Exit(success?0:1);
        }
    }
}
#endif
