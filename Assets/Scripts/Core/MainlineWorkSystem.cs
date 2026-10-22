using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    // Preparation changes no authored facts, supplies or game time. The original action commits them once.
    public static class MainlineWorkSystem
    {
        public static string Kind(string stage,string action="")
        {
            if(stage=="lantern_deliver"&&action!="deliver_journal_page")return "";
            switch(stage)
            {
                case "pavel_useful":return "inventory";
                case "lantern_page":case "lantern_deliver":case "paperwork_room":case "dated_evidence":case "pavel_evidence":case "denis_evidence":return "papers";
                case "mark_departure":case "rescue_ready":case "bunker_supplies":return "pack";
                case "mark_body":case "bunker_entrance":case "rescue_return":return "walk";
                case "denis_recording":return "radio";
                case "upper_route_check":return "route";
                case "bandit_stand":return "door";
                case "nina_injury":return "medicine";
                case "morning_recovery":return "recovery";
                case "rescue_roles":return "roles";
                default:return "";
            }
        }
        public static Dictionary<string,object> Work(Dictionary<string,object> state)=>C.M(state,"mainline_work_state");
        public static string DiscussionPerson(string stage)
        {switch(stage){case "recording_dispute":return "vera";case "denis_after":case "denis_decision":return "denis";case "mark_quarantine":return "mark";default:return "";}}
        public static string[] Pieces(string stage,string kind)
        {
            if(kind=="pack")return stage=="rescue_ready"?new[]{"food","water","medicine"}:stage=="mark_departure"?new[]{"water","radio","map"}:new[]{"food","water"};
            if(kind=="recovery")return new[]{"nina_rest","denis_water","vera_watch","lev_path"};
            if(kind=="inventory")return new[]{"food","water","medicine"};
            if(kind=="roles")return new[]{"vera","nina","lev","pavel"};
            if(kind=="route")return new[]{"upper","boardwalk","post"};
            if(stage=="dated_evidence")return new[]{"journal","order","report","reply"};
            if(stage=="pavel_evidence")return new[]{"first_half","second_half"};
            if(stage=="denis_evidence")return new[]{"help","permission"};
            return new[]{"page"};
        }
        static bool Current(Dictionary<string,object> state,string stage)=>D.S(C.M(state,"mainline_state"),"stage")==stage&&D.S(C.M(state,"mainline_state"),"status")=="active";
        public static bool Matches(Dictionary<string,object> state,string stage,string action)
            =>Current(state,stage)&&D.S(Work(state),"stage")==stage&&D.S(Work(state),"action")==action;
        public static string Begin(Dictionary<string,object> state,string stage,string action,string room)
        {
            string kind=Kind(stage,action);if(kind==""||!Current(state,stage))return "Это дело сейчас недоступно.";
            if(Matches(state,stage,action))return "";
            state["mainline_work_state"]=C.Obj("stage",stage,"action",action,"room",room,"kind",kind,"placed",new List<object>(),"progress",0d,"tuning",.2d);return "";
        }
        public static bool Input(Dictionary<string,object> state,string stage,string action,string input,double value)
        {
            if(!Matches(state,stage,action)||double.IsNaN(value)||double.IsInfinity(value))return false;
            var work=Work(state);string kind=D.S(work,"kind");
            if(new[]{"pack","inventory","papers","route","roles","recovery"}.Contains(kind))
            {
                if(value!=1||!Pieces(stage,kind).Contains(input))return false;
                var placed=C.L(work,"placed");if(!placed.Contains(input))placed.Add(input);work["progress"]=(double)placed.Count/Pieces(stage,kind).Length;return true;
            }
            if(kind=="radio")
            {if(input!="tune"||value<0||value>1)return false;work["tuning"]=value;work["progress"]=Math.Abs(value-.68)<=.025?1d:0d;return true;}
            if(kind=="walk"||kind=="door"||kind=="medicine")
            {if(input!=(kind=="walk"?"walk":"hold")||value<=0||value>.15)return false;work["progress"]=Math.Min(1,D.F(work,"progress")+value/3);return true;}
            return false;
        }
        public static bool Ready(Dictionary<string,object> state,string stage,string action)=>Matches(state,stage,action)&&D.F(Work(state),"progress")>=.999;
        public static string Problem(Dictionary<string,object> state,string stage,string action)
            =>!Matches(state,stage,action)||Ready(state,stage,action)?"":"Сначала закончу работу с предметом. Прогресс сохранён.";
        public static int EnergyCost(Dictionary<string,object> state)
        {
            var work=Work(state);if(!Matches(state,D.S(work,"stage"),D.S(work,"action")))return 0;
            return D.S(work,"kind")=="walk"?2:D.S(work,"kind")=="papers"||D.S(work,"kind")=="radio"?0:1;
        }
    }
}
