using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    /// <summary>Housing is an explicit agreement, independent of temporary story participation.</summary>
    public static class ResidenceAgreementSystem
    {
        static readonly string[] Helpers={"lev","nina","pavel"};
        static readonly string[] Agreements={"resident","outside","isolated","refused"};
        static readonly string[] OperationPlaces={"upper_route","kitchen_post","hall_radio","bunker"};
        static readonly string[] AfterDeparture={"bunker_entrance","denis_evidence","denis_decision","bunker_group","bunker_supplies","rescue_return","nina_injury","enforce_contract","pavel_evidence","pavel_exile","denis_after","morning_recovery","after_round"};
        static string Key(string id)=>"residence_agreement_"+id;
        static bool Enabled(Dictionary<string,object> state)=>state!=null&&MainlineSystem.Enabled(state);
        static bool HasDeparted(Dictionary<string,object> state)
        {
            var flags=C.M(state,"flags");
            return D.B(flags,"mainline_rescue_started")||D.B(flags,"mainline_operation_active")||D.B(flags,"mainline_rescue_returned")
                ||AfterDeparture.Contains(D.S(C.M(state,"mainline_state"),"stage"))
                ||C.L(C.M(state,"mainline_state"),"completed").Contains("rescue_departure:begin_rescue");
        }

        /// <summary>Seed old saves only while their actual pre-operation placement is still authoritative.</summary>
        public static void Capture(Dictionary<string,object> state)
        {
            if(!Enabled(state)||HasDeparted(state))return;
            var flags=C.M(state,"flags");
            foreach(string id in Helpers)
            {
                if(Agreements.Contains(D.S(flags,Key(id))))continue;
                string status=D.S(ModernizationSystem.Entity(state,id),"status");
                if(Agreements.Contains(status))flags[Key(id)]=status;
            }
        }

        /// <summary>Call only after an actual successful door choice; incidental NPC patches cannot admit anyone.</summary>
        public static void RecordDecision(Dictionary<string,object> state,string id,string action)
        {
            if(!Enabled(state)||!Helpers.Contains(id))return;
            string agreed=action=="door_admit"?"resident":action=="door_isolate"?"isolated":action=="door_supply"?"outside":action=="door_refuse"?"refused":"";
            if(agreed!="")C.M(state,"flags")[Key(id)]=agreed;
        }

        /// <summary>Apply after authored effects and before placement normalization. Health and trust effects stay intact.</summary>
        public static void Restore(Dictionary<string,object> state,string stageId,string actionId)
        {
            if(!Enabled(state))return;
            var flags=C.M(state,"flags");
            foreach(string id in Helpers)
                if(actionId=="contact_"+id&&D.S(ModernizationSystem.Entity(state,id),"status")=="outside")flags[Key(id)]="outside";
            if(actionId=="expel_pavel"&&D.S(ModernizationSystem.Entity(state,"pavel"),"status")=="refused")flags[Key("pavel")]="refused";
            foreach(string id in Helpers)
            {
                string agreed=D.S(flags,Key(id));if(agreed!="outside"&&agreed!="isolated")continue;
                var person=ModernizationSystem.Entity(state,id);string status=D.S(person,"status");
                if(person.Count==0||status=="dead"||status=="refused")continue;
                person["status"]=agreed;person.Remove("room_slot");
                // Escorted operation locations describe the present action, not permission to live in the house.
                if(!D.B(flags,"mainline_operation_active"))person["location"]=agreed=="isolated"?"storage":"outside";
            }
        }

        /// <summary>Placement hook: an isolated person can accompany the group under supervision.</summary>
        public static bool IsEscortedParticipant(Dictionary<string,object> state,Dictionary<string,object> person)
        {
            if(!Enabled(state)||person==null||!D.B(C.M(state,"flags"),"mainline_operation_active"))return false;
            string id=D.S(person,"entity_id",D.S(person,"id")),agreement=D.S(C.M(state,"flags"),Key(id));
            return Helpers.Contains(id)&&(agreement=="outside"||agreement=="isolated")&&D.S(person,"status")==agreement&&OperationPlaces.Contains(D.S(person,"location"));
        }

        static string PlacementNote(Dictionary<string,object> state)
        {
            var notes=new List<string>();
            foreach(string id in Helpers)
            {
                var person=ModernizationSystem.Entity(state,id);string status=D.S(person,"status");
                if(person.Count==0||status=="dead"||status=="refused")continue;
                string agreement=D.S(C.M(state,"flags"),Key(id));
                if(!Agreements.Contains(agreement))agreement=status;
                string name=id=="lev"?"Лев":id=="nina"?"Нина":"Павел";
                if(agreement=="outside")notes.Add(name+" помогает снаружи; жильё не обещано.");
                if(agreement=="isolated")notes.Add(name+" помогает под присмотром и остаётся в изоляции.");
            }
            return string.Join(" ",notes);
        }

        /// <summary>Replace only authored housing headcounts contradicted by an explicit helper agreement.</summary>
        public static string ResultText(Dictionary<string,object> state,string stageId,string text)
        {
            if(!Enabled(state)||string.IsNullOrEmpty(text))return text;
            string note=PlacementNote(state);if(note=="")return text;
            if(stageId=="pavel_useful")return text.Replace("Расчёт на шестерых","Расчёт по согласованным порциям");
            if(stageId=="mark_confirm")
            {
                string replacement="Список жильцов и помощников веду раздельно. "+note;
                return text.Replace("В доме остаются пятеро с вами: Вера, Лев, Нина и Павел.",replacement)
                    .Replace("В доме остаются пятеро со мной: Вера, Лев, Нина и Павел.",replacement)
                    .Replace("В доме остаёмся пятеро: я, Вера, Лев, Нина и Павел.",replacement);
            }
            if(stageId=="rescue_return")
            {
                string replacement="Денис, Михаил и Ольга приняты в дом. "+note;
                return text.Replace("В доме теперь восемь с героем.",replacement)
                    .Replace("Со мной в доме теперь восемь человек.",replacement);
            }
            if(stageId=="after_round")
            {
                string replacement="Трое спасённых живут в доме. "+note;
                return text.Replace("на шестерых рядом","на тех, кто рядом")
                    .Replace("Вместе с вами в доме теперь семь человек.",replacement)
                    .Replace("Вместе со мной в доме теперь семь человек.",replacement);
            }
            if(stageId=="pavel_exile")return text.Replace("В доме остаются семь с героем.","Павел ушёл; состав жильцов и помощников отмечен в списке. "+note);
            return text;
        }

        /// <summary>Persist only this step's unchanged authored text; preserve edited history and other sources.</summary>
        public static string ReconcileResult(Dictionary<string,object> state,string stageId,string authoredText)
        {
            string result=ResultText(state,stageId,authoredText);if(!Enabled(state))return result;
            if(stageId=="rescue_return"||stageId=="pavel_exile"||stageId=="morning_recovery"||stageId=="after_round")
            {
                // Isolation is physical presence in the house, not admission to ordinary living quarters.
                int occupants=1+ModernizationSystem.AllEntities(state).Count(C.IsResident);
                C.M(state,"flags")["mainline_seven_in_house"]=occupants==7;
            }
            if(string.IsNullOrEmpty(authoredText))return result;
            var progress=C.M(state,"mainline_state");string storedText=D.S(progress,"last_text");
            bool storedIsCurrent=(C.L(progress,"completed").Select(Convert.ToString).LastOrDefault()??"").StartsWith(stageId+":",StringComparison.Ordinal);
            // ResultText can resolve an updated return time; archives retain their own source timestamp.
            string storedResult=storedIsCurrent?ResultText(state,stageId,storedText):storedText;
            if(storedText==authoredText)progress["last_text"]=result;
            else if(storedIsCurrent&&storedResult!=storedText)progress["last_text"]=storedResult;
            string prefix="mainline_"+stageId+":";
            foreach(var entry in C.L(state,"journal").Select(D.Map).Where(x=>D.S(x,"id").StartsWith(prefix,StringComparison.Ordinal)))
                foreach(string field in new[]{"text","content"})
                {
                    string value=D.S(entry,field);if(value==authoredText)entry[field]=result;
                    else if(storedIsCurrent&&value==storedText)entry[field]=storedResult;
                }
            if(stageId=="after_round"&&D.S(state,"ending")=="mainline_round")
            {
                string endingText=D.S(state,"ending_text");if(endingText==authoredText)state["ending_text"]=result;
                else if(storedIsCurrent&&endingText==storedText)state["ending_text"]=storedResult;
                else if(D.I(C.M(state,"flags"),"mainline_rescue_appointment_at")>0)
                {
                    // Apply stores the authored ending; ResultText already formats a rescheduled rescue day.
                    string resolvedDay=(MainlineSystem.RescueAppointment(state)/1440+2)+"-го дня";
                    if(endingText.Replace("четырнадцатого дня",resolvedDay)==authoredText)state["ending_text"]=result;
                }
            }
            return result;
        }

        static bool MarkDied(Dictionary<string,object> state)=>D.S(ModernizationSystem.Entity(state,"mark"),"status")=="dead"||D.B(C.M(state,"flags"),"mainline_mark_dead");
        static bool ThreeReturned(Dictionary<string,object> state)=>D.B(C.M(state,"flags"),"mainline_three_rescued")
            ||new[]{"denis","mikhail","olga"}.All(id=>C.IsResident(ModernizationSystem.Entity(state,id)));

        /// <summary>Resolve only affected present-tense topics; archived replies and other authored topics stay untouched.</summary>
        public static string TopicReply(Dictionary<string,object> state,string entity,string topic,string existingReply)
        {
            if(!Enabled(state))return existingReply;
            if(entity=="vera"&&ThreeReturned(state))
            {
                if(topic=="bunker")return "Вера оставляет на карте два имени. «Сергей и Раиса остались в бункере. Денис, Михаил и Ольга уже здесь. Воду, еду, карту и рабочую рацию им оставили; следующий вызов проверим в оговорённое окно. Немедленного возвращения мы не обещали. Сначала узнаем, что им сейчас нужно, и проверим путь».";
                if(topic=="followup_04")return "«Теперь в бункере двое: Сергей и Раиса. Денис, Михаил и Ольга уже с нами». Вера сверяет имена на карте. «Хочу проверить следующий сеанс и записать, сколько запаса у оставшихся. Старый список больше не годится».";
                if(topic=="followup_05")return "«Сергей и Раиса знают верхнюю тропу и сами решили остаться. Мы не обещали, что вернёмся сразу». Вера отмечает время связи. «В следующем сеансе спросим о воде и самочувствии. Новое обещание дадим только после проверки пути».";
            }
            if(entity=="nina"&&MarkDied(state))
            {
                if(topic=="mark")return "Нина кладёт ладонь на рисунок поста. «Марк помогал. Иногда решал за всех, кого пускать через ворота. Теперь он погиб, и нового ответа уже не будет. Сохраним то, что он успел рассказать, и отдельно то, что видела я».";
                if(topic=="followup_04")return "«Марк погиб. Остались его рисунок и прежний рассказ о воротах». Нина открывает тетрадь. «Сверим с тем, что я видела со стороны лазарета. Где записи не хватает, оставим пробел. За него новых ответов придумывать не станем».";
            }
            return existingReply;
        }

        /// <summary>Keep scene identity, costs, choices and effects; change only the now-impossible interview.</summary>
        public static Dictionary<string,object> ResolveScene(Dictionary<string,object> state,string npcId,Dictionary<string,object> scene)
        {
            if(!Enabled(state)||npcId!="nina"||scene==null||D.S(scene,"id")!="nina_04"||!MarkDied(state))return scene;
            var resolved=D.Clone(scene);
            resolved["opening"]="Нина кладёт рядом рисунок Марка и медицинскую тетрадь. «Марк погиб. Про ворота остался его прежний рассказ: вода уже входила во двор. Я видела другую сторону, у лазарета. Теперь сверим записи. Спросить его ещё раз уже нельзя».";
            foreach(var choice in C.L(resolved,"choices").Select(D.Map))
            {
                if(D.S(choice,"id")=="listen")
                {
                    choice["text"]="Сверим его запись с твоими воспоминаниями";
                    choice["npc_reply"]="«Да. Запись оставим рядом с моими словами. Марк уже не сможет уточнить ответ. Я скажу только то, что видела сама; где не уверена, так и пометим».";
                    choice["result"]="Сопоставляю сохранённый рассказ Марка с воспоминаниями Нины. Отдельно отмечаю сведения, которые уже нельзя уточнить у него.";
                }
                else if(D.S(choice,"id")=="act")
                {
                    choice["text"]="Восстановим порядок по сохранённым местам и записям";
                    choice["npc_reply"]="«Отметим машину, ворота и лестницу к школе. На рисунке Марка есть его место у будки, я покажу своё у лазарета. Если точного времени нет, оставим промежуток».";
                    choice["result"]="Отмечаю машину, ворота и лестницу к школе. Сохраняю отдельно положение Марка на его рисунке и место, откуда наблюдала Нина.";
                }
            }
            return resolved;
        }
    }
}
