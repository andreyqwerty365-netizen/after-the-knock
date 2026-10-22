using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool storyMedicineContext,storyMapContext;
        bool TryOpenStoryItem(Dictionary<string,object> stage,Dictionary<string,object> option,string room)
        {
            string kind=StoryItemSystem.Kind(Str(stage,"id"),Str(option,"id"));
            if(!StoryItemSystem.Enabled(Model.State)||kind=="")return false;
            OpenStoryItem(kind);return true;
        }
        void OpenStoryItem(string kind)
        {
            string room=kind=="medicine"?"infirmary":"map";
            if(!WorldMainlinePlace(room)){Notice("Подойдите к месту: "+MainlinePlaceName(room));return;}
            var stage=Model.MainlineSnapshot();
            var result=Model.Perform("story_item_begin",AfterTheKnock.C.Obj("stage",Str(stage,"id"),"kind",kind,"room",room));
            if(!result.Ok){Notice(result.Message,warm);return;}
            if(kind=="medicine")OpenMedicineCabinet(true);else OpenMapInspection(true);
        }
        Dictionary<string,object> StoryItemOption(string kind)
        {
            var stage=Model.MainlineSnapshot();
            return List(Get(stage,"actions")).Select(Map).FirstOrDefault(a=>StoryItemSystem.Kind(Str(stage,"id"),Str(a,"id"))==kind);
        }
        bool StoryItemCanConfirm(string kind)
        {
            var option=StoryItemOption(kind);return option!=null&&StoryItemSystem.Ready(Model.State,kind)&&Bool(option,"available");
        }
        string StoryItemConfirmLabel(string kind)
        {
            var option=StoryItemOption(kind);if(option==null)return "Дело уже завершено";
            string cost=StockText(Map(Get(option,"cost")),true);
            return (kind=="medicine"?"Обработать рану Марка":"Сверить верхнюю тропу")+QuotedActionLabel(option)+(cost.Length>0?" · "+cost:"");
        }
        void CommitStoryItem(string kind)
        {
            var stage=Model.MainlineSnapshot();var option=StoryItemOption(kind);if(option==null)return;
            string room=kind=="medicine"?"infirmary":"map";
            // The room was reached before focusing the physical item; restore its camera before the location check.
            CloseModal();
            if(!WorldMainlinePlace(room)){Notice("Подойдите к месту: "+MainlinePlaceName(room));return;}
            var result=Model.Perform("mainline_action",AfterTheKnock.C.Obj("stage",Str(stage,"id"),"action",Str(option,"id"),"room",room));
            if(!result.Ok){Notice(result.Message,warm);return;}
            lastStorySpeaker=kind=="medicine"?"nina":"vera";ShowMainlineResult(Str(stage,"title"),result.Message);
        }
        Dictionary<string,object> MapInspectionVisualSnapshot()
        {
            var snapshot=Model.MapInspectionSnapshot();
            if(storyMapContext){snapshot=D.Clone(snapshot);snapshot["route"]=Str(Map(Get(Model.State,"flags")),"story_items_map_last");}
            return snapshot;
        }
        void AddStoryMapDetails()
        {
            Paragraph(mapDetails,StoryItemSystem.Guide(Model.State,"map"),18);
            var flags=Map(Get(Model.State,"flags"));
            foreach(string point in new[]{"upper_trail","unchecked_supports"})Small(mapDetails,(Bool(flags,"story_items_map_"+point)?"✓  ":"○  ")+StoryItemSystem.MapPointLabel(point),17,sage);
            Small(mapDetails,(StoryMode?"Осмотр и отметки бесплатны. Подтверждение требует энергии; решения о следующем выходе примем отдельно с Верой.":"Осмотр и отметки бесплатны. Подтверждение займёт 25 минут; решения о следующем выходе примем отдельно с Верой."),17,sage);
            var confirm=Choice(mapDetails,StoryItemConfirmLabel("map"),()=>CommitStoryItem("map"),true,19);confirm.name="Story item finish: map";confirm.interactable=StoryItemCanConfirm("map");
            var option=StoryItemOption("map");if(option!=null&&!Bool(option,"available")&&StoryItemSystem.Ready(Model.State,"map"))Small(mapDetails,Str(option,"problem"),17,warm);
        }
    }
}
