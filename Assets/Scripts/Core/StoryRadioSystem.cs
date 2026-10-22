using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    // Separate receiver sessions share the actual dial and reception rules, never the weather report or authored choice.
    public static class StoryRadioSystem
    {
        public static bool Enabled(Dictionary<string,object> state)=>D.B(C.M(state,"flags"),"story_radio_flow");
        internal static string Key(string episode)=>"story_radio_"+episode;
        internal static string EpisodeForKey(string key)=>key==Key("opening_contact")?"opening_contact":key==Key("bunker_windows")?"bunker_windows":"";
        public static string Current(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!Enabled(state))return "";
            if(OpeningSystem.Active(state))return OpeningSystem.NextStep(state)=="bunker_contact"?"opening_contact":"";
            return MainlineSystem.Enabled(state)&&D.S(MainlineSystem.Stage(state,content),"id")=="bunker_windows"?"bunker_windows":"";
        }
        public static bool CanBegin(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            string episode=Current(state,content);if(episode==""||D.S(state,"visitor")!=""||C.M(state,"pending_event").Count>0)return false;
            if(episode=="opening_contact")return D.B(C.M(state,"flags"),"opening_water_checked")&&FirstDaysSystem.PowerOn(state)&&D.I(C.M(state,"flags"),"opening_bunker_contact_day",-1)!=D.I(state,"day");
            var stage=MainlineSystem.Stage(state,content);return MainlineSystem.Options(state,stage).Any(a=>MainlineSystem.ActionProblem(state,stage,a,"radio",content,false)=="");
        }
        public static bool Ready(Dictionary<string,object> state,string episode)
        {
            var op=C.M(C.M(C.M(state,"interaction_state"),"operations"),Key(episode));string status=D.S(op,"status");
            return D.B(C.M(state,"flags"),"story_radio_brief_"+episode)&&D.S(op,"story_episode")==episode&&D.F(op,"stability")>=1&&(status=="ready"||status=="completed");
        }
        public static string Guide(string episode)=>episode=="opening_contact"?
            "Вера: «Мы обещали дать сигнал после проверки дома. У радио поймай голос Дениса и дослушай ответ. Потом передадим, что проверили. Сама настройка ничего не расходует».":
            "Вера: «Подойди к радио — наше окно связи. Удерживай голос Дениса в чистом сигнале и дослушай. Что ему ответить, решишь после приёма. Помехи не доказывают, что с ними случилось».";
        public static string Message(string episode,bool ready)
        {
            if(!ready)return "Помехи. Настройте ручку на голос и удерживайте чистый сигнал, пока сообщение не будет принято полностью.";
            return episode=="opening_contact"?"Денис: «Слышу вас. Вы дошли? Что с домом?» Ответ принят. Теперь можно передать проверенные сведения.":"Денис: «Ты обещал вернуться. Батареи бережём. Если не ответим — вы всё равно идите». Ответ принят. Выберите, что сказать ему.";
        }
        internal static string Begin(Dictionary<string,object> state,Dictionary<string,object> content,string episode)
        {
            if(episode==""||Current(state,content)!=episode||!CanBegin(state,content))return "Сначала завершите текущую встречу и дождитесь условий назначенного сеанса у радио.";
            string problem=InteractionSystem.Begin(state,"radio",Key(episode));if(problem!="")return problem;
            var flags=C.M(state,"flags");if(!D.B(flags,"story_radio_brief_"+episode))
            {flags["story_radio_brief_"+episode]=true;JournalSystem.Add(state,"story_radio_lead_"+episode,"fact","Вера — назначенный сеанс",Guide(episode),"bunker","radio_instruction");}
            return "";
        }
        public static string OpeningProblem(Dictionary<string,object> state)
        {
            if(!Enabled(state)||!OpeningSystem.Profile(state))return "";
            if(D.B(C.M(state,"flags"),"opening_arrival_reported")&&MainlineSystem.Enabled(state)&&D.S(C.M(state,"mainline_state"),"stage")=="bunker_windows")return "Второй сеанс ведём у радио: сначала примите голос Дениса, затем выберите одну из двух реплик. Прежняя кнопка отчёта этот выбор не заменяет.";
            return !D.B(C.M(state,"flags"),"opening_arrival_reported")&&!Ready(state,"opening_contact")?"Вера просила сначала настроить радио и полностью принять голос Дениса. Передача отчёта подтверждается отдельно.":"";
        }
        public static string Problem(Dictionary<string,object> state,string stage,string action)=>Enabled(state)&&stage=="bunker_windows"&&(action=="bunker_truth"||action=="bunker_admit_fear")&&!Ready(state,"bunker_windows")?"Вера просила подойти к радио: настройтесь на голос Дениса и дослушайте ответ. Затем выберите, что передать: настройка сама не выбирает реплику и не тратит время.":"";
        internal static string AfterCommit(Dictionary<string,object> state,string episode)
        {
            var flags=C.M(state,"flags");if(!Enabled(state)||!Ready(state,episode)||D.B(flags,"story_radio_committed_"+episode))return "";
            flags["story_radio_committed_"+episode]=true;C.M(C.M(C.M(state,"interaction_state"),"operations"),Key(episode))["status"]="completed";
            string text=episode=="opening_contact"?"Вера записывает услышанный ответ и время следующего сеанса. В бункере получили наш отчёт; безопасность дороги мы ещё не обещали.":"Вера отмечает принятые слова и последующие попытки вызова. Ответ Дениса услышали, но дорога для слабых по-прежнему требует проверки. Поздние помехи не объясняют, что происходит в бункере.";
            JournalSystem.Add(state,"story_radio_result_"+episode,"observation","Сеанс принят и записан",text,"bunker","radio_result");return text;
        }
    }
    public sealed partial class GameModel
    {
        ActionResult PerformStoryRadio(string action,Dictionary<string,object> payload)
        {
            if(action!="story_radio_begin")return null;
            if(D.S(payload,"source")!="radio")return Error("Подойдите к радио для назначенного сеанса.");
            string episode=D.S(payload,"episode"),problem=StoryRadioSystem.Begin(State,Content,episode);if(problem!="")return Error(problem);
            AutoSave();return Success(StoryRadioSystem.Guide(episode));
        }
    }
}
