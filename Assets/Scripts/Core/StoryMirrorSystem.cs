using System;
using System.Collections.Generic;
namespace AfterTheKnock
{
    public static class StoryMirrorSystem
    {
        public const double Duration=1.35;
        static Dictionary<string,object> F(Dictionary<string,object> s)=>C.M(s,"flags");
        public static bool Enabled(Dictionary<string,object> s)=>D.B(F(s),"story_mirror_flow");
        public static bool Ready(Dictionary<string,object> s)=>Enabled(s)&&D.B(F(s),"story_mirror_started")&&D.F(F(s),"story_mirror_progress")>=Duration;
        public static bool Recorded(Dictionary<string,object> s)=>Enabled(s)&&D.B(F(s),"story_mirror_recorded");
        public static bool CanBegin(Dictionary<string,object> s)=>Enabled(s)&&OpeningSystem.ReflectionReady(s)&&D.S(s,"ending")==""&&C.M(s,"pending_event").Count==0&&!D.B(F(s),"mainline_operation_active")&&!D.B(F(s),"opening_mirror_covered");
        public static string Guide(Dictionary<string,object> s)=>"Вера: «Зеркало в коридоре. Поведи лампой и дождись, пока отражение догонит свет. Если решишь записать увиденное — потом обсудим его вместе. Можно сразу накрыть стекло или отложить проверку; тогда так и запишем: сами ещё не проверили».";
        public static string Consequence(Dictionary<string,object> s)
        {
            bool known=Ready(s)||Recorded(s);var f=F(s);
            if(D.B(f,"opening_mirror_covered"))return known?"Зеркало накрыто: свет в стекле больше не виден. Увиденное не исчезло; полотенце можно снять для новой проверки.":"Зеркало накрыто, задержку мы не проверили. Под полотенцем отражения не видно; для опыта нужно снять ткань.";
            if(D.B(f,"opening_reflection_deferred"))return Recorded(s)?"Проверку отложили. Записанное наблюдение осталось в журнале, зеркало открыто.":Ready(s)?"К увиденному вернёмся позже. Задержку заметили, но наблюдение ещё не записано. Зеркало открыто.":"Проверку отложили: задержку сами ещё не проверили. Зеркало открыто; можно вернуться к опыту позже.";
            if(Recorded(s))return "Задержка записана в журнале. Теперь можно обсудить с Верой именно увиденное. Это расхождение света, а не доказательство вины кого-либо из жильцов.";
            if(Ready(s))return "Лампа сдвинулась раньше отражения. Опыт завершён; запись, полотенце и отсрочка остаются отдельными решениями.";
            return "Пока есть только рассказ Веры. Самостоятельное наблюдение ещё не записано.";
        }
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s)=>C.Obj("enabled",Enabled(s),"started",D.B(F(s),"story_mirror_started"),"progress",D.F(F(s),"story_mirror_progress"),"ready",Ready(s),"recorded",Recorded(s),"record_sanity_cost",!OpeningSystem.Active(s)||!D.B(F(s),"opening_reflection_checked")?2:0,"covered",D.B(F(s),"opening_mirror_covered"),"deferred",D.B(F(s),"opening_reflection_deferred"),"guide",Guide(s),"consequence",Consequence(s));
        internal static string Problem(Dictionary<string,object> s,string action)
        {
            if(!Enabled(s)||action!="mirror"||!OpeningSystem.ReflectionReady(s))return "";
            if(D.B(F(s),"opening_mirror_covered"))return "Под полотенцем отражения не видно. Сначала снимите ткань.";
            return !Ready(s)?"Чтобы записать расхождение, сначала проведите лампой и дождитесь отражения. Накрыть зеркало или отложить проверку можно и без вывода.":"";
        }
        internal static string QuestionProblem(Dictionary<string,object> s,string npc,string topic)=>Enabled(s)&&npc=="vera"&&topic=="reflection"&&!Recorded(s)?"Сначала сравню движение лампы с отражением и запишу увиденное. Пока могу спросить Веру, что она заметила, накрыть зеркало или вернуться позже.":"";
        internal static string TopicReply(Dictionary<string,object> s,string npc,string topic,string original)
        {
            if(!Enabled(s)||npc!="vera")return original;
            if(topic=="reflection_lead")return original+"\n\n"+Guide(s);
            if(topic!="reflection")return original;
            return "Вера смотрит на запись. «Ты тоже видел, как свет догнал лампу. Значит, теперь у нас два наблюдения. Почему так — пока не знаю. По зеркалу судить о людях не стану». "+(D.B(F(s),"opening_mirror_covered")?"Она поправляет край полотенца. «Пусть пока будет закрыто. Если решим повторить, снимем ткань»." :"Она кладёт полотенце рядом. «Можем накрыть стекло или оставить открытым и вернуться позже. Ты решай, как спокойнее». ");
        }
        internal static string ChoiceText(Dictionary<string,object> s,string action,string original)
        {
            if(!Enabled(s))return original;F(s)["story_mirror_choice_unverified"]=!Ready(s)&&!Recorded(s);
            return (action=="opening_cover"?"Накрываю зеркало полотенцем. ":"Откладываю проверку. Вера оставляет полотенце рядом. ")+Consequence(s)+" Решение можно пересмотреть, когда вернёмся к зеркалу.";
        }
        internal static string Record(Dictionary<string,object> s)
        {
            var f=F(s);if(!OpeningSystem.Active(s)||!D.B(f,"opening_reflection_checked"))C.Add(s,"sanity",-2);
            if(OpeningSystem.Profile(s))f["opening_reflection_checked"]=true;f["story_mirror_recorded"]=true;
            string text="Веду лампой вправо: настоящий свет уже сдвинулся, а отражённый догнал его спустя один вдох. Записываю именно задержку света. Вера: «Теперь ты сам видел. Давай решим, оставить стекло открытым или накрыть. Объяснение искать будем вместе, не на жильцах».";
            JournalSystem.Add(s,"mirror_check","observation","Зеркало",text,"reflection","late_light");return text;
        }
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> MirrorSnapshot()=>StoryMirrorSystem.Snapshot(State);
        ActionResult PerformStoryMirror(string action,Dictionary<string,object> p)
        {
            if(action!="story_mirror_begin"&&action!="story_mirror_tick"&&action!="story_mirror_checkpoint")return null;
            if(!StoryMirrorSystem.Enabled(State)||D.S(p,"source")!="mirror_probe")return Error("Нужна лампа перед настоящим зеркалом.");
            if(action=="story_mirror_checkpoint"){AutoSave();return new ActionResult(true,"");}
            if(!StoryMirrorSystem.CanBegin(State))return Error("Сначала поговорите с Верой о зеркале и снимите полотенце, если стекло закрыто.");
            var f=C.M(State,"flags");
            if(action=="story_mirror_begin")
            {if(!D.B(f,"story_mirror_started")){f["story_mirror_started"]=true;f["story_mirror_progress"]=0d;AutoSave();}return new ActionResult(true,"");}
            if(!D.B(f,"story_mirror_started"))return Error("Сначала проведите лампой перед стеклом.");
            if(!C.Number(D.Get(p,"seconds")))return Error("Не удалось определить длительность опыта.");double seconds=D.F(p,"seconds");
            if(double.IsNaN(seconds)||double.IsInfinity(seconds)||seconds<0||seconds>.25)return Error("Длительность шага опыта вне допустимого диапазона.");
            double before=D.F(f,"story_mirror_progress");f["story_mirror_progress"]=Math.Min(StoryMirrorSystem.Duration,before+seconds);
            if(before<StoryMirrorSystem.Duration&&StoryMirrorSystem.Ready(State))AutoSave();return new ActionResult(true,"");
        }
    }
}
