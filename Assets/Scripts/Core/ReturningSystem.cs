using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    /// <summary>Locked-door returning encounters. True people and borrowed appearances are distinct entities.</summary>
    public static class ReturningSystem
    {
        static readonly Dictionary<string,string> HomeDetails=new Dictionary<string,string>
        {
            {"cup","У синей чашки у ручки трещина."},
            {"cloth","На кухонном полотенце квадратная заплата."},
            {"clock","Кухонные часы остановились на восьми семнадцати."}
        };
        public static List<Dictionary<string,object>> DetailOptions()=>HomeDetails.Select(d=>C.Obj("id",d.Key,"label",d.Value)).ToList();
        public static Dictionary<string,object> Preparation(Dictionary<string,object> state,string id)
        {return D.Clone(C.M(C.M(C.M(state,"modernization"),"preparations"),id));}
        internal static string Prepare(Dictionary<string,object> state,string id,string password,string detail)
        {
            var npc=ModernizationSystem.Entity(state,id);if(npc.Count==0||D.S(npc,"status")!="resident"||TaskSystem.Busy(state,id))return "Договориться можно только со свободным жильцом перед вылазкой.";
            password=(password??"").Trim();if(password.Length<1||password.Length>40||password.Any(char.IsControl))return "Пароль должен содержать от одного до сорока обычных символов.";
            if(!HomeDetails.ContainsKey(detail))return "Выберите видимую деталь дома.";
            C.M(C.M(state,"modernization"),"preparations")[id]=C.Obj("password",password,"detail",detail,"detail_answer",HomeDetails[detail],"prepared_at",C.Now(state),"in_use",false,"used",false);
            JournalSystem.Add(state,"preparation_"+id+"_"+C.Now(state),"fact","Договорённость с "+D.S(npc,"name"),"Перед выходом вы выбрали пароль «"+password+"» и посмотрели вместе: "+HomeDetails[detail]);
            return "";
        }
        internal static bool HasPreparation(Dictionary<string,object> state,string id)
        {
            var preparation=C.M(C.M(C.M(state,"modernization"),"preparations"),id);
            return preparation.Count>0&&!D.B(preparation,"used");
        }
        internal static void MarkDeparture(Dictionary<string,object> state,string id,Dictionary<string,object> task)
        {
            if(!HasPreparation(state,id))return;var prep=C.M(C.M(C.M(state,"modernization"),"preparations"),id);prep["in_use"]=true;
            task["prepared_return"]=true;task["return_preparation"]=D.Clone(prep);
        }
        internal static bool FinishExpedition(Dictionary<string,object> state,Dictionary<string,object> content,Dictionary<string,object> task)
        {
            if(!D.B(task,"prepared_return"))return false;
            string id=D.S(task,"npc");var npc=ModernizationSystem.Entity(state,id);string character=D.S(npc,"character_id",id);bool existingCopy=D.S(npc,"origin")=="copy";var progress=C.M(state,"modernization");
            npc["status"]="outside";npc["location"]="outside";npc["current_task"]="";
            var preparation=C.M(task,"return_preparation");C.M(C.M(progress,"preparations"),id)["used"]=true;
            bool tutorial=id=="vera"&&!D.B(C.M(state,"flags"),"return_tutorial_complete");int now=C.Now(state);
            string variant=D.S(C.M(progress,"variants"),"return");var authored=ModernizationSystem.Variants(content,"return");int variantIndex=authored.FindIndex(v=>D.S(v,"id")==variant);
            bool copied=!existingCopy&&!tutorial&&!D.B(task,"recalled")&&D.I(state,"day")>=5&&(variant=="borrowed_voice"||variant=="borrowed_memory"||variantIndex>0);
            if(copied)
            {
                int serial=D.I(progress,"entity_serial")+1;progress["entity_serial"]=serial;string copyId="copy_"+character+"_"+serial;
                var copy=D.Clone(npc);copy["id"]=copyId;copy["entity_id"]=copyId;copy["character_id"]=character;copy["origin"]="copy";copy["status"]="outside";copy["current_task"]="";copy["location"]="outside";copy.Remove("room_slot");C.M(state,"entities")[copyId]=copy;
                C.L(progress,"returns").Add(Arrival(copyId,character,now,preparation,task,false,variant=="borrowed_memory"||variantIndex==2));
                C.L(progress,"returns").Add(Arrival(id,character,now+30,preparation,task,false,false));
            }
            else C.L(progress,"returns").Add(Arrival(id,character,now,preparation,task,tutorial,existingCopy));
            JournalSystem.Note(state,"Шаги снаружи. Кто-то вернулся с вылазки и ждёт у запертой двери.");return true;
        }
        static Dictionary<string,object> Arrival(string entity,string character,int at,Dictionary<string,object> preparation,Dictionary<string,object> task,bool tutorial,bool borrowedPassword)
        {return C.Obj("id","return_"+entity+"_"+at,"entity_id",entity,"character_id",character,"at",at,"preparation",D.Clone(preparation),"asked",new List<object>(),"last_answer","","tutorial",tutorial,"borrowed_password",borrowedPassword,"recalled",D.B(task,"recalled"),"report_paid",false,"reckless",D.B(task,"reckless"));}
        internal static void Tick(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            var progress=C.M(state,"modernization");if(progress.Count==0)return;int now=C.Now(state);
            var encounter=C.M(progress,"returning");
            if(encounter.Count==0&&D.S(state,"visitor")==""&&C.M(state,"pending_event").Count==0)
            {
                var candidate=C.L(progress,"returns").Select(D.Map).Where(c=>D.I(c,"at")<=now).OrderBy(c=>D.I(c,"at")).FirstOrDefault();
                if(candidate!=null){C.L(progress,"returns").Remove(candidate);progress["returning"]=candidate;}
            }
            foreach(var incident in C.L(progress,"incidents").Select(D.Map))
            {
                if(D.B(incident,"applied")||D.I(incident,"at")>now)continue;var entity=ModernizationSystem.Entity(state,D.S(incident,"entity_id"));
                if(D.S(entity,"status")!="resident")continue;
                incident["applied"]=true;string kind=D.S(incident,"kind"),text;
                if(kind=="generator"){C.Add(state,"generator",-14);C.M(progress,"world_changes")["generator_mark_missing"]=true;text="Метка на креплении генератора сорвана. На полу лежит свежая металлическая стружка; двигатель стал работать неровно.";}
                else if(kind=="supplies"){C.Add(C.M(state,"resources"),"food",-2,0,100000);C.M(progress,"world_changes")["storage_seal_broken"]=true;text="Пломба шкафа разрезана с внутренней стороны. Двух пакетов нет; прежняя запись о количестве осталась в журнале.";}
                else {C.M(progress,"world_changes")["voice_after_radio"]=true;text="После выключения радио голос продолжил фразу из стены. Кто-то в доме повторил ответ, который вы слышали на пороге.";}
                JournalSystem.Add(state,"return_incident_"+D.S(incident,"entity_id")+"_"+now,"observation","Дом после возвращения",text);JournalSystem.Note(state,text);
            }
        }
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state)
        {
            var encounter=C.M(C.M(state,"modernization"),"returning");if(encounter.Count==0)return C.Obj();
            string entityId=D.S(encounter,"entity_id"),character=D.S(encounter,"character_id");var entity=ModernizationSystem.Entity(state,entityId);
            bool another=ModernizationSystem.AllEntities(state).Any(n=>D.S(n,"character_id")==character&&D.S(n,"entity_id")!=entityId&&C.IsResident(n));
            string text=another?"Знакомый голос за запертой дверью. Человек с тем же лицом уже находится внутри. Снаружи утверждают, что только что вернулись с вылазки.":"За запертой дверью знакомый голос. Снаружи ждут решения. Вспомните договорённость перед вылазкой и проверьте отдельные детали.";
            var asked=C.L(encounter,"asked");var questions=new List<object>{C.Obj("id","password","label","Спросить личный пароль","asked",asked.Contains("password")),C.Obj("id","detail","label","Спросить о детали дома","asked",asked.Contains("detail")),C.Obj("id","route","label","Расспросить о дороге","asked",asked.Contains("route"))};
            return C.Obj("id",D.S(encounter,"id"),"entity_id",entityId,"character_id",character,"name",D.S(entity,"name"),"text",text,"last_answer",D.S(encounter,"last_answer"),"questions",questions,"choices",new List<object>{C.Obj("action","return_wait","label","Попросить подождать"),C.Obj("action","return_isolate","label","Впустить в изоляцию"),C.Obj("action","return_admit","label","Впустить"),C.Obj("action","return_refuse","label","Отказать")});
        }
        internal static string Problem(Dictionary<string,object> state,Dictionary<string,object> content,string action,Dictionary<string,object> payload)
        {
            var encounter=C.M(C.M(state,"modernization"),"returning");if(encounter.Count==0)return "У двери сейчас нет вернувшегося с вылазки.";
            if(action=="return_question")
            {
                string question=D.S(payload,"question");if(!new[]{"password","detail","route"}.Contains(question))return "Нет такого вопроса.";
                if(C.L(encounter,"asked").Contains(question))return "Этот вопрос уже прозвучал. Сопоставьте услышанный ответ с другими сведениями.";
            }
            if(action=="return_admit"||action=="return_isolate")
            {
                int capacity=C.M(content,"campaign").Count>0?D.I(C.M(C.M(content,"campaign"),"rules"),"resident_capacity",9):7;
                if(ModernizationSystem.AllEntities(state).Count(C.IsResident)>=capacity)return "В доме больше нет свободных мест.";
                if(action=="return_isolate"&&ModernizationSystem.AllEntities(state).Count(e=>D.S(e,"status")=="isolated")>=3)return "Все три места изоляции заняты.";
            }
            if(action=="return_admit"||action=="return_refuse"||action=="return_isolate"){string peekProblem=StoryPeepholeSystem.DecisionProblem(state,content,"returning");if(peekProblem!="")return peekProblem;}
            if(action=="return_admit"||action=="return_refuse"||action=="return_isolate"){string boltProblem=StoryBoltSystem.Problem(state,content,action);if(boltProblem!="")return boltProblem;}
            return "";
        }
        internal static string Apply(Dictionary<string,object> state,Dictionary<string,object> content,string action,Dictionary<string,object> payload)
        {
            var progress=C.M(state,"modernization");var encounter=C.M(progress,"returning");string entityId=D.S(encounter,"entity_id");var entity=ModernizationSystem.Entity(state,entityId);
            if(action=="return_question")
            {
                string question=D.S(payload,"question"),answer;var prep=C.M(encounter,"preparation");bool copy=D.S(entity,"origin")=="copy";
                if(question=="password")answer=copy&&!D.B(encounter,"borrowed_password")?"«Фонарь... Нет, вы говорили: тёмный фонарь. Откройте, я замёрз».":"«"+D.S(prep,"password")+". Мы выбрали это перед выходом».";
                else if(question=="detail")answer=copy?"«Чашка белая. Полотенце висело у двери, а часы... часы ещё шли».":"«"+D.S(prep,"detail_answer")+" Мы смотрели на это вместе».";
                else answer=D.B(encounter,"recalled")?"«Я повернул обратно после вашего сообщения. До настила не дошёл».":"«Третью опору настила нужно обходить справа. За аптечным постом виден путь к станции».";
                C.L(encounter,"asked").Add(question);encounter["last_answer"]=answer;JournalSystem.Add(state,D.S(encounter,"id")+"_"+question,"rumor",D.S(entity,"name"),answer);return answer;
            }
            if(action=="return_wait")
            {encounter["at"]=C.Now(state)+30;C.L(progress,"returns").Add(encounter);progress["returning"]=C.Obj();return "Вы оставили дверь запертой. Снаружи согласились подождать; можно проверить дом и записи.";}
            bool accepted=action=="return_admit"||action=="return_isolate";
            entity["status"]=accepted?(action=="return_isolate"?"isolated":"resident"):"refused";entity["location"]=accepted?(action=="return_isolate"?"storage":"bedroom"):"outside";entity["current_task"]="";
            if(accepted&&D.S(entity,"origin")=="copy")
            {
                string variant=D.S(C.M(progress,"variants"),"return");string kind=variant=="borrowed_voice"?"generator":variant=="borrowed_memory"?"supplies":"voice";
                C.L(progress,"incidents").Add(C.Obj("entity_id",entityId,"kind",kind,"at",C.Now(state)+120,"applied",false));
            }
            if(accepted&&D.S(entity,"origin")!="copy"&&!D.B(encounter,"recalled")&&!D.B(encounter,"report_paid"))
            {
                encounter["report_paid"]=true;C.Add(C.M(state,"resources"),"food",4,0,100000);C.Add(C.M(state,"resources"),"medicine",2,0,100000);C.M(state,"flags")["route_known"]=true;
                JournalSystem.FromContent(state,content,"route_report","За аптечным постом проверен сухой настил. Он выводит к станции; третью опору нужно обходить справа.",D.S(entity,"name"),"fact");
            }
            if(D.B(encounter,"tutorial"))C.M(state,"flags")["return_tutorial_complete"]=true;
            string text=accepted?(action=="return_isolate"?D.S(entity,"name")+" проходит в отдельную комнату. Дверь изоляции закрыта; показания можно проверить позже.":D.S(entity,"name")+" внутри. Вы записали время возвращения; дом снова наполнен знакомыми голосами."):"Вы отказали тому, кто стоял за дверью. Шаги уходят от крыльца.";
            JournalSystem.Note(state,text);progress["returning"]=C.Obj();return text;
        }
        internal static bool Validate(Dictionary<string,object> state)
        {
            var progress=C.M(state,"modernization");
            foreach(var pair in C.M(progress,"preparations"))
            {
                if(ModernizationSystem.Entity(state,pair.Key).Count==0||!(pair.Value is Dictionary<string,object>)||!ValidPreparation(D.Map(pair.Value)))return false;
            }
            var current=C.M(progress,"returning");if(current.Count>0&&!ValidArrival(state,current))return false;
            var ids=new HashSet<string>();if(current.Count>0)ids.Add(D.S(current,"id"));
            foreach(var value in C.L(progress,"returns"))if(!(value is Dictionary<string,object>)||!ValidArrival(state,D.Map(value))||!ids.Add(D.S(D.Map(value),"id")))return false;
            return true;
        }
        internal static bool ValidPreparation(Dictionary<string,object> preparation)
        {
            string password=D.S(preparation,"password");return password.Length>=1&&password.Length<=40&&!password.Any(char.IsControl)&&HomeDetails.ContainsKey(D.S(preparation,"detail"))&&D.Get(preparation,"detail_answer") is string&&ModernizationSystem.IntRange(preparation,"prepared_at",0,14400000)&&D.Get(preparation,"used") is bool&&D.Get(preparation,"in_use") is bool;
        }
        static bool ValidArrival(Dictionary<string,object> state,Dictionary<string,object> candidate)
        {
            var entity=ModernizationSystem.Entity(state,D.S(candidate,"entity_id"));
            if(entity.Count==0||D.S(candidate,"character_id")!=D.S(entity,"character_id")||D.S(entity,"status")!="outside"||!ModernizationSystem.IntRange(candidate,"at",0,14400000)||D.S(candidate,"id")==""||!ValidPreparation(C.M(candidate,"preparation")))return false;
            foreach(string key in new[]{"tutorial","borrowed_password","recalled","report_paid","reckless"})if(!(D.Get(candidate,key) is bool))return false;
            if(!(D.Get(candidate,"asked") is List<object>)||!(D.Get(candidate,"last_answer") is string))return false;var asked=C.L(candidate,"asked");
            return asked.All(q=>q is string&&new[]{"password","detail","route"}.Contains((string)q))&&asked.Distinct().Count()==asked.Count;
        }
    }
}
