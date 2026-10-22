using System.Collections.Generic;
using UnityEngine;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        static bool NightPreparationJob(string id)=>id==NightPreparationSystem.FuelJob||id==NightPreparationSystem.RationsJob;
        bool NightPreparationPending(string kind)=>NightPreparationSystem.Enabled(Model.State)&&NightPreparationSystem.CanPrepare(Model.State)&&!NightPreparationSystem.Resolved(Model.State,kind);
        Dictionary<string,object> NightPreparationOffer(string id)=>NightPreparationJob(id)?NightPreparationSystem.Offer(Model.State,id):null;
        bool TryOpenNightPreparation(string kind)
        {
            if(!NightPreparationPending(kind))return false;
            var body=Overlay("night_preparation",790);Heading(body,kind=="fuel"?"Резерв у генератора":"Пайки перед сменой",38);
            var line=Paragraph(body,"",21);line.name="Night preparation explanation";NightPreparationInstructions(body,kind);
            Choice(body,kind=="fuel"?"Подготовить канистру через фильтр":"Открыть ящик и разобрать банки",()=>{if(kind=="fuel")OpenFuelTransfer(NightPreparationSystem.FuelJob);else OpenRationCrate(NightPreparationSystem.RationsJob);},true,21).name="Night preparation open: "+kind;
            Choice(body,kind=="fuel"?"Отказаться · потеря до 1 топлива ночью":"Отказаться · потеря до 1 еды ночью",()=>OpenNightPreparationRefusal(kind),false,18).name="Night preparation skip: "+kind;
            Choice(body,"Вернуться позже",CloseModal,false,19);
            MakeTransientDialogue(line,"",NightPreparationSystem.Guide(Model.State),()=>{});
            return true;
        }
        void OpenNightPreparationSummary()
        {
            var body=Overlay("night_preparation_summary",790);Heading(body,"Подготовка первой ночи",37);ShowNightPreparationStatus(body);
            if(!Bool(Map(Get(Model.State,"flags")),"night_preparation_applied"))Paragraph(body,OpeningSystem.Goal(Model.State),20);
            Choice(body,"Вернуться в дом",CloseModal,true,20);
        }
        void AddNightPreparationSummary(Transform body)
        {
            if(!NightPreparationSystem.Enabled(Model.State)||Int(Model.State,"day")>2)return;
            var flags=Map(Get(Model.State,"flags"));
            if(!NightPreparationSystem.CanPrepare(Model.State)&&!Bool(flags,"night_preparation_applied"))return;
            Choice(body,Bool(flags,"night_preparation_applied")?"Что дала подготовка первой ночи":"Подготовка к ночи · принятые решения",OpenNightPreparationSummary,false,19).name="Night preparation summary";
        }
        void NightPreparationInstructions(Transform body,string kind)
        {
            Small(body,kind=="fuel"?"Отделите осадок фильтром.":"Банку с рваной этикеткой и красным крестом отложите отдельно.",17,warm);
            Small(body,(StoryMode?"Подготовка имеющегося запаса бесплатна: энергия и припасы не расходуются.":"Подготовка имеющегося запаса: 0 минут, без расхода энергии и припасов."),16,sage);
        }
        void OpenNightPreparationRefusal(string kind)
        {
            CloseModal();var body=Overlay("night_preparation_refusal",770);Heading(body,"Оставить до ночи?",37);
            var line=Paragraph(body,"",21);line.name="Night preparation refusal explanation";
            Small(body,"Отложить работу позволяет вернуться к подготовке. Явный отказ завершает этот выбор до начала ночи.",17,sage);
            Choice(body,kind=="fuel"?"Отказаться от фильтрации · потеря до 1 топлива ночью":"Отказаться от разбора · потеря до 1 еды ночью",()=>
            {
                var result=Model.Perform("night_preparation_skip",Payload("kind",kind));Refresh();
                if(!result.Ok){Notice(result.Message,warm);return;}
                if(modalKind=="event"||modalKind=="ending")return;
                ShowTransientActionResult("night_preparation_result","Подготовка пропущена",result.Message);
            },false,19).name="Night preparation refuse: "+kind;
            Choice(body,"Вернуться к подготовке",()=>{if(kind=="fuel")OpenFuelTransfer(NightPreparationSystem.FuelJob);else OpenRationCrate(NightPreparationSystem.RationsJob);},true,20);
            MakeTransientDialogue(line,"",kind=="fuel"?"Без фильтра в топливе останется осадок. При начале ночной смены грязный остаток придётся отставить: потеряем до 1 единицы топлива из имеющегося запаса.":"Повреждённая банка останется среди пригодных. При начале ночной смены будет потеряно до 1 единицы еды из имеющегося запаса.",()=>{});
        }
        void ShowNightPreparationStatus(Transform body)
        {
            if(!NightPreparationSystem.Enabled(Model.State)&&!StoryWaterSystem.Enabled(Model.State)&&!StoryPumpSystem.Enabled(Model.State))return;
            var flags=Map(Get(Model.State,"flags"));
            if(Bool(flags,"night_preparation_applied"))
            {
                Small(body,"Подготовка ночной смены учтена.",18,warm);
                Small(body,"Потеря топлива: "+Float(flags,"night_preparation_fuel_lost").ToString("0.##")+" · еды: "+Float(flags,"night_preparation_food_lost").ToString("0.##")+".",17,sage);
                if(StoryPumpSystem.Enabled(Model.State))Small(body,"Подкачано воды: "+Float(flags,"story_pump_collected").ToString("0.##")+".",17,sage);
                if(StoryWaterSystem.Enabled(Model.State))Small(body,"Потеря воды при раздаче: "+Float(flags,"story_water_lost").ToString("0.##")+".",17,sage);
                return;
            }
            if(!NightPreparationSystem.CanPrepare(Model.State))return;
            Small(body,"Перед ночной сменой",18,warm);
            Small(body,Bool(flags,"night_preparation_fuel_done")?"Топливо: осадок отделён фильтром.":Bool(flags,"night_preparation_fuel_skipped")?"Топливо: фильтрация отклонена; ночью потеряем до 1 топлива.":"Топливо: канистра у генератора в подвале ещё не подготовлена.",17,sage);
            Small(body,Bool(flags,"night_preparation_rations_done")?"Пайки: повреждённая банка отложена отдельно.":Bool(flags,"night_preparation_rations_skipped")?"Пайки: разбор отклонён; ночью потеряем до 1 еды.":"Пайки: ящик на кухне ещё не разобран.",17,sage);
            if(StoryPumpSystem.Enabled(Model.State))
            {
                Small(body,Bool(flags,"story_pump_done")?"Насос: в доступный запас подано "+Float(flags,"story_pump_collected").ToString("0.##")+" воды.":Bool(flags,"story_pump_skipped")?"Насос: от ручной подачи отказались, пополнения нет.":"Насос: перед канистрой решим вопрос с ручной подачей.",17,sage);
                if(StoryPumpSystem.CanPrepare(Model.State)&&!StoryPumpSystem.Resolved(Model.State))Choice(body,"К насосу · подать резерв воды",OpenStoryPump,true,19).name="Story pump preparation";
            }
            if(StoryWaterSystem.Enabled(Model.State))
            {
                Small(body,Bool(flags,"story_water_done")?"Вода: закрытая канистра проверенной воды готова к смене.":Bool(flags,"story_water_skipped")?"Вода: подготовка отклонена; ночью потеряем до 1 воды.":"Вода: канистра у цистерны в подвале ещё не подготовлена.",17,sage);
                if(StoryWaterSystem.CanPrepare(Model.State)&&!StoryWaterSystem.Resolved(Model.State))Choice(body,"Канистра воды · подготовить резерв",OpenStoryWater,true,19).name="Story water preparation";
            }
        }
    }
}
