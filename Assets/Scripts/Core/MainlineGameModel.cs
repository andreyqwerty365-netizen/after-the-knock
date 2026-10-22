using System;
using System.Linq;
using System.Collections.Generic;
namespace AfterTheKnock
{
    public sealed partial class GameModel
    {
        public bool MainlineEnabled=>MainlineSystem.Enabled(State);
        static string MainlineWorldPlaceName(string room)
        {
            switch(room){case "radio":return "радио в коридоре";case "map":return "карта";case "door":return "входная дверь";case "storage":return "кладовая";case "infirmary":return "лазарет";case "kitchen":return "кухонный стол";case "bedroom":return "спальня";default:return "место сбора";}
        }
        public Dictionary<string,object> MainlineSnapshot()
        {
            if(!MainlineEnabled)return C.Obj();var stage=D.Clone(MainlineSystem.Stage(State,Content));
            stage["title"]=MainlineKnowledgeSystem.Label(State,D.S(stage,"title"));
            stage["objective"]=MainlineSystem.Objective(State,stage);stage["actions"]=MainlineSystem.Options(State,stage).Cast<object>().ToList();
            foreach(var action in C.L(stage,"actions").Select(D.Map))
            {string problem=MainlineSystem.ActionProblem(State,stage,action,D.S(action,"room",D.S(stage,"room")),Content);action["text"]=MainlineKnowledgeSystem.Label(State,D.S(action,"text"));action["available"]=problem=="";action["problem"]=problem;action["quote_minutes"]=Math.Max(0,MainlineSystem.TargetTime(State,action)-C.Now(State));}
            stage["wait_minutes"]=!OpeningSystem.Active(State)&&D.S(State,"visitor")==""&&!D.B(C.M(State,"flags"),"mainline_operation_active")?Math.Max(0,MainlineSystem.WaitUntil(State,stage)-C.Now(State)):0;
            var available=C.L(stage,"actions").Select(D.Map).FirstOrDefault(a=>D.B(a,"available"));
            bool guest=D.S(State,"visitor")!="";
            stage["can_wait"]=!guest&&available==null&&D.I(stage,"wait_minutes")>0;
            stage["next_room"]=guest?"door":D.S(available??C.L(stage,"actions").Select(D.Map).FirstOrDefault()??stage,"room",D.S(stage,"room"));
            bool infirmary=D.S(stage,"next_room")=="infirmary",contact=available!=null&&D.S(available,"operation")=="contact_guest";
            stage["next_label"]=guest?"Ответить гостю у входной двери":contact?"Возобновить переговоры у входной двери":infirmary?"Открыть дело в лазарете":"Перейти к текущему делу";
            stage["step_hint"]=guest?"За дверью ждут ответа. Нажмите «Ответить гостю у входной двери», расспросите посетителя и решите, как договориться о помощи.":
                contact?"Нужна договорённость о помощи. Нажмите «Возобновить переговоры у входной двери»; условия указаны в этом действии.":
                D.B(stage,"can_wait")?"Нажмите «Дождаться назначенного времени». Если услышите стук, ответьте у входной двери. Затем вернитесь в этот план и откройте текущее дело.":
                available!=null?(infirmary&&D.S(stage,"id")=="early_facts"?"Нажмите «Открыть дело в лазарете», затем выберите «Посмотреть даты, уточнить носилки и обработать укус».":"Нажмите «"+D.S(stage,"next_label")+"» и выберите доступное действие."):
                D.S(C.L(stage,"actions").Select(D.Map).FirstOrDefault()??C.Obj(),"problem","Проверьте условия текущего дела.");
            stage["world_host"]=MainlineSystem.WorldHost(State,stage);
            stage["step_hint"]=guest?"Подойдите к входной двери и ответьте на стук.":D.B(stage,"can_wait")?"До встречи осталось "+D.I(stage,"wait_minutes")+" мин. Дождаться встречи можно у часов; стук прервёт ожидание. Можно заняться домом.":available!=null?"Следующее место: "+MainlineWorldPlaceName(D.S(stage,"next_room"))+". Подойдите туда; B напоминает цель.":D.S(C.L(stage,"actions").Select(D.Map).FirstOrDefault()??C.Obj(),"problem","Проверьте условия текущего дела.");
            if(D.B(C.M(State,"flags"),"mainline_operation_active")){stage["next_label"]="Продолжить со спасательной группой";stage["step_hint"]="Сейчас мы на операции. Вернитесь к группе и завершите текущий участок; предметы и собеседники находятся в этой сцене.";}
            if(StoryProgressionEnabled)
            {
                var progression=StoryProgressionSnapshot();stage["wait_minutes"]=0;stage["can_wait"]=D.B(progression,"can_advance");
                if(!guest&&D.B(progression,"can_advance")){stage["next_label"]="Завершить этап в плане";stage["step_hint"]=D.S(progression,"hint");}
                foreach(var option in C.L(stage,"actions").Select(D.Map))option["quote_minutes"]=0;
            }
            stage["last_text"]=D.S(C.M(State,"mainline_state"),"last_text");return stage;
        }
        ActionResult PerformMainline(string action,Dictionary<string,object> p)
        {
            if(!action.StartsWith("mainline_",StringComparison.Ordinal))return null;
            if(action=="mainline_start")
            {
                if(MainlineEnabled)return Success("Основная история уже началась.");
                if(!OpeningSystem.Profile(State)||D.I(State,"day")!=1||MainlineSystem.Definition(Content).Count==0)return Error("Основная история начинается в новом прологе.");
                MainlineSystem.Begin(State,Content);if(D.B(p,"item_episodes"))C.M(State,"flags")["story_item_flow"]=true;return Success("Обещание вернуться записано. Бункер ждёт нас.");
            }
            if(!MainlineEnabled)return Error("Основная история сейчас не активна.");
            var stage=MainlineSystem.Stage(State,Content);
            if(action=="mainline_host_defer")
            {
                var flags=C.M(State,"flags");if(!D.B(flags,"mainline_host_waiting"))return Error("Сейчас у двери никто не ждёт.");
                flags["mainline_host_deferred"]=true;return Success(StoryProgressionEnabled?"Я отошёл от двери. Хозяин ждёт моего ответа. Вернусь, когда буду готов.":"Я отошёл от двери. Хозяин ждёт; срок договора продолжает идти. Вернусь, когда буду готов ответить.");
            }
            if(action.StartsWith("mainline_work_",StringComparison.Ordinal))
            {
                string workStage=D.S(p,"stage"),workAction=D.S(p,"action");
                var workOption=MainlineSystem.Options(State,stage).FirstOrDefault(x=>D.S(x,"id")==workAction);
                if(workStage!=D.S(stage,"id")||workOption==null)return Error("Это дело уже сменилось.");
                if(action=="mainline_work_begin")
                {
                    string place=D.S(workOption,"room",D.S(stage,"room"));if(D.S(p,"room")!=place)return Error("Подойдите к месту работы.");
                    string blocked=MainlineSystem.ActionProblem(State,stage,workOption,place,Content,boltPreparation:false,energyPreparation:false);
                    if(blocked!=""&&blocked!=MainlineWorkSystem.Problem(State,workStage,workAction))return Error(blocked);
                    string workProblem=MainlineWorkSystem.Begin(State,workStage,workAction,place);return workProblem==""?new ActionResult(true,""):Error(workProblem);
                }
                if(action=="mainline_work_input")return MainlineWorkSystem.Input(State,workStage,workAction,D.S(p,"input"),D.F(p,"value"))?new ActionResult(true,""):Error("Этот шаг не подходит текущему предмету.");
                return Error("Неизвестное действие с предметом.");
            }
            if(action=="mainline_clue")
            {
                var clue=MainlineSystem.ClueOptions(State,stage,D.S(p,"npc")).FirstOrDefault(c=>D.S(c,"id")==D.S(p,"clue"));
                if(clue==null||D.S(p,"room")!=D.S(ModernizationSystem.Entity(State,D.S(p,"npc")),"location"))return Error("Нужен разговор с участником этого дела в его комнате.");
                var flags=C.M(State,"flags");string flag=D.S(clue,"flag");if(D.B(flags,flag))return new ActionResult(true,D.S(clue,"reply"));
                flags[flag]=true;JournalSystem.Add(State,flag,"fact",D.S(clue,"title"),D.S(clue,"reply"),D.S(p,"npc"),"mainline_clue");AutoSave();return Success(D.S(clue,"reply"));
            }
            if(action=="mainline_compare")
            {
                var flags=C.M(State,"flags");if(D.S(stage,"id")!="early_facts"||D.S(p,"room")!="infirmary"||!D.B(flags,"mainline_clue_lev")||!D.B(flags,"mainline_clue_nina"))return Error("Сначала уточните сведения у Льва и Нины, затем сверяйте записи в лазарете.");
                flags["mainline_clues_compared"]=true;AutoSave();return Success("Я разобрался с датой памятки и тем, как считали носилки. По этим сведениям нельзя судить, сколько людей осталось в бункере.");
            }
            if(action=="mainline_wait")
            {
                if(OpeningSystem.Active(State)||D.S(State,"visitor")!="")return Error("Сначала закончите вступление и ответьте гостю.");
                bool rescueRecovery=MainlineSystem.RescueRecoveryPending(State,stage);
                if(rescueRecovery){MainlineSystem.PrepareRescueRecovery(State);stage=MainlineSystem.Stage(State,Content);}
                int until=MainlineSystem.WaitUntil(State,stage);if(until<=C.Now(State))
                {
                    var blocked=MainlineSystem.Options(State,stage).Select(a=>MainlineSystem.ActionProblem(State,stage,a,D.S(a,"room",D.S(stage,"room")),Content)).ToList();
                    return Error(blocked.Any(p=>p=="")?"Текущее дело уже доступно. Проверяйте план у указанного предмета.":blocked.FirstOrDefault()??"Проверьте условия текущего дела.");
                }
                int start=C.Now(State);bool previous=phaseTransition;phaseTransition=true;
                try{Advance(until-start,false,true);}finally{phaseTransition=previous;}
                C.Add(C.M(State,"player"),"fatigue",-(C.Now(State)-start)*.12,0,100);
                TimeCycleSystem.SynchronizeMainlinePhase(State,Content);
                AutoSave();return Success(D.S(State,"visitor")!=""?"Ожидание прервал стук. Ответьте гостю.":rescueRecovery?"Дождался новой встречи. У входной двери заново согласую четыре часа на спасение; прежний договор не продлён.":"Наступило время следующего дела.");
            }
            if(action!="mainline_action")return Error("Неизвестное действие основной истории.");
            string stageId=D.S(p,"stage"),actionId=D.S(p,"action");
            if(stageId!=D.S(stage,"id"))
                return C.L(C.M(State,"mainline_state"),"completed").Contains(stageId+":"+actionId)?new ActionResult(true,"Этот шаг уже выполнен."):Error("Сначала выполните текущее дело.");
            var option=MainlineSystem.Options(State,stage).FirstOrDefault(a=>D.S(a,"id")==actionId);if(option==null)return Error("Нет такого решения в текущем деле.");
            string problem=MainlineSystem.ActionProblem(State,stage,option,D.S(p,"room"),Content);if(problem!="")return Error(problem);
            problem=StoryEvolutionSystem.CommitProblem(State,Content,stageId,actionId);if(problem!="")return Error(problem);
            string hatchObservation=stageId=="bandit_stand"&&StoryHatchSystem.Ready(State)?D.S(StoryHatchSnapshot(),"text"):"";
            bool peepholeDecision=StoryPeepholeSystem.Enabled(State)&&D.S(p,"room")=="door"&&D.S(option,"operation")!="contact_guest"&&D.S(PeepholeObservationSnapshot(),"kind")=="host";
            var before=D.Clone(State);string resultText="";int target=MainlineSystem.TargetTime(State,option);bool wasTransition=phaseTransition,wasPresentation=PresentationTransitionActive;phaseTransition=true;PresentationTransitionActive=true;
            try
            {
                foreach(var pair in C.M(option,"cost"))C.Add(C.M(State,"resources"),pair.Key,-Convert.ToDouble(pair.Value),0,100000);
                Advance(target-C.Now(State),false,false);
                if(D.S(State,"ending")!=""){State=before;return Error("Не удалось выполнить действие: закончились силы или припасы. Сначала подготовьтесь.");}
                ResidenceAgreementSystem.Capture(State);
                MainlineSystem.Apply(State,Content,stage,option,true);
                ResidenceAgreementSystem.Restore(State,stageId,actionId);
                StoryEvolutionSystem.AfterMainline(State,stageId);HouseMemorySystem.AfterMainline(State,Content,stage,option);RoomPlacementSystem.Normalize(State,Content);
                resultText=ResidenceAgreementSystem.ReconcileResult(State,stageId,MainlineSystem.ResultText(State,option));string memory=StoryEvolutionSystem.ResultMemory(State,stageId);if(memory!="")resultText+="\n\n"+memory;
                string itemResult=StoryItemSystem.AfterCommit(State,stageId,actionId);if(itemResult!=""){resultText+="\n\n"+itemResult;C.M(State,"mainline_state")["last_text"]=resultText;}
                if(stageId=="bunker_windows"){string radioResult=StoryRadioSystem.AfterCommit(State,stageId);if(radioResult!=""){resultText+="\n\n"+radioResult;C.M(State,"mainline_state")["last_text"]=resultText;}}
                if(stageId=="denis_recording"){string recordResult=StoryRecordPlayerSystem.AfterHost(State);if(recordResult!=""){resultText+="\n\n"+recordResult;C.M(State,"mainline_state")["last_text"]=resultText;}}
                if(StoryRecordPlayerSystem.Enabled(State)&&(stageId=="denis_recording"||stageId=="recording_dispute")){resultText=StoryRecordPlayerSystem.ResultText(State,resultText);C.M(State,"mainline_state")["last_text"]=resultText;}
                string temperatureResult=StoryTemperatureSystem.AfterChoice(State,stageId,actionId);if(temperatureResult!=""){resultText+="\n\n"+temperatureResult;C.M(State,"mainline_state")["last_text"]=resultText;}
                if(stageId=="bandit_stand"){string hatchResult=StoryHatchSystem.AfterDecision(State,hatchObservation);if(hatchResult!="")resultText+="\n\n"+hatchResult;resultText=StoryBoltSystem.AfterDecision(State,"door_refuse",resultText);C.M(State,"mainline_state")["last_text"]=resultText;}
                string prayerResult=StoryPrayerSystem.AfterChoice(State,stageId,actionId);if(prayerResult!=""){resultText+="\n\n"+prayerResult;C.M(State,"mainline_state")["last_text"]=resultText;}
                string ratsResult=StoryRatsSystem.AfterChoice(State,stageId,actionId);if(ratsResult!=""){resultText+="\n\n"+ratsResult;C.M(State,"mainline_state")["last_text"]=resultText;}
                string windowResult=StoryWindowSystem.AfterChoice(State,stageId,actionId);if(windowResult!=""){resultText+="\n\n"+windowResult;C.M(State,"mainline_state")["last_text"]=resultText;}
                string neighborResult=StoryNeighborSystem.AfterChoice(State,stageId,actionId);if(neighborResult!=""){resultText+="\n\n"+neighborResult;C.M(State,"mainline_state")["last_text"]=resultText;}
                if(peepholeDecision){resultText=StoryPeepholeSystem.AfterDecision(State,"mainline_action",resultText);C.M(State,"mainline_state")["last_text"]=resultText;}
                LastSceneResult=C.Obj("title",D.S(stage,"title"),"text",resultText);
            }
            finally{phaseTransition=wasTransition;PresentationTransitionActive=wasPresentation;}
            TimeCycleSystem.SynchronizeMainlinePhase(State,Content);
            AutoSave();return Success(resultText);
        }
    }
}
