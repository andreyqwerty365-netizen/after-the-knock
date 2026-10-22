using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool StoryRatsAtMainline(string stage)=>StoryRatsSystem.Enabled(Model.State)&&(stage=="delayed_departure"||stage=="pavel_useful");
        bool TryOpenStoryRats(Dictionary<string,object> stage,Dictionary<string,object> option,string room)
        {
            string id=Str(stage,"id");if(!StoryRatsAtMainline(id)||room!=(id=="pavel_useful"?"storage":"map"))return false;
            var snapshot=Model.RatsSnapshot();if(id=="pavel_useful"?Bool(snapshot,"fresh"):Bool(snapshot,"ready"))return false;
            var body=Overlay("story_rats_guide",780);FocusId="mainline:"+room;Eyebrow(body,id=="pavel_useful"?"ПАВЕЛ / ПЕРЕД УЧЁТОМ ЗАПАСОВ":"ВЕРА / ПЕРЕД РЕШЕНИЕМ О ВЫХОДЕ");Heading(body,"Проверим следы отдельно",37);
            Paragraph(body,Str(snapshot,"guide"),21);
            Small(body,id=="pavel_useful"?"Свежий осмотр отделит следы у запасов от ошибки в списке. Поведение животных не доказывает кражу; учёт и его результат подтверждаются отдельно.":"Подойди к следам у плинтуса в коридоре или к предмету «Следы» в кладовой. После наблюдения осмотри двор и явно сопоставь признаки. Затем вернись к карте: оба исходных решения сохраняются.",19,warm);
            Choice(body,"Подойти к следам в доме",()=>{CloseModal();Notice("Следы — у плинтуса в коридоре и в кладовой. Сначала подготовь оба места, затем подтверди время наблюдения.");},true,20).name="Story rats guide close";
            Choice(body,"Вернуться к делу",()=>OpenMainlinePoint(room),false,19);return true;
        }
        void OpenStoryRatsOrLegacy()
        {if(StoryRatsSystem.Enabled(Model.State))OpenStoryRats();else Act("rats");}
        void OpenStoryRats()
        {
            var snapshot=Model.RatsSnapshot();var body=Overlay("story_rats",850);FocusId="rats";
            var viewport=(RectTransform)body.parent;var root=(RectTransform)viewport.parent;root.anchorMin=new Vector2(.06f,.055f);root.anchorMax=new Vector2(.75f,.925f);root.offsetMin=root.offsetMax=Vector2.zero;
            Eyebrow(body,"СЛЕДЫ В ДОМЕ / НАБЛЮДЕНИЕ");Heading(body,"У пола и под полками",36);
            Paragraph(body,Str(snapshot,"guide"),20);
            Small(body,"Нижнее место: "+(Bool(snapshot,"lower")?"подготовлено":"не подготовлено")+". Верхние полки: "+(Bool(snapshot,"upper")?"подготовлены":"не подготовлены")+".",18,sage);
            if(Bool(snapshot,"has_observation"))
            {
                int at=Int(snapshot,"at");Eyebrow(body,(Bool(snapshot,"fresh")?"СВЕЖЕЕ НАБЛЮДЕНИЕ":"ПРЕЖНЕЕ НАБЛЮДЕНИЕ")+" / "+ObservationDate(at).ToUpperInvariant());
                Paragraph(body,Str(snapshot,"text"),22).name="Story rats observed text";
                if(!Bool(snapshot,"fresh"))Small(body,"Условия или дело изменились. Эта запись остаётся историей; для нового решения нужно наблюдать заново.",18,warm);
            }
            else Paragraph(body,"Пока только выбираем места у пола и верхних полок. Что делают животные сейчас, ещё не установлено; само открытие осмотра ничего об этом не сообщает.",20);
            Paragraph(body,Str(snapshot,"consequence"),19).name="Story rats consequence";
            Small(body,"Окно: "+(Bool(snapshot,"has_window")?"свежее наблюдение есть":"свежий вид во дворе не проверен")+". Радио: "+(Bool(snapshot,"has_radio")?"свежая сводка есть":"сводку можно принять отдельно, если есть питание")+".",17,sage);
            Small(body,StoryMode?"Проверка мест и сопоставление бесплатны. Наблюдение не меняет сюжетный этап; сюжетный выбор подтверждается отдельно.":"Проверка мест и сопоставление бесплатны. Законченное наблюдение занимает "+Model.ActionDuration("rats")+" мин; сюжетный выбор подтверждается отдельно.",17,warm);
            string timeProblem=StoryRatsSystem.TimeProblem(Model.State,Model.Content);if(timeProblem!="")Small(body,timeProblem,18,warm);
            viewport.offsetMin+=new Vector2(0,288);var footer=Node("Story rats fixed actions",root);footer.anchorMin=Vector2.zero;footer.anchorMax=new Vector2(1,0);footer.pivot=new Vector2(.5f,0);footer.offsetMin=new Vector2(24,16);footer.offsetMax=new Vector2(-24,282);Vertical(footer,5);
            var positions=Row(footer,45);
            Choice(positions,Bool(snapshot,"lower")?"У пола · готово":"Подготовить место у пола",()=>StoryRatsAct("story_rats_check",AfterTheKnock.C.Obj("source","rats","area","lower")),false,17).name="Story rats check: lower";
            Choice(positions,Bool(snapshot,"upper")?"Верхние полки · готово":"Подготовить верхние полки",()=>StoryRatsAct("story_rats_check",AfterTheKnock.C.Obj("source","rats","area","upper")),false,17).name="Story rats check: upper";
            var observe=Choice(footer,(Bool(snapshot,"fresh")?"Повторить наблюдение":"Наблюдать за следами")+DurationLabel(Model.ActionDuration("rats")),()=>StoryRatsAct("rats"),true,20);observe.name="Story rats observe";observe.interactable=Bool(snapshot,"prepared")&&timeProblem=="";
            var compare=Choice(footer,"Сопоставить наблюдение с видом из окна",()=>StoryRatsAct("story_rats_compare",AfterTheKnock.C.Obj("source","rats")),false,19);compare.name="Story rats compare";compare.interactable=Bool(snapshot,"fresh")&&Bool(snapshot,"has_window");
            var sources=Row(footer,45);Choice(sources,"Осмотреть двор",()=>{CloseModal();SelectObject("window");},false,18).name="Story rats window";Choice(sources,"Проверить радио",()=>{CloseModal();SelectObject("radio");},false,18).name="Story rats radio";
            var leave=Row(footer,45);Choice(leave,"Пойти в кладовую",()=>{StoryRatsCheckpoint();bool alreadyThere=RoomOverlayActive&&currentRoomId=="storage";CloseModal();if(!alreadyThere){ReturnToCorridor();SelectObject("storage");}},false,18).name="Story rats storage";
            Choice(leave,StoryRatsSystem.Current(Model.State)=="route"?"Отойти · затем к карте":"Отойти",()=>{StoryRatsCheckpoint();CloseModal();},false,18).name="Story rats close";
        }
        void StoryRatsAct(string action,Dictionary<string,object> payload=null)
        {
            var result=Model.Perform(action,payload);if(!result.Ok){Notice(result.Message);return;}Tick();OpenStoryRats();Refresh();
        }
        void StoryRatsCheckpoint()=>Model.Perform("story_rats_checkpoint",AfterTheKnock.C.Obj("source","rats"));
    }
}
