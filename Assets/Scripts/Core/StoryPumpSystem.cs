using System;
using System.Collections.Generic;
namespace AfterTheKnock
{
    public static class StoryPumpSystem
    {
        static Dictionary<string,object> F(Dictionary<string,object> s)=>C.M(s,"flags");
        public static bool Enabled(Dictionary<string,object> s)=>TimeCycleSystem.Enabled(s)&&D.B(F(s),"story_pump_flow");
        public static bool Resolved(Dictionary<string,object> s)=>D.B(F(s),"story_pump_done")||D.B(F(s),"story_pump_skipped");
        public static bool NightReady(Dictionary<string,object> s)=>!Enabled(s)||Resolved(s);
        public static bool CanPrepare(Dictionary<string,object> s)
        {var f=F(s);return Enabled(s)&&OpeningSystem.Active(s)&&D.I(s,"day")==1&&TimeCycleSystem.Phase(s)=="evening"&&D.B(f,"opening_prologue_finished")&&D.B(f,"opening_vera")&&D.B(f,"opening_water_checked")&&D.S(s,"visitor")==""&&!D.B(f,"story_pump_applied");}
        public static bool Ready(Dictionary<string,object> s)
        {var f=F(s);return Enabled(s)&&D.B(f,"story_pump_begun")&&D.I(f,"story_pump_strokes")>=4&&D.F(f,"story_pump_lever")<=.001&&D.F(f,"story_pump_valve")<=.05;}
        public static string Guide(Dictionary<string,object> s)
        {
            string words="Перед канистрой подойди к насосу в подвале. В подводящей линии остался небольшой резерв уже проверенной воды. Открой внешний клапан, сделай четыре полных хода ручной рукоятью вниз и обратно, затем закрой клапан. Подтверди перекачку отдельно — в доступном запасе появится до 1 воды. Доступ под лестницу и электрическую линию не трогаем. Можно отложить работу или отказаться: тогда пополнения не будет. Пайки и дежурного выберем как договорились.";
            if(C.IsResident(C.Npc(s,"vera")))return "Вера: «"+words+"».";
            if(C.IsResident(C.Npc(s,"lev")))return "Лев: «"+words+"».";
            return "У насоса в подвале открою внешний клапан, сделаю четыре полных хода ручной рукоятью и закрою клапан. Подтвержу подачу до 1 воды из подводящей линии в доступный запас, затем займусь канистрой. Могу отказаться без пополнения; ночные выборы останутся прежними.";
        }
        public static string Outcome(Dictionary<string,object> s)=>D.S(F(s),"story_pump_outcome",D.S(F(s),"story_pump_preparation_text"));
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s)
        {var f=F(s);return C.Obj("enabled",Enabled(s),"valve",D.F(f,"story_pump_valve"),"lever",D.F(f,"story_pump_lever"),"strokes",D.I(f,"story_pump_strokes"),"primed",D.B(f,"story_pump_primed"),"ready",Ready(s),"done",D.B(f,"story_pump_done"),"skipped",D.B(f,"story_pump_skipped"),"collected",D.F(f,"story_pump_collected"),"guide",Guide(s));}
        internal static void StartNight(Dictionary<string,object> s)
        {
            var f=F(s);if(!Enabled(s)||D.B(f,"story_pump_applied")||!Resolved(s)||D.I(s,"day")!=1||TimeCycleSystem.Phase(s)!="night")return;
            f["story_pump_applied"]=true;
            string text=D.B(f,"story_pump_done")?"Перед сменой ручной насос подал из подводящей линии в доступный запас "+D.F(f,"story_pump_collected").ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" воды. Это уже учтено при подтверждении работы; ночью повторного пополнения нет. Подготовка канистры и расход воды при питании учитываются отдельно.":"От ручной подачи отказались: дополнительной воды из подводящей линии нет. Имеющийся запас не списан из-за отказа от насоса; канистра, пайки и дежурство имеют свои прежние последствия.";
            f["story_pump_outcome"]=text;JournalSystem.Add(s,"story_pump_night","observation","Насос и ночной резерв",text,"pump","night");
        }
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> StoryPumpSnapshot()=>StoryPumpSystem.Snapshot(State);
        ActionResult PerformStoryPump(string action,Dictionary<string,object> p)
        {
            if(!action.StartsWith("story_pump_",StringComparison.Ordinal))return null;
            if(!StoryPumpSystem.CanPrepare(State)||StoryPumpSystem.Resolved(State))return Error("Решение о ручной подаче уже принято или подготовка сейчас недоступна.");
            var f=C.M(State,"flags");
            if(action=="story_pump_finish"||action=="story_pump_skip")
            {
                bool skip=action=="story_pump_skip";if(!skip&&!StoryPumpSystem.Ready(State))return Error("Сначала откройте внешний клапан, сделайте четыре полных хода рукоятью, верните её и закройте клапан.");
                double collected=0;if(!skip){var stock=C.M(State,"resources");double before=D.F(stock,"water");C.Add(stock,"water",1,0,100000);collected=Math.Max(0,D.F(stock,"water")-before);}
                f[skip?"story_pump_skipped":"story_pump_done"]=true;f["story_pump_collected"]=collected;
                string text=skip?"Вера: «Ручную подачу пропускаем. Дополнительной единицы воды не будет; имеющийся запас из-за этого не теряем. Канистру можем приготовить из того, что есть».":"Закрываю внешний клапан. Ручная подача из подводящей линии добавила "+collected.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" воды в доступный запас. Вера: «Теперь отмерим порцию дежурному у канистры. Под лестницу мы не лазили, электрическую линию не переключали».";
                f["story_pump_preparation_text"]=text;OpeningSystem.RestoreNightPlan(State);JournalSystem.Add(State,"story_pump_preparation","observation","Ручная подача перед ночью",text,"pump",skip?"skipped":"collected");LastSceneResult=C.Obj("title","Насос перед сменой","text",text);AutoSave();return Success(text);
            }
            if(D.S(p,"source")!="pump")return Error("Подойдите к внешней ручной рукояти насоса.");
            if(action=="story_pump_begin"){f["story_pump_begun"]=true;AutoSave();return Success(StoryPumpSystem.Guide(State));}
            if(action!="story_pump_move"||!D.B(f,"story_pump_begun"))return Error("Сначала подойдите к насосу.");
            string part=D.S(p,"part");object raw=D.Get(p,"delta");if((part!="valve"&&part!="lever")||!C.Number(raw))return Error("Выберите внешний клапан или ручную рукоять.");
            double delta=D.F(p,"delta");if(double.IsNaN(delta)||double.IsInfinity(delta)||Math.Abs(delta)>.20001||Math.Abs(delta)<.00001)return Error("Движение слишком большое или не определено.");
            if(part=="lever"&&D.F(f,"story_pump_valve")<.95)return Error("Сначала полностью откройте внешний клапан.");
            double value=Math.Max(0,Math.Min(1,D.F(f,"story_pump_"+part)+delta));if(value<.001)value=0;if(value>.999)value=1;f["story_pump_"+part]=value;
            if(part=="lever")
            {
                if(value>=.999)f["story_pump_primed"]=true;
                if(value<=.001&&D.B(f,"story_pump_primed")){f["story_pump_strokes"]=Math.Min(4,D.I(f,"story_pump_strokes")+1);f["story_pump_primed"]=false;}
            }
            AutoSave();return Success(StoryPumpSystem.Ready(State)?"Четыре полных хода сделаны, внешний клапан закрыт. Подтвердите подачу воды отдельно.":"Положение ручного механизма сохранено.");
        }
    }
}
