#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UIEventSystem=UnityEngine.EventSystems.EventSystem;

namespace AfterTheKnock
{
    public static class InteractionDesignSmoke
    {
        const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        static object Call(ShelterView view,string method,params object[] args)=>typeof(ShelterView).GetMethod(method,Private).Invoke(view,args);
        static void Need(bool value,string message){if(!value)throw new Exception("INTERACTION_DESIGN_FAIL: "+message);}
        public static void Run()
        {
            bool hadScale=PlayerPrefs.HasKey("text_scale");float oldScale=PlayerPrefs.GetFloat("text_scale",1);GameObject root=null;
            try
            {
                PlayerPrefs.SetFloat("text_scale",1);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Interaction design acceptance");var view=root.AddComponent<ShelterView>();Call(view,"Start");view.BeginGame();
                var body=(RectTransform)Call(view,"Overlay","interaction_design",760f);
                Need(root.GetComponentsInChildren<Image>().Any(i=>i.name=="Reading panel surface"),"Reading area has a bounded backdrop");
                Need(!root.GetComponentsInChildren<Button>().Any(b=>b.name=="Guide reopen"),"Modal does not inject a generic handbook link");
                var section=(RectTransform)Call(view,"InteractionSection",body,"Ответы");
                var choices=(RectTransform)Call(view,"InteractionChoices",section);int clicks=0;
                var first=(Button)Call(view,"Choice",choices,"Выслушать",(Action)(()=>clicks++),true,20);
                var second=(Button)Call(view,"Choice",choices,"Спросить о дороге",(Action)(()=>clicks++),false,20);
                Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(body);Canvas.ForceUpdateCanvases();
                Need(first.targetGraphic is Image,"Choice has a visible card surface");
                var a=first.GetComponent<RectTransform>();var b=second.GetComponent<RectTransform>();
                Need(a.rect.height>=44&&b.rect.height>=44,"Choices retain usable hit targets");
                Need(Mathf.Abs(a.anchoredPosition.y-b.anchoredPosition.y)<1&&Mathf.Abs(a.anchoredPosition.x-b.anchoredPosition.x)>100,"Short responses form two columns");
                ExecuteEvents.Execute(first.gameObject,new BaseEventData(UIEventSystem.current),ExecuteEvents.submitHandler);
                Need(clicks==1,"Keyboard submit invokes the actual choice exactly once");
                PlayerPrefs.SetFloat("text_scale",1.4f);
                var applySizing=typeof(PreferenceTextSize).GetMethod("Apply",Private);
                foreach(var sizing in root.GetComponentsInChildren<PreferenceTextSize>())applySizing.Invoke(sizing,null);
                LayoutRebuilder.ForceRebuildLayoutImmediate(body);Canvas.ForceUpdateCanvases();
                Need(first.GetComponentInChildren<Text>().fontSize==28,"Large text is applied to the actual response label");
                Need(Mathf.Abs(a.anchoredPosition.y-b.anchoredPosition.y)>40,"Large text switches to a single column");
                var line=(Text)Call(view,"Paragraph",section,"",20);string source="Уже прочитанная реплика остаётся на месте, когда меняется список ответов.";
                Call(view,"MakeDialogue",line,"vera",source,true);Canvas.ForceUpdateCanvases();
                Need(line.text==source,"Already read response is displayed immediately");
                Need(!(bool)typeof(ShelterView).GetField("typingActive",Private).GetValue(view),"Already read reply does not restart typing");
                Need(line.GetComponent<LayoutElement>().preferredHeight>=170,"Dialogue keeps its reading block height");
                PlayerPrefs.SetFloat("text_scale",1);body=(RectTransform)Call(view,"Overlay","npc",760f);Call(view,"PortraitAside","vera");
                Need(body.GetComponentInParent<ScrollRect>()==null,"Approved dialogue contains no scrolling viewport");
                var name=(Text)Call(view,"Heading",body,"Вера Соколова",48,(Color?)null);
                var answers=(RectTransform)Call(view,"InteractionChoices",body);
                var one=(Button)Call(view,"Choice",answers,"Ты тоже это слышала?",(Action)(()=>clicks++),true,20);
                var two=(Button)Call(view,"Choice",answers,"Кто живёт наверху?",(Action)(()=>clicks++),true,20);
                Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate(body);Canvas.ForceUpdateCanvases();
                Need(name.fontSize==26,"Conversation name uses the approved smaller size");
                var script=Resources.Load<Font>("Fonts/Caveat");Need(script!=null&&name.font==script,"Conversation name uses bundled Cyrillic handwriting");
                Need(Resources.Load<TextAsset>("Fonts/Caveat-OFL")!=null,"Handwriting ships with its license");
                Need(body.GetComponentsInChildren<Text>().Count(t=>t.text=="Вера Соколова")==1,"Name appears once");
                var portrait=root.GetComponentsInChildren<Image>().Single(i=>i.name=="Conversation illustration");
                Need(portrait.rectTransform.anchorMax.x<.49f&&portrait.rectTransform.anchorMax.y>.9f,"Large portrait occupies the left side");
                Need(!root.GetComponentsInChildren<Image>().Any(i=>i.name=="Conversation identity portrait"),"There is no duplicate small avatar");
                var reply=(Text)Call(view,"Paragraph",body,"",21);Call(view,"MakeDialogue",reply,"vera","Ночью здесь слышен каждый шаг.",true);
                Need(reply.fontSize==19&&reply.font==Resources.Load<Font>("Fonts/PTSerif"),"Reply uses bundled readable book serif");
                Need(Resources.Load<TextAsset>("Fonts/PTSerif-OFL")!=null,"Book serif ships with its license");
                Need(reply.color.r>.75f&&reply.color.g>.7f,"Reply retains light paper colour");
                var close=(Button)Call(view,"Choice",answers,"Закончить разговор",(Action)(()=>clicks++),false,18);
                var more=(Button)Call(view,"Choice",answers,"Другие темы",(Action)(()=>clicks++),false,18);
                Call(view,"RefreshConversationTextFit");Canvas.ForceUpdateCanvases();
                var panel=body.GetComponentInParent<ConversationPanelLayout>();panel.Refresh(true);Canvas.ForceUpdateCanvases();
                Need(!panel.ContentOverflow,"A short reply and its choices fit without clipping");float shortHeight=panel.GetComponent<RectTransform>().rect.height;
                Need(more.transform.IsChildOf(body)&&!close.transform.IsChildOf(body),"Topics remain in the body; close has its own footer");
                Need(((Image)one.targetGraphic).color.a<.01f,"Replies have no filled cards");
                var knot=one.transform.Find("Conversation answer knot").GetComponent<Image>();Need(knot.color.a<.01f,"Diamond is hidden at rest");
                ExecuteEvents.Execute(one.gameObject,new BaseEventData(UIEventSystem.current),ExecuteEvents.selectHandler);
                Need(knot.color.a>.99f&&((Image)one.targetGraphic).color.a<.01f,"Keyboard focus shows only the diamond");
                Need(one.transform.Find("Choice brass edge").GetComponent<Image>().color.a<.01f&&one.transform.Find("Hover underline").GetComponent<Image>().color.a<.01f,"Focused reply has no outline or underline");
                string longText="Ночью здесь слышен каждый шаг. Я различаю, когда ходит Лев: он всегда задерживается у лестницы. Но вчера шаги прошли мимо кухни и остановились прямо за дверью.\n\nЯ ждала, что кто-нибудь заговорит. Никто не сказал ни слова. Когда я открыла, коридор был пуст, а на полу остался мокрый след. За окнами в тот вечер не было дождя.";
                Call(view,"MakeDialogue",reply,"vera",longText,true);Call(view,"RefreshConversationTextFit");Canvas.ForceUpdateCanvases();panel.Refresh(true);
                Need(panel.GetComponent<RectTransform>().rect.height>shortHeight+40,"The same panel grows for a longer whole reply");
                Need(reply.text==longText,"An ordinary multi-paragraph reply remains whole");Need(!panel.ContentOverflow,"The long reply and buttons fit");
                var woods=panel.GetComponentsInChildren<DialogueWoodPanelGraphic>();Need(woods.Length==2&&woods.All(g=>g.mainTexture!=Texture2D.whiteTexture),"Frame and interior use two real wood textures");
                Need(woods.Single(g=>g.Frame).color.r<=.45f,"Frame is dark enough to leave the emphasis on pale text");
                foreach(var button in panel.GetComponentsInChildren<Button>()){var bounds=ConversationPanelLayout.ScreenBoundsOf(button.GetComponent<RectTransform>());Need(bounds.xMin>=0&&bounds.xMax<=Screen.width&&bounds.yMin>=0&&bounds.yMax<=Screen.height,"Every visible control stays on screen");}
                Call(view,"Kill",answers.gameObject);var replacement=(RectTransform)Call(view,"InteractionChoices",body);
                Call(view,"Choice",replacement,"Закончить разговор",(Action)(()=>clicks++),false,18);
                Call(view,"Choice",replacement,"Вернуться к разговору",(Action)(()=>clicks++),false,18);Call(view,"RefreshConversationTextFit");
                Need(panel.transform.Find("Conversation fixed footer").GetComponentsInChildren<Button>().Length==1,"Topic changes retain a single current close callback");
                var stablePages=typeof(ShelterView).GetField("dialoguePages",Private).GetValue(view);
                for(int index=0;index<10;index++)Call(view,"Choice",replacement,"Вопрос о прошлом "+index,(Action)(()=>clicks++),false,18);
                Call(view,"SetupConversationResponsePager",replacement.gameObject);Call(view,"RefreshConversationTextFit");Canvas.ForceUpdateCanvases();panel.Refresh(true);
                Need(!panel.ContentOverflow,"Many topics are paged without overflowing the read reply");
                Need(ReferenceEquals(stablePages,typeof(ShelterView).GetField("dialoguePages",Private).GetValue(view)),"Topic pagination does not split or replay an already displayed reply");
                PlayerPrefs.SetFloat("text_scale",1.4f);foreach(var sizing in root.GetComponentsInChildren<PreferenceTextSize>())applySizing.Invoke(sizing,null);
                Call(view,"RefreshConversationTextFit");Canvas.ForceUpdateCanvases();panel.Refresh(true);
                Need(!panel.ContentOverflow,"Large fonts retain readable pages and bounded choices");
                Need(((System.Collections.IList)typeof(ShelterView).GetField("dialoguePages",Private).GetValue(view)).Count<20,"Paging topics leaves a useful multi-line reading budget");
                foreach(string kind in new[]{"night_resident","guide_welcome"})
                {
                    body=(RectTransform)Call(view,"Overlay",kind,760f);Call(view,"PortraitAside","lev");Call(view,"Heading",body,"Лев Климов",43,(Color?)null);
                    Call(view,"Paragraph",body,"Обычный разговор оставлю до утра.",21);
                    var end=(Button)Call(view,"Choice",body,kind=="night_resident"?"Вернуться":"Проверить двигатель",(Action)(()=>clicks++),false,18);Canvas.ForceUpdateCanvases();
                    var samePanel=body.GetComponentInParent<ConversationPanelLayout>();samePanel.Refresh(true);
                    Need(body.GetComponentInParent<ScrollRect>()==null&&samePanel.GetComponentsInChildren<DialogueWoodPanelGraphic>().Length==2,"Resident notice and first guide use the same wooden dialogue");
                    Need(!end.transform.IsChildOf(body),"Resident notice and guide completion stay in the footer");
                }
                Debug.Log("INTERACTION_DESIGN_SMOKE_OK: real wood, large portrait, light serif, hover diamond, fitted short/long dialogue without scrolling and current footer callbacks");
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);return;}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);if(hadScale)PlayerPrefs.SetFloat("text_scale",oldScale);else PlayerPrefs.DeleteKey("text_scale");}
            EditorApplication.Exit(0);
        }
    }
}
#endif
