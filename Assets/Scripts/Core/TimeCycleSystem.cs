using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public static class TimeCycleSystem
    {
        public static bool Enabled(Dictionary<string,object> s)=>D.B(C.M(s,"flags"),"manual_cycle");
        public static string Phase(Dictionary<string,object> s)=>D.S(C.M(s,"flags"),"cycle_phase","evening");
        public static void Register(Dictionary<string,object> content)
        {
            if(C.L(content,"events").Select(D.Map).Any(e=>D.S(e,"id")=="cycle_bandits"))return;
            C.L(content,"events").Add(C.Obj("id","cycle_bandits","day",9999,"minute",1200,"type","incident","title","Свет выдал дом","text","За дверью двое. Один прикрывает фонарь ладонью. «Мы видели свет. Три порции еды и две воды — и уйдём». Второй молча проверяет оконную раму.","choices",new List<object>{
                C.Obj("id","pay","text","Передать 3 еды и 2 воды через щель","effects",C.Obj("resources",C.Obj("food",-3,"water",-2)),"result","Припасы унесли. До утра вы прислушиваетесь к дорожке."),
                C.Obj("id","refuse","text","Не открывать и отказать","effects",C.Obj("flags",C.Obj("cycle_bandits_refused",true)),"result","Они бьют по раме и уходят после долгого шума. Дом повреждён; эта ночь отняла силы.") }));
        }
        public static void Begin(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var f=C.M(s,"flags");f["manual_cycle"]=true;f["cycle_phase"]="evening";f["energy"]=10d;f["energy_limit"]=10d;f["energy_day"]=D.I(s,"day");
            f["house_condition"]=100d;f["electric_lights_on"]=true;f["window_closed"]=false;f["neighbor_closed"]=false;f["next_energy_penalty"]=0d;
            RestoreContent(s,content);Forecast(s,content);
        }
        public static void RestoreContent(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(!Enabled(s))return;Register(content);
            OpeningSystem.RestoreGeneratorEnergy(s);
            foreach(var a in C.L(C.M(content,"campaign"),"arrivals").Select(D.Map).Where(a=>D.S(a,"npc")=="nina")){a["day"]=1;a["minute"]=1210;}
        }
        public static void Forecast(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var f=C.M(s,"flags");int night=D.I(s,"day")-(D.I(s,"minute")<480?1:0),until=(night-1)*1440+1920;
            f["cycle_rain_forecast"]=D.S(C.M(s,"weather"),"id")=="acid_rain"||C.L(content,"weather").Select(D.Map).Any(w=>D.S(w,"id")=="acid_rain"&&(D.I(w,"day",1)-1)*1440+D.I(w,"minute",480)>=C.Now(s)&&(D.I(w,"day",1)-1)*1440+D.I(w,"minute",480)<=until);
            f["bandits_outside"]=!MainlineSystem.Enabled(s)&&D.I(s,"day")>=3&&D.I(s,"day")%3==0;
        }
        static string Effective(Dictionary<string,object> s,string a,Dictionary<string,object> p)
        {
            if(a!="interaction_begin"&&a!="interaction_finish")return a;
            string kind=a=="interaction_begin"?D.S(p,"kind"):D.S(InteractionSystem.Active(s),"kind");
            return kind=="generator"?"generator_sequence":kind=="pump"||kind=="storage"||kind=="infirmary"?"room_action":kind;
        }
        public static double Cost(Dictionary<string,object> s,string a,Dictionary<string,object> p)
        {
            if(!Enabled(s)||a=="interaction_begin")return 0;
            if(a=="mainline_action")return StoryProgressionSystem.Enabled(s)?StoryProgressionSystem.ActionEnergy(s,p):MainlineWorkSystem.EnergyCost(s);
            if(StoryProgressionSystem.Enabled(s)&&a=="music")return 1;
            if(a=="interaction_finish"&&D.S(InteractionSystem.Active(s),"kind")=="storage")return 1;
            a=Effective(s,a,p);
            if(a=="conversation_question"||a=="talk")return D.I(C.M(s,"flags"),"energy_talk_day_"+D.S(p,"npc"),-1)==D.I(s,"day")?0:1;
            if(a=="story_choice")return 2;if(a=="repair"||a=="generator_sequence"||a=="day_job"||a=="dry_room")return 3;
            if(a=="room_action")return D.S(p,"source")=="storage"?1:2;
            if(a=="gather_group")return 2;
            return new[]{"ward","risky_test","countermeasure","variant_probe"}.Contains(a)?1:0;
        }
        public static string Problem(Dictionary<string,object> s,string a,Dictionary<string,object> p)
        {
            if(!Enabled(s))return "";string openingProblem=OpeningSystem.Problem(s,a,p);if(openingProblem!="")return openingProblem;string phase=Phase(s),effective=Effective(s,a,p);
            if(new[]{"sleep","next_night","next_morning"}.Contains(a))return "Отдых выбирают на своей кровати по времени пробуждения. Вечером наступление ночи — через книгу.";
            if(phase=="night"&&new[]{"talk","conversation_question","story_begin","story_choice"}.Contains(effective)&&!(a=="conversation_question"&&D.S(p,"npc")=="lev"&&new[]{"generator_repair","first_night","world"}.Contains(D.S(p,"topic"))&&D.B(C.M(s,"flags"),"lev_guide_admitted")))return "Ночью разговоры с жильцами откладываем. Вернусь к этому утром.";
            if(phase!="night"&&effective.StartsWith("door_",StringComparison.Ordinal)&&effective!="door_peek"&&!(MainBreakerSystem.Enabled(s)&&OpeningSystem.HoldFirstVisitor(s)))return "Гостей встречаем ночью. Сейчас это не нужно.";
            if(new[]{"generator_sequence","repair","day_job"}.Contains(effective)&&phase!="evening"&&!(effective=="generator_sequence"&&OpeningSystem.GuidedNightRepair(s)))return "Плановую работу по дому доделаю вечером.";
            if(a=="assign"&&new[]{"repair","cook","expedition"}.Contains(D.S(p,"task"))&&phase!="evening")return "Это вечернее поручение. Вернусь к нему после сна.";
            if(a=="read_book"&&phase!="evening")return "Книгу читаю перед ночной сменой. Сейчас это не нужно.";
            if(a=="dry_room"&&phase=="night")return "Сыростью займусь утром. Сейчас нужно слушать дверь.";
            if(a=="sleep_until")
            {string target=D.S(p,"target");if(!new[]{"morning","evening","night"}.Contains(target))return "Выберите время пробуждения.";
                if(target=="night")return "Перед ночью откройте книгу на своей кровати и переверните правую страницу.";
                if(target==phase)return "Сейчас уже это время. Сон ничего не изменит.";
                if(phase=="evening")return "Вечером сначала выберите переход в ночь через книгу.";}
            if((a=="read_book"||a=="sleep_until")&&D.S(s,"visitor")!="")return "За дверью ждут ответа. Сначала примите решение о госте.";
            if(a=="electric_lights"&&!(D.Get(p,"on") is bool))return "Выберите положение выключателя.";
            if((a=="window_close"||a=="window_open")&&!new[]{"window","neighbor"}.Contains(D.S(p,"view","window")))return "Неизвестное окно.";
            string ratsProblem=StoryRatsSystem.Problem(s,a);if(ratsProblem!="")return ratsProblem;
            string prayerProblem=StoryPrayerSystem.Problem(s,a);if(prayerProblem!="")return prayerProblem;
            string boltProblem=StoryBoltSystem.Problem(s,C.Obj(),a=="read_book"||a=="sleep_until"?a:"");if(boltProblem!="")return boltProblem;
            string hatchProblem=StoryHatchSystem.Problem(s,a);if(hatchProblem!="")return hatchProblem;
            string mirrorProblem=StoryMirrorSystem.Problem(s,a);if(mirrorProblem!="")return mirrorProblem;
            string temperatureProblem=StoryTemperatureSystem.Problem(s,a);if(temperatureProblem!="")return temperatureProblem;
            string alarmProblem=StoryAlarmSystem.Problem(s,a,p);if(alarmProblem!="")return alarmProblem;
            double cost=Cost(s,a,p),energy=D.F(C.M(s,"flags"),"energy");
            if(energy<cost)return "Сил на это дело не осталось. Можно наблюдать, отвечать гостям или закончить текущую фазу.";
            double reserve=OpeningSystem.GeneratorEnergyReserve(s);
            if(reserve>0)
            {
                // The first paid question to Vera is itself part of the reserve.
                // Starting/finishing the physical repair may spend its three forces.
                if(effective=="generator_sequence")reserve-=3;
                if((a=="conversation_question"||a=="talk")&&D.S(p,"npc")=="vera"&&!D.B(C.M(s,"flags"),"opening_vera"))reserve-=cost;
                if(cost>0&&energy-cost<reserve)return "Оставлю силы на обязательный первый ремонт генератора вместе со Львом и разговор с Верой. После восстановления света можно вернуться к этому делу.";
            }
            return "";
        }
        public static void Spend(Dictionary<string,object> s,string a,Dictionary<string,object> p,double cost)
        {var f=C.M(s,"flags");f["energy"]=Math.Max(0,D.F(f,"energy")-cost);if(a=="talk"||a=="conversation_question")f["energy_talk_day_"+D.S(p,"npc")]=D.I(s,"day");}
        public static int Remaining(Dictionary<string,object> s)
        {int minute=D.I(s,"minute");switch(Phase(s)){case "evening":return Math.Max(0,1199-minute);case "morning":return Math.Max(0,979-minute);default:return minute>=1200?1439-minute+420:Math.Max(0,419-minute);}}
        internal static void SynchronizeMainlinePhase(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            // Authored appointments can explicitly advance beyond a manual phase's
            // boundary. Ordinary waiting still stops at Remaining and never calls this.
            if(StoryProgressionSystem.Enabled(s)||!Enabled(s)||!MainlineSystem.Enabled(s)||OpeningSystem.Active(s)||D.I(s,"day")<2||D.S(s,"ending")!="")return;
            int minute=D.I(s,"minute");string phase=minute>=1200||minute<480?"night":minute>=980?"evening":"morning",previous=Phase(s);
            C.M(s,"flags")["cycle_phase"]=phase;
            if(phase=="morning")Morning(s);
            // A scheduled wait can skip the evening forecast entirely. Refresh
            // the actual night too, including old saves restored after midnight.
            if(phase=="night"||phase=="evening"&&previous!=phase)Forecast(s,content);
        }
        public static void Morning(Dictionary<string,object> s)
        {
            var f=C.M(s,"flags");f["player_watch"]=false;int day=D.I(s,"day");if(D.I(f,"energy_day",-1)==day)return;
            double penalty=D.F(f,"next_energy_penalty"),health=D.F(C.M(s,"player"),"health",100);
            double max=Math.Max(4,Math.Min(12,10-penalty-(health<40?2:0)+(D.F(f,"house_condition",100)>=90&&penalty==0?1:0)+(D.B(f,"well_fed")?1:0)));
            f["energy"]=max;f["energy_limit"]=max;f["energy_day"]=day;f["next_energy_penalty"]=0d;
            JournalSystem.Note(s,"Утро. Сил на новый день: "+max+". "+(penalty>0?"Последствия ночи сократили запас энергии.":"Спокойная ночь помогла восстановиться."));
        }
        public static void Tick(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(!Enabled(s)||D.S(s,"ending")!="")return;var f=C.M(s,"flags");
            if(Phase(s)=="night")
            {
                // The manual night ends when sleep reaches the morning anchor at 08:00.
                int night=D.I(s,"day")-(D.I(s,"minute")<480?1:0);string rain="cycle_rain_done_"+night;
                if(!D.B(f,rain)&&(D.B(f,"cycle_rain_forecast")||D.S(C.M(s,"weather"),"id")=="acid_rain"))
                {f[rain]=true;if(!D.B(f,"window_closed")||!D.B(f,"neighbor_closed"))
                    {C.Add(C.M(s,"resources"),"food",-2,0,100000);C.Add(C.M(s,"resources"),"water",-1,0,100000);f["house_condition"]=Math.Max(0,D.F(f,"house_condition",100)-15);f["room_damp"]=true;
                        var resident=ModernizationSystem.AllEntities(s).FirstOrDefault(C.IsResident);if(resident!=null)C.Add(resident,"health",-8);C.Add(C.M(s,"player"),"health",-4);f["next_energy_penalty"]=Math.Min(6,D.F(f,"next_energy_penalty")+2);
                        JournalSystem.Add(s,"cycle_rain_"+night,"observation","Дождь попал в дом","Через открытое окно натекла едкая вода. Часть припасов испорчена, комната отсырела. У одного из жильцов начался кашель. Утром сил будет меньше.","house","rain_damage");}}
                string bandits="cycle_bandits_done_"+night;
                if(D.B(f,"bandits_outside")&&D.B(f,"electric_lights_on",true)&&FirstDaysSystem.PowerOn(s)&&D.F(s,"generator")>10&&D.F(C.M(s,"resources"),"fuel")>0&&!D.B(f,bandits)&&C.M(s,"pending_event").Count==0)
                {f[bandits]=true;f["cycle_bandits_refused"]=false;s["pending_event"]=EventSystem.Find(content,"cycle_bandits");}
            }
            if(D.B(f,"cycle_bandits_refused")){f["cycle_bandits_refused"]=false;f["house_condition"]=Math.Max(0,D.F(f,"house_condition",100)-25);C.Add(C.M(s,"player"),"health",-15);f["next_energy_penalty"]=Math.Min(6,D.F(f,"next_energy_penalty")+1);}
            if(D.S(s,"ending")==""&&(D.F(C.M(s,"player"),"health",100)<=0||D.F(f,"house_condition",100)<=0))
            {bool house=D.F(f,"house_condition",100)<=0;s["ending"]="house_lost";s["ending_reason"]="deprivation";s["ending_title"]=house?"Дом больше не защищает":"Сил не осталось";s["ending_text"]=house?"Повреждения сделали убежище непригодным. Оставаться здесь невозможно.":"Раны оказались сильнее. Вы больше не можете держать ночную смену.";JournalSystem.Note(s,D.S(s,"ending_text"));}
        }
        public static bool Validate(Dictionary<string,object> s)
        {
            if(!Enabled(s))return true;var f=C.M(s,"flags");return new[]{"morning","evening","night"}.Contains(Phase(s))&&C.Number(D.Get(f,"energy"))&&C.Number(D.Get(f,"energy_limit"))&&D.F(f,"energy")>=0&&D.F(f,"energy")<=D.F(f,"energy_limit")&&D.F(f,"energy_limit")>=4&&D.F(f,"energy_limit")<=12&&D.F(f,"house_condition")>=0&&D.F(f,"house_condition")<=100&&new[]{"electric_lights_on","window_closed","neighbor_closed"}.All(k=>D.Get(f,k) is bool);
        }
    }
}
