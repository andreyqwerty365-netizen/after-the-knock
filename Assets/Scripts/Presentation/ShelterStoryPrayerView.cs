using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        void AddStoryPrayerSummary(Transform body)
        {
            var snapshot=Model.PrayerBookSnapshot();
            Small(body,Bool(snapshot,"ready")?"Чтение завершено: подготовка к этой ночной смене сохранена.":"Молитвенник: прочитано "+Int(snapshot,"pages_read")+" из 3 страниц. Незаконченное чтение сохраняется.",18,warm).name="Story prayer readiness";
            Paragraph(body,Str(snapshot,"consequence"),19).name="Story prayer consequence";
        }
        bool TryOpenStoryPrayer(Dictionary<string,object> stage,Dictionary<string,object> option,string room)
        {
            if(room!="map"||StoryPrayerSystem.MainlineProblem(Model.State,Str(stage,"id"))=="")return false;
            var body=Overlay("story_prayer_guide",790);Notice("");FocusId="mainline:map";
            Eyebrow(body,"ПЕРЕД РЕШЕНИЕМ О ВЫХОДЕ");Heading(body,"Сначала прочту молитвенник",36);
            Paragraph(body,StoryPrayerSystem.Guide(Model.State),21);AddStoryPrayerSummary(body);
            Small(body,"Книга лежит на вашей кровати в спальне. После чтения вернитесь к карте и сами выберите, как поступить.",19,sage);
            Choice(body,"Перейти в спальню",()=>GoToActivityRoom("bedroom"),true,21).name="Story prayer go to bedroom";
            Choice(body,"Вернуться к карте",()=>OpenMainlinePoint("map"),false,19);return true;
        }
        void OpenStoryPrayer()
        {
            var snapshot=Model.PrayerBookSnapshot();var body=Overlay("story_prayer",790);Notice("");FocusId="prayer_book";
            Eyebrow(body,"СПАЛЬНЯ / МОЛИТВЕННИК");Heading(body,"Перед ночной сменой",37);
            Paragraph(body,Str(snapshot,"guide"),20);
            if(Str(snapshot,"text").Length>0)Paragraph(body,Str(snapshot,"text"),20).name="Story prayer text";
            AddStoryPrayerSummary(body);
            Small(body,"Книга не защищает дом и не раскрывает личность людей. Пайки, дежурство, термометр и будильник проверяют отдельно.",17,sage);
            var viewport=(RectTransform)body.parent;var root=(RectTransform)viewport.parent;viewport.offsetMin+=new Vector2(0,238);
            var footer=Node("Story prayer fixed actions",root);footer.anchorMin=Vector2.zero;footer.anchorMax=new Vector2(1,0);footer.pivot=new Vector2(.5f,0);footer.offsetMin=new Vector2(26,18);footer.offsetMax=new Vector2(-28,228);Vertical(footer,6);
            bool ready=Bool(snapshot,"ready"),canRead=StoryPrayerSystem.CanBegin(Model.State);
            if(currentRoomId!="bedroom"||roomStage==null)
                Choice(footer,"Перейти в спальню",()=>GoToActivityRoom("bedroom"),true,21).name="Story prayer go to bedroom";
            else if(canRead)
                Choice(footer,ready?"Перечитать молитвы":Int(snapshot,"pages_read")>0?"Продолжить чтение":"Взять и прочитать молитвенник",BeginStoryPrayerReading,!ready,21).name="Story prayer read";
            if(ready&&Model.Phase()=="Вечер")
            {
                var progression=StoryMode?Model.StoryProgressionSnapshot():null;
                if(StoryPrayerNightFeedback.CompletesTasks(StoryMode,progression))
                    Choice(footer,StoryPrayerNightFeedback.ActionLabel(StoryMode,progression),ConfirmStoryPrayerNight,true,21).name="Story prayer confirm night";
                else if(StoryBoltSystem.Enabled(Model.State)&&!StoryBoltSystem.NightReady(Model.State))
                    Choice(footer,"Проверить засов перед ночью",()=>OpenStoryBolt("closed",OpenStoryPrayer,true),true,21).name="Story bolt night prepare";
                else if(StoryHatchSystem.Problem(Model.State,"read_book")!="")
                    Choice(footer,"Проверить технический лаз перед ночью",()=>OpenStoryHatch(OpenStoryPrayer),true,20).name="Story hatch night prepare";
                else
                Choice(footer,StoryPrayerNightFeedback.ActionLabel(StoryMode,progression),ConfirmStoryPrayerNight,true,21).name="Story prayer confirm night";
            }
            if(Model.Phase()=="Ночь")
                Choice(footer,"Вернуться к карте · решение отдельно",ReturnFromStoryPrayerToMap,true,20).name="Story prayer return to map";
            Choice(footer,"Положить книгу",CloseModal,false,19).name="Story prayer close";
        }
        void BeginStoryPrayerReading()
        {
            if(DeferOpeningSleep()||currentRoomId!="bedroom"||roomStage==null)return;
            var result=Model.Perform("story_prayer_begin",AfterTheKnock.C.Obj("source","prayer_book"));
            if(!result.Ok){OpenStoryPrayerMessage(result.Message);return;}
            var snapshot=Model.PrayerBookSnapshot();var readingState=Model.State;
            CloseModal(false);Notice("");modalKind="prayer_book";FocusId="prayer_book";modalUI=Layer("Prayer book reading",1);
            var surface=Node("Prayer book physical page input",modalUI.transform).gameObject.AddComponent<RawImage>();Fill(surface.rectTransform);surface.texture=roomStage.Texture;surface.raycastTarget=true;
            var input=surface.gameObject.AddComponent<PrayerBookInput>();input.Stage=roomStage;input.Allowed=()=>modalKind=="prayer_book";
            var hint=At("Правая страница — дочитать молитвы. Затем вы сами выберете действие.",modalUI.transform,70,70,1150,48,23,paper);Shadow(hint);
            var back=Node("Put prayer book down",modalUI.transform);BottomLeft(back,70,62,280,60);Vertical(back,0);Choice(back,"Положить книгу",CloseModal,false,21);
            atmosphere?.PlayEnvironment("page",.35f);SyncInput();
            roomStage.OpenPrayerBook(()=>
            {
                if(!ReferenceEquals(Model.State,readingState)||modalKind!="prayer_book")return;
                var finish=Model.Perform("story_prayer_finish",AfterTheKnock.C.Obj("source","prayer_book"));
                CloseModal();Refresh();if(finish.Ok)OpenStoryPrayer();else OpenStoryPrayerMessage(finish.Message);
            },Int(snapshot,"page_index"),page=>
            {
                if(ReferenceEquals(Model.State,readingState)&&modalKind=="prayer_book")Model.Perform("story_prayer_page",AfterTheKnock.C.Obj("source","prayer_book","page",page));
            });
        }
        void ConfirmStoryPrayerNight()
        {
            var progression=StoryMode?Model.StoryProgressionSnapshot():null;
            if(!StoryPrayerNightFeedback.CompletesTasks(StoryMode,progression)&&TryOpenStoryHatchNight("read_book",OpenStoryPrayer))return;
            var result=Model.Perform(StoryPrayerNightFeedback.Action(StoryMode,progression));if(!result.Ok){OpenStoryPrayerMessage(result.Message);return;}
            CloseModal();Refresh();Notice(StoryPrayerNightFeedback.ResultMessage(StoryMode,progression,Model.Phase(),result.Message));
        }
        void OpenStoryPrayerMessage(string message)
        {
            var body=Overlay("story_prayer",790);Notice("");Heading(body,"Перед ночной сменой",37);Paragraph(body,message,21);AddStoryPrayerSummary(body);
            if(!StoryMode&&StoryAlarmSystem.Enabled(Model.State)&&!StoryAlarmSystem.Ready(Model.State,"morning"))Choice(body,"Настроить будильник · 08:00",OpenAlarmClock,true,21);
            if(StoryBoltSystem.Enabled(Model.State)&&!StoryBoltSystem.NightReady(Model.State))Choice(body,"К входной двери · проверить засов",()=>OpenStoryBolt("closed",OpenStoryPrayer,true),true,21).name="Story bolt night prepare";
            if(StoryHatchSystem.Problem(Model.State,"read_book")!="")Choice(body,"К техническому лазу · осмотреть",()=>OpenStoryHatch(OpenStoryPrayer),true,20).name="Story hatch night prepare";
            Choice(body,"К молитвеннику",OpenStoryPrayer,false,20);Choice(body,"Вернуться",CloseModal,false,19);
        }
        void ReturnFromStoryPrayerToMap()
        {
            ReturnToCorridor();SelectObject("map");
        }
    }
}
