using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AfterTheKnock
{
    public sealed partial class GameModel
    {
        public bool PresentationTransitionActive { get; set; }
        public Dictionary<string,object> ReturningEncounter()=>ReturningSystem.Snapshot(State);
        public Dictionary<string,object> ExpeditionPreparation(string npc)=>ReturningSystem.Preparation(State,npc);
        public List<Dictionary<string,object>> HomeDetailOptions()=>ReturningSystem.DetailOptions();
        public List<Dictionary<string,object>> Entities()=>ModernizationSystem.AllEntities(State).Select(ModernizationSystem.PublicEntity).ToList();
        public Dictionary<string,object> EntitySnapshot(string entityId)=>ModernizationSystem.PublicEntity(ModernizationSystem.Entity(State,entityId));
        public Dictionary<string,object> ModernizationSnapshot(string family)=>ModernizationSystem.Snapshot(State,Content,family);
        public Dictionary<string,object> InvestigationSnapshot(string family)=>ModernizationSystem.InvestigationSnapshot(State,Content,family);
        internal ActionResult PerformModernization(string action,Dictionary<string,object> payload)
        {
            if(new[]{"variant_observe","variant_probe","mark_object"}.Contains(action))
            {
                string problem=ModernizationSystem.InvestigationProblem(State,Content,action,payload);if(problem!="")return Error(problem);
                string text=ModernizationSystem.InvestigationApply(State,Content,action,payload);Advance(action=="variant_probe"?8:3,false,false);LastSceneResult=C.Obj("title","Проверка дома","text",text);AutoSave();return Success(text);
            }
            if(action=="expedition_prepare")
            {
                string problem=ReturningSystem.Prepare(State,D.S(payload,"npc"),D.S(payload,"password"),D.S(payload,"detail"));
                return problem==""?Success("Пароль и деталь дома согласованы. Время вылазки ещё не началось."):Error(problem);
            }
            if(new[]{"return_question","return_wait","return_refuse","return_isolate","return_admit"}.Contains(action))
            {
                string problem=ReturningSystem.Problem(State,Content,action,payload);if(problem!="")return Error(problem);
                string result=ReturningSystem.Apply(State,Content,action,payload);if(action!="return_question"&&action!="return_wait"){result=StoryPeepholeSystem.AfterDecision(State,action,result);result=StoryBoltSystem.AfterDecision(State,action,result);}Advance(action=="return_question"?5:action=="return_wait"?10:action=="return_isolate"?20:5,false,false);
                LastSceneResult=C.Obj("title","Возвращение к запертой двери","text",result);
                if(action!="return_question")AutoSave();return Success(result);
            }
            if(action=="entity_release"||action=="entity_move")
            {
                string id=D.S(payload,"entity",D.S(payload,"npc"));var entity=ModernizationSystem.Entity(State,id);
                if(entity.Count==0||!C.IsResident(entity)||TaskSystem.Busy(State,id))return Error("Этот человек сейчас недоступен.");
                if(action=="entity_release")
                {
                    if(D.S(entity,"status")!="isolated")return Error("Этот человек не находится в изоляции.");entity["status"]="resident";entity["location"]="bedroom";
                    if(MainlineEnabled)C.M(State,"flags")["residence_agreement_"+id]="resident";
                }
                else
                {
                    string room=D.S(payload,"room");if(D.S(entity,"status")=="isolated")return Error("Сначала завершите изоляцию.");
                    if(!new[]{"bedroom","kitchen","infirmary","storage","basement"}.Contains(room))return Error("Неизвестное помещение.");
                    if(room=="basement"&&!D.B(C.M(State,"flags"),"basement_unlocked"))return Error("Подвал ещё не открыт для поручений.");
                    if(RoomPlacementSystem.Enabled(Content)&&ModernizationSystem.AllEntities(State).Count(n=>D.S(n,"entity_id")!=id&&C.IsResident(n)&&D.S(n,"location")==room)>=RoomPlacementSystem.Slots(Content,room).Count)return Error("В помещении нет свободного места.");
                    entity["location"]=room;
                }
                Advance(5,false,false);return Success(D.S(entity,"name")+" теперь в другой части дома.");
            }
            return null;
        }
        string SlotPath(int slot,bool automatic)=>Path.Combine(saveDirectory,(automatic?"auto":"manual")+"-"+slot+".save.json");
        public bool SaveSlot(int slot)=>slot>=1&&slot<=3&&!PresentationTransitionActive&&SaveGame(SlotPath(slot,false));
        public bool LoadSlot(int slot)=>slot>=1&&slot<=3&&!PresentationTransitionActive&&LoadGame(SlotPath(slot,false));
        public bool LoadAutoSlot(int slot)=>slot>=1&&slot<=3&&!PresentationTransitionActive&&LoadGame(SlotPath(slot,true));
        public bool AutoSave()
        {
            if(State.Count==0||PresentationTransitionActive)return false;var progress=C.M(State,"modernization");int slot=D.I(progress,"next_auto_slot",1);
            progress["next_auto_slot"]=slot%3+1;if(SaveGame(SlotPath(slot,true)))return true;progress["next_auto_slot"]=slot;return false;
        }
        public List<object> SlotSnapshot(bool automatic)
        {
            var result=new List<object>();for(int slot=1;slot<=3;slot++)
            {
                string path=SlotPath(slot,automatic);bool recovered;var envelope=SaveStore.ReadValidated(path,Content,out recovered);var saved=C.M(envelope,"state");bool exists=envelope.Count>0;
                string timestamp=D.S(envelope,"saved_at_utc");DateTime savedAt;
                if(exists&&!DateTime.TryParse(timestamp,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.RoundtripKind,out savedAt))timestamp=File.GetLastWriteTimeUtc(recovered?path+".bak":path).ToString("o",System.Globalization.CultureInfo.InvariantCulture);
                string context=Convert.ToString(C.L(saved,"log").LastOrDefault()??"");int separator=context.IndexOf(" — ",StringComparison.Ordinal);if(separator>=0)context=context.Substring(separator+3);if(context.Length>96)context=context.Substring(0,93)+"…";
                result.Add(C.Obj("slot",slot,"automatic",automatic,"exists",exists,"recovered",recovered,"damaged",!exists&&(File.Exists(path)||File.Exists(path+".bak")),"day",D.I(saved,"day"),"minute",D.I(saved,"minute"),"ending",D.S(saved,"ending"),"saved_at_utc",timestamp,"context",context,"latest",false));
            }
            var latest=result.Select(D.Map).Where(s=>D.B(s,"exists")).OrderByDescending(s=>D.S(s,"saved_at_utc")).ThenByDescending(s=>D.I(s,"slot")).FirstOrDefault();if(latest!=null)latest["latest"]=true;
            return result;
        }
    }
}
