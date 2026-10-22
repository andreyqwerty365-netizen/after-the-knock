using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    /// <summary>Small, data-driven personal story runner. Story state lives in scalar save flags.</summary>
    public static class CharacterStorySystem
    {
        static List<Dictionary<string,object>> Stories(Dictionary<string,object> content)
        {
            object value=D.Get(content,"character_stories");
            var wrapper=D.Map(value);
            return (value is List<object>?D.List(value):C.L(wrapper,"stories")).Select(D.Map).ToList();
        }

        public static Dictionary<string,object> Definition(Dictionary<string,object> state,Dictionary<string,object> content,string entityId)
        {
            var entity=ModernizationSystem.Entity(state,entityId);if(entity.Count==0)return C.Obj();
            string characterId=D.S(entity,"character_id",entityId);
            var authored=Stories(content).FirstOrDefault(x=>D.S(x,"npc")==characterId);
            if(authored==null)return C.Obj();
            var story=D.Clone(authored);if(characterId==entityId)return story;
            // The same authored conversations are available to every person with this image.
            // Only references to that person's progress and effects receive a new identity.
            var sceneIds=C.L(story,"scenes").Select(D.Map).ToDictionary(scene=>D.S(scene,"id"),scene=>entityId+D.S(scene,"id").Substring(characterId.Length));
            Func<string,string> scopedFlag=key=>
            {
                string donePrefix="story_done_"+characterId+"_";
                if(key.StartsWith(donePrefix,StringComparison.Ordinal))
                {string originalScene=key.Substring(donePrefix.Length);return "story_done_"+entityId+"_"+(sceneIds.ContainsKey(originalScene)?sceneIds[originalScene]:originalScene);}
                foreach(string prefix in new[]{"story_scene_","story_path_","story_score_","story_ending_","narrative_hook_"})
                    if(key.StartsWith(prefix+characterId+"_",StringComparison.Ordinal))return prefix+entityId+key.Substring(prefix.Length+characterId.Length);
                return key=="story_visible_"+characterId?"story_visible_"+entityId:key;
            };
            story["npc"]=entityId;
            foreach(var scene in C.L(story,"scenes").Select(D.Map))
            {
                scene["id"]=sceneIds[D.S(scene,"id")];
                foreach(string condition in new[]{"requires","excludes","event_requires"})if(scene.ContainsKey(condition))scene[condition]=C.L(scene,condition).Select(key=>(object)scopedFlag(Convert.ToString(key))).ToList();
                foreach(var variant in C.L(scene,"variants").Select(D.Map))
                    foreach(string condition in new[]{"requires","excludes"})if(variant.ContainsKey(condition))variant[condition]=C.L(variant,condition).Select(key=>(object)scopedFlag(Convert.ToString(key))).ToList();
                foreach(var choice in C.L(scene,"choices").Select(D.Map))
                {
                    string next=D.S(choice,"next");if(sceneIds.ContainsKey(next))choice["next"]=sceneIds[next];
                    var effects=C.M(choice,"effects");var npcEffects=C.M(effects,"npcs");
                    if(npcEffects.ContainsKey(characterId)){npcEffects[entityId]=npcEffects[characterId];npcEffects.Remove(characterId);}
                    effects["flags"]=C.M(effects,"flags").ToDictionary(pair=>scopedFlag(pair.Key),pair=>pair.Value);
                }
            }
            return story;
        }

        static List<Dictionary<string,object>> Scenes(Dictionary<string,object> state,Dictionary<string,object> content,string npcId)
        { return C.L(Definition(state,content,npcId),"scenes").Select(D.Map).ToList(); }

        static string DoneKey(string npc,string scene) { return "story_done_"+npc+"_"+scene; }
        static string ActiveKey(string npc) { return "story_active_"+npc; }
        static string LastDayKey(string npc) { return "story_last_day_"+npc; }
        static bool CanParticipate(Dictionary<string,object> state,string npcId)
        { return C.IsResident(ModernizationSystem.Entity(state,npcId)); }
        static bool Isolated(Dictionary<string,object> state,string npcId)
        { return D.S(ModernizationSystem.Entity(state,npcId),"status")=="isolated"; }

        // Prior knowledge changes what the person says, not scene identity or its effects.
        // A clone keeps reopening one person's scene from rewriting shared content.
        public static Dictionary<string,object> ResolveScene(Dictionary<string,object> state,Dictionary<string,object> scene)
        {
            var resolved=D.Clone(scene);var flags=C.M(state,"flags");
            var variant=C.L(scene,"variants").Select(D.Map).FirstOrDefault(v=>
                C.L(v,"requires").All(k=>D.B(flags,Convert.ToString(k)))
                &&!C.L(v,"excludes").Any(k=>D.B(flags,Convert.ToString(k))));
            if(variant==null)return ResidenceAgreementSystem.ResolveScene(state,"nina",resolved);
            foreach(string field in new[]{"title","opening"})if(variant.ContainsKey(field))resolved[field]=D.Get(variant,field);
            foreach(var alternate in C.L(variant,"choices").Select(D.Map))
            {
                var choice=C.L(resolved,"choices").Select(D.Map).FirstOrDefault(c=>D.S(c,"id")==D.S(alternate,"id"));
                if(choice==null)continue;
                foreach(string field in new[]{"text","npc_reply","result"})if(alternate.ContainsKey(field))choice[field]=D.Get(alternate,field);
            }
            return ResidenceAgreementSystem.ResolveScene(state,"nina",resolved);
        }

        public static List<Dictionary<string,object>> Available(Dictionary<string,object> state,Dictionary<string,object> content,string npcId)
        {
            if(state==null||string.IsNullOrEmpty(npcId)||!CanParticipate(state,npcId)||Isolated(state,npcId))return new List<Dictionary<string,object>>();
            var flags=C.M(state,"flags");int day=D.I(state,"day",1);
            return Scenes(state,content,npcId).Where(scene=>day>=D.I(scene,"day_min",1)&&day<=D.I(scene,"day_max",99)
                &&!D.B(flags,DoneKey(npcId,D.S(scene,"id")))
                &&C.L(scene,"requires").All(x=>D.B(flags,Convert.ToString(x)))
                &&!C.L(scene,"excludes").Any(x=>D.B(flags,Convert.ToString(x)))
                &&(!OpeningSystem.Profile(state)||!scene.ContainsKey("event_requires")||C.L(scene,"event_requires").Any(x=>D.B(flags,Convert.ToString(x)))))
                .OrderBy(x=>D.I(x,"order")).ToList();
        }

        public static Dictionary<string,object> Begin(Dictionary<string,object> state,Dictionary<string,object> content,string npcId)
        {
            if(state==null)return C.Obj("ok",false,"text","Сейчас разговор не складывается.");
            if(!CanParticipate(state,npcId))return C.Obj("ok",false,"result","Личная история доступна после того, как человек станет жильцом или будет изолирован в доме.");
            // A door conversation must leave an unfinished scene and its daily marker intact.
            if(Isolated(state,npcId))return ContextualFallback(state,content,npcId);
            var flags=C.M(state,"flags");string active=D.S(flags,ActiveKey(npcId));
            if(OpeningSystem.Active(state))return ContextualFallback(state,content,npcId);
            if(active!="")
            {
                var existing=Scenes(state,content,npcId).FirstOrDefault(x=>D.S(x,"id")==active);
                if(existing!=null)return ResolveScene(state,existing);
            }
            // At most one personal scene per day. A fallback never advances time or changes progress.
            if(D.I(flags,LastDayKey(npcId),-1)==D.I(state,"day"))
            {
                flags["story_fallback_day_"+npcId]=D.I(state,"day");
                return ContextualFallback(state,content,npcId);
            }
            var scene=Available(state,content,npcId).FirstOrDefault();
            if(scene==null)
            {
                var fallback=ContextualFallback(state,content,npcId);
                flags["story_fallback_day_"+npcId]=D.I(state,"day");
                return fallback;
            }
            flags[ActiveKey(npcId)]=D.S(scene,"id");flags[LastDayKey(npcId)]=D.I(state,"day");
            return ResolveScene(state,scene);
        }

        public static Dictionary<string,object> ContextualFallback(Dictionary<string,object> state,Dictionary<string,object> content,string npcId)
        {
            var story=Definition(state,content,npcId);var npc=ModernizationSystem.Entity(state,npcId);string characterId=D.S(npc,"character_id",npcId),context="";
            if(D.S(npc,"status")=="isolated")context=D.S(story,"fallback_isolated");
            else if(D.F(npc,"health",100)<35||D.F(npc,"fatigue")>75)context=D.S(story,"fallback_tired");
            else
            {
                var reactions=C.M(C.M(C.M(content,"horror"),"npc_lines"),characterId);string anomaly=D.S(C.M(state,"horror_state"),"active");
                context=D.S(reactions,anomaly==""?"calm":anomaly,D.S(story,"fallback"));
            }
            if(context=="")context="«Сегодня давай просто побудем рядом. Для важных слов найдётся время».";
            var aftermath=C.L(C.M(state,"development_state"),"aftermath").Select(D.Map).LastOrDefault(a=>D.B(a,"applied"));
            if(aftermath!=null){var reaction=C.M(C.M(C.M(content,"development"),"npc_reactions"),characterId);string line=D.S(reaction,D.S(aftermath,"decision"));if(line!="")context+="\n\n"+line;}
            return C.Obj("ok",true,"id","fallback_"+npcId,"npc",npcId,"opening",context,"choices",new List<object>(),"fallback",true,"time_cost",0);
        }

        public static Dictionary<string,object> Resolve(Dictionary<string,object> state,Dictionary<string,object> content,string npcId,string choiceId)
        {
            if(state==null)return C.Obj("ok",false,"result","Нет сохранённого состояния.");
            if(!CanParticipate(state,npcId))return C.Obj("ok",false,"result","Личная история доступна только жильцу или человеку, изолированному в доме.");
            if(Isolated(state,npcId))
            {
                var fallback=ContextualFallback(state,content,npcId);
                fallback["ok"]=false;fallback["result"]=D.S(fallback,"opening");return fallback;
            }
            string active=D.S(C.M(state,"flags"),ActiveKey(npcId));
            var scene=Scenes(state,content,npcId).FirstOrDefault(x=>D.S(x,"id")==active);
            if(scene==null)return C.Obj("ok",false,"result","Личный разговор сейчас не начат.");
            scene=ResolveScene(state,scene);
            var choice=C.L(scene,"choices").Select(D.Map).FirstOrDefault(x=>D.S(x,"id")==choiceId);
            if(choice==null)return C.Obj("ok",false,"result","Этот ответ здесь не подходит.");
            // Validate and apply to a detached state first. No partial effects escape on malformed data.
            var candidate=D.Clone(state);var effects=C.M(choice,"effects");
            foreach(var pair in C.M(effects,"resources"))
            {
                if(!C.M(candidate,"resources").ContainsKey(pair.Key)||!C.Number(pair.Value))return C.Obj("ok",false,"result","Решение не удалось сохранить.");
                double delta=Convert.ToDouble(pair.Value),current=D.F(C.M(candidate,"resources"),pair.Key);
                if(delta<0&&current < -delta)return C.Obj("ok",false,"result","Для этого решения не хватает ресурсов.");
                C.Add(C.M(candidate,"resources"),pair.Key,Convert.ToDouble(pair.Value),0,100000);
            }
            foreach(var pair in C.M(effects,"npcs"))
            {
                var target=ModernizationSystem.Entity(candidate,pair.Key);var changes=D.Map(pair.Value);
                if(target.Count==0||changes.Keys.Any(k=>!new[]{"health","fatigue","trust","hunger"}.Contains(k))||changes.Values.Any(v=>!C.Number(v)))return C.Obj("ok",false,"result","Решение не удалось сохранить.");
                foreach(var delta in changes)C.Add(target,delta.Key,Convert.ToDouble(delta.Value));
            }
            var flags=C.M(candidate,"flags");
            foreach(var pair in C.M(effects,"flags"))
            { if(!(pair.Value is bool)&&!(pair.Value is string)&&!C.Number(pair.Value))return C.Obj("ok",false,"result","Решение не удалось сохранить.");flags[pair.Key]=pair.Value; }
            flags[DoneKey(npcId,D.S(scene,"id"))]=true;flags.Remove(ActiveKey(npcId));
            // Reconstruct the direction from authored decisions. A late choice may reverse
            // the first answer; scalar flags keep this compatible with older story saves.
            if(!D.B(choice,"complete")&&!D.S(scene,"id").Contains("_ending_"))
                UpdateDirection(flags,Scenes(candidate,content,npcId),npcId);
            int cost=Math.Max(0,Math.Min(360,D.I(choice,"time_cost",0)));
            string next=D.S(choice,"next");bool completed=D.B(choice,"complete");
            if(next==""&&!completed)
            {
                string branch=D.B(flags,"story_path_"+npcId+"_care")?"care":D.B(flags,"story_path_"+npcId+"_action")?"action":"";
                if(branch!="")next=npcId+"_ending_"+branch;
            }
            // Commit only after every effect has passed validation.
            state.Clear();foreach(var pair in candidate)state[pair.Key]=pair.Value;
            return C.Obj("ok",true,"npc_reply",D.S(choice,"npc_reply"),"result",D.S(choice,"result"),"next_scene",next,"time_cost",cost,"completed",completed);
        }

        static void UpdateDirection(Dictionary<string,object> flags,List<Dictionary<string,object>> scenes,string npcId)
        {
            int care=0,action=0;string first="";
            foreach(var scene in scenes.OrderBy(x=>D.I(x,"order")))
            {
                string id=D.S(scene,"id");
                if(id.Contains("_ending_")||!D.B(flags,DoneKey(npcId,id)))continue;
                string choiceId=D.S(flags,"story_scene_"+npcId+"_"+D.I(scene,"order")+"_choice");
                var choice=C.L(scene,"choices").Select(D.Map).FirstOrDefault(x=>D.S(x,"id")==choiceId);
                if(choice==null)continue;
                string approach=D.S(choice,"approach",choiceId=="listen"?"care":choiceId=="act"?"action":"");
                if(approach!="care"&&approach!="action")continue;
                if(first=="")first=approach;
                int weight=Math.Max(1,Math.Min(20,D.I(scene,"decision_weight",1)));
                if(approach=="care")care+=weight;else action+=weight;
            }
            if(first=="")return;
            bool caring=care>action||(care==action&&first=="care");
            flags["story_score_"+npcId+"_care"]=care;
            flags["story_score_"+npcId+"_action"]=action;
            flags["story_path_"+npcId+"_care"]=caring;
            flags["story_path_"+npcId+"_action"]=!caring;
        }
    }
}
