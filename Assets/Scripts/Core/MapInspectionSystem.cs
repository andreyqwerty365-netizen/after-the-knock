using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    public static class MapInspectionSystem
    {
        public const double Open=.95,Closed=.05;
        public static bool Enabled(Dictionary<string,object> state)=>D.B(C.M(state,"flags"),"map_inspection_flow")&&D.I(C.M(state,"flags"),"map_inspection_version")==1;
        public static bool Ready(Dictionary<string,object> state)
        {var flags=C.M(state,"flags");return Enabled(state)&&D.F(flags,"map_inspection_clip")>=Open&&D.F(flags,"map_inspection_first")>=Open&&D.F(flags,"map_inspection_second")>=Open;}
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state)
        {
            var flags=C.M(state,"flags");return C.Obj("enabled",Enabled(state),"version",D.I(flags,"map_inspection_version"),"clip",D.F(flags,"map_inspection_clip"),"first",D.F(flags,"map_inspection_first"),"second",D.F(flags,"map_inspection_second"),"route",D.S(flags,"map_inspection_route"),"ready",Ready(state));
        }
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> MapInspectionSnapshot()=>MapInspectionSystem.Snapshot(State);
        ActionResult PerformMapInspection(string action,Dictionary<string,object> payload)
        {
            if(action!="map_inspection_enable"&&action!="map_inspection_move"&&action!="map_inspection_select")return null;
            var flags=C.M(State,"flags");
            if(action=="map_inspection_enable")
            {
                if(MapInspectionSystem.Enabled(State))return Success("Карта уже доступна.");
                flags["map_inspection_flow"]=true;flags["map_inspection_version"]=1;flags["map_inspection_clip"]=0d;flags["map_inspection_first"]=0d;flags["map_inspection_second"]=0d;flags["map_inspection_route"]="";
                AutoSave();return Success("Сдвину скрепку и разверну карту.");
            }
            if(!MapInspectionSystem.Enabled(State)||D.S(payload,"source")!="map_inspection")return Error("Здесь нет доступной карты маршрутов.");
            if(action=="map_inspection_select")
            {
                if(StoryItemSystem.CurrentKind(State,Content)=="map")return Error("Здесь отдельно отмечают верхнюю тропу и непроверенные опоры. Финальные маршруты к этой сверке не относятся.");
                if(!MapInspectionSystem.Ready(State))return Error("Сначала полностью разверните карту.");
                if(OpeningSystem.Active(State))return Error("Проверенного маршрута ещё нет. Сначала обустроимся и переживём первую ночь.");
                string route=D.S(payload,"route");
                if(route==""||!C.L(C.M(C.M(Content,"campaign"),"finale"),"routes").Select(D.Map).Any(r=>D.S(r,"id")==route))return Error("Этот маршрут не отмечен на карте.");
                flags["map_inspection_route"]=route;AutoSave();return Success("Маркер установлен на выбранном маршруте. Проверьте условия выхода.");
            }
            string part=D.S(payload,"part");if(part!="clip"&&part!="first"&&part!="second")return Error("Эту деталь карты нельзя сдвинуть.");
            if(!C.Number(D.Get(payload,"value")))return Error("Не удалось определить движение.");double value=D.F(payload,"value");
            if(double.IsNaN(value)||double.IsInfinity(value)||value<0||value>1)return Error("Движение за пределами хода детали.");
            double clip=D.F(flags,"map_inspection_clip"),first=D.F(flags,"map_inspection_first"),second=D.F(flags,"map_inspection_second");
            if(part=="first"&&clip<MapInspectionSystem.Open)return Error("Сначала сдвиньте скрепку.");
            if(part=="second"&&first<MapInspectionSystem.Open)return Error("Сначала разверните первый сгиб карты.");
            if(part=="first"&&value<first&&second>MapInspectionSystem.Closed)return Error("Сначала сложите второй сгиб карты.");
            if(part=="clip"&&value<clip&&(first>MapInspectionSystem.Closed||second>MapInspectionSystem.Closed))return Error("Сначала сложите оба сгиба карты.");
            flags["map_inspection_"+part]=value;AutoSave();return Success(MapInspectionSystem.Ready(State)?"Карта развёрнута. Выберите известный маршрут маркером.":part=="clip"?"Скрепка сдвинута.":"Сгиб карты сдвинут.");
        }
    }
}
