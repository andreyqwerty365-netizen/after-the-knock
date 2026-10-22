#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public static class LateHostSpeechLifecycleSmoke
    {
        const BindingFlags Access=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        static readonly List<string> report=new List<string>();static int checks,failures;
        static object Call(ShelterView view,string method,params object[] args)=>typeof(ShelterView).GetMethods(Access).Single(m=>m.Name==method&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static T Field<T>(ShelterView view,string name)=>(T)typeof(ShelterView).GetField(name,Access).GetValue(view);
        static Dictionary<string,object> Flags(ShelterView view)=>D.Map(D.Get(view.Model.State,"flags"));
        static void Need(bool ok,string label){checks++;if(!ok)failures++;string line=(ok?"PASS: ":"FAIL: ")+label;report.Add(line);Debug.Log(line);}
        static void Drain(ShelterView view){for(int i=0;i<200&&view.DialogueSpeechActive;i++)view.AdvanceDialogue();}
        static void Answers(ShelterView view,GameObject choices)
        {if(choices==null)return;var routine=(IEnumerator)Call(view,"AfterTyping",choices);for(int i=0;i<4&&routine.MoveNext();i++){} }
        static void Door(ShelterView view)
        {var door=view.World.Points["door"].GetComponentInChildren<Collider>();view.World.Eye.transform.position=door.bounds.center+Vector3.back;}
        static GameObject Choices(ShelterView view)=>Field<RectTransform>(view,"modalBody").GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Visitor response options")?.gameObject;
        static Button Decision(ShelterView view,string stage,string action)=>Field<RectTransform>(view,"modalBody").GetComponentsInChildren<Button>(true).FirstOrDefault(b=>b.name=="Mainline action: "+stage+":"+action);
        public static void Run()
        {
            GameObject root=null;float volume=AudioListener.volume;int exit=1;checks=failures=0;report.Clear();
            try
            {
                AudioListener.volume=0;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Late host speech and NPC bypass regression");var view=root.AddComponent<ShelterView>();Call(view,"Start");MainlinePresentationFixture.Opening(view.Model);MainlinePresentationFixture.LateHost(view.Model,"host_first");Door(view);
                var stage=view.Model.MainlineSnapshot();var action=D.Map(D.List(D.Get(stage,"actions")).First());string result=D.S(action,"result"),actionId=D.S(action,"id");
                string stock=Json.Stringify(D.Get(view.Model.State,"resources"));int minute=D.I(view.Model.State,"minute");Call(view,"OpenLateHostAtDoor");
                Need(view.DialogueSpeechActive,"late host starts fresh spoken sequence at actual door");
                Need(Field<string>(view,"dialogueSource")==result,"whole authored host exchange belongs to one semantic sequence");
                Drain(view);Answers(view,Choices(view));
                Need(!view.DialogueSpeechActive&&view.CurrentDialogueText=="","last host block is cleared without a second page layer");
                Need(!Field<RectTransform>(view,"modalBody").GetComponentsInChildren<Button>(true).Any(b=>b.GetComponentInChildren<Text>()?.text=="Продолжить разговор"),"no separate Continue conversation pager survives speech completion");
                var commit=Decision(view,"host_first",actionId);Need(commit!=null&&commit.gameObject.activeInHierarchy,"real host decision is offered after the complete speech");
                Need(D.S(D.Map(D.Get(view.Model.State,"mainline_state")),"stage")=="host_first"&&stock==Json.Stringify(D.Get(view.Model.State,"resources"))&&minute==D.I(view.Model.State,"minute"),"reading host blocks never commits the real choice or spends its price");
                Call(view,"CloseModal");Call(view,"OpenLateHostAtDoor");Answers(view,Choices(view));
                Need(!view.DialogueSpeechActive&&view.CurrentDialogueText==""&&Decision(view,"host_first",actionId)!=null,"reopening consumed host speech goes directly to the real decision");

                MainlinePresentationFixture.LateHost(view.Model,"pharmacy_hint");Door(view);Call(view,"OpenLateHostAtDoor");
                for(int i=0;i<100&&view.DialogueSpeechActive;i++){Call(view,"CompleteTyping");Call(view,"TickDialogueSpeech",60f);}
                Answers(view,Choices(view));
                Need(!view.DialogueSpeechActive&&D.S(D.Map(D.Get(view.Model.State,"mainline_state")),"stage")=="pharmacy_hint","host speech also advances automatically while its plot choice remains pending");

                // A focused already-recorded clue state, not a natural campaign walkthrough.
                D.Map(D.Get(view.Model.State,"mainline_state"))["stage"]="early_facts";var lev=D.Map(D.Get(D.Map(D.Get(view.Model.State,"npcs")),"lev"));lev["status"]="outside";lev["location"]="outside";Flags(view)["mainline_contact_lev"]=true;Flags(view)["mainline_clue_lev"]=true;
                var clue=MainlineSystem.ClueOptions(view.Model.State,MainlineSystem.Stage(view.Model.State,view.Model.Content),"lev").First();string oldReply=D.S(clue,"reply");Door(view);
                Need((bool)Call(view,"TryOpenWorldMainlinePerson","lev"),"recorded outside clue opens its compact NPC status");
                Need(!Field<RectTransform>(view,"modalBody").GetComponentsInChildren<Text>(true).Any(text=>text.text==oldReply),"reopening an old clue does not print its saved reply again");

                Call(view,"Overlay","npc",760f);view.Act("not_an_actual_action");view.Act("not_an_actual_action");
                Need(Field<RectTransform>(view,"modalBody").GetComponentsInChildren<Text>(true).Count(text=>text.name=="Action refusal")<=1,"repeated refused actions replace one speech line instead of accumulating paragraphs");
                Drain(view);Need(!view.DialogueSpeechActive&&!Field<RectTransform>(view,"modalBody").GetComponentsInChildren<Text>().Any(text=>text.name=="Action refusal"&&!string.IsNullOrWhiteSpace(text.text)),"refusal disappears after reading");

                string endingId=D.S(D.Map(D.List(D.Get(view.Model.Content,"endings")).First()),"id");view.Model.State["ending_text"]="Первое важное последствие.\n\nВторое важное последствие.";Call(view,"CloseModal");Call(view,"ShowEnding",endingId);
                Need(view.DialogueSpeechActive,"important ending begins as unread speech instead of an instantly disposable wall of text");
                var endingChoices=Field<RectTransform>(view,"modalBody").GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Ending actions")?.gameObject;
                Need(endingChoices!=null&&!endingChoices.activeSelf,"ending menu waits until every ending block has been read");
                Drain(view);Answers(view,endingChoices);
                Need(!view.DialogueSpeechActive&&view.CurrentDialogueText==""&&endingChoices!=null&&endingChoices.activeSelf,"ending clears its read text and offers manual final menu");
                exit=failures==0?0:1;
            }
            catch(Exception error){report.Add("SMOKE_ERROR: "+error);Debug.LogException(error);exit=2;}
            finally
            {
                report.Add("LateHostSpeechLifecycleSmoke: "+checks+" checks, "+failures+" failures; exit="+exit);string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".runtime","opening-playability","late-host-speech-smoke.txt"));Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllLines(path,report);if(root!=null)UnityEngine.Object.DestroyImmediate(root);AudioListener.volume=volume;
            }
            if(exit==0)Debug.Log("LATE_HOST_SPEECH_LIFECYCLE_SMOKE_OK: complete host speech, manual plot choices, compact clue revisit, refusal replacement, ending lifecycle");EditorApplication.Exit(exit);
        }
    }
}
#endif
