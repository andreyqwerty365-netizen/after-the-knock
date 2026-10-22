using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    internal static class EventSystem
    {
        internal static Dictionary<string,object> Find(Dictionary<string,object> content,string id)
        {
            var entry=C.L(content,"events").Select(D.Map).FirstOrDefault(x=>D.S(x,"id")==id);return entry==null?C.Obj():D.Clone(entry);
        }
        internal static bool SafeWeather(Dictionary<string,object> s) { return !D.B(C.M(s,"weather"),"danger"); }
        internal static void Weather(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var entry=C.L(content,"weather").Select(D.Map).Where(x=>(D.I(x,"day",1)-1)*1440+D.I(x,"minute",480)<=C.Now(s)).OrderBy(x=>(D.I(x,"day",1)-1)*1440+D.I(x,"minute",480)).LastOrDefault();
            s["weather"]=entry==null?C.Obj("id","clear","name","Бледное небо","description","Свет неподвижен. Одного признака недостаточно.","temperature",12,"danger",false):D.Clone(entry);
        }
        static bool Conditions(Dictionary<string,object> s,Dictionary<string,object> e,bool expanded=false)
        {
            var conditions=C.M(e,"conditions");var flags=C.M(s,"flags");
            if(D.B(conditions,"generator_not_repaired")&&D.B(flags,"generator_repaired"))return false;
            foreach(var id in C.L(conditions,"residents"))if(D.S(C.Npc(s,Convert.ToString(id)),"status")!="resident")return false;
            foreach(var key in C.L(e,"flags_required"))if(!D.B(flags,Convert.ToString(key)))return false;
            foreach(var pair in C.M(conditions,"flags"))if(!flags.ContainsKey(pair.Key)||!Equals(flags[pair.Key],pair.Value))return false;
            string phase=D.S(conditions,"phase");int minute=D.I(s,"minute");if(phase=="night"&&(expanded?minute<1200&&minute>=420:minute<1080&&minute>=480))return false;if(phase=="deep_night"&&minute>=(expanded?420:480))return false;if(phase=="day"&&(minute<480||minute>=1200))return false;
            return true;
        }
        static void Mark(Dictionary<string,object> s,Dictionary<string,object> e)
        {
            C.M(s,"flags")["event_"+D.S(e,"id")]=true;foreach(var key in C.L(e,"flags_set"))C.M(s,"flags")[Convert.ToString(key)]=true;
        }
        internal static bool ArriveOpeningGuide(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(D.S(s,"visitor")!=""||D.S(C.Npc(s,"lev"),"status")!="outside")return false;var f=C.M(s,"flags");
            var e=C.L(content,"events").Select(D.Map).FirstOrDefault(v=>D.S(v,"type")=="visitor"&&D.S(v,"npc")=="lev"&&!D.B(f,"event_"+D.S(v,"id")));
            if(e==null)return false;Mark(s,e);s["visitor"]="lev";f["visitor_until"]=C.Now(s)+D.I(e,"deadline",180);f["door_questions"]=0;
            if(C.M(content,"campaign").Count>0){var npc=C.Npc(s,"lev");npc["location"]="outside";npc["door_text"]=D.S(e,"text");f["campaign_encounter"]=D.S(e,"id");f["campaign_meeting"]=D.I(e,"campaign_meeting");C.M(s,"visitor_questions")["lev"]=C.Obj("asked",new List<object>(),"last_question","","last_answer","");}
            JournalSystem.Note(s,"Стук у входа. За дверью — "+NarrativeSystem.VisitorName(s,"lev")+".");return true;
        }
        internal static bool Tick(Dictionary<string,object> s,Dictionary<string,object> content,bool sleeping)
        {
            Weather(s,content);var f=C.M(s,"flags");int now=C.Now(s);bool expanded=C.M(content,"campaign").Count>0;
            if(!StoryProgressionSystem.Enabled(s)&&D.S(s,"visitor")!=""&&!OpeningSystem.HoldFirstVisitor(s)&&((expanded&&D.I(s,"minute")>=420&&D.I(s,"minute")<1200)||now>=D.I(f,"visitor_until",now+1)&&(!sleeping||!TaskSystem.HasWatch(s))))
            {
                string guestId=D.S(s,"visitor");var guest=C.Npc(s,guestId);guest["status"]="refused";if(expanded)CampaignSystem.Resolve(s,C.M(content,"campaign"),guestId,"refuse");JournalSystem.Note(s,D.S(guest,"name")+" ушёл, не дождавшись ответа.");s["visitor"]="";
            }
            foreach(var task in C.L(s,"tasks").Select(D.Map))
            {
                if(D.S(task,"task")!="expedition"||D.B(task,"complication")||now<D.I(task,"midpoint"))continue;
                if(C.M(s,"pending_event").Count>0)break;
                task["complication"]=true;var expedition=Find(content,D.S(C.M(content,"expedition"),"event","expedition_warning"));
                if(expedition.Count==0)expedition=C.Obj("id","expedition_warning","title","Связь прерывается","text","Участник вылазки просит решение у аптечного поста.","choices",new List<object>{C.Obj("text","Вернуться"),C.Obj("text","Переждать и проверить настил"),C.Obj("text","Идти сразу")});
                expedition["npc"]=D.S(task,"npc");s["pending_event"]=expedition;Mark(s,expedition);
                if(sleeping){Resolve(s,content,1,true);JournalSystem.Note(s,"Пока вы спали, разведчик сам выбрал сухое укрытие.");}else return true;
            }
            foreach(var e in C.L(content,"events").Select(D.Map).Where(x=>x.ContainsKey("day")&&x.ContainsKey("minute")).OrderBy(x=>(D.I(x,"day")-1)*1440+D.I(x,"minute")))
            {
                int at=OpeningSystem.ArrivalAt(s,content,e);bool due=StoryProgressionSystem.Enabled(s)&&D.S(e,"type")=="visitor"?D.I(s,"day")>=D.I(e,"day")&&TimeCycleSystem.Phase(s)=="night":now>=at;
                if(!due||D.B(f,"event_"+D.S(e,"id"))||!OpeningSystem.AllowsEvent(s,e)||!Conditions(s,e,expanded))continue;
                if(D.S(e,"type")=="visitor")
                {
                    // Keep visitor arrivals inside the same window as the night porch art
                    // and lighting. A daytime timestamp stays pending instead of consuming it.
                    int localMinute=D.I(s,"minute");if(StoryProgressionSystem.Enabled(s)?TimeCycleSystem.Phase(s)!="night":localMinute>=420&&localMinute<1200)continue;
                    // A returning expedition occupies the same locked doorway. Leave this
                    // authored arrival pending until that encounter has been resolved.
                    if(D.S(s,"visitor")!=""||C.M(C.M(s,"modernization"),"returning").Count>0)continue;string id=D.S(e,"npc");if(!C.M(s,"npcs").ContainsKey(id))continue;
                    if(expanded&&id!="host"&&D.S(C.Npc(s,id),"status")!="outside"){Mark(s,e);continue;}
                    if(id=="lev"&&OpeningSystem.Active(s))OpeningSystem.FirstNightFailure(s);
                    Mark(s,e);s["visitor"]=id;f["visitor_until"]=now+D.I(e,"deadline",180);f["door_questions"]=0;
                    if(expanded){C.Npc(s,id)["status"]="outside";C.Npc(s,id)["location"]="outside";C.Npc(s,id)["door_text"]=D.S(e,"text");f["campaign_encounter"]=D.S(e,"id");f["campaign_meeting"]=D.I(e,"campaign_meeting");C.M(s,"visitor_questions")[id]=C.Obj("asked",new List<object>(),"last_question","","last_answer","");}
                    JournalSystem.Note(s,"Стук у входа. За дверью — "+NarrativeSystem.VisitorName(s,id)+".");if(expanded&&!sleeping)return true;continue;
                }
                // Immediate world consequences still happen while another crisis waits for the player.
                if(!D.B(f,"consequence_"+D.S(e,"id")))
                {
                    var consequences=C.M(e,"consequences");if(consequences.ContainsKey("generator")){s["generator"]=C.Clamp(D.F(consequences,"generator"));f["generator_failed"]=true;C.Add(C.M(s,"resources"),"water",-3,0,100000);}
                    f["consequence_"+D.S(e,"id")]=true;
                }
                if(C.M(s,"pending_event").Count>0)continue;Mark(s,e);
                if(C.L(e,"choices").Count==0){JournalSystem.Note(s,D.S(e,"text"));continue;}
                s["pending_event"]=DevelopmentSystem.PrepareEvent(s,e);
                if(sleeping)
                {
                    int preferred=TaskSystem.HasWatch(s)?0:C.L(e,"choices").Count-1;int chosen=preferred;
                    if(!Affordable(s,D.Map(C.L(e,"choices")[chosen])))
                    {chosen=-1;for(int i=C.L(e,"choices").Count-1;i>=0;i--)if(Affordable(s,D.Map(C.L(e,"choices")[i]))){chosen=i;break;}}
                    if(chosen<0){s["pending_event"]=C.Obj();JournalSystem.Note(s,"Решение отложили: припасов не хватило. "+D.S(e,"text"));}
                    else {Resolve(s,content,chosen,true);JournalSystem.Note(s,"Пока вы спали, ситуацию решили без вас.");}
                }
                else return true;
            }
            if(sleeping&&D.B(f,"stranger_admitted")&&!TaskSystem.HasWatch(s)&&(expanded?D.I(s,"minute")<420||D.I(s,"minute")>=1200:D.I(s,"minute")<480||D.I(s,"minute")>=1080))
            {s["ending"]="house_lost";s["ending_reason"]="intrusion";s["ending_title"]="Теперь хозяйка она";s["ending_text"]="Вы просыпаетесь в коридоре. Незнакомка сидит у окна и считает чужие голоса. Вера не отвечает. Дом остался прежним; ключи больше не ваши.";JournalSystem.Note(s,"Вы впустили портниху без дежурства. До рассвета в усадьбе стало на один голос больше.");return true;}
            if(sleeping&&D.I(s,"minute")==1320&&!TaskSystem.HasWatch(s)&&!D.B(f,"night_theft")){f["night_theft"]=true;C.Add(C.M(s,"resources"),"food",-2,0,100000);JournalSystem.Note(s,"Без дежурного пропали два пайка. На щеколде следы пальцев.");}
            if(D.B(f,"conflict_ignored")&&!D.B(f,"conflict_consequence")&&(sleeping||D.I(s,"minute")>=1080))
            {f["conflict_consequence"]=true;C.Add(C.Npc(s,"lev"),"health",-20);C.Add(C.M(s,"resources"),"food",-2,0,100000);JournalSystem.Note(s,"Оставленный конфликт закончился дракой. Нина больше не подходит к плите рядом со Львом.");}
            if(D.F(s,"sanity")<50&&!D.B(f,"hallucination")){f["hallucination"]=true;JournalSystem.Add(s,"mirror_shift","observation","Зеркало","На миг отражение не повторило движение. Когда вы подняли лампу, оно уже было вашим.");}
            f["sleep_or_unwatched_night"]=sleeping&&!TaskSystem.HasWatch(s)&&(D.I(s,"minute")<480||D.I(s,"minute")>=1320);
            if(D.F(C.M(s,"player"),"health")<=0)
            {
                string cause=D.S(f,"deprivation_cause"),weakness=cause=="food"?"Голод и слабость":cause=="water"?"Жажда и слабость":cause=="food_water"?"Голод и жажда":"Раны и слабость";
                s["ending"]="house_lost";s["ending_reason"]="deprivation";s["ending_title"]="Последний стук";
                s["ending_text"]=weakness+" не дали подняться. Вы слышите, как Вера зовёт из коридора, но сил открыть глаза уже нет. Усадьба пережила ещё одну ночь. Вы — нет.";
                JournalSystem.Note(s,weakness+" не дали подняться. Последний стук остался без ответа.");return true;
            }
            foreach(var ending in C.L(content,"endings").Select(D.Map).OrderByDescending(x=>D.I(x,"priority")))
            {
                if(D.S(ending,"id")=="evacuation")continue;if(EndingConditions(s,ending)){s["ending"]=D.S(ending,"id");JournalSystem.Note(s,"Вы проснулись от щелчка внутреннего замка. У дома теперь другая хозяйка.");return true;}
            }
            return false;
        }
        internal static bool EndingConditions(Dictionary<string,object> s,Dictionary<string,object> ending)
        {
            var conditions=C.M(ending,"hidden_conditions");if(conditions.Count==0)return false;var flags=C.M(s,"flags");
            foreach(var pair in conditions)
            {
                bool value=pair.Key=="safe_weather"?SafeWeather(s):D.B(flags,pair.Key);
                if(pair.Key=="generator_repaired")value=value&&D.F(s,"generator")>10&&D.F(C.M(s,"resources"),"fuel")>0;
                if(value!=Convert.ToBoolean(pair.Value))return false;
            }
            return true;
        }
        internal static bool Affordable(Dictionary<string,object> s,Dictionary<string,object> choice)
        {
            foreach(var key in C.L(choice,"requires"))if(!D.B(C.M(s,"flags"),Convert.ToString(key)))return false;
            if(D.B(choice,"allow_shortfall"))return true;var r=C.M(s,"resources");foreach(var pair in C.M(C.M(choice,"effects"),"resources"))if(!C.Number(pair.Value)||!r.ContainsKey(pair.Key)||(Convert.ToDouble(pair.Value)<0&&D.F(r,pair.Key)+Convert.ToDouble(pair.Value)<0))return false;return true;
        }
        static void Effects(Dictionary<string,object> s,Dictionary<string,object> effects)
        {
            foreach(var pair in C.M(effects,"resources"))C.Add(C.M(s,"resources"),pair.Key,Convert.ToDouble(pair.Value),0,100000);
            foreach(var pair in C.M(effects,"flags"))C.M(s,"flags")[pair.Key]=pair.Value;
            if(effects.ContainsKey("sanity"))C.Add(s,"sanity",D.F(effects,"sanity"));
            foreach(var pair in C.M(effects,"npcs")){var npc=C.Npc(s,pair.Key);foreach(var change in D.Map(pair.Value)){if(C.Number(change.Value))C.Add(npc,change.Key,Convert.ToDouble(change.Value));else npc[change.Key]=change.Value;}}
        }
        internal static void Resolve(Dictionary<string,object> s,Dictionary<string,object> content,int index,bool automatic=false)
        {
            var e=C.M(s,"pending_event");var choice=D.Map(C.L(e,"choices")[index]);Effects(s,C.M(choice,"effects"));DevelopmentSystem.QueueChoice(s,e,choice);string id=D.S(e,"id");
            if(id=="expedition_warning")foreach(var task in C.L(s,"tasks").Select(D.Map))if(D.S(task,"task")=="expedition"&&D.S(task,"npc")==D.S(e,"npc"))
            {if(index==0){task["recalled"]=true;task["finish_at"]=C.Now(s)+60;}else if(index==1)task["finish_at"]=D.I(task,"finish_at")+60;else task["reckless"]=true;}
            if(id=="conflict"&&index<2){C.Add(C.Npc(s,"lev"),"trust",8);C.Add(C.Npc(s,"nina"),"trust",8);C.M(s,"flags")["conflict_resolved"]=true;}
            if(id=="suspicious_knock")
            {if(index==2)C.Add(C.M(s,"player"),"health",-15);else JournalSystem.Add(s,"duplicate_voice","contradiction","Входная дверь","За дверью голос Веры. Сама Вера говорит, что не выходила. Причина противоречия неизвестна.");}
            if(id=="impossible_incident")JournalSystem.FromContent(s,content,"impossible_tracks","Мокрые следы заканчиваются у сухой стены. Замок не повреждён.");
            JournalSystem.Note(s,(automatic?"Без вас выбрали: ":"Вы выбрали: ")+D.S(choice,"text")+".");if(D.S(choice,"result")!="")JournalSystem.Note(s,D.S(choice,"result"));s["pending_event"]=C.Obj();
        }
    }
}
