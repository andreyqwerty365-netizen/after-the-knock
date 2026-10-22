using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    /// <summary>Investigable house anomalies, paced by calendar parts in story mode and saved minutes in legacy mode.</summary>
    public static class HorrorSystem
    {
        public static bool Enabled(Dictionary<string,object> content)=>D.B(C.M(content,"horror"),"enabled");
        public static void Initialize(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!Enabled(content))return;
            if(C.M(state,"horror_state").Count==0)state["horror_state"]=C.Obj("active","echo","observed",false,"pressure",22d,"sequence",0,"started_at",C.Now(state),"expires_at",C.Now(state)+100,"next_at",C.Now(state)+200,"sealed_until",0,"missed",0,"solved",0,"cue_serial",1);
            var h=C.M(state,"horror_state");if(!StoryProgressionSystem.Enabled(state)||D.I(h,"story_clock_version")>=2)return;
            if(D.I(h,"story_clock_version")==1)
            {
                h["story_ward_until"]=MigrateWard(state,h);
                foreach(string key in new[]{"story_started_boundary","story_closed_boundary"})h[key]=MigrateBoundary(state,D.S(h,key));
                h["story_clock_version"]=2;return;
            }
            // Import an old investigation once, including an already overdue clue.
            // The first story boundary, rather than its old minute deadline, ends it.
            h["story_clock_version"]=2;h["story_started_boundary"]=Boundary(state);
            h["story_closed_boundary"]=D.S(h,"active")==""?Boundary(state):"";
            h["story_ward_until"]=C.Now(state)<D.I(h,"sealed_until")?BoundaryIndex(state)+1:-1;
        }
        // A rescue can cross midnight without ending its night. The minute is only
        // an anchor for the authored calendar part; actions still spend no time.
        static int BoundaryDay(Dictionary<string,object> s)=>D.I(s,"day",1)-(StoryProgressionSystem.Phase(s)=="night"&&D.I(s,"minute")<480?1:0);
        static string Boundary(Dictionary<string,object> s)=>BoundaryDay(s)+":"+StoryProgressionSystem.Phase(s);
        static int BoundaryIndex(Dictionary<string,object> s)=>BoundaryDay(s)*3+(StoryProgressionSystem.Phase(s)=="morning"?0:StoryProgressionSystem.Phase(s)=="evening"?1:2);
        static string MigrateBoundary(Dictionary<string,object> s,string key)
        {
            // Only the current civil day's old night key can alias an earlier
            // actual night. Older keys cannot match or suppress the current part.
            string old=D.I(s,"day",1)+":night";
            return key==old&&(StoryProgressionSystem.Phase(s)!="night"||D.I(s,"minute")<480)?(D.I(s,"day",1)-1)+":night":key;
        }
        static int MigrateWard(Dictionary<string,object> s,Dictionary<string,object> h)
        {
            int until=D.I(h,"story_ward_until",-1);if(until<0)return until;
            // v1 saved the civil day but not the cast minute. The successful
            // action log preserves that minute even after several later parts.
            foreach(string line in C.L(s,"log").OfType<string>().Reverse())
            {
                int marker=line.IndexOf(" — Вы заклеиваете щели",StringComparison.Ordinal);if(!line.StartsWith("День ",StringComparison.Ordinal)||marker<5)continue;
                string[] stamp=line.Substring(5,marker-5).Split(new[]{',',':'});int day,hour,minute;
                if(stamp.Length!=3||!int.TryParse(stamp[0],out day)||!int.TryParse(stamp[1],out hour)||!int.TryParse(stamp[2],out minute)||day<1||hour<0||hour>23||minute<0||minute>59)continue;
                int time=hour*60+minute,part=time<480||time>=1200?2:time>=980?1:0;
                if(day*3+part+1==until)return until-(part==2&&time<480?3:0);
            }
            // For old saves with a trimmed log, the current day's future-looking
            // night deadline still identifies the predawn alias unambiguously.
            int cast=until-1;
            return cast%3==2&&cast/3==D.I(s,"day",1)&&(StoryProgressionSystem.Phase(s)!="night"||D.I(s,"minute")<480)?until-3:until;
        }
        static bool StorySealed(Dictionary<string,object> s,Dictionary<string,object> h)
            =>D.I(h,"story_clock_version")>=1?BoundaryIndex(s)<=D.I(h,"story_ward_until",-1):C.Now(s)<D.I(h,"sealed_until");
        static string AnomalyText(Dictionary<string,object> state,Dictionary<string,object> anomaly,string field)
        {
            // The main breaker can disconnect the house while the engine still runs.
            bool running=FirstDaysSystem.GeneratorRunning(state)&&D.F(state,"generator")>10&&D.F(C.M(state,"resources"),"fuel")>0;
            return D.S(anomaly,"id")=="second_engine"&&running?D.S(anomaly,field+"_running",D.S(anomaly,field)):D.S(anomaly,field);
        }
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!Enabled(content))return C.Obj();
            var h=C.M(state,"horror_state");string id=D.S(h,"active");
            var anomaly=C.L(C.M(content,"horror"),"anomalies").Select(D.Map).FirstOrDefault(a=>D.S(a,"id")==id)??C.Obj();
            var result=D.Clone(h);result["title"]=D.S(anomaly,"title","Тихий дом");result["hint"]=anomaly.Count>0?AnomalyText(state,anomaly,"hint"):"Сейчас слышен только дождь. Можно заняться людьми и припасами.";
            result["clue"]=D.B(h,"observed")?D.S(h,"observed_clue",AnomalyText(state,anomaly,"clue")):"Сначала прислушайтесь. Дом повторяет звуки, но ошибается в деталях.";
            result["cue"]=D.S(anomaly,"cue","whisper");
            result["rule_hint"]=MainlineSystem.Enabled(state)?"Успешная проверка уменьшает тревогу дома и сохраняет правило в журнале. Ошибочная догадка усиливает тревогу; звук остаётся доступен для новой проверки.":"Проверенные правила дают новые решения в событиях. Успешная проверка уменьшает тревогу дома и сохраняет правило в журнале.";
            if(StoryProgressionSystem.Enabled(state)){result["timing_hint"]="Звук можно исследовать до следующей части суток. Чтение, проверки и поручения не приближают эту границу.";result["ward_active"]=StorySealed(state,h);result["ward_hint"]=StorySealed(state,h)?"Щели защищены до конца следующей после заклеивания части суток.":"Заклеить щели: защита на остаток текущей и следующую часть суток.";}
            return result;
        }
        public static void Tick(Dictionary<string,object> state,Dictionary<string,object> content,bool sleeping)
        {
            if(!Enabled(content)||!StoryProgressionSystem.Enabled(state)&&OpeningSystem.Active(state))return;Initialize(state,content);
            if(StoryProgressionSystem.Enabled(state)){TickStory(state,content,sleeping);return;}
            var h=C.M(state,"horror_state");int now=C.Now(state);
            if(D.S(h,"active")!=""&&now>=D.I(h,"expires_at"))
            {
                string id=D.S(h,"active");h["active"]="";h["observed"]=false;h.Remove("observed_clue");h["missed"]=D.I(h,"missed")+1;C.Add(h,"pressure",9,0,75);
                // The unease matters, but ignoring an optional investigation cannot soft-lock a long campaign.
                JournalSystem.Note(state,"Звук прекратился сам. На том месте осталась влажная полоса. Вы не выяснили, что отвечало из стены.");h["next_at"]=now+210;
                return;
            }
            if(sleeping||D.S(h,"active")!=""||now<D.I(h,"next_at")||now<D.I(h,"sealed_until")||C.M(state,"pending_event").Count>0||D.S(state,"visitor")!=""||D.S(state,"ending")!="")return;
            Spawn(state,content);
        }
        static void TickStory(Dictionary<string,object> state,Dictionary<string,object> content,bool sleeping)
        {
            var f=C.M(state,"flags");
            if(sleeping||OpeningSystem.Active(state)||D.B(f,"mainline_operation_active")||D.B(f,"mainline_host_waiting")||C.M(state,"pending_event").Count>0||D.S(state,"visitor")!=""||D.S(state,"ending")!="")return;
            var h=C.M(state,"horror_state");string boundary=Boundary(state);
            if(D.S(h,"active")!="")
            {
                if(D.S(h,"story_started_boundary")==boundary)return;
                h["active"]="";h["observed"]=false;h.Remove("observed_clue");h["missed"]=D.I(h,"missed")+1;C.Add(h,"pressure",9,0,75);
                JournalSystem.Note(state,"Началась следующая часть суток. Звук прекратился сам; осталась влажная полоса. Вы не выяснили, что отвечало из стены.");
            }
            if(D.S(h,"story_closed_boundary")==boundary||StorySealed(state,h))return;
            Spawn(state,content);
            if(D.S(h,"active")!="")h["story_started_boundary"]=boundary;
        }
        static void Spawn(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            var h=C.M(state,"horror_state");int now=C.Now(state);
            var anomalies=C.L(C.M(content,"horror"),"anomalies").Select(D.Map).Where(a=>D.I(state,"day")>=D.I(a,"day_min",1)&&(!D.B(a,"basement")||D.B(C.M(state,"flags"),"basement_unlocked"))).ToList();if(anomalies.Count==0)return;
            int next=D.I(h,"sequence")+1;string previous=D.S(h,"last_anomaly","echo");var candidates=anomalies.Where(a=>D.S(a,"id")!=previous).OrderBy(a=>D.I(C.M(h,"seen"),D.S(a,"id"))).ThenBy(a=>D.S(a,"id")).ToList();if(candidates.Count==0)candidates=anomalies;
            var a=candidates[(next+D.I(state,"day")+(int)D.F(h,"pressure"))%Math.Min(3,candidates.Count)];if(!(D.Get(h,"seen") is Dictionary<string,object>))h["seen"]=C.Obj();C.M(h,"seen")[D.S(a,"id")]=D.I(C.M(h,"seen"),D.S(a,"id"))+1;h["last_anomaly"]=D.S(a,"id");h["sequence"]=next;h["active"]=D.S(a,"id");h["observed"]=false;h["started_at"]=now;h["expires_at"]=now+150;h["cue_serial"]=D.I(h,"cue_serial")+1;
            h.Remove("observed_clue");JournalSystem.Note(state,AnomalyText(state,a,"hint"));
        }
        internal static string Problem(Dictionary<string,object> state,Dictionary<string,object> content,string action,Dictionary<string,object> payload)
        {
            if(!Enabled(content))return "Дом пока не отвечает на это действие.";
            var h=C.M(state,"horror_state");
            if(action=="ward")return (StoryProgressionSystem.Enabled(state)?StorySealed(state,h):C.Now(state)<D.I(h,"sealed_until"))?(StoryProgressionSystem.Enabled(state)?"Полосы держатся до конца следующей после заклеивания части суток.":"Полосы ещё держатся. Подождите, прежде чем менять их."):D.F(C.M(state,"resources"),"materials")<1?"Для проверки щелей нужен один комплект материалов.":"";
            if(D.S(h,"active")=="")return "Сейчас в доме нет звука, который можно проверить.";
            if(action=="listen")return D.B(h,"observed")?"Вы уже разобрали этот звук. Проверьте свою догадку у предмета.":"";
            if(!D.B(h,"observed"))return "Сначала прислушайтесь к звуку. Для решения нужна проверяемая деталь.";
            return new[]{"radio","mirror","door","storage","pump","generator","kitchen","bedroom"}.Contains(D.S(payload,"method"))?"":"Выберите доступный предмет для проверки.";
        }
        internal static string Apply(Dictionary<string,object> state,Dictionary<string,object> content,string action,Dictionary<string,object> payload)
        {
            Initialize(state,content);var h=C.M(state,"horror_state");int now=C.Now(state);bool story=StoryProgressionSystem.Enabled(state);
            if(action=="ward")
            {
                C.Add(C.M(state,"resources"),"materials",-1,0,100000);C.Add(h,"pressure",-12,0,75);
                if(story){h["story_ward_until"]=BoundaryIndex(state)+1;return "Вы заклеиваете щели и вкладываете бумажки в дверные рамы. До конца следующей части суток дом не начнёт новый звук. Уже услышанное остаётся доступно до ближайшей смены части суток.";}
                h["sealed_until"]=now+150;
                // A seal buys time to investigate the same anomaly; it does not erase evidence.
                if(D.S(h,"active")!="")h["expires_at"]=Math.Max(D.I(h,"expires_at"),now+150);
                return "Вы заклеиваете щели и вкладываете бумажки в дверные рамы. Следующие два часа дом не сможет начать новый звук. Уже услышанное никуда не ушло.";
            }
            string id=D.S(h,"active");var a=C.L(C.M(content,"horror"),"anomalies").Select(D.Map).First(x=>D.S(x,"id")==id);
            if(action=="listen")
            {
                h["observed"]=true;string clue=AnomalyText(state,a,"clue");h["observed_clue"]=clue;JournalSystem.Add(state,"house_clue_"+D.I(h,"sequence"),"observation",D.S(a,"title"),clue,"house_sound",id);return clue;
            }
            if(D.S(payload,"method")!=D.S(a,"method"))
            {C.Add(h,"pressure",12,0,75);h["cue_serial"]=D.I(h,"cue_serial")+1;return D.S(a,"wrong","Звук стал ближе. Эта догадка не объясняет услышанного.");}
            h["active"]="";h["observed"]=false;h.Remove("observed_clue");h["solved"]=D.I(h,"solved")+1;h["next_at"]=now+210;C.Add(h,"pressure",-18,0,75);
            if(story)h["story_closed_boundary"]=Boundary(state);
            if(D.S(payload,"method")=="mirror")C.M(state,"flags")["opening_mirror_covered"]=true;
            C.M(state,"flags")["house_rule_"+id]=true;
            string result=AnomalyText(state,a,"result");JournalSystem.Add(state,"house_rule_"+id,"fact","Правило дома",result,"house_rule",id);return result;
        }
    }
}
