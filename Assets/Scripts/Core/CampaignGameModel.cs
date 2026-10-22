using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    public sealed partial class GameModel
    {
        public bool CampaignEnabled=>C.M(Content,"campaign").Count>0;
        public Dictionary<string,object> Campaign=>C.M(Content,"campaign");
        public Dictionary<string,object> PersonalStoryDefinition(string entityId)=>CharacterStorySystem.Definition(State,Content,entityId);
        public Dictionary<string,object> LastSceneResult { get; private set; }=C.Obj();
        public Dictionary<string,object> CampaignStatus()
        {
            var status=CampaignEnabled?CampaignSystem.OnAdvance(State,Campaign,C.Now(State)):C.Obj();
            if(MainlineEnabled){status["objective"]=D.S(MainlineSystem.Stage(State,Content),"objective");status["chapter_title"]="Обещание вернуться";status["finale"]=C.Obj();}
            return status;
        }
        public List<Dictionary<string,object>> DayJobs()=>CampaignEnabled?CampaignSystem.DailyWork(State,Campaign,D.I(State,"day")):new List<Dictionary<string,object>>();
        public Dictionary<string,object> HostVisit()
        {
            string encounter=D.S(C.M(State,"flags"),"campaign_encounter");
            return C.L(C.M(Campaign,"host_arc"),"visits").Select(D.Map).FirstOrDefault(v=>D.S(v,"arrival_id")!=""&&D.S(v,"arrival_id")==encounter||D.I(v,"meeting")==D.I(C.M(State,"flags"),"campaign_meeting",-1))
                ??C.L(C.M(Campaign,"host_arc"),"visits").Select(D.Map).FirstOrDefault(v=>D.I(v,"meeting")==D.I(C.M(State,"campaign_state"),"host_meetings")+1)??C.Obj();
        }
        public string HostComment()
        {
            if(!RoomPlacementSystem.Enabled(Content))return "";
            var isolated=ModernizationSystem.AllEntities(State).FirstOrDefault(n=>D.S(n,"status")=="isolated");if(isolated!=null)return "«"+D.S(isolated,"name")+" за ширмой? Как предусмотрительно. Заперли человека, чтобы дому было проще говорить от его имени».";
            var flags=C.M(State,"flags");if(flags.Any(p=>p.Key.StartsWith("social_")&&p.Key.EndsWith("_harsh")&&p.Value is bool&&(bool)p.Value))return "«Ваши приказы слышны даже с крыльца. Жаль, правду нельзя назначить дежурной».";
            var refused=ModernizationSystem.AllEntities(State).FirstOrDefault(n=>D.S(n,"status")=="refused"&&!D.B(n,"antagonist"));if(refused!=null)return "«"+D.S(refused,"name")+" вы оставили снаружи. Уютный дом получается, когда заранее выбираешь, чьи голоса не слушать».";
            return "«Столько людей впустили, а уверенности всё не прибавилось. Очень гостеприимно. И очень удобно для меня».";
        }
        List<Dictionary<string,object>> CampaignQuestions(string npc)
        {
            if(npc=="host"&&C.L(HostVisit(),"questions").Count>0)return C.L(HostVisit(),"questions").Select(D.Map).ToList();
            return CampaignSystem.QuestionOptions(Campaign,npc);
        }
        ActionResult PerformCampaign(string action,Dictionary<string,object> payload)
        {
            if(!CampaignEnabled)return null;
            string npc=D.S(payload,"npc");
            if(action=="story_begin")
            {
                if(!C.IsResident(ModernizationSystem.Entity(State,npc))||TaskSystem.Busy(State,npc))return Error("Сейчас поговорить с этим человеком нельзя.");
                var scene=CharacterStorySystem.Begin(State,Content,npc);FirstDaysSystem.Record(State,action,payload);LastSceneResult=scene;return Success(D.S(scene,"opening"));
            }
            if(action=="story_choice")
            {
                if(!C.IsResident(ModernizationSystem.Entity(State,npc))||TaskSystem.Busy(State,npc))return Error("Сейчас поговорить с этим человеком нельзя.");
                var reply=CharacterStorySystem.Resolve(State,Content,npc,D.S(payload,"choice"));if(!D.B(reply,"ok"))return Error(D.S(reply,"result"));
                var participant=ModernizationSystem.Entity(State,npc);LastSceneResult=C.Obj("title",D.S(participant,"name"),"text",D.S(reply,"npc_reply")+"\n\n"+D.S(reply,"result"),"npc",npc);
                participant["current_dialogue"]=C.Obj("text",D.S(reply,"npc_reply"),"topic","personal_story");
                FirstDaysSystem.Record(State,action,payload);Advance(D.I(reply,"time_cost",55),false,false);return Success(D.S(reply,"npc_reply"));
            }
            if(action=="day_job")
            {
                string id=D.S(payload,"id");var offer=DayJobs().FirstOrDefault(x=>D.S(x,"id")==id);if(offer==null)return Error("Это дело сегодня недоступно или уже выполнено.");
                string transferProblem=FuelTransferSystem.JobProblem(State,id);if(transferProblem!="")return Error(transferProblem);
                string rationCrateProblem=RationCrateSystem.JobProblem(State,id);if(rationCrateProblem!="")return Error(rationCrateProblem);
                int time=D.I(offer,"duration",180);string problem=PacingSystem.Problem(State,Content,action,time);if(problem!="")return Error(problem);
                var candidate=D.Clone(State);string helper=D.S(payload,"helper");
                if(helper!="")
                {
                    var resident=ModernizationSystem.Entity(candidate,helper);if(D.S(resident,"status")!="resident"||TaskSystem.Busy(candidate,helper)||D.F(resident,"health")<25||D.F(resident,"trust")<20)return Error("Помощник сейчас недоступен. Выберите свободного жильца.");
                    string helperProblem=TaskSystem.Assign(candidate,Content,helper,C.M(offer,"reward").ContainsKey("food")?"cook":"repair");if(helperProblem!="")return Error(helperProblem);
                }
                var result=CampaignSystem.CompleteDayWork(candidate,Campaign,id);if(!D.B(result,"ok"))return Error(D.S(result,"message"));
                FuelTransferSystem.Complete(candidate,id);
                RationCrateSystem.Complete(candidate,id);
                if(helper!="")foreach(string resource in new[]{"food","water"})if(C.M(offer,"reward").ContainsKey(resource)){C.Add(C.M(candidate,"resources"),resource,2,0,100000);result["message"]=D.S(result,"message")+" Помощь "+D.S(ModernizationSystem.Entity(candidate,helper),"name")+": ещё 2 "+(resource=="food"?"еды":"воды")+" после совместной работы.";}
                State=candidate;Advance(time,false,false);LastSceneResult=C.Obj("title",D.S(offer,"title",D.S(offer,"name","Работа завершена")),"text",D.S(result,"message"),"artwork",D.S(offer,"artwork"));
                JournalSystem.Note(State,D.S(result,"message"));return Success(D.S(result,"message"));
            }
            if(action=="gather_group")
            {
                if(!D.B(C.M(State,"flags"),"route_known"))return Error("Сначала нужен проверенный маршрут. Отправьте жильца на дневную вылазку или подготовьте запасной выход.");
                if(D.B(C.M(State,"flags"),"group_ready"))return Error("План уже согласован. Осталось собрать занятых и дождаться подходящей погоды.");
                if(C.L(State,"tasks").Count>0)return Error("Дождитесь возвращения и окончания поручений, чтобы собрать группу.");
                C.M(State,"flags")["group_ready"]=true;Advance(60,false,false);
                LastSceneResult=C.Obj("title","Один путь для всех","text","Вы раскладываете маршрут на столе и договариваетесь о порядке выхода. Каждый несёт то, что может; последний проверяет, что в комнатах никого не осталось. Впервые разговор заканчивается общим планом, а не спором о том, кто должен решать.");JournalSystem.Note(State,D.S(LastSceneResult,"text"));return Success("Группа согласовала выход.");
            }
            if(action=="next_night"||action=="next_morning")
            {
                if(D.S(State,"visitor")!="")return Error("За дверью ждут ответа. Сначала решите, что делать с гостем.");
                int start=C.Now(State),minute=D.I(State,"minute");
                if(action=="next_night"&&(minute<480||minute>=1200))return Error("Ночь уже наступила. Днём можно передохнуть до следующего стука.");
                int remaining=action=="next_night"?1200-minute:minute<480?480-minute:1920-minute;
                FirstDaysSystem.Record(State,action,payload);Advance(remaining,false,true);int elapsed=C.Now(State)-start;C.Add(C.M(State,"player"),"fatigue",-elapsed*.15);C.Add(State,"sanity",elapsed*.02);
                return Success(C.M(State,"pending_event").Count>0?"Отдых прерван: в доме что-то случилось.":D.S(State,"visitor")!=""?"Отдых прервал стук.":"Дом затих. Можно заняться следующим делом.");
            }
            return null;
        }
        ActionResult PersonalConversation(string npc)
        {
            var scene=CharacterStorySystem.Begin(State,Content,npc);LastSceneResult=scene;
            ModernizationSystem.Entity(State,npc)["current_dialogue"]=C.Obj("text",D.S(scene,"opening"),"topic","personal_story");
            return Success(D.S(scene,"opening"));
        }
        ActionResult LeaveCampaign(string routeId)
        {
            var finale=CampaignSystem.Finale(State,Campaign);
            if(!D.B(finale,"available"))return Error(D.S(finale,"objective","До выхода ещё нужно разобраться с домом."));
            var routes=C.L(finale,"routes").Select(D.Map);var route=routeId==""?routes.FirstOrDefault(x=>D.B(x,"ready")):routes.FirstOrDefault(x=>D.S(x,"id")==routeId);
            if(route==null||!D.B(route,"ready"))return Error("Для этого пути пока не хватает подготовки. Проверьте план выхода.");
            string departureProblem=FinaleSystem.DepartureProblem(State,Content,D.S(route,"id"));if(departureProblem!="")return Error(departureProblem);
            TaskSystem.Spend(State,C.M(C.M(route,"requirements"),"resources"));State["ending"]="evacuation";State["ending_reason"]="";
            State["ending_title"]=D.S(route,"title","За порогом");State["ending_text"]=D.S(route,"description")+"\n\nВы выходите из усадьбы. За спиной остаётся дверь, которая две недели училась вашим голосам. На этот раз вы закрываете её снаружи.";
            if(new[]{"echo","breath","reflection"}.All(rule=>D.B(C.M(State,"flags"),"house_rule_"+rule)))
                State["ending_text"]=D.S(State,"ending_text")+"\n\nВера показывает пустой отсек радио: батарею вы забрали. Зеркало осталось под тканью, щеколда — прижатой изнутри. Дом зовёт вас по имени, но ему больше нечем ответить за вас. Вы идёте на настоящий голос, который слышен рядом.";
            if(RoomPlacementSystem.Enabled(Content))
            {
                var survivors=ModernizationSystem.AllEntities(State).Where(C.IsResident).ToList();string names=string.Join(", ",survivors.Select(n=>D.S(n,"name")));bool divided=survivors.Any(n=>D.F(n,"trust")<40);
                State["ending_text"]=D.S(State,"ending_text")+"\n\nС вами уходят: "+names+". "+(divided?"После споров люди держатся на расстоянии, но отвечают друг другу настоящими голосами.":"Вы договорились проверять последние комнаты по парам. Никто не должен оставаться последним один.");
            }
            FinaleSystem.AppendEpilogue(State,Content,D.S(route,"id"));C.M(State,"flags")["campaign_final_route"]=D.S(route,"id");JournalSystem.Note(State,D.S(State,"ending_title"));UnlockEnding();return Success("История завершена.");
        }
    }
}
