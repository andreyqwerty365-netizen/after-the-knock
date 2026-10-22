using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace AfterTheKnock
{
    internal static class SaveStore
    {
        internal const int Schema=2;
        internal static readonly string[] Resources={"food","water","medicine","fuel","materials","ammo"};
        internal static readonly string[] Npcs={"vera","lev","nina","mark","stranger","arkady","asya","tamara","savva","pavel","efim","stepan","roman","ilya","anya","grigory","host"};
        internal static bool Write(string path,Dictionary<string,object> data,bool preserveBackup=false)
        {
            string temporary=null;
            try
            {
                path=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(path));temporary=path+".tmp";
                byte[] bytes=new UTF8Encoding(false).GetBytes(Json.Stringify(data));
                using(var file=new FileStream(temporary,FileMode.Create,FileAccess.Write,FileShare.None)){file.Write(bytes,0,bytes.Length);file.Flush(true);}
                if(File.Exists(path))File.Replace(temporary,path,preserveBackup?null:path+".bak");else File.Move(temporary,path);
                return true;
            }
            catch(Exception){try{if(temporary!=null&&File.Exists(temporary))File.Delete(temporary);}catch(Exception){}return false;}
        }
        internal static Dictionary<string,object> Read(string path)
        {
            try{if(!File.Exists(path)||new FileInfo(path).Length>2000000)return C.Obj();return D.Map(Json.Parse(File.ReadAllText(path)));}catch(Exception){return C.Obj();}
        }
        internal static Dictionary<string,object> ReadValidated(string path,Dictionary<string,object> content,out bool recovered)
        {
            recovered=false;
            foreach(string candidate in new[]{path,path+".bak"})
            {
                try
                {
                    var envelope=Read(candidate);
                    if(!UpgradeNpcRoster(envelope,content)||!UpgradeModernization(envelope,content))continue;
                    var state=C.M(envelope,"state");string ending=D.S(state,"ending");
                    // Older releases could save a valid active evacuation after a
                    // different ending. Repair only that known terminal inconsistency.
                    if((ending=="house_lost"||ending=="host_takeover")&&D.S(FinaleSystem.Progress(state),"status")=="active")
                    {
                        state["ending"]="";bool valid=Validate(envelope,content);state["ending"]=ending;
                        if(!valid)continue;
                        C.M(state,"modernization")["finale"]=C.Obj();
                    }
                    if(!Validate(envelope,content))continue;
                    // Earlier mainline appointments could cross the clock boundary
                    // while retaining morning/evening, trapping a visitor at the door.
                    TimeCycleSystem.SynchronizeMainlinePhase(state,content);
                    recovered=candidate!=path;return envelope;
                }
                catch(Exception) { }
            }
            return C.Obj();
        }
        internal static bool UpgradeNpcRoster(Dictionary<string,object> envelope,Dictionary<string,object> content)
        {
            if(!new[]{1,Schema}.Contains(D.I(envelope,"schema"))||!(D.Get(envelope,"state") is Dictionary<string,object>))return false;
            var state=C.M(envelope,"state");if(!(D.Get(state,"npcs") is Dictionary<string,object>))return false;var npcs=C.M(state,"npcs");
            // The original five records must remain present; only the later archive roster
            // is eligible for a safe outside-at-the-door default on an older save.
            foreach(string id in new[]{"vera","lev","nina","mark","stranger"})if(!npcs.ContainsKey(id))return false;
            foreach(var template in C.L(content,"npcs").Select(D.Map))
            {
                string id=D.S(template,"id");if(id==""||npcs.ContainsKey(id))continue;
                var npc=D.Clone(template);npc["status"]="outside";npc["location"]="outside";npc["current_task"]="";npc["entity_id"]=id;npc["character_id"]=id;npcs[id]=npc;
            }
            if(state.ContainsKey("visitor_questions")&&D.Get(state,"visitor_questions") is Dictionary<string,object>)
            {
                var ledger=C.M(state,"visitor_questions");foreach(string id in Npcs)if(!ledger.ContainsKey(id))ledger[id]=C.Obj("asked",new List<object>(),"last_question","","last_answer","");
            }
            return true;
        }
        internal static bool UpgradeModernization(Dictionary<string,object> envelope,Dictionary<string,object> content)
        {
            int schema=D.I(envelope,"schema");if(schema!=1&&schema!=Schema)return false;
            if(schema==1){var state=C.M(envelope,"state");ModernizationSystem.Initialize(state,content);InteractionSystem.Initialize(state);if(D.I(state,"day")>=2)C.M(state,"flags")["first_morning_observed"]=true;envelope["schema"]=Schema;}
            return true;
        }
        static bool Range(Dictionary<string,object> map,string key,double min,double max,bool integer=false)
        {object value=D.Get(map,key);if(!C.Number(value))return false;double n=Convert.ToDouble(value);return n>=min&&n<=max&&(!integer||n==Math.Floor(n));}
        static bool String(Dictionary<string,object> map,string key) { return D.Get(map,key) is string; }
        internal static bool Validate(Dictionary<string,object> envelope,Dictionary<string,object> content)
        {
            if(D.I(envelope,"schema")!=Schema||!(D.Get(envelope,"state") is Dictionary<string,object>))return false;
            var s=C.M(envelope,"state");foreach(string key in new[]{"resources","npcs","flags","pending_event","player","weather"})if(!(D.Get(s,key) is Dictionary<string,object>))return false;
            foreach(string key in new[]{"journal","tasks","collection","log"})if(!(D.Get(s,key) is List<object>))return false;
            if(!Range(s,"day",1,10000,true)||!Range(s,"minute",0,1439,true)||!Range(s,"generator",0,100)||!Range(s,"sanity",0,100))return false;
            if(!String(s,"ration")||!new[]{"full","economy","minimum"}.Contains(D.S(s,"ration")))return false;
            if(!String(s,"ending")||!new[]{"","evacuation","house_lost","host_takeover","mainline_round"}.Contains(D.S(s,"ending")))return false;
            foreach(string key in new[]{"ending_reason","ending_title","ending_text"})if(s.ContainsKey(key)&&!String(s,key))return false;
            if(s.ContainsKey("ending_reason")&&!new[]{"","deprivation","intrusion"}.Contains(D.S(s,"ending_reason")))return false;
            if(!String(s,"visitor")||(D.S(s,"visitor")!=""&&!Npcs.Contains(D.S(s,"visitor"))))return false;
            foreach(string key in Resources)if(!Range(C.M(s,"resources"),key,0,100000))return false;
            foreach(string id in Npcs)
            {
                if(!(D.Get(C.M(s,"npcs"),id) is Dictionary<string,object>))return false;var npc=C.Npc(s,id);
                if(!String(npc,"name")||!String(npc,"status")||!new[]{"resident","outside","away","isolated","dead","refused"}.Contains(D.S(npc,"status")))return false;
                foreach(string key in new[]{"health","fatigue","trust","hunger"})if(!Range(npc,key,0,100))return false;
                if(!(D.Get(npc,"skills") is Dictionary<string,object>)||!String(npc,"current_task")||!String(npc,"location"))return false;
                foreach(var skill in C.M(npc,"skills"))if(!C.Number(skill.Value)||Convert.ToDouble(skill.Value)<0||Convert.ToDouble(skill.Value)>5)return false;
            }
            foreach(string key in new[]{"health","fatigue"})if(!Range(C.M(s,"player"),key,0,100))return false;
            var weather=C.M(s,"weather");if(!String(weather,"id")||!C.L(content,"weather").Select(D.Map).Any(x=>D.S(x,"id")==D.S(weather,"id"))||!(D.Get(weather,"danger") is bool))return false;
            var flags=C.M(s,"flags");foreach(var flag in flags)if(!(flag.Value is bool)&&!(flag.Value is string)&&!C.Number(flag.Value))return false;
            if(D.S(s,"visitor")!=""&&(!Range(flags,"visitor_until",0,14400000,true)||!Range(flags,"door_questions",0,2,true)||D.S(C.Npc(s,D.S(s,"visitor")),"status")!="outside"))return false;
            if(s.ContainsKey("visitor_questions"))
            {
                if(!(D.Get(s,"visitor_questions") is Dictionary<string,object>))return false;var ledger=C.M(s,"visitor_questions");
                foreach(string id in Npcs)
                {
                    if(!(D.Get(ledger,id) is Dictionary<string,object>))return false;var record=C.M(ledger,id);
                    if(!(D.Get(record,"asked") is List<object>)||!String(record,"last_question")||!String(record,"last_answer"))return false;
                    var template=C.L(content,"npcs").Select(D.Map).FirstOrDefault(x=>D.S(x,"id")==id)??C.Obj();var known=C.L(template,"door_questions").Select(x=>D.S(D.Map(x),"id")).ToList();var campaign=C.M(content,"campaign");
                    if(campaign.Count>0){known.AddRange(CampaignSystem.QuestionOptions(campaign,id).Select(q=>D.S(q,"id")));if(id=="host")foreach(var visit in C.L(C.M(campaign,"host_arc"),"visits").Select(D.Map))known.AddRange(C.L(visit,"questions").Select(q=>D.S(D.Map(q),"id")));}
                    known.AddRange(NarrativeSystem.DoorQuestions(content,id).Select(q=>D.S(q,"id")));
                    var asked=C.L(record,"asked");if(asked.Any(x=>!(x is string)||!known.Contains((string)x))||asked.Distinct().Count()!=asked.Count)return false;
                    if(D.S(record,"last_question")!=""&&(!asked.Contains(D.S(record,"last_question"))||D.S(record,"last_answer")==""))return false;
                }
            }
            if(s.ContainsKey("exterior"))
            {
                if(!(D.Get(s,"exterior") is Dictionary<string,object>))return false;var exterior=C.M(s,"exterior");
                foreach(string key in new[]{"neighbor_signaled","outcome_applied"})if(!(D.Get(exterior,key) is bool))return false;
                if(!Range(exterior,"last_signal_at",0,C.Now(s),true)||!String(exterior,"garden_stage")||!String(exterior,"neighbor_stage"))return false;
                var config=C.M(content,"exterior");var garden=C.L(config,"garden").Select(x=>D.S(D.Map(x),"id")).Concat(new[]{"garden_quiet"});var neighbor=C.L(config,"neighbor").Select(x=>D.S(D.Map(x),"id")).Concat(new[]{"neighbor_lamp"});
                if(!garden.Contains(D.S(exterior,"garden_stage"))||!neighbor.Contains(D.S(exterior,"neighbor_stage")))return false;
                if(D.B(exterior,"neighbor_signaled")&&D.I(exterior,"last_signal_at")==0)return false;
            }
            var active=new HashSet<string>();int now=C.Now(s);
            foreach(object value in C.L(s,"tasks"))
            {
                if(!(value is Dictionary<string,object>))return false;var task=D.Map(value);string id=D.S(task,"npc"),kind=D.S(task,"task");
                if(!String(task,"id")||ModernizationSystem.Entity(s,id).Count==0||!TaskSystem.Durations.ContainsKey(kind)||!active.Add(id))return false;
                if(!Range(task,"start_at",0,now,true)||!Range(task,"finish_at",D.F(task,"start_at"),now+10000,true)||!Range(task,"midpoint",D.F(task,"start_at"),now+10000,true)||!(D.Get(task,"complication") is bool)||!Range(task,"skill",0,5))return false;
                string status=D.S(ModernizationSystem.Entity(s,id),"status");if((kind=="expedition"&&status!="away")||(kind!="expedition"&&status!="resident"))return false;
                if(kind=="treat"&&(ModernizationSystem.Entity(s,D.S(task,"target")).Count==0||!C.IsResident(ModernizationSystem.Entity(s,D.S(task,"target")))))return false;
                if(D.S(ModernizationSystem.Entity(s,id),"current_task")!=kind)return false;
                if(task.ContainsKey("room")&&(!String(task,"room")||!RoomActivitySystem.AllowedTasks(D.S(task,"room")).Contains(kind)))return false;
                if(task.ContainsKey("prepared_return")&&(!(D.Get(task,"prepared_return") is bool)||(D.B(task,"prepared_return")&&!ReturningSystem.ValidPreparation(C.M(task,"return_preparation")))))return false;
            }
            foreach(var entity in ModernizationSystem.AllEntities(s))
            {
                string entityId=D.S(entity,"entity_id",D.S(entity,"id"));
                if(D.S(entity,"status")=="away"&&!active.Contains(entityId)&&!MainlineSystem.AuthorizesAway(s,content,entityId))return false;
            }
            var pending=C.M(s,"pending_event");if(pending.Count>0)
            {
                if(!String(pending,"id")||!C.L(content,"events").Select(D.Map).Any(x=>D.S(x,"id")==D.S(pending,"id"))||!String(pending,"title")||!String(pending,"text")||!(D.Get(pending,"choices") is List<object>)||C.L(pending,"choices").Count==0)return false;
                foreach(object value in C.L(pending,"choices")){if(!(value is Dictionary<string,object>)||!String(D.Map(value),"text")||!Choice(D.Map(value)))return false;}
                if(D.S(pending,"id")=="expedition_warning"&&(ModernizationSystem.Entity(s,D.S(pending,"npc")).Count==0||!C.L(s,"tasks").Select(D.Map).Any(x=>D.S(x,"task")=="expedition"&&D.S(x,"npc")==D.S(pending,"npc"))))return false;
            }
            foreach(object value in C.L(s,"journal"))if(!(value is Dictionary<string,object>)||!String(D.Map(value),"id")||!String(D.Map(value),"text")||!String(D.Map(value),"kind"))return false;
            foreach(object value in C.L(s,"log"))if(!(value is string))return false;
            foreach(object value in C.L(s,"collection"))if(!(value is Dictionary<string,object>)||!new[]{"evacuation","house_lost","host_takeover","mainline_round"}.Contains(D.S(D.Map(value),"id"))||!Range(D.Map(value),"day",1,10000,true)||!(D.Get(D.Map(value),"survivors") is List<object>))return false;
            if(s.ContainsKey("development_state"))
            {
                if(!(D.Get(s,"development_state") is Dictionary<string,object>))return false;var progress=C.M(s,"development_state");
                foreach(string key in new[]{"aftermath","comparisons","confrontations"})if(!(D.Get(progress,key) is List<object>))return false;
                foreach(var item in C.L(progress,"aftermath").Select(D.Map))if(!String(item,"id")||!Range(item,"at",0,14400000,true)||!String(item,"decision")||!(D.Get(item,"applied") is bool))return false;
                foreach(var npc in C.M(s,"npcs").Values.Select(D.Map))if(npc.ContainsKey("room_slot")&&!String(npc,"room_slot"))return false;
            }
            return StoryProgressionSystem.Validate(s)&&StoryEvolutionSystem.Validate(s,content)&&HouseMemorySystem.Validate(s,content)&&MainlineSystem.Validate(s,content)&&SupplyTripSystem.Validate(s)&&TimeCycleSystem.Validate(s)&&ModernizationSystem.Validate(s,content)&&InteractionSystem.Validate(s)&&(C.M(content,"campaign").Count==0||CampaignSystem.Validate(s,C.M(content,"campaign")));
        }
        static bool Choice(Dictionary<string,object> choice)
        {
            if(choice.ContainsKey("allow_shortfall")&&!(D.Get(choice,"allow_shortfall") is bool))return false;
            if(choice.ContainsKey("time_cost")&&!Range(choice,"time_cost",0,360,true))return false;
            if(!choice.ContainsKey("effects"))return true;if(!(D.Get(choice,"effects") is Dictionary<string,object>))return false;var effects=C.M(choice,"effects");
            if(effects.ContainsKey("sanity")&&!Range(effects,"sanity",-100,100))return false;
            foreach(string key in new[]{"resources","flags","npcs"})if(effects.ContainsKey(key)&&!(D.Get(effects,key) is Dictionary<string,object>))return false;
            foreach(var pair in C.M(effects,"resources"))if(!Resources.Contains(pair.Key)||!C.Number(pair.Value)||Math.Abs(Convert.ToDouble(pair.Value))>100000)return false;
            foreach(var pair in C.M(effects,"flags"))if(!(pair.Value is bool)&&!(pair.Value is string)&&!C.Number(pair.Value))return false;
            foreach(var pair in C.M(effects,"npcs"))
            {
                if(!Npcs.Contains(pair.Key)||!(pair.Value is Dictionary<string,object>))return false;
                foreach(var change in D.Map(pair.Value))if(!new[]{"health","fatigue","trust","hunger"}.Contains(change.Key)||!C.Number(change.Value)||Math.Abs(Convert.ToDouble(change.Value))>100)return false;
            }
            return true;
        }
        internal static List<object> Collection(string path)
        {
            var data=Read(path);var result=new List<object>();if(new[]{1,Schema}.Contains(D.I(data,"schema")))Merge(result,C.L(data,"collection"));return result;
        }
        internal static void Merge(List<object> target,List<object> source)
        {
            foreach(var value in source)
            {
                var card=D.Map(value);string id=D.S(card,"id");if(!new[]{"evacuation","house_lost","host_takeover","mainline_round"}.Contains(id)||!Range(card,"day",1,10000,true)||!(D.Get(card,"survivors") is List<object>))continue;
                if(!target.Select(D.Map).Any(x=>D.S(x,"id")==id))target.Add(D.Clone(card));
            }
        }
    }
}
