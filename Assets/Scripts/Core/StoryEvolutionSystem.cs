using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public static class StoryEvolutionSystem
    {
        public static void Register(Dictionary<string,object> content,Dictionary<string,object> definition){if(definition.Count>0)content["story_evolution"]=definition;}
        public static bool Enabled(Dictionary<string,object> content)=>C.M(content,"story_evolution").Count>0;
        public static Dictionary<string,object> Progress(Dictionary<string,object> state)=>C.M(state,"story_evolution_state");
        public static string CommitProblem(Dictionary<string,object> state,Dictionary<string,object> content,string stage,string action)
            =>Enabled(content)&&stage=="dated_evidence"&&action=="compare_dated_evidence"&&!D.B(C.M(state,"flags"),"story_evidence_verified")?"Сначала сверю даты и проверю, что действительно доказывают документы. Папка остаётся у радио.":"";
        public static string Problem(Dictionary<string,object> state,Dictionary<string,object> content,Dictionary<string,object> payload)
        {
            if(!Enabled(content)||D.S(C.M(state,"mainline_state"),"stage")!="dated_evidence"||D.S(C.M(state,"mainline_state"),"status")!="active"||D.S(payload,"stage")!="dated_evidence"||D.S(payload,"action")!="compare_dated_evidence")return "Эта сверка сейчас недоступна.";
            if(D.S(payload,"room")!="radio")return "Сверю бумаги у радио, рядом с записанным сообщением.";
            var stage=MainlineSystem.Stage(state,content);var action=MainlineSystem.Options(state,stage).FirstOrDefault(x=>D.S(x,"id")=="compare_dated_evidence");
            if(action==null)return "В папке нет этого дела.";
            string problem=MainlineSystem.ActionProblem(state,stage,action,"radio",content);
            return problem!=""&&problem==MainlineWorkSystem.Problem(state,"dated_evidence","compare_dated_evidence")?"":problem;
        }
        public static string Apply(Dictionary<string,object> state,Dictionary<string,object> content,string operation,Dictionary<string,object> payload)
        {
            string problem=Problem(state,content,payload);if(problem!="")return problem;
            var p=Progress(state);if(operation=="begin")
            {
                if(p.Count==0){p=C.Obj("version",1,"stage","dated_evidence","read",new List<object>(),"sequence",new List<object>{"","","",""},"feedback","");state["story_evolution_state"]=p;}
                return "";
            }
            if(p.Count==0)return "Сначала открою папку.";
            string id=D.S(payload,"document");var documents=C.L(C.M(content,"story_evolution"),"documents").Select(D.Map).ToList();var document=documents.FirstOrDefault(x=>D.S(x,"id")==id);
            if(operation=="inspect")
            {
                if(document==null)return "Нет такой страницы.";
                if(!C.L(p,"read").Contains(id))C.L(p,"read").Add(id);
                JournalSystem.Add(state,"story_document_"+id,"document",D.S(document,"source"),D.S(document,"body"),"recording_date","source");return "";
            }
            if(operation=="place")
            {
                object raw=D.Get(payload,"slot");if(document==null||!C.L(p,"read").Contains(id)||!C.Number(raw)||Convert.ToDouble(raw)!=Math.Floor(Convert.ToDouble(raw))||Convert.ToDouble(raw)<0||Convert.ToDouble(raw)>3)return "Сначала прочту страницу, затем выберу место в последовательности.";
                int slot=Convert.ToInt32(raw);var sequence=C.L(p,"sequence");for(int i=0;i<sequence.Count;i++)if(Convert.ToString(sequence[i])==id)sequence[i]="";sequence[slot]=id;
                p["feedback"]="";C.M(state,"flags")["story_evidence_verified"]=false;return "";
            }
            if(operation=="conclude")
            {
                string answer=D.S(payload,"answer");if(!new[]{"forged","helper_lied","old_and_known"}.Contains(answer))return "Выберу вывод, который можно проверить.";
                C.M(state,"flags")["story_evidence_verified"]=false;
                bool ordered=C.L(p,"sequence").Select(Convert.ToString).SequenceEqual(new[]{"journal","order","report","reply"});
                bool read=documents.All(x=>C.L(p,"read").Contains(D.S(x,"id")));
                if(!ordered||!read){p["feedback"]="В последовательности остались пробелы. Сверю даты в самих страницах: получение голоса, поручение, доставка и ответ.";return "";}
                if(answer=="forged"){p["feedback"]="Запись в журнале подтверждает получение голоса, но не доказывает подделку. Подозрение о голосе остаётся без основания.";return "";}
                if(answer=="helper_lied"){p["feedback"]="Доклад и ответ подтверждают доставку помощи. Слова Виктора согласуются с этими бумагами; обвинение пока не обосновано.";return "";}
                if(D.I(C.M(state,"flags"),"mainline_recording_claimed_day",9)<=2)return "Сначала уточню, какую дату назвал Хозяин.";
                C.M(state,"flags")["story_evidence_verified"]=true;p["feedback"]="Голос получили на второй день. Ответ на доклад датирован до девятого: Хозяин уже знал о помощи. Доказана подмена даты; подделка голоса из этого не следует.";
                JournalSystem.Add(state,"story_limited_proof","fact","Сверка четырёх источников",D.S(p,"feedback"),"recording_date","dated_context");
                if(MainlineWorkSystem.Matches(state,"dated_evidence","compare_dated_evidence"))foreach(string piece in MainlineWorkSystem.Pieces("dated_evidence","papers"))MainlineWorkSystem.Input(state,"dated_evidence","compare_dated_evidence",piece,1);
                return "";
            }
            return "Нет такого способа проверки.";
        }
        public static bool Validate(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            var flags=C.M(state,"flags");
            if(flags.ContainsKey("story_rescue_plan")&&!new[]{"light","water","medicine"}.Contains(D.S(flags,"story_rescue_plan")))return false;
            if(!state.ContainsKey("story_evolution_state"))return !D.B(flags,"story_evidence_verified");if(!(D.Get(state,"story_evolution_state") is Dictionary<string,object>))return false;
            var p=Progress(state);if(D.I(p,"version")!=1||D.S(p,"stage")!="dated_evidence"||!(D.Get(p,"read") is List<object>)||!(D.Get(p,"sequence") is List<object>)||C.L(p,"sequence").Count!=4)return false;
            var ids=new[]{"journal","order","report","reply"};var read=C.L(p,"read").Select(Convert.ToString).ToList();var sequence=C.L(p,"sequence").Select(Convert.ToString).ToList();
            if(read.Any(x=>!ids.Contains(x))||read.Distinct().Count()!=read.Count||sequence.Any(x=>x!=""&&(!ids.Contains(x)||!read.Contains(x)))||sequence.Where(x=>x!="").Distinct().Count()!=sequence.Count(x=>x!=""))return false;
            return !D.B(C.M(state,"flags"),"story_evidence_verified")||(read.Count==4&&sequence.SequenceEqual(ids));
        }
        public static string Diagnostic(Dictionary<string,object> state)
        {
            if(D.F(state,"generator")>=90)return "Генератор работает ровно. Сейчас вмешательство не нужно.";
            int fault=D.I(state,"day")%3;return fault==0?"Двигатель держит обороты без нагрузки, но лампа гаснет при подключении линии. На клемме виден люфт.":fault==1?"Под нагрузкой двигатель захлёбывается. На топливной линии виден перегиб; клеммы закреплены.":"С двумя линиями двигатель проседает, с одной работает ровно. Топливная линия свободна, клеммы закреплены.";
        }
        public static bool CorrectDiagnosis(Dictionary<string,object> state,string answer)=>answer==(D.I(state,"day")%3==0?"contact":D.I(state,"day")%3==1?"fuel_line":"load");
        public static Dictionary<string,object> RescueQuote(string plan)=>plan=="water"?C.Obj("water",1):plan=="medicine"?C.Obj("medicine",1):C.Obj();
        public static void AfterMainline(Dictionary<string,object> state,string stage)
        {
            var f=C.M(state,"flags");if(stage=="host_admission"&&D.B(f,"story_evidence_verified"))f["story_host_date_challenged"]=true;
            if(stage=="rescue_return")
            {
                string plan=D.S(f,"story_rescue_plan");if(plan=="water")C.Add(C.Npc(state,"denis"),"fatigue",-8);
                if(plan!="")JournalSystem.Note(state,plan=="water"?"Запасная фляга пригодилась на обратном пути; Денису легче держать темп.":plan=="medicine"?"Отдельный пакет для возвращения остался сухим; он ещё не использован.":"Лёгкий комплект не замедлил группу. Дополнительных запасов на обратный путь не было.");
            }
            if(stage=="nina_injury"&&D.S(f,"story_rescue_plan")=="medicine"){C.Add(C.Npc(state,"nina"),"health",4);JournalSystem.Note(state,"Сухой пакет пригодился при помощи Нине после удара о косяк.");}
        }
        public static string ResultMemory(Dictionary<string,object> state,string stage)
        {
            string plan=D.S(C.M(state,"flags"),"story_rescue_plan");
            if(stage=="rescue_return"&&plan=="water")return "На обратном пути выдаю воду из отдельной фляги. Денису легче выдержать последние шаги до дома.";
            if(stage=="nina_injury"&&plan=="medicine")return "Достаю сухой пакет, отложенный перед выходом. Нина не ищет чистую упаковку среди мокрых вещей; помощь начинается сразу.";
            return "";
        }
    }
}
