using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        readonly ThoughtSequence thoughts=new ThoughtSequence();
        SituationThoughtSystem situationThoughts;object situationState;
        void RefreshSituationThoughts()
        {
            if(!playing||Model==null)return;
            if(!ReferenceEquals(situationState,Model.State)){situationState=Model.State;situationThoughts=new SituationThoughtSystem();}
            string reaction=situationThoughts.Observe(Map(Get(Model.State,"flags")));if(reaction.Length==0)return;
            var state=Model.State;int day=Int(state,"day");
            ShowThought(reaction,()=>playing&&ReferenceEquals(Model.State,state)&&Int(state,"day")==day);
        }
        RectTransform thoughtCurtain;Text thoughtText;Coroutine thoughtPlayback;
        public void ShowThought(string text)
        {
            thoughts.Enqueue(text);EnsureThoughtPlayback();
        }
        void ShowThought(string text,System.Func<bool> relevant){thoughts.Enqueue(text,relevant);EnsureThoughtPlayback();}
        void EnsureThoughtPlayback()
        {
            if(thoughts.Count==0||canvasRoot==null)return;
            if(thoughtCurtain==null)
            {
                thoughtCurtain=Node("Protagonist thought curtain",canvasRoot);
                thoughtCurtain.anchorMin=thoughtCurtain.anchorMax=Vector2.one;thoughtCurtain.pivot=Vector2.one;thoughtCurtain.anchoredPosition=new Vector2(-48,-270);
                var backing=thoughtCurtain.gameObject.AddComponent<Image>();backing.sprite=InteractionRoundedSprite();backing.type=UnityEngine.UI.Image.Type.Sliced;backing.color=new Color(.025f,.031f,.027f,.94f);backing.raycastTarget=false;
                var group=thoughtCurtain.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
                thoughtText=Text("",thoughtCurtain,19,paper);thoughtText.name="Protagonist thought text";thoughtText.fontStyle=FontStyle.Italic;Fill(thoughtText.rectTransform,22,16,22,16);Shadow(thoughtText);
                thoughtCurtain.gameObject.SetActive(false);
            }
            if(Application.isPlaying&&thoughtPlayback==null)thoughtPlayback=StartCoroutine(PlayThoughts());
        }
        IEnumerator PlayThoughts()
        {
            while(thoughts.Count>0)
            {
                bool blocked=!playing||transitioning||cinematicActive||modalUI!=null||typingActive;
                thoughts.Advance(Time.unscaledDeltaTime,blocked);
                if(thoughtCurtain!=null)
                {
                    thoughtCurtain.gameObject.SetActive(thoughts.IsVisible);
                    if(thoughts.IsVisible)
                    {
                        float width=Mathf.Min(580,Mathf.Max(220,canvasRoot.rect.width-96));
                        float height=Mathf.Max(86,thoughtText.cachedTextGeneratorForLayout.GetPreferredHeight(thoughts.Current,thoughtText.GetGenerationSettings(new Vector2(width-44,1000)))/thoughtText.pixelsPerUnit+32);
                        thoughtCurtain.sizeDelta=new Vector2(width,height);thoughtText.text=thoughts.VisibleText;thoughtCurtain.SetAsLastSibling();
                    }
                }
                ObserveHeroThought(thoughts.Current,thoughts.IsVisible,blocked);yield return null;
            }
            if(thoughtCurtain!=null)thoughtCurtain.gameObject.SetActive(false);thoughtPlayback=null;
        }
        public void ClearThoughts()
        {
            StopHeroVoice();
            if(thoughtPlayback!=null){StopCoroutine(thoughtPlayback);thoughtPlayback=null;}
            thoughts.Clear();if(thoughtCurtain!=null)thoughtCurtain.gameObject.SetActive(false);
        }
        void IntroduceRoomThought(string id)
        {
            var flags=Map(Get(Model.State,"flags"));string key="room_thought_"+id;if(Bool(flags,key))return;flags[key]=true;
            string phase=Model.Phase();System.Func<bool> relevant=()=>playing&&currentRoomId==id&&Model.Phase()==phase;
            switch(id)
            {
                case "kitchen":ShowThought("За этим столом уже кто-то жил. Я всё ещё чувствую себя гостем.",relevant);break;
                case "infirmary":ShowThought("Чистая ткань на столе. Кто-то держал это место в порядке.",relevant);break;
                case "bedroom":ShowThought("Кровати застелены. Я ещё не чувствую себя здесь дома.",relevant);break;
                case "storage":ShowThought("На полках пахнет железом и сырым деревом.",relevant);break;
            }
        }
    }
}
