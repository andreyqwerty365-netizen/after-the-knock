using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    public static class FuelTransferSystem
    {
        public const double Open=.95,Closed=.05,PourMinimum=.27,PourMaximum=.80;
        static Dictionary<string,object> Flags(Dictionary<string,object> state)=>D.Map(D.Get(state,"flags"));
        public static bool Enabled(Dictionary<string,object> state)=>D.B(Flags(state),"fuel_transfer_flow");
        public static bool Ready(Dictionary<string,object> state)
        {var f=Flags(state);return Enabled(state)&&D.F(f,"fuel_transfer_progress")>=1&&D.F(f,"fuel_transfer_cap")<=Closed&&D.F(f,"fuel_transfer_tilt")<=Closed;}
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state)
        {
            var f=Flags(state);return C.Obj("enabled",Enabled(state),"job",D.S(f,"fuel_transfer_job"),"cap",D.F(f,"fuel_transfer_cap"),"filter",D.F(f,"fuel_transfer_filter"),"tilt",D.F(f,"fuel_transfer_tilt"),"progress",D.F(f,"fuel_transfer_progress"),"ready",Ready(state),"done",D.B(f,"fuel_transfer_done"));
        }
        internal static string JobProblem(Dictionary<string,object> state,string id)
        {return Enabled(state)&&D.S(Flags(state),"fuel_transfer_job")==id&&!Ready(state)?"Сначала слейте топливо через фильтр, верните канистру вертикально и закройте крышку.":"";}
        internal static void Complete(Dictionary<string,object> state,string id)
        {if(Enabled(state)&&D.S(Flags(state),"fuel_transfer_job")==id)C.M(state,"flags")["fuel_transfer_done"]=true;}
    }

    public sealed partial class GameModel
    {
        public Dictionary<string,object> FuelTransferSnapshot()=>FuelTransferSystem.Snapshot(State);
        ActionResult PerformFuelTransfer(string action,Dictionary<string,object> payload)
        {
            if(action!="fuel_transfer_enable"&&action!="fuel_transfer_move"&&action!="fuel_transfer_tick")return null;
            var f=C.M(State,"flags");
            if(action=="fuel_transfer_enable")
            {
                string id=D.S(payload,"id");var job=DayJobs().FirstOrDefault(x=>D.S(x,"id")==id&&D.F(C.M(x,"reward"),"fuel")>0);
                if(job==null&&(id!=NightPreparationSystem.FuelJob||NightPreparationSystem.Offer(State,id).Count==0))return Error("Это дело по сбору топлива сейчас недоступно или уже выполнено.");
                if(FuelTransferSystem.Enabled(State)&&D.S(f,"fuel_transfer_job")==id)return Success("Канистра уже подготовлена для этого дела.");
                f["fuel_transfer_flow"]=true;f["fuel_transfer_job"]=id;f["fuel_transfer_cap"]=0d;f["fuel_transfer_filter"]=0d;f["fuel_transfer_tilt"]=0d;f["fuel_transfer_progress"]=0d;f["fuel_transfer_done"]=false;
                AutoSave();return Success("Открою канистру, установлю фильтр и аккуратно солью топливо.");
            }
            if(!FuelTransferSystem.Enabled(State)||D.S(payload,"source")!="fuel_transfer")return Error("Здесь нет подготовленной канистры для слива топлива.");
            if(NightPreparationSystem.IsJob(D.S(f,"fuel_transfer_job"))&&(!NightPreparationSystem.CanPrepare(State)||NightPreparationSystem.Resolved(State,"fuel")))return Error("Решение о ночном запасе уже принято или подготовка сейчас недоступна.");
            if(action=="fuel_transfer_tick")
            {
                object rawTilt=D.Get(payload,"tilt"),rawDt=D.Get(payload,"dt");
                if(!C.Number(rawTilt)||!C.Number(rawDt))return Error("Не удалось определить движение канистры.");
                double actualTilt=D.F(payload,"tilt"),dt=D.F(payload,"dt");
                if(double.IsNaN(actualTilt)||double.IsInfinity(actualTilt)||actualTilt<0||actualTilt>1||double.IsNaN(dt)||double.IsInfinity(dt)||dt<0||dt>.1)return Error("Движение или время слива вне допустимого диапазона.");
                if(!D.B(f,"fuel_transfer_done")&&D.F(f,"fuel_transfer_cap")>=FuelTransferSystem.Open&&D.F(f,"fuel_transfer_filter")>=FuelTransferSystem.Open&&actualTilt>=FuelTransferSystem.PourMinimum&&actualTilt<=FuelTransferSystem.PourMaximum)
                    f["fuel_transfer_progress"]=Math.Min(1,D.F(f,"fuel_transfer_progress")+dt/4d);
                // Per-frame input must not rotate autosaves or notify/rebuild the view.
                return new ActionResult(true,"");
            }
            string part=D.S(payload,"part");if(part!="cap"&&part!="filter"&&part!="tilt")return Error("Эту деталь канистры нельзя сдвинуть.");
            if(!C.Number(D.Get(payload,"value")))return Error("Не удалось определить движение.");double value=D.F(payload,"value");
            if(double.IsNaN(value)||double.IsInfinity(value)||value<0||value>1)return Error("Движение за пределами хода детали.");
            double tilt=D.F(f,"fuel_transfer_tilt");
            if(part=="cap"&&value<D.F(f,"fuel_transfer_cap")&&tilt>FuelTransferSystem.Closed)return Error("Сначала поставьте канистру вертикально, затем закройте крышку.");
            if(part=="filter"&&value!=D.F(f,"fuel_transfer_filter")&&tilt>FuelTransferSystem.Closed)return Error("Фильтр устанавливают и снимают при вертикальной канистре.");
            if(part=="tilt"&&value>tilt&&value>FuelTransferSystem.Closed&&(D.F(f,"fuel_transfer_cap")<FuelTransferSystem.Open||D.F(f,"fuel_transfer_filter")<FuelTransferSystem.Open))return Error("Перед сливом полностью откройте крышку и установите фильтр.");
            f["fuel_transfer_"+part]=value;AutoSave();return Success(FuelTransferSystem.Ready(State)?"Топливо слито, канистра закрыта. Можно закончить работу.":"Деталь канистры сдвинута.");
        }
    }
}
