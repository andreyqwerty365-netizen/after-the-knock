using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public sealed partial class GameModel
    {
        public Dictionary<string,object> FinaleSnapshot()=>FinaleSystem.Snapshot(State,Content);
        internal ActionResult PerformFinale(string action,Dictionary<string,object> payload)
        {
            var progress=FinaleSystem.Progress(State);string route=D.S(progress,"route"),stageId=D.S(payload,"stage"),suppliedAction=D.S(payload,"action");
            if(action=="finale_step"&&progress.Count>0&&C.L(progress,"completed").Contains(stageId))
            {
                var prior=FinaleSystem.Stages(Content,route).FirstOrDefault(s=>D.S(s,"id")==stageId);
                return prior!=null&&D.S(prior,"action")==suppliedAction?new ActionResult(true,"Этот шаг уже выполнен."):Error("Это действие не соответствует этапу выхода.");
            }
            if(D.S(State,"ending")!="")return Error("История завершена. Можно начать новое прохождение.");
            if(C.M(State,"pending_event").Count>0)return Error("Сначала решите текущую ситуацию.");
            if(action=="finale_begin")
            {
                route=D.S(payload,"route");
                if(MapInspectionSystem.Enabled(State)&&(!MapInspectionSystem.Ready(State)||D.S(C.M(State,"flags"),"map_inspection_route")!=route))return Error("Разверните карту и поставьте маркер на выбранный маршрут перед подтверждением выхода.");
                if(FinaleSystem.Stages(Content,route).Count==0)return Error("Для этого маршрута ещё не подготовлена сцена выхода.");
                string problem=FinaleSystem.DepartureProblem(State,Content,route);if(problem!="")return Error(problem);
                if(progress.Count>0&&D.S(progress,"route")!=route)return Error("Сначала отмените подготовку другого выхода.");
                if(progress.Count==0)C.M(State,"modernization")["finale"]=C.Obj("route",route,"status","active","completed",new List<object>(),"started_at",C.Now(State),"last_text","");
                AutoSave();return Success("Группа готовится к выходу. Проверьте первый участок.");
            }
            if(action=="finale_cancel")
            {if(progress.Count==0)return Error("Подготовка выхода ещё не начата.");C.M(State,"modernization")["finale"]=C.Obj();AutoSave();return Success("Вы приостановили подготовку и вернулись в дом.");}
            if(action!="finale_step")return Error("Неизвестное действие выхода.");
            if(progress.Count==0)return Error("Сначала выберите маршрут выхода.");
            var stages=FinaleSystem.Stages(Content,route);int index=C.L(progress,"completed").Count;if(index>=stages.Count)return Error("Этот путь уже завершён.");
            var stage=stages[index];if(D.S(stage,"id")!=stageId||D.S(stage,"action")!=suppliedAction)return Error("Сначала выполните текущий шаг выхода.");
            string departureProblem=FinaleSystem.DepartureProblem(State,Content,route);if(departureProblem!="")return Error(departureProblem);
            bool last=index==stages.Count-1;var before=last?D.Clone(State):null;
            C.L(progress,"completed").Add(stageId);progress["last_text"]=D.S(stage,"completion","Шаг выполнен.");
            if(last)
            {
                progress["status"]="completed";var result=LeaveCampaign(route);
                if(!result.Ok){State=before;return result;}AutoSave();return result;
            }
            LastSceneResult=C.Obj("title",D.S(stage,"title"),"text",D.S(progress,"last_text"));AutoSave();return Success(D.S(progress,"last_text"));
        }
    }
}
