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
    public static class MainlinePresentationSmoke
    {
        static GameObject Modal(ShelterView view)=>(GameObject)typeof(ShelterView).GetField("modalUI",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static string Copy(ShelterView view)=>string.Join("\n",Modal(view).GetComponentsInChildren<Text>().Select(t=>t.text));
        static void Click(ShelterView view,string name)
        {
            var button=Modal(view).GetComponentsInChildren<Button>().SingleOrDefault(b=>b.name==name);
            MainlinePresentationFixture.Need(button!=null&&button.interactable,"available presentation button "+name);
            button.onClick.Invoke();Canvas.ForceUpdateCanvases();
        }
        static void Layout(ShelterView view)
        {
            Canvas.ForceUpdateCanvases();var modal=Modal(view);var scroll=modal.GetComponentInChildren<ScrollRect>();
            MainlinePresentationFixture.Need(scroll!=null&&scroll.viewport.rect.height>50,"overlay has a readable scrolling viewport");
            foreach(var button in modal.GetComponentsInChildren<Button>())
                MainlinePresentationFixture.Need(button.GetComponent<RectTransform>().rect.height>=34,"usable target "+button.name);
        }
        static void OpeningConversation(ShelterView view)
        {
            MainlinePresentationFixture.Need(OpeningSystem.Active(view.Model.State)&&view.Model.MainlineEnabled,"mainline opening is still active");
            view.OpenNpc("vera");var buttons=Modal(view).GetComponentsInChildren<Button>(true);
            var sit=buttons.FirstOrDefault(b=>b.name=="Conversation question: sit"&&b.interactable);
            MainlinePresentationFixture.Need(sit!=null,"initial Vera retains her actual opening question: sit");
            var line=Modal(view).GetComponentsInChildren<DialogueRevealInput>(true).FirstOrDefault();
            MainlinePresentationFixture.Need(line!=null&&line.FullText.Contains("Денис"),"initial Vera renders the authored opening greeting");
            sit.onClick.Invoke();view.OpenNpc("vera");
            MainlinePresentationFixture.Need(Modal(view).GetComponentsInChildren<Button>(true).Any(b=>b.name=="Conversation question: plan"&&b.interactable),"Vera discusses the plan after sitting together");
        }
        public static void Run()
        {
            GameObject root=null;bool success=false;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Mainline presentation acceptance");var view=root.AddComponent<ShelterView>();root.SendMessage("Start");
                MainlinePresentationFixture.Opening(view.Model);view.BeginGame();OpeningConversation(view);
                MainlinePresentationFixture.Radio(view.Model);view.OpenMainlinePoint("radio");Layout(view);
                Click(view,"Mainline action: bunker_windows:bunker_truth");
                MainlinePresentationFixture.Need(D.S(view.Model.MainlineSnapshot(),"id")=="early_facts"&&Copy(view).Contains("Денис"),"radio action presents the reply and advances");Layout(view);
                MainlinePresentationFixture.RescueContract(view.Model);view.OpenMainlinePoint("door");
                Click(view,"Mainline action: rescue_contract:sign_rescue_contract");view.OpenMainlinePoint("map");Layout(view);
                MainlinePresentationFixture.Need(Copy(view).Contains("22:00")&&D.S(view.Model.MainlineSnapshot(),"id")=="rescue_departure","map shows departure under the signed contract");
                bool denisSeen=false;int decisions=1;
                while(D.S(view.Model.State,"ending")==""&&decisions<24)
                {
                    var stage=view.Model.MainlineSnapshot();string id=D.S(stage,"id");
                    if(D.List(D.Get(stage,"actions")).Select(D.Map).All(a=>!D.B(a,"available")))
                    {
                        int before=(D.I(view.Model.State,"day")-1)*1440+D.I(view.Model.State,"minute");
                        view.OpenMainlinePlan();Click(view,"Choice: Дождаться назначенного времени");decisions++;
                        int after=(D.I(view.Model.State,"day")-1)*1440+D.I(view.Model.State,"minute");
                        MainlinePresentationFixture.Need(after>before||D.S(view.Model.State,"ending")=="mainline_round","waiting advances the clock or finishes the round");continue;
                    }
                    view.OpenMainlinePoint(D.S(stage,"room"));Click(view,MainlinePresentationFixture.ActionButton(view.Model));
                    decisions++;
                    MainlinePresentationFixture.Need(D.List(D.Get(D.Map(D.Get(view.Model.State,"mainline_state")),"completed")).Contains(id+":"+D.S(D.List(D.Get(stage,"actions")).Select(D.Map).First(),"id")),"completed UI choice "+id);
                    if(id=="rescue_return")
                    {
                        view.OpenNpc("denis");Layout(view);var portrait=Modal(view).GetComponentsInChildren<Image>().SingleOrDefault(i=>i.name=="Conversation illustration");
                        MainlinePresentationFixture.Need(Copy(view).Contains("Денис")&&portrait!=null&&portrait.sprite!=null&&portrait.sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.RoomPath("denis")),"rescued Denis renders with his mapped portrait");denisSeen=true;
                    }
                }
                MainlinePresentationFixture.Need(denisSeen,"real return creates the rescued character");MainlinePresentationFixture.ConfirmFinished(view.Model);
                MainlinePresentationFixture.Need(view.Model.SaveGame("tests/artifacts/mainline-presentation/smoke-completed.save.json"),"completed UI progression saves");
                Debug.Log("MAINLINE_PRESENTATION_SMOKE_OK: canonical opening, radio and rescue buttons, timed wait, Denis portrait and completed progression; decisions="+decisions);success=true;
            }
            catch(Exception error){Debug.LogException(error);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
            EditorApplication.Exit(success?0:1);
        }
    }
}
#endif
