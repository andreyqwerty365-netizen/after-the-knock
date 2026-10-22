using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    /// <summary>Physical preparation belongs to its author episode; only the original choice commits costs and facts.</summary>
    public static class StoryItemSystem
    {
        public const string UpperTrail="upper_trail",UncheckedSupports="unchecked_supports";
        static Dictionary<string,object> Flags(Dictionary<string,object> state)=>C.M(state,"flags");
        public static bool Enabled(Dictionary<string,object> state)=>MainlineSystem.Enabled(state)&&D.B(Flags(state),"story_item_flow");
        public static string Kind(string stage,string action)
        {
            if(stage=="early_facts"&&action=="check_early_facts")return "medicine";
            if(stage=="upper_route"&&action=="map_upper_route")return "map";
            return "";
        }
        public static string CurrentKind(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!Enabled(state)||OpeningSystem.Active(state))return "";
            var stage=MainlineSystem.Stage(state,content);
            return C.L(stage,"actions").Select(D.Map).Select(a=>Kind(D.S(stage,"id"),D.S(a,"id"))).FirstOrDefault(k=>k!="")??"";
        }
        public static bool CanBegin(Dictionary<string,object> state,Dictionary<string,object> content,string kind)
        {
            if(kind==""||CurrentKind(state,content)!=kind||D.S(state,"visitor")!=""||C.M(state,"pending_event").Count>0)return false;
            var stage=MainlineSystem.Stage(state,content);var f=Flags(state);
            if(D.I(state,"day")<D.I(stage,"day_min",1))return false;
            foreach(var key in C.L(stage,"requires"))if(!D.B(f,Convert.ToString(key)))return false;
            if(kind=="medicine"&&(!D.B(f,"mainline_clue_lev")||!D.B(f,"mainline_clue_nina")||!D.B(f,"mainline_clues_compared")))return false;
            var action=C.L(stage,"actions").Select(D.Map).FirstOrDefault(a=>Kind(D.S(stage,"id"),D.S(a,"id"))==kind);
            if(action==null)return false;
            return C.L(stage,"residents").Concat(C.L(action,"residents")).Select(Convert.ToString).All(id=>MainlineSystem.Participant(state,id));
        }
        public static bool Ready(Dictionary<string,object> state,string kind)
        {
            var f=Flags(state);
            if(kind=="medicine")return D.B(f,"story_items_medicine_briefed")&&MedicineCabinetSystem.Ready(state);
            if(kind=="map")return D.B(f,"story_items_map_briefed")&&MapInspectionSystem.Ready(state)&&D.B(f,"story_items_map_upper_trail")&&D.B(f,"story_items_map_unchecked_supports");
            return false;
        }
        public static string Problem(Dictionary<string,object> state,string stage,string action)
        {
            string kind=Kind(stage,action);if(!Enabled(state)||kind==""||Ready(state,kind))return "";
            return kind=="medicine"?"Нина просила проверить препарат. В лазарете откройте шкафчик, прочитайте этикетку, отложите годный флакон на поднос и закройте дверцу с защёлкой. Лечение подтверждается отдельно.":"У карты поговорите с Львом и Верой, сдвиньте зажим и разверните оба сгиба. Меткой отдельно отметьте верхнюю тропу и непроверенные опоры. Выход и проверка пути подтверждаются отдельно.";
        }
        public static string Guide(Dictionary<string,object> state,string kind)
        {
            if(kind=="medicine")return "Нина: «В лазарете есть шкафчик. Перед выдачей поверни флакон этикеткой к себе: нужна действующая отметка и целая пломба. Проверенный поставь на поднос, остальные верни на полку. Потом закрой дверцу и защёлку. Сам осмотр лекарства не расходует; обработку раны подтвердим отдельно».";
            if(kind=="map")return "Лев: «Разверни лист целиком. Верхняя тропа идёт отдельно от настила у аптечного поста — не смешивай их». Вера: «Поставь метку на тропу, потом отдельно на непроверенные опоры. Пройти самому и перенести слабого человека — разные вещи. Сначала разметим, затем выйдем сверить участок».";
            return "";
        }
        public static string MapPointLabel(string point)=>point==UpperTrail?"Верхняя тропа":point==UncheckedSupports?"Непроверенные опоры":"";
        internal static string AfterCommit(Dictionary<string,object> state,string stage,string action)
        {
            string kind=Kind(stage,action);if(!Enabled(state)||kind=="")return "";var f=Flags(state);string text;
            if(kind=="medicine")
            {
                f["medicine_cabinet_selected"]=-1;f["story_items_medicine_used"]=true;
                text="Нина забирает проверенный флакон с подноса и заканчивает обработку. Препарат выдан один раз; время следующего осмотра записано рядом с отметкой о ране. Оставшиеся флаконы остаются в шкафу.";
            }
            else
            {
                f["story_items_map_compared"]=true;
                text="После сверки на карте остаются разные отметки: верхняя тропа проверена для человека, который идёт сам; опоры для переноса слабого человека ещё требуют проверки. Вера: «Теперь решим, останемся собирать запас или выйдем проверять опоры. Одно другим не подменяй».";
            }
            JournalSystem.Add(state,"story_item_result_"+kind,"observation",kind=="medicine"?"Проверенный препарат выдан":"Две отметки на карте",text,"story_item_"+kind,"result");return text;
        }
    }

    public sealed partial class GameModel
    {
        ActionResult PerformStoryItem(string action,Dictionary<string,object> payload)
        {
            if(action!="story_item_begin"&&action!="story_map_mark")return null;
            string kind=action=="story_map_mark"?"map":D.S(payload,"kind");
            var stage=MainlineSystem.Stage(State,Content);string stageId=D.S(stage,"id");
            if(D.S(payload,"stage")!=stageId||!StoryItemSystem.CanBegin(State,Content,kind))return Error("Сначала договоритесь с участниками и уточните сведения текущего дела.");
            var f=C.M(State,"flags");
            if(action=="story_map_mark")
            {
                string point=D.S(payload,"point");
                if(D.S(payload,"source")!="map_inspection"||point!=StoryItemSystem.UpperTrail&&point!=StoryItemSystem.UncheckedSupports)return Error("На этой карте отметьте верхнюю тропу и непроверенные опоры, а не маршрут другого выхода.");
                if(!D.B(f,"story_items_map_briefed")||!MapInspectionSystem.Ready(State))return Error("Сначала выслушайте Льва и Веру, сдвиньте зажим и полностью разверните карту.");
                f["story_items_map_"+point]=true;f["story_items_map_last"]=point;
                AutoSave();return Success(point==StoryItemSystem.UpperTrail?"Наметил верхнюю тропу для сверки. Само прохождение ещё не подтверждено.":"Отдельно отметил опоры: перенос слабого человека здесь ещё не проверен.");
            }
            string room=kind=="medicine"?"infirmary":"map";
            if(D.S(payload,"room")!=room)return Error("Подойдите к предмету текущего дела: "+(kind=="medicine"?"шкафчику в лазарете.":"карте у плана пути."));
            if(D.B(f,"story_items_"+kind+"_briefed"))return Success(StoryItemSystem.Guide(State,kind));
            f["story_items_"+kind+"_briefed"]=true;string text=StoryItemSystem.Guide(State,kind);
            JournalSystem.Add(State,"story_item_lead_"+kind,"fact",kind=="medicine"?"Нина — перед выдачей лекарства":"Лев и Вера — у карты",text);
            LastSceneResult=C.Obj("title",D.S(stage,"title"),"text",text);AutoSave();return Success(text);
        }
    }
}
