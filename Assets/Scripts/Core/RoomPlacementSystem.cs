using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public static class RoomPlacementSystem
    {
        public static bool Enabled(Dictionary<string,object> content)=>C.M(content,"development").Count>0;
        public static List<Dictionary<string,object>> Slots(Dictionary<string,object> content,string room)=>C.L(C.M(C.M(C.M(content,"development"),"rooms"),room),"slots").Select(D.Map).ToList();
        public static string TaskRoom(string task)=>task=="cook"?"kitchen":task=="treat"?"infirmary":task=="repair"?"basement":"bedroom";
        public static string Problem(Dictionary<string,object> state,Dictionary<string,object> content,string id,string room)
        {
            if(!Enabled(content))return "";
            if(room=="basement"&&!D.B(C.M(state,"flags"),"basement_unlocked"))room="storage";
            int occupied=ModernizationSystem.AllEntities(state).Count(p=>D.S(p,"entity_id",D.S(p,"id"))!=id&&C.IsResident(p)&&D.S(p,"location")==room);
            if(occupied>=Slots(content,room).Count)return "В этом помещении заняты все подходящие места. Дождитесь завершения поручения или освободите место.";
            if(room=="storage"&&ModernizationSystem.AllEntities(state).Any(p=>D.S(p,"entity_id",D.S(p,"id"))!=id&&D.S(p,"status")=="isolated")&&D.S(ModernizationSystem.Entity(state,id),"status")!="isolated")return "Кладовая используется для изоляции. Работу рядом с изолированными людьми назначить нельзя.";
            return "";
        }
        static readonly HashSet<string> StoryLocations=new HashSet<string>{"upper_route","kitchen_post","hall_radio","bunker","pump_house"};
        public static bool StoryPlacementActive(Dictionary<string,object> state,Dictionary<string,object> person)
            =>ResidenceAgreementSystem.IsEscortedParticipant(state,person)||D.B(C.M(state,"flags"),"mainline_operation_active")&&StoryLocations.Contains(D.S(person,"location"))&&!new[]{"dead","refused","isolated"}.Contains(D.S(person,"status"));
        public static bool PreserveStoryPlacement(Dictionary<string,object> state,Dictionary<string,object> person)
        {
            if(!StoryPlacementActive(state,person))return false;
            person.Remove("room_slot");return true;
        }
        // Completed action ids establish authored placement in old saves whose normalizer moved the party indoors.
        public static void RestoreStoryPlacements(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!D.B(C.M(state,"flags"),"mainline_operation_active"))return;
            var positions=new Dictionary<string,string>();
            var stages=C.L(C.M(content,"mainline"),"stages").Select(D.Map).ToList();
            foreach(var raw in C.L(C.M(state,"mainline_state"),"completed"))
            {
                string[] key=Convert.ToString(raw).Split(':');if(key.Length!=2)continue;
                var stage=stages.FirstOrDefault(p=>D.S(p,"id")==key[0]);if(stage==null)continue;
                var action=C.L(stage,"actions").Select(D.Map).FirstOrDefault(p=>D.S(p,"id")==key[1]);if(action==null)continue;
                foreach(var patch in C.M(action,"npcs"))
                {
                    var value=D.Map(patch.Value);if(value.ContainsKey("location"))positions[patch.Key]=D.S(value,"location");
                }
            }
            foreach(var position in positions)
            {
                var person=ModernizationSystem.Entity(state,position.Key);
                if(person.Count==0||StoryLocations.Contains(D.S(person,"location"))||!StoryLocations.Contains(position.Value)||new[]{"dead","refused","isolated","away"}.Contains(D.S(person,"status")))continue;
                person["location"]=position.Value;person.Remove("room_slot");
            }
        }
        public static void Normalize(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!Enabled(content))return;
            RestoreStoryPlacements(state,content);
            var used=new HashSet<string>();var residents=ModernizationSystem.AllEntities(state).OrderByDescending(p=>D.S(p,"status")=="isolated").ToList();
            bool isolation=residents.Any(p=>D.S(p,"status")=="isolated");
            foreach(var npc in residents)
            {
                string status=D.S(npc,"status"),entityId=D.S(npc,"entity_id",D.S(npc,"id"));
                if(PreserveStoryPlacement(state,npc))continue;
                if(!C.IsResident(npc)){npc.Remove("room_slot");continue;}
                string room=D.S(npc,"location");if(room=="hub"||room=="")room="bedroom";
                if(status=="isolated")room="storage";
                else if(D.S(npc,"current_task")!="")
                {var task=C.L(state,"tasks").Select(D.Map).FirstOrDefault(t=>D.S(t,"npc")==entityId);room=task==null?TaskRoom(D.S(npc,"current_task")):D.S(task,"room",TaskRoom(D.S(npc,"current_task")));}
                else if(C.L(state,"tasks").Select(D.Map).Any(t=>D.S(t,"task")=="treat"&&D.S(t,"target")==entityId))room="infirmary";
                if(room=="basement"&&!D.B(C.M(state,"flags"),"basement_unlocked"))room="storage";
                if(isolation&&room=="storage"&&status!="isolated")room="bedroom";
                string preferred=D.S(npc,"room_slot");var candidates=Slots(content,room);var chosen=candidates.FirstOrDefault(s=>D.S(s,"id")==preferred&&!used.Contains(room+"/"+preferred))??candidates.FirstOrDefault(s=>!used.Contains(room+"/"+D.S(s,"id")));
                if(chosen==null&&status!="isolated")foreach(string alternative in new[]{"bedroom","infirmary","kitchen","storage"})
                {if(alternative=="storage"&&isolation)continue;chosen=Slots(content,alternative).FirstOrDefault(s=>!used.Contains(alternative+"/"+D.S(s,"id")));if(chosen!=null){room=alternative;break;}}
                if(chosen==null){npc["room_slot"]="";continue;}
                npc["location"]=room;npc["room_slot"]=D.S(chosen,"id");used.Add(room+"/"+D.S(chosen,"id"));
            }
        }
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state,Dictionary<string,object> content,string room)
        {
            var result=D.Clone(C.M(C.M(C.M(content,"development"),"rooms"),room));
            result["occupants"]=ModernizationSystem.AllEntities(state).Where(p=>C.IsResident(p)&&!StoryPlacementActive(state,p)&&D.S(p,"location")==room).Select(p=>(object)ModernizationSystem.PublicEntity(p)).ToList();
            result["condition"]=D.F(state,"generator")<20?"crisis":D.F(C.M(state,"horror_state"),"pressure")>45?"influence":"normal";return result;
        }
    }
}
