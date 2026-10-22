using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string conversationPerson="",conversationPage="context",conversationAnchor="",conversationReadReply="",conversationShownReply="",visitorQuestionAnchor="";int conversationOffset;bool visitorOtherTopics;
        GameObject conversationShownModal,residentResponseOptions;
        void SyncRoomChrome()
        {
            if(roomUI==null)return;bool show=modalUI==null;
            foreach(Transform child in roomUI.transform)
            {
                if(roomArtwork!=null&&child==roomArtwork.transform)continue;
                var group=child.GetComponent<CanvasGroup>();if(group==null)group=child.gameObject.AddComponent<CanvasGroup>();group.alpha=show?1:0;group.blocksRaycasts=show;group.interactable=show;
            }
        }
        bool RenderNarrativeNpc(string id)
        {
            if(TryOpenMainlineDiscussion(id))return true;
            if(TryOpenWorldMainlinePerson(id))return true;
            if(NarrativeSystem.Profile(Model.State,Model.Content,id).Count==0)return false;
            string anchor=id+"|"+Str(Map(Get(Model.State,"flags")),"conversation_last_"+id);
            if(conversationPerson!=id||conversationAnchor!=anchor){conversationPerson=id;conversationAnchor=anchor;conversationPage="context";conversationOffset=0;}
            showingCampaignOutcome=false;FocusId="npc:"+id;var npc=Npc(id);
            var story=Model.PersonalStoryDefinition(id);string active=Str(Map(Get(Model.State,"flags")),"story_active_"+id);
            var scene=List(Get(story,"scenes")).Select(Map).FirstOrDefault(s=>Str(s,"id")==active);if(scene!=null)scene=CharacterStorySystem.ResolveScene(Model.State,scene);
            var current=NarrativeSystem.CurrentDialogue(Model.State,Model.Content,id);
            string text=scene!=null?Str(scene,"opening"):NarrativeSystem.CurrentText(Model.State,Model.Content,id);
            if(scene==null&&id=="vera"&&Bool(Map(Get(Model.State,"flags")),"first_morning_observed")&&current.Count==0)text=NarrativeSystem.Greeting(Model.State,Model.Content,id);
            string readKey=anchor+"|"+Int(Model.State,"day")+"|"+Str(scene,"id")+"|"+text;
            bool reuseReply=modalUI!=null&&modalUI==conversationShownModal&&modalKind=="npc"&&conversationShownReply==readKey&&typingLine!=null&&modalBody!=null;
            var body=reuseReply?modalBody:Overlay("npc",760);
            if(!reuseReply)
            {
                PortraitAside(id);Heading(body,id=="pavel"||id=="viktor"?MainlineKnowledgeSystem.Name(Model.State,id):Str(npc,"name",id),43);Small(body,(id=="pavel"||id=="viktor")&&!MainlineKnowledgeSystem.Known(Model.State,id)?"Посетитель":Str(npc,"role"),16,warm);
                if(scene!=null)Eyebrow(body,Str(scene,"title"));
                var line=Paragraph(body,"",21);line.name="Current dialogue line";MakeDialogue(line,id,text,conversationReadReply==readKey);
                conversationShownReply=readKey;conversationShownModal=modalUI;
            }
            else if(residentResponseOptions!=null)Kill(residentResponseOptions);
            roomStage?.SetSpeaker(id,true);
            var actions=Node("Resident response options",body);Vertical(actions,8);
            residentResponseOptions=actions.gameObject;
            if(scene!=null)
            {
                foreach(var raw in List(Get(scene,"choices")))
                {var choice=Map(raw);string key=Str(choice,"id");var b=Choice(actions,Str(choice,"text")+DurationLabel(Int(choice,"time_cost",Int(scene,"time_cost",55)))+EnergyLabel("story_choice",Payload("npc",id)),()=>Act("story_choice",new Dictionary<string,object>{{"npc",id},{"choice",key}}),true,19);b.name="Story answer: "+key;}
            }
            else
            {
                var all=Model.ConversationOptions(id);bool other=conversationPage=="other";
                var topics=all.Where(t=>Bool(t,"contextual")!=other).ToList();int count=other?4:Mathf.Max(1,topics.Count);conversationOffset=Mathf.Clamp(conversationOffset,0,Mathf.Max(0,topics.Count-1));
                foreach(var t in topics.Skip(other?conversationOffset:0).Take(count))
                {string key=Str(t,"id"),label=Str(t,"label");var b=Choice(actions,label+EnergyLabel("conversation_question",Payload("npc",id)),()=>Act("conversation_question",new Dictionary<string,object>{{"npc",id},{"topic",key}}),true,19);b.name="Conversation question: "+key;}
                if(other&&topics.Count>count)
                {var pages=Row(actions,40);if(conversationOffset>0)Choice(pages,"← Назад",()=>{conversationOffset=Mathf.Max(0,conversationOffset-count);RenderNarrativeNpc(id);},false,17);if(conversationOffset+count<topics.Count)Choice(pages,"Далее →",()=>{conversationOffset+=count;RenderNarrativeNpc(id);},false,17);}
                if(other)Choice(actions,"Вернуться к разговору",()=>{conversationPage="context";conversationOffset=0;RenderNarrativeNpc(id);},false,18);
                else if(all.Any(t=>!Bool(t,"contextual")))Choice(actions,"Другие темы",()=>{conversationPage="other";conversationOffset=0;RenderNarrativeNpc(id);},false,18);
                if(!OpeningSystem.Active(Model.State))
                {
                    var available=CharacterStorySystem.Available(Model.State,Model.Content,id);bool today=Int(Map(Get(Model.State,"flags")),"story_last_day_"+id,-1)==Int(Model.State,"day");
                    if(available.Count>0&&!today)Choice(actions,"Обсудить: "+Str(CharacterStorySystem.ResolveScene(Model.State,available[0]),"title")+EnergyLabel("story_choice",Payload("npc",id)),()=>Act("story_begin",Payload("npc",id)),true,20);
                }
                if(OpeningSystem.ReflectionReady(Model.State)&&id=="vera")Choice(actions,"Вернёмся к зеркалу утром",()=>Act("opening_reflection_defer"),false,18);
            }
            Choice(actions,"Закончить разговор",CloseModal,false,18);
            actions.gameObject.SetActive(false);StartCoroutine(AfterResidentReply(actions.gameObject,readKey));return true;
        }
        IEnumerator AfterResidentReply(GameObject actions,string readKey)
        {
            var expectedModal=modalUI;var expectedLine=typingLine;
            yield return AfterTyping(actions);
            while(actions!=null&&expectedModal!=null&&modalUI==expectedModal&&typingLine==expectedLine&&DialogueSpeechActive)yield return null;
            if(actions!=null&&expectedModal!=null&&modalUI==expectedModal&&typingLine==expectedLine)conversationReadReply=readKey;
        }
        void OpenNarrativeAssignments(string id)
        {
            var npc=Npc(id);var body=Overlay("assignments",760);Heading(body,Str(npc,"name"),41);
            Small(body,HealthName(Int(npc,"health",100))+" · усталость "+Int(npc,"fatigue")+"/100",18,sage);
            if(Str(npc,"status")=="isolated")Choice(body,"Снять изоляцию и разместить в доме",()=>
            {
                var result=Model.Perform("entity_release",Payload("entity",id));Refresh();
                if(result.Ok)OpenDutyBoard();else Notice(result.Message,warm);
            },false,20);
            ShowResidentAssignmentOptions(body,id);
            Choice(body,"К распределению обязанностей",OpenDutyBoard,false,20);
        }
        void OpenOpeningPreparation()
        {
            string step=OpeningSystem.NextStep(Model.State);
            if(step=="bunker_contact"){OpenOpeningBunkerContact();return;}
            if(OpeningSystem.Active(Model.State)&&step!="watch"&&!Bool(Map(Get(Model.State,"flags")),"opening_prepared"))
            {
                var current=Overlay("opening_preparation",810);Heading(current,"Перед первой сменой",41);
                Paragraph(current,OpeningSystem.Goal(Model.State),22);Choice(current,"Вернуться к делу",CloseModal,true,20);return;
            }
            var body=Overlay("opening_preparation",810);Eyebrow(body,"ПЕРВАЯ НОЧЬ");Heading(body,"Кто останется у двери?",41);
            Paragraph(body,"Вера: «Свет есть. По радио только общие слова, но двор мы проверили. Я могу посидеть у двери. Если ляжешь — разбужу после стука. Только потом дай мне смену».",22);
            AddNightPreparationSummary(body);
            Choice(body,"Вера дежурит, я остаюсь поблизости",()=>{Act("opening_prepare",Payload("watch","vera"));if(Bool(Map(Get(Model.State,"flags")),"opening_prepared")){CloseModal();if(!Model.TimeCycleEnabled)OpenOpeningNight();}},true,20).name="Opening watch: vera";
            Choice(body,"Я встречу гостей, Вера пусть отдыхает",()=>{Act("opening_prepare",Payload("watch","player"));if(Bool(Map(Get(Model.State,"flags")),"opening_prepared")){CloseModal();if(!Model.TimeCycleEnabled)OpenOpeningNight();}},false,20).name="Opening watch: player";
            Choice(body,"Сначала проверить дом",CloseModal,false,19);
        }
        void OpenOpeningBunkerContact()
        {
            if(StoryRadioSystem.Current(Model.State,Model.Content)=="opening_contact"){OpenItemInteraction("radio");return;}
            var body=Overlay("opening_bunker_contact",810);Heading(body,"Обещанный сеанс",41);
            Paragraph(body,"В бункере ждут нашего сигнала. Передам Денису то, что уже проверили.",22);
            Choice(body,"Передать отчёт в бункер",()=>
            {
                Act("opening_bunker_contact");if(!Bool(Map(Get(Model.State,"flags")),"opening_arrival_reported"))return;
                ShowOpeningBunkerReply();
            },true,21).name="Opening bunker contact";
            Choice(body,"Отойти от радио",CloseModal,false,20);
        }
        void OpenOpeningNight()
        {
            if(Model.TimeCycleEnabled){OpenManualSleep();return;}
            var body=Overlay("opening_night",810);Heading(body,"До первого стука",43);Paragraph(body,"Пайки отложены, генератор работает. Можно ещё осмотреть дом или ненадолго передохнуть. Первый стук прервёт отдых.",21);
            Choice(body,"Передохнуть до ночи",()=>{CloseModal();Act("next_night");},true,22).name="Opening rest until knock";
            Choice(body,"Остаться в доме",CloseModal,false,20);
        }
        void OpenOpeningReception()
        {
            var body=Overlay("opening_radio",850);Heading(body,"Голос между помехами",42);
            var line=Paragraph(body,"",22);
            MakeDialogue(line,"radio","«Местная сводка. Прямой солнечный свет обжигает. Туман не защищает от ожогов. Выходить после заката, когда туман опускается; двигаться только между укрытиями. Нижняя дорога затоплена. К ночи ожидается едкий дождь: закройте оба окна — на сад и на соседний дом. Усадьба у лесной дороги: цистерна, стационарный генератор на раме под лестницей. Повторяем предупреждение: облачность сама по себе безопасного прохода не гарантирует».");
            var actions=Node("Radio listening finished",body);Vertical(actions,8);
            Choice(actions,"Отойти от радио",CloseModal,true,21);
            actions.gameObject.SetActive(false);StartCoroutine(AfterTyping(actions.gameObject));
        }

    }
}
