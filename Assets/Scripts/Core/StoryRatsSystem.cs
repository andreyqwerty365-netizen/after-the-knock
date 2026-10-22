using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public static class StoryRatsSystem
    {
        static Dictionary<string,object> F(Dictionary<string,object> s)=>C.M(s,"flags");
        public static bool Enabled(Dictionary<string,object> s)=>D.B(F(s),"story_rats_flow");
        public static string Current(Dictionary<string,object> s){string stage=MainlineSystem.Enabled(s)?D.S(C.M(s,"mainline_state"),"stage"):"";return stage=="delayed_departure"?"route":stage=="pavel_useful"?"stocks":"weather";}
        static string Epoch(Dictionary<string,object> s){var w=C.M(s,"weather");return D.I(s,"day")+"/"+TimeCycleSystem.Phase(s)+"/"+D.S(w,"id")+"/"+D.I(w,"day")+"/"+D.I(w,"minute")+"/"+D.S(w,"rats");}
        static string Key(Dictionary<string,object> s)=>Current(s)+"/"+Epoch(s);
        static string PreparationKey(Dictionary<string,object> s)=>Current(s)+"/"+D.I(s,"day")+"/"+TimeCycleSystem.Phase(s);
        public static bool Prepared(Dictionary<string,object> s)=>D.S(F(s),"story_rats_preparation_key")==PreparationKey(s)&&D.B(F(s),"story_rats_lower")&&D.B(F(s),"story_rats_upper");
        public static bool Fresh(Dictionary<string,object> s)=>Enabled(s)&&D.S(F(s),"story_rats_text")!=""&&D.S(F(s),"story_rats_key")==Key(s);
        static bool Window(Dictionary<string,object> s)=>D.S(F(s),"story_rats_window_epoch")==Epoch(s);
        static bool Radio(Dictionary<string,object> s)=>D.S(F(s),"story_rats_radio_epoch")==Epoch(s);
        static bool Compared(Dictionary<string,object> s)=>Fresh(s)&&Window(s)&&D.S(F(s),"story_rats_compared_key")==Key(s);
        public static bool Ready(Dictionary<string,object> s)=>Fresh(s)&&(Current(s)!="route"||Compared(s));
        public static bool CanBegin(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(!Enabled(s)||D.S(s,"ending")!=""||C.M(s,"pending_event").Count>0||D.B(F(s),"mainline_operation_active"))return false;
            if(Current(s)=="weather")return true;var stage=MainlineSystem.Stage(s,content);string room=Current(s)=="route"?"map":"storage";
            return MainlineSystem.Options(s,stage).Any(a=>{string problem=MainlineSystem.ActionProblem(s,stage,a,room,content,temperaturePreparation:false,ratsPreparation:false);return problem==""||problem==MainlineWorkSystem.Problem(s,D.S(stage,"id"),D.S(a,"id"));});
        }
        public static string Guide(Dictionary<string,object> s)=>Current(s)=="stocks"?"Павел: «Перед учётом проверь следы в кладовой: внизу и у верхних полок. Потом понаблюдай, где сейчас ходят крысы. Одни крошки не объясняют недостачу — поведение запишем отдельно, выдачу пересчитаем отдельно».":"Вера: «Перед решением о выходе проверь следы у плинтуса и верхние полки в кладовой. Понаблюдай за крысами, потом сравним с небом и доступной сводкой. Они могут уходить от воды или оставаться ради еды. По одним крысам безопасный путь не определишь».";
        public static string Consequence(Dictionary<string,object> s)
        {
            var f=F(s);if(D.S(f,"story_rats_text")=="")return "Поведение ещё не наблюдали. Подготовка мест осмотра не заменяет наблюдения.";
            if(!Fresh(s))return "Это прежнее наблюдение. День, часть суток, погода или дело изменились; перед новым решением нужно наблюдать снова.";
            if(Current(s)=="stocks")return "Свежие сведения о крысах записаны отдельно от ведомости. Теперь можно закончить пересчёт с Павлом. Поведение животных само по себе не доказывает ни порчу, ни кражу припасов.";
            return (Window(s)?"Есть свежий осмотр окна. ":"Нужен свежий осмотр окна. ")+(Radio(s)?"Сводку приняли. ":"Свежей сводки нет; её предупреждения остаются непроверенными. ")+(Compared(s)?"Признаки сопоставлены. ":"Сопоставление подтверждается отдельно. ")+"Поведение крыс не доказывает безопасность погоды или маршрута. Оба решения остаются за мной.";
        }
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s)
        {
            var f=F(s);bool preparedContext=D.S(f,"story_rats_preparation_key")==PreparationKey(s);
            return C.Obj("enabled",Enabled(s),"lower",preparedContext&&D.B(f,"story_rats_lower"),"upper",preparedContext&&D.B(f,"story_rats_upper"),"prepared",Prepared(s),"has_observation",D.S(f,"story_rats_text")!="","text",D.S(f,"story_rats_text"),"at",D.I(f,"story_rats_at"),"fresh",Fresh(s),"has_window",Window(s),"has_radio",Radio(s),"compared",Compared(s),"ready",Ready(s),"guide",Guide(s),"consequence",Consequence(s));
        }
        internal static string Problem(Dictionary<string,object> s,string action)
        {
            if(!Enabled(s)||action!="rats")return "";
            if(!Prepared(s))return "Сначала выберу оба места наблюдения: у плинтуса и у верхних полок. Само наблюдение займёт обычное время.";
            return string.IsNullOrWhiteSpace(D.S(C.M(s,"weather"),"rats"))?"Сейчас поведение крыс не удаётся разобрать; вывод записывать рано.":"";
        }
        public static string TimeProblem(Dictionary<string,object> s,Dictionary<string,object> content)
        {int duration=PacingSystem.Duration(content,"rats",30);return !StoryProgressionSystem.Enabled(s)&&Enabled(s)&&TimeCycleSystem.Enabled(s)&&TimeCycleSystem.Remaining(s)<duration?"До конца этой части суток не успею закончить наблюдение: нужно "+duration+" мин. Вернусь после смены или отдыха.":"";}
        internal static string MainlineProblem(Dictionary<string,object> s,string stage)=>Enabled(s)&&(stage=="delayed_departure"||stage=="pavel_useful")&&!Ready(s)?(stage=="pavel_useful"?"Сначала понаблюдаю за крысами, чтобы не подменять пересчёт догадкой о пропавшей еде. ":"Перед решением о выходе нужны свежее наблюдение за крысами и явная сверка с окном. ")+Guide(s):"";
        internal static void Observe(Dictionary<string,object> s,string action,string text)
        {
            if(!Enabled(s))return;var f=F(s);
            if(action=="window")f["story_rats_window_epoch"]=Epoch(s);
            if(action=="radio"&&FirstDaysSystem.PowerOn(s)&&D.F(s,"generator")>10&&D.F(C.M(s,"resources"),"fuel")>0){f["story_rats_radio_epoch"]=Epoch(s);f["story_rats_radio_text"]=text;}
        }
        internal static string Record(Dictionary<string,object> s)
        {
            string text=D.S(C.M(s,"weather"),"rats");if(string.IsNullOrWhiteSpace(text))return "За время наблюдения поведение разобрать не удалось. Нового вывода не записываю.";
            var f=F(s);f["story_rats_text"]=text;f["story_rats_key"]=Key(s);f["story_rats_at"]=C.Now(s);f["story_rats_compared_key"]="";f["story_rats_serial"]=D.I(f,"story_rats_serial")+1;f["story_rats_preparation_key"]=PreparationKey(s);
            JournalSystem.Add(s,"story_rats_observation_"+D.I(f,"story_rats_serial"),"observation","Крысы в кладовой",text,"rats","observed_behavior");return text+"\n\n"+Consequence(s);
        }
        internal static string AfterChoice(Dictionary<string,object> s,string stage,string action)
        {
            if(!Enabled(s)||(stage!="delayed_departure"&&stage!="pavel_useful"))return "";
            string text="Перед решением записали: «"+D.S(F(s),"story_rats_text")+"». ";
            text+=stage=="pavel_useful"?"Павел приложил наблюдение к ведомости отдельно от исправленной двойной записи пайка. Пересчёт закончен; поведение животных не стали выдавать за причину недостачи.":action=="delay_for_house"?"Сопоставили это с видом из окна и остались собирать резерв воды и крепежа. Выход отложен; одни признаки погоды не отвечают за принятое решение.":"Сопоставили это с видом из окна и вышли с Верой проверять опоры. Воду, паёк и силы потратили на настоящую проверку пути; поведение животных не было обещанием безопасности.";
            JournalSystem.Add(s,"story_rats_result_"+stage,"observation","Наблюдение и решение",text,"rats","decision");return text;
        }
        internal static void Prepare(Dictionary<string,object> s,string area)
        {var f=F(s);if(D.S(f,"story_rats_preparation_key")!=PreparationKey(s)){f["story_rats_preparation_key"]=PreparationKey(s);f["story_rats_lower"]=false;f["story_rats_upper"]=false;}f["story_rats_"+area]=true;}
        internal static string ComparisonKey(Dictionary<string,object> s)=>Key(s);
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> RatsSnapshot()=>StoryRatsSystem.Snapshot(State);
        ActionResult PerformStoryRats(string action,Dictionary<string,object> p)
        {
            if(action!="story_rats_check"&&action!="story_rats_compare"&&action!="story_rats_checkpoint")return null;
            if(!StoryRatsSystem.Enabled(State)||D.S(p,"source")!="rats")return Error("Нужно место наблюдения за крысами у кладовой.");
            if(action=="story_rats_checkpoint"){AutoSave();return new ActionResult(true,"");}
            if(action=="story_rats_check")
            {string area=D.S(p,"area");if(area!="lower"&&area!="upper")return Error("Выберите плинтус или верхние полки.");StoryRatsSystem.Prepare(State,area);AutoSave();return Success(area=="lower"?"Нижнее место осмотра выбрано. Поведение ещё нужно наблюдать.":"Верхние полки включены в осмотр. Наблюдение подтверждается отдельно.");}
            var snapshot=RatsSnapshot();if(!D.B(snapshot,"fresh"))return Error("Сначала нужно свежее наблюдение за крысами.");if(!D.B(snapshot,"has_window"))return Error("Сначала осмотрите двор через окно, затем сопоставьте признаки.");
            var f=C.M(State,"flags");string key=StoryRatsSystem.ComparisonKey(State);bool radio=D.B(snapshot,"has_radio");
            if(D.S(f,"story_rats_compared_key")!=key||D.B(f,"story_rats_radio_used")!=radio)
            {f["story_rats_compared_key"]=key;f["story_rats_radio_used"]=radio;JournalSystem.Add(State,"story_rats_compare_"+D.I(f,"story_rats_serial")+(radio?"_radio":""),"observation","Крысы и погода",StoryRatsSystem.Consequence(State),"rats","comparison");}
            AutoSave();return Success(StoryRatsSystem.Consequence(State));
        }
    }
}
