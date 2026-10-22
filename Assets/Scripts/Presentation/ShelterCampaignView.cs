using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool showingCampaignOutcome;
        string EnergyLabel(string action,Dictionary<string,object> payload=null)
        {if(!Model.TimeCycleEnabled)return "";double cost=TimeCycleSystem.Cost(Model.State,action,payload??new Dictionary<string,object>());return cost>0?" · "+cost.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" энергии":"";}
        string TimeLabel(string action)=>DurationLabel(Model.ActionDuration(action))+EnergyLabel(action);
        public void OpenDayPlan()
        {
            if(OpeningSystem.Active(Model.State)){OpenFirstDaysPlan();return;}
            if(Model.MainlineEnabled&&!mainlineHousePlan){OpenMainlinePlan();return;}
            showingCampaignOutcome=false;FocusId="dayplan";var status=Model.CampaignStatus();var body=Overlay("dayplan",870);
            Eyebrow(body,"ДЕНЬ "+Int(Model.State,"day",1)+" / "+Str(status,"chapter_title","УСАДЬБА"));Heading(body,Int(Model.State,"minute")>=480&&Int(Model.State,"minute")<1200?"Пока светло":"Ночная смена",52);
            AddNightPreparationSummary(body);
            Paragraph(body,Str(status,"objective"),22);if(Str(status,"daily_focus").Length>0)Paragraph(body,Str(status,"daily_focus"),19);Small(body,StoryMode?"Дни и ночи сменяются по сюжету. Текущая цель — в плане; энергия и припасы указаны у действий.":"Гости приходят с 20:00 до 07:00. Днём выберите два или три дела и уделите время жильцам. "+GamePreferences.KeyLabel("plan")+" — открыть этот план.",17,sage);
            var jobs=Model.DayJobs();if(jobs.Count==0)Paragraph(body,Int(Model.State,"minute")>=1200||Int(Model.State,"minute")<480?"До утра работа подождёт. Сейчас слушайте дверь и окна.":"На сегодня поручения закончились. Можно поговорить с людьми или передохнуть до ночи.",20);
            foreach(var job in jobs)
            {
                string id=Str(job,"id");Gap(body,15);Heading(body,Str(job,"title",Str(job,"name","Домашнее дело")),28);Paragraph(body,Str(job,"description",Str(job,"text")),19);
                string details=StockText(Map(Get(job,"cost")),true);if(details.Length>0)Small(body,"Нужно: "+details,15,warm);
                string reward=StockText(Map(Get(job,"reward")),false);if(reward.Length>0)Small(body,"Получите: "+reward,15,sage);
                Choice(body,"Выполнить"+DurationLabel(Int(job,"duration",180))+EnergyLabel("day_job",Payload("id",id)),()=>Act("day_job",Payload("id",id)),true,21);
                if(RoomPlacementSystem.Enabled(Model.Content)&&Map(Get(job,"reward")).Count>0)
                {
                    foreach(var person in Model.Entities())
                    {string helper=Str(person,"entity_id");if(Str(person,"status")!="resident"||Str(person,"current_task")!=""||Float(person,"health")<25||Float(person,"trust")<20)continue;Choice(body,"С помощником: "+Str(person,"name")+DurationLabel(Int(job,"duration",180))+EnergyLabel("day_job",Payload("id",id)),()=>Act("day_job",new Dictionary<string,object>{{"id",id},{"helper",helper}}),false,18);}
                }
            }
            Gap(body,20);Choice(body,"Проверить звуки и правила дома",OpenHouseInvestigation,true,21);Choice(body,"Поговорить с жильцами",OpenPeople,false,21);
            int minute=Int(Model.State,"minute");if(Model.TimeCycleEnabled)Choice(body,"Завершить смену у своей кровати",()=>GoToActivityRoom("bedroom"),false,21);else Choice(body,minute>=480&&minute<1200?"Передохнуть до ночи":"Отдохнуть до утра",()=>{CloseModal();Act(minute>=480&&minute<1200?"next_night":"next_morning");},false,21);
            Choice(body,"План выхода из усадьбы",()=>SelectObject("map"),false,20);Choice(body,RoomOverlayActive?"Вернуться в комнату":"Вернуться в коридор",CloseModal,false,19);
        }
        string StockText(Dictionary<string,object> stock,bool cost)
        {
            return string.Join(", ",stock.Where(p=>resources.ContainsKey(p.Key)&&Convert.ToDouble(p.Value)>0).Select(p=>Convert.ToDouble(p.Value).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" "+resources[p.Key]));
        }
        void RenderCampaignNpc(string id)
        {
            if(RenderMainlinePerson(id))return;
            if(RenderNarrativeNpc(id))return;
            showingCampaignOutcome=false;FocusId="npc:"+id;var npc=Npc(id);var body=Overlay("npc",730);PortraitAside(id);
            Eyebrow(body,StatusName(Str(npc,"status")).ToUpperInvariant());Heading(body,Str(npc,"name",id),48);Small(body,Str(npc,"role"),17,warm);
            string active=Str(Map(Get(Model.State,"flags")),"story_active_"+id);var story=Model.PersonalStoryDefinition(id);
            var scene=story==null?null:List(Get(story,"scenes")).Select(Map).FirstOrDefault(s=>Str(s,"id")==active);if(scene!=null)scene=CharacterStorySystem.ResolveScene(Model.State,scene);
            var current=Map(Get(npc,"current_dialogue"));string text=scene!=null?Str(scene,"opening"):current.Count>0?Str(current,"text"):Str(npc,"description");
            if(id=="vera"&&scene==null&&Int(Model.State,"day")==2&&Bool(Map(Get(Model.State,"flags")),"first_morning_observed"))text=Str(Map(Get(Model.State,"flags")),"first_morning_vera_line",text);
            if(id=="vera"&&scene==null&&FirstDaysSystem.Guided(Model.State)&&!Bool(Map(Get(Model.State,"flags")),"tutorial_vera"))text="Вера прислушивается к коридору. «Радио старое, провод у корпуса перетёрт. Если оно замолчит, мы останемся без связи. У соседа пока горит свет, но через двор идти опасно. Надо найти человека, который сможет наладить эфир. И держи в уме: чужой голос и странная речь ещё не доказывают заражение. Сравнивай признаки».";
            if(scene!=null){Gap(body,12);Eyebrow(body,Str(scene,"title","За закрытой дверью"));}
            var line=Paragraph(body,"",21);line.name="Current dialogue line";MakeDialogue(line,id,text);roomStage?.SetSpeaker(id,true);
            var actions=Node("Resident response options",body);Vertical(actions,8);
            if(scene!=null)
            {
                foreach(var raw in List(Get(scene,"choices"))){var choice=Map(raw);string selected=Str(choice,"id");Choice(actions,Str(choice,"text")+DurationLabel(Int(choice,"time_cost",Int(scene,"time_cost",55)))+EnergyLabel("story_choice",Payload("npc",id)),()=>Act("story_choice",new Dictionary<string,object>{{"npc",id},{"choice",selected}}),true,20);}
            }
            else Choice(actions,"Поговорить",()=>Act("story_begin",Payload("npc",id)),true,21);
            Gap(actions,12);Small(actions,HealthName(Int(npc,"health",100))+". "+(Int(npc,"fatigue")>65?"Нужен отдых.":"Силы ещё есть."),17,sage);
            Choice(InteractionFooter(body),"Закончить разговор",CloseModal,false,19);StartCoroutine(AfterTyping(actions.gameObject));
        }
        string mapPage="boardwalk";
        void RenderCampaignMap(Transform body)
        {
            if(OpeningSystem.Active(Model.State))
            {
                MapArtworkAside();Eyebrow(body,"АДРЕС ИЗ АВАРИЙНОГО ЭФИРА");Paragraph(body,"На листке Веры только путь от бункера к усадьбе и развилка у лесной дороги. Дальше линия обрывается. В бункере ждут сигнал, но мы пока не знаем, работает ли здешний передатчик.",21);
                Paragraph(body,"Вера: «Сначала вода, свет и первая ночь. Завтра спросим у тех, кто знает дорогу». Оставленные на карте отметки ещё предстоит проверить.",20);
                Choice(body,"Вспомнить наш путь",()=>OpenNpc("vera"),false,20);return;
            }
            MapArtworkAside();var finale=CampaignSystem.Finale(Model.State,Model.Campaign);
            Paragraph(body,Str(finale,"objective"),19);
            var tabs=Row(body,44);foreach(string page in new[]{"boardwalk","service_hatch","expeditions"}){string selected=page;Choice(tabs,page=="boardwalk"?"Настил":page=="service_hatch"?"Лаз":"Вылазки",()=>{mapPage=selected;RenderObject("map");},mapPage==page,17);}
            if(mapPage=="expeditions"){
                foreach(var entity in Model.Entities()){if(Str(entity,"status")!="resident")continue;string entityId=Str(entity,"entity_id");Choice(body,"Подготовить вылазку: "+Str(entity,"name",entityId),()=>OpenExpeditionPreparation(entityId),false,19);}
                Choice(body,"Дела на сегодня",OpenDayPlan,false,20);return;
            }
            foreach(var route in List(Get(finale,"routes")).Select(Map))
            {
                string id=Str(route,"id");if(id!=mapPage)continue;Heading(body,Str(route,"title"),25);
                Small(body,id=="boardwalk"?"Путь вдоль контрольных фонарей к станции.":"Запасной выход через насосную. Открывается после спада воды.",17,sage);
                var requirements=Map(Get(route,"requirements"));foreach(var required in List(Get(requirements,"flags"))){string key=Convert.ToString(required);string label=key=="route_known"?"Настил проверен":key=="radio_checked"?"Сигнал принят":key=="generator_repaired"?"Генератор работает":key=="group_ready"?"План согласован":key=="safe_weather"?"Погода позволяет выйти":"Подготовка закончена";bool ready=key=="safe_weather"?!Bool(Map(Get(Model.State,"weather")),"danger"):Bool(Map(Get(Model.State,"flags")),key);if(key=="generator_repaired")ready=ready&&Float(Model.State,"generator")>10&&Float(Map(Get(Model.State,"resources")),"fuel")>0;Small(body,(ready?"✓  ":"○  ")+label,16,ready?sage:warm);}
                string cost=StockText(Map(Get(Map(Get(route,"requirements")),"resources")),true);if(cost.Length>0)Small(body,"На путь: "+cost,15,sage);
                Choice(body,Bool(route,"ready")?"Собрать группу и выйти":"Проверить готовность к этому пути",()=>BeginFinale(id),Bool(route,"ready"),20);
            }
            if(Bool(Map(Get(Model.State,"flags")),"route_known")&&!Bool(Map(Get(Model.State,"flags")),"group_ready"))Choice(body,"Согласовать общий выход"+DurationLabel(60)+EnergyLabel("gather_group"),()=>Act("gather_group"),false,19);
        }
        void ShowCampaignOutcome()
        {
            var result=Model.LastSceneResult;string text=Str(result,"text","Решение принято.");
            CloseModal();Refresh();if(modalKind=="event"||modalKind=="ending")return;
            ShowTransientActionResult("campaign_result","Решение принято",text);
        }
        IEnumerator CampaignHostRefusal()
        {
            var options=CaptureNode("Visitor response options");if(options!=null)options.SetActive(false);var visit=Model.HostVisit();var lines=List(Get(visit,"pose_lines"));
            if(activePortrait==null||ExteriorVisitorId!="host")yield break;
            activePortrait.SetHostPose(Mathf.Clamp(Int(visit,"meeting",1)*2,1,8));var line=CaptureNode("Current dialogue line");if(line==null)yield break;
            MakeDialogue(line.GetComponent<Text>(),"host",lines.Count>1?Convert.ToString(lines[1]):"Не открывайте. Ваша дверь всё равно когда-нибудь ошибётся за вас.");
            while(DialogueSpeechActive)yield return null;yield return new WaitForSecondsRealtime(.45f);Act("door_refuse");
        }
        IEnumerator CampaignScrollHint(ScrollRect scroll)
        {
            yield return null;Canvas.ForceUpdateCanvases();if(scroll==null||scroll.content.rect.height<=scroll.viewport.rect.height+16)yield break;
            var hint=Text("Колесо мыши — читать дальше",modalUI.transform,13,sage,utilityFont);hint.name="Continue reading hint";hint.raycastTarget=false;hint.rectTransform.anchorMin=new Vector2(.61f,.04f);hint.rectTransform.anchorMax=new Vector2(.956f,.082f);hint.rectTransform.offsetMin=hint.rectTransform.offsetMax=Vector2.zero;
        }
    }
}
