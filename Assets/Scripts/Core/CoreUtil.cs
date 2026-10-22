using System;
using System.Collections.Generic;

namespace AfterTheKnock
{
    internal static class C
    {
        internal static Dictionary<string,object> M(Dictionary<string,object> m,string k) { return D.Map(D.Get(m,k)); }
        internal static List<object> L(Dictionary<string,object> m,string k) { return D.List(D.Get(m,k)); }
        internal static Dictionary<string,object> Obj(params object[] pairs) { var map=new Dictionary<string,object>();for(int i=0;i<pairs.Length;i+=2)map[(string)pairs[i]]=pairs[i+1];return map; }
        internal static double Clamp(double n,double min=0,double max=100) { return Math.Max(min,Math.Min(max,n)); }
        internal static void Add(Dictionary<string,object> m,string key,double amount,double min=0,double max=100) { m[key]=Clamp(D.F(m,key)+amount,min,max); }
        internal static int Now(Dictionary<string,object> s) { return (D.I(s,"day",1)-1)*1440+D.I(s,"minute",480); }
        internal static bool Number(object value) { if(!(value is int||value is long||value is double||value is float||value is decimal))return false;double n=Convert.ToDouble(value);return !double.IsNaN(n)&&!double.IsInfinity(n); }
        internal static Dictionary<string,object> Npc(Dictionary<string,object> s,string id) { return M(M(s,"npcs"),id); }
        internal static bool IsResident(Dictionary<string,object> npc) { return D.S(npc,"status")=="resident"||D.S(npc,"status")=="isolated"; }
    }
    public sealed class ActionResult
    {
        public bool Ok { get; private set; }
        public string Message { get; private set; }
        internal ActionResult(bool ok,string message) { Ok=ok;Message=message; }
    }
}
