using System.Collections.Generic;
namespace AfterTheKnock
{
    public sealed partial class GameModel
    {
        public Dictionary<string,object> InteractionSnapshot(){return D.Map(Json.Parse(Json.Stringify(InteractionSystem.Active(State))));}
        internal ActionResult PerformInteraction(string action,Dictionary<string,object> p)
        {
            string problem="";
            bool neighborInput=StoryNeighborSystem.Enabled(State)&&(action=="interaction_begin"?D.S(p,"kind")=="neighbor_signal":D.S(InteractionSystem.Active(State),"kind")=="neighbor_signal");
            if(neighborInput){problem=StoryNeighborSystem.InteractionProblem(State);if(problem!="")return Error(problem);}
            string neighborBefore=neighborInput&&action=="interaction_input"?Json.Stringify(InteractionSystem.Active(State)):"";
            switch(action)
            {
                case "interaction_story_toolbox":
                    problem=StoryToolboxSystem.Begin(State);if(problem!="")return Error(problem);AutoSave();return new ActionResult(true,StoryToolboxSystem.Guide(State));
                case "interaction_toolbox":return MoveToolbox(p);
                case "interaction_pickup_wrench":
                    if(D.S(p,"source")!="basement_tools")return Error("Здесь нечего подобрать.");
                    if(D.B(C.M(State,"flags"),"generator_wrench_owned"))return new ActionResult(true,"Ключ уже при мне.");
                    if(!ToolboxSystem.CanTake(State))return Error("Ключ под лотком. Откройте ящик и снимите лоток.");
                    C.M(State,"flags")["generator_wrench_owned"]=true;AutoSave();Notify();return new ActionResult(true,"Беру ключ из ящика. Можно возвращаться к генератору.");
                case "interaction_begin":
                    if(D.S(p,"kind")=="neighbor_signal"){problem=ExteriorSystem.SignalProblem(State,Content);if(problem!="")return Error(problem);}
                    string episode=D.S(p,"kind")=="radio"?StoryRadioSystem.Current(State,Content):"";
                    problem=episode!=""?StoryRadioSystem.Begin(State,Content,episode):InteractionSystem.Begin(State,D.S(p,"kind"));if(problem==""&&D.S(p,"kind")=="generator"&&StoryToolboxSystem.Current(State)){StoryToolboxSystem.Begin(State);AutoSave();}break;
                case "interaction_input":problem=InteractionSystem.Input(State,p);break;
                case "interaction_tick":if(!C.Number(D.Get(p,"seconds")))return Error("Неверный интервал.");problem=InteractionSystem.Tick(State,D.F(p,"seconds"));break;
                case "interaction_cancel":bool radio=D.S(InteractionSystem.Active(State),"kind")=="radio";InteractionSystem.Cancel(State);if(radio||neighborInput)AutoSave();break;
                case "interaction_finish":return FinishInteraction(D.S(p,"session"));
                default:return Error("Неизвестная операция с предметом.");
            }
            if(neighborInput&&(problem==""&&(action=="interaction_begin"||action=="interaction_input")||action=="interaction_input"&&neighborBefore!=Json.Stringify(InteractionSystem.Active(State))))AutoSave();
            return new ActionResult(problem=="",problem==""?"Движение выполнено.":problem);
        }
        ActionResult FinishInteraction(string id)
        {
            var root=C.M(State,"interaction_state");var completed=C.L(root,"completed");if(id!=""&&completed.Contains(id))return new ActionResult(true,"Операция уже завершена.");
            var o=InteractionSystem.Active(State);if(id==""||D.S(o,"id")!=id||D.S(o,"status")!="ready")return Error("Сначала завершите подготовку предмета.");
            if(D.S(o,"story_episode")!="")return Error("Сеанс принят. Подтвердите исходную передачу или выберите ответ Денису у радио.");
            string kind=D.S(o,"kind"),action=kind;Dictionary<string,object> payload=null;
            if(kind=="generator")
            {
                bool arrival=OpeningSystem.Active(State)&&!D.B(C.M(State,"flags"),"first_night_generator_failed")&&!D.B(C.M(State,"flags"),"generator_started");
                action=arrival?"opening_generator_start":"generator_sequence";
                if(!arrival){payload=C.Obj("steps",new List<object>{"isolate","tighten","prime","start"});if(D.S(o,"fault")=="overload")payload["route"]=D.S(o,"load_route");}
            }
            if(kind=="pump"||kind=="storage"){action="room_action";payload=C.Obj("source",kind);}
            if(kind=="infirmary"){action="room_action";payload=C.Obj("source","infirmary");}
            // Set the commit marker before notification/autosave so even a save in a
            // Changed callback sees the operation as committed. A rejected command
            // rolls back the marker and permits retry without losing hand work.
            o["status"]="completed";completed.Add(id);var result=Perform(action,payload);
            if(!result.Ok){o["status"]="ready";completed.Remove(id);return result;}
            if(completed.Count>64)completed.RemoveAt(0);return result;
        }
    }
}
