using System;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string comparisonFirst="";
        void DevelopmentRoomControls(string id)
        {
            if(!RoomPlacementSystem.Enabled(Model.Content))return;
            if(id=="basement"||roomUI==null||roomStage==null)return;
            var control=Node("Other room angle",roomUI.transform);control.anchorMin=control.anchorMax=Vector2.one;control.pivot=Vector2.one;control.anchoredPosition=new Vector2(-255,-40);control.sizeDelta=new Vector2(175,45);
            var button=Choice(control,"Другой ракурс",()=>roomStage.SwitchView(),false,17);button.name="Other room angle button";Fill(button.GetComponent<RectTransform>());Kill(button.GetComponent<UnityEngine.UI.LayoutElement>());
        }
        void OpenRoomChecks(string id,string source)
        {var body=Overlay("room_checks",760);Heading(body,"Проверка комнаты",44);Choice(body,"Осмотреть детали",()=>InspectDevelopment(source),true,21);if(id=="infirmary")Choice(body,"Проверить перевязочный стол",()=>OpenItemInteraction("infirmary"),false,21);Choice(body,"Исследовать шум",()=>OpenRoomInvestigation(id=="infirmary"?"mirror":id),false,21);if(id=="storage")Choice(body,"Проверить пропажу и пломбу",()=>OpenAuthoredInvestigation("supplies"),false,21);if(id=="bedroom"||id=="infirmary")Choice(body,"Сравнить отражение",()=>OpenAuthoredInvestigation("reflection"),false,21);if(id=="kitchen")foreach(var detail in Model.HomeDetailOptions())Small(body,Str(detail,"label"),19,paper);Choice(body,"Спуститься в подвал",OpenBasement,false,21);Choice(body,"Вернуться",CloseModal,false,20);}
        void OpenRoomInvestigation(string method){var body=Overlay("room_investigation",760);Heading(body,"Проверка предмета",46);HouseObjectAction(body,method);Choice(body,"Вернуться",CloseModal,false,20);}
        void OpenPhysicalInvestigation(string method)
        {if(method=="radio"||method=="door"||method=="mirror")SelectObject(method);else if(method=="generator"||method=="pump"){OpenBasement();Notice(GamePreferences.MovementKeyLabels+" — спуститься по лестнице. "+GamePreferences.KeyLabel("interact")+" — осмотреть двигатель или насос.");}else {OpenRoom(method);OpenRoomInvestigation(method);}}
        public void OpenBasement()
        {
            ReturnToCorridor();World.GoToBasementStairs();Notice("Подвал — за поворотом и вниз по лестнице. "+GamePreferences.MovementKeyLabels+" — идти, "+GamePreferences.KeyLabel("interact")+" — взаимодействовать.");
        }
        void InspectDevelopment(string source)
        {
            var result=Model.Perform("inspect_clue",Payload("source",source));Refresh();if(modalKind=="event"||modalKind=="ending")return;
            ShowTransientActionResult("evidence","Осмотр",result.Message);
        }
        void DevelopmentJournalControls(UnityEngine.Transform body,System.Collections.Generic.Dictionary<string,object> selected)
        {
            if(!RoomPlacementSystem.Enabled(Model.Content))return;
            string id=Str(selected,"id");
            string confidence=Str(selected,"confidence");if(confidence!="")Small(body,confidence,14,sage);
            foreach(var linked in List(Get(selected,"links")))
            {string target=Convert.ToString(linked);var entry=List(Get(Model.State,"journal")).Select(Map).FirstOrDefault(e=>Str(e,"id")==target);if(entry!=null)Choice(body,"Связано: "+Str(entry,"source")+" · день "+Int(entry,"day",1),()=>{selectedJournalId=target;journalFilter="all";OpenJournal();},false,16);}
            if(comparisonFirst=="")Choice(body,"Выбрать для сопоставления",()=>{comparisonFirst=id;OpenJournal();},false,18);
            else
            {
                Small(body,"Первая запись выбрана. Откройте вторую и сопоставьте.",16,warm);
                if(comparisonFirst!=id)Choice(body,"Сопоставить две записи"+DurationLabel(5),()=>{var result=Model.Perform("compare_evidence",new System.Collections.Generic.Dictionary<string,object>{{"first",comparisonFirst},{"second",id}});comparisonFirst="";Refresh();if(modalKind!="event"&&modalKind!="ending")ShowHouseOutcome(result.Message);},true,18);
                Choice(body,"Отменить сопоставление",()=>{comparisonFirst="";OpenJournal();},false,16);
            }
            if(List(Get(selected,"links")).Count>0)foreach(var entity in Model.Entities())
            {string npc=Str(entity,"entity_id");if(!AfterTheKnock.C.IsResident(entity))continue;Choice(body,"Спросить: "+Str(entity,"name"),()=>{var result=Model.Perform("confront",new System.Collections.Generic.Dictionary<string,object>{{"npc",npc},{"evidence",id}});Refresh();if(modalKind!="event"&&modalKind!="ending")ShowHouseOutcome(result.Message);},false,17);}
        }
        void ShowImageSettings(){ShowSettings("image");}
        void ResetSoundSettings()
        {PlayerPrefs.SetFloat("volume_master",.8f);PlayerPrefs.SetFloat("volume_music",.42f);PlayerPrefs.SetFloat("volume_effects",.72f);PlayerPrefs.Save();atmosphere?.SetVolumes(.8f,.42f,.72f);ShowSettings("sound");}
    }
}
