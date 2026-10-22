using System;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        void OpenSupplyTripPrepare(string selected="")
        {
            var body=Overlay("supply_trip",820);Heading(body,"Короткая вылазка за припасами",39);
            var trips=List(Get(Model.State,"tasks")).Select(Map).Where(SupplyTripSystem.IsSupplyTrip).ToList();
            if(trips.Count>0)
            {
                foreach(var trip in trips)
                {
                    int finish=Int(trip,"finish_at"),minute=finish%1440,left=Math.Max(0,finish-AfterTheKnock.C.Now(Model.State));
                    Small(body,StoryMode?Str(Npc(Str(trip,"npc")),"name")+" · вернётся при переходе":Str(Npc(Str(trip,"npc")),"name")+" · возвращение "+(minute/60).ToString("00")+":"+(minute%60).ToString("00")+" · через "+left+" мин",21,sage);
                    Small(body,"В пути к аптечному посту.",18,paper);
                }
                if(StoryMode)Choice(body,"Дождаться возвращения",OpenStoryProgression,true,21);Choice(body,"Вернуться к дому",CloseModal,false,19);return;
            }
            Paragraph(body,StoryMode?"Проверенный аптечный пост · ночью · один выход в день. Возвращение при следующем переходе.":"Проверенный аптечный пост · "+SupplyTripSystem.Duration+" минут ночью · один выход в день.",21);
            var quote=InteractionSection(body,"Выбранный комплект");
            Small(quote,"На дорогу: "+StockText(SupplyTripSystem.Cost(),true),18,warm);
            Small(quote,SupplyTripPreparationSystem.Description(Model.State,SupplyTripPreparationSystem.Plan(Model.State)),19,sage);
            AddStorySupplyPlans(body);
            Small(body,"Участник недоступен для поручений до возвращения.",17,paper);
            var candidates=Model.Entities().Where(p=>new[]{"vera","lev","nina","pavel"}.Contains(Str(p,"entity_id",Str(p,"id")))&&Str(p,"status")=="resident").ToList();
            bool any=false;
            foreach(var person in candidates)
            {
                string id=Str(person,"entity_id",Str(person,"id"));if(selected!=""&&id!=selected)continue;
                bool known=MainlineKnowledgeSystem.Known(Model.State,id)||id=="vera"&&Bool(Map(Get(Model.State,"flags")),"opening_vera");if(!known)continue;
                any=true;string problem=SupplyTripSystem.Problem(Model.State,Model.Content,id);
                Small(body,Str(person,"name")+" · здоровье "+Int(person,"health")+" · усталость "+Int(person,"fatigue")+" · доверие "+Int(person,"trust"),17,sage);
                var send=Choice(body,"Отправить: "+Str(person,"name"),()=>ConfirmSupplyTrip(id),true,20);send.interactable=problem=="";send.name="Supply trip choice: "+id;
                if(problem!="")Small(body,problem,16,warm);
            }
            if(!any)Small(body,"Сейчас нет подходящего знакомого жильца. Дождитесь возвращения или окончания поручений.",18,warm);
            Choice(body,"Вернуться к дому",CloseModal,false,19);
        }
        void ConfirmSupplyTrip(string id)
        {
            var result=Model.Perform("supply_trip_start",Payload("npc",id));Refresh();if(modalKind=="event"||modalKind=="ending")return;
            if(!result.Ok){OpenSupplyTripPrepare(id);Notice(result.Message,warm);return;}
            var body=Overlay("supply_trip_departure",810);Heading(body,Str(Npc(id),"name")+" вышел за припасами",39);
            var trip=List(Get(Model.State,"tasks")).Select(Map).FirstOrDefault(t=>SupplyTripSystem.IsSupplyTrip(t)&&Str(t,"npc")==id);
            if(trip!=null)
            {
                int finish=Int(trip,"finish_at"),minute=finish%1440,left=Math.Max(0,finish-AfterTheKnock.C.Now(Model.State));
                Small(body,StoryMode?"Возвращение при следующем переходе":"Возвращение: "+(minute/60).ToString("00")+":"+(minute%60).ToString("00")+" · через "+left+" мин",21,sage);
                Small(body,"В пути к аптечному посту.",18,paper);
            }
            Choice(body,"Продолжить обход",CloseModal,true,20);
        }
        void AddSupplyTripClockAction(Transform body)
        {
            var trip=List(Get(Model.State,"tasks")).Select(Map).FirstOrDefault(SupplyTripSystem.IsSupplyTrip);if(trip==null)return;
            if(StoryMode){Choice(body,"Вернуться к отправленному жильцу",OpenStoryProgression,false,20);return;}
            int left=Math.Max(1,Int(trip,"finish_at")-AfterTheKnock.C.Now(Model.State));
            Small(body,Str(Npc(Str(trip,"npc")),"name")+" ещё снаружи. До возвращения: "+left+" мин. Пока ждём, дом расходует топливо.",18,warm);
            Choice(body,"Дождаться возвращения · "+left+" мин",()=>{var result=Model.Perform("wait",Payload("minutes",Math.Min(360,left)));CloseModal();Refresh();Notice(result.Message,result.Ok?paper:warm);},false,20).name="Clock wait for supply trip";
        }
    }
}
