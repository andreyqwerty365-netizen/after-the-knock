using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string storyRadioContext="";
        bool StoryRadioAtMainline(string stage)=>stage=="bunker_windows"&&StoryRadioSystem.Current(Model.State,Model.Content)=="bunker_windows";
        bool TryOpenStoryRadio(Dictionary<string,object> stage,Dictionary<string,object> option,string room)
        {
            if(room!="radio"||!StoryRadioAtMainline(Str(stage,"id")))return false;
            if(!WorldMainlinePlace(room)){Notice("Подойди к радио для назначенного сеанса.");return true;}
            OpenItemInteraction("radio");return true;
        }
        void BuildStoryRadioActions()
        {
            if(storyRadioContext=="opening_contact")
                Choice(itemFooter,"Передать отчёт в бункер",CommitStoryRadioOpening,true,19).name="Opening bunker contact";
            else foreach(var option in List(Get(Model.MainlineSnapshot(),"actions")).Select(Map))
            {
                string action=Str(option,"id");
                Choice(itemFooter,Str(option,"text")+QuotedActionLabel(option),()=>CommitStoryRadioChoice(action),true,17).name="Story radio choice: "+action;
            }
            Choice(itemFooter,"Отложить · сохранить приём",()=>{Model.AutoSave();CloseModal();},false,17).name="Story radio defer";
            Small(itemFooter,"Настройка бесплатна. Ответ передаётся только после подтверждения.",13,sage);
        }
        void UpdateStoryRadioActions()
        {
            if(storyRadioContext==""||modalKind!="item"||FocusId!="radio")return;
            bool ready=StoryRadioSystem.Ready(Model.State,storyRadioContext);
            if(radioBroadcast!=null)radioBroadcast.text=StoryRadioSystem.Message(storyRadioContext,ready);
            if(storyRadioContext=="opening_contact"){var button=CaptureButton("Opening bunker contact");if(button!=null)button.interactable=ready;}
            else foreach(var option in List(Get(Model.MainlineSnapshot(),"actions")).Select(Map))
            {var button=CaptureButton("Story radio choice: "+Str(option,"id"));if(button!=null)button.interactable=ready&&Bool(option,"available");}
        }
        void CommitStoryRadioOpening()
        {
            if(!StoryRadioSystem.Ready(Model.State,"opening_contact")){Notice("Сначала дослушай ответ Дениса.");return;}
            CloseModal();var result=Model.Perform("opening_bunker_contact");if(!result.Ok){Notice(result.Message);return;}
            ShowOpeningBunkerReply();
        }
        void CommitStoryRadioChoice(string action)
        {
            if(!StoryRadioSystem.Ready(Model.State,"bunker_windows")){Notice("Сначала дослушай ответ Дениса.");return;}
            string title=Str(Model.MainlineSnapshot(),"title");CloseModal();
            if(!WorldMainlinePlace("radio")){Notice("Подойди к радио для ответа.");return;}
            var result=Model.Perform("mainline_action",AfterTheKnock.C.Obj("stage","bunker_windows","action",action,"room","radio"));if(!result.Ok){Notice(result.Message);return;}
            lastStorySpeaker="vera";ShowMainlineResult(title,result.Message);
        }
        void ShowOpeningBunkerReply()
        {
            var answer=Overlay("opening_bunker_reply",810);Heading(answer,"Денис на связи",41);var line=Paragraph(answer,"",22);
            MakeDialogue(line,"radio",Str(Model.LastSceneResult,"text"));
            var actions=Node("Bunker contact finished",answer);Vertical(actions,8);Choice(actions,"Закончить сеанс",CloseModal,true,21);
            actions.gameObject.SetActive(false);StartCoroutine(AfterTyping(actions.gameObject));
        }
    }
}
