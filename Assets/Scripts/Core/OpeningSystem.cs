using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    /// <summary>Authored arrival. Exploration is free; only unintroduced commitments are gated.</summary>
    public static class OpeningSystem
    {
        public static bool Profile(Dictionary<string,object> s)=>D.B(C.M(s,"flags"),"opening_profile");
        public static bool Active(Dictionary<string,object> s)=>Profile(s)&&!D.B(C.M(s,"flags"),"opening_complete");
        internal static double GeneratorEnergyReserve(Dictionary<string,object> s)
        {
            if(!TimeCycleSystem.Enabled(s)||!Active(s)||D.B(C.M(s,"flags"),"first_night_generator_fixed"))return 0;
            var f=C.M(s,"flags");
            return 3+(!D.B(f,"opening_vera")&&D.I(f,"energy_talk_day_vera",-1)!=D.I(s,"day")?1:0);
        }
        internal static void RestoreGeneratorEnergy(Dictionary<string,object> s)
        {
            var f=C.M(s,"flags");double reserve=GeneratorEnergyReserve(s);
            if(reserve<=0||D.I(f,"opening_generator_energy_version")>=1)return;
            // Fresh games stamp this during TimeCycle.Begin with their existing ten
            // forces. Only old saves missing the marker can need this recovery.
            f["opening_generator_energy_version"]=1;
            if(D.F(f,"energy")>=reserve)return;
            f["energy"]=reserve;f["energy_limit"]=Math.Max(reserve,D.F(f,"energy_limit",10));
            JournalSystem.Note(s,"Старое сохранение: однократно восстановлен недостающий запас сил на обязательный первый ремонт генератора вместе со Львом и оставшийся разговор с Верой. Время, припасы и последствия прежних решений сохранены.");
        }
        public static bool ReflectionReady(Dictionary<string,object> s)=>D.I(s,"day")>=2&&D.B(C.M(s,"flags"),"reflection_narrative_lead");
        public static bool PreparationReady(Dictionary<string,object> s)
        {var f=C.M(s,"flags");return StoryPumpSystem.NightReady(s)&&StoryWaterSystem.NightReady(s)&&NightPreparationSystem.Ready(s)&&MainBreakerSystem.Connected(s)&&new[]{"opening_vera","opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported","opening_radio","opening_sky","opening_ration"}.All(k=>D.B(f,k));}
        public static bool WindowsReady(Dictionary<string,object> s)=>!TimeCycleSystem.Enabled(s)||D.B(C.M(s,"flags"),"window_closed")&&D.B(C.M(s,"flags"),"neighbor_closed");
        public static string SleepWatchWarning(Dictionary<string,object> s)
        {
            if(!Active(s)||!TimeCycleSystem.Enabled(s)||TimeCycleSystem.Phase(s)!="night"||!D.B(C.M(s,"flags"),"opening_player_watch")||TaskSystem.HasWatch(s))return "";
            return "Дежурство на мне. Лягу сейчас — смена прервётся, дом останется без присмотра, и пайки могут пропасть. Либо держусь на ногах, либо передаю смену Вере у записной книжки.";
        }
        public static string NextStep(Dictionary<string,object> s)
        {
            if(!Active(s))return "";var f=C.M(s,"flags");
            if(D.S(s,"visitor")!="")return "visitor";
            if(!D.B(f,"opening_prologue_finished"))return "prologue";
            if(TimeCycleSystem.Enabled(s)&&TimeCycleSystem.Phase(s)=="night")
            {
                if(D.B(f,"lev_guide_admitted")&&!D.B(f,"generator_started"))return "repair";
                return D.B(f,"opening_visitor_resolved")?"night_rest":"night_wait";
            }
            if(TimeCycleSystem.Enabled(s)&&TimeCycleSystem.Phase(s)=="morning")return D.I(f,"radio_day",-1)==D.I(s,"day")?"morning_after":"fresh_radio";
            if(!D.B(f,"opening_vera"))return "vera";
            if(!D.B(f,"opening_water_checked"))return "water";
            if(!D.B(f,"opening_fuel_checked"))return "fuel";
            if(!D.B(f,"generator_started"))return D.B(f,"lev_guide_admitted")?"repair":"generator";
            if(!D.B(f,"opening_arrival_reported"))return "bunker_contact";
            if(!D.B(f,"opening_radio"))return "radio";
            if(!D.B(f,"opening_sky"))return "sky";
            if(StoryTemperatureSystem.Enabled(s)&&!StoryTemperatureSystem.Ready(s))return "temperature";
            if(TimeCycleSystem.Enabled(s)&&!D.B(f,"window_closed"))return "window_close";
            if(TimeCycleSystem.Enabled(s)&&!D.B(f,"neighbor_closed"))return "neighbor_close";
            if(NightPreparationSystem.Enabled(s)&&!NightPreparationSystem.Resolved(s,"fuel"))return "night_fuel";
            if(NightPreparationSystem.Enabled(s)&&!NightPreparationSystem.Resolved(s,"rations"))return "night_rations";
            if(StoryPumpSystem.Enabled(s)&&!StoryPumpSystem.Resolved(s))return "night_pump";
            if(StoryWaterSystem.Enabled(s)&&!StoryWaterSystem.Resolved(s))return "night_water";
            if(!D.B(f,"opening_ration"))return "ration";
            if(!D.B(f,"opening_prepared"))return "watch";
            return MainBreakerSystem.Enabled(s)?"night_start":D.B(f,"opening_visitor_resolved")?"night_rest":"night_start";
        }
        public static void RestoreNightPlan(Dictionary<string,object> s)
        {
            if(!Active(s))return;var f=C.M(s,"flags");string plan=D.S(f,"opening_night_plan");
            // Older saves may contain a real assignment made through the room controls.
            if(plan=="")
            {
                var task=C.L(s,"tasks").Select(D.Map).FirstOrDefault(t=>D.S(t,"npc")=="vera"&&new[]{"rest","watch"}.Contains(D.S(t,"task")));
                if(task!=null)plan=D.S(task,"task")=="rest"?"player":"vera";
                else if(D.B(f,"opening_prepared"))plan=D.B(f,"opening_player_watch")?"player":"vera";
            }
            if(plan!=""){f["opening_night_plan"]=plan;f["opening_player_watch"]=plan=="player";if(PreparationReady(s))f["opening_prepared"]=true;}
        }
        public static void RecoverPrematureNight(Dictionary<string,object> s)
        {
            var f=C.M(s,"flags");
            if(MainBreakerSystem.Enabled(s)||!Active(s)||!TimeCycleSystem.Enabled(s)||D.I(s,"day")!=1||TimeCycleSystem.Phase(s)!="night"||D.S(s,"visitor")!=""||D.B(f,"lev_guide_admitted")||D.B(f,"opening_visitor_resolved")||D.B(f,"opening_prepared"))return;
            f["cycle_phase"]="evening";
            if(D.B(f,"first_night_generator_failed"))
            {f["first_night_generator_failed"]=false;f["generator_failed"]=false;f["generator_started"]=D.B(f,"opening_generator_start_shown");s["generator"]=100d;}
            JournalSystem.Note(s,"Ночная смена была начата до обязательной подготовки. Вернулись к вечерним делам; выполненные проверки и запасы сохранены.");
        }
        public static void Begin(Dictionary<string,object> s,Dictionary<string,object> content,bool story=false)
        {
            // This explicit evening opening replaces only NewGame's legacy arrival.
            C.L(s,"log").RemoveAll(entry=>Convert.ToString(entry)=="День 1, 08:00 — "+GameModel.LegacyArrivalText);
            FirstDaysSystem.Apply(s,"tutorial_start",C.Obj());var f=C.M(s,"flags");
            f["opening_profile"]=true;f["opening_complete"]=false;f["opening_prologue_step"]=0;f["opening_latch_stage"]=0;f["opening_latch_turn"]=0d;
            f["generator_started"]=false;s["generator"]=100d;
            f["opening_water_checked"]=false;f["opening_fuel_checked"]=false;f["opening_bunker_contact_count"]=0;f["opening_return_promised"]=true;
            s["minute"]=1220;C.Npc(s,"vera")["fatigue"]=38d;
            foreach(var e in C.L(content,"events").Select(D.Map))if(D.I(e,"day")==1&&D.S(e,"type")!="visitor")f["event_"+D.S(e,"id")]=true;
            var h=C.M(s,"horror_state");if(h.Count>0){h["active"]="";h["observed"]=false;h["next_at"]=C.Now(s)+1000;h["expires_at"]=C.Now(s);}
            EventSystem.Weather(s,content);ExteriorSystem.Tick(s,content);
            JournalSystem.Add(s,"opening_bunker","fact","Наш путь","После четырёх лет под землёй мы с Верой вышли за убежищем. В бункере остались пятеро: Денис, Михаил Савин, Ольга Ершова, Сергей Никитин и Раиса Котова. Денис ослаб после болезни и недоедания; эту разведку он не выдержит. Мы работали в одной автомастерской: он помог мне после потери работы, я поддерживал его во время болезни.","bunker","waiting_group");
            JournalSystem.Add(s,"opening_promise","fact","Обещание Денису","Денис: «Место найдёте — сначала проверьте. Я до первого дома дойду, до второго уже вряд ли». Я: «Вернёмся. Только не выходите сами по адресу из радио». Вера: «Первый сеанс после прибытия. Даже если там ничего нет». Денис: «Тогда без твоего обычного “ещё немного”». Я: «Без него». Переносную рацию и двустороннюю связь проверили перед выходом.","bunker","return_promise");
            JournalSystem.Add(s,"opening_address","rumor","Аварийный эфир","В повторяющемся сообщении называли старую усадьбу у лесной дороги, подземную цистерну и генератор. Вера узнала манеру прежних служебных сводок; имени передатчика мы пока не знаем.","house","broadcast_address");
            JournalSystem.Note(s,(story?"Вечер.":"20:20.")+" Солнце уже село. Проверим цистерну, топливо и генератор и передадим в бункер честный отчёт о прибытии.");
        }
        public static string Goal(Dictionary<string,object> s)
        {
            switch(NextStep(s))
            {
                case "prologue":return "Разберу сообщение переносной рации и дойду до входа в усадьбу.";
                case "vera":return "Вера на кухне, у стола. Сяду рядом, спрошу про план на первую ночь — и про обещание Денису.";
                case "water":return CisternInspectionSystem.Enabled(s)?"Спущусь в подвал: лестница за поворотом в конце коридора. У насоса найду цистерну, подниму крышку и осмотрю поверхность воды.":"Спущусь в подвал: лестница за поворотом в конце коридора. У генератора выберу «Проверить воду в цистерне»: посмотрю, что с запасом воды.";
                case "fuel":return FuelInspectionSystem.Enabled(s)?"У генератора в подвале осмотрю бак: откручу пробку, выну мерный щуп и проверю уровень топлива. Затем верну щуп и закрою бак.":MainBreakerSystem.Enabled(s)?"В подвале у уже работающего генератора выберу «Проверить бак генератора»: осмотрю бак и канистры, проверю запас топлива и следы течи.":"В подвале у генератора выберу «Проверить бак генератора»: проверю запас топлива в баке и канистрах перед запуском.";
                case "generator":return MainBreakerSystem.Enabled(s)&&FirstDaysSystem.GeneratorRunning(s)?"Двигатель работает. На верхней площадке лестницы в подвал подниму главный рубильник, чтобы подключить дом.":"Воду и топливо проверили. У генератора в подвале выберу «Запустить генератор», чтобы вернуть электрический свет.";
                case "bunker_contact":return StoryRadioSystem.Enabled(s)?"Вера просила подойти к радио: настроюсь на голос Дениса, дослушаю ответ и передам проверенные сведения. Вода и генератор проверены, маршрут ещё не готов.":"Свет есть. У радио на кухне передам обещанный отчёт в бункер: вода и генератор проверены, маршрут ещё не готов.";
                case "radio":return "Настрою радио в коридоре и дослушаю сводку до конца.";
                case "sky":return "Проверю окно во двор — сверю погоду с тем, что сказали в эфире.";
                case "temperature":return "Перед ночной сменой сниму показание термометра в коридоре и сверю его с уже осмотренным окном и сводкой: похолодание важно для тепла и запаса топлива. Затем закончим окна, запас и выбор смены.";
                case "window_close":return "В эфире предупредили про едкий дождь. На кухне у окна выберу «Закрыть окно», потом проверю второе окно, у входной двери.";
                case "neighbor_close":return "Окно во двор закрыто. У входной двери выберу окно соседнего дома и нажму «Закрыть окно». Оба окна должны быть закрыты до ночи.";
                case "night_fuel":return "На ночную смену нужен чистый запас топлива. В подвале у генератора солью топливо через фильтр, верну канистру вертикально и закрою крышку. Подготовка бесплатна; откажусь — ночью потеряем до 1 топлива.";
                case "night_rations":return "На кухне у пайков открою ящик: две целые упаковки в запас, повреждённую отдельно. Затем закрою крышку и обе скобы. Подготовка бесплатна; оставлю неразобранным — ночью потеряем до 1 еды.";
                case "night_pump":return "Перед канистрой проверю ручную подачу у насоса в подвале: в подводящей линии остался резерв воды. Открою внешний клапан, сделаю четыре полных хода рукоятью и закрою его. После отдельного подтверждения получим до 1 воды; могу отказаться без пополнения, затем займусь канистрой.";
                case "night_water":return "Дежурному нужна вода на ночную смену. У цистерны в подвале отмерю воду дежурному из водной канистры, выпрямлю её и закрою оставшийся резерв. Подготовка бесплатна; явный отказ означает потерю до 1 воды при начале ночи.";
                case "ration":return "У пайков на кухне выберу, как будем есть в ближайшие сутки.";
                case "watch":return "В спальне, у записной книжки, решу, кто дежурит первым — я или Вера. Без этого рано отдыхать.";
                case "night_start":if(StoryBoltSystem.Enabled(s)&&!StoryBoltSystem.NightReady(s))return "Перед ночью подойду к входной двери: задвину засов до скобы, опущу фиксатор и проверю удержанием. Потом вернусь к молитвеннику и отдельно подтвержу начало смены.";if(!StoryProgressionSystem.Enabled(s)&&StoryAlarmSystem.Enabled(s)&&!StoryAlarmSystem.Ready(s,"morning"))return "Вера просила подготовить будильник у кровати: заведу, выставлю 08:00, проверю звонок и верну рычажок. Потом открою молитвенник и начну ночную смену.";return TimeCycleSystem.Enabled(s)?"Всё готово. На своей кровати в спальне открою молитвенник, прочту страницы и завершу чтение — начнётся ночная смена.":"Всё готово. Можно прилечь на своей кровати — настоящий стук разбудит.";
                case "visitor":return D.S(s,"visitor")=="lev"?"Стук... кто-то у входной двери. Посмотрю в глазок, потом расспрошу через дверь.":"Снова стучат. У входной двери посмотрю в глазок, расспрошу гостя через закрытую дверь — потом решу, что делать.";
                case "night_wait":return "Смена началась, у двери пока тихо. Останусь рядом, проверю часы — гостя ещё нет.";
                case "repair":if(StoryToolboxSystem.Current(s))return StoryToolboxSystem.Guide(s);return D.B(C.M(s,"flags"),"generator_wrench_owned")
                    ?MainBreakerSystem.Enabled(s)?"Ключ у меня. Вернусь к генератору в подвале: проверю крепление, отключу сервисный выключатель генератора, закончу ремонт и запуск.":"Ключ у меня. Вернусь к генератору в подвале: проверю крепление, отключу рубильник, закончу ремонт и запуск."
                    :MainBreakerSystem.Enabled(s)?"Лев объяснил, с чего начать. В подвале у генератора осмотрю крепление, отключу сервисный выключатель генератора. Нужен гаечный ключ — поищу подходящий.":"Лев объяснил, с чего начать. В подвале у генератора осмотрю крепление, отключу рубильник. Нужен гаечный ключ — поищу подходящий.";
                case "night_rest":
                    string warning=SleepWatchWarning(s);
                    return warning!=""?"Дверь закрыта, двигатель снова работает. "+warning:"Дверь закрыта, двигатель снова работает. На своей кровати выберу сон до утра — следующий настоящий стук прервёт отдых.";
                case "fresh_radio":return "Утро. Приму свежую сводку по радио, потом посмотрю, как дом пережил ночь.";
                case "morning_after":return "Свежую сводку принял. Поговорю с Верой на кухне о том, чем закончилась первая ночь.";
                default:return "";
            }
        }
        public static List<Dictionary<string,object>> Checklist(Dictionary<string,object> s)
        {
            var result=new List<Dictionary<string,object>>();if(!Active(s))return result;
            if(TimeCycleSystem.Enabled(s)&&TimeCycleSystem.Phase(s)=="night")
            {
                if(D.S(s,"visitor")!="")result.Add(C.Obj("id","night_visitor","label","Ответить на стук у двери","done",false));
                else if(!D.B(C.M(s,"flags"),"opening_visitor_resolved"))result.Add(C.Obj("id","night_wait","label","Дождаться настоящего стука у двери","done",false));
                result.Add(C.Obj("id","generator_started","label","Осмотреть и починить генератор","done",D.B(C.M(s,"flags"),"generator_started")));
                result.Add(C.Obj("id","night_rest","label","Отдохнуть до утра после встречи гостей","done",false));return result;
            }
            string[] keys={"opening_vera","opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported","opening_radio","opening_sky","opening_neighbor_greeted","opening_ration","opening_prepared"};
            string[] labels={"Обсудить с Верой ближайшую ночь","Проверить цистерну у генератора в подвале","Проверить бак и канистры у генератора","Вернуть электрический свет","Передать отчёт в бункер у радио","Принять местную сводку","Проверить окно во двор","Поздороваться с соседним домом","Выбрать пайки на кухне","Выбрать ночную смену у записной книжки"};
            for(int i=0;i<keys.Length;i++){if(keys[i]=="opening_neighbor_greeted"&&D.I(s,"day")==1&&!D.B(C.M(s,"flags"),keys[i]))continue;result.Add(C.Obj("id",keys[i],"label",labels[i],"done",D.B(C.M(s,"flags"),keys[i]),"optional",keys[i]=="opening_neighbor_greeted"));}
            if(TimeCycleSystem.Enabled(s)){result.Insert(7,C.Obj("id","window_closed","label","Закрыть окно во двор","done",D.B(C.M(s,"flags"),"window_closed")));result.Insert(8,C.Obj("id","neighbor_closed","label","Закрыть окно в коридоре у двери","done",D.B(C.M(s,"flags"),"neighbor_closed")));}
            if(StoryTemperatureSystem.Enabled(s))result.Insert(Math.Max(0,result.FindIndex(x=>D.S(x,"id")=="opening_ration")),C.Obj("id","story_temperature","label","Снять показание термометра и сверить погоду","done",StoryTemperatureSystem.Ready(s)));
            if(NightPreparationSystem.Enabled(s))
            {
                int index=result.FindIndex(x=>D.S(x,"id")=="opening_ration");if(index<0)index=result.Count;
                result.Insert(index,C.Obj("id","night_preparation_fuel","label","Подготовить чистое топливо у генератора в подвале","done",NightPreparationSystem.Resolved(s,"fuel")));
                result.Insert(index+1,C.Obj("id","night_preparation_rations","label","Разобрать ночные пайки на кухне","done",NightPreparationSystem.Resolved(s,"rations")));
            }
            if(StoryWaterSystem.Enabled(s)){int waterIndex=result.FindIndex(x=>D.S(x,"id")=="opening_ration");if(waterIndex<0)waterIndex=result.Count;result.Insert(waterIndex,C.Obj("id","story_water","label","Подготовить канистру воды у цистерны в подвале","done",StoryWaterSystem.Resolved(s)));}
            if(StoryPumpSystem.Enabled(s)){int pumpIndex=result.FindIndex(x=>D.S(x,"id")=="story_water"||D.S(x,"id")=="opening_ration");if(pumpIndex<0)pumpIndex=result.Count;result.Insert(pumpIndex,C.Obj("id","story_pump","label","Подать ручным насосом резерв воды перед канистрой","done",StoryPumpSystem.Resolved(s)));}
            return result;
        }
        public static string Problem(Dictionary<string,object> s,string action,Dictionary<string,object> p)
        {
            if(NightPreparationSystem.Enabled(s)&&Active(s)&&action=="ration"&&!NightPreparationSystem.Resolved(s,"rations"))return "Сначала разберу ночные пайки на кухне или явно решу оставить ящик неразобранным. "+Goal(s);
            if(HoldFirstVisitor(s)&&new[]{"door_refuse","door_isolate","door_supply"}.Contains(action))return "Лев пришёл помочь. Открою ему дверь: сейчас нам нужен человек, который знает этот дом.";
            if(!Active(s))return "";var f=C.M(s,"flags");
            if(MainBreakerSystem.Enabled(s))
            {
                if(!D.B(f,"opening_prologue_finished")&&(action=="opening_check_water"||action=="opening_check_fuel"||action=="conversation_question"&&D.S(p,"npc")=="vera"))return "Сначала подключу свет и войду в дом.";
                if((action=="generator_sequence"||action=="interaction_begin"&&D.S(p,"kind")=="generator")&&(!D.B(f,"first_night_generator_failed")||!D.B(f,"lev_guide_admitted")))return "Сначала осмотрим дом; после сбоя разберём ремонт с Левом.";
                if(action=="read_book"&&(!PreparationReady(s)||!WindowsReady(s)||!D.B(f,"opening_prepared")))return "Подготовка первой ночи ещё не закончена. "+Goal(s);
            }
            if(TimeCycleSystem.Enabled(s))
            {
                if(action=="opening_skip")return "Первый день пройдём по порядку. "+Goal(s);
                string step=NextStep(s);bool premature=false;
                bool arrivalPrologue=!MainBreakerSystem.Enabled(s)&&!D.B(f,"opening_prologue_finished")&&D.I(f,"opening_prologue_step")==3&&D.B(f,"opening_prologue_heard");
                if(new[]{"room_action","inspect_clue","compare_evidence","confront","basement_unlock","day_job","repair","power_route","patrol_check","entity_move","entity_release","mark_object","dry_room","mainline_action","mainline_wait","craft","trade","supply"}.Contains(action))premature=true;
                if(new[]{"talk","story_begin","story_choice"}.Contains(action))premature=true;
                if(action=="conversation_question"&&D.S(p,"npc")=="vera"&&step!="vera"&&!D.B(f,"opening_vera"))premature=true;
                if(action=="assign")premature=D.S(p,"npc")!="vera"||!new[]{"watch","rest"}.Contains(D.S(p,"task"))||step!="watch"&&!D.B(f,"opening_prepared");
                if(action=="ration")premature=step!="ration"&&!D.B(f,"opening_ration");
                if(action=="opening_prepare")premature=step!="watch"&&!D.B(f,"opening_prepared");
                if(action=="opening_check_water")premature=step!="water"&&!D.B(f,"opening_water_checked")&&!arrivalPrologue;
                if(action=="opening_check_fuel")premature=step!="fuel"&&!D.B(f,"opening_fuel_checked")&&!(arrivalPrologue&&D.B(f,"opening_water_checked"));
                if(action=="opening_generator_start")premature=step!="generator"&&!D.B(f,"generator_started")&&!(arrivalPrologue&&D.B(f,"opening_water_checked")&&D.B(f,"opening_fuel_checked"));
                if(action=="opening_bunker_contact")premature=step!="bunker_contact"&&!D.B(f,"opening_arrival_reported")&&!(arrivalPrologue&&D.B(f,"generator_started"));
                if(action=="radio")premature=step!="radio"&&step!="fresh_radio"&&!D.B(f,"opening_radio");
                if(action=="window_close"||action=="window_open")premature=!D.B(f,"opening_radio")||!D.B(f,"opening_sky");
                if(action=="generator_sequence")premature=step!="repair"&&!D.B(f,"first_night_generator_fixed");
                if(action=="interaction_pickup_wrench")premature=step!="generator"&&step!="repair"&&!D.B(f,"first_night_generator_fixed");
                if(action=="interaction_begin")
                {
                    string kind=D.S(p,"kind");premature=kind=="generator"?step!="generator"&&step!="repair"&&!D.B(f,"first_night_generator_fixed"):kind=="radio"?step!="radio"&&step!="fresh_radio"&&!D.B(f,"opening_radio")&&!(StoryRadioSystem.Enabled(s)&&step=="bunker_contact"):kind=="window"?step!="sky"&&!D.B(f,"opening_sky"):kind=="neighbor_signal"?!D.B(f,"opening_sky"):true;
                }
                if(premature)return "До этого дела ещё не дошли. "+Goal(s);
            }
            bool initialGenerator=action=="generator_sequence"||action=="interaction_begin"&&D.S(p,"kind")=="generator"||action=="interaction_finish"&&D.S(InteractionSystem.Active(s),"kind")=="generator";
            if(initialGenerator&&!D.B(f,"first_night_generator_failed")&&(!D.B(f,"opening_water_checked")||!D.B(f,"opening_fuel_checked")))return "Сначала проверим цистерну и запас топлива. Потом запускаем генератор.";
            if(new[]{"expedition","expedition_prepare","leave","gather_group","day_job"}.Contains(action)||action.StartsWith("finale_"))return "Сначала обустроимся и переживём первую ночь. Проверенного маршрута ещё нет; Вера ждёт на кухне.";
            if(new[]{"risky_test","ward","countermeasure","variant_probe"}.Contains(action))return "Пока у нас нет основания для такого опыта. Сначала нужны свет, местная сводка и разговор с Верой.";
            if(action=="assign"&&!new[]{"watch","rest"}.Contains(D.S(p,"task")))return "Вера сейчас помогает освоиться. Большие поручения обсудим утром; пока можно договориться о дежурстве или отдыхе.";
            if(new[]{"sleep","next_night","next_morning","sleep_until","read_book"}.Contains(action))
            {
                if(D.B(f,"lev_guide_admitted")&&!D.B(f,"generator_started"))return "Перед отдыхом нужно вернуть свет. "+Goal(s);
                if(!D.B(f,"opening_visitor_resolved")&&(!PreparationReady(s)||!D.B(f,"opening_prepared")))return "Подготовка первой ночи ещё не закончена. "+Goal(s);
                if(!D.B(f,"opening_visitor_resolved")&&!WindowsReady(s))return "Перед ночью закрою оба окна. "+Goal(s);
                if(!D.B(f,"opening_prologue_finished"))return "Сначала закончу прибытие в усадьбу. "+Goal(s);
                if(!D.B(f,"opening_visitor_resolved")&&D.S(s,"visitor")!="")return "За дверью ждут ответа. Сначала решите, что делать с гостем.";
                if(action=="next_morning"&&!D.B(f,"opening_visitor_resolved"))return "Первую смену ещё не закончили. Можно передохнуть до ночи; стук прервёт отдых.";
            }
            return "";
        }
        public static void Record(Dictionary<string,object> s,string action,Dictionary<string,object> p)
        {
            if(!Active(s))return;var f=C.M(s,"flags");
            if(action=="conversation_question"&&D.S(p,"npc")=="vera"&&D.S(p,"topic")=="plan")f["opening_vera"]=true;
            if(action=="radio"&&D.B(f,"radio_checked"))f["opening_radio"]=true;
            if(action=="window"&&(!TimeCycleSystem.Enabled(s)||NextStep(s)=="sky"||D.B(f,"opening_sky")))f["opening_sky"]=true;
            if(action=="neighbor")f["opening_neighbor_seen"]=true;
            if(action=="ration")f["opening_ration"]=true;
            if(action=="assign"&&D.S(p,"npc")=="vera"&&new[]{"rest","watch"}.Contains(D.S(p,"task")))f["opening_night_plan"]=D.S(p,"task")=="rest"?"player":"vera";
            if(action=="cancel_task"&&D.S(p,"npc")=="vera"&&!D.B(f,"opening_visitor_resolved")&&D.S(s,"visitor")=="")
            {f.Remove("opening_night_plan");f["opening_prepared"]=false;f["opening_player_watch"]=false;}
            RestoreNightPlan(s);
            if(new[]{"door_admit","door_isolate","door_supply","door_refuse"}.Contains(action))
            {f["opening_visitor_resolved"]=true;}
        }
        public static int ArrivalAt(Dictionary<string,object> s,Dictionary<string,object> content,Dictionary<string,object> e)
        {
            int original=(D.I(e,"day")-1)*1440+D.I(e,"minute");if(D.B(C.M(s,"flags"),"mainline_enabled"))return original;if(Profile(s)&&D.S(e,"type")=="visitor"&&D.S(e,"npc")=="lev")return 1200;if(TimeCycleSystem.Enabled(s)&&D.S(e,"type")=="visitor"&&D.S(e,"npc")=="nina")return 1210;if(!Profile(s)||D.S(e,"type")!="visitor"||D.S(e,"npc")=="host")return original;
            var arrivals=C.L(C.M(content,"campaign"),"arrivals").Select(D.Map).Where(a=>D.S(a,"npc")!="host").OrderBy(a=>D.I(a,"day")*1440+D.I(a,"minute")).ToList();
            int index=arrivals.FindIndex(a=>D.S(a,"id")==D.S(e,"id"));
            if(index<0)index=arrivals.FindIndex(a=>D.S(a,"npc")==D.S(e,"npc"));
            if(index<0)return original;if(index==0)return 1200;int shifted=index-1;return (1+shifted/2)*1440+1200+(shifted%2)*120;
        }
        public static bool AllowsEvent(Dictionary<string,object> s,Dictionary<string,object> e)
        {
            if(!MainBreakerSystem.Enabled(s)||!Active(s))return LegacyAllowsEvent(s,e);var f=C.M(s,"flags");
            return D.B(f,"opening_prologue_finished")&&D.S(e,"type")=="visitor"&&D.B(f,"main_breaker_inspection_failed")&&(D.B(f,"lev_guide_admitted")?D.B(f,"opening_prepared"):D.S(e,"npc")=="lev");
        }
        static bool LegacyAllowsEvent(Dictionary<string,object> s,Dictionary<string,object> e)
        {if(!Active(s))return true;var f=C.M(s,"flags");if(!D.B(f,"opening_prologue_finished"))return false;if(D.B(f,"mainline_enabled"))return D.S(e,"type")=="visitor"&&D.B(f,"opening_prepared");if(TimeCycleSystem.Enabled(s))return D.S(e,"type")=="visitor"&&(D.B(f,"opening_visitor_resolved")||D.S(e,"npc")=="lev");return D.S(e,"type")=="visitor"&&D.S(e,"npc")=="lev"&&D.B(f,"opening_prepared")&&!D.B(f,"opening_visitor_resolved");}
        public static bool HoldFirstVisitor(Dictionary<string,object> s)=>Active(s)&&D.S(s,"visitor")=="lev";
        public static bool GuidedNightRepair(Dictionary<string,object> s)=>Profile(s)&&(D.I(s,"day")==1||D.I(s,"day")==2&&D.I(s,"minute")<480)&&D.B(C.M(s,"flags"),"first_night_generator_failed")&&D.B(C.M(s,"flags"),"lev_guide_admitted")&&!D.B(C.M(s,"flags"),"first_night_generator_fixed");
        public static void FirstNightFailure(Dictionary<string,object> s)
        {
            NightPreparationSystem.StartNight(s);StoryPumpSystem.StartNight(s);StoryWaterSystem.StartNight(s);
            var f=C.M(s,"flags");if(!Profile(s)||D.I(s,"day")!=1||D.B(f,"first_night_generator_failed"))return;
            f["first_night_generator_failed"]=true;f["generator_started"]=false;f["generator_failed"]=true;s["generator"]=8d;
            C.M(C.M(s,"modernization"),"variants")["generator"]="loose_mount";
            C.M(C.M(s,"interaction_state"),"operations").Remove("generator");
            if(D.S(C.M(s,"interaction_state"),"active")=="generator")C.M(s,"interaction_state")["active"]="";
            JournalSystem.Add(s,"first_night_generator_failure","observation","Двигатель заглох","Снизу раздался металлический стук, двигатель заглох и электрический свет погас. Свечи остались гореть. Нужно осмотреть генератор.","generator","loose_mount");
        }
        public static void Tick(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            MainBreakerSystem.AfterInspection(s,content);RestoreNightPlan(s);
            var f=C.M(s,"flags");
            // A watch started after sunset can finish after the first morning observation.
            if(Profile(s)&&D.I(s,"day")==2&&D.B(f,"opening_complete")&&D.B(f,"first_morning_observed")&&!D.B(f,"opening_first_morning_vera_placed")&&!TaskSystem.Busy(s,"vera"))
            {C.Npc(s,"vera")["location"]="kitchen";C.Npc(s,"vera")["room_slot"]="";f["opening_first_morning_vera_placed"]=true;}
            if(!Active(s)||D.I(s,"day")<2||D.I(s,"minute")<420||!D.B(C.M(s,"flags"),"opening_visitor_resolved"))return;
            f["opening_complete"]=true;f["tutorial_visitor"]=true;f["tutorial_patrol"]=true;f["tutorial_power"]=true;
            string morning=D.S(f,"first_morning_vera_line");if(morning.Length>0)C.Npc(s,"vera")["current_dialogue"]=C.Obj("text",morning,"topic","first_morning");
            if(!TaskSystem.Busy(s,"vera")){C.Npc(s,"vera")["location"]="kitchen";C.Npc(s,"vera")["room_slot"]="";f["opening_first_morning_vera_placed"]=true;}
            var h=C.M(s,"horror_state");if(h.Count>0){h["next_at"]=C.Now(s)+120;h["active"]="";}
            JournalSystem.Add(s,"opening_first_morning","observation","Первое утро","Дом пережил первую ночь. На кухне видны последствия решения о госте. Соседний дом снова подаёт свет; теперь можно выбирать дела самостоятельно.","house","first_morning");
        }
    }
}
