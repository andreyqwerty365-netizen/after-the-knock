using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    // Optional memories never own the clock, NPC placement or canonical chapter progression.
    public static class HouseMemorySystem
    {
        static readonly string[] Rooms={"bedroom","kitchen","infirmary","storage","basement"};
        static readonly string[] JournalKinds={"observation","fact","rumor","document","contradiction"};
        static readonly string[] OperationPeople={"lev","nina","pavel"};
        static bool OperationRole(Dictionary<string,object> flags,string id)=>D.S(flags,id=="lev"?"mainline_kitchen_guard":id=="pavel"?"mainline_radio_guard":"mainline_rescue_escort")== (id=="nina"?"hero,vera,nina":id);
        static Dictionary<string,object> Definition(Dictionary<string,object> content)=>C.M(content,"house_memory");
        static Dictionary<string,object> Memory(Dictionary<string,object> state)=>C.M(state,"house_memory_state");
        static List<Dictionary<string,object>> Entries(Dictionary<string,object> content)=>C.L(Definition(content),"entries").Select(D.Map).ToList();
        static Dictionary<string,object> Entry(Dictionary<string,object> content,string id)=>Entries(content).FirstOrDefault(e=>D.S(e,"id")==id);
        static bool Whole(object value,int min,int max)=>C.Number(value)&&Convert.ToDouble(value)==Math.Floor(Convert.ToDouble(value))&&Convert.ToDouble(value)>=min&&Convert.ToDouble(value)<=max;
        static bool Flag(string name)=>name.StartsWith("house_memory_",StringComparison.Ordinal)||name=="story_contract_observed";
        static bool SafeEffects(Dictionary<string,object> entry,Dictionary<string,object> choice)
        {
            if(!(D.Get(choice,"cost") is Dictionary<string,object>)||C.M(choice,"cost").Count!=0||!Whole(D.Get(choice,"time_cost"),0,5))return false;
            var effects=C.M(choice,"effects");if(effects.Keys.Any(k=>!new[]{"flags","npcs","player"}.Contains(k)))return false;
            if(C.M(effects,"flags").Any(p=>!Flag(p.Key)||!(p.Value is bool)))return false;
            foreach(var npc in C.M(effects,"npcs"))
            {
                if(!C.M(entry,"people").ContainsKey(npc.Key)||!(npc.Value is Dictionary<string,object>))return false;
                foreach(var delta in D.Map(npc.Value))if(!new[]{"health","fatigue","trust","hunger"}.Contains(delta.Key)||!C.Number(delta.Value)||Math.Abs(Convert.ToDouble(delta.Value))>5||delta.Key=="health"&&Convert.ToDouble(delta.Value)<0)return false;
            }
            return C.M(effects,"player").All(p=>p.Key=="fatigue"&&C.Number(p.Value)&&Math.Abs(Convert.ToDouble(p.Value))<=5);
        }
        public static void Register(Dictionary<string,object> content,Dictionary<string,object> definition)
        {
            if(definition.Count==0)return; // Optional file absent in an older checkout.
            if(!Whole(D.Get(definition,"version"),1,1)||!(D.Get(definition,"entries") is List<object>))throw new ArgumentException("Invalid house-memory definition.");
            var ids=new HashSet<string>();
            foreach(var entry in C.L(definition,"entries").Select(D.Map))
            {
                string id=D.S(entry,"id");var choices=C.L(entry,"choices").Select(D.Map).ToList();
                if(id==""||!ids.Add(id)||!Rooms.Contains(D.S(entry,"room"))||new[]{"title","body","source","kind"}.Any(k=>D.S(entry,k)=="")||choices.Count==0||!Whole(D.Get(entry,"day_min"),1,10000)||!Whole(D.Get(entry,"day_max"),D.I(entry,"day_min"),10000))throw new ArgumentException("Invalid house-memory entry: "+id);
                if(C.M(entry,"people").Any(p=>!(p.Value is List<object>)||D.List(p.Value).Count!=1||Convert.ToString(D.List(p.Value)[0])!="resident"))throw new ArgumentException("Optional scenes require actual residents: "+id);
                if(D.B(entry,"follow_person")&&C.M(entry,"people").Count==0)throw new ArgumentException("Missing scene participant: "+id);
                if(!JournalKinds.Contains(D.S(entry,"journal_kind","observation"))||choices.Select(c=>D.S(c,"id")).Distinct().Count()!=choices.Count||choices.Any(c=>D.S(c,"id")==""||D.S(c,"text")==""||D.S(c,"result")==""||!JournalKinds.Contains(D.S(c,"journal_kind",D.S(entry,"journal_kind","observation")))||!SafeEffects(entry,c)))throw new ArgumentException("Invalid or unsafe house-memory choice: "+id);
            }
            foreach(var entry in C.L(definition,"entries").Select(D.Map))if(entry.ContainsKey("after_entry")&&(!(D.Get(entry,"after_entry") is string)||!ids.Contains(D.S(entry,"after_entry"))||D.S(entry,"after_entry")==D.S(entry,"id")||!Whole(D.Get(entry,"wait_minutes"),0,5)))throw new ArgumentException("Invalid observation dependency: "+D.S(entry,"id"));
            foreach(var ending in C.L(definition,"state_epilogues").Select(D.Map))if(D.S(ending,"id")==""||D.S(ending,"text")==""||C.M(ending,"flags").Any(f=>!(f.Value is bool)&&!(f.Value is string))||C.L(ending,"completed").Concat(C.L(ending,"not_completed")).Any(x=>!(x is string)))throw new ArgumentException("Invalid house-memory ending.");
            content["house_memory"]=D.Clone(definition);
        }
        static string EntryProblem(Dictionary<string,object> state,Dictionary<string,object> entry,string room)
        {
            if(!MainlineSystem.Enabled(state)||OpeningSystem.Active(state))return "Сначала закончу первую ночь и подготовку дома.";
            var f=C.M(state,"flags");
            if(D.S(state,"ending")!="")return "Я уже закончил эту главу.";
            if(D.S(state,"visitor")!=""||C.M(state,"pending_event").Count>0||D.B(f,"mainline_host_waiting")&&!D.B(f,"mainline_host_deferred"))return "Сначала отвечу на стук и разберусь с текущей встречей.";
            if(D.B(f,"mainline_operation_active"))return "Сейчас я с группой снаружи. Вернусь к этому в доме.";
            if(C.L(Memory(state),"completed").Contains(D.S(entry,"id")))return "Я уже записал этот случай.";
            int day=D.I(state,"day");if(day<D.I(entry,"day_min")||day>D.I(entry,"day_max"))return "Для этого случая сейчас не подходит время.";
            if(C.L(entry,"requires").Any(k=>!D.B(f,Convert.ToString(k)))||C.L(entry,"excludes").Any(k=>D.B(f,Convert.ToString(k))))return "Сначала получу сведения, на которые опирается эта проверка.";
            if(entry.ContainsKey("after_entry"))
            {
                string previous=D.S(entry,"after_entry");if(!C.L(Memory(state),"completed").Contains(previous))return "Сначала запишу исходное наблюдение у этого предмета.";
                var journal=C.L(state,"journal").Select(D.Map).FirstOrDefault(j=>D.S(j,"id")=="house_memory_"+previous);if(journal==null)return "Исходное наблюдение ещё не записано.";
                int observed=(D.I(journal,"day",1)-1)*1440+D.I(journal,"minute");
                if(!StoryProgressionSystem.Enabled(state)&&C.Now(state)-observed<D.I(entry,"wait_minutes"))return "Дам контрольной метке время: результат ещё рано проверять.";
            }
            string place=D.S(entry,"room");var people=C.M(entry,"people");
            if(D.B(entry,"follow_person"))place=D.S(ModernizationSystem.Entity(state,people.Keys.First()),"location");
            if(!Rooms.Contains(room)||room!=place)return "Подойду к месту этого случая.";
            foreach(var actor in people)
            {
                var person=ModernizationSystem.Entity(state,actor.Key);
                if(!D.List(actor.Value).Contains(D.S(person,"status"))||D.S(person,"location")!=room||TaskSystem.Busy(state,actor.Key)||D.S(person,"current_task")!="")return "Собеседник сейчас занят или находится в другом месте.";
                if(C.L(entry,"known").Contains(actor.Key)&&!(actor.Key=="vera"&&D.B(f,"opening_vera"))&&!MainlineKnowledgeSystem.Known(state,actor.Key))return "Сначала познакомлюсь с этим человеком.";
            }
            return "";
        }
        static string ChoiceProblem(Dictionary<string,object> state,Dictionary<string,object> choice)
        {
            if(!StoryProgressionSystem.Enabled(state)&&TimeCycleSystem.Enabled(state)&&TimeCycleSystem.Remaining(state)<D.I(choice,"time_cost"))return "До конца смены не успею. Вернусь после отдыха.";
            return "";
        }
        public static List<Dictionary<string,object>> Snapshot(Dictionary<string,object> state,Dictionary<string,object> content,string room)
        {
            var list=new List<Dictionary<string,object>>();if(!Validate(state,content))return list;
            foreach(var authored in Entries(content))
            {
                if(EntryProblem(state,authored,room)!="")continue;
                var entry=D.Clone(authored);entry["room"]=room;
                foreach(var choice in C.L(entry,"choices").Select(D.Map)){string problem=ChoiceProblem(state,choice);choice["available"]=problem=="";choice["problem"]=problem;}
                list.Add(entry);
            }
            return list;
        }
        public static string Problem(Dictionary<string,object> state,Dictionary<string,object> content,string id,string choice,string room)
        {
            if(!Validate(state,content))return "Записи дома повреждены; этот случай пока не открою.";
            var entry=Entry(content,id);if(entry==null)return "Такого случая в моих записях нет.";
            string problem=EntryProblem(state,entry,room);if(problem!="")return problem;
            var option=C.L(entry,"choices").Select(D.Map).FirstOrDefault(c=>D.S(c,"id")==choice);
            return option==null?"Такого ответа здесь нет.":ChoiceProblem(state,option);
        }
        static Dictionary<string,object> Ensure(Dictionary<string,object> state)
        {
            if(!state.ContainsKey("house_memory_state"))state["house_memory_state"]=C.Obj("version",1,"completed",new List<object>(),"decisions",C.Obj(),"mainline",C.Obj());
            return Memory(state);
        }
        public static Dictionary<string,object> Act(Dictionary<string,object> state,Dictionary<string,object> content,string id,string choice,string room)
        {
            string problem=Problem(state,content,id,choice,room);if(problem!="")return C.Obj("ok",false,"error",problem,"result","","time_cost",0,"cost",C.Obj());
            var entry=Entry(content,id);var option=C.L(entry,"choices").Select(D.Map).First(c=>D.S(c,"id")==choice);var effects=C.M(option,"effects");
            foreach(var flag in C.M(effects,"flags"))C.M(state,"flags")[flag.Key]=flag.Value;
            foreach(var actor in C.M(effects,"npcs"))foreach(var delta in D.Map(actor.Value))C.Add(ModernizationSystem.Entity(state,actor.Key),delta.Key,Convert.ToDouble(delta.Value),0,100);
            foreach(var delta in C.M(effects,"player"))C.Add(C.M(state,"player"),delta.Key,Convert.ToDouble(delta.Value),0,100);
            var memory=Ensure(state);C.L(memory,"completed").Add(id);C.M(memory,"decisions")[id]=choice;
            string result=D.S(option,"result");JournalSystem.Add(state,"house_memory_"+id,D.S(option,"journal_kind",D.S(entry,"journal_kind","observation")),D.S(entry,"source"),result,"house_memory",id);
            return C.Obj("ok",true,"error","","result",result,"time_cost",D.I(option,"time_cost"),"cost",D.Clone(C.M(option,"cost")),"effects",D.Clone(effects),"id",id,"choice",choice);
        }
        public static void AfterMainline(Dictionary<string,object> state,Dictionary<string,object> content,Dictionary<string,object> stage,Dictionary<string,object> option)
        {
            if(!Validate(state,content))return;
            string stageId=D.S(stage,"id"),actionId=D.S(option,"id"),key=stageId+":"+actionId;
            var completed=C.L(C.M(state,"mainline_state"),"completed");if(!completed.Contains(key))return;
            if(C.M(Definition(content),"mainline_epilogues").ContainsKey(key))C.M(Ensure(state),"mainline")[stageId]=actionId;
            var flags=C.M(state,"flags");
            if(key=="rescue_return:return_with_three"&&completed.Contains("rescue_departure:begin_rescue")&&D.B(flags,"mainline_rescue_returned")&&!Memory(state).ContainsKey("operation_agreements"))
            {
                var agreements=C.Obj();foreach(string id in OperationPeople){string value=D.S(flags,"residence_agreement_"+id);if(OperationRole(flags,id)&&new[]{"resident","outside","isolated"}.Contains(value))agreements[id]=value;}
                Ensure(state)["operation_agreements"]=agreements;
                JournalSystem.Add(state,"house_memory_operation_agreements","observation","Возвращение группы · роли участников и прежние договорённости о доме","Я записываю условия проживания участников отдельно от помощи в операции. Работу на посту, у радио и сопровождение людей не принимаю за новое согласие на вселение.","house_memory","operation_agreements");
            }
        }
        public static string Epilogue(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!Validate(state,content))return "";var parts=new List<string>();var memory=Memory(state);
            foreach(var raw in C.L(memory,"completed"))
            {
                string id=Convert.ToString(raw),answer=D.S(C.M(memory,"decisions"),id);var entry=Entry(content,id);
                var choice=C.L(entry,"choices").Select(D.Map).First(c=>D.S(c,"id")==answer);string text=D.S(choice,"epilogue");if(text!="")parts.Add(text);
            }
            foreach(var saved in C.M(memory,"mainline")){string text=D.S(C.M(Definition(content),"mainline_epilogues"),saved.Key+":"+Convert.ToString(saved.Value));if(text!="")parts.Add(text);}
            var flags=D.Clone(C.M(state,"flags"));var completed=C.L(C.M(state,"mainline_state"),"completed");
            if(memory.ContainsKey("operation_agreements"))foreach(string id in OperationPeople)flags["residence_agreement_"+id]=D.S(C.M(memory,"operation_agreements"),id);
            foreach(var ending in C.L(Definition(content),"state_epilogues").Select(D.Map))
                if(C.M(ending,"flags").All(f=>Equals(D.Get(flags,f.Key),f.Value))&&C.L(ending,"completed").All(completed.Contains)&&!C.L(ending,"not_completed").Any(completed.Contains))parts.Add(D.S(ending,"text"));
            return string.Join("\n\n",parts);
        }
        public static bool Validate(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!state.ContainsKey("house_memory_state"))return true;if(!(D.Get(state,"house_memory_state") is Dictionary<string,object>))return false;
            var memory=Memory(state);if(!Whole(D.Get(memory,"version"),1,1)||!(D.Get(memory,"completed") is List<object>)||!(D.Get(memory,"decisions") is Dictionary<string,object>)||!(D.Get(memory,"mainline") is Dictionary<string,object>))return false;
            var completed=C.L(memory,"completed");var decisions=C.M(memory,"decisions");
            if(completed.Count!=decisions.Count||completed.Any(x=>!(x is string))||completed.Distinct().Count()!=completed.Count)return false;
            foreach(var raw in completed)
            {
                string id=(string)raw;var entry=Entry(content,id);if(entry==null||!(D.Get(decisions,id) is string))return false;
                var choice=C.L(entry,"choices").Select(D.Map).FirstOrDefault(c=>D.S(c,"id")==D.S(decisions,id));if(choice==null)return false;
                if(C.M(C.M(choice,"effects"),"flags").Any(f=>!Equals(D.Get(C.M(state,"flags"),f.Key),f.Value)))return false;
                if(!C.L(state,"journal").Select(D.Map).Any(j=>D.S(j,"id")=="house_memory_"+id))return false;
            }
            foreach(var decision in C.M(memory,"mainline"))
            {
                string key=decision.Key+":"+Convert.ToString(decision.Value);if(!(decision.Value is string)||!C.M(Definition(content),"mainline_epilogues").ContainsKey(key)||!C.L(C.M(state,"mainline_state"),"completed").Contains(key))return false;
            }
            if(memory.ContainsKey("operation_agreements"))
            {
                if(!(D.Get(memory,"operation_agreements") is Dictionary<string,object>)||!C.L(C.M(state,"mainline_state"),"completed").Contains("rescue_departure:begin_rescue")||!C.L(C.M(state,"mainline_state"),"completed").Contains("rescue_return:return_with_three")||!C.L(state,"journal").Select(D.Map).Any(j=>D.S(j,"id")=="house_memory_operation_agreements"))return false;
                foreach(var saved in C.M(memory,"operation_agreements"))if(!OperationPeople.Contains(saved.Key)||!(saved.Value is string)||!new[]{"resident","outside","isolated"}.Contains((string)saved.Value)||!OperationRole(C.M(state,"flags"),saved.Key))return false;
            }
            return true;
        }
    }
}
