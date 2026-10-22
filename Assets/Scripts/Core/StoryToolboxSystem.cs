using System.Collections.Generic;
namespace AfterTheKnock
{
    // The first repair uses the existing tool and generator actors; only its original commit spends time and energy.
    public static class StoryToolboxSystem
    {
        public static bool Enabled(Dictionary<string,object> state)=>OpeningSystem.Profile(state)&&NightPreparationSystem.Enabled(state);
        public static bool Current(Dictionary<string,object> state)=>Enabled(state)&&OpeningSystem.GuidedNightRepair(state);
        public static bool Secured(Dictionary<string,object> state)
        {var box=ToolboxSystem.Snapshot(state);return D.F(box,"tray")<=.025&&D.F(box,"lid")<=.025&&!D.B(box,"left")&&!D.B(box,"right");}
        public static string Guide(Dictionary<string,object> state)
        {
            var box=ToolboxSystem.Snapshot(state);
            if(!D.B(box,"owned"))return "Лев: «Гаечный ключ на дне ящика с инструментами в подвале, рядом с генератором. Откинь обе защёлки, подними крышку и вынь лоток. Ключом подтянешь крепление. Потом верни лоток, опусти крышку и закрой обе защёлки: возле работающего двигателя ничего не должно болтаться».";
            if(!Secured(state))return "Лев: «Ключ уже у тебя. Верни лоток в ящик, опусти крышку и защёлкни обе скобы. Не оставляй россыпь инструмента у двигателя. Крепление и отключённый выключатель никуда не денутся — продолжишь с того же места».";
            return "Лев: «Ключ при тебе, ящик собран. Вернись к генератору: проверь крепление, отключи сервисный выключатель, подтяни болт короткими движениями ключа. Затем подкачай топливо и проверь запуск. Ключ пригодится и дальше».";
        }
        public static string Begin(Dictionary<string,object> state)
        {
            if(!Current(state))return "Этот ящик сейчас не связан с незавершённым первым ремонтом.";
            var flags=C.M(state,"flags");if(D.B(flags,"story_toolbox_briefed"))return "";
            flags["story_toolbox_briefed"]=true;
            JournalSystem.Add(state,"story_toolbox_lead","fact","Лев — инструмент для крепления",Guide(state),"generator","first_repair_toolbox");return "";
        }
        public static string Problem(Dictionary<string,object> state)
        {
            if(!Current(state))return "";var flags=C.M(state,"flags");
            if(!D.B(flags,"story_toolbox_briefed"))return "Лев объяснит, где лежит ключ: осмотрите генератор или ящик с инструментами в подвале.";
            if(!D.B(flags,"generator_wrench_owned"))return "Нужен ключ со дна ящика. Освободите обе защёлки, поднимите крышку и выньте лоток.";
            if(!Secured(state))return "Перед запуском уберите лоток, опустите крышку ящика и закройте обе защёлки. Ключ останется при вас, выполненные шаги ремонта сохранятся.";
            var work=InteractionSystem.Active(state);string status=D.S(work,"status");
            return D.S(work,"kind")=="generator"&&(status=="ready"||status=="completed")?"":"Сначала осмотрите крепление, отключите сервисный выключатель, затяните болт ключом, подкачайте топливо и проверьте стартер.";
        }
        public static string AfterCommit(Dictionary<string,object> state)
        {
            var flags=C.M(state,"flags");if(!Enabled(state)||!D.B(flags,"story_toolbox_briefed")||!D.B(flags,"first_night_generator_fixed")||D.B(flags,"story_toolbox_repaired"))return "";
            flags["story_toolbox_repaired"]=true;string text="Лев прислушивается к мотору: «Теперь ровно. Крепление держит, инструмент убран — можно оставлять на смену». Свет вернулся после ремонта; ключ остаётся у меня для следующего обслуживания. Какую линию питать, решим отдельно.";
            JournalSystem.Add(state,"story_toolbox_result","observation","Крепление затянуто, инструмент убран",text,"generator","first_repair_result");return text;
        }
    }
}
