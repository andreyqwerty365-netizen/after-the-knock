using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AfterTheKnock
{
    public static class GameContent
    {
        public static Dictionary<string,object> Load(string directory)
        {
            var content=Read(directory,"content.json",true);
            var campaign=Read(directory,"campaign.json",false);
            if(campaign.Count>0){content["campaign"]=campaign;CampaignSystem.ApplyContent(content);}
            var stories=Read(directory,"character-stories.json",false);
            if(stories.Count>0)content["character_stories"]=C.L(stories,"stories");
            var modernization=Read(directory,"modernization.json",false);
            if(modernization.Count>0)content["modernization"]=modernization;
            var expansion=Read(directory,"expanded-events.json",false);
            foreach(var item in C.L(expansion,"events"))C.L(content,"events").Add(item);
            foreach(string view in new[]{"garden","neighbor"})
                foreach(var item in C.L(expansion,"exterior_"+view).Select(D.Map))
                {
                    var stage=D.Clone(item);
                    if(!stage.ContainsKey("description"))stage["description"]=D.S(stage,"text");
                    C.L(C.M(content,"exterior"),view).Add(stage);
                }
            var horror=Read(directory,"horror.json",false);
            if(horror.Count>0&&campaign.Count>0)
            {
                content["horror"]=horror;
                foreach(var item in C.L(horror,"events"))C.L(content,"events").Add(item);
            }
            var development=Read(directory,"development.json",false);
            if(development.Count>0&&campaign.Count>0)
            {
                content["development"]=development;C.M(campaign,"rules")["resident_capacity"]=9;
                foreach(var room in C.M(development,"rooms")){if(!C.M(content,"rooms").ContainsKey(room.Key))C.M(content,"rooms")[room.Key]=C.Obj();var target=C.M(C.M(content,"rooms"),room.Key);target["description"]=D.S(D.Map(room.Value),"description");}
                foreach(var item in C.L(development,"events"))C.L(content,"events").Add(item);
                foreach(var item in C.L(development,"anomalies"))C.L(horror,"anomalies").Add(item);
                foreach(var patch in C.L(development,"story_links").Select(D.Map))
                {
                    var story=C.L(content,"character_stories").Select(D.Map).FirstOrDefault(s=>D.S(s,"npc")==D.S(patch,"npc"));
                    if(story==null)continue;var scene=C.L(story,"scenes").Select(D.Map).FirstOrDefault();if(scene!=null)scene["opening"]=D.S(scene,"opening")+"\n\n"+D.S(patch,"opening");
                }
            }
            var narrative=Read(directory,"narrative.json",false);
            if(narrative.Count>0)
            {
                content["narrative"]=narrative;
                foreach(var template in C.L(content,"npcs").Select(D.Map))
                {
                    var profile=C.M(C.M(narrative,"characters"),D.S(template,"id"));
                    foreach(string field in new[]{"description","role","dialogue","reactions","door_text","door_identifies"})if(profile.ContainsKey(field))template[field]=D.Get(profile,field);
                    string id=D.S(template,"id");foreach(var arrival in C.L(campaign,"arrivals").Select(D.Map).Where(a=>D.S(a,"npc")==id))if(profile.ContainsKey("door_text"))arrival["approach"]=D.S(profile,"door_text");
                    foreach(var e in C.L(content,"events").Select(D.Map).Where(e=>D.S(e,"type")=="visitor"&&D.S(e,"npc")==id))if(profile.ContainsKey("door_text"))e["text"]=D.S(profile,"door_text");
                }
                foreach(var patch in C.L(narrative,"story_patches").Select(D.Map))
                {
                    var story=C.L(content,"character_stories").Select(D.Map).FirstOrDefault(s=>D.S(s,"npc")==D.S(patch,"npc"));if(story==null)continue;
                    foreach(string field in new[]{"fallback","fallback_tired","fallback_isolated"})if(patch.ContainsKey(field))story[field]=D.Get(patch,field);
                    foreach(var authored in C.L(patch,"scenes").Select(D.Map))
                    {
                        var scene=C.L(story,"scenes").Select(D.Map).FirstOrDefault(s=>D.S(s,"id")==D.S(authored,"id"));if(scene==null)continue;
                        foreach(string field in new[]{"title","opening","time_cost","day_min","event_requires"})if(authored.ContainsKey(field))scene[field]=D.Get(authored,field);
                        foreach(var answer in C.L(authored,"choices").Select(D.Map))
                        {
                            var choice=C.L(scene,"choices").Select(D.Map).FirstOrDefault(q=>D.S(q,"id")==D.S(answer,"id"));if(choice==null)continue;
                            foreach(string field in new[]{"text","npc_reply","result","time_cost"})if(answer.ContainsKey(field))choice[field]=D.Get(answer,field);
                            foreach(var flag in C.M(answer,"flags"))C.M(C.M(choice,"effects"),"flags")[flag.Key]=flag.Value;
                        }
                    }
                }
            }
            var mainline=Read(directory,"mainline.json",false);
            if(mainline.Count>0){content["mainline"]=mainline;MainlineSystem.Register(content);}
            StoryEvolutionSystem.Register(content,Read(directory,"story-evolution.json",false));
            HouseMemorySystem.Register(content,Read(directory,"house-memory.json",false));
            if(C.M(content,"campaign").Count>0)TimeCycleSystem.Register(content);return content;
        }
        static Dictionary<string,object> Read(string directory,string file,bool required)
        {
            string path=Path.Combine(directory,file);
            if(!File.Exists(path)){if(required)throw new FileNotFoundException("Missing game content",path);return C.Obj();}
            var result=D.Map(Json.Parse(File.ReadAllText(path)));
            if(result.Count==0)throw new InvalidDataException("Empty or invalid content: "+file);
            return result;
        }
    }
}
