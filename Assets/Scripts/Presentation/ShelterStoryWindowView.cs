using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool StoryWindowAtMainline(string stage)=>StoryWindowSystem.Enabled(Model.State)&&(stage=="upper_route"||stage=="delayed_departure");
        bool TryOpenStoryWindow(Dictionary<string,object> stage,Dictionary<string,object> option,string room)
        {
            if(room!="map"||!StoryWindowAtMainline(Str(stage,"id"))||StoryWindowSystem.Fresh(Model.State,Model.Content))return false;
            var body=Overlay("story_window_guide",790);FocusId="mainline:map";
            Eyebrow(body,Str(stage,"id")=="upper_route"?"ЛЕВ / ПЕРЕД СВЕРКОЙ КАРТЫ":"ВЕРА / ПЕРЕД РЕШЕНИЕМ О ВЫХОДЕ");Heading(body,"Сначала посмотрим во двор",36);
            Paragraph(body,StoryWindowSystem.Guide(Model.State),21);
            Small(body,"Подойди к окну во двор и выбери «Осмотреть двор». Это сохраняет вид неба и ближнего двора. После вернись к карте: состояние дальних опор проверяют на месте.",19,warm);
            Choice(body,"Подойти к окну во двор",()=>{CloseModal();Notice("Окно во двор — в коридоре. Осмотри двор через стекло, затем вернись к карте.");},true,20).name="Story window guide close";
            Choice(body,"Вернуться к карте",()=>OpenMainlinePoint("map"),false,19);return true;
        }
        void RenderStoryWindow(RectTransform body,Dictionary<string,object> exterior)
        {
            var observation=Model.WindowObservationSnapshot();Eyebrow(body,"ОКНО / НЕБО И БЛИЖНИЙ ДВОР");Heading(body,Str(exterior,"title","Сад за стеклом"),39);
            Paragraph(body,Str(observation,"guide"),20);
            var freshness=Small(body,"",18,warm);freshness.name="Story window freshness";
            if(Bool(observation,"has_observation"))
            {
                int at=Int(observation,"at");Small(body,"Запись: "+ObservationDate(at),17,sage);
                Paragraph(body,Str(observation,"text"),20).name="Story window recorded observation";
            }
            else Paragraph(body,"Осмотр ещё не записан. Из-за стекла можно наблюдать за небом и ближним двором; открывать створку для этого не нужно.",20);
            var consequence=Paragraph(body,Str(observation,"consequence"),19);consequence.name="Story window consequence";
            var sashState=Small(body,"",17,sage);sashState.name="Story window current sash";
            Small(body,"Наблюдение не подтверждает состояние дальних опор и не выбирает решение за тебя. Сверка карты и выход подтверждаются отдельно.",17,warm);
            var viewport=(RectTransform)body.parent;var root=(RectTransform)viewport.parent;viewport.offsetMin+=new Vector2(0,236);
            var footer=Node("Story window fixed actions",root);footer.anchorMin=Vector2.zero;footer.anchorMax=new Vector2(1,0);footer.pivot=new Vector2(.5f,0);footer.offsetMin=new Vector2(26,18);footer.offsetMax=new Vector2(-28,226);Vertical(footer,6);
            Choice(footer,"Осмотреть двор"+TimeLabel("window"),()=>Act("window"),true,21);
            Choice(footer,"Открыть журнал",OpenJournal,false,19);
            Choice(footer,"Отойти · затем к карте",()=>{CloseModal();Notice("Карта — в коридоре. Дальние опоры из окна не проверить; оба решения принимаются у карты.");},false,18).name="Story window return to map";
            Choice(footer,RoomOverlayActive?"Вернуться в комнату":"Отойти от окна",CloseModal,false,19);
            System.Action update=()=>
            {
                var now=Model.WindowObservationSnapshot();freshness.text=!Bool(now,"has_observation")?"Свежего наблюдения пока нет.":Bool(now,"fresh")?"Запись соответствует нынешнему виду из окна.":"Это прежняя запись: условия изменились. Осмотри двор заново перед решением.";
                sashState.text=Bool(now,"window_closed")?"Сейчас створка закрыта. Наблюдать можно через стекло.":"Сейчас створка открыта. При опасных осадках сохраняется риск для дома.";
                consequence.text=Str(now,"consequence");
            };update();modalUI.AddComponent<ItemUpdate>().Step=seconds=>update();
        }
    }
}
