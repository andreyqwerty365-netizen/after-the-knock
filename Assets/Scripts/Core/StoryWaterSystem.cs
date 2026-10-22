using System;
using System.Collections.Generic;
namespace AfterTheKnock
{
    public static class StoryWaterSystem
    {
        static Dictionary<string,object> F(Dictionary<string,object> s)=>C.M(s,"flags");
        public static bool Enabled(Dictionary<string,object> s)=>TimeCycleSystem.Enabled(s)&&D.B(F(s),"story_water_flow");
        public static bool Resolved(Dictionary<string,object> s)=>D.B(F(s),"story_water_done")||D.B(F(s),"story_water_skipped");
        public static bool NightReady(Dictionary<string,object> s)=>!Enabled(s)||Resolved(s);
        public static bool CanPrepare(Dictionary<string,object> s)
        {var f=F(s);return Enabled(s)&&OpeningSystem.Active(s)&&D.I(s,"day")==1&&TimeCycleSystem.Phase(s)=="evening"&&D.B(f,"opening_prologue_finished")&&D.B(f,"opening_vera")&&D.B(f,"opening_water_checked")&&D.S(s,"visitor")==""&&!D.B(f,"story_water_applied");}
        public static bool Ready(Dictionary<string,object> s)
        {var f=F(s);return Enabled(s)&&D.B(f,"story_water_begun")&&D.F(f,"story_water_progress")>=.999999&&D.F(f,"story_water_cap")<=.05&&D.F(f,"story_water_tilt")<=.05;}
        public static string Guide(Dictionary<string,object> s)
        {
            string text="В подвале у цистерны приготовь канистру воды на ночную смену. Воду мы уже проверили. Открой крышку, поставь чистую ткань в воронку и заранее отмерь воду дежурному в чистую ёмкость, затем выпрями канистру и закрой оставшийся резерв. Ткань задержит сор, но не сделает неизвестную воду питьевой. Отложим работу — вернёмся позже; явно откажемся — при ночной раздаче в спешке прольём до 1 воды. Сколько есть и кто дежурит, решим отдельно.";
            if(C.IsResident(C.Npc(s,"vera")))return "Вера: «"+text+"».";
            if(C.IsResident(C.Npc(s,"lev")))return "Лев: «"+text+"».";
            return "У цистерны в подвале подготовлю канистру проверенной воды на ночь: крышка, чистая ткань в воронку, перелив, затем закрытая вертикальная канистра. Могу вернуться позже или явно отказаться с потерей до 1 воды ночью. Пайки и дежурство выберу отдельно.";
        }
        public static string Outcome(Dictionary<string,object> s)=>D.S(F(s),"story_water_outcome",D.S(F(s),"story_water_preparation_text"));
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s)
        {var f=F(s);return C.Obj("enabled",Enabled(s),"cap",D.F(f,"story_water_cap"),"filter",D.F(f,"story_water_filter"),"tilt",D.F(f,"story_water_tilt"),"progress",D.F(f,"story_water_progress"),"ready",Ready(s),"done",D.B(f,"story_water_done"),"skipped",D.B(f,"story_water_skipped"),"guide",Guide(s));}
        internal static void StartNight(Dictionary<string,object> s)
        {
            var f=F(s);if(!Enabled(s)||D.B(f,"story_water_applied")||!Resolved(s)||D.I(s,"day")!=1||TimeCycleSystem.Phase(s)!="night")return;
            var stock=C.M(s,"resources");double lost=D.B(f,"story_water_skipped")?Math.Min(1,Math.Max(0,D.F(stock,"water"))):0;
            if(lost>0)stock["water"]=Math.Max(0,D.F(stock,"water")-lost);
            f["story_water_applied"]=true;f["story_water_lost"]=lost;
            string text=D.B(f,"story_water_done")?"Закрытая канистра проверенной воды стоит для ночной смены. Вода отмерена заранее, при раздаче она не пролилась; питьё при выбранных пайках расходуется по прежнему порядку.":"Вода заранее не отмерена. При ночной раздаче в спешке часть воды пролили. Потеря воды: "+lost.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+". Выбор пайков и дежурного остаётся прежним.";
            f["story_water_outcome"]=text;JournalSystem.Add(s,"story_water_night","observation","Вода для ночной смены",text,"water_canister","result");
        }
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> StoryWaterSnapshot()=>StoryWaterSystem.Snapshot(State);
        ActionResult PerformStoryWater(string action,Dictionary<string,object> p)
        {
            if(!action.StartsWith("story_water_",StringComparison.Ordinal))return null;
            if(!StoryWaterSystem.CanPrepare(State)||StoryWaterSystem.Resolved(State))return Error("Подготовка воды сейчас недоступна или решение уже принято.");
            var f=C.M(State,"flags");
            if(action=="story_water_skip")return FinishStoryWater(true);
            if(action=="story_water_finish")
            {if(!StoryWaterSystem.Ready(State)||D.F(C.M(State,"resources"),"water")<=0)return Error("Сначала перелейте имеющийся резерв, поставьте канистру вертикально и закройте крышку. Если воды нет, можно явно отказаться от подготовки.");return FinishStoryWater(false);}
            if(D.S(p,"source")!="water_canister")return Error("Подойдите к канистре питьевой воды у цистерны.");
            if(action=="story_water_begin")
            {if(!StoryPumpSystem.NightReady(State))return Error("Сначала решите вопрос с ручной подачей у насоса: приготовьте дополнительную воду или явно откажитесь без пополнения. "+StoryPumpSystem.Guide(State));if(D.F(C.M(State,"resources"),"water")<=0)return Error("В запасе нет воды для перелива. Можно отложить работу или явно отказаться от подготовки без потери отсутствующей воды.");f["story_water_begun"]=true;AutoSave();return Success(StoryWaterSystem.Guide(State));}
            if(!D.B(f,"story_water_begun"))return Error("Сначала подойдите к водной канистре.");
            if(action=="story_water_tick")
            {
                object rawTilt=D.Get(p,"tilt"),rawDt=D.Get(p,"dt");if(!C.Number(rawTilt)||!C.Number(rawDt))return Error("Не удалось определить перелив воды.");
                double tilt=D.F(p,"tilt"),dt=D.F(p,"dt");if(double.IsNaN(tilt)||double.IsInfinity(tilt)||tilt<0||tilt>1||double.IsNaN(dt)||double.IsInfinity(dt)||dt<=0||dt>.1)return Error("Наклон или время перелива вне допустимого диапазона.");
                if(D.F(f,"story_water_cap")>=.95&&D.F(f,"story_water_filter")>=.95&&tilt>=.27&&tilt<=.80&&D.F(C.M(State,"resources"),"water")>0)f["story_water_progress"]=Math.Min(1,D.F(f,"story_water_progress")+dt/4d);
                return new ActionResult(true,"");
            }
            if(action!="story_water_move")return Error("Неизвестное действие с водной канистрой.");
            string part=D.S(p,"part");object raw=D.Get(p,"value");if((part!="cap"&&part!="filter"&&part!="tilt")||!C.Number(raw))return Error("Выберите крышку, ткань или ручку канистры.");
            double value=D.F(p,"value"),currentTilt=D.F(f,"story_water_tilt");if(double.IsNaN(value)||double.IsInfinity(value)||value<0||value>1)return Error("Движение за пределами хода детали.");
            if(part!="tilt"&&value!=D.F(f,"story_water_"+part)&&currentTilt>.05)return Error("Сначала поставьте канистру вертикально.");
            if(part=="tilt"&&value>currentTilt&&value>.05&&(D.F(f,"story_water_cap")<.95||D.F(f,"story_water_filter")<.95))return Error("Перед переливом полностью откройте крышку и установите чистую ткань в воронку.");
            f["story_water_"+part]=value;AutoSave();return Success(StoryWaterSystem.Ready(State)?"Канистра воды закрыта. Подтвердите подготовку отдельно.":"Положение детали водной канистры сохранено.");
        }
        ActionResult FinishStoryWater(bool skip)
        {
            var f=C.M(State,"flags");f[skip?"story_water_skipped":"story_water_done"]=true;OpeningSystem.RestoreNightPlan(State);
            string text=skip?"Вера: «Оставляем водный резерв как есть. При ночной раздаче в спешке прольём до 1 воды. Сейчас припасы не списываем; пайки и смену выберем отдельно».":"Ставлю закрытую канистру проверенной воды для ночной смены. Вера: «Вода дежурному отмерена заранее — ночью не придётся разливать её в спешке. Воды больше не стало — мы сохранили имеющийся запас. Пайки и дежурного выберем отдельно».";
            f["story_water_preparation_text"]=text;JournalSystem.Add(State,"story_water_preparation","observation","Канистра воды перед ночью",text,"water_canister",skip?"skipped":"prepared");LastSceneResult=C.Obj("title","Вода на ночную смену","text",text);AutoSave();return Success(text);
        }
    }
}
