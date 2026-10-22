using System;
using System.Collections.Generic;
using System.Linq;
namespace AfterTheKnock
{
    public static class RoomActivitySystem
    {
        public static string[] AllowedTasks(string room)
        {
            switch(room)
            {
                case "kitchen":return new[]{"cook"};
                case "bedroom":return new[]{"rest","watch"};
                case "infirmary":return new[]{"treat","rest"};
                case "basement":return new[]{"repair"};
                case "storage":return new[]{"expedition"};
                default:return new string[0];
            }
        }
        public static string TaskRoom(string task)
        {
            switch(task){case "cook":return "kitchen";case "rest":case "watch":return "bedroom";case "treat":return "infirmary";case "repair":return "basement";case "expedition":return "storage";default:return "";}
        }
        static string Name(string room)
        {switch(room){case "kitchen":return "кухню";case "bedroom":return "спальню";case "infirmary":return "лазарет";case "basement":return "подвал";case "storage":return "кладовую";default:return "нужную комнату";}}
        internal static string Problem(string action,Dictionary<string,object> payload)
        {
            // Scripted story commands have no camera room. Physical UI commands
            // supply it so an object cannot open unrelated activities.
            string room=D.S(payload,"room");if(room=="")return "";
            string task=action=="assign"?D.S(payload,"task"):action=="expedition"?"expedition":"";
            if(task!="")return AllowedTasks(room).Contains(task)?"":"Для этого поручения перейдите в "+Name(TaskRoom(task))+".";
            string required=action=="ration"?"kitchen":action=="sleep"?"bedroom":action=="repair"||action=="generator_sequence"?"basement":"";
            return required==""||required==room?"":"Для этого действия перейдите в "+Name(required)+".";
        }
    }
}
