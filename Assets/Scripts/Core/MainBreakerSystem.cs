using System;
using System.Collections.Generic;
namespace AfterTheKnock
{
    // Explicitly selected only by a fresh prologue; legacy saves keep their route.
    public static class MainBreakerSystem
    {
        public const double CoverOpen=.75,LeverOn=.999;
        public static bool Enabled(Dictionary<string,object> s)=>D.B(C.M(s,"flags"),"main_breaker_flow")&&D.I(C.M(s,"flags"),"main_breaker_version")==1;
        public static bool Connected(Dictionary<string,object> s)=>!Enabled(s)||D.F(C.M(s,"flags"),"main_breaker_lever")>=LeverOn;
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s)
        {
            var f=C.M(s,"flags");return C.Obj("enabled",Enabled(s),"version",D.I(f,"main_breaker_version"),"cover",D.F(f,"main_breaker_cover"),"lever",D.F(f,"main_breaker_lever"),"first_on",D.B(f,"main_breaker_first_on"),"powered",FirstDaysSystem.PowerOn(s)&&D.F(s,"generator")>10&&D.F(C.M(s,"resources"),"fuel")>0,"failed",D.B(f,"first_night_generator_failed")&&!D.B(f,"first_night_generator_fixed"));
        }
        public static void AfterInspection(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(!Enabled(s)||!OpeningSystem.Active(s)||D.I(s,"day")!=1)return;var f=C.M(s,"flags");
            if(!D.B(f,"main_breaker_first_on")||!D.B(f,"opening_prologue_finished")||!D.B(f,"opening_vera")||!D.B(f,"opening_water_checked")||!D.B(f,"opening_fuel_checked"))return;
            if(!D.B(f,"main_breaker_inspection_failed")){f["main_breaker_inspection_failed"]=true;OpeningSystem.FirstNightFailure(s);}
            if(!D.B(f,"lev_guide_admitted"))EventSystem.ArriveOpeningGuide(s,content);
        }
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> MainBreakerSnapshot()=>MainBreakerSystem.Snapshot(State);
        ActionResult PerformMainBreaker(string action,Dictionary<string,object> p)
        {
            if(action!="opening_main_breaker_enable"&&action!="main_breaker_move")return null;
            var f=C.M(State,"flags");
            if(action=="opening_main_breaker_enable")
            {
                if(MainBreakerSystem.Enabled(State))return Success("Главный рубильник уже включён в маршрут вступления.");
                if(!OpeningSystem.Active(State)||D.I(State,"day")!=1||D.I(f,"opening_prologue_step")!=0||D.B(f,"opening_prologue_finished")||D.B(f,"opening_prologue_heard")||D.B(f,"opening_vera")||D.B(f,"opening_water_checked")||D.B(f,"opening_fuel_checked")||D.B(f,"generator_started")||f.ContainsKey("opening_prologue_tuning"))return Error("Начатое вступление продолжим по прежнему маршруту.");
                f["main_breaker_flow"]=true;f["main_breaker_version"]=1;f["main_breaker_cover"]=0d;f["main_breaker_lever"]=0d;f["main_breaker_first_on"]=false;f["main_breaker_inspection_failed"]=false;
                f["generator_started"]=true;
                string guidance="Двигатель уже работает. Проверю главный рубильник на верхней площадке лестницы в подвал, чтобы подключить свет в доме.";
                JournalSystem.Note(State,guidance);
                AutoSave();return Success(guidance);
            }
            if(!MainBreakerSystem.Enabled(State)||D.S(p,"source")!="main_breaker")return Error("Здесь нет доступного главного рубильника.");
            string part=D.S(p,"part");if(part!="cover"&&part!="lever")return Error("У этой детали нет такого движения.");
            if(!C.Number(D.Get(p,"value")))return Error("Не удалось определить движение.");double amount=D.F(p,"value");
            if(double.IsNaN(amount)||double.IsInfinity(amount)||amount<0||amount>1)return Error("Движение за пределами хода детали.");
            if(part=="lever"&&D.F(f,"main_breaker_cover")<MainBreakerSystem.CoverOpen)return Error("Сначала откройте защитную крышку.");
            f["main_breaker_"+part]=amount;
            if(part=="lever"&&amount>=MainBreakerSystem.LeverOn&&!D.B(f,"main_breaker_first_on")&&!D.B(f,"first_night_generator_failed"))
            {
                f["main_breaker_first_on"]=true;f["opening_prologue_switch"]=true;f["opening_generator_start_shown"]=true;
                JournalSystem.Add(State,"opening_main_breaker_on","observation","Главный рубильник","Защитная крышка открыта. Я перевёл рычаг — электрический свет загорелся в доме.","generator","arrival_power");
            }
            AutoSave();return Success("Деталь сдвинута.");
        }
    }
}
