using System.Linq;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        void OpenSupplyWork()
        {
            string here=ActivityRoom;
            if(here!="storage"&&here!="basement"){Notice("Работы с запасами выбирают в кладовой или у цистерны в подвале.");return;}
            var body=Overlay("supply_work",820);Heading(body,"Пополнить запас",41);
            Paragraph(body,(StoryMode?"Новые порции получают из конкретного источника: закрытого ящика, отстоявшейся воды или пригодного топлива. Работа требует энергии; осмотр шкафа сам по себе запас не увеличивает.":"Новые порции получают из конкретного источника: закрытого ящика, отстоявшейся воды или пригодного топлива. Работа занимает время; осмотр шкафа сам по себе запас не увеличивает."),20);
            if(Model.TimeCycleEnabled)Small(body,"Плановую разборку выполняют вечером, до ночной смены. Утром можно осмотреть источники; сон до вечера выбирают у своей кровати.",18,warm);
            if(OpeningSystem.Active(Model.State)){Small(body,"Сначала проверим дом и закончим первую ночь. Эти работы станут нужны, когда начнём расходовать запас.",18,warm);Choice(body,"Вернуться",CloseModal,false,19);return;}
            var jobs=Model.DayJobs();int count=0;
            foreach(var job in jobs)
            {
                var reward=Map(Get(job,"reward"));bool liquid=Float(reward,"water")>0||Float(reward,"fuel")>0;string place=liquid?"basement":"storage";
                if(place!=here)continue;count++;string id=Str(job,"id");
                Choice(body,Str(job,"name",Str(job,"title","Разобрать запас")),()=>OpenSupplyWorkDetail(id,place),false,21);
            }
            if(count==0)Small(body,"На сегодня здесь нет неразобранного источника. Проверенные работы расходуются один раз; остальные запасы могут быть в другой комнате.",18,sage);
            if(here=="storage")Small(body,"Воду и топливо проверяют у цистерны и канистр в подвале.",17,sage);else Small(body,"Сухие ящики с пайками и упаковками разбирают в кладовой.",17,sage);
            Choice(body,"Вернуться к предмету",CloseModal,false,19);
        }
        void OpenSupplyWorkDetail(string id,string place)
        {
            if(ActivityRoom!=place){Notice("Подойдите к источнику припасов.");return;}
            var job=Model.DayJobs().FirstOrDefault(j=>Str(j,"id")==id);if(job==null){Notice("Этот источник уже разобран или сегодня недоступен.");return;}
            if(Float(Map(Get(job,"reward")),"fuel")>0){OpenFuelTransfer(id);return;}
            if(Float(Map(Get(job,"reward")),"food")>0){OpenRationCrate(id);return;}
            var body=Overlay("supply_work",820);Heading(body,Str(job,"name",Str(job,"title","Пополнение")),37);Paragraph(body,"Источник: "+Str(job,"reward_source",Str(job,"text")),21);
            var quote=InteractionSection(body,"Условия работы");
            string cost=StockText(Map(Get(job,"cost")),true),reward=StockText(Map(Get(job,"reward")),false);
            if(cost.Length>0)Small(quote,"Расход: "+cost,18,warm);Small(quote,"Получится: "+reward,19,sage);
            var work=Choice(body,"Выполнить работу"+DurationLabel(Int(job,"duration",180))+EnergyLabel("day_job",Payload("id",id)),()=>
            {
                if(ActivityRoom!=place){Notice("Нужно остаться у источника припасов.");return;}
                var result=Model.Perform("day_job",Payload("id",id));Refresh();
#if UNITY_EDITOR
                UnityEngine.Debug.Log("SUPPLY_WORK_COMMAND: "+result.Ok+" "+result.Message);
#endif
                if(!result.Ok){Notice(result.Message,warm);return;}
                if(modalKind=="event"||modalKind=="ending")return;
                var done=Overlay("supply_work_result",790);Heading(done,"Запас разобран",39);Paragraph(done,result.Message,21);Choice(done,"Продолжить обход",CloseModal,true,20);
            },true,21);work.name="Supply work: "+id;work.interactable=!Model.TimeCycleEnabled||TimeCycleSystem.Phase(Model.State)=="evening";
            if(!work.interactable)Small(body,"Работа доступна вечером до наступления ночи.",18,warm);
            Choice(body,"Другие запасы",OpenSupplyWork,false,19);Choice(body,"Отложить",CloseModal,false,19);
        }
    }
}
