using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public static class SupplyTripSystem
    {
        public const int Duration=90;
        static readonly string[] Couriers={"vera","lev","nina","pavel"};
        public static Dictionary<string,object> Cost()=>C.Obj("food",1,"water",1);
        public static Dictionary<string,object> Reward()=>C.Obj("food",3,"water",2,"medicine",1);
        public static bool IsSupplyTrip(Dictionary<string,object> task)=>D.B(task,"supply_trip");
        public static string Problem(Dictionary<string,object> state,Dictionary<string,object> content,string id)
        {
            var flags=C.M(state,"flags");
            if(OpeningSystem.Active(state)||D.I(state,"day")<5||!D.B(flags,"mainline_pharmacy_verified"))return "Сначала проверим аптечный пост вместе с Верой. Короткие выходы появятся после её возвращения с припасами.";
            if(D.B(flags,"mainline_operation_active"))return "Участники сейчас выполняют общую операцию. Отдельные вылазки начнём после возвращения.";
            if(D.S(state,"visitor")!=""||D.B(flags,"mainline_host_waiting")||C.M(state,"pending_event").Count>0)return "Сначала отвечу гостю и закончу текущую ситуацию у двери.";
            int minute=D.I(state,"minute"),dawn=TimeCycleSystem.Enabled(state)?420:480;int nightLeft=minute>=1200?1440-minute+dawn:minute<dawn?dawn-minute:0;
            if(StoryProgressionSystem.Enabled(state)?TimeCycleSystem.Phase(state)!="night":nightLeft<Duration||TimeCycleSystem.Enabled(state)&&TimeCycleSystem.Phase(state)!="night")return StoryProgressionSystem.Enabled(state)?"Короткий выход доступен в ночной части истории. Участник вернётся при явном завершении поручений.":"До рассвета нужно успеть вернуться. Короткий выход занимает 90 минут и доступен ночью.";
            if(C.L(state,"tasks").Select(D.Map).Any(IsSupplyTrip))return "Один участник уже собирает припасы. Сначала дождёмся его возвращения.";
            if(D.I(flags,"supply_trip_day",-1)==D.I(state,"day"))return "Сегодня запас на проверенном участке уже собран. Следующий короткий выход — в другой день.";
            if(!Couriers.Contains(id))return "Для короткого выхода подходят Вера, Лев, Нина или Павел. Другим участникам сейчас нужны их сюжетные дела.";
            var person=ModernizationSystem.Entity(state,id);
            bool known=MainlineKnowledgeSystem.Known(state,id)||id=="vera"&&D.B(flags,"opening_vera");
            if(!known||D.S(person,"status")!="resident")return "Отправить можно только знакомого жильца, который сейчас находится в доме.";
            if(TaskSystem.Busy(state,id)||D.S(person,"current_task")!="")return "Этот человек уже занят. Дождусь завершения поручения.";
            if(D.F(person,"health")<50||D.F(person,"fatigue")>65||D.F(person,"trust")<35)return "Для выхода нужны здоровье не ниже 50, усталость не выше 65 и доверие не ниже 35.";
            var stage=MainlineSystem.Stage(state,content);
            if(!StoryProgressionSystem.Enabled(state)&&C.L(stage,"residents").Concat(C.L(stage,"actions").Select(D.Map).SelectMany(a=>C.L(a,"residents"))).Any(p=>Convert.ToString(p)==id))return "Этот человек нужен в текущем сюжетном деле. Сначала закончим его.";
            if(!TaskSystem.Affordable(state,Cost()))return "На дорогу нужны одна порция еды и одна фляга воды.";
            if(!TaskSystem.Affordable(state,SupplyTripPreparationSystem.Cost(state)))return "Для защитной стяжки нужен 1 материал. Можно выбрать проверенный минимальный комплект.";
            return "";
        }
        public static string Start(Dictionary<string,object> state,Dictionary<string,object> content,string id)
        {
            string problem=Problem(state,content,id);if(problem!="")return problem;
            int now=C.Now(state);var person=ModernizationSystem.Entity(state,id);
            TaskSystem.Spend(state,Cost());TaskSystem.Spend(state,SupplyTripPreparationSystem.Cost(state));C.M(state,"flags")["supply_trip_day"]=D.I(state,"day");
            var task=C.Obj("id",id+"_supply_"+now,"npc",id,"entity_id",id,"character_id",D.S(person,"character_id",id),"task","expedition","supply_trip",true,"supply_version",1,"start_at",now,"finish_at",now+Duration,"midpoint",now+Duration/2,"target","","complication",true,"skill",D.F(C.M(person,"skills"),"observation",2));
            SupplyTripPreparationSystem.Stamp(state,task);C.L(state,"tasks").Add(task);person["status"]="away";person["current_task"]="expedition";person["location"]="pharmacy";person.Remove("room_slot");
            JournalSystem.Note(state,D.S(person,"name")+(StoryProgressionSystem.Enabled(state)?": вышел за припасами до завершения поручений; на дорогу выданы еда и вода.":": короткий выход за припасами, 90 минут; на дорогу выданы еда и вода."));return "";
        }
        public static void Finish(Dictionary<string,object> state,Dictionary<string,object> task)
        {
            var person=ModernizationSystem.Entity(state,D.S(task,"npc"));
            if(D.S(person,"status")=="dead")return;
            foreach(var stock in Reward())C.Add(C.M(state,"resources"),stock.Key,Convert.ToDouble(stock.Value),0,100000);
            person["status"]="resident";person["current_task"]="";person["location"]="hub";C.Add(person,"fatigue",18);
            SupplyTripPreparationSystem.Reward(state,task);
            JournalSystem.Note(state,D.S(person,"name")+": вернулся с короткого выхода. Принесены 3 еды, 2 воды и 1 лекарство; усталость +18.");
        }
        public static bool Validate(Dictionary<string,object> state)
        {
            if(!SupplyTripPreparationSystem.Validate(state))return false;
            foreach(var task in C.L(state,"tasks").Select(D.Map).Where(t=>t.ContainsKey("supply_trip")))
            {
                if(!(D.Get(task,"supply_trip") is bool)||!D.B(task,"supply_trip")||!C.Number(D.Get(task,"supply_version"))||D.F(task,"supply_version")!=1||D.S(task,"task")!="expedition"||!Couriers.Contains(D.S(task,"npc"))||!D.B(task,"complication")||D.I(task,"finish_at")-D.I(task,"start_at")!=Duration||D.I(task,"midpoint")!=D.I(task,"start_at")+Duration/2)return false;
                if(D.I(C.M(state,"flags"),"supply_trip_day",-1)!=D.I(task,"start_at")/1440+1)return false;
                if(task.ContainsKey("prepared_return")||task.ContainsKey("return_preparation")||task.ContainsKey("reckless")||task.ContainsKey("recalled"))return false;
            }
            return true;
        }
    }
}
