using System;
using System.Collections.Generic;
namespace AfterTheKnock
{
    /// <summary>A saved observation accompanies the visible first-morning prop.</summary>
    public static class MorningAftermathSystem
    {
        const string MusicIntroduction="\n\nВера: «После такой ночи можно перевести дух у проигрывателя. Возьми музыкальную пластинку и проверь иглу. ";
        const string OldStoryAdvice="Музыка поможет восстановить силы; сон и дежурство решим отдельно».";
        const string StoryAdvice="Музыка поможет успокоиться, но прослушивание стоит 1 энергии; сон и дежурство решим отдельно».";
        public static void NormalizeAdvice(Dictionary<string,object> state)
        {
            if(!StoryProgressionSystem.Enabled(state))return;
            // Only the exact previously shipped first-morning observation is migrated.
            // Preserve choice, journal metadata and unrelated authored dialogue.
            var flags=C.M(state,"flags");string decision=D.S(C.M(C.M(state,"campaign_state"),"outcomes"),"lev");
            string observation=Text(decision);if(observation==""||!D.B(flags,"first_morning_observed"))return;
            string old=observation+MusicIntroduction+OldStoryAdvice,updated=observation+MusicIntroduction+StoryAdvice;
            if(D.S(flags,"first_morning_vera_line")==old)flags["first_morning_vera_line"]=updated;
            foreach(var value in C.L(state,"journal"))
            {
                var entry=D.Map(value);if(D.S(entry,"id")!="first_morning_after_lev")continue;
                if(D.S(entry,"text")==old)entry["text"]=updated;
                if(D.S(entry,"content")==old)entry["content"]=updated;
            }
            var dialogue=D.Map(D.Get(D.Map(D.Get(C.M(state,"npcs"),"vera")),"current_dialogue"));
            if(D.S(dialogue,"topic")=="first_morning"&&D.S(dialogue,"text")==old)dialogue["text"]=updated;
        }
        public static string Text(string decision)
        {
            switch(decision)
            {
                case "admit":return "На кухонном столе появилась ещё одна чашка и тарелка. Вера: «Пусть сначала спокойно поест. Расспросить ещё успеем. Сегодня можно хотя бы за столом обойтись без допроса».";
                case "refuse":return "На кухонном столе стоит дорожная фляга, переданная через щель. Вера: «Передал нам флягу и ушёл. Я всё думаю, нашёл ли он где переночевать… Но по тому, что осталось на столе, этого не узнаешь».";
                case "help":return "На столе лежит раскрытая обёртка пайка. Вера: «Надеюсь, он хоть поел по дороге. С утра смотрю на эту обёртку и гадаю, нашёл ли он место для ночлега».";
                case "isolate":return "У места изоляции появился поднос с водой и чистой тканью. Вера: «Пока он заперт, всё равно надо приносить ему воду и спрашивать, как он себя чувствует. Давай навещать его по очереди, чтобы не сидел там совсем один».";
                default:return "";
            }
        }
        public static bool IsMorningAfterDecision(Dictionary<string,object> state)
        {
            var progress=C.M(state,"campaign_state");if(D.S(C.M(progress,"outcomes"),"lev")=="")return false;
            int resolvedDay=D.I(progress,"outcome_day_lev",1);
            int resolvedAt=D.I(progress,"outcome_at_lev",(resolvedDay-1)*1440+1200);
            int morning=(resolvedAt/1440)*1440+420;if(morning<=resolvedAt)morning+=1440;
            return C.Now(state)>=Math.Max(1440+420,morning);
        }
        internal static void Tick(Dictionary<string,object> state)
        {
            NormalizeAdvice(state);
            var flags=C.M(state,"flags");if(D.B(flags,"first_morning_observed")||!IsMorningAfterDecision(state))return;
            string decision=D.S(C.M(C.M(state,"campaign_state"),"outcomes"),"lev");string text=Text(decision);if(text=="")return;
            if(StoryRecordPlayerSystem.Enabled(state))text+=MusicIntroduction+(StoryProgressionSystem.Enabled(state)?StoryAdvice:"На отдых уйдёт двадцать минут; сон и дежурство решим отдельно».");
            flags["first_morning_observed"]=true;flags["first_morning_vera_line"]=text;
            C.M(C.M(state,"modernization"),"world_changes")["first_visitor_decision"]=decision;
            JournalSystem.Add(state,"first_morning_after_lev","observation","Первое утро",text);
        }
    }
}
