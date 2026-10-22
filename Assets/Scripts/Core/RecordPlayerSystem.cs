using System;
using System.Collections.Generic;

namespace AfterTheKnock
{
    // Lazy opt-in: existing saves retain the original direct music action.
    public static class RecordPlayerSystem
    {
        public const double Open=.95,Closed=.05,Audible=.001;
        static Dictionary<string,object> Flags(Dictionary<string,object> state)=>D.Map(D.Get(state,"flags"));
        public static bool Enabled(Dictionary<string,object> state)
        {var flags=Flags(state);return D.B(flags,"record_player_flow")&&D.I(flags,"record_player_version")==1;}
        internal static bool HasPower(Dictionary<string,object> state)=>FirstDaysSystem.PowerOn(state)&&(!StoryRecordPlayerSystem.Enabled(state)||D.F(state,"generator")>10&&D.F(C.M(state,"resources"),"fuel")>0&&!D.B(Flags(state),"generator_failed"));
        public static bool Ready(Dictionary<string,object> state)
        {
            var flags=Flags(state);
            return Enabled(state)&&D.F(flags,"record_player_disc")==1&&D.F(flags,"record_player_power")>=Open&&D.F(flags,"record_player_arm")>=Open&&D.F(flags,"record_player_needle")>=Open&&D.F(flags,"record_player_volume")>Audible&&HasPower(state);
        }
        public static bool Playing(Dictionary<string,object> state)=>Ready(state)&&(D.B(Flags(state),"record_player_charged")||StoryRecordPlayerSystem.Enabled(state));
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state)
        {
            var flags=Flags(state);
            return C.Obj("story_source",StoryRecordPlayerSystem.Source(state),"story_progress",D.F(flags,"story_record_host_progress"),"story_ready",StoryRecordPlayerSystem.Ready(state),"enabled",Enabled(state),"version",D.I(flags,"record_player_version"),"disc",D.F(flags,"record_player_disc"),"power",D.F(flags,"record_player_power"),"arm",D.F(flags,"record_player_arm"),"needle",D.F(flags,"record_player_needle"),"volume",D.F(flags,"record_player_volume",.65),"has_power",state.Count>0&&HasPower(state),"ready",Ready(state),"charged",D.B(flags,"record_player_charged"),"playing",Playing(state));
        }
        internal static string MusicProblem(Dictionary<string,object> state)
        {
            string storyProblem=StoryRecordPlayerSystem.MusicProblem(state);if(storyProblem!="")return storyProblem;
            if(!Enabled(state))return "";
            if(D.B(Flags(state),"record_player_charged"))return "Эта пластинка уже помогла передохнуть. Её можно остановить и включить снова.";
            return Ready(state)?"":"Сначала установите пластинку, включите питание, подведите тонарм и опустите иглу. Громкость должна быть слышна.";
        }
        internal static void Charge(Dictionary<string,object> state)
        {if(Enabled(state))C.M(state,"flags")["record_player_charged"]=true;}
    }

    public sealed partial class GameModel
    {
        public Dictionary<string,object> RecordPlayerSnapshot()=>RecordPlayerSystem.Snapshot(State);
        ActionResult PerformRecordPlayer(string action,Dictionary<string,object> payload)
        {
            if(action!="record_player_enable"&&action!="record_player_move")return null;
            var flags=C.M(State,"flags");
            if(action=="record_player_enable")
            {
                if(RecordPlayerSystem.Enabled(State))return Success("Проигрыватель уже доступен.");
                flags["record_player_flow"]=true;flags["record_player_version"]=1;
                foreach(string part in new[]{"disc","power","arm","needle"})flags["record_player_"+part]=0d;
                flags["record_player_volume"]=.65d;flags["record_player_charged"]=false;
                AutoSave();return Success("Установлю пластинку и подведу тонарм.");
            }
            if(!RecordPlayerSystem.Enabled(State)||D.S(payload,"source")!="record_player")return Error("Здесь нет доступного проигрывателя.");
            string partName=D.S(payload,"part");
            if(partName!="disc"&&partName!="power"&&partName!="arm"&&partName!="needle"&&partName!="volume")return Error("Эту деталь проигрывателя нельзя сдвинуть.");
            if(!C.Number(D.Get(payload,"value")))return Error("Не удалось определить движение.");
            double value=D.F(payload,"value");
            if(double.IsNaN(value)||double.IsInfinity(value)||value<0||value>1)return Error("Движение за пределами хода детали.");
            if(partName=="disc")
            {
                if(value!=0&&value!=1)return Error("Пластинку нужно установить на диск или убрать в конверт.");
                if(D.F(flags,"record_player_power")>RecordPlayerSystem.Closed||D.F(flags,"record_player_arm")>RecordPlayerSystem.Closed||D.F(flags,"record_player_needle")>RecordPlayerSystem.Closed)return Error("Сначала выключите проигрыватель, поднимите иглу и верните тонарм на опору.");
            }
            if(partName=="arm"&&D.F(flags,"record_player_needle")>RecordPlayerSystem.Closed)return Error("Сначала поднимите иглу, затем передвигайте тонарм.");
            if(partName=="needle"&&value>RecordPlayerSystem.Closed)
            {
                if(D.F(flags,"record_player_disc")!=1||D.F(flags,"record_player_power")<RecordPlayerSystem.Open||D.F(flags,"record_player_arm")<RecordPlayerSystem.Open||!RecordPlayerSystem.HasPower(State))return Error("Иглу опускают над установленной пластинкой при включённом питании.");
            }
            flags["record_player_"+partName]=value;
            if(partName=="disc"&&value==0)flags["record_player_charged"]=false;
            AutoSave();return Success(RecordPlayerSystem.Playing(State)?"Пластинка звучит.":RecordPlayerSystem.Ready(State)?"Проигрыватель готов. Можно передохнуть под музыку.":"Деталь проигрывателя сдвинута.");
        }
    }
}
