using System;
using System.Collections.Generic;
namespace AfterTheKnock
{
    public static class StoryPeepholeSystem
    {
        static Dictionary<string,object> F(Dictionary<string,object> s)=>C.M(s,"flags");
        public static bool Enabled(Dictionary<string,object> s)=>D.B(F(s),"story_peephole_flow");
        static Dictionary<string,object> Context(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var returning=C.M(C.M(s,"modernization"),"returning");string visitor=D.S(s,"visitor"),kind="empty",id="",portrait="",text="";
            if(returning.Count>0)
            {kind="returning";id=D.S(returning,"id")+"/"+D.I(returning,"at")+"/"+D.S(returning,"entity_id");portrait=D.S(returning,"character_id");text="В глазок видно человека у закрытой двери. Внешность знакома, но это не подтверждает личность. "+D.S(ReturningSystem.Snapshot(s),"text");}
            else if(visitor!="")
            {kind="visitor";id=visitor+"/"+D.S(F(s),"campaign_encounter")+"/"+D.I(F(s),"campaign_meeting");portrait=visitor;text=D.S(C.Npc(s,visitor),"door_text");if(string.IsNullOrWhiteSpace(text))text="На крыльце стоит человек и ждёт ответа. По одному внешнему виду его намерения не определить.";}
            else if(MainlineSystem.Enabled(s)&&MainlineSystem.WorldHost(s,MainlineSystem.Stage(s,content)))
            {kind="host";id=D.S(C.M(s,"mainline_state"),"stage")+"/"+D.I(F(s),"mainline_rescue_appointment_at");portrait="host";text="На крыльце видна фигура человека в пальто. Он остаётся у закрытой двери. Через глазок видны внешность и положение человека, но не его намерения.";}
            else text=D.S(ExteriorSystem.Snapshot(s,content,"door"),"description","За закрытой дверью пустое крыльцо.");
            string phase=TimeCycleSystem.Phase(s);int visitDay=D.I(s,"day")-(phase=="night"&&D.I(s,"minute")<480?1:0);
            string key=kind+"/"+id+"/"+visitDay+"/"+phase+"/"+D.I(F(s),"story_peephole_epoch")+"/"+text;
            return C.Obj("kind",kind,"key",key,"text",text,"portrait_id",portrait,"art","Art/Exterior/porch","title",kind=="empty"?"Крыльцо за дверью":"Фигура у закрытой двери");
        }
        public static bool HasEncounter(Dictionary<string,object> s,Dictionary<string,object> content)=>D.S(Context(s,content),"kind")!="empty";
        public static bool Fresh(Dictionary<string,object> s,Dictionary<string,object> content)=>Enabled(s)&&D.S(F(s),"story_peephole_text")!=""&&D.S(F(s),"story_peephole_key")==D.S(Context(s,content),"key");
        public static string Guide(Dictionary<string,object> s)
        {
            string speaker=C.IsResident(C.Npc(s,"vera"))?"Вера: «Сначала подойди к входной двери и посмотри в глазок. ":C.IsResident(C.Npc(s,"lev"))?"Лев: «Сначала глянь через глазок у входной двери. ":"Напоминаю себе: сначала посмотрю через глазок у входной двери. ";
            return speaker+"Запиши, что видно на крыльце. Внешность не доказывает, кто перед нами и правдивы ли его слова. Вопросы зададим через закрытую дверь, решение примем отдельно"+(speaker.Contains("«")?"».":".");
        }
        public static string Consequence(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            if(D.S(F(s),"story_peephole_text")=="")return "Осмотр ещё не записан. Открытие панели не заменяет явного взгляда через глазок.";
            if(!Fresh(s,content))return "Это прежний осмотр. Посетитель, встреча или условия на крыльце изменились; для нового решения нужен новый взгляд.";
            return "Увиденное записано для этой встречи. Личность, правдивость слов и безопасность гостя этим не подтверждены. Вопросы и решение остаются отдельными действиями; прежние варианты и ограничения сохраняются.";
        }
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var f=F(s);var context=Context(s,content);bool fresh=Fresh(s,content);
            return C.Obj("enabled",Enabled(s),"has_observation",D.S(f,"story_peephole_text")!="","text",D.S(f,"story_peephole_text"),"at",D.I(f,"story_peephole_at"),"fresh",fresh,"ready",fresh,"kind",D.S(context,"kind"),"portrait_id",D.S(context,"portrait_id"),"art",D.S(context,"art"),"title",D.S(context,"title"),"guide",Guide(s),"consequence",Consequence(s,content));
        }
        internal static string Record(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var f=F(s);var context=Context(s,content);string key=D.S(context,"key"),text=D.S(context,"text");
            if(D.S(f,"story_peephole_key")==key&&D.S(f,"story_peephole_text")==text&&D.I(f,"story_peephole_at",-1)==C.Now(s))return text+"\n\n"+Consequence(s,content);
            f["story_peephole_key"]=key;f["story_peephole_text"]=text;f["story_peephole_at"]=C.Now(s);f["story_peephole_serial"]=D.I(f,"story_peephole_serial")+1;
            JournalSystem.Add(s,"story_peephole_"+D.I(f,"story_peephole_serial"),"observation","Глазок · крыльцо",text,"peephole","visible_porch");return text+"\n\n"+Consequence(s,content);
        }
        internal static string DecisionProblem(Dictionary<string,object> s,Dictionary<string,object> content,string kind)
        {if(!Enabled(s))return "";return D.S(Context(s,content),"kind")==kind&&Fresh(s,content)?"":"Перед решением о посетителе нужен явный осмотр крыльца через глазок. "+Guide(s);}
        internal static string MainlineProblem(Dictionary<string,object> s,Dictionary<string,object> content,Dictionary<string,object> stage,Dictionary<string,object> action,string room)
        {
            if(!Enabled(s)||room!="door"||D.S(action,"operation")=="contact_guest"||D.S(stage,"id")!=D.S(C.M(s,"mainline_state"),"stage"))return "";
            return D.S(Context(s,content),"kind")=="host"?DecisionProblem(s,content,"host"):"";
        }
        internal static string AfterDecision(Dictionary<string,object> s,string action,string result)
        {
            if(!Enabled(s))return result;
            string observed=D.S(F(s),"story_peephole_text"),choice=action=="door_admit"||action=="return_admit"?"Дверь открыли и впустили гостя.":action=="door_isolate"||action=="return_isolate"?"Гостя впустили в изоляцию; это решение не заменяет дальнейшей проверки.":action=="door_supply"?"Припасы передали наружу, гостя в дом не впустили.":action=="door_refuse"||action=="return_refuse"?"Во входе отказали; дверь осталась закрыта.":"После осмотра продолжили встречу у закрытой двери на прежних условиях.";
            string note="Через глазок перед решением было видно: «"+observed+"». "+choice+" Вид с крыльца не доказывал правдивость слов.";
            JournalSystem.Add(s,"story_peephole_result_"+D.I(F(s),"story_peephole_serial"),"observation","Осмотр и решение у двери",note,"peephole","decision");F(s)["story_peephole_epoch"]=D.I(F(s),"story_peephole_epoch")+1;
            return result+(result==""?"":"\n\n")+note;
        }
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> PeepholeObservationSnapshot()=>StoryPeepholeSystem.Snapshot(State,Content);
    }
}
