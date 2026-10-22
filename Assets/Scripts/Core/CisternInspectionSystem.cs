using System;
using System.Collections.Generic;
namespace AfterTheKnock
{
    public static class CisternInspectionSystem
    {
        public const double LidOpen=.75;
        public static bool Enabled(Dictionary<string,object> s)=>D.B(C.M(s,"flags"),"cistern_inspection_flow")&&D.I(C.M(s,"flags"),"cistern_inspection_version")==1;
        public static bool Ready(Dictionary<string,object> s)=>D.B(C.M(s,"flags"),"cistern_inspection_observed");
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s)
        {
            var f=C.M(s,"flags");return C.Obj("enabled",Enabled(s),"version",D.I(f,"cistern_inspection_version"),"lid",D.F(f,"cistern_inspection_lid"),"progress",D.F(f,"cistern_inspection_progress"),"observed",Ready(s),"checked",D.B(f,"opening_water_checked"));
        }
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> CisternInspectionSnapshot()=>CisternInspectionSystem.Snapshot(State);
        ActionResult PerformCisternInspection(string action,Dictionary<string,object> p)
        {
            if(action!="opening_cistern_inspection_enable"&&action!="cistern_inspection_move"&&action!="cistern_inspection_observe")return null;var f=C.M(State,"flags");
            if(action=="opening_cistern_inspection_enable")
            {
                if(CisternInspectionSystem.Enabled(State))return Success("Осмотр цистерны уже доступен.");
                if(!OpeningSystem.Active(State)||D.B(f,"opening_water_checked"))return Error("Вода уже проверена или вступление завершено.");
                f["cistern_inspection_flow"]=true;f["cistern_inspection_version"]=1;f["cistern_inspection_lid"]=0d;f["cistern_inspection_progress"]=0d;f["cistern_inspection_observed"]=false;
                AutoSave();return Success("Проверю цистерну через её крышку.");
            }
            if(!CisternInspectionSystem.Enabled(State)||D.S(p,"source")!="cistern")return Error("Здесь нет доступного осмотра цистерны.");
            string problem=OpeningSystem.Problem(State,"opening_check_water",C.Obj());if(problem!="")return Error(problem);
            if(!C.Number(D.Get(p,"value")))return Error("Не удалось определить движение.");double value=D.F(p,"value");
            if(double.IsNaN(value)||double.IsInfinity(value)||value<0||value>1)return Error("Движение за пределами хода детали.");
            if(action=="cistern_inspection_move")
            {if(D.S(p,"part")!="lid")return Error("Эту деталь нельзя сдвинуть.");f["cistern_inspection_lid"]=value;}
            else
            {
                if(D.F(f,"cistern_inspection_lid")<CisternInspectionSystem.LidOpen)return Error("Сначала поднимите крышку — вода пока не видна.");
                if(D.F(C.M(State,"resources"),"water")<=0)return Error("В цистерне нет запаса воды.");
                double progress=Math.Max(value,D.F(f,"cistern_inspection_progress"));f["cistern_inspection_progress"]=progress;if(progress>=.999)f["cistern_inspection_observed"]=true;
            }
            AutoSave();return Success(action=="cistern_inspection_move"?"Крышка сдвинута.":CisternInspectionSystem.Ready(State)?"Уровень и поверхность воды осмотрены.":"Продолжу осмотр поверхности воды.");
        }
    }
}
