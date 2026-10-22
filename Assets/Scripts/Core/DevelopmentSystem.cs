using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public static class DevelopmentSystem
    {
        public static void Initialize(Dictionary<string,object> state,Dictionary<string,object> content,bool migrating=false)
        {
            if(!RoomPlacementSystem.Enabled(content))return;
            if(C.M(state,"development_state").Count==0)
            {
                state["development_state"]=C.Obj("version",1,"aftermath",new List<object>(),"comparisons",new List<object>(),"confrontations",new List<object>());
                if(migrating)foreach(var e in C.L(C.M(content,"development"),"events").Select(D.Map))if((D.I(e,"day")-1)*1440+D.I(e,"minute")<C.Now(state))C.M(state,"flags")["event_"+D.S(e,"id")]=true;
            }
            RoomPlacementSystem.Normalize(state,content);
        }
        public static string Problem(Dictionary<string,object> state,Dictionary<string,object> content,string action,Dictionary<string,object> payload)
        {
            if(!RoomPlacementSystem.Enabled(content))return "Эта проверка пока недоступна.";
            if(action=="basement_unlock")return D.I(state,"day")<4?"До четвёртого дня насос работает снаружи. Доступ под лестницу пока закрыт.":D.B(C.M(state,"flags"),"basement_unlocked")?"Насосная уже открыта.":"";
            if(action=="inspect_clue"||action=="room_action")
            {
                string source=D.S(payload,"source");if(!C.M(C.M(content,"development"),"evidence").ContainsKey(source))return "Здесь пока нечего сопоставить.";
                if(source=="pump"&&!D.B(C.M(state,"flags"),"basement_unlocked"))return "Сначала проверьте доступ к насосу.";
                return C.L(state,"journal").Select(D.Map).Any(e=>D.S(e,"id")==EvidenceId(state,source))?"Сегодня вы уже записали эту деталь.":"";
            }
            var entries=C.L(state,"journal").Select(D.Map).ToList();
            if(action=="compare_evidence")
            {
                string first=D.S(payload,"first"),second=D.S(payload,"second");if(first==second||!entries.Any(e=>D.S(e,"id")==first)||!entries.Any(e=>D.S(e,"id")==second))return "Выберите две разные существующие записи.";
                if(C.L(C.M(state,"development_state"),"comparisons").Contains(Pair(first,second)))return "Эти записи уже сопоставлены.";return "";
            }
            string npc=D.S(payload,"npc"),evidence=D.S(payload,"evidence");
            if(!C.IsResident(ModernizationSystem.Entity(state,npc))||TaskSystem.Busy(state,npc))return "Сейчас поговорить с этим человеком нельзя.";
            var entry=entries.FirstOrDefault(e=>D.S(e,"id")==evidence);if(entry==null||C.L(entry,"links").Count==0)return "Сначала сопоставьте свидетельство с другой записью.";
            return C.L(C.M(state,"development_state"),"confrontations").Contains(npc+"/"+evidence)?"Этот человек уже ответил на это сопоставление.":"";
        }
        static string EvidenceId(Dictionary<string,object> state,string source)=>"evidence_"+source+"_"+D.I(state,"day");
        static string Pair(string a,string b)=>string.CompareOrdinal(a,b)<0?a+"/"+b:b+"/"+a;
        public static string Apply(Dictionary<string,object> state,Dictionary<string,object> content,string action,Dictionary<string,object> payload)
        {
            if(action=="basement_unlock"){C.M(state,"flags")["basement_unlocked"]=true;JournalSystem.Add(state,"basement_pump","observation","Насосная","Под лестницей открывается сухой проход. На корпусе насоса свежий отпечаток ладони. Дверца технического лаза закрыта изнутри.","house","pump");return "Вы снимаете заклинившую панель. Подвал открыт: насос, генераторный узел и технический лаз доступны для проверки.";}
            if(action=="inspect_clue"||action=="room_action")
            {
                string source=D.S(payload,"source");var config=C.M(C.M(C.M(content,"development"),"evidence"),source);var variants=C.L(config,"variants");int day=D.I(state,"day"),index=Math.Min(variants.Count-1,Math.Max(0,(day-1)/3));string text=variants.Count>0?Convert.ToString(variants[index]):D.S(config,"text");
                string bonus="pump_bonus_"+day;if(source=="pump"&&FirstDaysSystem.PoweredRoute(state,"pump")&&!D.B(C.M(state,"flags"),bonus)){C.Add(C.M(state,"resources"),"water",1,0,100000);C.M(state,"flags")[bonus]=true;text+=" Питание насоса: дополнительно получена одна единица воды.";}
                JournalSystem.Add(state,EvidenceId(state,source),"observation",D.S(config,"title"),text,D.S(config,"topic",source),"day_"+day);var entry=C.L(state,"journal").Select(D.Map).Last();entry["links"]=new List<object>();entry["related_entities"]=new List<object>{source};return text;
            }
            var entries=C.L(state,"journal").Select(D.Map).ToList();
            if(action=="compare_evidence")
            {
                var first=entries.First(e=>D.S(e,"id")==D.S(payload,"first"));var second=entries.First(e=>D.S(e,"id")==D.S(payload,"second"));
                foreach(var link in new[]{new[]{first,second},new[]{second,first}}){if(!(D.Get(link[0],"links") is List<object>))link[0]["links"]=new List<object>();if(!C.L(link[0],"links").Contains(D.S(link[1],"id")))C.L(link[0],"links").Add(D.S(link[1],"id"));}
                string key=Pair(D.S(first,"id"),D.S(second,"id"));C.L(C.M(state,"development_state"),"comparisons").Add(key);
                string result="Вы сопоставили «"+D.S(first,"source")+"» и «"+D.S(second,"source")+"». Проверьте время и условия наблюдений: разница ещё не доказывает обман. Теперь можно спросить жильца об этих деталях.";
                JournalSystem.Add(state,"comparison_"+key,"hypothesis","Сопоставление",result);return result;
            }
            string id=D.S(payload,"npc"),clue=D.S(payload,"evidence");var participant=ModernizationSystem.Entity(state,id);var selected=entries.First(e=>D.S(e,"id")==clue);
            C.L(C.M(state,"development_state"),"confrontations").Add(id+"/"+clue);C.M(state,"flags")["heard_"+id]=true;C.Add(participant,"trust",2);
            var reaction=C.M(C.M(C.M(content,"development"),"npc_reactions"),D.S(participant,"character_id",id));
            string response=D.S(participant,"name")+": "+D.S(reaction,"testimony","«Моё свидетельство тоже нужно проверить».")+"\n\n«О записи „"+D.S(selected,"source","Наблюдение")+"“: "+AnswerAbout(selected,reaction)+"»\n\nПредъявленная запись, день "+D.I(selected,"day",D.I(state,"day"))+":\n"+D.S(selected,"text");
            participant["current_dialogue"]=C.Obj("text",response,"topic","evidence","evidence",clue);
            JournalSystem.Add(state,"testimony_"+id+"_"+clue,"rumor",D.S(participant,"name"),response,"house","uncertain");var testimony=C.L(state,"journal").Select(D.Map).First(e=>D.S(e,"id")=="testimony_"+id+"_"+clue);testimony["links"]=new List<object>{clue};testimony["related_entities"]=new List<object>{id};testimony["confidence"]=D.S(reaction,"interpretation","Показание свидетеля; источник звука не установлен.");return response;
        }
        static string AnswerAbout(Dictionary<string,object> evidence,Dictionary<string,object> reaction)
        {
            string source=C.L(evidence,"related_entities").Select(Convert.ToString).FirstOrDefault()??D.S(evidence,"topic");
            string authored=D.S(C.M(reaction,"testimony_by_source"),source);if(authored!="")return authored;
            switch(source)
            {
                case "radio":return "сравни время записи и работу приёмника. Повторённая фраза сама по себе не доказывает, что ответ пришёл снаружи. Я не подтверждаю источник голоса";
                case "generator":return "сверь состояние крепления, подачи и выбранной линии до и после обслуживания. Я не могу по одному шуму назвать того, кто трогал двигатель";
                case "pump":return "проверь питание и положение клапана в обе минуты наблюдения. Отпечаток без времени и условий ещё не указывает на человека";
                case "storage":case "supplies":return "сверь пломбу с выдачами из кладовой. Недостача и доступ к полке — отдельные факты; моё имя в списке дежурств не объясняет разницу само по себе";
                case "mirror":case "reflection":return "повтори наблюдение с того же места и при том же свете. Я могу проверить ракурс вместе с тобой, но не буду выдавать предположение за увиденное";
                case "neighbor":return "сохрани ритм и паузы сигнала, затем повтори ответ лампой. Один огонёк ещё не говорит, кто находился у окна";
                case "door":case "return":return "сверь слова у двери с договорённостью перед уходом и домашней деталью. Эти ответы стоит записать отдельно от решения впустить";
                case "kitchen":return "сравни расположение посуды с тем, кто накрывал и убирал. Я не могу подтвердить, что предмет оставался на месте между двумя осмотрами";
                case "bedroom":return "сверь смены дежурства и размещение людей с временем осмотра. Отсутствие в комнате ещё не объясняет звук в другом месте";
                case "infirmary":return "сверь дежурство, свет и расход лекарств в этот момент. Мой ответ касается записи, а не причины всех перемен в комнате";
                default:return "я могу ответить только за свои действия. Сравним время и условия этой записи с другой; связь между ними ещё предстоит проверить";
            }
        }
        public static void QueueChoice(Dictionary<string,object> state,Dictionary<string,object> e,Dictionary<string,object> choice)
        {
            if(D.S(e,"category")!="social_conflict"||C.M(state,"development_state").Count==0)return;
            C.L(C.M(state,"development_state"),"aftermath").Add(C.Obj("id",D.S(e,"id"),"at",C.Now(state)+180,"decision",D.S(choice,"decision"),"text",D.S(choice,"aftermath"),"applied",false));
        }
        public static void Tick(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!RoomPlacementSystem.Enabled(content))return;
            foreach(var item in C.L(C.M(state,"development_state"),"aftermath").Select(D.Map))
            {
                if(D.B(item,"applied")||C.Now(state)<D.I(item,"at"))continue;item["applied"]=true;string decision=D.S(item,"decision");
                foreach(var npc in ModernizationSystem.AllEntities(state).Where(C.IsResident))C.Add(npc,"trust",decision=="peaceful"?3:decision=="harsh"?-3:-1);
                C.Add(C.M(state,"horror_state"),"pressure",decision=="peaceful"?-3:decision=="harsh"?4:2,0,75);C.M(state,"flags")["social_"+D.S(item,"id")+"_"+decision]=true;JournalSystem.Add(state,"aftermath_"+D.S(item,"id"),"observation","После решения",D.S(item,"text"));
            }
        }
        public static Dictionary<string,object> PrepareEvent(Dictionary<string,object> state,Dictionary<string,object> e)
        {
            var result=D.Clone(e);if(D.S(e,"category")=="social_conflict")
            {string witness=C.M(state,"npcs").Where(p=>p.Key!="host"&&C.IsResident(D.Map(p.Value))).Select(p=>D.S(D.Map(p.Value),"name")).FirstOrDefault()??"Запись в тетради дежурств";result["text"]=D.S(result,"text").Replace("{witness}",witness);}
            return result;
        }
    }
}
