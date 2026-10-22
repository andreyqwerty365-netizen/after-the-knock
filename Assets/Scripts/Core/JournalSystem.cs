using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    internal static class JournalSystem
    {
        internal static void Note(Dictionary<string,object> s,string text)
        {
            var log=C.L(s,"log");int minute=D.I(s,"minute");
            log.Add(string.Format("День {0}, {1:00}:{2:00} — {3}",D.I(s,"day"),minute/60,minute%60,text));
            if(log.Count>70)log.RemoveAt(0);
        }
        internal static void Add(Dictionary<string,object> s,string id,string kind,string source,string text,string topic="",string claim="")
        {
            var journal=C.L(s,"journal");if(journal.Any(x=>D.S(D.Map(x),"id")==id))return;
            Dictionary<string,object> other=null;
            if(topic!=""&&claim!="")
                foreach(var value in journal)
                { var item=D.Map(value);if(D.S(item,"topic")==topic&&Incompatible(D.S(item,"claim"),claim))other=item; }
            var added=Entry(s,id,kind,source,text,topic,claim);journal.Add(added);
            if(other!=null)
            {
                string otherId=D.S(other,"id");Link(added,otherId);Link(other,id);
                var contradiction=Entry(s,"contradiction_"+id,"contradiction","Сопоставление","«"+D.S(other,"text")+"» и «"+text+"» не согласуются. Возможно, изменились условия или сведения неполны.",topic,"unresolved");
                contradiction["contradictions"]=new List<object>{otherId,id};journal.Add(contradiction);
            }
        }
        static Dictionary<string,object> Entry(Dictionary<string,object> s,string id,string kind,string source,string text,string topic,string claim)
        {
            string confidence=kind=="rumor"?"свидетельство, не проверено":kind=="fact"?"проверено наблюдением":kind=="contradiction"?"несогласованные источники":"собственное наблюдение";
            return C.Obj("id",id,"kind",kind,"type",kind,"source",source,"text",text,"content",text,"confidence",confidence,"related_entities",new List<object>(),"contradictions",new List<object>(),"discovered_at",C.Obj("day",D.I(s,"day"),"minute",D.I(s,"minute")),"topic",topic,"claim",claim,"day",D.I(s,"day"),"minute",D.I(s,"minute"));
        }
        static void Link(Dictionary<string,object> entry,string id)
        {
            if(!(D.Get(entry,"contradictions") is List<object>))entry["contradictions"]=new List<object>();var links=C.L(entry,"contradictions");if(!links.Contains(id))links.Add(id);
        }
        static bool Incompatible(string a,string b) { return (a=="safe"&&(b=="unsafe"||b=="warning_sign"))||(b=="safe"&&(a=="unsafe"||a=="warning_sign")); }
        internal static void FromContent(Dictionary<string,object> s,Dictionary<string,object> content,string id,string fallback,string source="Наблюдение",string kind="observation")
        {
            var journal=C.L(s,"journal");if(journal.Select(D.Map).Any(x=>D.S(x,"id")==id))return;
            var item=C.L(content,"journal").Select(D.Map).FirstOrDefault(x=>D.S(x,"id")==id);
            if(item==null)Add(s,id,kind,source,fallback);
            else
            {
                Add(s,id,D.S(item,"kind",kind),D.S(item,"source",source),D.S(item,"text",fallback),D.S(item,"topic"),D.S(item,"claim"));
                var discovered=journal.Select(D.Map).First(x=>D.S(x,"id")==id);
                discovered["confidence"]=D.S(item,"confidence",D.S(discovered,"confidence"));
                discovered["related_entities"]=C.L(D.Clone(C.Obj("related_entities",C.L(item,"related_entities"))),"related_entities");
                foreach(var linked in C.L(item,"contradictions"))if(journal.Select(D.Map).Any(x=>D.S(x,"id")==Convert.ToString(linked)))Link(discovered,Convert.ToString(linked));
            }
        }
    }
}
