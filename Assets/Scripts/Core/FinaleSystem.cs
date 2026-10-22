using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public static class FinaleSystem
    {
        internal static Dictionary<string,object> Route(Dictionary<string,object> content,string id)=>C.L(C.M(C.M(content,"modernization"),"finale"),"routes").Select(D.Map).FirstOrDefault(r=>D.S(r,"id")==id)??C.Obj();
        internal static Dictionary<string,object> Progress(Dictionary<string,object> state)=>C.M(C.M(state,"modernization"),"finale");
        internal static List<Dictionary<string,object>> Stages(Dictionary<string,object> content,string route)=>C.L(Route(content,route),"stages").Select(D.Map).ToList();
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            var progress=Progress(state);if(progress.Count==0)return C.Obj();string routeId=D.S(progress,"route");var stages=Stages(content,routeId);int completed=C.L(progress,"completed").Count;
            var stage=completed<stages.Count?D.Clone(stages[completed]):C.Obj();return C.Obj("route",routeId,"status",D.S(progress,"status"),"completed",completed,"total",stages.Count,"stage",stage,"last_text",D.S(progress,"last_text"),"window_reason",D.S(C.M(C.M(content,"modernization"),"finale"),"window_reason"));
        }
        internal static string DepartureProblem(Dictionary<string,object> state,Dictionary<string,object> content,string route)
        {
            if(C.M(content,"campaign").Count==0)return "Выход по этому маршруту пока недоступен.";
            var summary=CampaignSystem.Finale(state,C.M(content,"campaign"));if(!D.B(summary,"available")){string objective=D.S(summary,"objective");return objective==""?"Погодное окно ещё не наступило.":objective;}
            if(!C.L(summary,"routes").Select(D.Map).Any(r=>D.S(r,"id")==route&&D.B(r,"ready")))return "Для этого пути пока не хватает подготовки. Проверьте план выхода.";
            if(C.L(state,"tasks").Count>0||ModernizationSystem.AllEntities(state).Any(n=>D.S(n,"status")=="away"))return "Дождитесь тех, кто занят или ушёл. Группа должна собраться.";
            var progress=C.M(state,"modernization");if(D.S(state,"visitor")!=""||C.M(progress,"returning").Count>0||C.L(progress,"returns").Count>0)return "У двери ещё ждут ответа. Сначала решите, кто возвращается в дом.";
            if(C.M(state,"pending_event").Count>0)return "Сначала решите текущую ситуацию в доме.";return "";
        }
        internal static bool Validate(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            var progress=Progress(state);if(progress.Count==0)return !C.M(state,"modernization").ContainsKey("finale")||D.Get(C.M(state,"modernization"),"finale") is Dictionary<string,object>;
            string route=D.S(progress,"route");var stages=Stages(content,route);if(stages.Count==0||!new[]{"active","completed"}.Contains(D.S(progress,"status"))||!(D.Get(progress,"completed") is List<object>)||!(D.Get(progress,"last_text") is string)||!ModernizationSystem.IntRange(progress,"started_at",0,14400000))return false;
            var done=C.L(progress,"completed");if(done.Count>stages.Count)return false;for(int i=0;i<done.Count;i++)if(!(done[i] is string)||(string)done[i]!=D.S(stages[i],"id"))return false;
            if(D.S(progress,"status")=="completed")return done.Count==stages.Count&&D.S(state,"ending")=="evacuation";
            return done.Count<stages.Count&&D.S(state,"ending")=="";
        }
        internal static void AppendEpilogue(Dictionary<string,object> state,Dictionary<string,object> content,string route)
        {
            var flags=C.M(state,"flags");if(D.B(flags,"modernization_epilogue_applied"))return;
            var pieces=new List<string>();string ending=D.S(Route(content,route),"epilogue");if(ending!="")pieces.Add(ending);
            foreach(var entity in ModernizationSystem.AllEntities(state).Where(C.IsResident))
            {
                string character=D.S(entity,"character_id",D.S(entity,"id"));var authored=C.L(C.M(content,"modernization"),"character_epilogues").Select(D.Map).FirstOrDefault(e=>D.S(e,"npc")==character);if(authored==null)continue;
                string entityId=D.S(entity,"entity_id",D.S(entity,"id"));string branch=D.B(flags,"story_path_"+entityId+"_care")?"care":D.B(flags,"story_path_"+entityId+"_action")?"action":"unresolved";
                string text=D.S(authored,branch);if(text!="")pieces.Add(text);
            }
            if(pieces.Count>0){state["ending_text"]=D.S(state,"ending_text")+"\n\n"+string.Join("\n\n",pieces);flags["modernization_epilogue_applied"]=true;}
        }
    }
}
