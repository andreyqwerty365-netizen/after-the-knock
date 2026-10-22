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
    public static class DialogueSpeechLifecycleSmoke
    {
        const BindingFlags Access=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
        static int checks,failures;
        static readonly List<string> report=new List<string>();
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(Access).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static T Field<T>(ShelterView view,string name)=>(T)typeof(ShelterView).GetField(name,Access).GetValue(view);
        static bool Active(ShelterView view)
        {var property=typeof(ShelterView).GetProperty("DialogueSpeechActive");return property!=null?(bool)property.GetValue(view):view.DialogueTyping||view.DialogueHasNext;}
        static void Need(bool ok,string label){checks++;if(!ok)failures++;string line=(ok?"PASS: ":"FAIL: ")+label;report.Add(line);Debug.Log(line);}
        static Text Line(ShelterView view)
        {var body=(RectTransform)Call(view,"Overlay","npc",760f);return (Text)Call(view,"Paragraph",body,"",21);}
        static void Drain(ShelterView view){for(int i=0;i<100&&Active(view);i++)view.AdvanceDialogue();}
        static bool Transient(ShelterView view,Text line,string speaker,string text,Action done)
        {
            var method=typeof(ShelterView).GetMethod("MakeTransientDialogue",Access);
            if(method==null){Need(false,"transient dialogue callback API exists");return false;}
            method.Invoke(view,new object[]{line,speaker,text,done});return true;
        }
        public static void Run()
        {
            GameObject root=null;string save=null;float volume=AudioListener.volume;int exit=1;
            checks=failures=0;report.Clear();
            try
            {
                AudioListener.volume=0;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Dialogue speech lifecycle regression");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.Model.NewGame();
                Need(typeof(ShelterView).GetProperty("DialogueSpeechActive")!=null,"active speech includes its final revealed block");
                string source="Вера: «Проверим воду». Герой: «Спущусь в подвал».";
                var line=Line(view);Call(view,"MakeDialogue",line,"vera",source,false);
                var pages=Field<List<string>>(view,"dialoguePages");
                Need(pages!=null&&pages.Count>=2&&!pages.Any(page=>page.Contains("Вера:")&&page.Contains("Герой:")),"one current block never combines different speakers");
                bool wasTyping=view.DialogueTyping;view.AdvanceDialogue();
                Need(!wasTyping||Active(view)&&!view.DialogueTyping,"first manual action reveals current block without skipping it");
                Drain(view);Need(!Active(view)&&view.CurrentDialogueText==""&&!line.gameObject.activeSelf,"last manual advance clears and collapses old speech");
                line=Line(view);Call(view,"MakeDialogue",line,"vera",source,false);
                Need(!Active(view)&&view.CurrentDialogueText=="","reopening a consumed source shows choices without replaying its last page");
                line=Line(view);Call(view,"MakeDialogue",line,"vera","Этот ответ уже был прочитан.",true);
                Need(!Active(view)&&view.CurrentDialogueText=="","alreadyRead immediately clears speech rather than restoring old final page");

                save=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".runtime","opening-playability","speech-consumed-"+Guid.NewGuid().ToString("N")+".json"));Directory.CreateDirectory(Path.GetDirectoryName(save));
                Need(view.Model.SaveGame(save)&&view.Model.LoadGame(save),"consumed presentation state survives real save and load");
                line=Line(view);Call(view,"MakeDialogue",line,"vera",source,false);
                Need(!Active(view)&&view.CurrentDialogueText=="","loaded consumed key suppresses old speech without deleting history");
                line=Line(view);Call(view,"MakeDialogue",line,"lev",source,false);Need(Active(view),"another actual speaker is a fresh speech");Drain(view);
                view.Model.NewGame();line=Line(view);Call(view,"MakeDialogue",line,"vera",source,false);
                Need(Active(view),"new playthrough does not inherit consumed keys");Drain(view);

                int done=0,chosen=0;line=Line(view);var button=new GameObject("Real choice stays manual",typeof(RectTransform),typeof(Button)).GetComponent<Button>();button.transform.SetParent(line.transform.parent,false);button.onClick.AddListener(()=>chosen++);
                if(Transient(view,line,"lev","Лев: «Первый блок».\n\nГерой: «Второй блок».",()=>{Need(line.text==""&&!line.gameObject.activeSelf,"completion callback runs after clearing speech");done++;}))
                {
                    Need(done==0,"fresh transient callback waits for final block");Drain(view);
                    Need(done==1&&chosen==0&&button.gameObject.activeSelf,"completion happens once and leaves real choices unselected");
                }
                line=Line(view);int empty=0;
                if(Transient(view,line,"","",()=>empty++))Need(empty==1&&!Active(view)&&line.text=="","empty speech clears and completes once");
                line=Line(view);int absent=0;
                if(Transient(view,line,null,null,()=>absent++))Need(absent==1&&!Active(view)&&line.text=="","null speaker and source complete safely without a placeholder");
                line=Line(view);int cancelled=0;
                if(Transient(view,line,"vera","Непрочитанная отменённая реплика.",()=>cancelled++))
                {
                    Call(view,"CloseModal");Need(!Active(view)&&cancelled==0,"closing an unfinished panel cancels speech without running its completion action");
                }

                line=Line(view);Call(view,"MakeDialogue",line,"vera","Короткая свежая реплика для таймера.",false);Call(view,"CompleteTyping");
                var tick=typeof(ShelterView).GetMethod("TickDialogueSpeech",Access);
                if(tick==null)Need(false,"shared reading clock is wired into normal dialogue");
                else{tick.Invoke(view,new object[]{30f});Need(!Active(view)&&view.CurrentDialogueText=="","read duration automatically consumes final speech without selecting actions");}
                exit=failures==0?0:1;
            }
            catch(Exception error){report.Add("SMOKE_ERROR: "+error);Debug.LogException(error);exit=2;}
            finally
            {
                report.Add("DialogueSpeechLifecycleSmoke: "+checks+" checks, "+failures+" failures; exit="+exit);
                string log=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".runtime","opening-playability","dialogue-lifecycle-smoke.txt"));Directory.CreateDirectory(Path.GetDirectoryName(log));File.WriteAllLines(log,report);
                if(root!=null)UnityEngine.Object.DestroyImmediate(root);if(save!=null)foreach(string suffix in new[]{"",".bak"})if(File.Exists(save+suffix))File.Delete(save+suffix);AudioListener.volume=volume;
            }
            if(exit==0)Debug.Log("DIALOGUE_SPEECH_LIFECYCLE_SMOKE_OK: semantic blocks, final clear, durable consumed sources, choices, transient callbacks, reading clock");
            EditorApplication.Exit(exit);
        }
    }
}
#endif
