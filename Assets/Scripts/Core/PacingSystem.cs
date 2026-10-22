using System;
using System.Collections.Generic;

namespace AfterTheKnock
{
    internal static class PacingSystem
    {
        internal static bool Enabled(Dictionary<string,object> content)=>D.B(C.M(content,"pacing"),"enabled");
        internal static int Duration(Dictionary<string,object> content,string action,int fallback)
        {return Enabled(content)?Math.Max(0,Math.Min(360,D.I(C.M(C.M(content,"pacing"),"action_minutes"),action,fallback))):fallback;}
        internal static bool IsNight(Dictionary<string,object> state)
        {int minute=D.I(state,"minute");return minute>=1200||minute<420;}
        internal static string Problem(Dictionary<string,object> state,Dictionary<string,object> content,string action,int duration)
        {
            if(StoryProgressionSystem.Enabled(state))return "";
            if(!Enabled(content))return "";
            if(action.StartsWith("door_",StringComparison.Ordinal)&&action!="door_peek"&&!IsNight(state)&&D.S(state,"visitor")!="")return "Встречи у двери проходят ночью. Сейчас крыльцо пустеет до следующего стука.";
            if(action!="repair"&&action!="day_job")return "";
            var pacing=C.M(content,"pacing");int minute=D.I(state,"minute"),start=D.I(pacing,"day_start",480),end=D.I(pacing,"night_start",1200);
            if(minute<start||minute>=end)return "Домашние дела оставьте на день. Ночью нужно слушать дверь и окна.";
            if(minute+duration>end)return "До ночи не успеть закончить эту работу. Отдохните или выберите дело покороче.";
            return "";
        }
    }
}
