#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class PrologueRadioSmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        static void Call(ShelterView view,string method,params object[] args){typeof(ShelterView).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,args);}
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                BasementConcreteTextureImport.Prepare();BunkerDoorImport.EnsureImported();
                var root=new GameObject("Radio acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");Call(view,"ShowIntro");Call(view,"FinishCinematicCard");Canvas.ForceUpdateCanvases();
                var words=root.GetComponentsInChildren<Text>();
                Need(!words.Any(t=>t.text.Contains("ДО ПЕРВОГО СТУКА")),"Prologue has no numbered lesson header");
                Need(!words.Any(t=>t.text.Contains("Последние пайки")||t.text.Contains("Четыре года в бункере")),"Radio scene must not repeat the preceding title card");
                var stage=root.GetComponentInChildren<BunkerPrologueStage>();
                var grip=stage.GetType().GetProperty("TuningDial")?.GetValue(stage) as Transform;
                Need(grip!=null&&grip.GetComponentsInChildren<MeshFilter>().Any(m=>m.name.Contains("transceiver_dial")),"Rotation must drive the imported radio dial itself");
                var initial=grip.rotation;var position=grip.position;
                view.Model.Perform("prologue_tune",new System.Collections.Generic.Dictionary<string,object>{{"value",.64d}});typeof(BunkerPrologueStage).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(stage,null);
                Need(Quaternion.Angle(initial,grip.rotation)>30&&Vector3.Distance(position,grip.position)<.001f,"Frequency rotates the dial about its own centre");
                var drag=root.GetComponentsInChildren<ItemRotationInput>().Single();Need(drag.Pivot==grip,"Player rotates the actual dial with the pointer");
                drag.Turn(-36);Need(D.F(D.Map(D.Get(view.Model.State,"flags")),"opening_prologue_tuning")<.64,"Dial supports reverse fine tuning");
                var narration=root.GetComponentsInChildren<Text>().Single(t=>t.name=="Prologue first-person narration");
                var narrator=narration.GetComponent<PrologueTextReveal>();narrator.AnimateInEditor=true;string originalNarration=narration.text;
                narrator.Set(narration,"Unread original narration fixture");narrator.Set(narration,originalNarration);
                Call(view,"AuthoredPrologueAction","prologue_tune",new System.Collections.Generic.Dictionary<string,object>{{"value",.64d}});
                view.Model.Perform("prologue_signal",new System.Collections.Generic.Dictionary<string,object>{{"seconds",1.5d}});Call(view,"UpdateAuthoredPrologue");Canvas.ForceUpdateCanvases();
                Need((string)typeof(PrologueTextReveal).GetField("full",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(narrator)==originalNarration&&!narrator.IsComplete&&!D.B(D.Map(D.Get(view.Model.State,"flags")),"opening_bunker_coordinates_shared"),"Complete broadcast preserves unread original background and defers the reply");
                Call(view,"AdvancePrologueSpeech");Need(narrator.IsComplete&&narration.text==originalNarration,"First press reveals the current speech without skipping it");
                Call(view,"AdvancePrologueSpeech");narrator.Complete();
                var source=root.GetComponentsInChildren<Text>().Single(t=>t.name=="Prologue caption source");
                Need(source.text=="Из эфира"&&narration.text.Contains("Всем выжившим")&&!narration.text.Contains("Я нажал"),"Broadcast is the only active speech");
                Need(narration.GetComponentInParent<ScrollRect>()==null,"Speech has no scrolling history");
                Call(view,"AdvancePrologueSpeech");narrator.Complete();Need(source.text=="Вера"&&!narration.text.Contains("Всем выжившим"),"Vera replaces broadcast");
                Call(view,"AdvancePrologueSpeech");narrator.Complete();Need(source.text=="Я"&&narration.text.Contains("Я нажал"),"Hero replaces Vera");
                Call(view,"AdvancePrologueSpeech");Canvas.ForceUpdateCanvases();
                Need(!narration.gameObject.activeInHierarchy&&narration.text==""&&D.B(D.Map(D.Get(view.Model.State,"flags")),"opening_bunker_coordinates_shared"),"Finished speeches clear after committing the reply");
                var slider=root.GetComponentsInChildren<Slider>().Single(s=>s.name=="Prologue radio dial");Need(slider.handleRect.rect.height<=24,"Frequency marker stays inside the scale");
                Call(view,"ShowPrologueScene",1);Need(root.GetComponentsInChildren<ItemRotationInput>().Length==0&&root.GetComponentsInChildren<PrologueDoorInput>().Length==1,"Radio input is disposed before direct hatch input");
                Need(!root.GetComponentsInChildren<Text>().Any(t=>t.text.StartsWith("Потяни стопор вверх.")),"Door lesson is not repeated below Vera's dialogue");
                Call(view,"ShowPrologueScene",3);Need(root.GetComponentsInChildren<MainBreakerPartInput>().Length==2&&!root.GetComponentsInChildren<Button>().Any(b=>b.name=="Prologue arrival switch"),"Arrival replaces text switch with physical cover and lever");
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("PROLOGUE_RADIO_SMOKE_OK: physical bidirectional dial, separate speech blocks, cleared text, bounded frequency scale, scene cleanup");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif
