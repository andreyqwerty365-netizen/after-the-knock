using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace AfterTheKnock
{
    public static class MainlineKnowledgeSystem
    {
        public static bool Known(Dictionary<string,object> state,string id)
        {
            var flags=C.M(state,"flags");
            if(D.B(flags,"visitor_identified_"+id)||D.B(flags,"admitted_"+id)||D.B(flags,"mainline_"+id+"_met"))return true;
            if(flags.Any(p=>p.Key.StartsWith("conversation_heard_"+id+"_",StringComparison.Ordinal)&&D.B(flags,p.Key)))return true;
            var completed=C.L(C.M(state,"mainline_state"),"completed");
            return id=="pavel"&&(D.B(flags,"mainline_pavel_useful")||completed.Any(p=>Convert.ToString(p).StartsWith("pavel_useful:",StringComparison.Ordinal)))
                ||id=="viktor"&&completed.Any(p=>Convert.ToString(p).StartsWith("viktor_visit:",StringComparison.Ordinal));
        }
        public static string Name(Dictionary<string,object> state,string id)
        {
            var person=ModernizationSystem.Entity(state,id);
            return Known(state,id)?D.S(person,"name","Посетитель"):D.S(person,"gender")=="female"?"Незнакомая женщина":"Незнакомый мужчина";
        }
        public static string Label(Dictionary<string,object> state,string text)
        {
            if(!Known(state,"pavel"))foreach(var pair in new[]{new[]{"Павел","новый посетитель"},new[]{"Павла","нового посетителя"},new[]{"Павлу","новому посетителю"},new[]{"Павлом","новым посетителем"},new[]{"Павле","новом посетителе"}})text=Regex.Replace(text,@"\b"+pair[0]+@"\b",pair[1]);
            if(!Known(state,"viktor"))foreach(var pair in new[]{new[]{"Виктор","новый посетитель"},new[]{"Виктора","нового посетителя"},new[]{"Виктору","новому посетителю"},new[]{"Виктором","новым посетителем"},new[]{"Викторе","новом посетителе"}})text=Regex.Replace(text,@"\b"+pair[0]+@"\b",pair[1]);
            return text;
        }
        public static string Objective(Dictionary<string,object> state,Dictionary<string,object> stage,string text)
        {
            string id=D.S(stage,"id");
            if(id=="pavel_useful"&&!Known(state,"pavel"))return "Дождусь следующего гостя у входной двери. После знакомства решу, кому поручить учёт и смены.";
            if(id=="viktor_visit"&&!Known(state,"viktor"))return "У входной двери встречу нового посетителя и расспрошу о его пути.";
            return text;
        }
    }
}
