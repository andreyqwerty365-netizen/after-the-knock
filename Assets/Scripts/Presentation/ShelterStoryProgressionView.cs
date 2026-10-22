using System;
using System.Collections.Generic;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool StoryMode=>Model!=null&&Model.StoryProgressionEnabled;
        string ObservationDate(int at)=>"день "+(at/1440+1)+(StoryMode?"":", "+(at%1440/60).ToString("00")+":"+(at%60).ToString("00"));
        string TaskBoundaryLabel(string task)=>task=="watch"?"до нового утра":"при следующем переходе";
        string StoryAdvanceLabel(Dictionary<string,object> next)
        {
            if(Str(next,"kind")=="tasks")return "Завершить поручения";
            string phase=Str(next,"next_phase");
            return "Продолжить: "+(phase=="morning"?"утро":phase=="evening"?"вечер":"ночь")+", день "+Int(next,"next_day")
                +(phase=="morning"&&OpeningSystem.SleepWatchWarning(Model.State)!=""?" · без дежурного":"");
        }
        string DurationLabel(int minutes)=>StoryMode?"":" · "+minutes+" мин";
        string QuotedActionLabel(Dictionary<string,object> option,string action="mainline_action")
            =>DurationLabel(Int(option,"quote_minutes",Int(option,"duration")))+EnergyLabel(action,new Dictionary<string,object>{{"stage",Str(Model.MainlineSnapshot(),"id")},{"action",Str(option,"id")}});
        void EnableLoadedStoryProgression()
        {
            if(Model.MainlineEnabled&&!StoryMode)Model.Perform("story_progression_enable");
        }
        void OpenStoryProgression()
        {
            var body=Overlay("story_progression",820);FocusId="story_progression";
            Eyebrow(body,"ДЕНЬ "+Int(Model.State,"day")+" / "+Model.Phase().ToUpperInvariant());
            Heading(body,"Продолжить историю",40);
            RenderStoryProgression(body);
            Choice(body,"Продолжить обход",CloseModal,false,20);
        }
        void RenderStoryProgression(Transform body)
        {
            var next=Model.StoryProgressionSnapshot();
            string watchWarning=Str(next,"kind")!="tasks"&&Str(next,"next_phase")=="morning"?OpeningSystem.SleepWatchWarning(Model.State):"";
            string hint=Str(next,"hint",Model.ProgressionHint);
            if(watchWarning!="")hint=Bool(next,"can_advance")?watchWarning:hint+"\n\n"+watchWarning;
            Paragraph(body,hint,21);
            Small(body,"Энергия: "+Model.Energy.ToString("0.##")+" / "+Model.EnergyLimit.ToString("0.##")+". Поручений в работе: "+Int(next,"task_count")+".",18,paper);
            Small(body,Str(next,"supply_policy"),17,sage);
            Small(body,"Осмотр и чтение не двигают сутки. Цена дел указана в энергии и припасах; работы завершаются при переходе, дежурство — новым утром.",17,sage);
            AddNightPreparationSummary(body);
            if(Model.Phase()=="Вечер"&&StoryPrayerSystem.Enabled(Model.State)&&!StoryPrayerSystem.Ready(Model.State))
                Choice(body,"Подготовиться к ночи: молитвенник",()=>{if(currentRoomId=="bedroom")OpenStoryPrayer();else GoToActivityRoom("bedroom");},false,20);
            if(Model.Phase()=="Ночь"||Model.Phase()=="Вечер")
            {
                if(StoryBoltSystem.Enabled(Model.State)&&!StoryBoltSystem.NightReady(Model.State))
                    Choice(body,"Проверить засов",()=>OpenStoryBolt("closed",OpenStoryProgression,true),false,20).name="Story bolt night prepare";
                if(StoryHatchSystem.Problem(Model.State,"sleep_until")!="")
                    Choice(body,"Осмотреть технический лаз",()=>OpenStoryHatch(OpenStoryProgression),false,20).name="Story hatch night prepare";
            }
            var advance=Choice(body,StoryAdvanceLabel(next),()=>
            {
                CloseModal();var result=Model.Perform("story_advance");Refresh();Notice(result.Message,result.Ok?paper:warm);
            },true,22);
            advance.name="Story progression advance";advance.interactable=Bool(next,"can_advance");
        }
    }
}
