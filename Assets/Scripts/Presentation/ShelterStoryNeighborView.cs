using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool StoryNeighborAtMainline(string stage)=>StoryNeighborSystem.Enabled(Model.State)&&(stage=="upper_route"||stage=="delayed_departure");
        bool TryOpenStoryNeighbor(Dictionary<string,object> stage,Dictionary<string,object> option,string room)
        {
            if(room!="map"||!StoryNeighborAtMainline(Str(stage,"id"))||Bool(Model.NeighborObservationSnapshot(),"ready"))return false;
            var body=Overlay("story_neighbor_guide",790);FocusId="mainline:map";Eyebrow(body,Str(stage,"id")=="upper_route"?"ЛЕВ / ОКНО К СОСЕДНЕМУ ДОМУ":"ВЕРА / ПЕРЕД РЕШЕНИЕМ О ВЫХОДЕ");Heading(body,"Проверим соседний дом",37);
            Paragraph(body,StoryNeighborSystem.Guide(Model.State,Model.Content),21);
            Small(body,"Подойди к окну соседнего дома и выбери «Понаблюдать за домом». Если оттуда просят ответа, можно передать световой сигнал или осознанно оставить его без ответа пока. После вернись к карте.",19,warm);
            Choice(body,"Подойти к окну соседнего дома",()=>{CloseModal();Notice("Окно соседнего дома — у входной двери. Наблюдение и решение об ответе принимаются там.");},true,20).name="Story neighbor guide close";
            Choice(body,"Вернуться к карте",()=>OpenMainlinePoint("map"),false,19);return true;
        }
        void RenderStoryNeighbor(RectTransform body,Dictionary<string,object> exterior)
        {
            var snapshot=Model.NeighborObservationSnapshot();Eyebrow(body,"ОКНО / СОСЕДНИЙ ДОМ");Heading(body,Str(exterior,"title","Дом за оградой"),38);
            Paragraph(body,Str(snapshot,"guide"),20);var freshness=Small(body,"",18,warm);freshness.name="Story neighbor freshness";
            if(Bool(snapshot,"has_observation"))
            {
                int at=Int(snapshot,"at");Small(body,"Запись: "+ObservationDate(at),17,sage);
                Paragraph(body,Str(snapshot,"text"),20).name="Story neighbor stored observation";
            }
            else Paragraph(body,"Наблюдение ещё не записано. Посмотреть на окно и повернуть створку недостаточно, чтобы сохранить сведения о доме напротив.",20);
            var consequence=Paragraph(body,Str(snapshot,"consequence"),19);consequence.name="Story neighbor consequence";
            if(Bool(snapshot,"needs_response")&&!Bool(snapshot,"can_signal")&&Str(snapshot,"signal_problem").Length>0)Small(body,Str(snapshot,"signal_problem"),17,warm);
            var sash=Small(body,"",17,sage);sash.name="Story neighbor current sash";
            bool request=Bool(snapshot,"needs_response"),atMap=StoryNeighborAtMainline(Str(Model.MainlineSnapshot(),"id"));
            float footerHeight=request?(atMap?350:294):(atMap?236:184);
            var viewport=(RectTransform)body.parent;var root=(RectTransform)viewport.parent;viewport.offsetMin+=new Vector2(0,footerHeight+10);
            var footer=Node("Story neighbor fixed actions",root);footer.anchorMin=Vector2.zero;footer.anchorMax=new Vector2(1,0);footer.pivot=new Vector2(.5f,0);footer.offsetMin=new Vector2(26,18);footer.offsetMax=new Vector2(-28,footerHeight);Vertical(footer,5);
            Choice(footer,"Понаблюдать за домом"+TimeLabel("neighbor"),()=>Act("neighbor"),true,19);
            if(request)
            {
                var signal=Choice(footer,Bool(snapshot,"answered")?"Ответ светом передан":"Ответить светом · "+StoryNeighborSystem.ResponseCost(Model.State,Model.Content),()=>OpenItemInteraction("neighbor_signal"),false,18);signal.name="Neighbor signal";signal.interactable=Bool(snapshot,"can_signal");
                var wait=Choice(footer,Str(snapshot,"decision")=="hold"?"Пока оставлено без ответа":"Пока оставить без ответа",()=>
                {
                    var result=Model.Perform("story_neighbor_wait",AfterTheKnock.C.Obj("source","neighbor"));if(!result.Ok){Notice(result.Message);return;}Refresh();Notice(result.Message);
                },false,18);wait.name="Story neighbor wait";wait.interactable=Bool(snapshot,"fresh")&&!Bool(snapshot,"answered");
            }
            Choice(footer,"Открыть журнал",OpenJournal,false,18);
            if(atMap)Choice(footer,"Отойти · затем к карте",()=>{CloseModal();Notice("Карта — в коридоре. Оба решения о выходе подтверждаются отдельно.");},false,18).name="Story neighbor return to map";
            Choice(footer,RoomOverlayActive?"Вернуться в комнату":"Отойти от окна",CloseModal,false,18);
            System.Action update=()=>
            {
                var current=Model.NeighborObservationSnapshot();freshness.text=!Bool(current,"has_observation")?"Свежего наблюдения пока нет.":Bool(current,"fresh")?"Запись соответствует нынешнему виду соседнего дома.":"Это прежняя запись. Осмотри дом заново перед решением.";
                consequence.text=Str(current,"consequence");sash.text=Bool(current,"window_closed")?"Сейчас створка закрыта. Наблюдать можно через стекло.":"Сейчас створка открыта. При едком дожде сохраняется риск для дома.";
            };update();modalUI.AddComponent<ItemUpdate>().Step=seconds=>update();
        }
    }
}
