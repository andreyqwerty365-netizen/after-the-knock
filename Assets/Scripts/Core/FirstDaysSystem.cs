using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    /// <summary>Optional arrival tutorial, persisted entirely in ordinary save flags.</summary>
    public static class FirstDaysSystem
    {
        public static bool Guided(Dictionary<string,object> state)=>D.B(C.M(state,"flags"),"tutorial_active");
        public static bool GeneratorRunning(Dictionary<string,object> state)=>!Guided(state)||D.B(C.M(state,"flags"),"generator_started");
        public static bool PowerOn(Dictionary<string,object> state)=>GeneratorRunning(state)&&MainBreakerSystem.Connected(state);
        public static bool WrenchHintRelevant(Dictionary<string,object> state)
        {return D.B(C.M(state,"flags"),"generator_wrench_owned")&&(!GeneratorRunning(state)||D.F(state,"generator")<90);}
        public static bool PoweredRoute(Dictionary<string,object> state,string room)=>PowerOn(state)&&D.F(state,"generator")>10&&D.F(C.M(state,"resources"),"fuel")>0&&D.S(C.M(state,"flags"),"power_route")==room;
        public static int PatrolCount(Dictionary<string,object> state,string room)=>ModernizationSystem.AllEntities(state).Count(n=>C.IsResident(n)&&D.S(n,"location")==room);
        public static string Goal(Dictionary<string,object> state)
        {
            if(OpeningSystem.Active(state))return OpeningSystem.Goal(state);
            if(MainlineSystem.Enabled(state))return D.S(C.M(state,"flags"),"mainline_objective");
            if(!Guided(state)||D.I(state,"day")>3)return "";var f=C.M(state,"flags");
            if(D.S(state,"visitor")!="")return "Кто-то у двери. Посмотрю в глазок и расспрошу гостя, прежде чем открывать.";
            if(D.B(f,"first_night_generator_failed")&&!D.B(f,"generator_started"))return "Двигатель ещё не работает. Спущусь в подвал и закончу ремонт: без питания свежую сводку не услышать.";
            if(TimeCycleSystem.Enabled(state)&&TimeCycleSystem.Phase(state)=="morning"&&D.I(f,"radio_day",-1)!=D.I(state,"day"))return "Утро. Проверю свежую сводку по радио: за ночь на дороге могло многое измениться.";
            if(!D.B(f,"tutorial_vera")&&C.IsResident(C.Npc(state,"vera")))return "Надо поговорить с Верой на кухне. Вместе решим, что сделать до запуска генератора.";
            if(!D.B(f,"generator_started"))return "Вера рассказала про генератор в подвале. Пойду до поворота в конце коридора и спущусь по лестнице: надо вернуть свет.";
            if(!D.B(f,"tutorial_neighbor"))return "Надо проверить соседний дом. Посмотрю из окна у входной двери.";
            if(!D.B(f,"tutorial_radio"))return "Теперь у радио есть питание. Проверю сводку: что происходит на дороге и можно ли с кем-нибудь связаться?";
            if(!D.B(f,"tutorial_vera")&&C.IsResident(C.Npc(state,"vera")))return "Поговорю с Верой о связи и первых признаках заражения.";
            if(!D.B(f,"tutorial_patrol"))return "Обойду жилую комнату и пересчитаю людей. Надо понять, откуда идёт скрип.";
            if(!D.B(f,"tutorial_visitor"))return "Передохну в спальне до ночи. Если кто-нибудь постучит, расспрошу о дороге через закрытую дверь.";
            if(!D.B(f,"tutorial_power"))return "У генератора выберу, куда направить питание: в коридор или лазарет.";
            if(D.I(state,"day")<2)return "Надо беречь силы и припасы. Отдохну в спальне; еду проверю на кухне, лекарства — в лазарете, запасы — в кладовой.";
            if(!D.B(f,"tutorial_sky"))return "Посмотрю на небо через окно. Сравню осадки со сводкой и температурой.";
            if(!D.B(f,"tutorial_temperature"))return "Проверю термометр у окна. Одного сообщения по радио мало, чтобы отправлять человека наружу.";
            if(D.I(state,"day")<3&&!D.B(f,"tutorial_experiment"))return "Могу проверить странный звук у двери. Но это займёт время; сначала решу, готов ли я рисковать.";
            return "";
        }
        public static List<Dictionary<string,object>> Checklist(Dictionary<string,object> state)
        {
            if(OpeningSystem.Active(state))return OpeningSystem.Checklist(state);
            if(!Guided(state)||D.I(state,"day")>3)return new List<Dictionary<string,object>>();var f=C.M(state,"flags");
            string[] ids=D.I(state,"day")==1?new[]{"generator_started","tutorial_neighbor","tutorial_radio","tutorial_vera","tutorial_patrol","tutorial_visitor","tutorial_power"}:D.I(state,"day")==2?new[]{"tutorial_ration","tutorial_treatment","tutorial_supplies","tutorial_sleep"}:new[]{"tutorial_sky","tutorial_temperature","tutorial_radio","tutorial_experiment"};
            var labels=new Dictionary<string,string>{{"generator_started","Запустить генератор"},{"tutorial_neighbor","Посмотреть на соседний дом"},{"tutorial_radio","Проверить эфир"},{"tutorial_vera","Поговорить с Верой"},{"tutorial_patrol","Пересчитать людей в комнате"},{"tutorial_visitor","Расспросить ночного гостя"},{"tutorial_power","Выбрать линию питания"},{"tutorial_ration","Настроить пайки на кухне"},{"tutorial_treatment","Назначить лечение при необходимости"},{"tutorial_supplies","Проверить кладовую"},{"tutorial_sleep","Отдохнуть в спальне"},{"tutorial_sky","Проверить небо"},{"tutorial_temperature","Измерить температуру"},{"tutorial_experiment","Добровольная проверка странного звука"}};
            var result=ids.Select(id=>C.Obj("id",id,"label",labels[id],"done",D.B(f,id),"optional",id=="tutorial_treatment"||id=="tutorial_experiment")).ToList();
            if(TimeCycleSystem.Enabled(state)&&TimeCycleSystem.Phase(state)=="morning")result.Insert(0,C.Obj("id","fresh_radio","label","Принять свежую сводку по радио","done",D.I(f,"radio_day",-1)==D.I(state,"day")));return result;
        }
        public static void Record(Dictionary<string,object> state,string action,Dictionary<string,object> payload)
        {
            OpeningSystem.Record(state,action,payload);
            if(!Guided(state))return;var f=C.M(state,"flags");
            if(action=="neighbor"||action=="neighbor_signal")f["tutorial_neighbor"]=true;
            if(action=="radio"){f["tutorial_radio"]=true;if(PowerOn(state)&&D.F(state,"generator")>10&&D.F(C.M(state,"resources"),"fuel")>0)f["radio_day"]=D.I(state,"day");}
            if((action=="talk"||action=="story_begin"||action=="story_choice")&&D.S(payload,"npc")=="vera")f["tutorial_vera"]=true;
            if(action=="window")f["tutorial_sky"]=true;
            if(action=="thermometer")f["tutorial_temperature"]=true;
            if(action=="ration")f["tutorial_ration"]=true;
            if(action=="assign"&&D.S(payload,"task")=="treat")f["tutorial_treatment"]=true;
            if((action=="room_action"||action=="inspect_clue")&&D.S(payload,"source")=="storage")f["tutorial_supplies"]=true;
            if(action=="sleep"||action=="next_night"||action=="next_morning")f["tutorial_sleep"]=true;
            if(action=="door_question")f["tutorial_visitor"]=true;
        }
        public static string Problem(Dictionary<string,object> state,string action,Dictionary<string,object> payload)
        {
            if(action=="tutorial_start"&&(Guided(state)||D.I(state,"day")!=1||D.I(state,"minute")!=480||D.B(C.M(state,"flags"),"generator_repaired")))return "Вступление доступно только в начале нового прохождения.";
            if(action=="tutorial_start"&&C.M(C.M(C.M(state,"interaction_state"),"operations"),"generator").Count>0)return "Обслуживание уже начато. Продолжите осмотр оборудования; вступление доступно в новом прохождении.";
            if(action=="generator_sequence")
            {
                string toolboxProblem=StoryToolboxSystem.Problem(state);if(toolboxProblem!="")return toolboxProblem;
                string route=D.S(payload,"route");if(route!=""&&!new[]{"corridor","infirmary","pump"}.Contains(route))return "Неизвестная линия питания.";
                if(route=="pump"&&!D.B(C.M(state,"flags"),"basement_unlocked"))return "Сначала откройте насосную линию.";
                if(!C.L(payload,"steps").Select(Convert.ToString).SequenceEqual(new[]{"isolate","tighten","prime","start"}))return "Сначала отключите рубильник, затяните крепление, подкачайте топливо и только затем запустите двигатель.";
                if((StoryProgressionSystem.Enabled(state)?TimeCycleSystem.Phase(state)=="night":D.I(state,"minute")<480||D.I(state,"minute")>=1200)&&!OpeningSystem.GuidedNightRepair(state))return "Работу с двигателем оставьте на день.";
                if(D.F(C.M(state,"resources"),"fuel")<=0)return "Бак пуст: для запуска нужно топливо.";
                if(!StoryProgressionSystem.Enabled(state)&&!GeneratorRunning(state)&&D.I(state,"minute")+5>1200&&!OpeningSystem.GuidedNightRepair(state))return "До ночи не успеть безопасно запустить двигатель.";
            }
            if(action=="power_route")
            {
                if(!new[]{"corridor","infirmary","pump"}.Contains(D.S(payload,"room")))return "Неизвестная линия питания.";
                if(!PowerOn(state)||D.F(state,"generator")<=10||D.F(C.M(state,"resources"),"fuel")<=0)return "Сначала запустите генератор и проверьте топливо.";
                if(D.S(payload,"room")=="pump"&&!D.B(C.M(state,"flags"),"basement_unlocked"))return "Насосная линия закрыта. Доступ к насосу появится с четвёртого дня.";
            }
            if(action=="patrol_check")
            {
                string room=D.S(payload,"room");if(!new[]{"bedroom","kitchen","infirmary","storage"}.Contains(room))return "Сначала войдите в жилую комнату.";
                int count=PatrolCount(state,room);
                object supplied=D.Get(payload,"count");if(!C.Number(supplied)||Convert.ToDouble(supplied)!=count)return "Число не совпало. Осмотрите всех в комнате ещё раз; ушедших на вылазку здесь быть не должно.";
                if(D.B(C.M(state,"flags"),"patrol_"+room+"_"+D.I(state,"day")))return "Эту комнату сегодня уже проверили.";
            }
            if(action=="risky_test")
            {
                string test=D.S(payload,"test");if(!new[]{"echo","offering","silence"}.Contains(test))return "Неизвестная проверка.";
                if(D.B(C.M(state,"flags"),"risk_"+test))return "Дом уже ответил на эту проверку. Повторять её сейчас бессмысленно.";
            }
            return "";
        }
        public static string Apply(Dictionary<string,object> state,string action,Dictionary<string,object> payload)
        {
            var f=C.M(state,"flags");string text;
            if(action=="tutorial_start"){f["tutorial_active"]=true;if(!f.ContainsKey("generator_started"))f["generator_started"]=false;if(!f.ContainsKey("power_route"))f["power_route"]="corridor";C.M(C.M(state,"modernization"),"variants")["generator"]="loose_mount";C.Npc(state,"vera")["location"]="kitchen";text="Вы и Вера добрались до дома. Вера ждёт у кухонного стола. Света нет. Под лестницей пахнет машинным маслом.";}
            else if(action=="generator_sequence"){f["generator_started"]=true;if(D.B(f,"first_night_generator_failed"))f["first_night_generator_fixed"]=true;TaskSystem.Repair(state,100-D.F(state,"generator"));text="Вы подтягиваете крепление и подкачиваете топливо. Двигатель схватывает и работает ровно. Состояние восстановлено до 100%; дальше оно постепенно снижается от работы и событий в доме.";}
            else if(action=="power_route")
            {
                string room=D.S(payload,"room");f["power_route"]=room;f["tutorial_power"]=true;
                text=room=="corridor"?"Питание направлено в коридор: путь и дверные замки лучше освещены. В лазарете свет тусклее; насос не получает усиления.":room=="infirmary"?"Питание направлено в лазарет: при лечении жилец получает ещё три пункта здоровья. Коридор темнеет.":"Питание направлено к насосу: осмотр насоса даёт дополнительную единицу воды один раз в день. Коридор темнеет.";
            }
            else if(action=="patrol_check")
            {
                string room=D.S(payload,"room");f["patrol_"+room+"_"+D.I(state,"day")]=true;f["tutorial_patrol"]=true;
                text="В комнате: "+PatrolCount(state,room)+". "+(!PowerOn(state)||D.F(state,"generator")<20?"В темноте шаги слышны этажом ниже, хотя подвал должен быть пуст.":D.S(f,"power_route")=="corridor"?"Под светом видна расшатанная доска: стук шёл от неё. Сегодня этот звук больше не пугает вас.":"Из-за слабого света источник скрипа остался неясен. Число жильцов совпало — это ещё не доказывает, что дом безопасен.");
            }
            else
            {
                string test=D.S(payload,"test");f["risk_"+test]=true;f["tutorial_experiment"]=true;C.Add(state,"sanity",-2);if(C.M(state,"horror_state").Count>0)C.Add(C.M(state,"horror_state"),"pressure",5,0,75);
                text=test=="echo"?"Вы повторяете три удара. Ответ приходит снизу, с паузой в один лишний удар. Вы узнали направление звука, но дом услышал вас.":test=="offering"?"Вы оставляете пуговицу у отметки. Когда отворачиваетесь, по бетонному полу скребут. Пуговица смещена к шкафу; жильцов рядом не было.":"Вы выключаете радио. За тишиной становится слышен второй голос, продолжающий оборванную фразу из стены. Радио было не единственным источником.";
            }
            JournalSystem.Add(state,action+"_"+D.I(state,"day")+"_"+D.S(payload,"test",D.S(payload,"room")),action=="risky_test"?"hypothesis":"observation","Первые дни в доме",text);return text;
        }
    }
}
