using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public static class StoryWindowSystem
    {
        static Dictionary<string,object> F(Dictionary<string,object> s)=>C.M(s,"flags");
        public static bool Enabled(Dictionary<string,object> s)=>D.B(F(s),"story_window_flow");
        static string Sky(Dictionary<string,object> s)=>D.S(C.M(s,"weather"),"window",D.S(C.M(s,"weather"),"description","Показания неполны."));
        static string Key(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var weather=C.M(s,"weather");var yard=ExteriorSystem.Snapshot(s,content,"window");
            // Moving a sash changes its live status, not the sky or garden already seen.
            string facts=D.S(yard,"description").Replace(" Оконная створка закрыта.","").Replace(" Оконная створка открыта.","");
            return D.I(s,"day")+"/"+TimeCycleSystem.Phase(s)+"/"+D.S(weather,"id")+"/"+D.I(weather,"day")+"/"+D.I(weather,"minute")+"/"+Sky(s)+"/"+D.S(yard,"event_id")+"/"+facts;
        }
        public static bool Fresh(Dictionary<string,object> s,Dictionary<string,object> content)=>Enabled(s)&&D.S(F(s),"story_window_text")!=""&&D.S(F(s),"story_window_key")==Key(s,content);
        static bool Episode(string stage)=>stage=="upper_route"||stage=="delayed_departure";
        public static string Guide(Dictionary<string,object> s)=>D.S(C.M(s,"mainline_state"),"stage")=="upper_route"?
            "Лев: «Перед отметками на карте глянь из окна в сад. Запиши, что видно у дома и что с небом. Следы под окном и видимость — одно; целы ли дальние опоры, отсюда не разберёшь. Это проверим отдельно».":
            "Вера: «Перед решением о выходе ещё раз осмотри двор из окна: небо, следы осадков, что видно у ограды. Сопоставим с тем, что уже узнали. Решать, остаться за запасом или выйти проверить опоры, всё равно нам».";
        public static bool CanBegin(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(!Enabled(s)||D.S(s,"ending")!=""||C.M(s,"pending_event").Count>0||D.B(F(s),"mainline_operation_active"))return false;
            var stage=MainlineSystem.Stage(s,content);string id=D.S(stage,"id");if(!Episode(id))return false;
            return MainlineSystem.Options(s,stage).Any(a=>
            {
                string problem=MainlineSystem.ActionProblem(s,stage,a,"map",content,temperaturePreparation:false,ratsPreparation:false,windowPreparation:false);
                string item=StoryItemSystem.Problem(s,id,D.S(a,"id")),work=MainlineWorkSystem.Problem(s,id,D.S(a,"id"));
                return problem==""||item!=""&&problem==item||work!=""&&problem==work;
            });
        }
        public static string Consequence(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(D.S(F(s),"story_window_text")=="")return "Осмотр ещё не записан. Открыть окно или посмотреть на эту панель недостаточно: нужно явно осмотреть двор.";
            if(!Fresh(s,content))return "Это прежняя запись. Небо, двор, день или часть суток изменились; перед новым решением нужен свежий осмотр.";
            return "Небо и ближний двор записаны. Это сведения о видимости у дома; состояние дальних опор и безопасность всей тропы ещё не проверены. "+
                (D.B(F(s),"window_closed")?"Сейчас створка закрыта; наблюдать можно через стекло.":"Сейчас створка открыта. При едком дожде сохраняется обычный риск порчи запасов и сырости.")+" Оба решения о выходе сохраняются.";
        }
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var f=F(s);bool fresh=Fresh(s,content);
            return C.Obj("enabled",Enabled(s),"has_observation",D.S(f,"story_window_text")!="","text",D.S(f,"story_window_text"),"sky",D.S(f,"story_window_sky"),"yard",D.S(f,"story_window_yard"),"at",D.I(f,"story_window_at"),"fresh",fresh,"ready",fresh,"guide",Guide(s),"consequence",Consequence(s,content),"window_closed",D.B(f,"window_closed"));
        }
        internal static string Record(Dictionary<string,object> s,Dictionary<string,object> content,string sky)
        {
            var f=F(s);string yard=D.S(ExteriorSystem.Snapshot(s,content,"window"),"description"),key=Key(s,content),text="Небо: "+sky+"\n\nДвор: "+yard;
            if(D.S(f,"story_window_key")==key&&D.S(f,"story_window_text")==text&&D.I(f,"story_window_at",-1)==C.Now(s))return text;
            f["story_window_sky"]=sky;f["story_window_yard"]=yard;f["story_window_text"]=text;f["story_window_key"]=key;f["story_window_at"]=C.Now(s);f["story_window_serial"]=D.I(f,"story_window_serial")+1;
            JournalSystem.Add(s,"story_window_"+D.I(f,"story_window_serial"),"observation","Окно в сад",text,"window","observed_sky_and_yard");return text;
        }
        internal static string MainlineProblem(Dictionary<string,object> s,Dictionary<string,object> content,string stage)=>Enabled(s)&&Episode(stage)&&!Fresh(s,content)?"Сначала запишем свежий осмотр из окна. "+Guide(s):"";
        internal static string AfterChoice(Dictionary<string,object> s,string stage,string action)
        {
            if(!Enabled(s)||!Episode(stage))return "";
            string result="Перед решением увидели из окна:\n"+D.S(F(s),"story_window_text")+"\n\n";
            result+=stage=="upper_route"?"Лев отделил увиденное у дома от отметок маршрута. Верхняя тропа нанесена на карту, но дальние опоры остаются непроверенными.":
                action=="delay_for_house"?"Увиденное учли и остались собирать резерв воды и крепежа. Выход отложен; запись погоды не снимает с меня ответственности за отсрочку.":
                "Увиденное учли и вышли с Верой проверять опоры. На проверку ушли вода, паёк и силы. Вид из окна не заменил настоящего выхода.";
            JournalSystem.Add(s,"story_window_result_"+stage,"observation","Окно и решение",result,"window","decision");return result;
        }
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> WindowObservationSnapshot()=>StoryWindowSystem.Snapshot(State,Content);
    }
}
