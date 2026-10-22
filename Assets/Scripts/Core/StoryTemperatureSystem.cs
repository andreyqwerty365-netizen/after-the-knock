using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
namespace AfterTheKnock
{
    public static class StoryTemperatureSystem
    {
        static Dictionary<string,object> F(Dictionary<string,object> s)=>C.M(s,"flags");
        public static bool Enabled(Dictionary<string,object> s)=>D.B(F(s),"story_temperature_flow");
        public static string Current(Dictionary<string,object> s)
        {if(MainlineSystem.Enabled(s)&&D.S(C.M(s,"mainline_state"),"stage")=="delayed_departure")return "route";return TimeCycleSystem.Phase(s)=="evening"||OpeningSystem.Active(s)&&D.I(s,"day")==1?"night":"weather";}
        static string Epoch(Dictionary<string,object> s)
        {var w=C.M(s,"weather");return D.I(s,"day")+"/"+TimeCycleSystem.Phase(s)+"/"+D.S(w,"id")+"/"+D.I(w,"day")+"/"+D.I(w,"minute")+"/"+D.F(w,"temperature").ToString("R",CultureInfo.InvariantCulture);}
        static string Key(Dictionary<string,object> s)=>Current(s)+"/"+Epoch(s);
        public static string Degrees(double value)=>(value>=0?"+":"")+value.ToString("0.##",CultureInfo.InvariantCulture)+" °C";
        public static bool Fresh(Dictionary<string,object> s)=>Enabled(s)&&D.B(F(s),"story_temperature_has_reading")&&D.S(F(s),"story_temperature_key")==Key(s);
        static bool Window(Dictionary<string,object> s)=>D.S(F(s),"story_temperature_window_epoch")==Epoch(s);
        static bool Radio(Dictionary<string,object> s)=>D.S(F(s),"story_temperature_radio_epoch")==Epoch(s);
        public static bool Ready(Dictionary<string,object> s)=>Fresh(s)&&Window(s)&&D.S(F(s),"story_temperature_compared_key")==Key(s);
        public static bool CanBegin(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(!Enabled(s)||D.S(s,"visitor")!=""||C.M(s,"pending_event").Count>0)return false;
            if(Current(s)!="route")return true;
            var stage=MainlineSystem.Stage(s,content);return MainlineSystem.Options(s,stage).Any(a=>MainlineSystem.ActionProblem(s,stage,a,"map",content,temperaturePreparation:false)=="");
        }
        public static string Guide(Dictionary<string,object> s)=>Current(s)=="route"?"Лев: «Перед решением о выходе сними показание термометра в коридоре и посмотри в окно. Сверим со сводкой, если её удалось принять. По одному теплу безопасную тропу не определишь».":"Вера: «Перед ночной сменой сними показание термометра в коридоре. Сверь с небом и сводкой: похолодание — повод проверить тепло и запас топлива. Предупреждение о дожде проверяем отдельно, затем решаем с окнами и сменой».";
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s)
        {
            var f=F(s);bool has=D.B(f,"story_temperature_has_reading"),fresh=Fresh(s);double value=D.F(f,"story_temperature_value"),previous=D.F(f,"story_temperature_previous",value);
            string reading=has?Degrees(value)+" · день "+D.I(f,"story_temperature_day")+", "+(D.I(f,"story_temperature_at")%1440/60).ToString("00")+":"+(D.I(f,"story_temperature_at")%60).ToString("00"):"Показание ещё не снято.";
            string advice;
            if(!has)advice=Guide(s);
            else if(!fresh)advice="Это прежний замер. День, фаза или погода изменились — перед новым решением снимите показание и осмотрите окно заново.";
            else
            {
                double delta=value-previous;string trend=delta<0?"Столбик опустился на "+(-delta).ToString("0.##",CultureInfo.InvariantCulture)+" °C: проверьте тепло и запас топлива. ":delta>0?"Столбик поднялся на "+delta.ToString("0.##",CultureInfo.InvariantCulture)+" °C. ":"Показание записано. ";
                advice=trend+(Window(s)?"Окно осмотрено. ":"Нужен свежий осмотр окна. ")+(Radio(s)?"Свежая сводка принята. ":"Свежей сводки нет: её предупреждения остаются непроверенными. ")+"Датчик окислен. Температура не подтверждает безопасность дождя, солнца или тропы.";
                if(Radio(s)&&(D.S(f,"story_temperature_radio_text").Contains("дожд")||D.S(f,"story_temperature_radio_text").Contains("едк")))advice+=" В эфире предупредили об осадках: проверьте оба окна.";
            }
            return C.Obj("enabled",Enabled(s),"has_reading",has,"value",value,"previous",previous,"delta",value-previous,"at",D.I(f,"story_temperature_at"),"day",D.I(f,"story_temperature_day"),"phase",D.S(f,"story_temperature_phase"),"fresh",fresh,"has_window",Window(s),"has_radio",Radio(s),"compared",Ready(s),"ready",Ready(s),"reading_text",reading,"advice",advice);
        }
        internal static void Observe(Dictionary<string,object> s,string action,string text)
        {
            if(!Enabled(s))return;var f=F(s);
            if(action=="window"){f["story_temperature_window_epoch"]=Epoch(s);f["story_temperature_window_text"]=text;}
            if(action=="radio"&&FirstDaysSystem.PowerOn(s)&&D.F(s,"generator")>10&&D.F(C.M(s,"resources"),"fuel")>0){f["story_temperature_radio_epoch"]=Epoch(s);f["story_temperature_radio_text"]=text;}
        }
        internal static string Problem(Dictionary<string,object> s,string action)
            =>Enabled(s)&&action=="read_book"&&!Ready(s)?"Перед ночной сменой Вера просит снять показание термометра, осмотреть окно и явно сверить наблюдения. "+Guide(s):"";
        internal static string MainlineProblem(Dictionary<string,object> s,string stage)
            =>Enabled(s)&&stage=="delayed_departure"&&!Ready(s)?"Перед решением остаться или выйти Лев просит свежий замер термометра и сверку с окном и доступной сводкой. Оба варианта сохраняются.":"";
        internal static string AfterNight(Dictionary<string,object> s)
        {
            if(!Enabled(s))return "";var f=F(s);string text="Перед сменой записали "+Degrees(D.F(f,"story_temperature_value"))+" и сверили показание с окном"+(D.B(f,"story_temperature_radio_used")?" и сводкой.":"; свежей сводки не было.")+" "+(D.B(f,"window_closed")&&D.B(f,"neighbor_closed")?"Оба окна оставлены закрытыми.":"Есть открытое окно: сохраняется обычный риск потерь от едкого дождя.")+" Решение о дежурстве осталось прежним.";
            JournalSystem.Add(s,"story_temperature_night_"+D.I(f,"story_temperature_serial"),"observation","Погода перед сменой",text,"thermometer","night_plan");return text;
        }
        internal static string AfterChoice(Dictionary<string,object> s,string stage,string action)
        {
            if(!Enabled(s)||stage!="delayed_departure")return "";string text="Перед решением сверили показание "+Degrees(D.F(F(s),"story_temperature_value"))+" с наблюдением из окна. "+(action=="delay_for_house"?"Вода и крепёж убраны в сухой угол. Выход отложен; Вера запомнила отсрочку.":"Опоры проверены и отмечены на карте. На выход ушли вода, паёк и силы.")+" Температура была лишь одним из признаков: безопасность пути всё равно пришлось оценивать по месту.";
            JournalSystem.Add(s,"story_temperature_route_result","observation","Сверка перед выходом",text,"thermometer","route_decision");return text;
        }
        internal static string ContextKey(Dictionary<string,object> s)=>Key(s);
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> TemperatureSnapshot()=>StoryTemperatureSystem.Snapshot(State);
        ActionResult PerformStoryTemperature(string action,Dictionary<string,object> p)
        {
            bool alias=action=="thermometer"&&StoryTemperatureSystem.Enabled(State);
            if(!alias&&action!="story_temperature_read"&&action!="story_temperature_compare")return null;
            if(!StoryTemperatureSystem.Enabled(State)||!alias&&D.S(p,"source")!="thermometer")return Error("Нужен термометр в коридоре.");
            var f=C.M(State,"flags");string key=StoryTemperatureSystem.ContextKey(State);
            if(action=="story_temperature_compare")
            {
                var snap=TemperatureSnapshot();if(!D.B(snap,"fresh"))return Error("Сначала снимите свежее показание термометра.");if(!D.B(snap,"has_window"))return Error("Теперь осмотрите небо через окно, затем вернитесь к сверке.");
                bool radio=D.B(snap,"has_radio");
                if(D.S(f,"story_temperature_compared_key")!=key||D.B(f,"story_temperature_radio_used")!=radio)
                {f["story_temperature_compared_key"]=key;f["story_temperature_radio_used"]=radio;JournalSystem.Add(State,"story_temperature_compare_"+D.I(f,"story_temperature_serial")+(radio?"_radio":""),"observation","Сверка погоды",D.S(snap,"advice"),"thermometer","comparison");}
                AutoSave();return Success(D.S(TemperatureSnapshot(),"advice"));
            }
            var w=C.M(State,"weather");if(!C.Number(D.Get(w,"temperature")))return Error("Не удалось разобрать показание столбика.");double value=D.F(w,"temperature");if(double.IsNaN(value)||double.IsInfinity(value))return Error("Показание термометра неразборчиво.");
            if(D.S(f,"story_temperature_key")==key&&D.I(f,"story_temperature_at",-1)==C.Now(State))return Success(D.S(TemperatureSnapshot(),"reading_text"));
            double previous=D.B(f,"story_temperature_has_reading")?D.F(f,"story_temperature_value"):value;
            f["story_temperature_previous"]=previous;f["story_temperature_value"]=value;f["story_temperature_has_reading"]=true;f["story_temperature_key"]=key;f["story_temperature_at"]=C.Now(State);f["story_temperature_day"]=D.I(State,"day");f["story_temperature_phase"]=TimeCycleSystem.Phase(State);f["story_temperature_compared_key"]="";f["story_temperature_serial"]=D.I(f,"story_temperature_serial")+1;
            FirstDaysSystem.Record(State,"thermometer",C.Obj());string text=D.S(TemperatureSnapshot(),"reading_text")+". "+D.S(TemperatureSnapshot(),"advice");JournalSystem.Add(State,"story_temperature_read_"+D.I(f,"story_temperature_serial"),"observation","Термометр",text,"thermometer","measurement");AutoSave();return Success(text);
        }
    }
}
