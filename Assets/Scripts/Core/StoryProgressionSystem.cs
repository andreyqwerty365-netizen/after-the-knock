using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    /// <summary>Player actions spend energy; only explicit story boundaries advance the calendar.</summary>
    public static class StoryProgressionSystem
    {
        public const string SupplyPolicy="При переходе к новому утру — один суточный рацион (два приёма пищи) для людей в доме и 0,72 топлива для работающего генератора. Другие действия не расходуют припасы по времени. Нехватка ослабляет людей, но не запрещает отдых. Поручения завершаются отдельным переходом без нового рациона.";
        static Dictionary<string,object> F(Dictionary<string,object> s)=>C.M(s,"flags");
        public static bool Enabled(Dictionary<string,object> s)=>D.B(F(s),"story_progression");
        public static void Enable(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(Enabled(s))return;
            if(!TimeCycleSystem.Enabled(s))
            {
                var saved=D.Clone(F(s));TimeCycleSystem.Begin(s,content);foreach(var flag in saved)F(s)[flag.Key]=flag.Value;
                F(s)["manual_cycle"]=true;if(!saved.ContainsKey("cycle_phase")){int minute=D.I(s,"minute");F(s)["cycle_phase"]=minute<480||minute>=1200?"night":minute>=980?"evening":"morning";}
            }
            var f=F(s);f["story_progression"]=true;f["story_progression_version"]=1;
            f["story_supply_day"]=D.I(s,"day");f["story_transition_index"]=0;
            // Migration keeps earned energy, supplies, choices and unfinished work.
            f["mainline_trial_deadline"]=0;f["mainline_return_deadline"]=0;
            if(!OpeningSystem.Active(s))TimeCycleSystem.SynchronizeMainlinePhase(s,content);
            var remaining=RescueReserve(s,content,D.S(C.M(s,"mainline_state"),"stage"));
            if(D.B(f,"mainline_rescue_started")&&D.B(remaining,"required"))
            {
                // Old releases allowed an irreversible departure without its remaining
                // supplies/energy. Restore that missing reserve exactly once on migration.
                double energy=D.F(remaining,"energy");f["energy_limit"]=Math.Max(energy,D.F(f,"energy_limit",10));f["energy"]=Math.Max(energy,D.F(f,"energy"));
                foreach(var pair in C.M(remaining,"resources"))C.M(s,"resources")[pair.Key]=Math.Max(Convert.ToDouble(pair.Value),D.F(C.M(s,"resources"),pair.Key));
                f["story_operation_reserve_restored"]=true;JournalSystem.Note(s,"При переводе старого сохранения восстановлен недостающий остаток спасательного комплекта: силы и припасы на оставшиеся обязательные действия, включая помощь Нине и отправление Павла. Это одноразовое восстановление уже начатой операции.");
            }
        }
        public static string Phase(Dictionary<string,object> s)=>TimeCycleSystem.Phase(s);
        internal static bool NightStage(Dictionary<string,object> stage)
            =>D.B(stage,"night_only")||D.S(stage,"phase")=="night"||new[]{"host_first","pharmacy_hint","mimic_warning","lantern_offer","lantern_deliver","host_admission","pavel_fear","rescue_contract","enforce_contract","pavel_evidence","after_round"}.Contains(D.S(stage,"id"));
        internal static string RequirementProblem(Dictionary<string,object> s,Dictionary<string,object> stage,Dictionary<string,object> action)
        {
            int day=Math.Max(D.I(stage,"day_min",1),D.I(action,"at_day",1));
            if(D.I(s,"day")<day)return "Следующая часть истории — в день "+day+". Завершите текущую смену.";
            if((NightStage(stage)||D.S(action,"phase")=="night")&&Phase(s)!="night")return "Это дело относится к ночной части истории. Сначала закончите дневные дела и подготовьте смену.";
            if((D.S(stage,"phase")=="morning"||D.S(stage,"id")=="morning_recovery")&&Phase(s)!="morning")return "Это дело относится к утренней части истории.";
            return "";
        }
        internal static double WorkEnergy(string stage,string action)
        {string kind=MainlineWorkSystem.Kind(stage,action);return kind==""||kind=="papers"||kind=="radio"?0:kind=="walk"?2:1;}
        internal static double ActionEnergy(Dictionary<string,object> s,Dictionary<string,object> payload)
        {
            string current=D.S(C.M(s,"mainline_state"),"stage"),stage=D.S(payload,"stage",current);
            return stage==current?WorkEnergy(stage,D.S(payload,"action")):0;
        }
        internal static Dictionary<string,object> RescueReserve(Dictionary<string,object> s,Dictionary<string,object> content,string start="rescue_departure")
        {
            var stages=C.L(MainlineSystem.Definition(content),"stages").Select(D.Map).ToDictionary(x=>D.S(x,"id"));
            var chain=new HashSet<string>();string id="rescue_departure";
            while(id!="denis_after"&&stages.ContainsKey(id)&&chain.Add(id))id=D.S(D.Map(C.L(stages[id],"actions")[0]),"next");
            var stock=C.Obj();double energy=0;id=start;var seen=new HashSet<string>();
            while(chain.Contains(id)&&seen.Add(id))
            {
                var action=D.Map(C.L(stages[id],"actions")[0]);energy+=WorkEnergy(id,D.S(action,"id"));
                foreach(var pair in C.M(action,"cost"))C.Add(stock,pair.Key,Convert.ToDouble(pair.Value),0,100000);
                id=D.S(action,"next");
            }
            return C.Obj("required",seen.Count>0,"energy",energy,"resources",stock);
        }
        internal static string RescueProblem(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var reserve=RescueReserve(s,content);
            if(D.F(F(s),"energy")<D.F(reserve,"energy"))return "Для всего спасения и помощи после возвращения нужно сохранить "+D.F(reserve,"energy")+" сил. Сначала отдохните до нового сюжетного утра.";
            if(!TaskSystem.Affordable(s,C.M(reserve,"resources")))return "Для завершения спасения оставьте ещё 2 еды, 2 воды и 2 лекарства сверх уже собранного комплекта: на помощь группе, Нине и отправление Павла. Сначала пополните запас.";
            return "";
        }
        static string BoundaryProblem(Dictionary<string,object> s,Dictionary<string,object> content,string next)
        {
            string action=next=="night"?"read_book":"sleep_until";var p=C.Obj("target",next);
            string problem=OpeningSystem.Problem(s,action,p);if(problem!="")return problem;
            if(next=="night")
            {
                problem=StoryPrayerSystem.Problem(s,action);if(problem!="")return problem;
                problem=StoryTemperatureSystem.Problem(s,action);if(problem!="")return problem;
                problem=StoryRatsSystem.Problem(s,action);if(problem!="")return problem;
            }
            problem=StoryBoltSystem.Problem(s,content,action);if(problem!="")return problem;
            problem=StoryHatchSystem.Problem(s,action);if(problem!="")return problem;
            return ""; // The alarm remains a physical object, not a calendar gate.
        }
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            int day=D.I(s,"day",1),tasks=C.L(s,"tasks").Count;string phase=Phase(s),next=phase=="morning"?"evening":phase=="evening"?"night":"morning";
            int nextDay=day+(next=="morning"&&D.I(s,"minute")>=480?1:0);string problem="",hint="",kind="phase";
            if(!Enabled(s))problem="Сюжетный режим не включён.";
            else if(D.S(s,"ending")!="")problem="История завершена.";
            else if(C.M(s,"pending_event").Count>0)problem="Сначала решите текущую ситуацию.";
            else if(D.S(s,"visitor")!="")problem="За дверью ждут ответа. Сначала решите, что делать с гостем.";
            else if(D.B(F(s),"mainline_operation_active"))problem="Мы на спасательной операции. Продолжите текущий участок с группой.";
            else if(C.L(s,"tasks").Select(D.Map).Any(t=>D.S(t,"task")!="watch")&&!OpeningSystem.Active(s)){kind="tasks";next=phase;nextDay=day;hint="Завершить поручения жильцов и вернуться к текущему делу. Сутки и энергия не меняются; ночное дежурство продолжается.";}
            else if(OpeningSystem.Active(s))
            {
                if(phase=="night")
                {
                    if(!D.B(F(s),"opening_visitor_resolved"))problem="Сначала закончите встречу с гостями первой ночи.";
                    else if(!D.B(F(s),"first_night_generator_fixed")&&D.B(F(s),"first_night_generator_failed"))problem="Перед первым утром восстановите генератор вместе со Львом.";
                }
                if(problem=="")problem=BoundaryProblem(s,content,next);
            }
            else
            {
                var stage=MainlineSystem.Stage(s,content);var options=MainlineSystem.Options(s,stage);
                bool future=options.Any(a=>RequirementProblem(s,stage,a)!="");
                var problems=options.Select(a=>MainlineSystem.ActionProblem(s,stage,a,D.S(a,"room",D.S(stage,"room")),content)).ToList();
                bool shortage=problems.Any(p=>p.StartsWith("Не хватает припасов")||p.StartsWith("Для завершения спасения")||p.StartsWith("Для всего спасения"));
                bool tired=options.Any(a=>D.F(F(s),"energy")<WorkEnergy(D.S(stage,"id"),D.S(a,"id")));
                bool unknown=options.SelectMany(a=>C.L(a,"residents")).Concat(C.L(stage,"residents")).Any(id=>D.S(ModernizationSystem.Entity(s,Convert.ToString(id)),"status")=="outside"&&!D.B(F(s),"mainline_contact_"+Convert.ToString(id)));
                if(!future&&!shortage&&!tired&&!unknown)problem="Сначала завершите текущее сюжетное дело. "+MainlineSystem.Objective(s,stage);
                if(problem=="")problem=BoundaryProblem(s,content,next);
                if(problem==""&&(shortage||tired))hint="Можно закончить смену и восстановиться к новому утру либо заняться припасами. "+SupplyPolicy;
            }
            if(hint=="")hint=problem!=""?problem:"Закончить текущую часть суток: "+(next=="morning"?"новое утро":next=="evening"?"вечерние дела":"ночная смена")+". Время отдельных действий не учитывается.";
            return C.Obj("enabled",Enabled(s),"can_advance",problem=="","next_phase",next,"next_day",nextDay,"kind",kind,"hint",hint,"problem",problem,"task_count",tasks,"energy",D.F(F(s),"energy"),"energy_limit",D.F(F(s),"energy_limit"),"supply_policy",SupplyPolicy);
        }
        internal static void FinishTasks(Dictionary<string,object> s,Dictionary<string,object> content,bool finishWatch=false)
        {
            var watches=C.L(s,"tasks").Select(D.Map).Where(t=>D.S(t,"task")=="watch"&&!finishWatch).ToDictionary(t=>D.S(t,"npc"),t=>D.I(t,"finish_at"));
            foreach(var task in C.L(s,"tasks").Select(D.Map)){if(watches.ContainsKey(D.S(task,"npc"))){task["finish_at"]=C.Now(s)+1;continue;}task["finish_at"]=C.Now(s);task["midpoint"]=Math.Min(C.Now(s),D.I(task,"midpoint"));if(D.S(task,"task")=="expedition")task["complication"]=true;}
            TaskSystem.Finish(s,content);foreach(var task in C.L(s,"tasks").Select(D.Map))if(watches.ContainsKey(D.S(task,"npc")))task["finish_at"]=Math.Max(C.Now(s)+1,watches[D.S(task,"npc")]);
        }
        internal static void Daily(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var f=F(s);int day=D.I(s,"day");if(D.I(f,"story_supply_day",day)>=day)return;f["story_supply_day"]=day;
            TaskSystem.Daily(s,content);
            TimeCycleSystem.Morning(s);if(D.F(f,"energy_limit")<6){f["energy_limit"]=6d;f["energy"]=6d;}
        }
        internal static void Tick(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(!Enabled(s))return;
            EventSystem.Tick(s,content,false);MorningAftermathSystem.Tick(s);OpeningSystem.Tick(s,content);MainlineSystem.Tick(s,content);
            ResolveCriticalLoss(s,content);HorrorSystem.Tick(s,content,false);
        }
        internal static bool ResolveCriticalLoss(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(!Enabled(s)||!MainlineSystem.Enabled(s)||OpeningSystem.Active(s)||D.S(s,"ending")!="")return false;
            var stage=MainlineSystem.Stage(s,content);var options=MainlineSystem.Options(s,stage);
            // Losing an optional actor must not erase a surviving authored choice.
            // Only a permanently dead participant shared by all remaining routes
            // (possibly a different participant for each route) makes the story terminal.
            var losses=options.Select(a=>D.S(a,"operation")=="contact_guest"?new List<string>():
                C.L(stage,"residents").Concat(C.L(a,"residents")).Select(Convert.ToString).Distinct()
                .Where(id=>D.S(ModernizationSystem.Entity(s,id),"status")=="dead")
                .Select(id=>D.S(ModernizationSystem.Entity(s,id),"name",id)).ToList()).ToList();
            if(losses.Count==0||losses.Any(x=>x.Count==0))return false;
            string names=string.Join(", ",losses.SelectMany(x=>x).Distinct());
            s["ending"]="house_lost";s["ending_reason"]="";s["ending_title"]="Обещание осталось невыполненным";
            s["ending_text"]="В доме больше нет тех, без кого мы не можем продолжить: "+names+". Их гибель обрывает наш план. Мы не сберегли людей, на чью помощь рассчитывали. Эта история закончилась.";
            JournalSystem.Note(s,D.S(s,"ending_text"));return true;
        }
        internal static bool Validate(Dictionary<string,object> s)
            =>!Enabled(s)||D.I(F(s),"story_progression_version")==1&&D.I(F(s),"story_supply_day")>=1&&D.I(F(s),"story_supply_day")<=D.I(s,"day")&&D.I(F(s),"story_transition_index")>=0;
    }
    public sealed partial class GameModel
    {
        public bool StoryProgressionEnabled=>StoryProgressionSystem.Enabled(State);
        public string StoryPhaseLabel=>"День "+D.I(State,"day",1)+" · "+Phase();
        public string ProgressionHint=>D.S(StoryProgressionSnapshot(),"hint");
        public Dictionary<string,object> StoryProgressionSnapshot()=>StoryProgressionSystem.Snapshot(State,Content);
        ActionResult PerformStoryProgression(string action,Dictionary<string,object> payload)
        {
            if(action=="story_progression_enable")
            {
                if(State.Count==0||!MainlineEnabled)return Error("Сюжетный режим доступен в основной истории.");
                if(StoryProgressionEnabled)return new ActionResult(true,"Сюжетный режим уже включён.");
                StoryProgressionSystem.Enable(State,Content);AutoSave();return Success("История продолжается по сюжетным этапам. Действия расходуют силы, а не минуты.");
            }
            if(!StoryProgressionEnabled)return null;
            if(action=="wait"||action=="sleep"||action=="next_morning"||action=="next_night")return Error("Минуты ожидания больше не нужны. Завершите текущее дело и выберите переход к следующему сюжетному этапу.");
            if(action!="story_advance"&&action!="read_book"&&action!="sleep_until"&&action!="mainline_wait")return null;
            var plan=StoryProgressionSnapshot();if(!D.B(plan,"can_advance"))return Error(D.S(plan,"problem"));
            // Story transitions return before Perform's normal dialogue wrapper.
            // Stamp only newly authored replies after all phase and placement effects.
            var priorDialogues=SnapshotDialogues();
            if(D.S(plan,"kind")=="tasks")StoryProgressionSystem.FinishTasks(State,Content);
            else
            {
                int day=D.I(plan,"next_day");string phase=D.S(plan,"next_phase");
                // Weather observations are keyed to the preparation phase. Capture
                // completed checks before its calendar anchor changes.
                bool hatchReady=StoryHatchSystem.Ready(State),boltReady=StoryBoltSystem.NightReady(State),prayerReady=StoryPrayerSystem.Ready(State),temperatureReady=StoryTemperatureSystem.Ready(State);
                State["day"]=day;State["minute"]=phase=="morning"?480:phase=="evening"?980:Math.Max(1200,D.I(State,"minute")>=1200?D.I(State,"minute"):1200);
                C.M(State,"flags")["cycle_phase"]=phase;
                if(phase=="night")
                {
                    OpeningSystem.FirstNightFailure(State);
                    if(hatchReady)StoryHatchSystem.AfterNight(State);if(boltReady)StoryBoltSystem.AfterNight(State);
                    if(prayerReady)StoryPrayerSystem.AfterNight(State);if(temperatureReady)StoryTemperatureSystem.AfterNight(State);
                }
                StoryProgressionSystem.FinishTasks(State,Content,phase=="morning");
                EventSystem.Weather(State,Content);if(phase=="morning")StoryProgressionSystem.Daily(State,Content);else TimeCycleSystem.Forecast(State,Content);
                if(phase=="morning")C.Add(C.M(State,"player"),"fatigue",-40);
                TimeCycleSystem.Tick(State,Content);ExteriorSystem.Tick(State,Content);StoryAlarmSystem.AfterTransition(State,phase,true);
            }
            C.M(State,"flags")["story_transition_index"]=D.I(C.M(State,"flags"),"story_transition_index")+1;
            StoryProgressionSystem.Tick(State,Content);NormalizeNpcPlacements(State);RoomPlacementSystem.Normalize(State,Content);StampChangedDialogues(priorDialogues);UnlockEnding();AutoSave();return Success(D.S(plan,"kind")=="tasks"?"Поручения завершены.":"Началась следующая часть истории. "+StoryPhaseLabel);
        }
    }
}
