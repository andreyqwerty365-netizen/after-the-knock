using System.Collections.Generic;
namespace AfterTheKnock
{
    public sealed partial class GameModel
    {
        ActionResult PerformSupplyTrip(string action,Dictionary<string,object> payload)
        {
            if(action!="supply_trip_start")return null;
            string id=D.S(payload,"npc");string problem=SupplyTripSystem.Start(State,Content,id);if(problem!="")return Error(problem);
            Advance(3,false,false);AutoSave();return Success(D.S(ModernizationSystem.Entity(State,id),"name")+" вышел за припасами. На дорогу потрачены 1 еда и 1 вода. "+(StoryProgressionEnabled?"Возвращение — при завершении поручений в плане. ":"Возвращение через 90 минут от начала подготовки. ")+SupplyTripPreparationSystem.Description(State,SupplyTripPreparationSystem.Plan(State))+".");
        }
    }
}
