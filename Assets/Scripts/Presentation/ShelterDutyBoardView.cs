using System.Linq;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        void OpenDutyBoard()
        {
            if(currentRoomId!="kitchen"){Notice("Распределение обязанностей — на доске в кухне.");return;}
            var body=Overlay("duty_board",850);Eyebrow(body,"КУХНЯ / ОБЩИЕ ДЕЛА");Heading(body,"Распределение обязанностей",36);
            var choices=InteractionChoices(body);
            foreach(var npc in Model.Entities().Where(n=>Str(n,"status")=="resident"||Str(n,"status")=="isolated"))
            {
                string id=Str(npc,"entity_id");var task=List(Get(Model.State,"tasks")).Select(Map).FirstOrDefault(t=>Str(t,"npc")==id);
                string status=Str(npc,"status")=="isolated"?"изоляция":task==null?"свободен":TaskName(Str(task,"task"));
                Choice(choices,Str(npc,"name")+"\n"+status+" · усталость "+Int(npc,"fatigue")+"/100",()=>OpenNarrativeAssignments(id),false,20);
            }
            Choice(body,"Закрыть",CloseModal,false,18);
        }
    }
}
