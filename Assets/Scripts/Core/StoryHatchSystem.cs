using System;
using System.Collections.Generic;
namespace AfterTheKnock
{
    public static class StoryHatchSystem
    {
        static Dictionary<string,object> F(Dictionary<string,object> s)=>C.M(s,"flags");
        public static bool Enabled(Dictionary<string,object> s)=>TimeCycleSystem.Enabled(s)&&D.B(F(s),"story_hatch_flow");
        internal static int Shift(Dictionary<string,object> s)=>D.I(s,"day")-(TimeCycleSystem.Phase(s)=="night"&&D.I(s,"minute")<480?1:0);
        internal static string Key(Dictionary<string,object> s)=>Shift(s)+"/"+D.S(C.M(s,"mainline_state"),"stage")+"/"+D.S(C.M(s,"weather"),"id")+"/"+D.B(F(s),"room_damp")+"/"+D.B(F(s),"service_hatch_open")+"/"+D.B(F(s),"basement_unlocked");
        public static bool CanBegin(Dictionary<string,object> s)=>Enabled(s)&&(TimeCycleSystem.Phase(s)=="evening"||TimeCycleSystem.Phase(s)=="night")&&D.S(s,"ending")==""&&C.M(s,"pending_event").Count==0&&!D.B(F(s),"mainline_operation_active")&&D.S(s,"visitor")==""&&(!OpeningSystem.Active(s)||D.B(F(s),"opening_prologue_finished")&&D.B(F(s),"opening_vera"));
        static bool Current(Dictionary<string,object> s)=>D.S(F(s),"story_hatch_work_key")==Key(s);
        public static bool Prepared(Dictionary<string,object> s)=>CanBegin(s)&&Current(s)&&D.B(F(s),"story_hatch_upper")&&D.B(F(s),"story_hatch_lower")&&D.F(F(s),"story_hatch_progress")>=2.99999&&D.F(F(s),"story_hatch_handle")<=.05;
        public static bool Ready(Dictionary<string,object> s)=>Enabled(s)&&(TimeCycleSystem.Phase(s)=="evening"||TimeCycleSystem.Phase(s)=="night")&&D.S(F(s),"story_hatch_record_key")==Key(s)&&Current(s)&&D.F(F(s),"story_hatch_handle")<=.05;
        public static string Guide(Dictionary<string,object> s)
        {
            string voice=C.IsResident(C.Npc(s,"lev"))?"Лев":C.IsResident(C.Npc(s,"vera"))?"Вера":"";
            string text="В подвале проверь прямоугольный технический лаз: верхний крепёж и нижнюю кромку. Потяни ручку, удержи три секунды, отпусти обратно и запиши осмотр. Крышку не открывай. Перед сменой надо знать, держится ли этот вход; ответ людям у двери выберем отдельно";
            return voice==""?text+".":voice+": «"+text+"».";
        }
        public static string Consequence(Dictionary<string,object> s)=>Ready(s)?"Осмотр записан для этой смены: крепёж на месте, ручка возвращена, крышка осталась закрытой. Можно выбрать дежурство, отдых или ответ у двери. Осмотр не доказывает, кто снаружи, и не гарантирует защиту.":D.S(F(s),"story_hatch_text")!=""?"Прежний осмотр хранится в журнале. Смена или обстановка изменились — перед решением нужен свежий осмотр технического лаза.":"Проверь обе детали и удержание ручки, верни её на место и отдельно запиши наблюдение. Проход и путь эвакуации от этого не открываются.";
        public static string Problem(Dictionary<string,object> s,string action)=>Enabled(s)&&(action=="read_book"||action=="sleep_until"&&TimeCycleSystem.Phase(s)=="night")&&!Ready(s)?"Перед ночной сменой или сном нужен свежий осмотр технического лаза в подвале. "+Guide(s):"";
        public static string MainlineProblem(Dictionary<string,object> s,string stage)=>Enabled(s)&&stage=="bandit_stand"&&!Ready(s)?"Лев: «Пока готовим ответ людям снаружи, проверь технический лаз в подвале и запиши, держится ли крышка. Потом вернись к главному засову. Как отвечать — решим отдельно». ":"";
        internal static string Observation(Dictionary<string,object> s)=>"Верхний крепёж технического лаза на месте. "+(D.B(F(s),"room_damp")?"Нижняя кромка влажная: в доме уже есть сырость. Это повод проверить окна и заняться просушкой утром.":"На нижней кромке при осмотре нет заметной влаги.")+" При трёхсекундном натяжении крышка удержалась; ручка вернулась на место. Лаз не открывался. По звукам за крышкой нельзя определить, есть ли там человек.";
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s)
        {
            var f=F(s);bool current=Current(s);return C.Obj("enabled",Enabled(s),"upper",current&&D.B(f,"story_hatch_upper"),"lower",current&&D.B(f,"story_hatch_lower"),"handle",current?D.F(f,"story_hatch_handle"):0d,"progress",current?D.F(f,"story_hatch_progress"):0d,"prepared",Prepared(s),"ready",Ready(s),"text",D.S(f,"story_hatch_text"),"at",D.I(f,"story_hatch_at"),"guide",Guide(s),"consequence",Consequence(s));
        }
        internal static string AfterNight(Dictionary<string,object> s)
        {
            if(!Ready(s))return "";string text="Технический лаз осмотрен перед сменой: крышка удержалась и осталась закрытой. "+(D.B(F(s),"room_damp")?"Сырость у нижней кромки записана; утром потребуется заняться домом. ":"")+"Дежурный знает о проверенном входе. Припасы и безопасность зависят от остальных приготовлений и выбранного дежурства.";
            JournalSystem.Add(s,"story_hatch_night_"+Shift(s),"observation","Технический лаз и ночная проверка",text,"basement_hatch","night");return text;
        }
        internal static string AfterDecision(Dictionary<string,object> s,string observation)
        {
            if(observation=="")return "";string text="Перед ответом бандитам технический лаз был осмотрен и оставлен закрытым. "+observation+" Ответ у главной двери выбран отдельно; осмотр не открыл обходной путь и не изменил расход припасов.";
            JournalSystem.Add(s,"story_hatch_bandit_decision","observation","Лаз и ответ у двери",text,"basement_hatch","decision");return text;
        }
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> StoryHatchSnapshot()=>StoryHatchSystem.Snapshot(State);
        ActionResult PerformStoryHatch(string action,Dictionary<string,object> p)
        {
            if(!action.StartsWith("story_hatch_",StringComparison.Ordinal))return null;
            if(!StoryHatchSystem.CanBegin(State))return Error("Осмотр технического лаза доступен вечером или ночью, когда текущее дело и встреча у двери закончены.");
            if(action!="story_hatch_begin"&&action!="story_hatch_inspect"&&action!="story_hatch_move"&&action!="story_hatch_hold"&&action!="story_hatch_record")return Error("Неизвестное действие с техническим лазом.");
            if(action!="story_hatch_record"&&D.S(p,"source")!="basement_hatch")return Error("Подойдите к прямоугольному техническому лазу в подвале.");
            var f=C.M(State,"flags");string key=StoryHatchSystem.Key(State);
            if(action=="story_hatch_begin")
            {
                if(D.S(f,"story_hatch_work_key")!=key){f["story_hatch_work_key"]=key;f["story_hatch_upper"]=false;f["story_hatch_lower"]=false;f["story_hatch_handle"]=0d;f["story_hatch_progress"]=0d;}AutoSave();return Success(StoryHatchSystem.Guide(State));
            }
            if(D.S(f,"story_hatch_work_key")!=key)return Error("Сначала подойдите к лазу и начните свежий осмотр.");
            if(action=="story_hatch_record")
            {
                if(!StoryHatchSystem.Prepared(State))return Error("Проверьте крепёж и кромку, удержите ручку три секунды и верните её на место.");
                if(!StoryHatchSystem.Ready(State)){f["story_hatch_record_key"]=key;f["story_hatch_text"]=StoryHatchSystem.Observation(State);f["story_hatch_at"]=C.Now(State);f["story_hatch_serial"]=D.I(f,"story_hatch_serial")+1;JournalSystem.Add(State,"story_hatch_check_"+D.I(f,"story_hatch_serial"),"observation","Осмотр технического лаза",D.S(f,"story_hatch_text"),"basement_hatch","inspection");AutoSave();}return Success(D.S(f,"story_hatch_text")+"\n\n"+StoryHatchSystem.Consequence(State));
            }
            if(action=="story_hatch_inspect")
            {
                string part=D.S(p,"part");if(part!="upper"&&part!="lower")return Error("Осмотрите верхний крепёж или нижнюю кромку.");f["story_hatch_"+part]=true;AutoSave();return Success(part=="upper"?"Верхний крепёж сидит в пазу.":D.B(f,"room_damp")?"Нижняя кромка влажная; в доме уже есть сырость.":"На нижней кромке не видно влаги.");
            }
            object value=D.Get(p,action=="story_hatch_move"?"delta":"seconds");if(!C.Number(value)||double.IsNaN(Convert.ToDouble(value))||double.IsInfinity(Convert.ToDouble(value)))return Error("Движение или время удержания не определено.");double n=Convert.ToDouble(value);
            if(action=="story_hatch_move")
            {
                if(Math.Abs(n)>.20001||Math.Abs(n)<.00001)return Error("Потяните ручку небольшим движением.");double next=Math.Max(0,Math.Min(1,D.F(f,"story_hatch_handle")+n));if(next!=D.F(f,"story_hatch_handle")){f["story_hatch_handle"]=next;if(next<.95&&D.F(f,"story_hatch_progress")<2.99999)f["story_hatch_progress"]=0d;AutoSave();}return Success("Ручка сдвинулась на проверочный ход; крышка остаётся закрытой.");
            }
            if(n<=0||n>.15)return Error("Удерживайте ручку непрерывно короткими шагами.");
            if(!D.B(f,"story_hatch_upper")||!D.B(f,"story_hatch_lower")||D.F(f,"story_hatch_handle")<.95)return Error("Осмотрите крепёж и кромку, затем полностью натяните ручку.");
            f["story_hatch_progress"]=Math.Min(3,D.F(f,"story_hatch_progress")+n);AutoSave();return Success(D.F(f,"story_hatch_progress")>=2.99999?"Крышка удержалась. Верните ручку и запишите осмотр.":"Проверяю, держится ли крышка.");
        }
    }
}
