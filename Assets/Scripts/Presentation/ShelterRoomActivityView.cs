using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string ActivityRoom=>currentRoomId!=""?currentRoomId:World!=null&&World.Basement!=null&&World.transform.InverseTransformPoint(World.Eye.transform.position).y<-.15f?"basement":"";
        void GoToActivityRoom(string room)
        {CloseModal();SelectObject(room);}

        void OpenStove()
        {
            OpenRoomTask("cook","kitchen");
        }

        void OpenRest(string room)
        {
            if(room=="bedroom"){if(RequireMechanicGuide("rest",()=>OpenRest(room)))return;if(Model.TimeCycleEnabled)OpenManualSleep();else SleepDialog();return;}
            OpenRoomTask("rest",room);
        }
        void OpenWatch()
        {
            if(RequireMechanicGuide("watch",OpenWatch))return;
            if(OpeningSystem.Active(Model.State)){OpenOpeningPreparation();return;}
            OpenRoomTask("watch","bedroom");
        }
        void OpenHousekeeping()
        {
            bool damp=Bool(Map(Get(Model.State,"flags")),"room_damp");var body=Overlay("housekeeping",750);Eyebrow(body,damp?"СПАЛЬНЯ / МОКРЫЙ ПОЛ":"СПАЛЬНЯ / ПОВРЕЖДЁННЫЙ УЧАСТОК");Heading(body,damp?"Убрать воду":"Привести комнату в порядок",42);
            Paragraph(body,damp?"Вода повредила комнату. Протру пол и заменю испорченные детали: понадобится один материал и три единицы энергии.":"Дом получил повреждения. Уберу следы и заменю испорченные детали: понадобится один материал и три единицы энергии.",21);
            var repair=Choice(body,damp?"Убрать воду и восстановить комнату":"Убрать следы и восстановить комнату",()=>{CloseModal();Act("dry_room");},true,21);repair.interactable=Model.Phase()!="Ночь";
            if(!repair.interactable)Small(body,"Уборкой можно заняться утром или вечером.",17,sage);Choice(body,"Вернуться в комнату",CloseModal,false,19);
        }

        void OpenMedical()
        {
            if(StoryItemSystem.Enabled(Model.State)&&StoryItemSystem.CurrentKind(Model.State,Model.Content)=="medicine")
            {
                var body=Overlay("story_item_medical",790);Eyebrow(body,"ЛАЗАРЕТ / ПОМОЩЬ МАРКУ");Heading(body,"Осмотр и обработка раны",36);
                Paragraph(body,StoryItemSystem.Guide(Model.State,"medicine"),21);
                var begin=Choice(body,"Текущее дело: подготовить проверенный препарат",()=>OpenStoryItem("medicine"),true,21);begin.name="Story item begin: medicine";begin.interactable=StoryItemSystem.CanBegin(Model.State,Model.Content,"medicine");
                if(!begin.interactable)Small(body,Str(Model.MainlineSnapshot(),"step_hint"),18,warm);
                Choice(body,"Осмотреть шкафчик для другого лечения",OpenMedicineCabinet,false,19);Choice(body,"Вернуться в комнату",CloseModal,false,19);return;
            }
            OpenMedicineCabinet();
        }

        void OpenStorage()
        {
            if(RequireMechanicGuide("supplies",OpenStorage))return;
            var body=Overlay("supplies",850);Eyebrow(body,"КЛАДОВАЯ / УЧЁТ И СНАРЯЖЕНИЕ");Heading(body,"Припасы",45);
            var stocks=InteractionSection(body,"Запасы");var stockGrid=InteractionChoices(stocks);
            var stock=Map(Get(Model.State,"resources"));foreach(var pair in resources)
            {
                var row=Row(stockGrid,30);row.name="Stock value: "+pair.Key;
                var label=Small(row,pair.Value,17,sage);label.GetComponent<LayoutElement>().flexibleWidth=1;
                var amount=Small(row,StockAmount(stock,pair.Key),20,paper);amount.alignment=TextAnchor.MiddleRight;
                var size=amount.GetComponent<LayoutElement>();size.minWidth=size.preferredWidth=Mathf.Max(56,amount.preferredWidth);
            }
            var checking=InteractionChoices(InteractionSection(body,"Проверка"));
            Choice(checking,"Пересчитать припасы вручную",()=>OpenItemInteraction("storage"),true,21);
            Choice(checking,"Проверить следы у шкафа",OpenStoryRatsOrLegacy,false,20);
            var supply=InteractionSection(body,"Снабжение");var supplyChoices=InteractionChoices(supply);
            AddWorldMainlineRoomAction(supplyChoices,"storage");
            if(Model.MainlineEnabled&&!OpeningSystem.Active(Model.State))Choice(supplyChoices,"Разобрать запас на сегодня",OpenSupplyWork,false,21);
            if(Model.MainlineEnabled)Choice(supplyChoices,"Короткая вылазка за припасами",()=>OpenSupplyTripPrepare(),false,21);
            else Choice(supplyChoices,"Подготовить вылазку",OpenStorageExpedition,false,21);
            if(Model.MainlineEnabled&&Str(Model.MainlineSnapshot(),"id")=="rescue_ready")AddStoryRescuePlan(supplyChoices);
            if(!Model.MainlineEnabled)Small(supply,"Перед выходом договоритесь с участником о личном пароле.",17,sage);
            Choice(InteractionFooter(body),"Вернуться в комнату",CloseModal,false,19);
        }

        void OpenStorageExpedition()
        {
            if(Model.MainlineEnabled){var locked=Overlay("expedition_locked",790);Heading(locked,"Вылазки",43);Paragraph(locked,"Сейчас выходы проходят по сюжету: сначала нужно проверить маршрут и договориться об участниках. Текущий план подскажет, где готовиться к ближайшему выходу.",21);Choice(locked,"Вернуться к припасам",OpenStorage,false,20);return;}
            if(RequireMechanicGuide("expedition",OpenStorageExpedition))return;
            var body=Overlay("expedition_people",810);Eyebrow(body,"КЛАДОВАЯ / ПОДГОТОВКА К ВЫХОДУ");Heading(body,"Кто пойдёт за припасами?",41);
            Paragraph(body,"Человек уйдёт из дома на несколько часов. Проверьте его силы и договоритесь о пароле: возвращение ещё не означает, что дверь можно сразу открыть.",21);
            foreach(var npc in Model.Entities().Where(n=>Str(n,"status")=="resident"))
            {string id=Str(npc,"entity_id");var button=Choice(body,Str(npc,"name",id)+" · "+HealthName(Int(npc,"health",100)),()=>OpenExpeditionPreparation(id),false,20);button.interactable=!List(Get(Model.State,"tasks")).Any(t=>Str(Map(t),"npc")==id);}
            Choice(body,"Проверить маршрут на карте",()=>SelectObject("map"),false,20);Choice(body,"К припасам",OpenStorage,false,19);
        }

        void OpenRoomTask(string task,string room)
        {
            if(ActivityRoom!=room){Notice("Подойдите к месту работы: "+RoomName(room)+".");return;}
            string guide=task=="cook"?"cooking":task=="rest"?"rest":task=="treat"?"medicine":task=="repair"?"generator":"watch";
            if(RequireMechanicGuide(guide,()=>OpenRoomTask(task,room)))return;
            var body=Overlay("room_task",830);Eyebrow(body,RoomName(room).ToUpperInvariant());Heading(body,TaskName(task),43);
            var data=Map(Get(Map(Get(Model.Content,"tasks")),task));
            string cost=StockText(TaskSystem.Cost(Model.Content,task),true);
            var terms=task=="watch"&&cost.Length==0?body:InteractionSection(body,"Условия");
            if(cost.Length>0)Small(terms,"Расход: "+cost+".",18,warm);
            if(task=="treat")
            {
                var patient=ModernizationSystem.AllEntities(Model.State).Where(AfterTheKnock.C.IsResident).OrderBy(n=>Float(n,"health")).FirstOrDefault();
                Small(terms,patient==null?"Сейчас нет пациента.":"Пациент: "+Str(patient,"name")+" · здоровье "+Int(patient,"health")+"/100",19,paper);
                Small(terms,"В шкафу: "+StockAmount(Map(Get(Model.State,"resources")),"medicine")+" наборов лекарств.",17,sage);
                AddWorldMainlineRoomAction(body,"infirmary");
            }
            else if(task=="cook")Small(terms,"Тёплая еда снизит голод жильцов; запас продуктов не увеличится.",18,sage);
            else if(task=="rest")Small(terms,"После отдыха усталость снизится на 55.",18,sage);
            if(task=="watch")
            {
                if(Model.PlayerWatch)Small(terms,"Эту смену держу я. Перед отдыхом можно передать её жильцу.",18,sage);
                var personal=Choice(InteractionChoices(body),"Я останусь у двери",()=>{
                    var result=Model.Perform("take_watch");Refresh();
                    if(!result.Ok){Notice(result.Message,warm);return;}
                    CloseModal();ShowThought(result.Message);
                },false,20);personal.name="Take personal watch";
            }
            if(OpeningSystem.Active(Model.State)&&task!="rest"&&task!="watch")Small(terms,"Поручения появятся после первой ночи.",18,warm);
            string skill=Str(data,"skill",task=="treat"?"medicine":task=="watch"?"observation":task);
            bool any=false;
            foreach(var npc in Model.Entities().Where(n=>Str(n,"status")=="resident"))
            {
                any=true;
                string id=Str(npc,"entity_id");var assigned=List(Get(Model.State,"tasks")).Select(Map).FirstOrDefault(t=>Str(t,"npc")==id);bool busy=assigned!=null;bool changeable=busy&&(Str(assigned,"task")=="rest"||Str(assigned,"task")=="watch")&&(task=="rest"||task=="watch");
                var person=InteractionSection(body,Str(npc,"name",id));
                Small(person,HealthName(Int(npc,"health",100))+" · усталость "+Int(npc,"fatigue")+"/100"+(task=="rest"?"":" · навык "+Float(Map(Get(npc,"skills")),skill,2).ToString("0")),17,sage);
                if(busy)Small(person,StoryMode?"Завершится "+TaskBoundaryLabel(Str(assigned,"task"))+": "+TaskName(Str(assigned,"task")):TaskName(Str(assigned,"task"))+" · осталось "+Mathf.Max(0,Int(assigned,"finish_at")-AfterTheKnock.C.Now(Model.State))+" мин",17,warm);
                string problem=busy&&!changeable?"Сначала дождитесь окончания поручения.":TaskSystem.Assign(D.Clone(Model.State),Model.Content,id,task,"",room);
                var choices=InteractionChoices(person);
                var button=Choice(choices,(task=="rest"?"Отправить отдыхать: ":"Поручить: ")+Str(npc,"name",id)+(StoryMode?" · "+TaskBoundaryLabel(task):DurationLabel(AssignmentMinutes(npc,data,task))),()=>AssignRoomTask(id,task,room),true,20);button.name="Room assignment: "+task+":"+id;button.interactable=problem==""&&(!OpeningSystem.Active(Model.State)||task=="rest"||task=="watch");
                if(problem!="")Small(person,problem,16,warm);
                if(busy&&Str(assigned,"task")==task&&(task=="rest"||task=="watch"))Choice(choices,"Отменить поручение",()=>{var result=Model.Perform("cancel_task",Payload("npc",id));Refresh();OpenRoomTask(task,room);Notice(result.Message,result.Ok?paper:warm);},false,19);
            }
            if(!any)Small(body,"В доме нет жильцов для этого поручения.",18,warm);
            if(task=="treat")Choice(InteractionChoices(body),"Проверить стол и журнал выдачи",()=>OpenItemInteraction("infirmary"),false,19);
            Choice(InteractionFooter(body),"Закончить",CloseModal,false,19);
        }
        int AssignmentMinutes(Dictionary<string,object> person,Dictionary<string,object> data,string task)
        {
            int duration=Int(data,"duration",TaskSystem.Durations[task]);double competence=D.F(AfterTheKnock.C.M(person,"skills"),Str(data,"skill",task=="treat"?"medicine":task=="watch"?"observation":task),2);
            double factor=task=="rest"||task=="watch"?1:Math.Max(.65,1.25-competence*.1)*(1+D.F(person,"fatigue")/150d+(100-D.F(person,"health"))/200d);
            return Math.Max(15,(int)Math.Ceiling(duration*factor));
        }

        void AssignRoomTask(string npc,string task,string room)
        {
            if(ActivityRoom!=room){Notice("Нужно остаться у места работы.");return;}
            var result=Model.Perform("assign",new Dictionary<string,object>{{"npc",npc},{"task",task},{"room",room}});Refresh();
            if(modalKind=="event"||modalKind=="ending")return;
            if(!result.Ok){OpenRoomTask(task,room);Notice(result.Message,warm);return;}
            CloseModal();Notice(Str(Npc(npc),"name")+" · "+TaskName(task)+" принято.",paper);
        }

        void ShowResidentAssignmentOptions(Transform body,string id)
        {
            if(Str(Npc(id),"status")!="resident")return;
            if(List(Get(Model.State,"tasks")).Select(Map).Any(t=>Str(t,"npc")==id&&(Str(t,"task")=="rest"||Str(t,"task")=="watch")))Choice(body,"Отменить поручение",()=>{var result=Model.Perform("cancel_task",Payload("npc",id));Refresh();OpenNarrativeAssignments(id);Notice(result.Message,result.Ok?paper:warm);},false,19);
            string here=ActivityRoom;
            foreach(string task in new[]{"cook","rest","watch","treat","repair"})
            {
                string selected=task,room=RoomActivitySystem.TaskRoom(task);bool local=RoomActivitySystem.AllowedTasks(here).Contains(task);
                if(local)room=here;
                var button=Choice(body,TaskName(task)+" · "+RoomName(room),()=>OpenResidentAssignment(id,selected,room),false,19);button.name="Resident assignment: "+task;
            }
        }
        void OpenResidentAssignment(string id,string task,string room)
        {
            string guide=task=="cook"?"cooking":task=="rest"?"rest":task=="treat"?"medicine":task=="repair"?"generator":"watch";
            if(RequireMechanicGuide(guide,()=>OpenResidentAssignment(id,task,room)))return;
            var person=Npc(id);var data=Map(Get(Map(Get(Model.Content,"tasks")),task));
            var body=Overlay("resident_assignment",790);Heading(body,Str(person,"name")+" · "+TaskName(task),37);
            Small(body,"Место: "+RoomName(room)+(StoryMode?" · "+TaskBoundaryLabel(task)+".":" · "+AssignmentMinutes(person,data,task)+" минут."),18,sage);
            if(task=="treat"){var patient=ModernizationSystem.AllEntities(Model.State).Where(AfterTheKnock.C.IsResident).OrderBy(n=>Float(n,"health")).FirstOrDefault();if(patient!=null)Small(body,"Пациент: "+Str(patient,"name")+" · здоровье "+Int(patient,"health")+"/100",18,paper);}
            string cost=StockText(TaskSystem.Cost(Model.Content,task),true);if(cost.Length>0)Small(body,"Будет потрачено: "+cost+".",18,warm);
            var confirm=Choice(body,"Подтвердить поручение",()=>{
                var result=Model.Perform("assign",new Dictionary<string,object>{{"npc",id},{"task",task},{"room",room}});Refresh();
                if(modalKind=="event"||modalKind=="ending")return;
                if(!result.Ok){Notice(result.Message,warm);return;}
                CloseModal();Notice(Str(person,"name")+" · "+TaskName(task)+" принято.",paper);
            },true,20);confirm.name="Confirm resident assignment: "+id+":"+task;
            Choice(body,"К распределению обязанностей",OpenDutyBoard,false,19);Choice(body,"Отменить",CloseModal,false,19);
        }
    }
}
