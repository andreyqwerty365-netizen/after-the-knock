using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        Text manualPhaseHud;bool windowLatchChanging;
        bool ElectricLightsOn=>!Model.TimeCycleEnabled||!Map(Get(Model.State,"flags")).ContainsKey("electric_lights_on")||Bool(Map(Get(Model.State,"flags")),"electric_lights_on");
        float VisibleElectricPower()=>ElectricLightsOn?ActualGeneratorPower():0;
        void RefreshManualPhase()
        {
            if(manualPhaseHud==null){manualPhaseHud=At("",canvasRoot,450,34,570,36,17,paper,utilityFont);manualPhaseHud.name="Manual phase HUD";Shadow(manualPhaseHud);}
            manualPhaseHud.gameObject.SetActive(Model.TimeCycleEnabled&&playing&&!transitioning);
            manualPhaseHud.text=Model.Phase().ToUpperInvariant()+"  ·  Энергия "+Model.Energy.ToString("0")+" / "+Model.EnergyLimit.ToString("0");
            manualPhaseHud.transform.SetAsLastSibling();
            if(Model.TimeCycleEnabled){World?.InstallElectricalSwitch();World?.SetElectricalSwitchState(ElectricLightsOn);}else World?.RemoveElectricalSwitch();
            World?.SyncMainBreaker((mainBreakerInPrologue?PrologueModel:Model).MainBreakerSnapshot());
            World?.SyncCistern((mainBreakerInPrologue?PrologueModel:Model).CisternInspectionSnapshot());
            World?.SyncFuelInspection((mainBreakerInPrologue?PrologueModel:Model).FuelInspectionSnapshot());
            SyncRecordPlayer();
        }
        void ToggleElectricalLights()
        {
            var result=Model.Perform("electric_lights",Payload("on",!ElectricLightsOn));
            if(result.Ok){atmosphere?.PlayEnvironment("switch",.5f);roomStage?.SetState(Model.State);Refresh();Notice(ElectricLightsOn?"Электрический свет включён.":"Электрический свет выключен. Свечи продолжают гореть.",paper);}else Notice(result.Message,warm);
        }
        void OpenManualSleep()
        {
            if(DeferOpeningSleep())return;
            if(StoryMode){OpenStoryProgression();return;}
            if(currentRoomId!="bedroom"){var location=Overlay("sleep_location",760);Heading(location,"Ваша кровать в спальне",40);Choice(location,"Перейти в спальню",()=>GoToActivityRoom("bedroom"),true,21);Choice(location,"Вернуться",CloseModal,false,19);return;}
            var body=Overlay("sleep",760);Eyebrow(body,"СПАЛЬНЯ / ВАША КРОВАТЬ");Heading(body,"Конец смены",44);
            var flags=Map(Get(Model.State,"flags"));Small(body,"Здоровье: "+Float(Map(Get(Model.State,"player")),"health",100).ToString("0")+" / 100  ·  Состояние дома: "+Float(flags,"house_condition",100).ToString("0")+" / 100",18,paper);
            Small(body,"Если здоровье или состояние дома упадёт до нуля, вы проиграете. Нулевая энергия означает, что пора отдохнуть.",16,sage);
            AddNightPreparationSummary(body);
            if(Model.Phase()=="Вечер")
            {
                if(StoryPrayerSystem.Enabled(Model.State))
                {
                    AddStoryPrayerSummary(body);
                    Choice(body,StoryPrayerSystem.Ready(Model.State)?"Чтение завершено · выбрать действие":"Взять молитвенник",OpenStoryPrayer,true,23).name="Story prayer sleep preparation";
                }
                else
                {
                Paragraph(body,"На вашей кровати лежит молитвенник. Нажмите на правую страницу: книга сама перелистнёт молитвы, завершит чтение и начнёт ночную смену.",21);
                if(StoryAlarmSystem.Enabled(Model.State)&&!StoryAlarmSystem.Ready(Model.State,"morning"))
                {Paragraph(body,StoryAlarmSystem.Guide(Model.State,"morning"),20);Choice(body,"Настроить будильник · 08:00",OpenAlarmClock,true,23).name="Story alarm prepare: morning";}
                else Choice(body,"Взять молитвенник",OpenPrayerBook,true,23);
                }
            }
            else
            {
                string target=Model.Phase()=="Ночь"?"morning":"evening",label=target=="morning"?"Спать до утра":"Спать до вечера";
                Paragraph(body,target=="morning"?"Сон завершит ночную смену. Утром вы получите новый запас энергии с учётом того, как прошла ночь. Прежде чем лечь, проверьте дверь и дежурство.":"Дневной сон завершит утро и снимет усталость. Энергия повторно не пополнится: следующий запас вы получите новым утром.",21);
                string warning=OpeningSystem.SleepWatchWarning(Model.State);
                if(warning!=""){Paragraph(body,warning,21);label="Спать без дежурного до утра";}
                if(StoryAlarmSystem.Enabled(Model.State)&&!StoryAlarmSystem.Ready(Model.State,target))
                {Paragraph(body,StoryAlarmSystem.Guide(Model.State,target),20);Choice(body,"Настроить будильник · "+(target=="morning"?"08:00":"16:20"),OpenAlarmClock,true,23).name="Story alarm prepare: "+target;}
                else if(target=="morning"&&StoryBoltSystem.Enabled(Model.State)&&!StoryBoltSystem.NightReady(Model.State))
                {Paragraph(body,"После впуска засов мог остаться отведённым. Перед сном закройте и проверьте его; дежурного это не заменит.",20);Choice(body,"К двери · проверить засов перед сном",()=>OpenStoryBolt("closed",OpenManualSleep,true),true,22).name="Story bolt night prepare";}
                else if(target=="morning"&&StoryHatchSystem.Problem(Model.State,"sleep_until")!="")
                {Paragraph(body,StoryHatchSystem.Guide(Model.State),20);Choice(body,"К техническому лазу · осмотреть перед сном",()=>OpenStoryHatch(OpenManualSleep),true,20).name="Story hatch night prepare";}
                else Choice(body,label,()=>{CloseModal();if(target=="morning"&&TryOpenStoryHatchNight("sleep_until",OpenManualSleep))return;atmosphere?.PlayEnvironment("bed_creak",.55f);Act("sleep_until",Payload("target",target));},true,23).name=StoryAlarmSystem.Enabled(Model.State)?"Story alarm sleep: "+target:"Choice: "+label;
            }
            Choice(body,"Ещё не время",CloseModal,false,19);
            Choice(body,"Осмотреть будильник",OpenAlarmClock,false,19);
        }
        void OpenPrayerBook()
        {
            if(DeferOpeningSleep())return;
            if(!Model.TimeCycleEnabled||roomStage==null)return;
            if(StoryPrayerSystem.Enabled(Model.State)){OpenStoryPrayer();return;}
            if(TryOpenStoryHatchNight("read_book",OpenPrayerBook))return;
            if(Model.Phase()!="Вечер"){Notice("Молитвенник читают вечером, перед ночной сменой.",paper);return;}
            if(StoryAlarmSystem.Enabled(Model.State)&&!StoryAlarmSystem.Ready(Model.State,"morning")){OpenAlarmClock();return;}
            CloseModal(false);modalKind="prayer_book";modalUI=Layer("Prayer book reading",1);
            var surface=Node("Prayer book physical page input",modalUI.transform).gameObject.AddComponent<RawImage>();Fill(surface.rectTransform);surface.texture=roomStage.Texture;surface.raycastTarget=true;
            var input=surface.gameObject.AddComponent<PrayerBookInput>();input.Stage=roomStage;input.Allowed=()=>modalKind=="prayer_book";
            var hint=At("Нажмите на правую страницу: книга перелистнётся, и наступит ночь.",modalUI.transform,70,70,1150,48,24,paper);Shadow(hint);
            var back=Node("Put prayer book down",modalUI.transform);BottomLeft(back,70,62,280,60);Vertical(back,0);Choice(back,"Положить книгу",CloseModal,false,21);
            atmosphere?.PlayEnvironment("page",.35f);SyncInput();
            roomStage.OpenPrayerBook(()=>{CloseModal();if(TryOpenStoryHatchNight("read_book",OpenManualSleep))return;Act("read_book");});
        }
        bool DeferOpeningSleep()
        {
            if(!OpeningSystem.Active(Model.State))return false;
            string step=OpeningSystem.NextStep(Model.State);if(step=="night_start"||step=="night_rest")return false;
            var body=Overlay("sleep_preparation",760);Heading(body,"Сначала закончу дело",38);Paragraph(body,OpeningSystem.Goal(Model.State),22);Choice(body,"Вернуться",CloseModal,true,21);return true;
        }
        bool BlockNightConversation(string id)
        {
            if(Model.MainlineEnabled&&(MainlineWorkSystem.DiscussionPerson(Str(Model.MainlineSnapshot(),"id"))==id||MainlineSystem.ClueOptions(Model.State,Model.MainlineSnapshot(),id).Count>0))return false;
            if(!Model.TimeCycleEnabled||Model.Phase()!="Ночь"||id=="lev"&&Bool(Map(Get(Model.State,"flags")),"lev_guide_admitted")&&Int(Model.State,"day")==1)return false;
            var body=Overlay("night_resident",690);FocusId="npc:"+id;PortraitAside(id);Eyebrow(body,"НОЧНАЯ СМЕНА");Heading(body,Str(Npc(id),"name",id),40);
            Paragraph(body,"Обычный разговор оставлю до утра.",21);
            Choice(body,"Вернуться",CloseModal,false,21);return true;
        }
        void BuildWindowLatch(string id)
        {
            if(!Model.TimeCycleEnabled||id=="door"||modalUI==null)return;
            string flag=id=="neighbor"?"neighbor_closed":"window_closed";bool closed=Bool(Map(Get(Model.State,"flags")),flag);
            var frame=Image("Interior window frame",modalUI.transform);frame.rectTransform.anchorMin=new Vector2(.06f,.12f);frame.rectTransform.anchorMax=new Vector2(.575f,.88f);frame.rectTransform.offsetMin=frame.rectTransform.offsetMax=Vector2.zero;frame.color=Color.clear;
            // Closed glass still permits observation. The handle belongs to the visible sash.
            foreach(bool side in new[]{false,true}){var jamb=Image("Window wood jamb",frame.transform);jamb.rectTransform.anchorMin=new Vector2(side?1:0,0);jamb.rectTransform.anchorMax=new Vector2(side?1:0,1);jamb.rectTransform.offsetMin=new Vector2(-5,0);jamb.rectTransform.offsetMax=new Vector2(5,0);jamb.color=new Color(.23f,.15f,.08f,.85f);}
            foreach(bool top in new[]{false,true}){var rail=Image("Window wood rail",frame.transform);rail.rectTransform.anchorMin=new Vector2(0,top?1:0);rail.rectTransform.anchorMax=new Vector2(1,top?1:0);rail.rectTransform.offsetMin=new Vector2(-5,-5);rail.rectTransform.offsetMax=new Vector2(5,5);rail.color=new Color(.23f,.15f,.08f,.85f);}
            var sash=Node("Window moving sash",frame.transform);Fill(sash,10,10,10,10);var graphic=sash.gameObject.AddComponent<WindowSashGraphic>();graphic.raycastTarget=false;
            var latch=Node("Window physical latch",sash);latch.anchorMin=latch.anchorMax=Vector2.one*.5f;latch.sizeDelta=new Vector2(170,80);
            var lever=Image("Brass window handle",latch);lever.rectTransform.anchorMin=lever.rectTransform.anchorMax=Vector2.one*.5f;lever.rectTransform.sizeDelta=new Vector2(12,52);lever.color=new Color(.62f,.45f,.23f,.98f);lever.raycastTarget=false;
            Button button=null;button=Choice(latch,closed?"Открыть окно":"Закрыть окно",()=>
            {
                bool wasClosed=Bool(Map(Get(Model.State,"flags")),flag);ActionResult result;
                windowLatchChanging=true;try{result=Model.Perform(wasClosed?"window_open":"window_close",Payload("view",id));}finally{windowLatchChanging=false;}
                if(!result.Ok){Notice(result.Message,warm);return;}
                bool nowClosed=Bool(Map(Get(Model.State,"flags")),flag);graphic.SetClosed(nowClosed);button.GetComponentInChildren<Text>().text=nowClosed?"Открыть окно":"Закрыть окно";
                var description=modalUI.GetComponentsInChildren<Text>().FirstOrDefault(t=>t.name=="Exterior description");if(description!=null)description.text=Str(Model.ExteriorSnapshot(id),"description");
                atmosphere?.PlayEnvironment("switch",.4f);
            },false,17);button.name="Window latch";Fill(button.GetComponent<RectTransform>());Kill(button.GetComponent<LayoutElement>());
            Kill(button.GetComponent<InteractionCardFeedback>());
            var hitArea=button.GetComponent<Image>();hitArea.color=Color.clear;hitArea.raycastTarget=true;
            var text=button.GetComponentInChildren<Text>();text.rectTransform.anchoredPosition=new Vector2(0,-43);text.alignment=TextAnchor.LowerCenter;text.raycastTarget=false;
            graphic.Handle=latch;graphic.Grip=lever.rectTransform;Canvas.ForceUpdateCanvases();graphic.SetClosed(closed,false);
        }
    }
    public sealed partial class CorridorWorld
    {
        public void RemoveElectricalSwitch()
        {if(Points.TryGetValue("electric_lights",out var point)){point.gameObject.SetActive(false);RoomStage.Dispose(point.gameObject);Points.Remove("electric_lights");names.Remove("electric_lights");}}
        public void SetElectricalSwitchState(bool on)
        {if(Points.TryGetValue("electric_lights",out var point)){var rocker=point.transform.Find("Ivory electrical rocker");if(rocker!=null)rocker.localRotation=Quaternion.Euler(0,0,on?8:-8);}}
        public void InstallElectricalSwitch()
        {
            if(Points.ContainsKey("electric_lights"))return;
            var plate=GameObject.CreatePrimitive(PrimitiveType.Cube);plate.name="Corridor electrical switch";plate.transform.SetParent(transform,false);plate.transform.localPosition=new Vector3(-1.58f,1.23f,-1.1f);plate.transform.localScale=new Vector3(.045f,.20f,.14f);plate.GetComponent<Renderer>().sharedMaterial=metal;
            var rocker=GameObject.CreatePrimitive(PrimitiveType.Cube);rocker.name="Ivory electrical rocker";rocker.transform.SetParent(plate.transform,false);rocker.transform.localPosition=new Vector3(.65f,0,0);rocker.transform.localScale=new Vector3(.7f,.62f,.56f);rocker.GetComponent<Renderer>().sharedMaterial=plaster;
            Bind(plate,"electric_lights");names["electric_lights"]="Выключатель электрического света";
        }
    }
}
