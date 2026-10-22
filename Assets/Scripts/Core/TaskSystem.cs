using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    internal static class TaskSystem
    {
        internal static readonly Dictionary<string,int> Durations=new Dictionary<string,int>{{"repair",120},{"watch",600},{"cook",60},{"rest",180},{"treat",60},{"expedition",240}};
        static readonly Dictionary<string,string> Names=new Dictionary<string,string>{{"repair","ремонт генератора"},{"watch","дежурство"},{"cook","готовка"},{"rest","отдых"},{"treat","лечение"},{"expedition","вылазка"}};
        internal static bool Busy(Dictionary<string,object> s,string id) { return C.L(s,"tasks").Any(x=>D.S(D.Map(x),"npc")==id); }
        internal static bool HasWatch(Dictionary<string,object> s) { return C.L(s,"tasks").Any(x=>D.S(D.Map(x),"task")=="watch"&&D.S(ModernizationSystem.Entity(s,D.S(D.Map(x),"npc")),"status")=="resident"); }
        // HasWatch is an NPC guard: personal duty cannot protect a sleeping player.
        internal static bool PlayerWatch(Dictionary<string,object> s)=>D.B(C.M(s,"flags"),"player_watch");
        internal static string TakeWatch(Dictionary<string,object> s)
        {
            if(OpeningSystem.Active(s))return "Первую смену нужно выбрать вместе с Верой.";
            foreach(var task in C.L(s,"tasks").Select(D.Map).Where(t=>D.S(t,"task")=="watch").ToList())
            {
                C.L(s,"tasks").Remove(task);var npc=ModernizationSystem.Entity(s,D.S(task,"npc"));
                npc["current_task"]="";npc["room_slot"]="";if(D.S(npc,"status")=="resident")npc["location"]="hub";
                JournalSystem.Note(s,D.S(npc,"name")+": дежурство передано мне.");
            }
            if(!PlayerWatch(s))JournalSystem.Note(s,"Беру эту смену сам. Если понадобится отдых — сначала договорюсь о замене.");
            C.M(s,"flags")["player_watch"]=true;return "";
        }
        internal static Dictionary<string,object> Cost(Dictionary<string,object> content,string task)
        {
            var custom=C.M(C.M(content,"tasks"),task);if(custom.ContainsKey("cost"))return D.Clone(C.M(custom,"cost"));
            switch(task){case "repair":return C.Obj("materials",2);case "cook":return C.Obj("food",1,"water",1);case "treat":return C.Obj("medicine",1);case "expedition":return C.Obj("food",1,"water",1);default:return C.Obj();}
        }
        internal static bool Affordable(Dictionary<string,object> s,Dictionary<string,object> cost) { var r=C.M(s,"resources");return cost.All(x=>C.Number(x.Value)&&Convert.ToDouble(x.Value)>=0&&r.ContainsKey(x.Key)&&D.F(r,x.Key)>=Convert.ToDouble(x.Value)); }
        internal static void Spend(Dictionary<string,object> s,Dictionary<string,object> cost) { foreach(var pair in cost)C.Add(C.M(s,"resources"),pair.Key,-Convert.ToDouble(pair.Value),0,100000); }
        internal static string Assign(Dictionary<string,object> s,Dictionary<string,object> content,string id,string task,string target="",string room="")
        {
            if(ModernizationSystem.Entity(s,id).Count==0||!Durations.ContainsKey(task))return "Нет такого человека или поручения.";
            var npc=ModernizationSystem.Entity(s,id);var previous=C.L(s,"tasks").Select(D.Map).FirstOrDefault(t=>D.S(t,"npc")==id);
            if(D.S(npc,"status")!="resident"||(previous!=null&&!new[]{"rest","watch"}.Contains(D.S(previous,"task"))))return "Этот человек сейчас недоступен.";
            if(D.F(npc,"health")<25||(D.F(npc,"fatigue")>85&&task!="rest"&&task!="treat"))return "Человек слишком слаб или истощён. Нужны отдых или лечение.";
            if(D.F(npc,"trust")<20&&task!="rest"&&task!="treat")return "Он отказывается выполнять ваше поручение.";
            if(task=="repair"&&!FirstDaysSystem.GeneratorRunning(s))return "Сначала запустите генератор вручную. После первого запуска можно поручать обслуживание.";
            if(room!=""&&!RoomActivitySystem.AllowedTasks(room).Contains(task))return "Это поручение недоступно в этой комнате.";
            if(task!="expedition"){string placement=RoomPlacementSystem.Problem(s,content,id,room==""?RoomPlacementSystem.TaskRoom(task):room);if(placement!="")return placement;}
            var cost=Cost(content,task);if(!Affordable(s,cost))return "Не хватает припасов для поручения.";
            if(task=="treat")
            {
                if(target!=""&&(ModernizationSystem.Entity(s,target).Count==0||!C.IsResident(ModernizationSystem.Entity(s,target))))return "Пациент недоступен.";
                if(target=="")target=D.S(ModernizationSystem.AllEntities(s).Where(C.IsResident).OrderBy(x=>D.F(x,"health")).First(),"entity_id");
                if(RoomPlacementSystem.Enabled(content)&&D.S(ModernizationSystem.Entity(s,target),"status")=="resident")
                {
                    if(target!=id&&Busy(s,target))return "Пациент занят поручением. Сначала дождитесь его возвращения.";
                    var occupants=new HashSet<string>(ModernizationSystem.AllEntities(s).Where(p=>C.IsResident(p)&&D.S(p,"location")=="infirmary").Select(p=>D.S(p,"entity_id")));occupants.Add(id);occupants.Add(target);
                    if(occupants.Count>RoomPlacementSystem.Slots(content,"infirmary").Count)return "В лазарете недостаточно свободных мест для пациента и того, кто будет его лечить.";
                }
            }
            var descriptor=C.M(C.M(content,"tasks"),task);string skill=D.S(descriptor,"skill",task=="treat"?"medicine":task=="watch"?"observation":task=="expedition"?"observation":task);
            double competence=D.F(C.M(npc,"skills"),skill,2);int baseDuration=D.I(descriptor,"duration",Durations[task]);
            if(task=="expedition")baseDuration=C.M(content,"campaign").Count>0?D.I(descriptor,"duration",D.I(C.M(content,"expedition"),"duration",240)):D.I(C.M(content,"expedition"),"duration",240);
            double factor=(task=="watch"||task=="rest"||task=="expedition")?1:Math.Max(.65,1.25-competence*.1)*(1+D.F(npc,"fatigue")/150+(100-D.F(npc,"health"))/200);
            int duration=Math.Max(15,(int)Math.Ceiling(baseDuration*factor));
            if(!StoryProgressionSystem.Enabled(s)&&C.M(content,"campaign").Count>0&&(task=="repair"||task=="cook"||task=="expedition")){int minute=D.I(s,"minute");if(minute<480||minute>=1200||minute+duration>1200)return "Это дневное поручение. До ночи нужно успеть закончить работу.";}
            // Validate the replacement before interrupting the previous rest or watch.
            if(previous!=null)C.L(s,"tasks").Remove(previous);
            if(task=="watch")C.M(s,"flags")["player_watch"]=false;
            Spend(s,cost);int now=C.Now(s);
            var assignment=C.Obj("id",id+"_"+task+"_"+now,"npc",id,"entity_id",id,"character_id",D.S(npc,"character_id",id),"task",task,"start_at",now,"finish_at",now+duration,"midpoint",now+baseDuration/2,"target",target,"complication",false,"skill",competence);C.L(s,"tasks").Add(assignment);
            if(room!="")assignment["room"]=room;
            if(task=="expedition")ReturningSystem.MarkDeparture(s,id,assignment);
            npc["current_task"]=task;npc["location"]=task=="expedition"?"pharmacy":room!=""?room:D.S(descriptor,"location","hub");if(task=="expedition")npc["status"]="away";
            JournalSystem.Note(s,D.S(npc,"name")+": "+Names[task]+" начато.");return "";
        }
        internal static string Cancel(Dictionary<string,object> s,string id)
        {
            var npc=ModernizationSystem.Entity(s,id);var task=C.L(s,"tasks").Select(D.Map).FirstOrDefault(t=>D.S(t,"npc")==id);
            if(D.S(npc,"status")!="resident"||task==null)return "У этого человека нет доступного поручения для отмены.";
            if(!new[]{"rest","watch"}.Contains(D.S(task,"task")))return "Сейчас можно отменить только отдых или дежурство. Остальные работы нужно закончить.";
            C.L(s,"tasks").Remove(task);npc["current_task"]="";npc["location"]="hub";npc["room_slot"]="";
            JournalSystem.Note(s,D.S(npc,"name")+": "+Names[D.S(task,"task")]+" отменено.");return "";
        }
        internal static void Repair(Dictionary<string,object> s,double amount=48)
        {
            C.Add(s,"generator",amount);var f=C.M(s,"flags");f["generator_repaired"]=true;f["generator_failed"]=false;
            string note=D.F(C.M(s,"resources"),"fuel")<=0?"Генератор обслужен, но бак пуст. Добавьте топливо; насос и передатчик пока без питания."
                :!FirstDaysSystem.GeneratorRunning(s)?"Генератор обслужен. Для подачи питания ещё нужен первый ручной запуск."
                :D.F(s,"generator")<=10?"Генератор обслужен, но его состояние ещё недостаточно для работы. Насос и передатчик пока без питания."
                :!MainBreakerSystem.Connected(s)?"Генератор стабилизирован. Общий рубильник дома отключён; насос и передатчик пока без питания."
                :"Генератор стабилизирован. Насос и передатчик снова работают.";
            JournalSystem.Note(s,note);
        }
        internal static void Finish(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var tasks=C.L(s,"tasks");for(int i=tasks.Count-1;i>=0;i--)
            {
                var task=D.Map(tasks[i]);string id=D.S(task,"npc"),kind=D.S(task,"task");var npc=ModernizationSystem.Entity(s,id);
                if(D.S(npc,"status")=="dead"||(kind=="treat"&&!C.IsResident(ModernizationSystem.Entity(s,D.S(task,"target",id)))))
                {
                    npc["current_task"]="";JournalSystem.Note(s,D.S(npc,"name")+": поручение прервано; участник или пациент больше недоступен.");tasks.RemoveAt(i);continue;
                }
                if(C.Now(s)<D.I(task,"finish_at"))continue;
                if(SupplyTripSystem.IsSupplyTrip(task)){SupplyTripSystem.Finish(s,task);tasks.RemoveAt(i);continue;}
                if(kind=="expedition"&&D.S(C.M(s,"pending_event"),"id")=="expedition_warning")continue;
                switch(kind)
                {
                    case "repair":Repair(s,38+D.F(task,"skill")*5);break;
                    case "rest":C.Add(npc,"fatigue",-55);break;
                    case "cook":
                        foreach(var resident in ModernizationSystem.AllEntities(s)){if(C.IsResident(resident)){C.Add(resident,"hunger",-25);C.Add(resident,"trust",3);}}C.M(s,"flags")["warm_meal"]=true;break;
                    case "treat":var patient=ModernizationSystem.Entity(s,D.S(task,"target",id));C.Add(patient,"health",20+D.F(task,"skill")*5+(FirstDaysSystem.PoweredRoute(s,"infirmary")?3:0));if(RoomPlacementSystem.Enabled(content)&&D.S(patient,"status")=="resident")patient["location"]="hub";break;
                    case "expedition":
                        if(ReturningSystem.FinishExpedition(s,content,task))
                        {C.Add(npc,"health",D.B(task,"recalled")?0:D.B(task,"reckless")?-24:-5);C.Add(npc,"fatigue",25);tasks.RemoveAt(i);continue;}
                        npc["status"]="resident";if(!D.B(task,"recalled"))
                        {
                            C.Add(C.M(s,"resources"),"food",4,0,100000);C.Add(C.M(s,"resources"),"medicine",2,0,100000);C.M(s,"flags")["route_known"]=true;
                            JournalSystem.FromContent(s,content,"route_report","За аптечным постом проверен сухой настил. Он выводит к станции; третью опору нужно обходить справа.",D.S(npc,"name"),"fact");
                            C.Add(npc,"health",D.B(task,"reckless")?-24:-5);
                        }break;
                }
                if(kind!="rest"&&kind!="treat")C.Add(npc,"fatigue",kind=="expedition"?25:12);
                npc["current_task"]="";npc["location"]="hub";JournalSystem.Note(s,D.S(npc,"name")+" завершил: "+Names[kind]+".");tasks.RemoveAt(i);
            }
        }
        internal static void Hourly(Dictionary<string,object> s,bool sleeping,Dictionary<string,object> content=null)
        {
            if(StoryProgressionSystem.Enabled(s))return;
            var balance=C.M(C.M(content??C.Obj(),"campaign"),"balance");var f=C.M(s,"flags");var resources=C.M(s,"resources");
            if(FirstDaysSystem.GeneratorRunning(s)){C.Add(s,"generator",D.B(f,"generator_repaired")?-D.F(balance,"generator_decay_repaired",.7):-D.F(balance,"generator_decay_unrepaired",1.6));if(D.F(s,"generator")>0)C.Add(resources,"fuel",-D.F(balance,"fuel_per_hour",.06),0,100000);}
            if(D.F(resources,"fuel")<=0){s["generator"]=0d;f["generator_failed"]=true;}
            C.Add(C.M(s,"player"),"fatigue",sleeping?-8:D.F(balance,"player_fatigue_per_hour",3));if(sleeping)C.Add(s,"sanity",4);else if(D.F(C.M(s,"player"),"fatigue")>70)C.Add(s,"sanity",-3);
            foreach(var task in C.L(s,"tasks").Select(D.Map))if(D.S(task,"task")=="watch")C.Add(ModernizationSystem.Entity(s,D.S(task,"npc")),"fatigue",3);
            if(D.I(s,"minute")==0||D.I(s,"minute")==720)Consume(s,balance);
        }
        static void Consume(Dictionary<string,object> s,Dictionary<string,object> balance)
        {
            var residents=ModernizationSystem.AllEntities(s).Where(C.IsResident).ToList();int count=residents.Count+1;
            string ration=D.S(s,"ration");double factor=(ration=="full"?1:ration=="economy"?.7:.4)*D.F(balance,"food_per_person_meal",1),water=D.F(balance,"water_per_person_meal",.8);var resources=C.M(s,"resources");
            bool missingFood=D.F(resources,"food")<count*factor,missingWater=D.F(resources,"water")<count*water,missing=missingFood||missingWater;var flags=C.M(s,"flags");
            flags["deprivation_cause"]=missingFood?(missingWater?"food_water":"food"):missingWater?"water":"";flags["well_fed"]=!missing&&ration=="full";
            C.Add(resources,"food",-count*factor,0,100000);C.Add(resources,"water",-count*water,0,100000);
            foreach(var npc in residents)
            {
                C.Add(npc,"hunger",missing?15:ration=="minimum"?15:ration=="full"?-8:3);C.Add(npc,"fatigue",missing?10:ration=="minimum"?10:ration=="full"?-5:3);
                if(missing||ration=="minimum"){C.Add(npc,"health",missing?-15:-4);C.Add(npc,"trust",-4);}
                else if(ration=="full"){C.Add(npc,"health",2);C.Add(npc,"trust",1);}
                if(D.F(npc,"health")<=0)npc["status"]="dead";
            }
            if(!missing&&ration=="full"){C.Add(C.M(s,"player"),"health",2);C.Add(C.M(s,"player"),"fatigue",-5);}
            if(missing){C.Add(C.M(s,"player"),"health",-20);JournalSystem.Note(s,"Еды или воды не хватило всем. Слабость усиливается.");}
        }
        internal static void Daily(Dictionary<string,object> s,Dictionary<string,object> content)
        {
            var balance=C.M(C.M(content,"campaign"),"balance");Consume(s,balance);Consume(s,balance);
            double fuelBefore=D.F(C.M(s,"resources"),"fuel");
            bool running=FirstDaysSystem.GeneratorRunning(s)&&D.F(s,"generator")>10&&fuelBefore>0;
            if(running)
            {C.Add(C.M(s,"resources"),"fuel",-.72,0,100000);C.Add(s,"generator",-D.F(balance,"generator_decay_repaired",.7)*24);}
            if(D.F(C.M(s,"resources"),"fuel")<=0){s["generator"]=0d;C.M(s,"flags")["generator_failed"]=true;}
            string spent=(fuelBefore-D.F(C.M(s,"resources"),"fuel")).ToString("0.###",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
            JournalSystem.Note(s,running?"Новый сюжетный день: выдан суточный рацион; работающий генератор израсходовал "+spent+" топлива. Других расходов по времени нет.":"Новый сюжетный день: выдан суточный рацион; остановленный генератор не расходовал топливо. Других расходов по времени нет.");
        }
    }
}
