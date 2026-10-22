using System.Collections.Generic;
namespace AfterTheKnock
{
    public static class StoryAlarmSystem
    {
        public static bool Enabled(Dictionary<string,object> state)=>D.B(C.M(state,"flags"),"story_alarm_flow")&&TimeCycleSystem.Enabled(state);
        public static string TargetForPhase(Dictionary<string,object> state)=>TimeCycleSystem.Phase(state)=="morning"?"evening":"morning";
        public static int TargetMinute(Dictionary<string,object> state)=>Enabled(state)&&D.S(C.M(state,"flags"),"story_alarm_target")=="evening"?980:480;
        public static string TimeText(Dictionary<string,object> state)=>TargetMinute(state)==980?"16:20":"08:00";
        public static bool Ready(Dictionary<string,object> state,string target)
        {
            if(StoryProgressionSystem.Enabled(state))return D.B(AlarmClockSystem.Snapshot(state),"tested");
            var snap=AlarmClockSystem.Snapshot(state);int minute=target=="evening"?980:480,now=C.Now(state),due=now-now%1440+minute;if(due<=now)due+=1440;
            return D.B(snap,"ready")&&D.I(snap,"target_minute")==minute&&D.I(snap,"due_at")==due;
        }
        public static string Guide(Dictionary<string,object> state,string target)
        {
            if(StoryProgressionSystem.Enabled(state))return "Будильник можно завести и проверить как обычный предмет. Его стрелки не запускают ожидание и не назначают дежурного: новая часть истории начинается отдельным переходом в плане.";
            if(target=="evening")return "Вера: «Перед дневным отдыхом поставь будильник на 16:20 — на циферблате это 4:20. Встанем к вечерним делам. Новых сил до следующего утра не прибавится».";
            return D.B(C.M(state,"flags"),"opening_player_watch")?"Вера: «Ты берёшь первую смену. Поставь будильник на 08:00 и проверь звонок: он напомнит закончить ночное дежурство. Если ляжешь раньше, сначала реши, кто слушает дверь». Так будильник не заменяет дежурного.":"Вера: «Дежурство решим отдельно. Перед ночью поставь будильник на 08:00, проверь звонок и верни рычажок. Утром пора проверить дом. На стук встаём сразу».";
        }
        public static string Problem(Dictionary<string,object> state,string action,Dictionary<string,object> payload)
        {
            if(StoryProgressionSystem.Enabled(state))return "";
            if(!Enabled(state))return "";
            string target=action=="read_book"?"morning":action=="sleep_until"?D.S(payload,"target"):"";
            if(target!="morning"&&target!="evening")return "";
            return Ready(state,target)?"":"Перед "+(action=="read_book"?"ночной сменой":"отдыхом")+" подойдите к будильнику в спальне: заведите, выставьте "+(target=="morning"?"08:00":"16:20 (4:20 на циферблате)")+", проверьте звонок и верните рычажок. "+(AlarmClockSystem.Due(state)?"Сначала остановите прежний сигнал.":"");
        }
        internal static string AfterTransition(Dictionary<string,object> state,string target,bool reached)
        {
            if(StoryProgressionSystem.Enabled(state))return "";
            if(!Enabled(state))return "";
            string text;
            if(target=="night")text="Вера: «Сигнал на 08:00 проверен. Смена началась; будильник напомнит про утро, а за дверью слушает тот, о ком договорились».";
            else if(!reached)text="Отдых прерван происходящим в доме до назначенного подъёма. Сначала разберитесь с ним; будильник сохраняет установленный срок.";
            else text=target=="morning"?"Будильник подал сигнал в 08:00. Ночная смена закончилась: пора осмотреть дом. Силы на новый день восстановлены с учётом последствий ночи.":"Будильник подал сигнал в 16:20. Дневной отдых закончен: усталость снизилась, пора готовить дом к ночи. Второго запаса энергии за этот день нет.";
            string id="story_alarm_result_"+D.I(C.M(state,"flags"),"alarm_clock_due_at")+"_"+target+"_"+(reached?"reached":"interrupted");
            if(!C.L(state,"journal").Exists(x=>D.S(D.Map(x),"id")==id))JournalSystem.Add(state,id,"observation","Сигнал к смене и отдыху",text,"alarm_clock",reached?"on_time":"interrupted");
            return text;
        }
    }
    public sealed partial class GameModel
    {
        ActionResult PerformStoryAlarm(string action,Dictionary<string,object> p)
        {
            if(action!="story_alarm_begin")return null;
            string target=D.S(p,"target");
            if(!StoryAlarmSystem.Enabled(State)||D.S(p,"source")!="alarm_clock"||(target!="morning"&&target!="evening"))return Error("Выберите будильник у кровати и время подъёма.");
            string phase=TimeCycleSystem.Phase(State);
            if(phase!="night"&&target!=StoryAlarmSystem.TargetForPhase(State))return Error("Сейчас нужен сигнал к "+(StoryAlarmSystem.TargetForPhase(State)=="morning"?"08:00":"16:20")+".");
            if(AlarmClockSystem.Due(State))return Error("Сначала остановите прежний сигнал верхним рычажком.");
            var f=C.M(State,"flags");if(D.S(f,"story_alarm_target")!=target)
            {
                if(D.F(f,"alarm_clock_lever")>AlarmClockSystem.Closed)return Error("Сначала остановите проверочный звонок верхним рычажком.");
                f["story_alarm_target"]=target;f["alarm_clock_tested"]=false;f["alarm_clock_progress"]=0d;f["alarm_clock_armed"]=false;f["alarm_clock_due_at"]=0;
            }
            string key="story_alarm_brief_"+D.I(State,"day")+"_"+target;
            if(!D.B(f,key)){f[key]=true;JournalSystem.Add(State,key,"observation","Время подъёма",StoryAlarmSystem.Guide(State,target));}
            AutoSave();return Success(StoryAlarmSystem.Guide(State,target));
        }
    }
}
