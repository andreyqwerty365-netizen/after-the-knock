using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    /// <summary>Persisted presentation facts and authored incident selection. No clocks run during reading.</summary>
    public static class ModernizationSystem
    {
        public static readonly string[] Families={"generator","supplies","voice","reflection","neighbor","return"};
        static readonly Dictionary<string,string[]> Defaults=new Dictionary<string,string[]>
        {
            {"generator",new[]{"loose_mount","fuel_feed","line_overload"}},
            {"supplies",new[]{"broken_seal","wrong_count","damp_package"}},
            {"voice",new[]{"wall_voice","radio_tail","borrowed_name"}},
            {"reflection",new[]{"delayed_hand","remaining_shadow","wrong_angle"}},
            {"neighbor",new[]{"late_reply","extra_flash","silent_window"}},
            {"return",new[]{"normal_return","borrowed_voice","borrowed_memory"}}
        };
        public static void Initialize(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!state.ContainsKey("entities"))state["entities"]=C.Obj();
            foreach(var pair in C.M(state,"npcs"))
            {
                var npc=D.Map(pair.Value);npc["entity_id"]=pair.Key;npc["character_id"]=pair.Key;
            }
            if(state.ContainsKey("modernization"))return;
            int seed=new Random().Next(1,int.MaxValue);var random=new Random(seed);var variants=C.Obj();
            foreach(string family in Families)
            {
                var authored=Variants(content,family);string[] candidates=authored.Count>0?authored.Select(v=>D.S(v,"id")).ToArray():Defaults[family];
                variants[family]=candidates[random.Next(candidates.Length)];
            }
            state["modernization"]=C.Obj("version",1,"seed",seed,"variants",variants,"preparations",C.Obj(),"returning",C.Obj(),"returns",new List<object>(),"incidents",new List<object>(),"investigations",C.Obj(),"world_changes",C.Obj(),"completed_sessions",new List<object>(),"next_auto_slot",1,"entity_serial",0);
        }
        public static List<Dictionary<string,object>> Variants(Dictionary<string,object> content,string family)
        {
            var definition=C.L(C.M(content,"modernization"),"variant_families").Select(D.Map).FirstOrDefault(f=>D.S(f,"id")==family)??C.Obj();
            return C.L(definition,"variants").Select(D.Map).ToList();
        }
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state,Dictionary<string,object> content,string family)
        {
            string id=D.S(C.M(C.M(state,"modernization"),"variants"),family);var selected=Variants(content,family).FirstOrDefault(v=>D.S(v,"id")==id);
            return selected==null?C.Obj("id",id,"family",family):D.Clone(selected);
        }
        internal static Dictionary<string,object> Entity(Dictionary<string,object> state,string entityId)
        {
            var original=C.Npc(state,entityId);return original.Count>0?original:C.M(C.M(state,"entities"),entityId);
        }
        internal static IEnumerable<Dictionary<string,object>> AllEntities(Dictionary<string,object> state)
        {return C.M(state,"npcs").Values.Concat(C.M(state,"entities").Values).Select(D.Map);}
        internal static Dictionary<string,object> PublicEntity(Dictionary<string,object> entity)
        {
            // Public snapshots deliberately build an allowlist: copied records can contain private origin.
            var result=C.Obj();foreach(string key in new[]{"id","entity_id","character_id","name","role","description","age","gender","health","fatigue","trust","hunger","status","location","room_slot","current_task","portrait","skills","dialogue","current_dialogue","pose_lines"})
                if(entity.ContainsKey(key))result[key]=D.Get(entity,key);
            return D.Clone(result);
        }
        public static Dictionary<string,object> InvestigationSnapshot(Dictionary<string,object> state,Dictionary<string,object> content,string family)
        {
            if(!Families.Contains(family))return C.Obj();var variant=Snapshot(state,content,family);var record=C.M(C.M(C.M(state,"modernization"),"investigations"),family);
            return C.Obj("family",family,"title",D.S(variant,"title"),"observed",D.B(record,"observed"),"probed",D.B(record,"probed"),"probe",D.S(variant,"probe"),"clue",D.B(record,"observed")?D.S(variant,"clue"):"","result",D.B(record,"probed")?D.S(variant,"result"):"","evidence_id",D.S(record,"evidence_id"));
        }
        internal static string InvestigationProblem(Dictionary<string,object> state,Dictionary<string,object> content,string action,Dictionary<string,object> payload)
        {
            if(action=="mark_object")
            {
                string target=D.S(payload,"object");if(!new[]{"generator","storage"}.Contains(target))return "Отметить можно крепление генератора или шкаф с запасами.";
                if(D.B(C.M(C.M(state,"modernization"),"world_changes"),target=="generator"?"generator_marked":"storage_sealed"))return "Вы уже поставили здесь отметку. Запись есть в журнале.";return "";
            }
            string family=D.S(payload,"family");if(!Families.Contains(family))return "Неизвестная группа наблюдений.";
            var variant=Snapshot(state,content,family);if(D.S(variant,"clue")==""||D.S(variant,"result")=="")return "Для этой проверки ещё не подготовлено наблюдение.";
            var record=C.M(C.M(C.M(state,"modernization"),"investigations"),family);
            if(action=="variant_observe"&&D.B(record,"observed"))return "Это наблюдение уже записано. Теперь его можно проверить.";
            if(action=="variant_probe"&&!D.B(record,"observed"))return "Сначала осмотрите предмет и запишите, что именно требует проверки.";
            if(action=="variant_probe"&&D.B(record,"probed"))return "Результат этой проверки уже есть в журнале.";return "";
        }
        internal static string InvestigationApply(Dictionary<string,object> state,Dictionary<string,object> content,string action,Dictionary<string,object> payload)
        {
            var progress=C.M(state,"modernization");var world=C.M(progress,"world_changes");
            if(action=="mark_object")
            {
                string target=D.S(payload,"object");world[target=="generator"?"generator_marked":"storage_sealed"]=true;
                string markText=target=="generator"?"Вы провели метку через крепление и корпус генератора. Если крепление тронут, линии перестанут совпадать.":"Вы опечатали шкаф одной нитью и записали узел. Повторный осмотр покажет, открывали ли дверцу.";
                JournalSystem.Add(state,"mark_"+target,"observation",target=="generator"?"Генератор":"Шкаф с запасами",markText);return markText;
            }
            string family=D.S(payload,"family");var variant=Snapshot(state,content,family);string variantId=D.S(variant,"id");
            if(!progress.ContainsKey("investigations"))progress["investigations"]=C.Obj();var records=C.M(progress,"investigations");
            if(!records.ContainsKey(family))records[family]=C.Obj("variant",variantId,"observed",false,"probed",false,"observed_at",0,"probed_at",0,"evidence_id","");var record=C.M(records,family);
            bool probe=action=="variant_probe";record[probe?"probed":"observed"]=true;record[probe?"probed_at":"observed_at"]=C.Now(state);
            string text=D.S(variant,probe?"result":"clue"),evidenceId="variant_"+family+"_"+variantId+(probe?"_probe":"_observation");record["evidence_id"]=evidenceId;
            JournalSystem.Add(state,evidenceId,"observation",D.S(variant,"title","Проверка дома"),text);
            var evidence=C.L(state,"journal").Select(D.Map).FirstOrDefault(e=>D.S(e,"id")==evidenceId);if(evidence!=null)evidence["related_entities"]=new List<object>{family};
            world[family+"_observed"]=true;if(probe){world[family+"_probed"]=true;world[family+"_effect"]=D.S(variant,"visual_effect");}return text;
        }
        static bool ValidateInvestigations(Dictionary<string,object> state)
        {
            var progress=C.M(state,"modernization");if(!progress.ContainsKey("investigations"))return true;if(!(D.Get(progress,"investigations") is Dictionary<string,object>))return false;
            foreach(var pair in C.M(progress,"investigations"))
            {
                if(!Families.Contains(pair.Key)||!(pair.Value is Dictionary<string,object>))return false;var record=D.Map(pair.Value);
                if(D.S(record,"variant")!=D.S(C.M(progress,"variants"),pair.Key)||!(D.Get(record,"observed") is bool)||!(D.Get(record,"probed") is bool)||D.B(record,"probed")&&!D.B(record,"observed"))return false;
                if(!IntRange(record,"observed_at",0,C.Now(state))||!IntRange(record,"probed_at",0,C.Now(state))||!(D.Get(record,"evidence_id") is string))return false;
                if(D.B(record,"observed")&&!C.L(state,"journal").Select(D.Map).Any(e=>D.S(e,"id")==D.S(record,"evidence_id")))return false;
            }
            foreach(var change in C.M(progress,"world_changes"))if(!(change.Value is bool)&&!(change.Value is string)&&!C.Number(change.Value))return false;
            return true;
        }
        internal static bool Validate(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!(D.Get(state,"modernization") is Dictionary<string,object>)||!(D.Get(state,"entities") is Dictionary<string,object>))return false;
            var progress=C.M(state,"modernization");
            if(D.I(progress,"version")!=1||!IntRange(progress,"seed",1,int.MaxValue)||!IntRange(progress,"next_auto_slot",1,3)||!IntRange(progress,"entity_serial",0,100000))return false;
            foreach(string key in new[]{"variants","preparations","returning","world_changes"})if(!(D.Get(progress,key) is Dictionary<string,object>))return false;
            foreach(string key in new[]{"returns","incidents","completed_sessions"})if(!(D.Get(progress,key) is List<object>))return false;
            var variants=C.M(progress,"variants");foreach(string family in Families)
            {
                if(!(D.Get(variants,family) is string))return false;var authored=Variants(content,family);string id=D.S(variants,family);
                if(!Defaults[family].Contains(id)&&!authored.Any(v=>D.S(v,"id")==id))return false;
            }
            if(C.L(progress,"completed_sessions").Any(s=>!(s is string)||((string)s).Length>160))return false;
            foreach(var pair in C.M(state,"npcs"))if(D.S(D.Map(pair.Value),"entity_id")!=pair.Key||D.S(D.Map(pair.Value),"character_id")!=pair.Key)return false;
            foreach(var pair in C.M(state,"entities"))
            {
                if(!(pair.Value is Dictionary<string,object>)||C.M(state,"npcs").ContainsKey(pair.Key))return false;var entity=D.Map(pair.Value);
                bool survivor=MainlineSystem.Enabled(state)&&MainlineSystem.People.Contains(pair.Key)&&D.S(entity,"origin")=="survivor"&&D.S(entity,"character_id")==pair.Key;
                if(D.S(entity,"entity_id")!=pair.Key||(!survivor&&!SaveStore.Npcs.Contains(D.S(entity,"character_id")))||D.S(entity,"character_id")=="host"||(!new[]{"resident","isolated","outside","away","refused","dead"}.Contains(D.S(entity,"status"))&&!(survivor&&D.S(entity,"status")=="bunker")))return false;
                if(!(D.Get(entity,"origin") is string)||(!survivor&&D.S(entity,"origin")!="copy")||!(D.Get(entity,"name") is string)||!(D.Get(entity,"location") is string)||!(D.Get(entity,"current_task") is string)||!(D.Get(entity,"skills") is Dictionary<string,object>))return false;
                foreach(string key in new[]{"health","fatigue","trust","hunger"})if(!NumberRange(entity,key,0,100))return false;
                foreach(var skill in C.M(entity,"skills"))if(!C.Number(skill.Value)||Convert.ToDouble(skill.Value)<0||Convert.ToDouble(skill.Value)>5)return false;
            }
            return ReturningSystem.Validate(state)&&FinaleSystem.Validate(state,content)&&ValidateInvestigations(state)&&C.L(progress,"incidents").All(v=>v is Dictionary<string,object>&&D.Get(D.Map(v),"applied") is bool&&IntRange(D.Map(v),"at",0,14400000)&&D.Get(D.Map(v),"entity_id") is string&&C.M(state,"entities").ContainsKey(D.S(D.Map(v),"entity_id")));
        }
        internal static bool IntRange(Dictionary<string,object> map,string key,double min,double max)
        {return NumberRange(map,key,min,max)&&D.F(map,key)==Math.Floor(D.F(map,key));}
        internal static bool NumberRange(Dictionary<string,object> map,string key,double min,double max)
        {return C.Number(D.Get(map,key))&&D.F(map,key)>=min&&D.F(map,key)<=max;}
    }
}
