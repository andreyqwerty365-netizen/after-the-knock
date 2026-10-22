using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public static class SupplyTripPreparationSystem
    {
        public static readonly string[] Plans={"steady","careful","salvage"};
        public static string Plan(Dictionary<string,object> state)=>D.S(C.M(state,"flags"),"story_supply_plan","steady");
        public static Dictionary<string,object> Cost(Dictionary<string,object> state)=>Plan(state)=="careful"?C.Obj("materials",1):C.Obj();
        public static bool Wet(Dictionary<string,object> state)=>new[]{"rain","acid_rain","storm"}.Contains(D.S(C.M(state,"weather"),"id"))||D.B(C.M(state,"flags"),"room_damp");
        public static string Description(Dictionary<string,object> state,string plan)
            =>plan=="careful"?"Защитная стяжка · дополнительно 1 материал · 3 еды, 3 воды, 1 лекарство; усталость +18":plan=="salvage"?"Поднять добавочный груз · без расхода комплекта · базовые 3 еды, 2 воды, 1 лекарство и "+(Wet(state)?"1 материал из-за мокрого настила":"2 материала")+"; усталость +26":"Проверенный минимум · 3 еды, 2 воды, 1 лекарство; усталость +18";
        public static string Select(Dictionary<string,object> state,string plan)
        {
            if(!Plans.Contains(plan))return "Нет такого комплекта.";
            if(OpeningSystem.Active(state)||D.I(state,"day")<5||!D.B(C.M(state,"flags"),"mainline_pharmacy_verified"))return "Сначала проверим аптечный пост.";
            if(D.B(C.M(state,"flags"),"mainline_operation_active")||C.L(state,"tasks").Select(D.Map).Any(SupplyTripSystem.IsSupplyTrip))return "Комплект можно менять до выхода, когда участник ещё в доме.";
            C.M(state,"flags")["story_supply_plan"]=plan;return "";
        }
        public static void Stamp(Dictionary<string,object> state,Dictionary<string,object> task)
        {task["supply_plan"]=Plan(state);task["supply_wet"]=Wet(state);}
        public static void Reward(Dictionary<string,object> state,Dictionary<string,object> task)
        {
            string plan=D.S(task,"supply_plan","steady");var person=ModernizationSystem.Entity(state,D.S(task,"npc"));
            if(plan=="careful"){C.Add(C.M(state,"resources"),"water",1,0,100000);JournalSystem.Note(state,"Стяжка удержала дополнительную бутыль: к базовым припасам добавлена 1 вода.");}
            if(plan=="salvage"){int amount=D.B(task,"supply_wet")?1:2;C.Add(C.M(state,"resources"),"materials",amount,0,100000);C.Add(person,"fatigue",8);JournalSystem.Note(state,"Добавочный груз: "+amount+" материала; усталость дополнительно +8. "+(D.B(task,"supply_wet")?"На мокром настиле часть груза оставлена. Базовые припасы сохранены.":"Настил позволил перенести оба свёртка."));}
        }
        public static bool Validate(Dictionary<string,object> state)
        {
            var flags=C.M(state,"flags");if(flags.ContainsKey("story_supply_plan")&&!Plans.Contains(D.S(flags,"story_supply_plan")))return false;
            foreach(var task in C.L(state,"tasks").Select(D.Map).Where(SupplyTripSystem.IsSupplyTrip))
                if(task.ContainsKey("supply_plan")&&(!Plans.Contains(D.S(task,"supply_plan"))||!(D.Get(task,"supply_wet") is bool)))return false;
            return true;
        }
    }
}
