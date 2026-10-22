using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    // Only input state lives here. Game costs are committed by GameModel.Perform.
    public static class InteractionSystem
    {
        static readonly string[] Kinds={"generator","radio","neighbor_signal","pump","storage","window","infirmary"};
        public static void Initialize(Dictionary<string,object> s)
        {
            if(!s.ContainsKey("interaction_state"))s["interaction_state"]=C.Obj("serial",0,"active","","operations",C.Obj(),"completed",new List<object>());
            var radio=C.M(C.M(C.M(s,"interaction_state"),"operations"),"radio");
            // Legacy saves measured reception in seconds (0..2.5). Migrate on
            // load, including active sessions that resume without another Begin.
            if(radio.Count>0&&D.I(radio,"progress_version")<2)
            {
                string status=D.S(radio,"status");radio["stability"]=status=="ready"||status=="completed"?1d:Math.Max(0,Math.Min(1,D.F(radio,"stability")/2.5d));
                radio["progress_version"]=2;
            }
        }
        public static bool Validate(Dictionary<string,object> s)
        {
            var root=C.M(s,"interaction_state");if(root.Count==0)return true;
            if(!C.Number(D.Get(root,"serial"))||D.F(root,"serial")<0||!(D.Get(root,"operations") is Dictionary<string,object>)||!(D.Get(root,"completed") is List<object>))return false;
            var ops=C.M(root,"operations");if(ops.Count>9||C.L(root,"completed").Count>64)return false;
            foreach(var item in ops){var o=D.Map(item.Value);string episode=StoryRadioSystem.EpisodeForKey(item.Key);bool story=episode!="";if((!Kinds.Contains(item.Key)&&!story)||D.S(o,"kind")!=(story?"radio":item.Key)||story&&D.S(o,"story_episode")!=episode||D.S(o,"id").Length==0||!new[]{"active","paused","ready","completed"}.Contains(D.S(o,"status")))return false;
                foreach(string field in new[]{"tightening","stroke","pressure","tuning","frequency","stability","progress"})if(!C.Number(D.Get(o,field))||D.F(o,field)<0||D.F(o,field)>360)return false;}
            return D.S(root,"active")==""||ops.ContainsKey(D.S(root,"active"));
        }
        internal static Dictionary<string,object> Active(Dictionary<string,object> s){var root=C.M(s,"interaction_state");return C.M(C.M(root,"operations"),D.S(root,"active"));}
        public static double RadioSignal(Dictionary<string,object> operation)
        {return Math.Max(0,Math.Min(1,1-Math.Abs(D.F(operation,"tuning")-D.F(operation,"frequency"))/.15d));}
        internal static string Begin(Dictionary<string,object> s,string kind,string scope="")
        {
            if(!Kinds.Contains(kind))return "Этот предмет пока не поддерживает такую операцию.";
            string episode=StoryRadioSystem.EpisodeForKey(scope);if(scope!=""&&(kind!="radio"||episode==""))return "Этот сеанс не относится к радио.";string key=scope==""?kind:scope;
            Initialize(s);var root=C.M(s,"interaction_state");var current=Active(s);
            if(current.Count>0&&D.S(current,"status")=="active")current["status"]="paused";
            var ops=C.M(root,"operations");var o=C.M(ops,key);
            if(o.Count==0||D.S(o,"status")=="completed")
            {
                int serial=D.I(root,"serial")+1;root["serial"]=serial;
                bool first=kind=="generator"&&!FirstDaysSystem.GeneratorRunning(s);string savedFault=D.S(C.M(C.M(s,"modernization"),"variants"),"generator");string fault=first?"fastening":savedFault=="fuel_feed"?"fuel":savedFault=="line_overload"?"overload":"fastening";
                o=C.Obj("id","operation_"+serial,"kind",kind,"status","active","fault",fault,"first",first,"isolated",false,"diagnosed",false,"tool","","tightening",0d,"stroke",0d,"pressure",0d,"valve",false,"load",false,"tuning",.22d,"frequency",.47d+((serial*13+D.I(s,"day"))%19)/100d,"stability",0d,"signal_elapsed",0d,"signal_base",.47d+((serial*13+D.I(s,"day"))%19)/100d,"progress",0d,"pulse_index",0,"last_input","");ops[key]=o;
                if(episode!="")o["story_episode"]=episode;
                if(kind=="radio")o["progress_version"]=2;
            }
            if(D.S(o,"status")=="paused")o["status"]="active";root["active"]=key;return "";
        }
        internal static string Input(Dictionary<string,object> s,Dictionary<string,object> p)
        {
            var o=Active(s);string status=D.S(o,"status");bool readyRadio=status=="ready"&&D.S(o,"kind")=="radio"&&D.S(p,"operation")=="tune";
            if(o.Count==0||status=="paused"||status=="completed")return "Откройте предмет, чтобы продолжить работу.";
            if(status!="active"&&!readyRadio)return "Подготовка завершена. Нажмите «Завершить действие».";
            string operation=D.S(p,"operation"),kind=D.S(o,"kind");double n=0;
            if(new[]{"turn","tune","hold","pulse"}.Contains(operation))
            {string key=operation=="turn"?"delta":operation=="tune"?"value":"seconds";if(!C.Number(D.Get(p,key)))return "Неверное движение.";n=D.F(p,key);}
            if(kind=="generator")
            {
                switch(operation)
                {
                    case "diagnose": if(D.S(p,"fault")!=D.S(o,"fault"))return "Признаки пока не сходятся. Осмотрите вибрацию корпуса, подачу и нагрузку.";o["diagnosed"]=true;break;
                    case "isolate":o["isolated"]=true;break;
                    case "tool":if(!D.B(o,"isolated"))return "Сначала отключите рубильник.";if(D.S(p,"tool")!="wrench")return "Для крепления нужен ключ.";if(!D.B(C.M(s,"flags"),"generator_wrench_owned"))return "Чтобы затянуть крепление, нужен гаечный ключ. Придётся поискать его.";o["tool"]="wrench";break;
                    case "turn":if(!D.B(o,"isolated")||D.S(o,"tool")!="wrench")return "Отключите рубильник и установите ключ.";if(Math.Abs(n)>55)return "Переставьте ключ и продолжайте коротким движением.";if(n>0){double accepted=Math.Min(n,60-D.F(o,"stroke"));o["stroke"]=D.F(o,"stroke")+accepted;o["tightening"]=Math.Min(240,D.F(o,"tightening")+accepted);}break;
                    case "regrip":o["stroke"]=0d;break;
                    case "pump":if(!D.B(o,"isolated"))return "Отключите рубильник перед обслуживанием.";o["pressure"]=Math.Min(1,D.F(o,"pressure")+.16d);break;
                    case "fuel_valve":if(!D.B(o,"isolated"))return "Отключите питание.";o["valve"]=true;break;
                    case "load":if(!D.B(o,"isolated")||!new[]{"corridor","pump","infirmary"}.Contains(D.S(p,"circuit")))return "Выберите одну линию при отключённом питании.";if(D.S(p,"circuit")=="pump"&&!D.B(C.M(s,"flags"),"basement_unlocked"))return "Сначала откройте насосную линию.";o["load"]=true;o["load_route"]=D.S(p,"circuit");break;
                    case "start":
                        if(!D.B(o,"diagnosed")||!D.B(o,"isolated"))return "Осмотрите неисправность и отключите рубильник.";
                        if(D.S(o,"fault")=="fastening"&&D.F(o,"tightening")<240)return "Крепление ещё свободно. Затягивайте по часовой стрелке, переставляя ключ.";
                        if(D.S(o,"fault")=="fuel"&&!D.B(o,"valve"))return "Откройте подачу топлива.";
                        if(D.S(o,"fault")=="overload"&&!D.B(o,"load"))return "Снимите перегрузку: оставьте одну линию.";
                        if(D.F(o,"pressure")<.58||D.F(o,"pressure")>.97)return "Подкачайте до рабочего давления, затем запускайте.";
                        o["status"]="ready";break;
                    default:return "Это движение здесь не применяется.";
                }
            }
            else if(kind=="radio")
            {if(operation!="tune"||n<0||n>1)return "Поворачивайте ручку в пределах шкалы.";
                o["tuning"]=n;}
            else if(kind=="neighbor_signal")
            {if(operation!="pulse"||n<.05||n>3)return "Удерживайте лампу и отпускайте её в нужном ритме.";int i=D.I(o,"pulse_index");if(i==0)o["slow_pulses"]=n>1.2d;bool slow=D.B(o,"slow_pulses");double target=(slow?new[]{2d,1d,2d}:new[]{.65d,.22d,.65d})[Math.Min(i,2)];double tolerance=slow?.35d:i==1?.13d:.22d;if(Math.Abs(n-target)>tolerance){o["pulse_index"]=0;o["progress"]=0d;return "Ритм сбился. Сосед ждёт: длинный, короткий, длинный.";}o["pulse_index"]=i+1;o["progress"]=(i+1)/3d;if(i==2)o["status"]="ready";}
            else
            {if(operation!="hold"||n<0||n>2)return "Удерживайте предмет короткими движениями.";o["progress"]=Math.Min(1,D.F(o,"progress")+n/4d);if(D.F(o,"progress")>=1)o["status"]="ready";}
            o["last_input"]=operation;return "";
        }
        internal static string Tick(Dictionary<string,object> s,double seconds)
        {
            if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0||seconds>5)return "Неверный интервал.";
            var o=Active(s);if(o.Count==0||D.S(o,"status")!="active")return "";
            if(D.S(o,"kind")=="generator")o["pressure"]=Math.Max(0,D.F(o,"pressure")-seconds*.012);
            if(D.S(o,"kind")=="radio")
            {
                if(!o.ContainsKey("signal_base"))o["signal_base"]=D.F(o,"frequency");
                // Integrate reception through the whole interval. Previously heard
                // words remain recorded while a weak signal pauses the report.
                int steps=Math.Max(1,(int)Math.Ceiling(seconds/.1d));double step=seconds/steps;
                for(int i=0;i<steps;i++){
                    double elapsed=D.F(o,"signal_elapsed")+step;o["signal_elapsed"]=elapsed;
                    o["frequency"]=D.F(o,"signal_base")+.035*Math.Sin(elapsed*.18)+.012*Math.Sin(elapsed*.35);
                    double signal=RadioSignal(o);
                    if(signal>=.85d){double rate=(1+2*(signal-.85d)/.15d)/27d;o["stability"]=Math.Min(1,D.F(o,"stability")+step*rate);}
                    if(D.F(o,"stability")>=1){o["status"]="ready";break;}
                }
            }
            return "";
        }
        internal static void Cancel(Dictionary<string,object> s){var root=C.M(s,"interaction_state");var o=Active(s);if(o.Count>0&&D.S(o,"status")!="completed")o["status"]=D.S(o,"status")=="ready"?"ready":"paused";root["active"]="";}
    }
}
