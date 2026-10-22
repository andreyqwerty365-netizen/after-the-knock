using System;
using System.Collections.Generic;

namespace AfterTheKnock
{
    /// <summary>A first-evening use of the existing physical equipment, independent of daily work rewards.</summary>
    public static class NightPreparationSystem
    {
        public const string FuelJob="opening_night_fuel",RationsJob="opening_night_rations";
        static Dictionary<string,object> Flags(Dictionary<string,object> state)=>C.M(state,"flags");
        public static bool Enabled(Dictionary<string,object> state)=>D.B(Flags(state),"night_preparation_flow");
        public static bool IsJob(string id)=>id==FuelJob||id==RationsJob;
        public static bool Resolved(Dictionary<string,object> state,string kind)
        {var f=Flags(state);return D.B(f,"night_preparation_"+kind+"_done")||D.B(f,"night_preparation_"+kind+"_skipped");}
        public static bool Ready(Dictionary<string,object> state)=>!Enabled(state)||Resolved(state,"fuel")&&Resolved(state,"rations");
        public static bool CanPrepare(Dictionary<string,object> state)
        {var f=Flags(state);return Enabled(state)&&OpeningSystem.Active(state)&&D.I(state,"day")==1&&TimeCycleSystem.Phase(state)=="evening"&&D.B(f,"opening_vera")&&D.B(f,"opening_prologue_finished")&&D.S(state,"visitor")==""&&!D.B(f,"night_preparation_applied");}
        public static Dictionary<string,object> Offer(Dictionary<string,object> state,string id)
        {
            string kind=id==FuelJob?"fuel":id==RationsJob?"rations":"";
            if(kind==""||!CanPrepare(state)||Resolved(state,kind))return C.Obj();
            return C.Obj("id",id,"title",kind=="fuel"?"Чистое топливо для ночной смены":"Пайки для ночной смены","duration",0,"cost",C.Obj(),"reward",C.Obj());
        }
        public static string Guide(Dictionary<string,object> state)
        {
            if(!Enabled(state))return "";
            return "Вера: «Перед сменой займись запасом. В подвале слей топливо из канистры через фильтр: осадок в двигатель пускать нельзя. На кухне разбери ящик — две целые упаковки в запас, повреждённую отдельно. Потом решим, сколько есть и кто сядет у двери. Я могу дежурить первой, а могу отдохнуть, пока ты встречаешь гостей». Подготовка не тратит время, энергию или припасы. Отказ обсуждается у самого предмета: ночью потеряем до одной единицы соответствующего запаса.";
        }
        public static string Outcome(Dictionary<string,object> state)
        {return D.S(Flags(state),"night_preparation_outcome");}
        internal static void StartNight(Dictionary<string,object> state)
        {
            var f=Flags(state);if(!Enabled(state)||D.B(f,"night_preparation_applied")||!Ready(state)||D.I(state,"day")!=1||TimeCycleSystem.Phase(state)!="night")return;
            var resources=C.M(state,"resources");double fuelLost=D.B(f,"night_preparation_fuel_skipped")?Math.Min(1,Math.Max(0,D.F(resources,"fuel"))):0;
            double foodLost=D.B(f,"night_preparation_rations_skipped")?Math.Min(1,Math.Max(0,D.F(resources,"food"))):0;
            resources["fuel"]=Math.Max(0,D.F(resources,"fuel")-fuelLost);resources["food"]=Math.Max(0,D.F(resources,"food")-foodLost);
            f["night_preparation_applied"]=true;f["night_preparation_fuel_lost"]=fuelLost;f["night_preparation_food_lost"]=foodLost;
            string fuel=D.B(f,"night_preparation_fuel_done")?"В фильтре остался осадок. Чистая канистра закрыта и стоит у генератора; запас топлива сохранён.":"Нефильтрованный резерв пришлось отставить: на дне грязь. Потеря топлива: "+fuelLost.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+".";
            string food=D.B(f,"night_preparation_rations_done")?"Две целые упаковки отложены к смене, повреждённая лежит отдельно. Еда из-за повреждённой упаковки не потеряна.":"При раздаче обнаружилась повреждённая упаковка среди ночного запаса. Потеря еды: "+foodLost.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+".";
            string shift=D.B(f,"opening_player_watch")?"Первую смену держу я; Вера отдыхает. Если решу лечь, сначала передам ей дежурство.":"Первую смену держит Вера. Я могу передохнуть поблизости; на стук она меня позовёт.";
            string text=fuel+"\n\n"+food+"\n\n"+shift;
            f["night_preparation_outcome"]=text;JournalSystem.Add(state,"night_preparation_outcome","observation","Подготовка ночной смены",text,"night_preparation","result");
        }
    }

    public sealed partial class GameModel
    {
        ActionResult PerformNightPreparation(string action,Dictionary<string,object> payload)
        {
            if(action!="night_preparation_finish"&&action!="night_preparation_skip")return null;
            string kind=D.S(payload,"kind");if(kind!="fuel"&&kind!="rations")return Error("Выберите топливо или пайки для ночной смены.");
            if(!NightPreparationSystem.CanPrepare(State)||NightPreparationSystem.Resolved(State,kind))return Error("Это решение о подготовке уже принято или сейчас недоступно.");
            var f=C.M(State,"flags");bool skip=action=="night_preparation_skip";
            if(!skip)
            {
                if(kind=="fuel"&&(D.S(f,"fuel_transfer_job")!=NightPreparationSystem.FuelJob||!FuelTransferSystem.Ready(State)))return Error("Сначала слейте резерв через фильтр, верните канистру вертикально и закройте крышку.");
                if(kind=="rations"&&(D.S(f,"ration_crate_job")!=NightPreparationSystem.RationsJob||!RationCrateSystem.Ready(State)))return Error("Сначала разберите упаковки и закройте ящик с обеими скобами.");
                if(kind=="rations"&&D.S(f,"ration_crate_package_2")!="reject")return Error("Повреждённая упаковка попала в запас. Откройте ящик и переложите её в лоток «Отдельно».");
            }
            f["night_preparation_"+kind+(skip?"_skipped":"_done")]=true;
            string job=kind=="fuel"?NightPreparationSystem.FuelJob:NightPreparationSystem.RationsJob;
            if(kind=="fuel")FuelTransferSystem.Complete(State,job);
            else if(!skip)RationCrateSystem.Complete(State,job);
            else if(D.S(f,"ration_crate_job")==job)f["ration_crate_done"]=true;
            OpeningSystem.RestoreNightPlan(State);
            string text=skip?(kind=="fuel"?"Вера: «Ладно, резерв оставим как есть. Ночью грязное топливо придётся отставить — потеряем до 1 топлива. Работающий двигатель пока не трогаем».":"Вера: «Ящик оставляем неразобранным. Повреждённую упаковку обнаружим уже при раздаче — ночью потеряем до 1 еды»."):(kind=="fuel"?"На ткани остался тёмный осадок. Ставлю закрытую канистру у генератора. Вера: «Теперь есть чистый запас на смену. Пайки проверь на кухне, если ещё не разобрал».":"Целые упаковки отложены в запас, повреждённая отдельно. Вера: «Вот эти оставим дежурному. Теперь решим, сколько есть, и запишем, кто первым сядет у двери».");
            if(kind=="rations"&&StoryPumpSystem.Enabled(State)&&!StoryPumpSystem.Resolved(State))text+="\n\n"+(D.B(f,"opening_water_checked")?StoryPumpSystem.Guide(State):"Вера: «После осмотра цистерны зайди к насосу в подвале. Там проверим ручную подачу перед канистрой. Пока воду не проверили, запас не переливаем».");
            JournalSystem.Add(State,"night_preparation_"+kind,"observation",kind=="fuel"?"Запас топлива":"Ночные пайки",text);
            LastSceneResult=C.Obj("title","Перед ночным дежурством","text",text);AutoSave();return Success(text);
        }
    }
}
