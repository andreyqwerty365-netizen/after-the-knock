using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    public sealed partial class GameModel
    {
        public List<Dictionary<string,object>> ConversationOptions(string entity)=>NarrativeSystem.Topics(State,Content,entity);
        ActionResult PerformOpening(string action,Dictionary<string,object> p)
        {
            if(action=="opening_start")
            {
                if(!CampaignEnabled||D.I(State,"day")!=1||D.I(State,"minute")!=480||OpeningSystem.Profile(State))return Error("Это вступление начинается только в новой истории.");
                if(D.B(p,"story_progression"))p["manual_cycle"]=true;
                OpeningSystem.Begin(State,Content,D.B(p,"story_progression"));if(D.B(p,"manual_cycle"))TimeCycleSystem.Begin(State,Content);
                if(D.B(p,"story_progression"))StoryProgressionSystem.Enable(State,Content);
                if(D.B(p,"manual_cycle")&&D.B(p,"night_preparation"))C.M(State,"flags")["night_preparation_flow"]=true;
                if(D.B(p,"manual_cycle")&&p.ContainsKey("radio_episodes"))C.M(State,"flags")["story_radio_flow"]=D.B(p,"radio_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("temperature_episodes"))C.M(State,"flags")["story_temperature_flow"]=D.B(p,"temperature_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("mirror_episodes"))C.M(State,"flags")["story_mirror_flow"]=D.B(p,"mirror_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("rats_episodes"))C.M(State,"flags")["story_rats_flow"]=D.B(p,"rats_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("window_episodes"))C.M(State,"flags")["story_window_flow"]=D.B(p,"window_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("neighbor_episodes"))C.M(State,"flags")["story_neighbor_flow"]=D.B(p,"neighbor_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("peephole_episodes"))C.M(State,"flags")["story_peephole_flow"]=D.B(p,"peephole_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("prayer_episodes"))C.M(State,"flags")["story_prayer_flow"]=D.B(p,"prayer_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("hatch_episodes"))C.M(State,"flags")["story_hatch_flow"]=D.B(p,"hatch_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("bolt_episodes"))C.M(State,"flags")["story_bolt_flow"]=D.B(p,"bolt_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("water_episodes"))C.M(State,"flags")["story_water_flow"]=D.B(p,"water_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("pump_episodes"))C.M(State,"flags")["story_pump_flow"]=D.B(p,"pump_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("record_episodes"))C.M(State,"flags")["story_record_flow"]=D.B(p,"record_episodes");
                if(D.B(p,"manual_cycle")&&p.ContainsKey("alarm_episodes"))C.M(State,"flags")["story_alarm_flow"]=D.B(p,"alarm_episodes");
                LastSceneResult=C.Obj();return Success("Мы с Верой дошли до усадьбы. Оставшиеся в бункере ждут сигнала.");
            }
            if(action=="conversation_question")
            {
                var reply=NarrativeSystem.Answer(State,Content,D.S(p,"npc"),D.S(p,"topic"));if(!D.B(reply,"ok"))return Error(D.S(reply,"text"));
                OpeningSystem.Record(State,action,p);FirstDaysSystem.Record(State,"talk",p);
                LastSceneResult=C.Obj("title",D.S(ModernizationSystem.Entity(State,D.S(p,"npc")),"name"),"text",D.S(reply,"text"),"player_line",D.S(reply,"player_line"));
                Advance(D.I(reply,"time_cost"),false,false);return Success(D.S(reply,"text"));
            }
            if(!action.StartsWith("opening_",StringComparison.Ordinal)&&!action.StartsWith("prologue_",StringComparison.Ordinal))return null;
            if(!OpeningSystem.Profile(State))return Error("Сейчас вступление не активно.");var f=C.M(State,"flags");
            if(action=="prologue_reply")
            {
                if(!D.B(f,"opening_prologue_heard"))return Error("Сначала нужно разобрать приглашение и адрес.");
                if(D.B(f,"opening_bunker_coordinates_shared"))return Success("Ответ уже передан по переносной рации.");
                f["opening_bunker_coordinates_shared"]=true;
                f["opening_bunker_landmarks"]="Бетонная вентиляционная шахта у старой водокачки, за железнодорожной насыпью";
                string text="Я нажал передачу на переносной рации: «Мы с Верой идём проверить дом. В бункере ждут Денис, Михаил Савин, Ольга Ершова, Сергей Никитин и Раиса Котова. Вход у бетонной вентиляционной шахты, возле старой водокачки за железнодорожной насыпью». Передатчик ответил: «Виктор. Ориентиры и имена принял». Мы ждём помощи от других выживших. Зачем Виктор передаёт адрес, пока неизвестно.";
                JournalSystem.Add(State,"opening_radio_reply","fact","Переносная рация",text,"bunker","location_disclosed");return Success(text);
            }
            if(action=="opening_check_water")
            {
                if(D.B(f,"opening_water_checked"))return Success("Цистерна уже проверена: запас воды есть.");
                if(CisternInspectionSystem.Enabled(State)&&!CisternInspectionSystem.Ready(State))return Error("Сначала поднимите крышку и осмотрите видимую поверхность воды.");
                if(D.F(C.M(State,"resources"),"water")<=0)return Error("Воды в цистерне нет. Сначала найдём запас.");
                f["opening_water_checked"]=true;
                string text="Мы с Верой открыли крышку цистерны и проверили запас. Вода есть, ёмкость закрыта, явного загрязнения не видно. Набрали воду в чистую посуду. Вера: «Это уже можно честно сообщить нашим. Но дорогу для Дениса ещё проверим».";
                if(CisternInspectionSystem.Enabled(State))text="Я поднял металлическую крышку и проверил уровень воды. Запас есть, на поверхности не видно мусора или следов загрязнения. Вера: «Это уже можно честно сообщить нашим. Но дорогу для Дениса ещё проверим».";
                JournalSystem.Add(State,"opening_cistern_check","observation","Цистерна",text,"water","supply_checked");MainBreakerSystem.AfterInspection(State,Content);return Success(text);
            }
            if(action=="opening_check_fuel")
            {
                if(D.B(f,"opening_fuel_checked"))return Success("Бак и запас топлива уже осмотрены.");
                if(FuelInspectionSystem.Enabled(State)&&!FuelInspectionSystem.Ready(State))return Error("Сначала открутите пробку, осмотрите мерный щуп, верните его и закройте бак.");
                bool failedBefore=D.B(f,"main_breaker_inspection_failed");
                f["opening_fuel_checked"]=true;
                string text=D.F(C.M(State,"resources"),"fuel")>0?MainBreakerSystem.Enabled(State)?"Проверил бак и запас у генератора — топлива хватит на работу. Течи не видно. Вера держит фонарь у работающего двигателя.":"Проверил бак и запас у генератора — топлива хватит на запуск. Течи не видно. Вера держит фонарь у выключенного двигателя.":"Я проверил бак и запас: топлива нет. Одного исправного двигателя недостаточно.";
                JournalSystem.Add(State,"opening_fuel_check","observation","Генератор",text,"generator","fuel_checked");MainBreakerSystem.AfterInspection(State,Content);
                if(MainBreakerSystem.Enabled(State)&&!failedBefore&&D.B(f,"main_breaker_inspection_failed"))text+="\n\nРаздался металлический стук, двигатель заглох, электрические лампы погасли. У входа стучат.";
                return Success(text);
            }
            if(action=="opening_generator_start")
            {
                if(MainBreakerSystem.Enabled(State))return Error("Главный рубильник подключает свет. После сбоя нужен ремонт по совету Льва.");
                if(D.B(f,"generator_started"))return Success("Двигатель уже работает. Лампа горит ровно.");
                if(!D.B(f,"opening_water_checked")||!D.B(f,"opening_fuel_checked"))return Error("Сначала проверим цистерну и запас топлива.");
                if(D.B(f,"first_night_generator_failed"))return Error("После поломки двигатель нужно осмотреть и починить по совету Льва.");
                if(D.F(C.M(State,"resources"),"fuel")<=0)return Error("В баке нет топлива. Двигатель не запустится.");
                f["generator_started"]=true;f["opening_generator_start_shown"]=true;
                string text="Открыл подачу топлива, потянул пусковую рукоять. Двигатель схватил со второй попытки — рама задрожала, потом стук выровнялся. Над лестницей загорелась лампа. Вера подняла фонарь: «Вода есть, свет появился. Теперь свяжемся с нашими, они ждут».";
                JournalSystem.Add(State,"opening_generator_start","observation","Генератор",text,"generator","arrival_start");LastSceneResult=C.Obj("title","Запуск генератора","text",text);return Success(text);
            }
            if(action=="opening_bunker_contact")
            {
                string radioProblem=StoryRadioSystem.OpeningProblem(State);if(radioProblem!="")return Error(radioProblem);
                if(!D.B(f,"opening_water_checked")||!FirstDaysSystem.PowerOn(State))return Error("Сначала проверим воду и запустим генератор, чтобы передать проверенные сведения.");
                int day=D.I(State,"day"),count=D.I(f,"opening_bunker_contact_count");
                if(D.I(f,"opening_bunker_contact_day",-1)==day)return Error("Оговорённое окно сегодня уже прошло. В бункере берегут батареи; попробуем в следующий сеанс.");
                f["opening_bunker_contact_day"]=day;string text;
                if(count==0)
                {
                    f["opening_bunker_contact_count"]=1;f["opening_arrival_reported"]=true;
                    text="В переносной рации ответил Денис. Я: «Мы дошли. Воду нашли, генератор запустили. Но безопасность дома и дорога для слабых ещё не проверены. Сами пока не выходите. Подготовимся и вернёмся за вами». Денис: «Принял. Все пятеро пока здесь. Только не забудь, что обещал». Вера сверила время следующего сеанса.";
                }
                else if(count==1)
                {
                    f["opening_bunker_contact_count"]=2;
                    text="Во втором сеансе снова ответил Денис: «Воду ещё делим, батареи бережём. Рацию включаем только в условленное время. Если не ответим, не решайте за нас, что всё кончено». Я признался, что дорогу для слабых ещё не проверили. Вера повторила время следующего вызова. Путь назад у нас остаётся.";
                }
                else
                {
                    f["opening_bunker_contact_lost"]=true;
                    text="Мы с Верой по очереди вызвали бункер в условленное время. Сквозь помехи слышны только обрывки. Вера записала попытки: «Может, батареи берегут. Может, нас не слышат. По этой тишине ничего не узнаем. Но дорога назад осталась. За ними всё равно надо идти».";
                }
                if(count==0){string consequence=StoryRadioSystem.AfterCommit(State,"opening_contact");if(consequence!="")text+="\n\n"+consequence;}
                JournalSystem.Add(State,"opening_bunker_contact_"+day,count<2?"fact":"observation","Связь с бункером",text,"bunker",count<2?"contact_"+(count+1):"contact_lost");LastSceneResult=C.Obj("title","Связь с бункером","text",text);return Success(text);
            }
            if(action=="opening_prepare")
            {
                if(!OpeningSystem.Active(State)||!OpeningSystem.PreparationReady(State))return Error("Сначала поговорите с Верой, верните свет, проверьте эфир и двор, выберите пайки на кухне.");
                string watch=D.S(p,"watch");if(watch!="vera"&&watch!="player")return Error("Кто будет дежурить: вы или Вера?");
                if(D.B(f,"opening_prepared")&&D.S(f,"opening_night_plan",D.B(f,"opening_player_watch")?"player":"vera")==watch)return Success("Мы уже договорились о первой смене.");
                string problem=TaskSystem.Assign(State,Content,"vera",watch=="vera"?"watch":"rest");if(problem!="")return Error(problem);
                OpeningSystem.Record(State,"assign",C.Obj("npc","vera","task",watch=="vera"?"watch":"rest"));Advance(5,false,false);
                return Success((watch=="vera"?"Вера: «Посижу у двери. Ты передохни, но далеко не уходи. Если постучат — разбужу». Ночная смена назначена.":"Вера: «Хорошо. Только не открывай, пока не поговоришь. Я лягу на час». Беру первую смену на себя.")+(StoryAlarmSystem.Enabled(State)?"\n\n"+StoryAlarmSystem.Guide(State,"morning"):""));
            }
            if(action=="opening_greet")
            {
                if(StoryNeighborSystem.Enabled(State))return Error("На просьбу отвечают настоящим ритмом у окна. Сначала понаблюдайте за соседним домом, затем используйте выключатель и подтвердите ответ.");
                string signalProblem=ExteriorSystem.SignalProblem(State,Content);if(signalProblem!="")return Error(signalProblem);
                if(!D.B(f,"generator_started")||!D.B(f,"opening_neighbor_seen"))return Error("Сначала верните свет и посмотрите в соседнее окно.");
                if(D.B(f,"opening_neighbor_greeted"))return Success("Сосед уже подтвердил, что увидел нас.");
                f["opening_neighbor_greeted"]=true;f["neighbor_introduced"]=true;Advance(3,false,false);
                string text="Я подал светом знак: длинный, короткий, длинный. В соседнем окне ответили короткой вспышкой, потом свет стал ровным. Нас заметили. Теперь хотя бы знаю, что там кто-то живой.";
                JournalSystem.Add(State,"opening_neighbor_greeting","observation","Соседний дом",text,"signal_house","acknowledged");return Success(text);
            }
            if(action=="opening_cover"||action=="opening_reflection_defer")
            {
                if(!OpeningSystem.ReflectionReady(State))return Error("Пока в зеркале обычное отражение. Можно вернуться к нему позже.");
                if(action=="opening_cover")f["opening_mirror_covered"]=true;f["opening_reflection_deferred"]=true;
                string text=action=="opening_cover"?"Накрываю зеркало полотенцем. Вера: «Я тоже заметила. Оставим до утра, сейчас оба едва держимся. Потом сравним движение лампы и отражение, вместе».":"Решаю оставить это до утра. Вера кладёт полотенце рядом со стеклом.";
                text=StoryMirrorSystem.ChoiceText(State,action,text);JournalSystem.Add(State,"opening_reflection_choice","observation","Зеркало",text,"reflection","deferred");return Success(text);
            }
            if(action=="opening_skip")
            {
                if(!OpeningSystem.Active(State))return Success("Дом уже освоен.");f["opening_complete"]=true;f["generator_started"]=true;
                if(MainBreakerSystem.Enabled(State)){f["main_breaker_lever"]=1d;f["main_breaker_first_on"]=true;f["opening_prologue_switch"]=true;}
                foreach(string key in new[]{"tutorial_vera","tutorial_radio","tutorial_neighbor","tutorial_patrol","tutorial_visitor","tutorial_power"})f[key]=true;
                f["opening_prologue_finished"]=true;JournalSystem.Note(State,"Мы нашли усадьбу по аварийному эфиру. Люди идут между укрытиями после заката; дверь открывают после разговора. Остальные в бункере ждут сигнала.");return Success("Подсказки вступления завершены. Можно самостоятельно заниматься домом.");
            }
            if(action=="opening_arrive")
            {
                if(MainBreakerSystem.Enabled(State)&&(!D.B(f,"main_breaker_first_on")||!FirstDaysSystem.PowerOn(State)))return Error("Сначала открою крышку и подключу свет главным рубильником.");
                f["opening_prologue_finished"]=true;f["opening_prologue_step"]=4;return Success("Мы заперли дверь усадьбы. Вера пошла проверить кухню.");
            }
            if(action=="opening_uncover"){f["opening_mirror_covered"]=false;return Success("Полотенце снято. Можно снова сравнить отражение с настоящим светом.");}
            if(action=="prologue_step")
            {
                object index=D.Get(p,"index");if(!C.Number(index)||D.F(p,"index")!=Math.Floor(D.F(p,"index"))||D.I(p,"index")<0||D.I(p,"index")>4)return Error("Нет такого эпизода.");f["opening_prologue_step"]=D.I(p,"index");return Success("Эпизод сохранён.");
            }
            if(action=="prologue_tune")
            {
                double value=D.F(p,"value",-1);if(!C.Number(D.Get(p,"value"))||double.IsNaN(value)||double.IsInfinity(value)||value<0||value>1)return Error("Частота за пределами шкалы.");
                f["opening_prologue_tuning"]=value;if(Math.Abs(value-.64)>.035&&!D.B(f,"opening_prologue_heard"))f["opening_prologue_stability"]=0d;return Success("Ручка настройки повёрнута.");
            }
            if(action=="prologue_signal")
            {
                double seconds=D.F(p,"seconds",-1);if(!C.Number(D.Get(p,"seconds"))||double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0||seconds>2)return Error("Недопустимое время настройки.");
                if(D.B(f,"opening_prologue_heard"))return Success("Адрес уже записан.");
                f["opening_prologue_stability"]=Math.Abs(D.F(f,"opening_prologue_tuning",.22)-.64)<=.035?Math.Min(1.4,D.F(f,"opening_prologue_stability")+seconds):0d;
                if(D.F(f,"opening_prologue_stability")>=1.4)f["opening_prologue_heard"]=true;return Success(D.B(f,"opening_prologue_heard")?"Адрес усадьбы записан. Но чей это голос?":"Сквозь помехи проступает голос.");
            }
            if(action=="prologue_open")
            {
                if(D.I(f,"opening_latch_stage")<3)return Error("Засов ещё держит дверь.");
                double delta=D.F(p,"delta");
                if(!C.Number(D.Get(p,"delta"))||double.IsNaN(delta)||double.IsInfinity(delta)||Math.Abs(delta)>55)return Error("Потяните дверь коротким движением.");
                f["opening_door_angle"]=Math.Max(0,Math.Min(85,D.F(f,"opening_door_angle")+delta));
                return Success(D.F(f,"opening_door_angle")>=55?"Проход свободен. Снаружи тянет холодом.":"Тяжёлая дверь поддаётся моей руке.");
            }
            if(action=="prologue_latch")
            {
                int stage=D.I(f,"opening_latch_stage");string operation=D.S(p,"operation");
                if(operation=="pin"&&stage==0){f["opening_latch_stage"]=1;return Success("Стопор вынут. Поверните рукоять по часовой стрелке.");}
                if(operation=="turn"&&stage==1)
                {
                    if(!C.Number(D.Get(p,"delta"))||double.IsNaN(D.F(p,"delta"))||double.IsInfinity(D.F(p,"delta"))||Math.Abs(D.F(p,"delta"))>55)return Error("Поворачивайте рукоять коротким движением.");
                    f["opening_latch_turn"]=Math.Max(0,Math.Min(110,D.F(f,"opening_latch_turn")+D.F(p,"delta")));if(D.F(f,"opening_latch_turn")>=110)f["opening_latch_stage"]=2;return Success("Засов освобождается от прижима.");
                }
                if(operation=="slide"&&stage==2){f["opening_latch_stage"]=3;return Success("Засов отошёл. Вера придерживает тяжёлую дверь.");}
                if(stage==3)return Success("Шлюз уже открыт.");return Error("Механизм упирается. Сначала снимите стопор, поверните рукоять и отведите засов.");
            }
            return Error("Неизвестное действие вступления.");
        }
    }
}
