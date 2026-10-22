#if UNITY_EDITOR
using System;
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
    public static class PrologueSlidesSmoke
    {
        const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        static int checks,failures;
        static readonly List<string> report=new List<string>();
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(Hidden).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static T Field<T>(ShelterView view,string name)=>(T)typeof(ShelterView).GetField(name,Hidden).GetValue(view);
        static Dictionary<string,object> Flags(ShelterView view)=>D.Map(D.Get(view.Model.State,"flags"));
        static void Need(bool ok,string description){checks++;if(!ok)failures++;report.Add((ok?"PASS ":"FAIL ")+description);}
        static void Command(ShelterView view,string action,params object[] pairs)
        {
            var payload=new Dictionary<string,object>();for(int i=0;i<pairs.Length;i+=2)payload[(string)pairs[i]]=pairs[i+1];
            var result=view.Model.Perform(action,payload);if(!result.Ok)throw new Exception(action+": "+result.Message);
        }
        static Text Line(ShelterView view)=>Field<Text>(view,"prologueNarrator");
        static string Speaker(ShelterView view)=>Field<Text>(view,"prologueSpeechSpeaker").text;
        public static void Run()
        {
            GameObject root=null;checks=failures=0;report.Clear();int exit=1;
            try
            {
                AudioListener.volume=0;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Prologue one speaker at a time regression");var view=root.AddComponent<ShelterView>();Call(view,"Start");
                Call(view,"PrepareAuthoredPrologue");Call(view,"ShowPrologueScene",0);
                var modal=Field<GameObject>(view,"modalUI");
                Need(modal.GetComponentsInChildren<ScrollRect>(true).Length==0,"prologue has no scrolling speech surface");
                bool hasAdvance=typeof(ShelterView).GetMethods(Hidden).Any(m=>m.Name=="AdvancePrologueSpeech"&&m.GetParameters().Length==0);
                Need(hasAdvance,"prologue supports explicit advancement of one speech block");
                if(hasAdvance)
                {
                    Need(Line(view).text.Contains("Четыре года"),"initial context is its own block");
                    Command(view,"prologue_tune","value",.64d);Command(view,"prologue_signal","seconds",1.5d);Call(view,"UpdateAuthoredPrologue");
                    Need(Line(view).text.Contains("Четыре года")&&!Line(view).text.Contains("Всем выжившим"),"receiving a signal does not pile broadcast onto unread context");
                    Call(view,"AdvancePrologueSpeech");
                    Need(Speaker(view)=="Из эфира"&&Line(view).text.Contains("Всем выжившим")&&!Line(view).text.Contains("Вера:")&&!Line(view).text.Contains("Я нажал"),"broadcast is one separate speech block");
                    Call(view,"AdvancePrologueSpeech");
                    Need(Speaker(view)=="Вера"&&Line(view).text.Contains("Так раньше")&&!Line(view).text.Contains("Всем выжившим")&&!Line(view).text.Contains("Я нажал"),"Vera replaces the broadcast instead of appearing underneath");
                    string path=Path.GetFullPath(".runtime/opening-playability/radio-mid-speech.json");
                    Need(view.Model.SaveGame(path),"save during Vera's speech");
                    Call(view,"AdvancePrologueSpeech");
                    Need(Speaker(view)=="Я"&&Line(view).text.Contains("Я нажал передачу")&&!Line(view).text.Contains("Так раньше"),"hero replaces Vera as the third distinct block");
                    Need(!D.B(Flags(view),"opening_bunker_coordinates_shared"),"reply is not committed before the hero block has finished");
                    Need(view.Model.LoadGame(path),"reload mid-speech save");Call(view,"ShowPrologueScene",0);
                    Need(Speaker(view)=="Вера"&&Line(view).text.Contains("Так раньше"),"load resumes the exact speech block");
                    Call(view,"AdvancePrologueSpeech");Call(view,"AdvancePrologueSpeech");
                    Need(D.B(Flags(view),"opening_bunker_coordinates_shared"),"finishing the hero block commits the real reply");
                    Need(modal!=Field<GameObject>(view,"modalUI"),"old modal was replaced during load");
                    modal=Field<GameObject>(view,"modalUI");
                    Need(!Line(view).gameObject.activeInHierarchy&&modal.GetComponentsInChildren<Slider>().Length==1,"all speech disappears while radio controls remain");
                    Need(Field<Button>(view,"prologueNext").interactable,"clean radio screen permits the next scene");
                    string before=Json.Stringify(view.Model.State);Call(view,"AdvancePrologueSpeech");
                    Need(Json.Stringify(view.Model.State)==before,"cleared speech cannot repeat reply effects");
                    Call(view,"ShowPrologueScene",0);Need(!Line(view).gameObject.activeInHierarchy,"reopening completed radio does not replay old words");
                    Need(Line(view).GetComponentInParent<ScrollRect>()==null,"new speech has no scroll parent");
                    Need(view.Model.LoadGame(path),"restore Vera page for automatic reading regression");Call(view,"ShowPrologueScene",0);
                    Call(view,"UpdatePrologueSpeech",.5f);Need(Speaker(view)=="Вера","a new block stays visible long enough to read");
                    Call(view,"UpdatePrologueSpeech",200f);Need(Speaker(view)=="Я","reading time advances to the next speaker automatically");
                    Call(view,"UpdatePrologueSpeech",200f);Need(!Field<bool>(view,"prologueSpeechActive")&&Line(view).text=="","automatic finish also removes the last block");
                    string settled=Json.Stringify(view.Model.State);Call(view,"UpdatePrologueSpeech",200f);
                    Need(Json.Stringify(view.Model.State)==settled&&D.I(Flags(view),"opening_prologue_step")==0,"automatic speech completion does not skip gameplay or repeat effects");
                    Call(view,"ShowPrologueScene",1);
                    Need(Speaker(view)=="Денис"&&Line(view).text.StartsWith("«Найдёте дом"),"hatch conversation starts with one speaker");
                    Call(view,"AdvancePrologueSpeech");Need(Speaker(view)=="Я"&&!Line(view).text.Contains("Денис:"),"hatch reply replaces the previous speaker");
                    for(int i=0;i<16&&Field<bool>(view,"prologueSpeechActive");i++)Call(view,"AdvancePrologueSpeech");
                    Need(!Line(view).gameObject.activeInHierarchy&&Field<Text>(view,"prologueStatus").gameObject.activeInHierarchy,"completed hatch speech leaves only the current gesture hint");
                    Need(!Field<Button>(view,"prologueNext").interactable,"reading hatch speech does not complete its physical mechanism");
                }
                exit=failures==0?0:1;
            }
            catch(Exception error){report.Add("SMOKE_ERROR "+error);exit=2;}
            finally
            {
                if(root!=null)UnityEngine.Object.DestroyImmediate(root);
                report.Add("PrologueSlidesSmoke: "+checks+" checks, "+failures+" failures; exit="+exit);
                Directory.CreateDirectory(".runtime/opening-playability");File.WriteAllLines(".runtime/opening-playability/slides-smoke.txt",report);
                foreach(string line in report)Debug.Log(line);
                if(exit==0)Debug.Log("PROLOGUE_SLIDES_SMOKE_OK");
            }
            EditorApplication.Exit(exit);
        }
    }
}
#endif
