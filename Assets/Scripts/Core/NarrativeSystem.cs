using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    /// <summary>Addressable questions and remembered replies, scoped to the actual person.</summary>
    public static class NarrativeSystem
    {
        public static Dictionary<string,object> Profile(Dictionary<string,object> s,Dictionary<string,object> c,string entity)
        {
            var person=ModernizationSystem.Entity(s,entity);string character=D.S(person,"character_id",entity);
            var profile=D.Clone(C.M(C.M(C.M(c,"narrative"),"characters"),character));if(entity==character)return profile;
            foreach(var t in C.L(profile,"topics").Select(D.Map))
            {
                foreach(string field in new[]{"requires","any_requires","flags_set"})if(t.ContainsKey(field))
                    t[field]=C.L(t,field).Select(raw=>{string key=Convert.ToString(raw);return (object)key.Replace("story_done_"+character+"_"+character+"_","story_done_"+entity+"_"+entity+"_").Replace("narrative_hook_"+character+"_","narrative_hook_"+entity+"_");}).ToList();
            }
            return profile;
        }
        static string Heard(string entity,string topic)=>"conversation_heard_"+entity+"_"+topic;
        static readonly string[] PreparationFlags={"opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported"};
        static string Phase(Dictionary<string,object> s)
        {int minute=D.I(s,"minute",480);return TimeCycleSystem.Enabled(s)?TimeCycleSystem.Phase(s):minute<480||minute>=1200?"night":minute<980?"morning":"evening";}
        // The delivered arrival report records completed preparation permanently;
        // a later engine failure must not reopen the initial promises.
        static bool PreparationComplete(Dictionary<string,object> s)=>D.B(C.M(s,"flags"),"opening_arrival_reported");
        static bool InitialVeraTopic(string entity,string topic)=>entity=="vera"&&new[]{"rest_offer","keep_moving","settled"}.Contains(topic);
        public static void RememberGeneratorGuidance(Dictionary<string,object> s)
        {var f=C.M(s,"flags");f["lev_generator_guidance_heard"]=true;f[Heard("lev","generator_repair")]=true;}
        static string QuestionProblem(Dictionary<string,object> s,string entity,string topic)
        {
            var person=ModernizationSystem.Entity(s,entity);
            if(!C.IsResident(person))return "Сейчас этот человек не находится в доме.";
            if(TaskSystem.Busy(s,entity)&&D.S(person,"current_task")!="watch")return "Сейчас человек занят. Можно вернуться к разговору после поручения.";
            string mirrorProblem=StoryMirrorSystem.QuestionProblem(s,entity,topic);if(mirrorProblem!="")return mirrorProblem;
            var payload=C.Obj("npc",entity,"topic",topic);
            string problem=MainlineSystem.Problem(s,"conversation_question",payload);if(problem!="")return problem;
            problem=OpeningSystem.Problem(s,"conversation_question",payload);if(problem!="")return problem;
            return TimeCycleSystem.Problem(s,"conversation_question",payload);
        }
        static bool JoiningVera(Dictionary<string,object> s,string entity)=>entity=="vera"&&OpeningSystem.Active(s)&&!D.B(C.M(s,"flags"),"conversation_heard_vera_sit")&&!D.B(C.M(s,"flags"),"opening_vera")&&!D.B(C.M(s,"flags"),"conversation_heard_vera_plan");
        static bool Allowed(Dictionary<string,object> s,Dictionary<string,object> topic,string entity)
        {
            var f=C.M(s,"flags");string id=D.S(topic,"id");
            if(D.B(f,Heard(entity,id)))return false;
            if(entity=="lev"&&id=="generator_repair"&&(D.B(f,"lev_generator_guidance_heard")||D.B(f,"generator_repaired")))return false;
            if(entity=="lev"&&id=="followup_02"&&!D.B(f,Heard(entity,"companion"))
                &&!C.L(C.M(C.M(s,"visitor_questions"),entity),"asked").Contains("companion"))return false;
            // Existing arrival choices predate applicability metadata. Keep their scope
            // narrow without hiding later scene followups that have their own requirements.
            if(InitialVeraTopic(entity,id)&&(D.I(s,"day",1)>1||D.B(f,"opening_complete")||PreparationComplete(s)))return false;
            if(JoiningVera(s,entity)&&D.S(topic,"id")!="sit")return false;
            if(D.S(topic,"id")=="sit"&&!JoiningVera(s,entity))return false;
            if(entity=="vera"&&D.S(topic,"id")=="reflection"&&!OpeningSystem.ReflectionReady(s))return false;
            var person=ModernizationSystem.Entity(s,entity);string group=D.S(topic,"exclusive_group");
            return (group==""||!D.B(f,"conversation_group_"+entity+"_"+group))
                &&D.I(s,"day")>=D.I(topic,"day_min",1)&&D.I(s,"day")<=D.I(topic,"day_max",9999)
                &&C.L(topic,"requires").All(k=>D.B(f,Convert.ToString(k)))
                &&(!topic.ContainsKey("any_requires")||C.L(topic,"any_requires").Any(k=>D.B(f,Convert.ToString(k))))
                &&!C.L(topic,"excludes").Any(k=>D.B(f,Convert.ToString(k)))
                &&(!topic.ContainsKey("phases")||C.L(topic,"phases").Contains(Phase(s)))
                &&(!topic.ContainsKey("statuses")||C.L(topic,"statuses").Contains(D.S(person,"status")))
                &&(!D.B(topic,"opening_only")||OpeningSystem.Active(s));
        }
        public static List<Dictionary<string,object>> Topics(Dictionary<string,object> s,Dictionary<string,object> c,string entity)
        {
            if(!C.IsResident(ModernizationSystem.Entity(s,entity)))return new List<Dictionary<string,object>>();
            string last=D.S(C.M(s,"flags"),"conversation_last_"+entity);
            var topics=C.L(Profile(s,c,entity),"topics").Select(D.Map).Where(t=>Allowed(s,t,entity)&&QuestionProblem(s,entity,D.S(t,"id"))=="").Select(t=>C.Obj("id",D.S(t,"id"),"label",D.S(t,"label"),"heard",false,"group",D.S(t,"group","Спросить"),"contextual",JoiningVera(s,entity)||last==""&&new[]{"plan","work"}.Contains(D.S(t,"id"))||last=="sit"&&D.S(t,"id")=="plan"||C.L(t,"context_after").Contains(last)||last!=""&&(C.L(t,"requires").Contains(Heard(entity,last))||C.L(t,"any_requires").Contains(Heard(entity,last)))||D.S(t,"id")=="reflection_lead")).OrderByDescending(t=>D.B(t,"contextual")).ToList();
            // The main conversation page must contain at least one permitted question,
            // including the first-night Lev exception when the normal work topic is blocked.
            if(topics.Count>0&&!topics.Any(t=>D.B(t,"contextual")))topics[0]["contextual"]=true;
            return topics;
        }
        public static List<Dictionary<string,object>> DoorQuestions(Dictionary<string,object> c,string character)
        {
            var questions=C.L(C.M(C.M(C.M(c,"narrative"),"characters"),character),"door_questions").Select(x=>D.Clone(D.Map(x))).ToList();
            if(character!="host"&&!questions.Any(q=>D.S(q,"id")=="identity"))
            {
                var person=C.L(c,"npcs").Select(D.Map).FirstOrDefault(n=>D.S(n,"id")==character)??C.Obj();
                questions.Add(C.Obj("id","identity","label","Как тебя зовут?","answer","«"+D.S(person,"name","Назову имя, когда услышу ваш голос")+"». Посетитель ждёт у закрытой двери.","topic","identity","identifies",true,"initial_context",true));
            }
            return questions;
        }
        public static string VisitorName(Dictionary<string,object> s,string id)
        {
            var npc=C.Npc(s,id);return id=="host"||D.B(npc,"door_identifies")||D.B(C.M(s,"flags"),"visitor_identified_"+id)||C.IsResident(npc)||D.B(C.M(s,"flags"),"admitted_"+id)?D.S(npc,"name","Посетитель"):D.S(npc,"gender")=="female"?"Незнакомая женщина":"Незнакомый мужчина";
        }
        public static bool DoorQuestionAllowed(Dictionary<string,object> s,string id,Dictionary<string,object> q)
        {
            var asked=C.L(C.M(C.M(s,"visitor_questions"),id),"asked");if(asked.Contains(D.S(q,"id")))return false;
            if(D.B(q,"identifies")&&(D.B(C.Npc(s,id),"door_identifies")||D.B(C.M(s,"flags"),"visitor_identified_"+id)))return false;
            return C.L(q,"requires_questions").All(x=>asked.Contains(x));
        }
        public static List<Dictionary<string,object>> DoorTopics(Dictionary<string,object> s,string id,IEnumerable<Dictionary<string,object>> questions)
        {
            string last=D.S(C.M(C.M(s,"visitor_questions"),id),"last_question");
            return questions.Where(q=>DoorQuestionAllowed(s,id,q)).Select(q=>C.Obj("id",D.S(q,"id"),"label",D.S(q,"label"),"asked",false,"contextual",last==""&&D.B(q,"initial_context")||C.L(q,"context_after").Contains(last)||D.S(q,"id")=="companion"&&id=="lev"&&last=="shelter")).OrderByDescending(q=>D.B(q,"contextual")).ToList();
        }
        public static string DoorAnswer(Dictionary<string,object> s,string id,Dictionary<string,object> q,string fallback)
        {
            if(D.B(q,"identifies"))C.M(s,"flags")["visitor_identified_"+id]=true;
            string answer=D.S(q,"answer",fallback);
            if(VisitorName(s,id).StartsWith("Незнаком",StringComparison.Ordinal))
            {string name=D.S(C.Npc(s,id),"name").Split(' ')[0];if(name!="")answer=answer.Replace(name,D.S(C.Npc(s,id),"gender")=="female"?"Женщина":"Мужчина");}
            return answer;
        }
        public static Dictionary<string,object> Answer(Dictionary<string,object> s,Dictionary<string,object> c,string entity,string topicId)
        {
            var person=ModernizationSystem.Entity(s,entity);string problem=QuestionProblem(s,entity,topicId);if(problem!="")return C.Obj("ok",false,"text",problem);
            var topic=C.L(Profile(s,c,entity),"topics").Select(D.Map).FirstOrDefault(t=>D.S(t,"id")==topicId&&Allowed(s,t,entity));
            if(topic==null)return C.Obj("ok",false,"text","Пока нет основания задать этот вопрос.");
            var f=C.M(s,"flags");bool repeated=D.B(f,Heard(entity,topicId));string text=D.S(topic,"reply"),memory=D.S(topic,"memory_flag"),matchedStatus="",matchedFlag="";
            foreach(var variant in C.L(topic,"variants").Select(D.Map))
            {
                string status=D.S(variant,"status"),flag=D.S(variant,"flag");if((status==""||D.S(person,"status")==status)&&(flag==""||D.B(f,flag))&&(D.S(variant,"after_topic")==""||D.B(f,Heard(entity,D.S(variant,"after_topic"))))) {text=D.S(variant,"reply",text);matchedStatus=status;matchedFlag=flag;break;}
            }
            if(memory!=""&&D.B(f,memory))text=D.S(topic,"remembered_reply",text);
            if(entity=="vera"&&topicId=="plan"&&D.B(f,"opening_arrival_reported")&&matchedStatus!="isolated")
            {
                bool powered=FirstDaysSystem.PowerOn(s)&&D.F(s,"generator")>10&&D.F(C.M(s,"resources"),"fuel")>0&&!D.B(f,"generator_failed");
                string prepared=D.S(topic,powered?"prepared_reply":"prepared_stopped_reply");
                if(prepared!="")text=prepared;
                else if(!powered||matchedFlag!="opening_arrival_reported")
                {
                    string speaker=D.S(person,"status")=="isolated"?"Вера отвечает через дверь. ":"Вера раскрывает блокнот. ";
                    text=speaker+"«Воду и топливо мы уже проверили, отчёт в бункер передали. "+(powered?"Генератор запущен. ":"Но двигатель сейчас остановлен — сначала вернём питание. ")+"Затем дослушаем местную сводку, проверим оба окна и договоримся о ночной смене. Путь для Дениса ещё нужно проверить; звать остальных наугад нельзя».";
                }
            }
            text=ResidenceAgreementSystem.TopicReply(s,entity,topicId,text);
            text=StoryMirrorSystem.TopicReply(s,entity,topicId,text);
            // Explain the active task, not every episode enabled for this campaign.
            // The physical interactions keep their own practical instructions.
            if(OpeningSystem.Active(s)&&entity=="vera"&&topicId=="plan")
            {
                string step=OpeningSystem.NextStep(s);
                if(NightPreparationSystem.Enabled(s)&&(step=="night_fuel"||step=="night_rations"))text+="\n\n"+NightPreparationSystem.Guide(s);
                if(StoryPumpSystem.Enabled(s)&&step=="night_pump")text+="\n\n"+StoryPumpSystem.Guide(s);
                if(StoryWaterSystem.Enabled(s)&&step=="night_water")text+="\n\n"+StoryWaterSystem.Guide(s);
                if(StoryTemperatureSystem.Enabled(s)&&step=="temperature")text+="\n\n"+StoryTemperatureSystem.Guide(s);
            }
            f[Heard(entity,topicId)]=true;f["conversation_last_"+entity]=topicId;
            string exclusive=D.S(topic,"exclusive_group");if(exclusive!="")f["conversation_group_"+entity+"_"+exclusive]=true;
            foreach(string key in C.L(topic,"flags_set").Select(Convert.ToString))f[key]=true;
            person["current_dialogue"]=C.Obj("text",text,"topic","question","question_id",topicId,"player_line",D.S(topic,"label"));
            StampCurrentDialogue(s,entity);
            if(!repeated)JournalSystem.Add(s,"conversation_"+entity+"_"+topicId,"rumor",D.S(person,"name"),text,D.S(topic,"journal_topic",topicId),D.S(topic,"claim"));
            return C.Obj("ok",true,"text",text,"player_line",D.S(topic,"label"),"time_cost",repeated?0:D.I(topic,"time_cost",3));
        }
        static string DialogueContext(Dictionary<string,object> s,string entity)
        {
            var person=ModernizationSystem.Entity(s,entity);var f=C.M(s,"flags");
            var task=C.L(s,"tasks").Select(D.Map).FirstOrDefault(t=>D.S(t,"npc")==entity)??C.Obj();
            var progress=C.Obj();
            foreach(var pair in f.OrderBy(x=>x.Key,StringComparer.Ordinal))
                if(PreparationFlags.Contains(pair.Key)||new[]{"opening_profile","opening_complete","generator_repaired","generator_failed","first_morning_observed"}.Contains(pair.Key)
                    ||pair.Key.StartsWith("story_",StringComparison.Ordinal)&&pair.Key.Contains("_"+entity+"_")
                    ||pair.Key=="story_active_"+entity||pair.Key=="story_visible_"+entity||pair.Key.StartsWith("narrative_hook_"+entity+"_",StringComparison.Ordinal))progress[pair.Key]=pair.Value;
            var mainline=C.M(s,"mainline_state");
            return Json.Stringify(C.Obj("version",1,"day",D.I(s,"day",1),"phase",Phase(s),"status",D.S(person,"status"),"task",D.S(person,"current_task"),"assignment",D.S(task,"id"),
                "tired",D.F(person,"health")<35||D.F(person,"fatigue")>75,"mainline",D.S(mainline,"stage"),"mainline_status",D.S(mainline,"status"),"mainline_completed",C.L(mainline,"completed"),"progress",progress));
        }
        /// <summary>Stamp only a newly written reply, after its action and time effects.</summary>
        public static void StampCurrentDialogue(Dictionary<string,object> s,string entity)
        {
            var current=C.M(ModernizationSystem.Entity(s,entity),"current_dialogue");
            if(current.Count>0){current["context"]=DialogueContext(s,entity);C.M(s,"flags").Remove("conversation_expired_"+entity);}
        }
        /// <summary>Old replies remain saved and in the journal; only matching context is presented as current speech.</summary>
        public static Dictionary<string,object> CurrentDialogue(Dictionary<string,object> s,Dictionary<string,object> c,string entity)
        {
            var person=ModernizationSystem.Entity(s,entity);var current=C.M(person,"current_dialogue");
            if(current.Count==0)return C.Obj();
            string signature=Json.Stringify(current),expiry="conversation_expired_"+entity;var flags=C.M(s,"flags");
            if(D.S(flags,expiry)==signature)return C.Obj();
            // Saves made before context stamps cannot establish when the speech was true.
            // Keep their history intact and present a fresh greeting conservatively.
            if(C.IsResident(person)&&D.S(current,"context")!=""&&D.S(current,"context")==DialogueContext(s,entity))return current;
            // Expiry belongs to the ledger: changing the reply map while rendering could
            // make an action wrapper mistake that change for a newly spoken answer.
            flags[expiry]=signature;return C.Obj();
        }
        public static string CurrentText(Dictionary<string,object> s,Dictionary<string,object> c,string entity)
        {return D.S(CurrentDialogue(s,c,entity),"text",Greeting(s,c,entity));}
        public static string Greeting(Dictionary<string,object> s,Dictionary<string,object> c,string entity)
        {
            var p=Profile(s,c,entity);var person=ModernizationSystem.Entity(s,entity);var f=C.M(s,"flags");
            if(D.S(person,"status")=="isolated")return D.S(p,"isolated",D.S(p,"greeting"));
            if(TaskSystem.Busy(s,entity)&&D.S(person,"current_task")!="watch")return D.S(p,"busy",D.S(person,"current_task")=="rest"?D.S(p,"tired","«Мне нужно немного отдохнуть. Поговорим после сна»."):"«Сейчас закончу поручение. Потом сможем поговорить».");
            if(D.F(person,"health")<35||D.F(person,"fatigue")>75)return D.S(p,"tired",D.S(p,"greeting"));
            if(D.S(person,"current_task")=="watch")return D.S(p,"watch_greeting","«Я на дежурстве, слушаю дом и дверь. Если есть короткий вопрос, спрашивайте».");
            if(entity=="vera")
            {
                if(D.I(s,"day")==2&&D.B(f,"first_morning_observed")&&(!TimeCycleSystem.Enabled(s)||Phase(s)=="morning"))
                    return D.S(f,"first_morning_vera_line",D.S(p,"morning_greeting","Вера держит блокнот у стола. «Первая ночь позади. Давай сверим, что изменилось в доме»."));
                if(D.I(s,"day")>1||D.B(f,"opening_complete")||PreparationFlags.Any(k=>D.B(f,k)))
                    return D.S(p,"prepared_greeting","Вера держит блокнот у кухонного стола. «Давай сверим, что изменилось в доме и что будем делать дальше».");
            }
            if(entity=="lev"&&D.B(f,"generator_repaired"))
                return FirstDaysSystem.GeneratorRunning(s)&&D.F(s,"generator")>10&&D.F(C.M(s,"resources"),"fuel")>0&&!D.B(f,"generator_failed")
                    ?D.S(p,"repaired_greeting","Лев прислушивается к работающему двигателю. «Теперь ход ровнее. Следите за топливом и скажите, если стук вернётся».")
                    :D.S(p,"stopped_greeting","Лев прислушивается к тишине в подвале. «Двигатель снова не даёт питание. Проверим причину и запас топлива».");
            if(entity=="lev"&&D.B(f,"lev_generator_guidance_heard"))return D.S(p,"guided_greeting","Лев стоит рядом с сумкой инструментов. «Порядок ремонта уже разобрали. Если остались вопросы о доме или ночных гостях, спрашивайте».");
            return D.S(p,"greeting",D.S(person,"description"));
        }
    }
}
