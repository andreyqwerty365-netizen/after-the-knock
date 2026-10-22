using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        HorrorAtmosphere horrorAtmosphere;
        bool bypassCellarHouseInvestigation;
        bool TryOpenCellarHouseInvestigation(string id)
        {
            if(bypassCellarHouseInvestigation||(id!="pump"&&id!="generator")||OpeningSystem.Active(Model.State)||!HorrorSystem.Enabled(Model.Content)||!Bool(Map(Get(Model.State,"flags")),"basement_unlocked"))return false;
            if(Str(HorrorSystem.Snapshot(Model.State,Model.Content),"active").Length==0)return false;
            FocusId=id;var body=Overlay("house_cellar",760);Heading(body,id=="pump"?"Насос":"Генератор",46);
            HouseObjectAction(body,id);
            var ordinary=Choice(body,id=="pump"?"Обычная работа с насосом":"Обслуживание генератора",()=>
            {
                CloseModal();bypassCellarHouseInvestigation=true;
                try{SelectObject(id);}finally{bypassCellarHouseInvestigation=false;}
            },false,20);ordinary.name="House ordinary equipment: "+id;
            Choice(body,"Отойти",CloseModal,false,20);FocusWorldObject(id);return true;
        }
        public void OpenHouseInvestigation()
        {
            if(!HorrorSystem.Enabled(Model.Content))return;
            if(noticeText!=null)noticeText.text="";FocusId="house";var h=HorrorSystem.Snapshot(Model.State,Model.Content);var body=Overlay("house",790);
            Eyebrow(body,"СЛУШАЙТЕ. ПРОВЕРЯЙТЕ. НЕ ОТВЕЧАЙТЕ НАУГАД.");Heading(body,Str(h,"title","Тихий дом"),50);
            Paragraph(body,Str(h,"hint"),22);
            if(Str(h,"timing_hint").Length>0)Small(body,Str(h,"timing_hint"),17,sage).name="House investigation timing";
            if(Str(h,"active").Length>0)
            {
                if(Bool(h,"observed"))
                {
                    Gap(body,12);Eyebrow(body,"ДЕТАЛЬ, КОТОРУЮ ВЫ УСЛЫШАЛИ");Paragraph(body,Str(h,"clue"),21);
                    Small(body,"Подойдите к предмету в доме и проверьте свою догадку. Насос и генератор находятся в подвале. Чтение не расходует время.",17,sage);
                    foreach(var option in new[]{new[]{"radio","Радио"},new[]{"door","Входная щеколда"},new[]{"mirror","Зеркало"},new[]{"kitchen","Общий стол"},new[]{"storage","Метки припасов"},new[]{"bedroom","Тетрадь смен"},new[]{"pump","Насос"},new[]{"generator","Ремень генератора"}})
                    {string id=option[0];if((id=="pump"||id=="generator")&&!Bool(Map(Get(Model.State,"flags")),"basement_unlocked"))continue;Choice(body,"Пойти проверить: "+option[1],()=>{CloseModal();OpenPhysicalInvestigation(id);},false,20);}
                }
                else Choice(body,"Прислушаться"+DurationLabel(3),()=>HouseAction("listen",true),true,23);
            }
            Gap(body,12);var ward=Choice(body,"Заклеить щели · 1 материал"+DurationLabel(15)+EnergyLabel("ward"),()=>HouseAction("ward",true),false,20);
            ward.name="House seal cracks";ward.interactable=!Bool(h,"ward_active");
            if(Str(h,"ward_hint").Length>0)Small(body,Str(h,"ward_hint"),17,sage).name="House seal duration";
            var flags=Map(Get(Model.State,"flags"));var families=List(Get(Map(Get(Model.Content,"horror")),"anomalies")).Select(Map).ToList();int rules=families.Count(a=>Bool(flags,"house_rule_"+Str(a,"id")));
            Small(body,"Проверено правил: "+rules+" / "+families.Count+". "+Str(h,"rule_hint"),17,sage);
            if(rules>0)Choice(body,"Открыть записи правил",()=>{journalFilter="fact";OpenJournal();},false,19);
            Choice(body,RoomOverlayActive?"Вернуться в комнату":"Вернуться в коридор",CloseModal,false,20);
        }
        void HouseObjectAction(UnityEngine.Transform body,string method)
        {
            if(OpeningSystem.Active(Model.State))return;
            if(!HorrorSystem.Enabled(Model.Content))return;var h=HorrorSystem.Snapshot(Model.State,Model.Content);
            Gap(body,12);if(Str(h,"active").Length>0)
            {
                if(!Bool(h,"observed"))Choice(body,"Прислушаться к странному звуку"+DurationLabel(3),()=>HouseAction("listen",false),false,20);
                else
                {
                    Small(body,Str(h,"clue"),18,sage);
                    string label=method=="radio"?"Вынуть батарею радио":method=="door"?"Прижать щеколду изнутри":method=="mirror"?"Накрыть зеркало тканью":method=="kitchen"?"Проверить пустое место":method=="storage"?"Развернуть бирки наружу":method=="bedroom"?"Проверить пустую смену":method=="pump"?"Закрыть обратный клапан":"Зафиксировать резервный ремень";
                    var response=Choice(body,label+DurationLabel(5)+EnergyLabel("countermeasure",Payload("method",method)),()=>
                    {
                        var result=Model.Perform("countermeasure",Payload("method",method));Refresh();
                        if(!result.Ok){Notice(result.Message,warm);return;}
                        if(Str(Map(Get(Model.State,"horror_state")),"active").Length==0)atmosphere?.PlayRustle(.25f);
                        else horrorAtmosphere?.PlayCue(Str(h,"cue"),false);
                        if(modalKind!="event"&&modalKind!="ending")ShowHouseOutcome(result.Message);
                    },true,20);response.name="House countermeasure: "+method;
                }
            }
            Choice(body,"Проверить звуки дома",OpenHouseInvestigation,false,19);
        }
        void ShowHouseOutcome(string message)
        {
            if(noticeText!=null)noticeText.text="";
            ShowTransientActionResult("house_result","Дом ответил",message);
        }
        void HouseAction(string action,bool investigation)
        {
            var result=Model.Perform(action);Refresh();
            if(modalKind=="event"||modalKind=="ending")return;
            if(!result.Ok){ShowTransientActionResult("house_result","Пока не получилось",result.Message);return;}
            if(noticeText!=null)noticeText.text="";
            if(action=="ward")ShowHouseOutcome(result.Message);else if(investigation)OpenHouseInvestigation();else if(modalKind=="house_cellar")TryOpenCellarHouseInvestigation(FocusId);
        }
        void SyncHouseAtmosphere()
        {
            SyncRoomChrome();
            World?.GetComponent<PlanarRoomMirror>()?.SetCovered(Bool(Map(Get(Model.State,"flags")),"opening_mirror_covered"));
            if(horrorAtmosphere==null)return;
            var h=HorrorSystem.Snapshot(Model.State,Model.Content);bool enabled=playing&&HorrorSystem.Enabled(Model.Content)&&!OpeningSystem.Active(Model.State)&&Str(Model.State,"ending")=="";
            horrorAtmosphere.SetState(enabled,MovementEnabled,Str(h,"active"),Float(h,"pressure")/100f,Int(h,"cue_serial"),Str(h,"cue","whisper"));
            atmosphere?.SetWeather(Str(Map(Get(Model.State,"weather")),"id","clear"));
        }
    }
}
