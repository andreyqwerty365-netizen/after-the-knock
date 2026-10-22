using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public static class StoryNeighborSystem
    {
        static Dictionary<string,object> F(Dictionary<string,object> s)=>C.M(s,"flags");
        public static bool Enabled(Dictionary<string,object> s)=>D.B(F(s),"story_neighbor_flow");
        static bool Request(string stage)=>stage=="neighbor_request"||stage=="neighbor_smoke";
        static bool Episode(string stage)=>stage=="upper_route"||stage=="delayed_departure";
        static string Key(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var view=ExteriorSystem.Snapshot(s,content,"neighbor");
            string text=D.S(view,"description").Replace(" Оконная створка закрыта.","").Replace(" Оконная створка открыта.","");
            return D.I(s,"day")+"/"+TimeCycleSystem.Phase(s)+"/"+D.S(view,"event_id")+"/"+text;
        }
        public static bool Fresh(Dictionary<string,object> s,Dictionary<string,object> content)=>Enabled(s)&&D.S(F(s),"story_neighbor_text")!=""&&D.S(F(s),"story_neighbor_key")==Key(s,content);
        static bool Answered(Dictionary<string,object> s)=>D.B(C.M(s,"exterior"),"neighbor_signaled");
        static bool Ready(Dictionary<string,object> s,Dictionary<string,object> content)=>Fresh(s,content)&&(!Request(D.S(F(s),"story_neighbor_stage"))||Answered(s)||D.S(F(s),"story_neighbor_decision")=="hold"&&D.S(F(s),"story_neighbor_decision_key")==Key(s,content));
        public static string ResponseCost(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var signal=C.M(C.M(content,"exterior"),"signal");
            string fuel=D.F(signal,"fuel_cost",1).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" топливо";
            return StoryProgressionSystem.Enabled(s)?fuel:D.I(signal,"time_cost",20)+" минут и "+fuel;
        }
        public static string Guide(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            string speaker=D.S(C.M(s,"mainline_state"),"stage")=="upper_route"?"Лев":"Вера";
            return speaker+": «Посмотри в окно к соседнему дому и запиши, что там со светом. Ровный свет ещё не просьба. Если подают сигнал — решим, отвечать сейчас или пока оставить без ответа. Завершённый ответ требует "+ResponseCost(s,content)+"; подготовка бесплатна. Если вспышки уже прекратились, осмотри оставшиеся следы. Про дальнюю тропу это окно всего не расскажет».";
        }
        public static bool CanBegin(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(!Enabled(s)||D.S(s,"ending")!=""||C.M(s,"pending_event").Count>0||D.B(F(s),"mainline_operation_active"))return false;
            var stage=MainlineSystem.Stage(s,content);string id=D.S(stage,"id");if(!Episode(id))return false;
            return MainlineSystem.Options(s,stage).Any(a=>
            {
                string problem=MainlineSystem.ActionProblem(s,stage,a,"map",content,temperaturePreparation:false,ratsPreparation:false,windowPreparation:false,neighborPreparation:false);
                string item=StoryItemSystem.Problem(s,id,D.S(a,"id")),work=MainlineWorkSystem.Problem(s,id,D.S(a,"id"));
                return problem==""||item!=""&&problem==item||work!=""&&problem==work;
            });
        }
        public static string Consequence(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var f=F(s);if(D.S(f,"story_neighbor_text")=="")return "Наблюдение ещё не записано. Посмотреть на панель или открыть створку недостаточно — выберу «Понаблюдать за домом».";
            if(!Fresh(s,content))return "Это прежняя запись. День, часть суток или вид соседнего дома изменились; перед решением нужно осмотреть окно заново.";
            string stage=D.S(f,"story_neighbor_stage");
            if(stage=="neighbor_safe")return "Лестница осталась, у ступени две закрытые фляги. Это исход прежнего ответа; повторной награды за осмотр нет. Состояние дальних опор ещё нужно проверять отдельно.";
            if(stage=="neighbor_burned")return "Дом обрушился, новых вспышек нет. Повторный осмотр не добавляет потери рассудка. Из этого окна не видно, успели ли люди выйти. Оба решения о нашем выходе остаются доступны.";
            if(!Request(stage))return "Свет ровный: просьбы об ответе сейчас нет. Ничего отправлять не нужно. Можно вернуться к делу и наблюдать позже.";
            if(Answered(s))return "Ответ светом передан. Расход: "+ResponseCost(s,content)+". Сосед ответил вспышкой. Это подтверждает связь; что будет с домом дальше, увидим позже.";
            return (D.S(f,"story_neighbor_decision")=="hold"?"Пока оставляю просьбу без ответа. Это не ответ и не спасение; вернуться к выключателю можно, пока сигнал ещё различим. ":"Просьба замечена. Теперь решу: ответить светом или пока оставить без ответа. ")+"Ответ требует правильного ритма выключателя и отдельного завершения: "+ResponseCost(s,content)+". Жесты и подготовка бесплатны; исход увидим позже.";
        }
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var f=F(s);bool fresh=Fresh(s,content);string problem=ExteriorSystem.SignalProblem(s,content);
            return C.Obj("enabled",Enabled(s),"has_observation",D.S(f,"story_neighbor_text")!="","text",D.S(f,"story_neighbor_text"),"stage",D.S(f,"story_neighbor_stage"),"at",D.I(f,"story_neighbor_at"),"fresh",fresh,"ready",Ready(s,content),"needs_response",fresh&&Request(D.S(f,"story_neighbor_stage")),"answered",Answered(s),"decision",D.S(f,"story_neighbor_decision"),"can_signal",problem=="","signal_problem",problem,"guide",Guide(s,content),"consequence",Consequence(s,content),"window_closed",D.B(f,"neighbor_closed"));
        }
        internal static string InteractionProblem(Dictionary<string,object> s)
        {
            if(!Enabled(s))return "";if(D.S(s,"ending")!="")return "История завершена.";if(C.M(s,"pending_event").Count>0)return "Сначала решите текущую ситуацию.";
            return D.B(F(s),"mainline_operation_active")?"Ответить светом можно у окна дома, после возвращения.":"";
        }
        internal static string SignalProblem(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(!Enabled(s))return "";string problem=InteractionProblem(s);if(problem!="")return problem;
            if(!Fresh(s,content))return "Сначала явно понаблюдайте за соседним домом и запишите нынешний сигнал.";
            int duration=D.I(C.M(C.M(content,"exterior"),"signal"),"time_cost",20);
            if(!StoryProgressionSystem.Enabled(s)&&TimeCycleSystem.Enabled(s)&&TimeCycleSystem.Remaining(s)<duration)return "До конца этой части суток не успею передать ответ: нужно "+duration+" мин.";
            int deadline=C.L(C.M(content,"exterior"),"neighbor").Select(D.Map).Where(x=>D.S(x,"id")=="neighbor_outcome").Select(x=>(D.I(x,"day",1)-1)*1440+D.I(x,"minute")).DefaultIfEmpty(int.MaxValue).Min();
            return !StoryProgressionSystem.Enabled(s)&&C.Now(s)>deadline-duration?"На полный ответ уже не хватает времени. Осмотрю, что осталось в соседнем окне; поздний жест не выдаю за помощь.":"";
        }
        internal static string Record(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var f=F(s);var view=ExteriorSystem.Snapshot(s,content,"neighbor");string key=Key(s,content),text=D.S(view,"description");
            if(D.S(f,"story_neighbor_key")==key&&D.S(f,"story_neighbor_text")==text&&D.I(f,"story_neighbor_at",-1)==C.Now(s))return text+"\n\n"+Consequence(s,content);
            if(D.S(f,"story_neighbor_key")!=key&&!Answered(s)){f["story_neighbor_decision"]="";f["story_neighbor_decision_key"]="";}
            f["story_neighbor_key"]=key;f["story_neighbor_text"]=text;f["story_neighbor_stage"]=D.S(view,"event_id");f["story_neighbor_at"]=C.Now(s);f["story_neighbor_serial"]=D.I(f,"story_neighbor_serial")+1;
            JournalSystem.Add(s,"story_neighbor_"+D.I(f,"story_neighbor_serial"),"observation","Соседний дом",text,"neighbor","observed_signal");return text+"\n\n"+Consequence(s,content);
        }
        internal static string AfterResponse(Dictionary<string,object> s,Dictionary<string,object> content,string answer)
        {var f=F(s);f["story_neighbor_decision"]="answered";f["story_neighbor_answer_text"]=answer;return answer+"\n\nОтвет передан. Расход: "+ResponseCost(s,content)+"; дальнейший исход ещё нужно увидеть из окна.";}
        internal static string ResponseText()=>"Передаю ответ выключателем у окна: длинная вспышка, короткая, длинная. Соседнее окно отвечает длинной вспышкой; один из силуэтов убирает ткань и показывает лестницу. Наш ответ увидели.";
        internal static string MainlineProblem(Dictionary<string,object> s,Dictionary<string,object> content,string stage)=>Enabled(s)&&Episode(stage)&&!Ready(s,content)?"Сначала осмотрим соседний дом и решим, что делать с просьбой о свете. "+Guide(s,content):"";
        internal static string AfterChoice(Dictionary<string,object> s,string stage,string action)
        {
            if(!Enabled(s)||!Episode(stage))return "";
            string text="Перед решением записали у соседнего окна: «"+D.S(F(s),"story_neighbor_text")+"». ";
            text+=stage=="upper_route"?(Answered(s)?"На замеченную просьбу ответили светом. ":D.S(F(s),"story_neighbor_decision")=="hold"?"Просьбу пока оставили без ответа. ":"Осмотрели оставшиеся следы. ")+"Сверка карты не доказывает безопасность дальних опор.":action=="delay_for_house"?"Увиденное учли и остались собирать резерв воды и крепежа. Выход отложен; судьбу людей в соседнем доме не додумываем по одному окну.":"Увиденное учли и вышли с Верой проверять опоры. На проверку ушли вода, паёк и силы; из окна всего пути не видно.";
            JournalSystem.Add(s,"story_neighbor_result_"+stage,"observation","Соседний дом и решение",text,"neighbor","decision");return text;
        }
        internal static string DecideWait(Dictionary<string,object> s,Dictionary<string,object> content)
        {var f=F(s);f["story_neighbor_decision"]="hold";f["story_neighbor_decision_key"]=Key(s,content);string text=Consequence(s,content);JournalSystem.Add(s,"story_neighbor_wait_"+D.I(f,"story_neighbor_serial"),"observation","Ответ пока отложен",text,"neighbor","hold");return text;}
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> NeighborObservationSnapshot()=>StoryNeighborSystem.Snapshot(State,Content);
        ActionResult PerformStoryNeighbor(string action,Dictionary<string,object> p)
        {
            if(action!="story_neighbor_wait")return null;
            if(!StoryNeighborSystem.Enabled(State)||D.S(p,"source")!="neighbor")return Error("Решение об ответе принимают у окна к соседнему дому.");
            var snapshot=NeighborObservationSnapshot();if(!D.B(snapshot,"fresh")||!D.B(snapshot,"needs_response")||D.B(snapshot,"answered"))return Error("Сначала понаблюдайте за нынешней просьбой. Отвеченную или прекратившуюся просьбу откладывать не нужно.");
            string text=StoryNeighborSystem.DecideWait(State,Content);AutoSave();return Success(text);
        }
    }
}
