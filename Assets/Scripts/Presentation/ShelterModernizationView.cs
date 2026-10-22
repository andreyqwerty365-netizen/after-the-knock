using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        void OpenSaveSlots(bool saving)
        {
            var body=Overlay("slots",850);Heading(body,saving?"Сохранить историю":"Продолжить историю",40);Small(body,"Три ручных слота и три чередующихся автосохранения. "+GamePreferences.KeyLabel("save")+" записывает ручной слот 1.",17,sage);
            foreach(bool automatic in new[]{false,true})
            {
                if(saving&&automatic)continue;Gap(body,12);Eyebrow(body,automatic?"АВТОСОХРАНЕНИЯ":"РУЧНЫЕ СЛОТЫ");
                foreach(var raw in Model.SlotSnapshot(automatic))
                {
                    var slot=Map(raw);int index=Int(slot,"slot");bool auto=automatic,exists=Bool(slot,"exists");string label=(auto?"Авто ":"Слот ")+index+" · "+(exists?"день "+Int(slot,"day")+" / "+(StoryMode||Model.MainlineEnabled?"сюжетный этап":(Int(slot,"minute")/60).ToString("00")+":"+(Int(slot,"minute")%60).ToString("00"))+(Bool(slot,"latest")?" · последнее":"")+(Bool(slot,"recovered")?" · резервная копия":""):Bool(slot,"damaged")?"повреждён":"пусто");
                    var button=Choice(body,label,()=>
                    {
                        bool ok=saving?Model.SaveSlot(index):auto?Model.LoadAutoSlot(index):Model.LoadSlot(index);if(!ok){Notice("Слот недоступен или повреждён.",warm);return;}
                        if(saving){Notice("Записан ручной слот "+index);CloseModal();}else{EnableLoadedStoryProgression();RestoreCellarSwitch();BeginGame();Notice(Model.LastLoadRecovered?"История восстановлена из резервной копии.":"История загружена.");}
                    },exists,20);button.interactable=saving||exists;
                    if(exists){DateTime savedAt;string written=DateTime.TryParse(Str(slot,"saved_at_utc"),System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.RoundtripKind,out savedAt)?savedAt.ToLocalTime().ToString("dd.MM HH:mm:ss"):"";Small(body,"Записано "+written+(Str(slot,"context").Length>0?" · "+Str(slot,"context"):""),14,sage);}
                }
            }
            if(!saving)Choice(body,"Открыть прежнее сохранение",LoadLegacySave,false,18);Choice(body,"Вернуться",CloseModal,false,19);
        }
        void OpenExpeditionPreparation(string id)
        {
            if(currentRoomId!="storage"){var location=Overlay("expedition_location",790);Heading(location,"Снаряжение хранится в кладовой",40);Choice(location,"Перейти в кладовую",()=>GoToActivityRoom("storage"),true,21);Choice(location,"Вернуться",CloseModal,false,19);return;}
            var npc=Npc(id);var body=Overlay("preparation",850);Eyebrow(body,"ПЕРЕД ВЫЛАЗКОЙ");Heading(body,Str(npc,"name"),39);Paragraph(body,"Выберите личный пароль и вместе посмотрите на одну деталь дома. Вернувшегося нужно будет проверить у закрытой двери.",21);
            var field=Image("Expedition password field",body);field.color=new Color(.13f,.15f,.14f);field.gameObject.AddComponent<LayoutElement>().preferredHeight=58;field.raycastTarget=true;
            var password=field.gameObject.AddComponent<InputField>();var text=Text("",field.transform,21,paper);Fill(text.rectTransform,14,10,14,10);text.supportRichText=false;password.textComponent=text;password.characterLimit=40;
            var placeholder=Text("Личный пароль…",field.transform,21,sage);Fill(placeholder.rectTransform,14,10,14,10);password.placeholder=placeholder;password.text=Str(Model.ExpeditionPreparation(id),"password");
            foreach(var detail in Model.HomeDetailOptions())
            {string selected=Str(detail,"id");Choice(body,Str(detail,"label"),()=>{var result=Model.Perform("expedition_prepare",new Dictionary<string,object>{{"npc",id},{"password",password.text},{"detail",selected}});if(result.Ok){CloseModal();Act("expedition",new Dictionary<string,object>{{"npc",id},{"room","storage"}});}else Notice(result.Message,warm);},false,19);}
            Choice(body,"Пока остаться дома",CloseModal,false,19);
        }
        void ShowReturningEncounter()
        {
            var encounter=Model.ReturningEncounter();if(encounter.Count==0)return;if(TryOpenStoryPeephole(ShowReturningEncounter))return;FocusId="door";string character=Str(encounter,"character_id");var body=SceneOverlay("returning",CharacterArtwork.DoorPath(character,"alert"),World.Lighting.IsNight,"door",character);
            Eyebrow(body,"ВОЗВРАЩЕНИЕ / ДВЕРЬ ЗАПЕРТА");StoryPeepholeReadAgain(body,ShowReturningEncounter);StoryBoltReadAgain(body,ShowReturningEncounter);Heading(body,Str(encounter,"name"),39);
            var line=Paragraph(body,"",20);line.name="Returning encounter speech";string answer=Str(encounter,"last_answer");
            foreach(var raw in List(Get(encounter,"questions"))){var question=Map(raw);string id=Str(question,"id");var button=Choice(body,Str(question,"label")+(Bool(question,"asked")?" · услышано":""),()=>{var r=Model.Perform("return_question",Payload("question",id));if(r.Ok)ShowReturningEncounter();else Notice(r.Message,warm);},!Bool(question,"asked"),19);button.name="Returning question: "+id;button.interactable=!Bool(question,"asked");}
            foreach(var raw in List(Get(encounter,"choices"))){var option=Map(raw);string action=Str(option,"action");var decision=Choice(body,Str(option,"label"),()=>{if(action!="return_wait"&&TryOpenStoryPeepholeDecision(ShowReturningEncounter))return;if(action!="return_wait"&&TryOpenStoryBoltDecision(action,ShowReturningEncounter))return;if(action!="return_wait")storyPeepholeConversationStamp="";var result=Model.Perform(action);if(!result.Ok){Notice(result.Message,warm);return;}CloseModal();Refresh();if(modalKind!="event"&&modalKind!="ending")ShowTransientActionResult("returning_result","Решение у двери",result.Message);},false,19);decision.name="Returning action: "+action;}
            Choice(body,"Отойти и сверить записи",()=>{CloseModal();OpenJournal();},false,18);
            MakeTransientDialogue(line,character,answer.Length>0?answer:Str(encounter,"text"),()=>{});
        }
        void OpenEntityNpc(string id)
        {
            var entity=Model.EntitySnapshot(id);if(entity.Count==0)return;FocusId="npc:"+id;var body=Overlay("npc",760);PortraitAside(Str(entity,"character_id"));Eyebrow(body,StatusName(Str(entity,"status")));Heading(body,Str(entity,"name"),42);Paragraph(body,Str(entity,"description"),20);Small(body,"Вспомните, где и при каких обстоятельствах вы встретили этого человека. Записи содержат отдельные наблюдения каждой встречи.",17,sage);
            Choice(InteractionFooter(body),"Закончить разговор",CloseModal,false,19);
        }
        void BeginFinale(string route)
        {var result=Model.Perform("finale_begin",Payload("route",route));if(result.Ok)ShowFinaleStage();else Notice(result.Message,warm);}
        void ShowFinaleStage()
        {
            var finale=Model.FinaleSnapshot();if(finale.Count==0)return;var stage=Map(Get(finale,"stage"));if(Str(finale,"status")=="completed"){Refresh();return;}
            var body=Overlay("finale",850);Eyebrow(body,"ВЫХОД / ШАГ "+(Int(finale,"completed")+1)+" ИЗ "+Int(finale,"total"));Heading(body,Str(stage,"title"),42);
            var line=Paragraph(body,"",23);line.name="Finale stage speech";Small(body,Str(stage,"hint"),18,warm);
            string stageId=Str(stage,"id"),action=Str(stage,"action");Choice(body,Str(stage,"completion","Выполнить"),()=>{var result=Model.Perform("finale_step",new Dictionary<string,object>{{"stage",stageId},{"action",action}});if(result.Ok){if(Str(Model.State,"ending").Length==0)ShowFinaleStepResult(Str(stage,"title"),result.Message);else Refresh();}else Notice(result.Message,warm);},true,22);
            Choice(body,"Отложить и проверить дом",CancelFinalePresentation,false,18);
            MakeTransientDialogue(line,"",Str(stage,"text"),()=>{});
        }
        void ShowFinaleStepResult(string title,string message)
        {
            var body=Overlay("finale_result",850);Heading(body,title,38);var line=Paragraph(body,"",22);line.name="Finale step result speech";
            MakeTransientDialogue(line,"",message,()=>{CloseModal();if(Str(Model.State,"ending").Length==0)ShowFinaleStage();else Refresh();});
        }
        void CancelFinalePresentation(){Model.Perform("finale_cancel");CloseModal();}
    }
}
