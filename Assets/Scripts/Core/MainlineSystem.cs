using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    /// <summary>The authored chapter, sharing the shelter clock, stock, residents and saves.</summary>
    public static class MainlineSystem
    {
        public static readonly string[] People={"denis","mikhail","olga","sergey","raisa","viktor"};
        // Authored rescue route: departure 22:00, return 01:48, deadline 02:00.
        const int RescueJourneyMinutes=228;
        const int OriginalRescueDeparture=12*1440+1320;
        static readonly string[] Helpers={"lev","nina","mark","pavel"};
        public static bool Enabled(Dictionary<string,object> state)=>D.B(C.M(state,"flags"),"mainline_enabled");
        public static bool RequiredGuest(Dictionary<string,object> state)=>Enabled(state)&&(new[]{"lev","nina","mark","pavel"}.Contains(D.S(state,"visitor"))||D.B(C.M(state,"flags"),"mainline_host_waiting")&&!D.B(C.M(state,"flags"),"mainline_host_deferred"));
        public static Dictionary<string,object> Definition(Dictionary<string,object> content)=>C.M(content,"mainline");
        public static Dictionary<string,object> Stage(Dictionary<string,object> state,Dictionary<string,object> content)
            =>C.L(Definition(content),"stages").Select(D.Map).FirstOrDefault(s=>D.S(s,"id")==D.S(C.M(state,"mainline_state"),"stage"))??C.Obj();
        internal static bool Participant(Dictionary<string,object> state,string id)
        {
            var person=ModernizationSystem.Entity(state,id);string status=D.S(person,"status");
            return !TaskSystem.Busy(state,id)&&(C.IsResident(person)||Helpers.Contains(id)&&(status=="isolated"||status=="outside"&&D.B(C.M(state,"flags"),"mainline_contact_"+id)));
        }
        public static string Objective(Dictionary<string,object> state,Dictionary<string,object> stage)=>MainlineKnowledgeSystem.Objective(state,stage,BaseObjective(state,stage));
        static string BaseObjective(Dictionary<string,object> state,Dictionary<string,object> stage)
        {
            if(RescueRecoveryPending(state,stage))return "Окно для выхода упущено. У часов дождусь новой ночной встречи, затем у двери заново согласую четыре часа на спасение. Прежний договор не продлевается.";
            if(D.S(stage,"id")=="rescue_contract"&&D.I(C.M(state,"flags"),"mainline_rescue_appointment_at")>0)return "У двери заново согласую срок спасения. Новая встреча: день "+(RescueAppointment(state)/1440+1)+", 22:00. До разговора прежний срок не меняется.";
            if(D.S(stage,"id")=="early_facts"&&!Participant(state,"mark"))
            {
                if(D.S(state,"visitor")!="")return "У входной двери стук. Сначала отвечу гостю; после разговора вернусь к общему делу в лазарете.";
                if(D.S(ModernizationSystem.Entity(state,"mark"),"status")=="refused")return "Сверю рассказы Льва и Нины. Для встречи в лазарете сначала возобновлю переговоры у входной двери.";
                if(C.IsResident(ModernizationSystem.Entity(state,"mark"))||D.B(C.M(state,"flags"),"mainline_contact_mark"))return D.S(stage,"objective");
                return StoryProgressionSystem.Enabled(state)?"Сверю рассказы Льва и Нины. Завершу дневную и вечернюю смены, чтобы встретить гостя ночью. На стук отвечу у входной двери; к общему делу вернусь в лазарете.":"Сверю рассказы Льва и Нины. Сейчас дождусь вечера — 20:00. Если кто-то постучит, отвечу у входной двери; к общему делу вернусь в лазарете.";
            }
            return D.S(stage,"objective");
        }
        public static int WaitUntil(Dictionary<string,object> state,Dictionary<string,object> stage)
        {
            if(RescueRecoveryPending(state,stage))return NextRescueAppointment(state);
            if(new[]{"rescue_contract","rescue_departure"}.Contains(D.S(stage,"id"))&&RescueAppointment(state)>C.Now(state))return RescueAppointment(state);
            int day=Math.Max(D.I(state,"day"),D.I(stage,"day_min",1)),minute=D.B(stage,"night_only")?1200:480;
            foreach(var action in C.L(stage,"actions").Select(D.Map))
            {day=Math.Max(day,D.I(action,"at_day",day));if(action.ContainsKey("at_minute"))minute=Math.Max(minute,D.I(action,"at_minute"));}
            int until=(day-1)*1440+minute;
            if(D.B(stage,"night_only")&&D.I(state,"minute")>=420&&D.I(state,"minute")<1200)until=Math.Max(until,(D.I(state,"day")-1)*1440+1200);
            if(D.B(stage,"night_only")&&until<C.Now(state)&&Options(state,stage).Any(a=>{string p=ActionProblem(state,stage,a,D.S(a,"room",D.S(stage,"room")),C.Obj(),windowPreparation:false,neighborPreparation:false,peepholePreparation:false);return p.StartsWith("До рассвета")||p.StartsWith("До начала утра");}))until=D.I(state,"day")*1440+1200;
            return until;
        }
        internal static int RescueAppointment(Dictionary<string,object> state)=>D.I(C.M(state,"flags"),"mainline_rescue_appointment_at",OriginalRescueDeparture);
        internal static int NextRescueAppointment(Dictionary<string,object> state)
        {
            int tonight=(D.I(state,"day")-1)*1440+1320;
            return tonight>C.Now(state)?tonight:tonight+1440;
        }
        internal static bool RescueRecoveryPending(Dictionary<string,object> state,Dictionary<string,object> stage)
            =>!StoryProgressionSystem.Enabled(state)&&D.S(stage,"id")=="rescue_departure"&&!D.B(C.M(state,"flags"),"mainline_operation_active")&&D.I(C.M(state,"flags"),"mainline_return_deadline")>0&&C.Now(state)+RescueJourneyMinutes>D.I(C.M(state,"flags"),"mainline_return_deadline");
        internal static void PrepareRescueRecovery(Dictionary<string,object> state)
        {
            var flags=C.M(state,"flags");flags["mainline_rescue_appointment_at"]=NextRescueAppointment(state);flags["mainline_rescue_contract_agreed"]=false;
            C.M(state,"mainline_state")["stage"]="rescue_contract";
            JournalSystem.Note(state,"Старое окно спасения упущено. Новый срок ещё не согласован: встретимся у двери в день "+(RescueAppointment(state)/1440+1)+", в 22:00, и заново запишем условия.");
        }
        public static bool WorldHost(Dictionary<string,object> state,Dictionary<string,object> stage)
        {
            if(!DoorHostStage(D.S(stage,"id"))||D.S(state,"ending")!=""||D.S(state,"visitor")!=""||C.M(C.M(state,"modernization"),"returning").Count>0)return false;
            int minute=D.I(state,"minute");if(StoryProgressionSystem.Enabled(state)?TimeCycleSystem.Phase(state)!="night":minute>=420&&minute<1200)return false;
            // A pending meeting remains visible while its physical handover is unfinished.
            return D.B(C.M(state,"flags"),"mainline_host_waiting")||Options(state,stage).Any(a=>ActionProblem(state,stage,a,"door",C.Obj(),windowPreparation:false,neighborPreparation:false,peepholePreparation:false)=="");
        }
        static bool DoorHostStage(string id)=>new[]{"host_first","pharmacy_hint","mimic_warning","lantern_offer","lantern_deliver","host_admission","pavel_fear","rescue_contract","enforce_contract","pavel_evidence","after_round"}.Contains(id);
        public static List<Dictionary<string,object>> ClueOptions(Dictionary<string,object> state,Dictionary<string,object> stage,string npc)
        {
            if(D.S(stage,"id")!="early_facts"||!Participant(state,npc))return new List<Dictionary<string,object>>();
            if(npc=="lev")return new List<Dictionary<string,object>>{C.Obj("id","weather_date","flag","mainline_clue_lev","text","Уточнить дату метеопамятки","reply","«Устарела она. Я носил её с собой, будто погода обязана помнить старые правила. Больше по ней одной никого не отправим». Старую дату сравню со свежей сводкой.","title","Дата памятки Льва")};
            if(npc=="nina")return new List<Dictionary<string,object>>{C.Obj("id","stretcher_count","flag","mainline_clue_nina","text","Уточнить число эвакуированных","reply","«Я сказала „четыре“, потому что считала носилки. На последних лежали двое. Людей вывезли пятеро». Запишу отдельно число носилок и число людей."+(StoryItemSystem.Enabled(state)?"\n\nНина: «Перед выдачей лекарства загляни в шкафчик в лазарете. Проверь отметку на этикетке и пломбу. Непроверенный флакон оставь на полке».":""),"title","Уточнение Нины")};
            return new List<Dictionary<string,object>>();
        }
        public static List<Dictionary<string,object>> Options(Dictionary<string,object> state,Dictionary<string,object> stage)
        {
            var options=C.L(stage,"actions").Select(D.Map).Select(D.Clone).ToList();
            string discussion=MainlineWorkSystem.DiscussionPerson(D.S(stage,"id"));
            if(discussion!=""&&!D.B(C.M(state,"flags"),"mainline_operation_active"))
            {
                var person=ModernizationSystem.Entity(state,discussion);string place=D.S(person,"location");
                if(new[]{"bedroom","kitchen","infirmary","storage"}.Contains(place))foreach(var option in options)option["room"]=place;
            }
            if(D.B(C.M(state,"flags"),"mainline_route_rehearsed"))foreach(var option in options)foreach(var patch in C.M(option,"after_rehearsal"))option[patch.Key]=patch.Value;
            if(D.S(stage,"id")=="early_facts"&&!Participant(state,"mark"))foreach(var option in options)option["text"]="Сверить сведения участников после ночной встречи.";
            var needed=C.L(stage,"residents").Concat(options.SelectMany(a=>C.L(a,"residents"))).Select(Convert.ToString).Distinct().ToList();
            foreach(string id in needed.Where(id=>Helpers.Contains(id)&&!Participant(state,id)))
            {
                var person=ModernizationSystem.Entity(state,id);if(D.S(person,"status")!="refused")continue;
                string name=D.S(person,"name",id);
                options.Add(C.Obj("id","contact_"+id,"text","Возобновить переговоры: "+name,"result","Вы оставляете у служебного прохода воду и паёк, затем встречаетесь с "+name+". Вы договариваетесь о помощи на назначенных встречах, без поселения в доме. Теперь можно продолжить дело.","operation","contact_guest","guest",id,"room","door","duration",30,"cost",C.Obj("food",1,"water",1)));
            }
            return options;
        }
        internal static string RecordGuestDecision(Dictionary<string,object> state,string id,string action)
        {
            if(!Enabled(state)||!Helpers.Contains(id))return "";
            var f=C.M(state,"flags");f["mainline_contact_"+id]=action!="door_refuse";f["visitor_identified_"+id]=true;
            string note="";
            if(action=="door_supply")
            {UpdatePerson(state,id,C.Obj("status","outside","location","outside"));note="Вы передали воду и паёк через щель. Поселение не обещано; вы договорились встречаться для помощи в назначенных делах.";}
            else if(action=="door_refuse")note=StoryProgressionSystem.Enabled(state)?"Вы не пустили гостя. Если для дела понадобится его помощь, в плане можно возобновить переговоры у входной двери за воду и паёк.":"Вы не пустили гостя. Если для дела понадобится его помощь, в плане можно возобновить переговоры у входной двери за воду, паёк и полчаса.";
            else if(action=="door_isolate")note="Гость размещён отдельно. Для общего дела вы встретитесь с ним под присмотром; свободного размещения в доме это не заменяет.";
            if(note!="")JournalSystem.Note(state,note);return note;
        }
        public static void Register(Dictionary<string,object> content)
        {
            if(Definition(content).Count==0)return;
            if(!C.L(content,"endings").Select(D.Map).Any(e=>D.S(e,"id")=="mainline_round"))
                C.L(content,"endings").Add(C.Obj("id","mainline_round","name","Выигранный раунд","title","Выигранный раунд","priority",0,"hidden_conditions",C.Obj()));
        }
        public static void RestoreContent(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!Enabled(state))return;
            C.M(state,"flags")["mainline_world_flow"]=true;
            if(D.B(C.M(state,"flags"),"night_preparation_flow"))C.M(state,"flags")["story_item_flow"]=true;
            if(D.B(C.M(state,"flags"),"story_item_flow")&&!C.M(state,"flags").ContainsKey("story_radio_flow"))C.M(state,"flags")["story_radio_flow"]=true;
            Register(content);
            var campaign=C.M(content,"campaign");
            campaign["arrivals"]=C.L(Definition(content),"arrivals").Select(x=>(object)D.Clone(D.Map(x))).ToList();
            campaign["aftermath"]=new List<object>();campaign["host_arc"]=C.Obj();
            // Legacy branches contain other guests, cult scenes and evacuation endings.
            content["events"]=new List<object>();CampaignSystem.ApplyContent(content);
            // Personal conversations share this chapter's residents and saved progress.
            C.M(state,"flags")["bandits_outside"]=false;
        }
        public static void Begin(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            C.M(state,"flags")["mainline_enabled"]=true;
            state["mainline_state"]=C.Obj("version",1,"stage",D.S(Definition(content),"start"),"completed",new List<object>(),"last_text","", "status","active");
            RestoreContent(state,content);
            state["campaign_state"]=C.Obj();CampaignSystem.Initialize(state,C.M(content,"campaign"));
            foreach(string id in People.Where(id=>id!="viktor"))UpdatePerson(state,id,C.Obj("status","bunker","location","bunker"));
            C.M(state,"flags")["mainline_objective"]=Objective(state,Stage(state,content));
            JournalSystem.Add(state,"mainline_promise","fact","Обещание бункеру","Денис, Михаил, Ольга, Сергей и Раиса остались в бункере. Мы с Верой ищем убежище и должны вернуться.","bunker","promise");
        }
        public static string Problem(Dictionary<string,object> state,string action,Dictionary<string,object> payload=null)
        {
            if(!Enabled(state))return "";
            if(RequiredGuest(state))
            {
                bool authoredHost=D.S(state,"visitor")==""&&D.B(C.M(state,"flags"),"mainline_host_waiting");
                bool hostAction=authoredHost&&(new[]{"mainline_action","mainline_host_defer","wait","sleep","sleep_until","read_book","mainline_work_begin","mainline_work_input"}.Contains(action)||action.StartsWith("story_evolution_",StringComparison.Ordinal));
                // Lev's first-night advice explains how to question the person at the door.
                // Keep these two brief questions usable while that person is waiting.
                bool nightAdvice=action=="conversation_question"&&D.S(payload,"npc")=="lev"
                    &&new[]{"first_night","world"}.Contains(D.S(payload,"topic"))&&D.I(state,"day")==1
                    &&TimeCycleSystem.Phase(state)=="night"&&D.B(C.M(state,"flags"),"lev_guide_admitted")
                    &&C.IsResident(ModernizationSystem.Entity(state,"lev"));
                if(!action.StartsWith("door_",StringComparison.Ordinal)&&!action.StartsWith("story_bolt_",StringComparison.Ordinal)&&action!="clock"&&!hostAction&&!nightAdvice)return "За дверью ждут ответа. Сначала поговорите с гостем.";
            }
            if(D.B(C.M(state,"flags"),"mainline_operation_active")&&!new[]{"mainline_action","clock"}.Contains(action)&&!action.StartsWith("mainline_work_",StringComparison.Ordinal))
                return "Мы на пути к бункеру. Сначала завершите текущий участок операции.";
            if(new[]{"leave","gather_group","finale_begin","finale_step","expedition","expedition_prepare"}.Contains(action))
                return "Сначала вернёмся за людьми из бункера. Подготовка и вылазки отмечены в текущем плане.";
            return "";
        }
        public static string ActionProblem(Dictionary<string,object> state,Dictionary<string,object> stage,Dictionary<string,object> action,string room,Dictionary<string,object> content,bool radioPreparation=true,bool recordPreparation=true,bool temperaturePreparation=true,bool ratsPreparation=true,bool windowPreparation=true,bool neighborPreparation=true,bool peepholePreparation=true,bool boltPreparation=true,bool energyPreparation=true)
        {
            int day=D.I(state,"day"),minute=D.I(state,"minute"),now=C.Now(state);bool story=StoryProgressionSystem.Enabled(state);
            if(D.S(action,"room",D.S(stage,"room"))!=room)return "Подойдите к месту, указанному в плане.";
            if(story){string phaseProblem=StoryProgressionSystem.RequirementProblem(state,stage,action);if(phaseProblem!="")return phaseProblem;}
            if(day<D.I(stage,"day_min",1))return "Это дело станет доступно в день "+D.I(stage,"day_min")+".";
            bool renewedRescue=D.I(C.M(state,"flags"),"mainline_rescue_appointment_at")>0&&new[]{"sign_rescue_contract","begin_rescue"}.Contains(D.S(action,"id"));
            if(!story&&renewedRescue&&now<RescueAppointment(state))return "Новая встреча для согласования спасения ещё не наступила. Дождитесь 22:00 указанного дня.";
            if(!renewedRescue&&action.ContainsKey("at_day")&&day<D.I(action,"at_day"))return "До этого события ещё нужно дождаться назначенного дня.";
            if(!story&&!renewedRescue&&action.ContainsKey("at_minute")&&minute<D.I(action,"at_minute"))return "Назначенное время ещё не наступило.";
            if(!story&&new[]{"host_first","pharmacy_hint"}.Contains(D.S(stage,"id"))&&minute>=420&&minute<1200)return "У входной двери встречаемся после 20:00.";
            if(D.S(action,"operation")!="contact_guest"&&D.B(C.M(state,"flags"),"mainline_world_flow")&&D.S(stage,"id")=="early_facts")
            {
                var clues=C.M(state,"flags");
                if(!D.B(clues,"mainline_clue_lev"))return "Подойдите ко Льву и уточните дату метеопамятки.";
                if(!D.B(clues,"mainline_clue_nina"))return "Подойдите к Нине и уточните число эвакуированных.";
                if(!D.B(clues,"mainline_clues_compared"))return "В лазарете откройте записи и сопоставьте два уточнения.";
            }
            foreach(var flag in C.L(stage,"requires").Concat(C.L(action,"requires")))if(!D.B(C.M(state,"flags"),Convert.ToString(flag)))return "Сначала подготовьте и проверьте: "+Convert.ToString(flag)+".";
            if(D.S(action,"operation")!="contact_guest")foreach(var raw in C.L(stage,"residents").Concat(C.L(action,"residents")))
            {
                string id=Convert.ToString(raw);var npc=ModernizationSystem.Entity(state,id);
                if(!Participant(state,id))return D.S(npc,"status")=="refused"?"Помощь участника пока не согласована. Возобновите переговоры у двери через план.":!D.B(C.M(state,"flags"),"visitor_identified_"+id)&&D.S(npc,"status")=="outside"?"Сначала дождитесь встречи с участниками этого дела и договоритесь о помощи.":"Нужен свободный участник: "+D.S(npc,"name",id)+".";
            }
            bool outdoors=D.B(stage,"outdoors",D.S(stage,"room")=="map")||D.B(action,"outdoors")||D.S(action,"operation")=="begin";
            if(!story&&D.B(stage,"night_only")&&minute>=480&&minute<1200)return outdoors?"Прямой солнечный свет обжигает. Выходим после заката.":"Это дело назначено на ночную смену. Дождитесь участников после заката.";
            int arrivalMinute=TargetTime(state,action)%1440;
            if(!story&&D.B(stage,"night_only")&&arrivalMinute>=480&&arrivalMinute<1200)return outdoors?"До рассвета не успеем. Дождёмся следующего заката.":"До начала утра встречу не закончим. Перенесите её на следующую ночную смену.";
            foreach(var pair in C.M(action,"cost"))if(D.F(C.M(state,"resources"),pair.Key)<Convert.ToDouble(pair.Value))return "Не хватает припасов: "+pair.Key+".";
            if(story&&energyPreparation&&D.F(C.M(state,"flags"),"energy")<StoryProgressionSystem.WorkEnergy(D.S(stage,"id"),D.S(action,"id")))return "Сил на завершение этого дела не осталось. Подготовка бесплатна; отдохните через переход в плане, затем подтвердите результат.";
            string operation=D.S(action,"operation");int deadline=D.I(C.M(state,"flags"),"mainline_trial_deadline");
            if(!story&&operation=="trial_deliver"&&(deadline==0||TargetTime(state,action)>deadline))return "Срок передачи листа прошёл. Согласуйте новый срок; фонарь ещё не заработан.";
            if(D.B(action,"after_deadline")&&(story||deadline==0||now<=deadline))return story?"Договор действует до выполнения. Повторно согласовывать его не нужно.":"Срок ещё действует. Лист можно принести вовремя.";
            if(!story&&operation=="begin"&&(minute<1200&&minute>=480))return "Операция проходит только ночью.";
            if(operation=="begin"&&C.L(state,"tasks").Count>0)return "Сначала дождитесь окончания поручений и соберите участников.";
            if(story&&operation=="begin"&&D.S(action,"id")=="begin_rescue"){string reserve=StoryProgressionSystem.RescueProblem(state,content);if(reserve!="")return reserve;}
            if(!story&&operation=="begin"&&D.S(action,"id")=="begin_rescue"&&D.I(C.M(state,"flags"),"mainline_return_deadline")>0&&now+RescueJourneyMinutes>D.I(C.M(state,"flags"),"mainline_return_deadline"))return "До двух часов уже не успеваем: на путь и спасение нужно 3 часа 48 минут. У часов дождитесь новой ночной встречи, затем заново согласуйте срок у двери.";
            if(!story&&operation=="return"&&D.I(C.M(state,"flags"),"mainline_return_deadline")>0&&TargetTime(state,action)>D.I(C.M(state,"flags"),"mainline_return_deadline"))return "До двух часов уже не успеваем. Вернитесь к сохранению перед выходом.";
            if(!story&&(action.ContainsKey("set_day")||action.ContainsKey("set_minute")))if(TargetTime(state,action)<now)return "Назначенный момент уже прошёл. Вернитесь к подготовке операции.";
            if(radioPreparation){string radioProblem=StoryRadioSystem.Problem(state,D.S(stage,"id"),D.S(action,"id"));if(radioProblem!="")return radioProblem;}
            string hatchProblem=StoryHatchSystem.MainlineProblem(state,D.S(stage,"id"));if(hatchProblem!="")return hatchProblem;
            if(boltPreparation){string boltProblem=StoryBoltSystem.MainlineProblem(state,content,D.S(stage,"id"));if(boltProblem!="")return boltProblem;}
            string prayerProblem=StoryPrayerSystem.MainlineProblem(state,D.S(stage,"id"));if(prayerProblem!="")return prayerProblem;
            if(peepholePreparation){string peepholeProblem=StoryPeepholeSystem.MainlineProblem(state,content,stage,action,room);if(peepholeProblem!="")return peepholeProblem;}
            if(neighborPreparation){string neighborProblem=StoryNeighborSystem.MainlineProblem(state,content,D.S(stage,"id"));if(neighborProblem!="")return neighborProblem;}
            if(windowPreparation){string windowProblem=StoryWindowSystem.MainlineProblem(state,content,D.S(stage,"id"));if(windowProblem!="")return windowProblem;}
            string itemProblem=StoryItemSystem.Problem(state,D.S(stage,"id"),D.S(action,"id"));if(itemProblem!="")return itemProblem;
            if(StoryRecordPlayerSystem.Enabled(state)&&D.S(stage,"id")=="denis_recording")return recordPreparation?StoryRecordPlayerSystem.Problem(state,D.S(stage,"id"),D.S(action,"id")):"";
            if(ratsPreparation){string ratsProblem=StoryRatsSystem.MainlineProblem(state,D.S(stage,"id"));if(ratsProblem!="")return ratsProblem;}
            if(temperaturePreparation){string temperatureProblem=StoryTemperatureSystem.MainlineProblem(state,D.S(stage,"id"));if(temperatureProblem!="")return temperatureProblem;}
            return MainlineWorkSystem.Problem(state,D.S(stage,"id"),D.S(action,"id"));
        }
        internal static int TargetTime(Dictionary<string,object> state,Dictionary<string,object> action)
        {
            if(StoryProgressionSystem.Enabled(state))return C.Now(state);
            if(action.ContainsKey("set_day")||action.ContainsKey("set_minute"))
            {
                int scheduled=(D.I(action,"set_day",D.I(state,"day"))-1)*1440+D.I(action,"set_minute",D.I(state,"minute"));
                if(D.S(action,"id")=="begin_rescue"&&D.S(action,"operation")=="begin")return Math.Max(C.Now(state),RescueAppointment(state));
                // The agreed deadline stays fixed; only the actual journey follows a late start.
                if(D.B(C.M(state,"flags"),"mainline_operation_active")&&D.B(C.M(state,"flags"),"mainline_rescue_started"))scheduled+=RescueAppointment(state)-OriginalRescueDeparture+D.I(C.M(state,"flags"),"mainline_rescue_lateness");
                return scheduled;
            }
            return C.Now(state)+D.I(action,"duration");
        }
        internal static void Apply(Dictionary<string,object> state,Dictionary<string,object> content,Dictionary<string,object> stage,Dictionary<string,object> action,bool stockReserved=false)
        {
            var flags=C.M(state,"flags");string operation=D.S(action,"operation");
            if(!stockReserved)foreach(var pair in C.M(action,"cost"))C.Add(C.M(state,"resources"),pair.Key,-Convert.ToDouble(pair.Value),0,100000);
            foreach(var pair in C.M(action,"reward"))C.Add(C.M(state,"resources"),pair.Key,Convert.ToDouble(pair.Value),0,100000);
            foreach(var pair in C.M(action,"flags"))flags[pair.Key]=pair.Value;
            if(operation=="contact_guest")
            {
                string id=D.S(action,"guest");UpdatePerson(state,id,C.Obj("status","outside","location","outside"));flags["mainline_contact_"+id]=true;flags["visitor_identified_"+id]=true;
                JournalSystem.Add(state,"mainline_contact_"+id,"fact","Договорённость о помощи",D.S(action,"result"),"door","cooperation");return;
            }
            if(operation=="trial_begin")flags["mainline_trial_deadline"]=StoryProgressionSystem.Enabled(state)?0:(D.I(state,"day")-1+(D.I(state,"minute")>=1260?1:0))*1440+1260;
            if(operation=="trial_deliver")flags["mainline_lantern_received"]=true;
            if(operation=="contract")
            {
                int meeting=StoryProgressionSystem.Enabled(state)?C.Now(state):RescueAppointment(state),returnDay=meeting/1440+2;
                flags["mainline_return_deadline"]=StoryProgressionSystem.Enabled(state)?0:meeting+240;flags["mainline_protection_until"]=(returnDay-1)*1440+1200;flags["mainline_pavel_protection_until"]=(returnDay-1)*1440+1200;
                flags["mainline_rescue_contract_return_day"]=returnDay;flags["mainline_rescue_contract_protection_day"]=returnDay;
            }
            if(operation=="begin")
            {
                flags["mainline_operation_active"]=true;
                if(D.S(action,"id")=="begin_rescue")
                {
                    flags["mainline_rescue_lateness"]=StoryProgressionSystem.Enabled(state)?0:Math.Max(0,C.Now(state)-RescueAppointment(state));
                    flags["mainline_rescue_departure_day"]=D.I(state,"day");flags["mainline_rescue_departure_minute"]=D.I(state,"minute");
                }
            }
            if(operation=="return")
            {
                if(StoryProgressionSystem.Enabled(state)){state["day"]=D.I(flags,"mainline_rescue_departure_day",D.I(state,"day"))+1;state["minute"]=60;flags["cycle_phase"]="night";EventSystem.Weather(state,content);}
                flags["mainline_operation_active"]=false;flags["mainline_rescue_return_day"]=D.I(state,"day");flags["mainline_rescue_return_minute"]=D.I(state,"minute");flags["mainline_rescue_return_at"]=C.Now(state);
            }
            foreach(var pair in C.M(action,"npcs"))UpdatePerson(state,pair.Key,D.Map(pair.Value));
            foreach(var pair in C.M(action,"player"))
            {string key=pair.Key.Replace("_delta","");C.Add(C.M(state,"player"),key,Convert.ToDouble(pair.Value),0,100);}
            var progress=C.M(state,"mainline_state");string keyId=D.S(stage,"id")+":"+D.S(action,"id");
            if(DoorHostStage(D.S(stage,"id")))flags["mainline_host_waiting"]=false;
            string result=ResultText(state,action);
            C.L(progress,"completed").Add(keyId);progress["last_text"]=result;progress["stage"]=D.S(action,"next")==""?D.S(stage,"id"):D.S(action,"next");
            flags["mainline_objective"]=Objective(state,Stage(state,content));
            JournalSystem.Add(state,"mainline_"+keyId,"fact",D.S(stage,"title"),result,D.S(stage,"room"),"mainline");
            if(D.B(action,"finish"))
            {progress["status"]="completed";state["ending"]="mainline_round";state["ending_title"]="Выигранный раунд";state["ending_text"]=D.S(action,"result");}
            flags["mainline_host_deferred"]=false;flags["mainline_host_waiting"]=WorldHost(state,Stage(state,content));
        }
        internal static string ResultText(Dictionary<string,object> state,Dictionary<string,object> action)
        {
            string text=StoryRecordPlayerSystem.ResultText(state,D.S(action,"result"));int delay=D.I(C.M(state,"flags"),"mainline_rescue_lateness");
            if(RescueAppointment(state)!=OriginalRescueDeparture)text=text.Replace("четырнадцатого дня",(RescueAppointment(state)/1440+2)+"-го дня");
            if(delay<=0)return text;
            if(D.I(C.M(state,"flags"),"mainline_rescue_return_at")>0)
            {
                int returned=D.I(C.M(state,"flags"),"mainline_rescue_return_minute");
                text=text.Replace("01:48",(returned/60).ToString("00")+":"+(returned%60).ToString("00"));
            }
            string time=(D.I(state,"minute")/60).ToString("00")+":"+(D.I(state,"minute")%60).ToString("00");
            if(D.S(action,"id")=="begin_rescue")return text.Replace("22:00",time);
            if(D.S(action,"id")=="reach_bunker")return text.Replace("23:00",time).Replace("до конца форы остаются три часа","до конца форы остаётся "+(D.I(C.M(state,"flags"),"mainline_return_deadline")-C.Now(state))+" минут");
            if(D.S(action,"operation")=="return")return text.Replace("01:48",time).Replace("двенадцать минут",(D.I(C.M(state,"flags"),"mainline_return_deadline")-C.Now(state))+" минут");
            return text;
        }
        internal static void Tick(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!Enabled(state)||D.S(state,"ending")!="")return;
            var f=C.M(state,"flags");int day=D.I(state,"day"),minute=D.I(state,"minute");
            if(!StoryProgressionSystem.Enabled(state)&&!OpeningSystem.Active(state)&&day>=2&&day<=5&&minute>=1200)
            {
                bool awaitingContact=!D.B(f,"mainline_bunker_windows"),awaitingRoute=!D.B(f,"mainline_upper_route_available");string key="mainline_delay_"+day;
                if((awaitingContact||awaitingRoute&&day>=3)&&!D.B(f,key))
                {
                    f[key]=true;f["mainline_delay_days"]=D.I(f,"mainline_delay_days")+1;
                    var denis=ModernizationSystem.Entity(state,"denis");if(denis.Count>0)denis["health"]=Math.Max(25,D.F(denis,"health",65)-3);
                    C.Add(C.Npc(state,"vera"),"trust",-3);if(TimeCycleSystem.Enabled(state))f["next_energy_penalty"]=Math.Min(6,D.F(f,"next_energy_penalty")+1);
                    string text=awaitingContact?"Назначенное окно связи прошло без ответа. Денис бережёт воду, но слабеет; Вера всё меньше доверяет обещанию. Тревожная ночь уменьшит силы следующего утра.":"Ещё одна ночь прошла без проверки обратной дороги. Денис слабеет в бункере; доверие Веры уменьшается. Тревога отнимет силы следующего утра.";
                    JournalSystem.Add(state,key,"fact","Цена промедления",text,"bunker","delay");
                }
            }
            var stage=Stage(state,content);f["mainline_host_waiting"]=WorldHost(state,stage);f["mainline_objective"]=Objective(state,stage);
            // Reaching the final appointment exposes the knock; only the player's door answer finishes it.
        }
        internal static void UpdatePerson(Dictionary<string,object> state,string id,Dictionary<string,object> patch)
        {
            var person=ModernizationSystem.Entity(state,id);
            if(person.Count==0&&People.Contains(id))
            {
                string[] names={"Денис","Михаил Савин","Ольга Ершова","Сергей Никитин","Раиса Котова","Виктор Руднев"};
                person=C.Obj("id",id,"entity_id",id,"character_id",id,"name",names[Array.IndexOf(People,id)],"role",id=="denis"?"Друг из бункера":"Выживший из бункера","origin","survivor","status","outside","location","outside","current_task","","health",65d,"fatigue",30d,"trust",40d,"hunger",25d,"skills",C.Obj("repair",2d,"medicine",2d,"observation",2d));
                C.M(state,"entities")[id]=person;
            }
            if(person.Count==0)return;
            foreach(var pair in patch)
                if(pair.Key.EndsWith("_delta",StringComparison.Ordinal)&&C.Number(pair.Value))C.Add(person,pair.Key.Substring(0,pair.Key.Length-6),Convert.ToDouble(pair.Value),0,100);
                else person[pair.Key]=pair.Value;
            if(new[]{"away","dead","outside","refused","isolated"}.Contains(D.S(person,"status")))
            {C.L(state,"tasks").RemoveAll(t=>D.S(D.Map(t),"npc")==id||D.S(D.Map(t),"target")==id);person["current_task"]="";}
        }
        public static bool AuthorizesAway(Dictionary<string,object> state,Dictionary<string,object> content,string entityId)
        {
            if(!Enabled(state)||!Validate(state,content))return false;
            var npc=ModernizationSystem.Entity(state,entityId);
            if(D.S(npc,"status")!="away"||D.S(npc,"current_task")!="")return false;
            var progress=C.M(state,"mainline_state");var completed=C.L(progress,"completed");if(completed.Count==0)return false;
            var authored=C.L(Definition(content),"stages").Select(D.Map).SelectMany(stage=>C.L(stage,"actions").Select(raw=>new{Key=D.S(stage,"id")+":"+D.S(D.Map(raw),"id"),Stage=D.S(stage,"id"),Action=D.Map(raw)})).ToList();
            var last=authored.FirstOrDefault(a=>a.Key==Convert.ToString(completed[completed.Count-1]));
            if(last==null||D.S(progress,"stage")!=(D.S(last.Action,"next")==""?last.Stage:D.S(last.Action,"next")))return false;
            // Only the latest applied status patch for this exact entity can authorize
            // an away state. A historical departure cannot override a later return/death.
            foreach(var raw in completed.AsEnumerable().Reverse())
            {
                var applied=authored.FirstOrDefault(a=>a.Key==Convert.ToString(raw));if(applied==null)return false;
                var patch=D.Map(D.Get(D.Map(D.Get(applied.Action,"npcs")),entityId));if(!patch.ContainsKey("status"))continue;
                if(D.S(patch,"status")!="away")return false;
                var effects=D.Map(D.Get(applied.Action,"flags"));if(effects.Count==0||effects.Any(p=>!Equals(D.Get(C.M(state,"flags"),p.Key),p.Value)))return false;
                // GameModel.NormalizeNpcPlacements uses pharmacy for away actors;
                // the immediate authored route location is also valid before that tick.
                string location=D.S(npc,"location"),route=D.S(patch,"location");return route!=""&&(location==route||location=="pharmacy");
            }
            return false;
        }
        public static bool Validate(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!Enabled(state))return !state.ContainsKey("mainline_state");
            var progress=C.M(state,"mainline_state");if(D.I(progress,"version")!=1||!(D.Get(progress,"completed") is List<object>)||!(D.Get(progress,"last_text") is string)||!new[]{"active","completed"}.Contains(D.S(progress,"status")))return false;
            var stages=C.L(Definition(content),"stages").Select(D.Map).ToList();
            if(!stages.Any(s=>D.S(s,"id")==D.S(progress,"stage")))return false;
            var keys=new HashSet<string>(stages.SelectMany(s=>C.L(s,"actions").Select(a=>D.S(s,"id")+":"+D.S(D.Map(a),"id"))));
            if(C.L(progress,"completed").Any(k=>!(k is string)||!keys.Contains((string)k)))return false;
            return D.S(progress,"status")!="completed"||D.S(state,"ending")=="mainline_round";
        }
    }
}
