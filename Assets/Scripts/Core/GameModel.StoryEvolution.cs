using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public sealed partial class GameModel
    {
        ActionResult PerformStoryEvolution(string action,Dictionary<string,object> payload)
        {
            if(!action.StartsWith("story_evolution_",StringComparison.Ordinal))return null;
            string op=action.Substring("story_evolution_".Length);
            if(op=="supply_plan")
            {string error=SupplyTripPreparationSystem.Select(State,D.S(payload,"plan"));if(error!="")return Error(error);AutoSave();return Success(SupplyTripPreparationSystem.Description(State,SupplyTripPreparationSystem.Plan(State)));}
            if(op=="rescue_plan")
            {
                if(D.S(C.M(State,"mainline_state"),"stage")!="rescue_ready"||D.S(payload,"room")!="storage")return Error("Комплект выберу в кладовой во время подготовки спасения.");
                string plan=D.S(payload,"plan");if(!new[]{"light","water","medicine"}.Contains(plan))return Error("Нет такого комплекта.");
                var flags=C.M(State,"flags");string previous=D.S(flags,"story_rescue_plan");if(previous==plan)return Error("Этот комплект уже отложен.");
                var proposed=D.Clone(State);var proposedStock=C.M(proposed,"resources");
                foreach(var refund in StoryEvolutionSystem.RescueQuote(previous))C.Add(proposedStock,refund.Key,Convert.ToDouble(refund.Value),0,100000);
                var cost=StoryEvolutionSystem.RescueQuote(plan);if(!TaskSystem.Affordable(proposed,cost))return Error("Для дополнительного запаса не хватает припасов.");
                TaskSystem.Spend(proposed,cost);var stage=MainlineSystem.Stage(proposed,Content);var prepare=MainlineSystem.Options(proposed,stage).FirstOrDefault(x=>D.S(x,"id")=="prepare_rescue");
                string context=prepare==null?"Подготовка недоступна.":MainlineSystem.ActionProblem(proposed,stage,prepare,"storage",Content);
                if(context!=""&&context!=MainlineWorkSystem.Problem(proposed,"rescue_ready","prepare_rescue"))return Error(context.StartsWith("Не хватает припасов")?"Дополнительный запас оставит обязательный комплект неполным. Выберу лёгкий вариант.":context);
                foreach(var refund in StoryEvolutionSystem.RescueQuote(previous))C.Add(C.M(State,"resources"),refund.Key,Convert.ToDouble(refund.Value),0,100000);
                TaskSystem.Spend(State,cost);flags["story_rescue_plan"]=plan;AutoSave();return Success(plan=="water"?"Отдельная фляга отложена для обратного пути.":plan=="medicine"?"Сухой пакет для помощи после возвращения отложен отдельно.":"Беру лёгкий обязательный комплект; дополнительные припасы остаются в доме.");
            }
            if(op=="diagnose")
            {
                if(D.S(payload,"room")!="basement"||OpeningSystem.Active(State)||D.B(C.M(State,"flags"),"mainline_operation_active"))return Error("Проверю двигатель в подвале после запуска и возвращения группы.");
                if(D.F(State,"generator")>=90)return Error("Двигатель работает ровно. Сейчас вмешательство не нужно.");
                string answer=D.S(payload,"answer");if(!new[]{"contact","fuel_line","load"}.Contains(answer))return Error("Нет такого способа проверки.");
                if(!StoryEvolutionSystem.CorrectDiagnosis(State,answer))return Success("Этот признак не подтверждается. Повторю проверку без ремонта и расхода материалов.");
                C.M(State,"flags")["story_diagnosis_day"]=D.I(State,"day");JournalSystem.Add(State,"story_diagnosis_"+D.I(State,"day"),"fact","Проверка генератора",StoryEvolutionSystem.Diagnostic(State));AutoSave();return Success("Причину проверил. Теперь выполню обычный ремонт: его время и материалы указаны у двигателя.");
            }
            string problem=StoryEvolutionSystem.Apply(State,Content,op,payload);if(problem!="")return Error(problem);AutoSave();return Success(D.S(StoryEvolutionSystem.Progress(State),"feedback","Страница открыта."));
        }
        ActionResult PerformHouseMemory(string action,Dictionary<string,object> payload)
        {
            if(action!="house_memory_choice")return null;
            var result=HouseMemorySystem.Act(State,Content,D.S(payload,"id"),D.S(payload,"choice"),D.S(payload,"room"));
            if(!D.B(result,"ok"))return Error(D.S(result,"error"));
            Advance(D.I(result,"time_cost"),false,false);AutoSave();LastSceneResult=C.Obj("title","Дом помнит","text",D.S(result,"result"));return Success(D.S(result,"result"));
        }
    }
}
