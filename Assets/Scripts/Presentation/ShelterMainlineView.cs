using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool mainlineHousePlan;
        string MainlinePlaceName(string room)
        {
            switch(room){case "radio":return "Радио";case "map":return "Карта и план пути";case "door":return "Входная дверь";case "storage":return "Кладовая";case "infirmary":return "Лазарет";case "kitchen":return "Кухонный стол";case "bedroom":return "Спальня";default:return "План";}
        }
        public void OpenMainlinePlan()
        {
            var stage=Model.MainlineSnapshot();var body=Overlay("mainline",860);FocusId="mainline";
            AttachOperationVisual();
            Eyebrow(body,"ОБЕЩАНИЕ ВЕРНУТЬСЯ / ДЕНЬ "+Int(Model.State,"day"));Heading(body,Str(stage,"title","Основная история"),43);
            Paragraph(body,Str(stage,"objective"),21);Small(body,"Следующий шаг: "+(MainlineOperationSceneActive?OperationPlace():Bool(stage,"can_wait")?(StoryMode?"перейти к следующему событию":"дождаться назначенного времени"):MainlinePlaceName(Str(stage,"next_room",Str(stage,"room")))),17,warm);
            if(Str(stage,"last_text").Length>0)Choice(body,"Предыдущее решение",()=>ShowMainlineResult("Предыдущее решение",Str(stage,"last_text")),false,19);
            Small(body,Str(stage,"step_hint"),18,warm);
            Small(body,"B — цель и записи. Подойдите к указанному предмету или человеку, чтобы действовать.",18,sage);
            AddNightPreparationSummary(body);
            if(StoryMode)RenderStoryProgression(body);
            if(!Bool(Map(Get(Model.State,"flags")),"mainline_operation_active"))
            {
                Small(body,"Припасы — в кладовой. Работы и отдых — у предметов в комнатах. Для разговора подойдите к человеку.",17,sage);
                Choice(body,"Записи и подтверждённые сведения",OpenJournal,false,20);
            }
            Choice(body,MainlineOperationSceneActive?"Вернуться к группе":"Вернуться в дом",()=>{CloseModal();if(MainlineOperationSceneActive)OpenMainlineOperationScene();},false,19);
        }
        public void OpenMainlinePoint(string room)
        {
            if(!WorldMainlinePlace(room)&&!(MainlineOperationSceneActive&&room==Str(Model.MainlineSnapshot(),"room"))){Notice("Подойдите к месту: "+MainlinePlaceName(room));return;}
            var stage=Model.MainlineSnapshot();
            if(Bool(stage,"world_host")&&room=="door"){OpenWorldMainlineHost();return;}
            FocusId="mainline:"+room;var body=Overlay("mainline",880);
            string speaker=MainlineWorkSystem.DiscussionPerson(Str(stage,"id"));if(speaker!="")PortraitAside(speaker);
            AttachOperationVisual();Eyebrow(body,(MainlineOperationSceneActive?OperationPlace():MainlinePlaceName(room)).ToUpperInvariant());Heading(body,Str(stage,"title"),43);
            Paragraph(body,Str(stage,"objective"),22);
            if(StoryPrayerSystem.MainlineProblem(Model.State,Str(stage,"id"))!="")AddStoryPrayerSummary(body);
            bool ready=List(Get(stage,"actions")).Select(Map).Any(a=>Bool(a,"available"));
            Small(body,ready?Str(stage,"id")=="early_facts"?"Сведения сопоставлены. Теперь можно обработать рану Марка.":"Вы на месте. Выберите действие; цена и необходимые припасы указаны рядом.":Str(stage,"step_hint"),18,warm);
            if(Str(Model.State,"visitor").Length>0){Small(body,"Сначала ответьте на стук у входной двери.",18,warm);Choice(body,"Отойти",CloseModal);return;}
            bool outsideClues=room=="door"&&AddOutsideMainlineClues(body);
            if(!outsideClues&&room!=Str(stage,"room")&&!List(Get(stage,"actions")).Select(Map).Any(a=>Str(a,"room",Str(stage,"room"))==room)){Small(body,"Текущее дело — "+MainlinePlaceName(Str(stage,"room")),18,sage);Choice(body,"Открыть план",OpenMainlinePlan,true);return;}
            foreach(var item in List(Get(stage,"actions")).Where(a=>Str(Map(a),"room",Str(stage,"room"))==room))
            {
                var option=Map(item);string stageId=Str(stage,"id"),actionId=Str(option,"id");
                string cost=StockText(Map(Get(option,"cost")),true);if(cost.Length>0)Small(body,"Нужно: "+cost,16,warm);
                if(!Bool(option,"available"))Small(body,Str(option,"problem"),17,warm);
                var button=Choice(body,Str(option,"text")+QuotedActionLabel(option),()=>OpenMainlineOption(stage,option,room),true,22);
                button.name="Mainline action: "+stageId+":"+actionId;
                string workProblem=MainlineWorkSystem.Problem(Model.State,stageId,actionId);
                string itemKind=StoryItemSystem.Kind(stageId,actionId);
                string hatchProblem=StoryHatchSystem.MainlineProblem(Model.State,stageId);
                button.interactable=Bool(option,"available")||hatchProblem!=""&&Str(option,"problem")==hatchProblem&&StoryHatchSystem.CanBegin(Model.State)||workProblem!=""&&Str(option,"problem")==workProblem||StoryBoltSystem.MainlineProblem(Model.State,Model.Content,stageId)!=""||StoryPrayerSystem.MainlineProblem(Model.State,stageId)!=""&&StoryPrayerSystem.CanBegin(Model.State)||StoryItemSystem.Enabled(Model.State)&&itemKind!=""&&StoryItemSystem.CanBegin(Model.State,Model.Content,itemKind)||StoryRadioAtMainline(stageId)&&StoryRadioSystem.CanBegin(Model.State,Model.Content)||stageId=="denis_recording"&&StoryRecordPlayerSystem.Enabled(Model.State)&&StoryRecordPlayerSystem.CanBegin(Model.State,Model.Content)||StoryTemperatureAtMainline(stageId)&&StoryTemperatureSystem.CanBegin(Model.State,Model.Content)||StoryRatsAtMainline(stageId)&&StoryRatsSystem.CanBegin(Model.State,Model.Content)||StoryWindowAtMainline(stageId)&&StoryWindowSystem.CanBegin(Model.State,Model.Content)||StoryNeighborAtMainline(stageId)&&StoryNeighborSystem.CanBegin(Model.State,Model.Content);
            }
            Choice(body,"Отойти",CloseModal,false,19);
        }
        void OpenMainlineOption(Dictionary<string,object> stage,Dictionary<string,object> option,string room)
        {
            if(!WorldMainlinePlace(room)){Notice("Сначала подойдите к месту дела.");return;}
            if(TryOpenStoryHatch(stage,option,room))return;
            if(TryOpenStoryPrayer(stage,option,room))return;
            if(TryOpenStoryNeighbor(stage,option,room))return;
            if(TryOpenStoryWindow(stage,option,room))return;
            if(TryOpenStoryRats(stage,option,room))return;
            if(TryOpenStoryTemperature(stage,option,room))return;
            if(TryOpenStoryItem(stage,option,room))return;
            if(TryOpenStoryEvolution(stage,option,room))return;
            if(TryOpenStoryRadio(stage,option,room))return;
            if(TryOpenStoryRecordPlayer(stage,option,room))return;
            if(TryOpenPhysicalMainlineWork(stage,option,room))return;
            string stageId=Str(stage,"id"),actionId=Str(option,"id");lastStorySpeaker=StorySpeaker(stageId);
            var result=Model.Perform("mainline_action",new Dictionary<string,object>{{"stage",stageId},{"action",actionId},{"room",room}});
            if(!result.Ok){Notice(result.Message);return;}
            if(Str(Model.State,"ending").Length>0){CloseModal();Refresh();return;}
            ShowMainlineResult(Str(stage,"title"),result.Message);
        }
        void ShowMainlineResult(string title,string text)
        {
            var body=Overlay("mainline",900);AttachOperationVisual();if(!MainlineOperationSceneActive&&lastStorySpeaker!="")PortraitAside(lastStorySpeaker);Eyebrow(body,"РЕШЕНИЕ И ПОСЛЕДСТВИЯ");Heading(body,title,40);
            var line=Paragraph(body,"",22);line.name="Mainline result speech";
            MakeTransientDialogue(line,lastStorySpeaker,text,()=>{CloseModal();if(MainlineOperationSceneActive)OpenMainlineOperationScene();});
        }
        bool TryMainlinePoint(string id)
        {
            if(!Model.MainlineEnabled||OpeningSystem.Active(Model.State))return false;
            if(id=="door"&&Str(Model.State,"visitor").Length>0)return false;
            var stage=Model.MainlineSnapshot();
            bool outsideClueDoor=id=="door"&&Str(stage,"id")=="early_facts"&&new[]{"lev","nina"}.Any(n=>Str(Npc(n),"location")=="outside"&&Bool(Map(Get(Model.State,"flags")),"mainline_contact_"+n));
            if((outsideClueDoor||id=="map"||!IsRoom(id)&&(id==Str(stage,"room")||List(Get(stage,"actions")).Select(Map).Any(a=>Str(a,"room",Str(stage,"room"))==id)))&&WorldMainlinePlace(id)){OpenMainlinePoint(id);return true;}
            return false;
        }
        bool RenderMainlinePerson(string id)
        {
            if(!Model.MainlineEnabled||OpeningSystem.Active(Model.State)||NarrativeSystem.Profile(Model.State,Model.Content,id).Count>0)return false;var npc=Npc(id);var body=Overlay("npc",790);FocusId="npc:"+id;PortraitAside(id);
            Eyebrow(body,StatusName(Str(npc,"status")).ToUpperInvariant());Heading(body,Str(npc,"name",id),43);Small(body,Str(npc,"role"),17,sage);
            string task=Str(npc,"current_task");Paragraph(body,task.Length>0?"Сейчас: "+TaskName(task)+".":"Сейчас без поручения.",21);
            Choice(body,"Закончить разговор",CloseModal,false,19);return true;
        }
    }
}
