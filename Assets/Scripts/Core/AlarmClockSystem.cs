using System;
using System.Collections.Generic;

namespace AfterTheKnock
{
    public static class AlarmClockSystem
    {
        public const double Target=2d/3d,Snap=.025,Open=.95,Closed=.05;
        public const int TargetMinute=480;
        static Dictionary<string,object> Flags(Dictionary<string,object> state)=>D.Map(D.Get(state,"flags"));
        public static bool Enabled(Dictionary<string,object> state)=>D.B(Flags(state),"alarm_clock_flow");
        internal static double TargetFor(Dictionary<string,object> state)=>(StoryAlarmSystem.TargetMinute(state)%720)/720d;
        internal static bool OnTarget(double setting)=>Math.Abs(setting-Target)<=Snap+1e-12;
        internal static bool OnTarget(Dictionary<string,object> state,double setting)=>Math.Abs(setting-TargetFor(state))<=Snap+1e-12;
        internal static bool Prepared(Dictionary<string,object> state)
        {var f=Flags(state);return Enabled(state)&&D.F(f,"alarm_clock_wind")>=Open&&OnTarget(state,D.F(f,"alarm_clock_setting",.25d));}
        public static bool Due(Dictionary<string,object> state)
        {var f=Flags(state);return Enabled(state)&&D.B(f,"alarm_clock_armed")&&D.I(f,"alarm_clock_due_at")>0&&C.Now(state)>=D.I(f,"alarm_clock_due_at");}
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state)
        {
            var f=Flags(state);bool due=Due(state),prepared=Prepared(state),tested=D.B(f,"alarm_clock_tested"),armed=D.B(f,"alarm_clock_armed");double lever=D.F(f,"alarm_clock_lever");
            return C.Obj("enabled",Enabled(state),"wind",D.F(f,"alarm_clock_wind"),"setting",D.F(f,"alarm_clock_setting",.25d),"lever",due?1d:lever,"progress",D.F(f,"alarm_clock_progress"),"tested",tested,"armed",armed,"due_at",D.I(f,"alarm_clock_due_at"),"ringing",due||prepared&&lever>=Open,"ready",prepared&&tested&&lever<=Closed&&armed&&!due,"target",TargetFor(state),"target_minute",StoryAlarmSystem.TargetMinute(state));
        }
        internal static int NextMorning(Dictionary<string,object> state)
        {int now=C.Now(state),next=now-now%1440+StoryAlarmSystem.TargetMinute(state);return next<=now?next+1440:next;}
    }

    public sealed partial class GameModel
    {
        public Dictionary<string,object> AlarmClockSnapshot()=>AlarmClockSystem.Snapshot(State);
        ActionResult PerformAlarmClock(string action,Dictionary<string,object> payload)
        {
            if(action!="alarm_clock_enable"&&action!="alarm_clock_move"&&action!="alarm_clock_tick"&&action!="alarm_clock_dismiss")return null;
            var f=C.M(State,"flags");
            if(action=="alarm_clock_enable")
            {
                if(AlarmClockSystem.Enabled(State))return Success("Будильник уже доступен.");
                f["alarm_clock_flow"]=true;f["alarm_clock_wind"]=0d;f["alarm_clock_setting"]=.25d;f["alarm_clock_lever"]=0d;f["alarm_clock_progress"]=0d;f["alarm_clock_tested"]=false;f["alarm_clock_armed"]=false;f["alarm_clock_due_at"]=0;
                AutoSave();return Success("Заведу будильник и проверю сигнал к "+StoryAlarmSystem.TimeText(State)+".");
            }
            if(!AlarmClockSystem.Enabled(State)||D.S(payload,"source")!="alarm_clock")return Error("Здесь нет доступного механического будильника.");
            if(action=="alarm_clock_tick")
            {
                if(!C.Number(D.Get(payload,"dt"))||!C.Number(D.Get(payload,"lever")))return Error("Не удалось определить движение рычажка или время проверки.");
                double dt=D.F(payload,"dt"),actualLever=D.F(payload,"lever");
                if(double.IsNaN(dt)||double.IsInfinity(dt)||dt<0||dt>.1||double.IsNaN(actualLever)||double.IsInfinity(actualLever)||actualLever<0||actualLever>1)return Error("Движение или время проверки вне допустимого диапазона.");
                if(!AlarmClockSystem.Due(State)&&AlarmClockSystem.Prepared(State)&&D.F(f,"alarm_clock_lever")>=AlarmClockSystem.Open&&actualLever>=AlarmClockSystem.Open)
                {
                    double progress=Math.Min(1,D.F(f,"alarm_clock_progress")+dt/.8d);f["alarm_clock_progress"]=progress;if(progress>=1)f["alarm_clock_tested"]=true;
                }
                return new ActionResult(true,"");
            }
            bool due=AlarmClockSystem.Due(State);
            if(action=="alarm_clock_dismiss")
            {
                if(!due)return Error("Назначенный сигнал ещё не сработал.");
                StopDueAlarm();AutoSave();return Success("Сигнал выключен. Для следующего подъёма пружину нужно завести снова.");
            }
            string part=D.S(payload,"part");if(part!="wind"&&part!="setting"&&part!="lever")return Error("Эту деталь будильника нельзя сдвинуть.");
            if(!C.Number(D.Get(payload,"value")))return Error("Не удалось определить движение.");double value=D.F(payload,"value");
            if(double.IsNaN(value)||double.IsInfinity(value)||value<0||value>1)return Error("Движение за пределами хода детали.");
            double lever=D.F(f,"alarm_clock_lever");
            if(part!="lever")
            {
                if(due||lever>AlarmClockSystem.Closed)return Error("Сначала верните рычажок сигнала в закрытое положение.");
                if(part=="wind")
                {
                    value=Math.Max(D.F(f,"alarm_clock_wind"),value);
                    if(value==D.F(f,"alarm_clock_wind"))return Success("Пружина сохраняет набранный завод.");
                }
                else
                {
                    if(AlarmClockSystem.OnTarget(State,value))value=AlarmClockSystem.TargetFor(State);
                    if(value==D.F(f,"alarm_clock_setting",.25d))return Success("Время сигнала не изменилось.");
                    f["alarm_clock_tested"]=false;f["alarm_clock_progress"]=0d;f["alarm_clock_armed"]=false;f["alarm_clock_due_at"]=0;
                }
                f["alarm_clock_"+part]=value;
            }
            else
            {
                if(due&&value<=AlarmClockSystem.Closed){StopDueAlarm();AutoSave();return Success("Сигнал выключен. Пружина сигнала разряжена.");}
                if(value>=AlarmClockSystem.Open&&!AlarmClockSystem.Prepared(State))return Error("Сначала заведите пружину и установите сигнал на "+StoryAlarmSystem.TimeText(State)+".");
                bool arm=value<=AlarmClockSystem.Closed&&D.B(f,"alarm_clock_tested")&&AlarmClockSystem.Prepared(State)&&!D.B(f,"alarm_clock_armed");
                if(value==lever&&!arm)return Success("Положение рычажка не изменилось.");
                f["alarm_clock_lever"]=value;
                if(arm){f["alarm_clock_armed"]=true;f["alarm_clock_due_at"]=AlarmClockSystem.NextMorning(State);}
            }
            AutoSave();return Success(D.B(f,"alarm_clock_armed")?"Будильник поставлен на ближайшие "+StoryAlarmSystem.TimeText(State)+".":"Деталь будильника сдвинута.");
        }
        void StopDueAlarm()
        {var f=C.M(State,"flags");f["alarm_clock_lever"]=0d;f["alarm_clock_wind"]=0d;f["alarm_clock_progress"]=0d;f["alarm_clock_tested"]=false;f["alarm_clock_armed"]=false;f["alarm_clock_due_at"]=0;}
    }
}
