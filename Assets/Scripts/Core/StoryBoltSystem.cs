using System;
using System.Collections.Generic;
namespace AfterTheKnock
{
    public static class StoryBoltSystem
    {
        static Dictionary<string,object> F(Dictionary<string,object> s)=>C.M(s,"flags");
        public static bool Enabled(Dictionary<string,object> s)=>TimeCycleSystem.Enabled(s)&&D.B(F(s),"story_bolt_flow");
        internal static int Shift(Dictionary<string,object> s)=>D.I(s,"day")-(TimeCycleSystem.Phase(s)=="night"&&D.I(s,"minute")<480?1:0);
        internal static string Key(Dictionary<string,object> s)
        {
            var f=F(s);var returning=C.M(C.M(s,"modernization"),"returning");
            return Shift(s)+"/"+TimeCycleSystem.Phase(s)+"/"+D.S(s,"visitor")+"/"+D.S(f,"campaign_encounter")+"/"+D.I(f,"campaign_meeting")+"/"+D.S(returning,"id")+"/"+D.I(returning,"at")+"/"+D.S(C.M(s,"mainline_state"),"stage")+"/"+D.I(f,"story_bolt_epoch");
        }
        internal static bool At(Dictionary<string,object> s,string target)=>!D.B(F(s),"story_bolt_catch_up")&&(target=="closed"?D.F(F(s),"story_bolt_position")>=.999:D.F(F(s),"story_bolt_position")<=.001);
        public static bool Ready(Dictionary<string,object> s,Dictionary<string,object> content,string target)=>Enabled(s)&&(target=="closed"||target=="open")&&At(s,target)&&D.S(F(s),"story_bolt_"+target+"_key")==Key(s);
        public static bool NightReady(Dictionary<string,object> s)=>Enabled(s)&&(TimeCycleSystem.Phase(s)=="evening"||TimeCycleSystem.Phase(s)=="night")&&At(s,"closed")&&D.I(F(s),"story_bolt_night_shift",-1)==Shift(s);
        public static string Guide(Dictionary<string,object> s,string target)
        {
            string words=target=="open"?"Чтобы впустить, подними фиксатор у входной двери, отведи засов и снова опусти фиксатор. Потяни брус и проверь, что он удерживается в открытом положении. Сама дверь останется закрытой, пока ты отдельно не решишь впустить гостя.":"Перед ночью или отказом у двери подними фиксатор, доведи засов до скобы и опусти фиксатор. Удержи брус и проверь, что он не отходит. Разговор, передача припасов и выбор дежурного остаются отдельными делами.";
            if(C.IsResident(C.Npc(s,"lev")))return "Лев: «"+words+"».";if(C.IsResident(C.Npc(s,"vera")))return "Вера: «"+words+"».";
            return target=="open"?"У входной двери подниму фиксатор, отведу засов и опущу фиксатор. Проверю, что брус удерживается, а впуск подтвержу отдельно.":"У входной двери подниму фиксатор, доведу засов до скобы и опущу фиксатор. Проверю удержанием бруса. Потом отдельно решу, как отвечать и кто дежурит.";
        }
        public static string Target(string action)=>action=="door_admit"||action=="door_isolate"||action=="return_admit"||action=="return_isolate"?"open":"closed";
        public static string Problem(Dictionary<string,object> s,Dictionary<string,object> content,string action)
        {
            if(!Enabled(s))return "";
            if(action=="read_book"||action=="sleep_until"&&TimeCycleSystem.Phase(s)=="night")return NightReady(s)?"":"Перед ночной сменой или сном нужно закрыть и проверить засов у входной двери. "+Guide(s,"closed");
            if(action!="door_admit"&&action!="door_refuse"&&action!="door_supply"&&action!="door_isolate"&&action!="return_admit"&&action!="return_isolate"&&action!="return_refuse")return "";
            string target=Target(action);return Ready(s,content,target)?"":"Перед этим решением проверь засов в нужном положении. "+Guide(s,target);
        }
        public static string MainlineProblem(Dictionary<string,object> s,Dictionary<string,object> content,string stage)=>Enabled(s)&&stage=="bandit_stand"&&!Ready(s,content,"closed")?"Лев просит довести главный засов до скобы, опустить фиксатор и проверить удержанием. Ответ людям снаружи выбираем отдельно.":"";
        public static Dictionary<string,object> Snapshot(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var f=F(s);string consequence=At(s,"closed")?"Засов доведён до скобы. После проверки можно оставить дверь закрытой, отказать или передать припасы снаружи. Он не заменяет дежурного и не гарантирует защиту от всех угроз.":At(s,"open")?"Засов отведён и зафиксирован. Дверь ещё закрыта; впуск или изоляцию нужно подтвердить отдельно. Перед ночью засов потребуется закрыть снова.":"Засов между крайними положениями или фиксатор поднят. Подготовка не закончена; дверь сама не открылась и ответ гостю не принят.";
            return C.Obj("enabled",Enabled(s),"position",D.F(f,"story_bolt_position"),"catch_up",D.B(f,"story_bolt_catch_up"),"progress",D.S(f,"story_bolt_check_key")==Key(s)?D.F(f,"story_bolt_check_progress"):0d,"closed_ready",Ready(s,content,"closed"),"open_ready",Ready(s,content,"open"),"night_ready",NightReady(s),"guide",Guide(s,"closed"),"consequence",consequence);
        }
        internal static void Invalidate(Dictionary<string,object> s)
        {var f=F(s);f["story_bolt_closed_key"]="";f["story_bolt_open_key"]="";f["story_bolt_night_shift"]=-1;f["story_bolt_check_progress"]=0d;}
        internal static string AfterDecision(Dictionary<string,object> s,string action,string result)
        {
            if(!Enabled(s))return result;string text=Target(action)=="open"?(action=="door_isolate"||action=="return_isolate"?"Засов был отведён и проверен; гостя впустили в изоляцию. Перед ночью нужно снова закрыть и проверить засов.":"Засов был отведён и проверен; после отдельного решения гостя впустили. Перед ночью нужно снова закрыть и проверить засов."):action=="door_supply"?"Засов остался закрытым и проверенным. Припасы передали наружу, гостя не впустили.":"Засов остался закрытым и проверенным. Люди снаружи не вошли в дом; решение об отказе принято отдельно.";
            var f=F(s);JournalSystem.Add(s,"story_bolt_decision_"+D.I(f,"story_bolt_epoch"),"observation","Засов и решение у двери",text,"door_bolt","decision");f["story_bolt_epoch"]=D.I(f,"story_bolt_epoch")+1;return result+"\n\n"+text;
        }
        internal static string AfterNight(Dictionary<string,object> s)
        {if(!Enabled(s))return "";string text="Главный засов закрыт и проверен. Ночная смена началась с выбранными пайками и дежурством; засов не отменяет стук, опасности или последствия оставленного поста.";JournalSystem.Add(s,"story_bolt_night_"+Shift(s),"observation","Засов перед ночной сменой",text,"door_bolt","night");return text;}
    }
    public sealed partial class GameModel
    {
        public Dictionary<string,object> DoorBoltSnapshot()=>StoryBoltSystem.Snapshot(State,Content);
        ActionResult PerformStoryBolt(string action,Dictionary<string,object> p)
        {
            if(!action.StartsWith("story_bolt_",StringComparison.Ordinal))return null;if(!StoryBoltSystem.Enabled(State))return Error("Сейчас этот засов недоступен.");var f=C.M(State,"flags");string key=StoryBoltSystem.Key(State);
            if(action=="story_bolt_begin")
            {if(D.S(p,"source")!="door_bolt")return Error("Подойдите к настоящему засову у входной двери.");if(D.S(f,"story_bolt_check_key")!=key){f["story_bolt_check_key"]=key;f["story_bolt_check_progress"]=0d;}AutoSave();return Success(StoryBoltSystem.Guide(State,"closed"));}
            if(action!="story_bolt_catch"&&action!="story_bolt_slide"&&action!="story_bolt_check")return Error("Неизвестное действие с засовом.");
            if(D.S(f,"story_bolt_check_key")!=key)return Error("Сначала подойдите к засову для этой встречи.");
            if(action=="story_bolt_catch")
            {if(!(D.Get(p,"up") is bool))return Error("Выберите положение фиксатора.");bool up=D.B(p,"up");if(up!=D.B(f,"story_bolt_catch_up")){StoryBoltSystem.Invalidate(State);f["story_bolt_catch_up"]=up;AutoSave();}return Success(up?"Фиксатор поднят. Можно двигать брус.":"Фиксатор опущен. Проверьте крайнее положение удержанием бруса.");}
            if(action=="story_bolt_slide")
            {object value=D.Get(p,"delta");if(!C.Number(value)||double.IsNaN(Convert.ToDouble(value))||double.IsInfinity(Convert.ToDouble(value))||Math.Abs(Convert.ToDouble(value))>.20001||Math.Abs(Convert.ToDouble(value))<.00001)return Error("Сдвиг слишком большой или не определён.");if(!D.B(f,"story_bolt_catch_up"))return Error("Сначала поднимите фиксатор.");double next=Math.Max(0,Math.Min(1,D.F(f,"story_bolt_position")+Convert.ToDouble(value)));if(next!=D.F(f,"story_bolt_position")){StoryBoltSystem.Invalidate(State);f["story_bolt_position"]=next;AutoSave();}return Success("Брус сдвинут; дверь остаётся закрытой.");}
            object seconds=D.Get(p,"seconds");if(!C.Number(seconds)||double.IsNaN(Convert.ToDouble(seconds))||double.IsInfinity(Convert.ToDouble(seconds))||Convert.ToDouble(seconds)<=0||Convert.ToDouble(seconds)>.15)return Error("Удерживайте брус, проверяя его положение.");
            string target=StoryBoltSystem.At(State,"closed")?"closed":StoryBoltSystem.At(State,"open")?"open":"";if(target=="")return Error("Опустите фиксатор в крайнем положении засова.");
            double progress=Math.Min(3,D.F(f,"story_bolt_check_progress")+Convert.ToDouble(seconds));bool changed=progress!=D.F(f,"story_bolt_check_progress");f["story_bolt_check_progress"]=progress;
            var work=MainlineWorkSystem.Work(State);if(target=="closed"&&D.S(work,"kind")=="door"&&D.S(work,"stage")=="bandit_stand"&&MainlineWorkSystem.Matches(State,"bandit_stand",D.S(work,"action"))&&!MainlineWorkSystem.Ready(State,"bandit_stand",D.S(work,"action")))changed=MainlineWorkSystem.Input(State,"bandit_stand",D.S(work,"action"),"hold",Convert.ToDouble(seconds))||changed;
            if(progress>=2.99999&&!StoryBoltSystem.Ready(State,Content,target))
            {f["story_bolt_"+target+"_key"]=key;if(target=="closed")f["story_bolt_night_shift"]=(TimeCycleSystem.Phase(State)=="evening"||TimeCycleSystem.Phase(State)=="night")?StoryBoltSystem.Shift(State):-1;f["story_bolt_serial"]=D.I(f,"story_bolt_serial")+1;JournalSystem.Add(State,"story_bolt_check_"+D.I(f,"story_bolt_serial"),"observation","Проверка засова",target=="closed"?"Брус доведён до скобы, фиксатор опущен. При удержании засов не отходит.":"Брус отведён, фиксатор опущен. Положение проверено; дверь сама не открывалась.","door_bolt",target);changed=true;}
            if(changed)AutoSave();return Success(progress>=2.99999?D.S(DoorBoltSnapshot(),"consequence"):"Проверяю удержание засова.");
        }
    }
}
