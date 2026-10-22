using System;
using System.Collections.Generic;
namespace AfterTheKnock
{
    public static class StoryPrayerSystem
    {
        static Dictionary<string,object> F(Dictionary<string,object> s)=>C.M(s,"flags");
        public static bool Enabled(Dictionary<string,object> s)=>TimeCycleSystem.Enabled(s)&&D.B(F(s),"story_prayer_flow");
        public static bool CanBegin(Dictionary<string,object> s)=>Enabled(s)&&(TimeCycleSystem.Phase(s)=="evening"||TimeCycleSystem.Phase(s)=="night");
        internal static int Shift(Dictionary<string,object> s)=>D.I(s,"day")-(TimeCycleSystem.Phase(s)=="night"&&D.I(s,"minute")<480?1:0);
        public static bool Ready(Dictionary<string,object> s)=>CanBegin(s)&&D.I(F(s),"story_prayer_completed_shift",-1)==Shift(s);
        public static string Guide(Dictionary<string,object> s)
        {
            string voice=C.IsResident(C.Npc(s,"vera"))?"Вера: «":C.IsResident(C.Npc(s,"lev"))?"Лев: «":"Напоминаю себе: ";
            if(!voice.Contains("«"))return "Перед ночью зайду в спальню и возьму молитвенник со своей кровати. Прочту о тех, кто рядом, и о страхе. Потом отдельно решу, кто слушает дверь и что я обещаю людям. Книга не проверит запасы и не удержит дверь за меня.";
            string text=voice+"В спальне на твоей кровати лежит молитвенник. Прочти о тех, кто рядом, и о страхе перед ночью. Потом отдельно решим, кто слушает дверь и что мы обещаем людям. Книга не проверит запасы и не удержит дверь за нас";
            return text+(voice.Contains("«")?"».":".");
        }
        public static string Consequence(Dictionary<string,object> s)=>Ready(s)?"Молитвы прочитаны для этой смены. Они напоминают о людях и страхе, но не дают защиты, припасов или новых сил. Пайки, дежурство, начало ночи и решение о выходе выбираются отдельно.":D.S(F(s),"story_prayer_text")!=""?"Прежнее чтение осталось в журнале. Для новой ночной смены нужно снова прочесть страницы; открытие книги и незавершённое чтение решения не подготавливают.":"Книга ещё не прочитана до конца. Прочти три страницы; затем отдельно выбери начало смены или вернись к решению о выходе.";
        public static string Problem(Dictionary<string,object> s,string action)=>Enabled(s)&&action=="read_book"&&!Ready(s)?"Перед ночной сменой нужно закончить чтение настоящего молитвенника. "+Guide(s):"";
        public static string MainlineProblem(Dictionary<string,object> s,string stage)=>Enabled(s)&&stage=="delayed_departure"&&!Ready(s)?"Вера: «Перед решением о выходе зайди в спальню, к молитвеннику. Про людей под крышей мы помним. А Денис всё ещё ждёт. Прочти и вернись к карте — выбор сделаешь сам». ":"";
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s)
        {
            var f=F(s);bool current=CanBegin(s)&&D.I(f,"story_prayer_read_shift",-1)==Shift(s);int pages=current?D.I(f,"story_prayer_pages"):0;
            return C.Obj("enabled",Enabled(s),"ready",Ready(s),"in_progress",current&&D.B(f,"story_prayer_in_progress"),"pages_read",pages,"page_index",Math.Max(0,Math.Min(2,pages-1)),"text",D.S(f,"story_prayer_text"),"at",D.I(f,"story_prayer_at"),"guide",Guide(s),"consequence",Consequence(s));
        }
        internal static string AfterNight(Dictionary<string,object> s)
        {
            if(!Enabled(s))return "";
            string text="Чтение молитвенника завершено; начало смены выбрано отдельно. Слова о людях под крышей не заменили пайки и дежурство: дом встретит ночь с теми приготовлениями, которые мы действительно сделали.";
            JournalSystem.Add(s,"story_prayer_night_"+Shift(s),"observation","Молитвенник и ночная смена",text,"prayer_book","night_decision");return text;
        }
        internal static string AfterChoice(Dictionary<string,object> s,string stage,string action)
        {
            if(!Enabled(s)||stage!="delayed_departure")return "";
            string text=action=="delay_for_house"?"После чтения молитвенника я всё же отложил выход: собрали резерв воды и крепежа, Денис продолжает ждать. Вера видит разницу между подготовкой и выполненным обещанием.":"После чтения молитвенника я выбрал выйти на разведку: запас и силы потрачены, первые опоры проверены. Обещание Денису ещё предстоит выполнить; чтение не сделало дорогу безопасной.";
            JournalSystem.Add(s,"story_prayer_departure","observation","Прочитанное и решение о выходе",text,"prayer_book","departure_decision");return text;
        }
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> PrayerBookSnapshot()=>StoryPrayerSystem.Snapshot(State);
        ActionResult PerformStoryPrayer(string action,Dictionary<string,object> p)
        {
            if(!action.StartsWith("story_prayer_",StringComparison.Ordinal))return null;
            if(!StoryPrayerSystem.CanBegin(State))return Error("Молитвенник готовит вечернюю и ночную смену. Сейчас сначала займусь текущим делом.");
            if(action!="story_prayer_begin"&&action!="story_prayer_page"&&action!="story_prayer_finish")return Error("Неизвестное действие с молитвенником.");
            var f=C.M(State,"flags");int shift=StoryPrayerSystem.Shift(State);
            if(action=="story_prayer_begin")
            {
                if(D.S(p,"source")!="prayer_book")return Error("Возьмите настоящий молитвенник на кровати в спальне.");
                if(D.I(f,"story_prayer_read_shift",-1)!=shift){f["story_prayer_read_shift"]=shift;f["story_prayer_pages"]=0;}
                f["story_prayer_in_progress"]=true;AutoSave();return Success(StoryPrayerSystem.Guide(State));
            }
            if(D.I(f,"story_prayer_read_shift",-1)!=shift||!D.B(f,"story_prayer_in_progress"))return Error("Сначала возьмите молитвенник и откройте страницы.");
            int pages=D.I(f,"story_prayer_pages");
            if(action=="story_prayer_page")
            {
                if(!Integer(D.Get(p,"page")))return Error("Страница не определена.");int page=D.I(p,"page");
                if(page<0||page>2||page>pages)return Error("Прочтите страницы по порядку.");
                if(page==pages){f["story_prayer_pages"]=pages+1;AutoSave();}return Success("Прочитана страница "+(page+1)+" из 3.");
            }
            if(pages!=3)return Error("Чтение ещё не закончено. Остались страницы.");
            bool first=D.I(f,"story_prayer_completed_shift",-1)!=shift;f["story_prayer_completed_shift"]=shift;f["story_prayer_in_progress"]=false;
            if(first){f["story_prayer_at"]=C.Now(State);f["story_prayer_text"]="Вечерняя молитва — услышать тех, кто рядом. О тех, кто рядом — сохранить людей под крышей, чтобы страх не заглушил чужой голос. Перед ночью — запомнить лица и сказанные слова. Это слова о внимании и ответственности; они не доказывают безопасность дома или дороги.";JournalSystem.Add(State,"story_prayer_read_"+shift,"observation","Молитвенник · три прочитанные страницы",D.S(f,"story_prayer_text"),"prayer_book","read");}
            AutoSave();return Success(StoryPrayerSystem.Consequence(State));
        }
    }
}
