using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public static class StoryRecordPlayerSystem
    {
        public static bool Enabled(Dictionary<string,object> state)=>D.B(C.M(state,"flags"),"story_record_flow");
        public static string Source(Dictionary<string,object> state)=>D.S(C.M(state,"flags"),"story_record_source","music");
        public static string Current(Dictionary<string,object> state)=>Enabled(state)&&MainlineSystem.Enabled(state)&&D.S(C.M(state,"mainline_state"),"stage")=="denis_recording"&&D.S(C.M(state,"mainline_state"),"status")=="active"?"host":"";
        public static bool Ready(Dictionary<string,object> state)=>Source(state)=="host"&&RecordPlayerSystem.Ready(state)&&D.F(C.M(state,"flags"),"story_record_host_progress")>=1;
        public static string Guide(Dictionary<string,object> state,string source)
        {return source=="host"?"Хозяин принёс пластинку с записью Дениса. Вера: «Установи её, включи мотор, подведи тонарм и опусти иглу. Сделай слышно и дослушай. Голос отдельно, заявленную дату — отдельно: её пока назвал только Хозяин».":StoryProgressionSystem.Enabled(state)?"У проигрывателя есть музыкальная пластинка. Поставлю её, включу мотор и опущу иглу. Прослушивание требует 1 силу и помогает успокоиться; сюжетный этап само не меняет.":"Вера: «Если нужно перевести дух, у проигрывателя есть музыкальная пластинка. Поставь её, включи мотор и опусти иглу. Потом реши, остаёшься ли слушать двадцать минут. Это не заменяет сон или дежурного».";}
        public static bool CanBegin(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(Current(state)!="host"||D.S(state,"visitor")!=""||C.M(state,"pending_event").Count>0)return false;
            var stage=MainlineSystem.Stage(state,content);var option=MainlineSystem.Options(state,stage).FirstOrDefault(a=>D.S(a,"id")=="hear_denis_recording");
            return option!=null&&MainlineSystem.ActionProblem(state,stage,option,"radio",content,recordPreparation:false)=="";
        }
        internal static string Problem(Dictionary<string,object> state,string stage,string action)
            =>Enabled(state)&&stage=="denis_recording"&&action=="hear_denis_recording"&&!Ready(state)?"Вера просит подойти к проигрывателю: установите пластинку Хозяина, включите мотор, подведите тонарм, опустите иглу и дослушайте запись на слышной громкости.":"";
        internal static string MusicProblem(Dictionary<string,object> state)
        {
            if(!Enabled(state))return "";
            if(Source(state)!="music")return "На проигрывателе запись Хозяина. Поднимите иглу, верните тонарм, выключите мотор и снимите пластинку. Для отдыха установите музыкальную пластинку.";
            return RecordPlayerSystem.Ready(state)?"":"Для отдыха сначала подготовьте музыкальную пластинку на проигрывателе.";
        }
        internal static string AfterHost(Dictionary<string,object> state)
        {
            if(!Enabled(state))return "";var f=C.M(state,"flags");if(D.B(f,"story_record_host_committed"))return "";f["story_record_host_committed"]=true;
            string text=StoryProgressionSystem.Enabled(state)?"Голос Дениса услышали; заявленную дату записали со слов Хозяина. Независимого подтверждения у нас нет. Это сообщение, а не отдых под музыку.":"Вера: «Голос Дениса услышали. Дату девятого дня записали со слов Хозяина; независимого подтверждения у нас нет». Прослушивание заняло 10 минут. Это сообщение, а не отдых под музыку.";
            JournalSystem.Add(state,"story_record_host_result","observation","Запись и её источник",text,"host_record","claimed_date");return text;
        }
        internal static string AfterRest(Dictionary<string,object> state,int elapsed,int duration)
        {
            if(StoryProgressionSystem.Enabled(state)){string rest="Музыкальная пластинка помогла успокоиться. На прослушивание потрачена 1 сила; сюжетный этап не изменился.";JournalSystem.Note(state,rest);return rest;}
            if(!Enabled(state))return "";string text="Двадцать минут под музыкальную пластинку помогли собраться: рассудок восстановился на 6, максимум до 100. Энергия за день не пополнилась; смену и сон по-прежнему выбираю отдельно.";
            if(elapsed<duration)text="Отдых под музыку прерван: прошло "+elapsed+" мин из запланированных "+duration+". Сначала разберусь с происходящим. Исходный эффект пластинки уже учтён; повторного бонуса за неё нет.";
            JournalSystem.Note(state,text);return text;
        }
        internal static string ResultText(Dictionary<string,object> state,string text)
        {
            if(!Enabled(state))return text;
            return text.Replace("Хозяин ставит обычное устройство воспроизведения на радио-полку, включает запись и показывает регулятор.","Хозяин достаёт из конверта пластинку с записью и указывает на проигрыватель. Я ставлю её, включаю мотор, подведя тонарм, опускаю иглу.")
                .Replace("На полке Хозяина лежит устройство с записью; я так и не узнал, когда оно записало голос Дениса.","У проигрывателя лежит конверт Хозяина; я так и не узнал, когда записали голос Дениса.");
        }
    }
    public sealed partial class GameModel
    {
        ActionResult PerformStoryRecordPlayer(string action,Dictionary<string,object> p)
        {
            if(action!="story_record_begin"&&action!="story_record_tick"&&action!="story_record_checkpoint")return null;
            if(!StoryRecordPlayerSystem.Enabled(State)||D.S(p,"source")!="record_player")return Error("Нужен проигрыватель у музыкальной полки.");
            var f=C.M(State,"flags");
            if(action=="story_record_checkpoint"){AutoSave();return new ActionResult(true,"");}
            if(action=="story_record_tick")
            {
                if(!C.Number(D.Get(p,"dt")))return Error("Не удалось определить время прослушивания.");double dt=D.F(p,"dt");
                if(double.IsNaN(dt)||double.IsInfinity(dt)||dt<0||dt>.1)return Error("Время прослушивания вне допустимого диапазона.");
                if(StoryRecordPlayerSystem.Current(State)=="host"&&StoryRecordPlayerSystem.Source(State)=="host"&&RecordPlayerSystem.Ready(State))
                {double before=D.F(f,"story_record_host_progress");f["story_record_host_progress"]=Math.Min(1,before+dt/2);if(before<1&&D.F(f,"story_record_host_progress")>=1)AutoSave();}
                return new ActionResult(true,"");
            }
            string purpose=D.S(p,"purpose");if(purpose!="host"&&purpose!="music")return Error("Выберите запись Хозяина или музыкальную пластинку.");
            if(purpose=="host"&&!StoryRecordPlayerSystem.CanBegin(State,Content))return Error("Запись Хозяина сейчас недоступна. Сначала закончите текущее дело или ответьте на стук.");
            if(StoryRecordPlayerSystem.Source(State)!=purpose&&D.F(f,"record_player_disc")!=0)return Error("Сначала поднимите иглу, верните тонарм, выключите мотор и снимите установленную пластинку. Источник записи сам не меняется.");
            f["story_record_source"]=purpose;string key="story_record_brief_"+purpose;
            if(!D.B(f,key)){f[key]=true;JournalSystem.Add(State,key,"observation",purpose=="host"?"Пластинка Хозяина":"Отдых под музыку",StoryRecordPlayerSystem.Guide(State,purpose));}
            AutoSave();return Success(StoryRecordPlayerSystem.Guide(State,purpose));
        }
    }
}
