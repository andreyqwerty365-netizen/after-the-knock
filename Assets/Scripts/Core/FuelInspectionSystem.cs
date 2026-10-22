using System;
using System.Collections.Generic;

namespace AfterTheKnock
{
    public static class FuelInspectionSystem
    {
        public const double CapOpen=.9,RodObserved=.98,Returned=.02;
        public static bool Enabled(Dictionary<string,object> state)=>D.B(C.M(state,"flags"),"fuel_inspection_flow")&&D.I(C.M(state,"flags"),"fuel_inspection_version")==1;
        public static bool Ready(Dictionary<string,object> state)
        {var flags=C.M(state,"flags");return Enabled(state)&&D.B(flags,"fuel_inspection_observed")&&D.F(flags,"fuel_inspection_rod")<=Returned&&D.F(flags,"fuel_inspection_cap")<=Returned;}
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state)
        {
            var flags=C.M(state,"flags");return C.Obj("enabled",Enabled(state),"version",D.I(flags,"fuel_inspection_version"),"cap",D.F(flags,"fuel_inspection_cap"),"rod",D.F(flags,"fuel_inspection_rod"),"observed",D.B(flags,"fuel_inspection_observed"),"ready",Ready(state),"checked",D.B(flags,"opening_fuel_checked"),"has_fuel",D.F(C.M(state,"resources"),"fuel")>0);
        }
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> FuelInspectionSnapshot()=>FuelInspectionSystem.Snapshot(State);
        ActionResult PerformFuelInspection(string action,Dictionary<string,object> payload)
        {
            if(action!="opening_fuel_inspection_enable"&&action!="fuel_inspection_move")return null;var flags=C.M(State,"flags");
            if(action=="opening_fuel_inspection_enable")
            {
                if(FuelInspectionSystem.Enabled(State))return Success("Физическая проверка топлива уже доступна.");
                if(!OpeningSystem.Active(State)||D.I(State,"day")!=1||D.I(flags,"opening_prologue_step")!=0||D.B(flags,"opening_prologue_finished")||D.B(flags,"opening_prologue_heard")||D.B(flags,"opening_vera")||D.B(flags,"opening_water_checked")||D.B(flags,"opening_fuel_checked")||flags.ContainsKey("opening_prologue_tuning"))return Error("Начатое вступление продолжим по прежнему маршруту.");
                flags["fuel_inspection_flow"]=true;flags["fuel_inspection_version"]=1;flags["fuel_inspection_cap"]=0d;flags["fuel_inspection_rod"]=0d;flags["fuel_inspection_observed"]=false;
                AutoSave();return Success("Проверю топливо по мерному щупу и закрою бак.");
            }
            if(!FuelInspectionSystem.Enabled(State)||D.S(payload,"source")!="fuel_inspection")return Error("Здесь нет доступной физической проверки топлива.");
            if(OpeningSystem.HoldFirstVisitor(State))return Error("За дверью ждёт Лев. Сначала поговорю с ним.");
            string problem=OpeningSystem.Problem(State,"opening_check_fuel",C.Obj());if(problem.Length>0)return Error(problem);
            string part=D.S(payload,"part");if(part!="cap"&&part!="rod")return Error("Эту деталь нельзя сдвинуть.");
            if(!C.Number(D.Get(payload,"value")))return Error("Не удалось определить движение.");double value=D.F(payload,"value");
            if(double.IsNaN(value)||double.IsInfinity(value)||value<0||value>1)return Error("Движение за пределами хода детали.");
            if(part=="rod"&&D.F(flags,"fuel_inspection_cap")<FuelInspectionSystem.CapOpen)return Error("Сначала открутите пробку бака.");
            if(part=="cap"&&D.F(flags,"fuel_inspection_rod")>FuelInspectionSystem.Returned&&value<D.F(flags,"fuel_inspection_cap"))return Error("Сначала верните мерный щуп в бак.");
            flags["fuel_inspection_"+part]=value;if(part=="rod"&&value>=FuelInspectionSystem.RodObserved)flags["fuel_inspection_observed"]=true;
            AutoSave();return Success(FuelInspectionSystem.Ready(State)?"Топливо осмотрено; щуп возвращён, бак закрыт.":part=="cap"?"Пробка сдвинута.":D.B(flags,"fuel_inspection_observed")?"Мерная отметка на щупе осмотрена.":"Мерный щуп сдвинут.");
        }
    }
}
