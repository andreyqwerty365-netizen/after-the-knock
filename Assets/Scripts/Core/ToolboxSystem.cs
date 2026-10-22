using System;
using System.Collections.Generic;
namespace AfterTheKnock
{
    // Small, persistent movements do not advance the story clock. The existing
    // wrench pickup remains the only inventory commit.
    public static class ToolboxSystem
    {
        public const double OpenEnough=.75,TrayClear=.85;
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state)
        {
            var f=C.M(state,"flags");return C.Obj("left",D.B(f,"toolbox_left"),"right",D.B(f,"toolbox_right"),"lid",Unit(D.F(f,"toolbox_lid")),"tray",Unit(D.F(f,"toolbox_tray")),"owned",D.B(f,"generator_wrench_owned"));
        }
        static double Unit(double v){return double.IsNaN(v)||double.IsInfinity(v)?0:Math.Max(0,Math.Min(1,v));}
        public static bool CanTake(Dictionary<string,object> state){var s=Snapshot(state);return D.F(s,"lid")>=OpenEnough&&D.F(s,"tray")>=TrayClear;}
        public static string Problem(Dictionary<string,object> state,string part,object value)
        {
            var s=Snapshot(state);
            if(part=="left"||part=="right")return !(value is bool)?"Не удалось сдвинуть защёлку.":D.F(s,"lid")>.025?"Сначала опустите крышку — тогда защёлка снова попадёт в паз.":"";
            if(part!="lid"&&part!="tray")return "У этой детали нет такого движения.";
            if(!C.Number(value))return "Не удалось определить движение.";double amount=Convert.ToDouble(value);
            if(double.IsNaN(amount)||double.IsInfinity(amount)||amount<0||amount>1)return "Движение за пределами хода детали.";
            if(part=="lid")
            {
                if(amount>0&&(!D.B(s,"left")||!D.B(s,"right")))return "Крышку держат защёлки. Откиньте обе.";
                if(amount<OpenEnough&&D.F(s,"tray")>.025)return "Сначала верните лоток внутрь ящика.";
            }
            else if(amount>0&&D.F(s,"lid")<OpenEnough)return "Приподнимите крышку выше, чтобы вынуть лоток.";
            return "";
        }
        public static string Move(Dictionary<string,object> state,string part,object value)
        {string problem=Problem(state,part,value);if(problem!="")return problem;C.M(state,"flags")["toolbox_"+part]=value;return "";}
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> ToolboxSnapshot(){return ToolboxSystem.Snapshot(State);}
        ActionResult MoveToolbox(Dictionary<string,object> p)
        {
            if(D.S(p,"source")!="basement_tools")return Error("Здесь нет ящика с инструментами.");
            string problem=OpeningSystem.Problem(State,"interaction_pickup_wrench",p);if(problem!="")return Error(problem);
            problem=ToolboxSystem.Move(State,D.S(p,"part"),D.Get(p,"value"));if(problem!="")return Error(problem);
            AutoSave();Notify();return new ActionResult(true,"Деталь сдвинута.");
        }
    }
}
