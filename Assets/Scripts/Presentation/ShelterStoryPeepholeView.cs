using System;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string storyPeepholeConversationStamp="";
        string StoryPeepholeVisitStamp()
        {
            var snapshot=Model.PeepholeObservationSnapshot();var flags=Map(Get(Model.State,"flags"));var returning=Model.ReturningEncounter();
            return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Model.State)+"|"+Str(snapshot,"kind")+"|"+Str(Model.State,"visitor")+"|"+Str(flags,"campaign_encounter")+"|"+Int(flags,"campaign_meeting")+"|"+Str(returning,"id")+"|"+Int(Map(Get(Map(Get(Model.State,"modernization")),"returning")),"at")+"|"+Str(Model.MainlineSnapshot(),"id")+"|"+Int(flags,"mainline_rescue_appointment_at");
        }
        bool TryOpenStoryPeephole(Action continuation)
        {
            if(!StoryPeepholeSystem.Enabled(Model.State)||StoryPeepholeSystem.Fresh(Model.State,Model.Content)||storyPeepholeConversationStamp==StoryPeepholeVisitStamp())return false;
            OpenStoryPeephole(continuation);return true;
        }
        bool TryOpenStoryPeepholeDecision(Action continuation)
        {
            if(!StoryPeepholeSystem.Enabled(Model.State)||StoryPeepholeSystem.Fresh(Model.State,Model.Content))return false;
            OpenStoryPeephole(continuation);Notice("Сначала посмотри в глазок. Вопросы через закрытую дверь остаются доступны.");return true;
        }
        void StoryPeepholeVisitorDecision(string action)
        {
            if(TryOpenStoryPeepholeDecision(()=>RenderExterior("door")))return;
            storyPeepholeConversationStamp="";
            if(action=="door_refuse"&&CharacterArtwork.IsHost(Str(Model.State,"visitor")))StartCoroutine(HostRefusal());else Act(action);
        }
        void StoryPeepholeReadAgain(RectTransform body,Action continuation)
        {
            if(!StoryPeepholeSystem.Enabled(Model.State))return;
            Choice(body,StoryPeepholeSystem.Fresh(Model.State,Model.Content)?"Ещё раз посмотреть в глазок":"Посмотреть в глазок · бесплатно",()=>OpenStoryPeephole(continuation),false,18).name="Story peephole reopen";
        }
        void OpenStoryPeephole(Action continuation)
        {
            var snapshot=Model.PeepholeObservationSnapshot();string portrait=Str(snapshot,"portrait_id"),kind=Str(snapshot,"kind"),art=Str(snapshot,"art","Art/Exterior/porch");
            FocusId="door";var body=SceneOverlay("story_peephole",art,World.Lighting.IsNight,"door",portrait);
            if(portrait.Length>0){activePortrait=exteriorScene.Artwork.gameObject.AddComponent<PortraitMotion>();activePortrait.ConfigureDoor(exteriorScene.Artwork,portrait,"neutral");}
            Eyebrow(body,"ЗАКРЫТАЯ ДВЕРЬ / ОСМОТР ЧЕРЕЗ ГЛАЗОК");Heading(body,Str(snapshot,"title","За дверью"),35);
            if(!Bool(snapshot,"fresh"))Paragraph(body,Str(snapshot,"guide"),20);
            Small(body,!Bool(snapshot,"has_observation")?"Осмотр ещё не записан.":Bool(snapshot,"fresh")?"Запись относится к этой встрече.":"Это прежний осмотр. Нынешнюю встречу нужно проверить отдельно.",18,warm).name="Story peephole freshness";
            if(Bool(snapshot,"has_observation"))
            {
                int at=Int(snapshot,"at");Small(body,"Запись: "+ObservationDate(at),17,sage);
                Paragraph(body,Str(snapshot,"text"),20).name="Story peephole stored observation";
            }
            else Paragraph(body,"Подойди к глазку и явно осмотри крыльцо. Разговор через закрытую дверь не заменяет осмотр.",20);
            Paragraph(body,Str(snapshot,"consequence"),19).name="Story peephole consequence";
            if(kind=="empty")HouseObjectAction(body,"door");
            var viewport=(RectTransform)body.parent;var root=(RectTransform)viewport.parent;viewport.offsetMin+=new Vector2(0,294);
            var footer=Node("Story peephole fixed actions",root);footer.anchorMin=Vector2.zero;footer.anchorMax=new Vector2(1,0);footer.pivot=new Vector2(.5f,0);footer.offsetMin=new Vector2(26,18);footer.offsetMax=new Vector2(-28,284);Vertical(footer,5);
            Choice(footer,"Посмотреть в глазок"+TimeLabel("door_peek"),()=>
            {
                var result=Model.Perform("door_peek");if(!result.Ok){Notice(result.Message);return;}OpenStoryPeephole(continuation);Notice("Осмотр записан. Увиденное — в карточке и журнале; решение о госте остаётся за вами.");
            },true,19).name="Story peephole observe";
            var next=Choice(footer,kind=="empty"?"Вернуться к двери":"Продолжить разговор",()=>{if(StoryPeepholeSystem.Fresh(Model.State,Model.Content))continuation();},false,19);next.name="Story peephole continue";next.interactable=Bool(snapshot,"fresh");
            if(kind=="visitor"||kind=="returning")Choice(footer,"Спросить через закрытую дверь",()=>{storyPeepholeConversationStamp=StoryPeepholeVisitStamp();continuation();},false,18).name="Story peephole questions";
            else if(kind=="host")Choice(footer,"Отойти · пока не отвечать",()=>{var result=Model.Perform("mainline_host_defer");if(!result.Ok){Notice(result.Message);return;}CloseModal();Refresh();Notice(result.Message);},false,18).name="Story peephole defer";
            Choice(footer,"Открыть журнал",OpenJournal,false,18);
            Choice(footer,RoomOverlayActive?"Вернуться в комнату":"Отойти от двери",CloseModal,false,18).name="Story peephole close";
        }
    }
}
