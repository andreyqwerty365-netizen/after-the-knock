using System.Collections.Generic;

namespace AfterTheKnock
{
    /// <summary>Captions and feedback for one explicit prayer-book transition.</summary>
    public static class StoryPrayerNightFeedback
    {
        public static bool CompletesTasks(bool story,Dictionary<string,object> plan)=>story&&D.S(plan,"kind")=="tasks";
        public static string Action(bool story,Dictionary<string,object> plan)=>CompletesTasks(story,plan)?"story_advance":"read_book";
        public static string ActionLabel(bool story,Dictionary<string,object> plan)=>CompletesTasks(story,plan)?"Завершить поручения":story?"Начать ночную смену":"Начать ночную смену · к 20:00";
        public static string ResultMessage(bool story,Dictionary<string,object> plan,string phase,string message)
        {
            if(CompletesTasks(story,plan))return message;
            if(phase=="Ночь")return "Ночная смена началась. Действуют выбранные пайки и дежурство; чтение само по себе не защищает дом.";
            return story?message:"Начало смены прервано происходящим в доме. Сначала разберитесь с ним.";
        }
    }
}
