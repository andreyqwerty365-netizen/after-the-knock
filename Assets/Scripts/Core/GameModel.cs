using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AfterTheKnock
{
    public sealed partial class GameModel
    {
        public Dictionary<string,object> State { get; private set; }=new Dictionary<string,object>();
        public Dictionary<string,object> Content { get; private set; }
        public event Action Changed;
        readonly string saveDirectory;
        readonly Dictionary<string,object> initialContent;
        internal const string LegacyArrivalText="Усадьба найдена. Вера рядом. Генератор дёргается; до вечера он может не дотянуть.";
        string CollectionPath { get { return Path.Combine(saveDirectory,"endings.collection.json"); } }
        static readonly Dictionary<string,int> ActionMinutes=new Dictionary<string,int>{{"clock",5},{"window",30},{"radio",30},{"thermometer",20},{"rats",30},{"repair",120},{"assign",5},{"ration",5},{"talk",25},{"door_question",20},{"door_admit",10},{"door_refuse",5},{"door_supply",10},{"door_isolate",20},{"expedition",5},{"mirror",10},{"music",20},{"door_peek",10},{"neighbor",30},{"neighbor_signal",20}};

        public GameModel(Dictionary<string,object> content,string saveDirectory)
        {
            initialContent=content==null?C.Obj():D.Clone(content);Content=D.Clone(initialContent);this.saveDirectory=string.IsNullOrWhiteSpace(saveDirectory)?"Saves":saveDirectory;
        }
        public void NewGame()
        {
            Content=D.Clone(initialContent);
            var collection=SaveStore.Collection(CollectionPath);SaveStore.Merge(collection,C.L(State,"collection"));var npcs=C.Obj();
            foreach(string id in SaveStore.Npcs)
            {
                var template=C.L(Content,"npcs").Select(D.Map).FirstOrDefault(x=>D.S(x,"id")==id);var npc=template==null?C.Obj("id",id,"name",id,"role","Посетитель","skills",C.Obj("repair",2,"medicine",2,"observation",2)):D.Clone(template);
                npc["status"]=id=="vera"?"resident":"outside";npc["current_task"]="";npc["location"]=id=="vera"?"bedroom":"outside";
                foreach(string key in new[]{"health","fatigue","trust","hunger"})if(!npc.ContainsKey(key))npc[key]=key=="health"?90d:key=="trust"?65d:15d;npcs[id]=npc;
            }
            var resources=C.Obj();double[] defaults={18,22,4,10,8,3};for(int i=0;i<SaveStore.Resources.Length;i++){string key=SaveStore.Resources[i];resources[key]=D.F(C.M(C.M(Content,"resources"),key),"initial",defaults[i]);}
            State=C.Obj("day",1,"minute",480,"resources",resources,"npcs",npcs,"flags",C.Obj(),"journal",new List<object>(),"tasks",new List<object>(),"pending_event",C.Obj(),"visitor","","generator",68d,"sanity",80d,"ending","","ending_reason","","collection",collection,"log",new List<object>(),"ration","economy","player",C.Obj("health",100d,"fatigue",20d),"weather",C.Obj());
            EventSystem.Weather(State,Content);ExteriorSystem.Initialize(State,Content);if(CampaignEnabled)CampaignSystem.Initialize(State,Campaign);HorrorSystem.Initialize(State,Content);DevelopmentSystem.Initialize(State,Content);ModernizationSystem.Initialize(State,Content);InteractionSystem.Initialize(State);PresentationTransitionActive=false;LastSceneResult=C.Obj();JournalSystem.Note(State,LegacyArrivalText);Notify();
        }
        ActionResult PerformAction(string action,Dictionary<string,object> payload=null)
        {
            payload=payload??C.Obj();if(State.Count==0)return Error("Сначала начните игру.");
            string mainlineProblem=MainlineSystem.Problem(State,action,payload);if(mainlineProblem!="")return Error(mainlineProblem);
            string openingProblem=OpeningSystem.Problem(State,action,payload);if(openingProblem!="")return Error(openingProblem);
            string roomProblem=RoomActivitySystem.Problem(action,payload);if(roomProblem!="")return Error(roomProblem);
            if(action.StartsWith("interaction_",StringComparison.Ordinal))return PerformInteraction(action,payload);if(action.StartsWith("finale_",StringComparison.Ordinal))return PerformFinale(action,payload);
            if(D.S(State,"ending")!="")return Error("История завершена. Можно начать новое прохождение.");
            if(C.M(State,"pending_event").Count>0&&action!="choice")return Error("Сначала решите текущую ситуацию.");
            if(action=="rats"){string ratsTimeProblem=StoryRatsSystem.TimeProblem(State,Content);if(ratsTimeProblem!="")return Error(ratsTimeProblem);}
            var hatchAction=PerformStoryHatch(action,payload);if(hatchAction!=null)return hatchAction;
            var pumpAction=PerformStoryPump(action,payload);if(pumpAction!=null)return pumpAction;
            var waterAction=PerformStoryWater(action,payload);if(waterAction!=null)return waterAction;
            var boltAction=PerformStoryBolt(action,payload);if(boltAction!=null)return boltAction;
            var prayerAction=PerformStoryPrayer(action,payload);if(prayerAction!=null)return prayerAction;
            var neighborAction=PerformStoryNeighbor(action,payload);if(neighborAction!=null)return neighborAction;
            var ratsAction=PerformStoryRats(action,payload);if(ratsAction!=null)return ratsAction;
            var mirrorAction=PerformStoryMirror(action,payload);if(mirrorAction!=null)return mirrorAction;
            var temperatureAction=PerformStoryTemperature(action,payload);if(temperatureAction!=null)return temperatureAction;
            var breakerAction=PerformMainBreaker(action,payload);if(breakerAction!=null)return breakerAction;
            var cisternAction=PerformCisternInspection(action,payload);if(cisternAction!=null)return cisternAction;
            var fuelAction=PerformFuelInspection(action,payload);if(fuelAction!=null)return fuelAction;
            var mapAction=PerformMapInspection(action,payload);if(mapAction!=null)return mapAction;
            var storyRecordAction=PerformStoryRecordPlayer(action,payload);if(storyRecordAction!=null)return storyRecordAction;
            var recordAction=PerformRecordPlayer(action,payload);if(recordAction!=null)return recordAction;
            var storyItemAction=PerformStoryItem(action,payload);if(storyItemAction!=null)return storyItemAction;
            var storyRadioAction=PerformStoryRadio(action,payload);if(storyRadioAction!=null)return storyRadioAction;
            var nightPreparationAction=PerformNightPreparation(action,payload);if(nightPreparationAction!=null)return nightPreparationAction;
            var transferAction=PerformFuelTransfer(action,payload);if(transferAction!=null)return transferAction;
            var rationCrateAction=PerformRationCrate(action,payload);if(rationCrateAction!=null)return rationCrateAction;
            var storyAlarmAction=PerformStoryAlarm(action,payload);if(storyAlarmAction!=null)return storyAlarmAction;
            var alarmAction=PerformAlarmClock(action,payload);if(alarmAction!=null)return alarmAction;
            var medicineCabinetAction=PerformMedicineCabinet(action,payload);if(medicineCabinetAction!=null)return medicineCabinetAction;
            var storyAction=PerformStoryEvolution(action,payload);if(storyAction!=null)return storyAction;
            var houseAction=PerformHouseMemory(action,payload);if(houseAction!=null)return houseAction;
            var supplyTripAction=PerformSupplyTrip(action,payload);if(supplyTripAction!=null)return supplyTripAction;
            var mainlineAction=PerformMainline(action,payload);if(mainlineAction!=null)return mainlineAction;
            var phaseAction=PerformTimeCycle(action,payload);if(phaseAction!=null)return phaseAction;
            var openingAction=PerformOpening(action,payload);if(openingAction!=null)return openingAction;
            var modernAction=PerformModernization(action,payload);if(modernAction!=null)return modernAction;
            if(new[]{"tutorial_start","generator_sequence","power_route","patrol_check","risky_test"}.Contains(action))
            {
                string problem=FirstDaysSystem.Problem(State,action,payload);if(problem!="")return Error(problem);
                if(action=="generator_sequence"&&FirstDaysSystem.GeneratorRunning(State))
                {
                    var flags=C.M(State,"flags");string route=D.S(payload,"route");bool hadRoute=flags.ContainsKey("power_route");object previousRoute=D.Get(flags,"power_route");
                    if(route!="")flags["power_route"]=route;var repaired=Perform("repair");
                    if(!repaired.Ok&&route!=""){if(hadRoute)flags["power_route"]=previousRoute;else flags.Remove("power_route");}return repaired;
                }
                string result=FirstDaysSystem.Apply(State,action,payload);if(action=="generator_sequence"){string consequence=StoryToolboxSystem.AfterCommit(State);if(consequence!="")result+="\n\n"+consequence;}if(action!="tutorial_start")Advance(action=="risky_test"?10:5,false,false);
                LastSceneResult=C.Obj("title","Дела в доме","text",result);return Success(result);
            }
            if(action=="choice")
            {
                var pending=C.M(State,"pending_event");object value=D.Get(payload,"index");if(pending.Count==0||!Integer(value)||Convert.ToInt32(value)<0||Convert.ToInt32(value)>=C.L(pending,"choices").Count)return Error("Недопустимый выбор.");
                int index=Convert.ToInt32(value);var option=D.Map(C.L(pending,"choices")[index]);
                if(C.L(option,"requires").Any(key=>!D.B(C.M(State,"flags"),Convert.ToString(key))))return Error("Сначала проверьте это правило дома: прислушайтесь и найдите источник звука.");
                if(!EventSystem.Affordable(State,option))return Error("Для этого решения не хватает ресурсов.");
                var chosen=D.Map(C.L(pending,"choices")[index]);int time=D.I(chosen,"time_cost",20);LastSceneResult=C.Obj("title",D.S(pending,"title"),"text",D.S(chosen,"result","Решение принято."),"artwork",D.S(pending,"artwork"));EventSystem.Resolve(State,Content,index);Advance(Math.Max(0,time),false,false);return Success(D.S(LastSceneResult,"text"));
            }
            if(new[]{"inspect_clue","compare_evidence","confront","room_action","basement_unlock"}.Contains(action))
            {
                string problem=DevelopmentSystem.Problem(State,Content,action,payload);if(problem!="")return Error(problem);
                string result=DevelopmentSystem.Apply(State,Content,action,payload);FirstDaysSystem.Record(State,action,payload);Advance(action=="confront"?15:action=="compare_evidence"?5:8,false,false);LastSceneResult=C.Obj("title","Проверка свидетельств","text",result);return Success(result);
            }
            if(action=="listen"||action=="countermeasure"||action=="ward")
            {
                string problem=HorrorSystem.Problem(State,Content,action,payload);if(problem!="")return Error(problem);
                string result=HorrorSystem.Apply(State,Content,action,payload);int horrorMinutes=action=="listen"?3:action=="ward"?15:5;
                Advance(horrorMinutes,false,false);LastSceneResult=C.Obj("title",action=="listen"?"То, что вы услышали":"Дом ответил","text",result);JournalSystem.Note(State,result);return Success(result);
            }
            var campaignAction=PerformCampaign(action,payload);if(campaignAction!=null)return campaignAction;
            if(action=="take_watch")
            {
                string problem=TaskSystem.TakeWatch(State);if(problem!="")return Error(problem);
                RoomPlacementSystem.Normalize(State,Content);return Success("Беру эту смену сам. Если понадобится отдых — сначала договорюсь о замене.");
            }
            if(action=="cancel_task")
            {
                string problem=TaskSystem.Cancel(State,D.S(payload,"npc"));if(problem!="")return Error(problem);
                FirstDaysSystem.Record(State,action,payload);RoomPlacementSystem.Normalize(State,Content);return Success("Поручение отменено.");
            }
            if(action=="wait"||action=="sleep")
            {
                object value=D.Get(payload,action=="wait"?"minutes":"hours",action=="wait"?30:8);int maximum=action=="wait"?360:12;
                if(!Integer(value)||Convert.ToInt32(value)<1||Convert.ToInt32(value)>maximum)return Error("Укажите допустимое время: ожидание 1–360 минут, сон 1–12 часов.");
                bool sleep=action=="sleep";if(sleep){C.M(State,"flags")["slept"]=true;JournalSystem.Note(State,"Вы легли спать. Дом продолжает жить без вас.");}
                FirstDaysSystem.Record(State,action,payload);Advance(Convert.ToInt32(value)*(sleep?60:1),sleep,!sleep);return Success(sleep&&OpeningSystem.HoldFirstVisitor(State)?"Отдых прервал стук.":sleep?"Вы проснулись.":"Время прошло.");
            }
            if(action=="leave")return Leave(payload);if(!ActionMinutes.ContainsKey(action))return Error("Неизвестное действие.");int duration=ActionDuration(action),actionStarted=C.Now(State);string pacingProblem=PacingSystem.Problem(State,Content,action,duration);if(pacingProblem!="")return Error(pacingProblem);string npcId=D.S(payload,"npc");bool repair=false;string message="Действие выполнено.";
            switch(action)
            {
                case "assign":case "expedition":
                    string task=action=="expedition"?"expedition":D.S(payload,"task");if(task=="expedition"&&!EventSystem.SafeWeather(State))return Error("Вылазка под опасные осадки невозможна.");
                    string problem=TaskSystem.Assign(State,Content,npcId,task,D.S(payload,"target"),D.S(payload,"room"));if(problem!="")return Error(problem);break;
                case "ration":
                    string mode=D.S(payload,"mode");if(!new[]{"full","economy","minimum"}.Contains(mode))return Error("Неизвестный режим пайков.");State["ration"]=mode;JournalSystem.Note(State,"Режим пайков изменён. Это влияет на силы и раздражение людей.");break;
                case "repair":
                    var costs=C.Obj("materials",2,"fuel",1);if(!TaskSystem.Affordable(State,costs))return Error("Нужны два материала и одно топливо.");TaskSystem.Spend(State,costs);repair=true;break;
                case "talk":
                    if(!C.IsResident(ModernizationSystem.Entity(State,npcId))||TaskSystem.Busy(State,npcId))return Error("Сейчас поговорить с этим человеком нельзя.");
                    if(CampaignEnabled){FirstDaysSystem.Record(State,action,payload);return PersonalConversation(npcId);}
                    var speaker=ModernizationSystem.Entity(State,npcId);var lines=C.L(speaker,"dialogue").Select(D.Map).ToList();int index=D.I(speaker,"dialogue_index");var dialogue=lines.Count==0?null:lines[index%lines.Count];if(dialogue!=null){speaker["dialogue_index"]=(index+1)%lines.Count;speaker["current_dialogue"]=D.Clone(dialogue);}
                    JournalSystem.Add(State,"talk_"+npcId,"rumor",D.S(speaker,"name"),dialogue==null?"В доме пока тихо.":D.S(dialogue,"text"),dialogue==null?"":D.S(dialogue,"topic"),dialogue==null?"":D.S(dialogue,"claim"));
                    if(npcId=="vera"&&D.B(C.M(State,"flags"),"route_known")){C.M(State,"flags")["group_ready"]=true;C.M(speaker,"flags")["coordinated"]=true;JournalSystem.Note(State,"Вера согласовала уход с жильцами: дождаться просвета, идти вместе по настилу.");}break;
                case "door_question":case "door_admit":case "door_refuse":case "door_supply":case "door_isolate":
                    string doorAnswer;string doorProblem=Door(action,payload,out doorAnswer);if(doorProblem!="")return Error(doorProblem);if(doorAnswer!="")message=doorAnswer;if(action!="door_question"&&StoryPeepholeSystem.Enabled(State)){string original=message;message=StoryPeepholeSystem.AfterDecision(State,action,message);if(D.S(LastSceneResult,"text")==original)LastSceneResult["text"]=message;}if(action!="door_question"&&StoryBoltSystem.Enabled(State)){string original=message;message=StoryBoltSystem.AfterDecision(State,action,message);if(D.S(LastSceneResult,"text")==original)LastSceneResult["text"]=message;}break;
                case "door_peek":if(StoryPeepholeSystem.Enabled(State))message=StoryPeepholeSystem.Record(State,Content);else{ExteriorSystem.Observe(State,Content,"door");message=D.S(ExteriorSnapshot("door"),"description");}break;
                case "neighbor":ExteriorSystem.Observe(State,Content,"neighbor");message=StoryNeighborSystem.Enabled(State)?StoryNeighborSystem.Record(State,Content):D.S(ExteriorSnapshot("neighbor"),"description");break;
                case "neighbor_signal":
                    if(StoryNeighborSystem.Enabled(State)&&(rootAction!="interaction_finish"||performDepth<2||D.S(InteractionSystem.Active(State),"kind")!="neighbor_signal"||D.S(InteractionSystem.Active(State),"status")!="completed"||D.I(InteractionSystem.Active(State),"pulse_index")!=3))return Error("Ответ требует настоящего ритма выключателя и отдельного завершения у окна.");
                    string signalProblem=ExteriorSystem.SignalProblem(State,Content);if(signalProblem!="")return Error(signalProblem);message=ExteriorSystem.Signal(State,Content);if(StoryNeighborSystem.Enabled(State))message=StoryNeighborSystem.AfterResponse(State,Content,message);break;
                case "clock":C.M(State,"flags")["clock_seen"]=true;break;
                case "window":case "radio":case "thermometer":case "rats":if(action!="rats"||!StoryRatsSystem.Enabled(State))Observe(action);
                    if(action=="radio")message=OpeningSystem.Active(State)&&D.B(C.M(State,"flags"),"radio_checked")?"Принята местная сводка: нижняя дорога затоплена, ночью ожидается едкий дождь. Сравните сообщение с двором за окном, затем закройте оба окна: во двор и в сторону соседнего дома.":FirstDaysSystem.PowerOn(State)&&D.F(State,"generator")>10&&D.F(C.M(State,"resources"),"fuel")>0
                        ? CampaignEnabled&&D.I(State,"day")<14?"Радио усадьбы: вода спадёт на четырнадцатое утро. Сводка записана в журнале.":"Передача записана в журнале."
                        :"Генератор не подаёт питание. Передачу разобрать не удалось.";
                    break;
                case "mirror":
                    if(StoryMirrorSystem.Enabled(State)&&OpeningSystem.ReflectionReady(State))message=StoryMirrorSystem.Record(State);
                    else if(OpeningSystem.Profile(State)&&!OpeningSystem.ReflectionReady(State))
                    {C.M(State,"flags")["opening_mirror_baseline"]=true;message="На лице дорожная грязь. Свет и движение руки в стекле совпадают. Теперь вы знаете, как выглядит обычное отражение.";JournalSystem.Add(State,"opening_mirror_baseline","observation","Зеркало",message,"reflection","baseline");}
                    else
                    {if(!OpeningSystem.Active(State)||!D.B(C.M(State,"flags"),"opening_reflection_checked"))C.Add(State,"sanity",-2);if(OpeningSystem.Profile(State))C.M(State,"flags")["opening_reflection_checked"]=true;message="Отражённый свет остался на месте и догнал движение спустя один вдох. Вера: «Я тоже видела. Давай накроем. Утром проверим ещё раз».";JournalSystem.Add(State,"mirror_check","observation","Зеркало",message,"reflection","late_light");}break;
                case "music":
                    string musicProblem=RecordPlayerSystem.MusicProblem(State);if(musicProblem!="")return Error(musicProblem);
                    C.Add(State,"sanity",6);JournalSystem.Note(State,"Старая пластинка скрыла шум дождя на несколько минут.");RecordPlayerSystem.Charge(State);break;
            }
            FirstDaysSystem.Record(State,action,payload);Advance(action=="neighbor_signal"?D.I(C.M(C.M(Content,"exterior"),"signal"),"time_cost",duration):duration,false,false);if(repair&&D.S(State,"ending")=="")TaskSystem.Repair(State);if(action=="music"&&StoryRecordPlayerSystem.Enabled(State))message=StoryRecordPlayerSystem.AfterRest(State,C.Now(State)-actionStarted,duration);if(action=="rats"&&StoryRatsSystem.Enabled(State))message=StoryRatsSystem.Record(State);return Success(message);
        }
        public int ActionDuration(string action){if(TimeCycleEnabled&&new[]{"window","neighbor","radio","thermometer","clock","door_peek"}.Contains(action))return 0;if(action=="mirror")return 2;if(HorrorSystem.Enabled(Content)){if(action=="listen")return 3;if(action=="ward")return 15;if(action=="countermeasure")return 5;}return PacingSystem.Duration(Content,action,ActionMinutes.ContainsKey(action)?ActionMinutes[action]:0);}
        ActionResult Leave(Dictionary<string,object> payload)
        {
            if(CampaignEnabled)return LeaveCampaign(D.S(payload,"route"));
            var flags=C.M(State,"flags");var candidate=D.Clone(State);C.M(candidate,"flags")["player_departure"]=true;var ending=C.L(Content,"endings").Select(D.Map).FirstOrDefault(x=>D.S(x,"id")=="evacuation");bool ready=ending!=null&&EventSystem.EndingConditions(candidate,ending);
            if(!ready)return Error("Для ухода нужен проверенный маршрут, связь, исправный генератор, согласие группы и безопасный просвет. Спросите Веру после вылазки.");
            if(D.S(C.Npc(State,"vera"),"status")!="resident"||C.L(State,"tasks").Count>0||C.M(State,"npcs").Values.Select(D.Map).Any(x=>D.S(x,"status")=="away"))return Error("Нужно собрать всех, кто занят или ушёл.");
            flags["player_departure"]=true;State["ending"]="evacuation";JournalSystem.Note(State,"Группа выходит через сухой настил. Впервые вы закрываете дверь снаружи.");UnlockEnding();return Success("Путь найден.");
        }
        public List<Dictionary<string,object>> QuestionOptions()
        {
            string id=D.S(State,"visitor");if(id=="")return new List<Dictionary<string,object>>();var asked=C.L(C.M(C.M(State,"visitor_questions"),id),"asked");
            return NarrativeSystem.DoorTopics(State,id,QuestionsFor(id));
        }
        List<Dictionary<string,object>> QuestionsFor(string id)
        {
            var template=C.L(Content,"npcs").Select(D.Map).FirstOrDefault(n=>D.S(n,"id")==id)??C.Obj();var authored=CampaignEnabled?CampaignQuestions(id):C.L(template,"door_questions").Select(D.Map).ToList();
            var questions=authored.Concat(NarrativeSystem.DoorQuestions(Content,id)).GroupBy(q=>D.S(q,"id")).Select(g=>D.Clone(g.Last())).ToList();
            if(id=="lev"&&questions.Any(q=>D.S(q,"id")=="shelter"))foreach(var q in questions.Where(q=>D.S(q,"id")=="companion"))q["requires_questions"]=new List<object>{"shelter"};
            return questions;
        }
        public Dictionary<string,object> ExteriorSnapshot(string viewId){return D.Clone(ExteriorSystem.Snapshot(State,Content,viewId));}
        string Door(string action,Dictionary<string,object> payload,out string answer)
        {
            answer="";
            string id=D.S(State,"visitor");if(id=="")return "У двери сейчас никого нет.";var npc=C.Npc(State,id);var f=C.M(State,"flags");
            if(id=="host"&&action=="door_isolate")return "Хозяин усадьбы не просит убежища и не примет изоляцию. Он требует открыть дверь.";
            if(CampaignEnabled&&id=="host"&&action=="door_supply")return "Хозяин не пришёл за припасами. Ему нужна открытая дверь.";
            if(action!="door_question"){string peekProblem=StoryPeepholeSystem.DecisionProblem(State,Content,"visitor");if(peekProblem!="")return peekProblem;}
            if(action!="door_question"){string boltProblem=StoryBoltSystem.Problem(State,Content,action);if(boltProblem!="")return boltProblem;}
            if(id=="host"&&action=="door_admit")
            {
                npc["status"]="resident";npc["location"]="bedroom";f["admitted_host"]=true;f["host_admitted"]=true;State["visitor"]="";
                State["ending"]="host_takeover";State["ending_reason"]="intrusion";State["ending_title"]="Хозяин вернулся";
                State["ending_text"]="Дверь закрывается за хозяином. Он снимает пальто и поправляет часы, будто лишь ненадолго отлучался. Ваши голоса становятся частью усадьбы.";
                if(CampaignEnabled)CampaignSystem.Resolve(State,Campaign,id,"admit");JournalSystem.Note(State,"Вы открыли дверь хозяину. Он вернулся в дом, который считал своим.");answer="Хозяин вошёл. Усадьба снова принадлежит ему.";return "";
            }
            if(action=="door_question")
            {
                if(payload.ContainsKey("question"))
                {
                    string questionId=D.S(payload,"question");var question=QuestionsFor(id).FirstOrDefault(q=>D.S(q,"id")==questionId);if(question==null)return "Нет такого вопроса.";
                    var record=C.M(C.M(State,"visitor_questions"),id);var asked=C.L(record,"asked");if(asked.Contains(questionId))return "Этот вопрос вы уже задавали. Сравните ответ с другими сведениями.";
                    if(!NarrativeSystem.DoorQuestionAllowed(State,id,question))return "Пока нет основания задавать этот вопрос.";
                    answer=NarrativeSystem.DoorAnswer(State,id,question,D.S(npc,"question_text","Посетитель отвечает слишком тихо."));asked.Add(questionId);record["last_question"]=questionId;record["last_answer"]=answer;
                    f["visitor_until"]=Math.Max(D.I(f,"visitor_until",C.Now(State)),C.Now(State)+90);
                    JournalSystem.Add(State,"question_"+id+"_"+questionId,"rumor",NarrativeSystem.VisitorName(State,id),answer,D.S(question,"topic"),D.S(question,"claim"));JournalSystem.Note(State,answer);return "";
                }
                if(D.I(f,"door_questions")>=2)return "Посетитель больше не отвечает на вопросы.";f["door_questions"]=D.I(f,"door_questions")+1;
                if(id=="lev"||id=="nina")JournalSystem.FromContent(State,Content,id+"_claim",D.S(npc,"question_text"),D.S(npc,"name"),"rumor");
                else JournalSystem.Add(State,id+"_door_claim","rumor",D.S(npc,"name"),D.S(npc,"question_text","Посетитель молчит."));
                answer=D.S(npc,"question_text","Ответ слишком тихий.");JournalSystem.Note(State,answer);return "";
            }
            if(action=="door_supply")
            {var cost=C.Obj("food",1,"water",1);if(!TaskSystem.Affordable(State,cost))return "Для помощи нужны еда и вода.";TaskSystem.Spend(State,cost);npc["status"]="refused";f["helped_outsider"]=true;f["reputation_helpful"]=true;}
            else if(action=="door_refuse"){npc["status"]="refused";f["refused_"+id]=true;}
            else
            {
                if(ModernizationSystem.AllEntities(State).Count(n=>D.S(n,"character_id")!="host"&&C.IsResident(n))>=(CampaignEnabled?D.I(C.M(Campaign,"rules"),"resident_capacity",8):7))return "Свободных мест больше нет.";
                if(action=="door_isolate"&&RoomPlacementSystem.Enabled(Content)&&ModernizationSystem.AllEntities(State).Count(n=>D.S(n,"status")=="isolated")>=3)return "Все три места изоляции заняты.";
                npc["status"]=action=="door_isolate"?"isolated":"resident";npc["location"]=action=="door_isolate"?"storage":ResidentRoom(id);f["admitted_"+id]=true;
                if(id=="stranger"&&action=="door_admit")f["stranger_admitted"]=true;JournalSystem.Note(State,D.S(npc,"name")+" теперь внутри.");
            }
            if(CampaignEnabled){var decision=CampaignSystem.Resolve(State,Campaign,id,action=="door_supply"?"help":action=="door_refuse"?"refuse":action=="door_isolate"?"isolate":"admit");answer=D.S(decision,"message");}
            string cooperation=MainlineSystem.RecordGuestDecision(State,id,action);ResidenceAgreementSystem.RecordDecision(State,id,action);if(cooperation!="")answer+=(answer==""?"":"\n\n")+cooperation;
            if(id=="lev"&&action=="door_admit"&&OpeningSystem.HoldFirstVisitor(State))
            {
                f["lev_guide_admitted"]=true;f["visitor_identified_lev"]=true;
                var profile=NarrativeSystem.Profile(State,Content,"lev");
                var advice=C.L(profile,"topics").Select(D.Map).FirstOrDefault(t=>D.S(t,"id")=="generator_repair");
                answer=D.S(profile,"greeting")+"\n\n"+(advice==null?"«Двигатель слышно перестал. Сначала осмотри его и отключи рубильник. Если разболталось крепление, понадобится гаечный ключ. Потом подкачай топливо и пробуй стартер. Я пока останусь у двери».":D.S(advice,"reply"));
                f["lev_generator_guidance_heard"]=true;
                NarrativeSystem.RememberGeneratorGuidance(State);
                if(StoryToolboxSystem.Current(State)){StoryToolboxSystem.Begin(State);answer+="\n\n"+StoryToolboxSystem.Guide(State);}
                LastSceneResult=C.Obj("title",D.S(npc,"name"),"text",answer);
                JournalSystem.Add(State,"lev_first_guide","fact",D.S(npc,"name"),answer,"generator","first_night_guidance");
            }
            State["visitor"]="";return "";
        }
        static string ResidentRoom(string id)
        {
            switch(id){case "nina":case "anya":return "infirmary";case "lev":case "tamara":case "ilya":return "kitchen";case "stranger":case "arkady":case "pavel":case "stepan":case "grigory":return "storage";default:return "bedroom";}
        }
        void Observe(string action)
        {
            var weather=C.M(State,"weather");string text=D.S(weather,action,D.S(weather,"description","Показания неполны."));
            string source=action=="window"?"Окно":action=="radio"?"Радио":action=="thermometer"?"Термометр":"Крысы";
            if(action=="thermometer")text="Температура: "+D.F(weather,"temperature",12)+" °C. Датчик окислен; одного показания недостаточно.";
            if(action=="radio")
            {if(FirstDaysSystem.PowerOn(State)&&D.F(State,"generator")>10&&D.F(C.M(State,"resources"),"fuel")>0){C.M(State,"flags")["radio_checked"]=true;if(OpeningSystem.Active(State))text="«Местная сводка. Прямой солнечный свет обжигает. Туман не защищает от ожогов. Выходить после заката, когда туман опускается; двигаться только между укрытиями. Нижняя дорога затоплена. Усадьба у лесной дороги: цистерна, стационарный генератор на раме под лестницей. Ночью ожидается едкий дождь. Закройте оба окна: во двор и в сторону соседнего дома. Повторяем предупреждение: облачность сама по себе безопасного прохода не гарантирует». Затем начинаются помехи.";else if(CampaignEnabled&&D.I(State,"day")<14){C.M(State,"flags")["flood_forecast_received"]=true;string forecast="Сводка: сброс воды назначен на четырнадцатое утро. До спада настил и выход насосной затоплены.";text+="\n"+forecast;JournalSystem.Add(State,"radio_flood_forecast","rumor","Радио усадьбы",forecast,"evacuation","flood_forecast");}}else text="Генератор не подаёт питание. В слабом шуме резервной батареи слышно только: «…сухой проход…»";}
            if(action=="window"&&StoryWindowSystem.Enabled(State))text=StoryWindowSystem.Record(State,Content,text);
            else if(D.S(weather,"id")=="clear")JournalSystem.FromContent(State,Content,"observation_"+action,text,source);
            else JournalSystem.Add(State,action+"_"+D.S(weather,"id"),"observation",source,text,"weather",EventSystem.SafeWeather(State)?"warning_sign":"unsafe");
            JournalSystem.Note(State,text);
            if(action=="window")ExteriorSystem.Observe(State,Content,"window");
            StoryTemperatureSystem.Observe(State,action,text);
            StoryRatsSystem.Observe(State,action,text);
        }
        void Advance(int minutes,bool sleeping,bool interrupt)
        {
            if(StoryProgressionEnabled)return;
            if(TimeCycleEnabled&&!phaseTransition)minutes=Math.Min(minutes,TimeCycleSystem.Remaining(State));
            int startingDay=D.I(State,"day");string startingReturn=D.S(C.M(C.M(State,"modernization"),"returning"),"id");
            for(int i=0;i<minutes;i++)
            {
                if(!TimeCycleEnabled&&OpeningSystem.Active(State)&&D.I(State,"day")==1&&!D.B(C.M(State,"flags"),"opening_prepared")&&D.I(State,"minute")>=1195)break;
                int minute=D.I(State,"minute")+1;if(minute>=1440){minute=0;State["day"]=D.I(State,"day")+1;}State["minute"]=minute;
                if(minute%60==0)TaskSystem.Hourly(State,sleeping,Content);TaskSystem.Finish(State,Content);if(CampaignEnabled)CampaignSystem.OnAdvance(State,Campaign,C.Now(State));ExteriorSystem.Tick(State,Content);bool stop=EventSystem.Tick(State,Content,sleeping);
                HorrorSystem.Tick(State,Content,sleeping);if(!MainlineEnabled){DevelopmentSystem.Tick(State,Content);ReturningSystem.Tick(State,Content);}MorningAftermathSystem.Tick(State);OpeningSystem.Tick(State,Content);NormalizeNpcPlacements(State);RoomPlacementSystem.Normalize(State,Content);
                if(TimeCycleEnabled&&phaseTransition&&minute==480){C.M(State,"flags")["cycle_phase"]="morning";TimeCycleSystem.Morning(State);}
                if(TimeCycleEnabled)TimeCycleSystem.Tick(State,Content);MainlineSystem.Tick(State,Content);
                if(D.S(State,"ending")!=""||(sleeping&&(OpeningSystem.HoldFirstVisitor(State)||MainlineSystem.RequiredGuest(State)))||(stop&&interrupt&&!sleeping))break;
            }
            UnlockEnding();
            if(D.I(State,"day")!=startingDay||D.S(C.M(C.M(State,"modernization"),"returning"),"id")!=startingReturn)AutoSave();
        }
        public string Phase() { if(TimeCycleEnabled)return TimeCycleSystem.Phase(State)=="morning"?"Утро":TimeCycleSystem.Phase(State)=="night"?"Ночь":"Вечер";int minute=D.I(State,"minute",480);if(CampaignEnabled)return minute>=480&&minute<1200?"День":minute>=1200||minute<420?"Ночь":"Рассвет";return minute>=480&&minute<1080?"День":minute>=1080?"Вечер":"Глубокая ночь"; }
        public string ClockText() { int minute=D.I(State,"minute",480);return string.Format("{0:00}:{1:00}",minute/60,minute%60); }
        public bool LastLoadRecovered { get; private set; }
        public bool SaveGame(string path=null)
        {
            if(State.Count==0||PresentationTransitionActive)return false;
            var envelope=C.Obj("schema",SaveStore.Schema,"content_version",D.I(Content,"schema_version",1),"saved_at_utc",DateTime.UtcNow.ToString("o",System.Globalization.CultureInfo.InvariantCulture),"state",State);
            if(!SaveStore.Validate(envelope,Content))return false;
            string target=path??Path.Combine(saveDirectory,"shelter.save.json");bool recovered;SaveStore.ReadValidated(target,Content,out recovered);
            return SaveStore.Write(target,envelope,recovered);
        }
        public bool LoadGame(string path=null)
        {
            bool recovered;var data=SaveStore.ReadValidated(path??Path.Combine(saveDirectory,"shelter.save.json"),Content,out recovered);if(data.Count==0)return false;
            var restored=D.Clone(C.M(data,"state"));RefreshPresentation(restored);RoomPlacementSystem.RestoreStoryPlacements(restored,Content);NormalizeNpcPlacements(restored);ExteriorSystem.Initialize(restored,Content);var collection=SaveStore.Collection(CollectionPath);SaveStore.Merge(collection,C.L(State,"collection"));SaveStore.Merge(collection,C.L(restored,"collection"));restored["collection"]=collection;State=restored;
            TimeCycleSystem.RestoreContent(State,Content);
            MainlineSystem.RestoreContent(State,Content);
            MorningAftermathSystem.NormalizeAdvice(State);
            if(CampaignEnabled)CampaignSystem.Initialize(State,Campaign);HorrorSystem.Initialize(State,Content);DevelopmentSystem.Initialize(State,Content,true);InteractionSystem.Initialize(State);OpeningSystem.RecoverPrematureNight(State);OpeningSystem.RestoreNightPlan(State);
            if(StoryProgressionEnabled){if(StoryProgressionSystem.ResolveCriticalLoss(State,Content))UnlockEnding();HorrorSystem.Tick(State,Content,false);}
            LastSceneResult=C.Obj();LastLoadRecovered=recovered;SaveStore.Write(CollectionPath,C.Obj("schema",SaveStore.Schema,"collection",collection));Notify();return true;
        }
        void RefreshPresentation(Dictionary<string,object> restored)
        {
            foreach(var template in C.L(Content,"npcs").Select(D.Map))
            {
                string id=D.S(template,"id");if(!C.M(restored,"npcs").ContainsKey(id))continue;
                var npc=C.Npc(restored,id);var presentation=D.Clone(template);
                foreach(string key in new[]{"name","role","description","age","gender","door_text","door_identifies","question_text","portrait","dialogue","reactions","questions","door_questions","humor_style","antagonist","pose_lines"})
                {if(presentation.ContainsKey(key))npc[key]=presentation[key];else npc.Remove(key);}
            }
        }
        static void NormalizeNpcPlacements(Dictionary<string,object> state)
        {
            var rooms=new HashSet<string>(new[]{"bedroom","kitchen","infirmary","storage","basement","hub"});
            foreach(var pair in C.M(state,"npcs"))
            {
                var npc=D.Map(pair.Value);string status=D.S(npc,"status"),id=pair.Key;
                if(RoomPlacementSystem.PreserveStoryPlacement(state,npc))continue;
                if(status=="dead"||status=="refused"||status=="outside"){npc["location"]="outside";npc["current_task"]="";continue;}
                if(status=="away"){npc["location"]="pharmacy";continue;}
                if(status!="resident"&&status!="isolated")continue;
                if(!rooms.Contains(D.S(npc,"location")))npc["location"]=status=="isolated"?"storage":ResidentRoom(id);
            }
        }
        void UnlockEnding()
        {
            string id=D.S(State,"ending");
            if(id!=""&&id!="evacuation"&&D.S(FinaleSystem.Progress(State),"status")=="active")C.M(State,"modernization")["finale"]=C.Obj();
            if(id==""||D.S(State,"ending_reason")=="deprivation"||C.L(State,"collection").Select(D.Map).Any(x=>D.S(x,"id")==id))return;
            var names=ModernizationSystem.AllEntities(State).Where(C.IsResident).Select(x=>(object)D.S(x,"name")).ToList();
            C.L(State,"collection").Add(C.Obj("id",id,"day",D.I(State,"day"),"survivors",names));SaveStore.Write(CollectionPath,C.Obj("schema",SaveStore.Schema,"collection",State["collection"]));
        }
        static bool Integer(object value) { return C.Number(value)&&Convert.ToDouble(value)==Math.Floor(Convert.ToDouble(value))&&Convert.ToDouble(value)>=int.MinValue&&Convert.ToDouble(value)<=int.MaxValue; }
        void Notify() { if(Changed!=null)Changed(); }
        ActionResult Success(string text)
        {
            if(StoryProgressionEnabled)
            {
                bool lost=StoryProgressionSystem.ResolveCriticalLoss(State,Content);HorrorSystem.Tick(State,Content,false);
                if(lost){UnlockEnding();AutoSave();}
            }
            Notify();return new ActionResult(true,text);
        }
        static ActionResult Error(string text) { return new ActionResult(false,text); }
    }
}
