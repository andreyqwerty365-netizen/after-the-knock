using System;
using System.Collections.Generic;
using System.Linq;

namespace AfterTheKnock
{
    internal static class ExteriorSystem
    {
        internal static void Initialize(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            if(!state.ContainsKey("exterior"))state["exterior"]=C.Obj("garden_stage",D.S(Current(state,content,"garden"),"id","garden_quiet"),"neighbor_stage",D.S(Current(state,content,"neighbor"),"id","neighbor_lamp"),"neighbor_signaled",false,"outcome_applied",false,"last_signal_at",0);
            if(!state.ContainsKey("visitor_questions"))
            {
                var ledger=C.Obj();foreach(string id in SaveStore.Npcs)ledger[id]=C.Obj("asked",new List<object>(),"last_question","","last_answer","");state["visitor_questions"]=ledger;
            }
        }
        static Dictionary<string,object> Current(Dictionary<string,object> state,Dictionary<string,object> content,string group)
        {
            return C.L(C.M(content,"exterior"),group).Select(D.Map).Where(x=>(D.I(x,"day",1)-1)*1440+D.I(x,"minute",480)<=C.Now(state)).OrderBy(x=>(D.I(x,"day",1)-1)*1440+D.I(x,"minute",480)).LastOrDefault()??C.Obj();
        }
        internal static void Tick(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            Initialize(state,content);var exterior=C.M(state,"exterior");var garden=Current(state,content,"garden");var neighbor=Current(state,content,"neighbor");
            exterior["garden_stage"]=D.S(garden,"id","garden_quiet");exterior["neighbor_stage"]=D.S(neighbor,"id","neighbor_lamp");
            if(D.S(neighbor,"id")!="neighbor_outcome"||D.B(exterior,"outcome_applied"))return;
            exterior["outcome_applied"]=true;bool answered=D.B(exterior,"neighbor_signaled");var outcome=C.M(C.M(C.M(content,"exterior"),"signal"),answered?"safe":"burned");
            foreach(var pair in C.M(outcome,"resources"))C.Add(C.M(state,"resources"),pair.Key,Convert.ToDouble(pair.Value),0,100000);
            if(outcome.ContainsKey("sanity"))C.Add(state,"sanity",D.F(outcome,"sanity"));
            C.M(state,"flags")[answered?"neighbor_safe":"neighbor_burned"]=true;
            JournalSystem.Note(state,answered?"На ступени нашли две закрытые фляги. Соседний дом перестал дымить после вашего ответа.":"Соседний дом больше не подаёт сигнала. По ту сторону ограды слышно, как оседает крыша.");
        }
        internal static Dictionary<string,object> Snapshot(Dictionary<string,object> state,Dictionary<string,object> content,string viewId)
        {
            if(state.Count==0||!new[]{"door","window","neighbor"}.Contains(viewId))return C.Obj();
            int minute=D.I(state,"minute");bool night=C.M(content,"campaign").Count>0?minute<420||minute>=1200:minute<480||minute>=1080;string visitor=D.S(state,"visitor");var weather=C.M(state,"weather");
            if(viewId=="door")
            {
                var ledger=C.M(C.M(state,"visitor_questions"),visitor);string description=visitor==""?"За входной дверью пустое крыльцо. На мокрых ступенях темнеют следы. Обратного следа не видно.":D.S(C.Npc(state,visitor),"door_text","На крыльце стоит человек и ждёт ответа.");
                if(visitor!=""&&D.S(ledger,"last_answer")==""){string lead=D.S(NarrativeSystem.Profile(state,content,visitor),"door_lead");if(lead!="")description+="\n\n"+lead;}
                if(night&&visitor=="")description="Через глазок ступени видны в узком пятне холодного света. "+description;
                return C.Obj("view_id",viewId,"art","Art/Exterior/porch","title",visitor==""?"Входной глазок":"На крыльце — "+NarrativeSystem.VisitorName(state,visitor),"description",description,"event_id",visitor==""?"porch_empty":"visitor_"+visitor,"portrait_id",visitor,"mood",visitor=="stranger"||visitor=="mark"||D.S(ledger,"last_question")=="companion"?"alert":"neutral","night",night,"last_answer",D.S(ledger,"last_answer"),"last_question",D.S(ledger,"last_question"));
            }
            var entry=Current(state,content,viewId=="window"?"garden":"neighbor");string eventId=D.S(entry,"id",viewId=="window"?"garden_quiet":"neighbor_lamp");
            if(OpeningSystem.Active(state)&&D.I(state,"day")==1)
            {
                entry=C.L(C.M(content,"exterior"),viewId=="window"?"garden":"neighbor").Select(D.Map).FirstOrDefault(e=>D.S(e,"id")== (viewId=="window"?"garden_quiet":"neighbor_lamp"))??entry;
                eventId=D.S(entry,"id",eventId);
            }
            if(viewId=="neighbor"&&eventId=="neighbor_outcome")
            {
                bool answered=D.B(C.M(state,"exterior"),"neighbor_signaled");entry=C.M(C.M(C.M(content,"exterior"),"signal"),answered?"safe":"burned");eventId=answered?"neighbor_safe":"neighbor_burned";
            }
            string text=night?D.S(entry,"night_description",D.S(entry,"description")):D.S(entry,"description");
            if(OpeningSystem.Active(state)&&D.I(state,"day")==1)
                text=viewId=="window"?"За стеклом пустые грядки и мокрая дорожка. Туман держится в низине; верх забора уже виден. Это совпадает со сводкой, но не доказывает, что можно выходить. Штора позволяет наблюдать изнутри, не открывая окно.":D.B(C.M(state,"flags"),"opening_neighbor_greeted")?"Лампа в соседнем окне ответила на ваш знак и снова горит ровно. Там заметили людей в усадьбе. Вера оставила рядом переносную лампу: будущие просьбы будут видны отсюда.":"В доме за оградой горит одна лампа. Свет ровный: пока никто не просит ответа. Когда появятся повторяющиеся вспышки, можно будет ответить лампой у окна.";
            if(viewId=="window"&&D.S(weather,"id")=="acid_rain")text+=" По стеклу ползут красные капли; под водостоком поднимается пар.";
            if(TimeCycleSystem.Enabled(state))
            {
                var flags=C.M(state,"flags");
                if(D.B(flags,"cycle_rain_forecast")&&D.S(weather,"id")!="acid_rain")text+=" К дому подходит красная полоса осадков. Под первыми каплями дорожка шипит. Открытое окно нельзя оставлять так на ночь.";
                if(viewId=="window"&&D.B(flags,"bandits_outside"))text+=" За оградой двое с оружием. Они прячутся и смотрят на освещённые окна. Лучше погасить электрический свет до ночи.";
                text+=D.B(flags,viewId=="window"?"window_closed":"neighbor_closed")?" Оконная створка закрыта.":" Оконная створка открыта.";
            }
            return C.Obj("view_id",viewId,"art","Art/Exterior/"+D.S(entry,"art",viewId=="window"?"garden":"neighbor"),"title",D.S(entry,"title",viewId=="window"?"Сад за стеклом":"Соседний дом"),"description",text,"event_id",eventId,"portrait_id","","mood",D.S(entry,"mood",eventId=="neighbor_safe"?"neutral":"alert"),"night",night);
        }
        internal static void Observe(Dictionary<string,object> state,Dictionary<string,object> content,string viewId)
        {
            var snapshot=Snapshot(state,content,viewId);if(snapshot.Count==0)return;string id="exterior_"+viewId+"_"+D.S(snapshot,"event_id");
            JournalSystem.Add(state,id,"observation",viewId=="door"?"Входной глазок":viewId=="window"?"Окно в сад":"Окно к соседнему дому",D.S(snapshot,"description"),viewId=="neighbor"?"signal_house":"garden",D.S(snapshot,"event_id"));
            if(viewId=="window"&&D.S(snapshot,"event_id")=="garden_watcher")C.M(state,"flags")["garden_watcher_seen"]=true;
            if(viewId=="neighbor"&&D.S(snapshot,"event_id")=="neighbor_request")C.M(state,"flags")["neighbor_signal_seen"]=true;
        }
        internal static string SignalProblem(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            var exterior=C.M(state,"exterior");if(D.B(exterior,"neighbor_signaled"))return "Вы уже ответили на этот сигнал. Теперь остаётся наблюдать.";
            string id=D.S(Current(state,content,"neighbor"),"id");if(id!="neighbor_request"&&id!="neighbor_smoke")return "Сейчас из соседнего дома не просят ответа.";
            string storyProblem=StoryNeighborSystem.SignalProblem(state,content);if(storyProblem!="")return storyProblem;
            double cost=D.F(C.M(C.M(content,"exterior"),"signal"),"fuel_cost",1);if(!TaskSystem.Affordable(state,C.Obj("fuel",cost)))return StoryNeighborSystem.Enabled(state)?"Для ответа светом не хватает топлива.":"Для переносной лампы нужна канистра топлива.";return "";
        }
        internal static string Signal(Dictionary<string,object> state,Dictionary<string,object> content)
        {
            var config=C.M(C.M(content,"exterior"),"signal");TaskSystem.Spend(state,C.Obj("fuel",D.F(config,"fuel_cost",1)));
            var exterior=C.M(state,"exterior");exterior["neighbor_signaled"]=true;exterior["last_signal_at"]=C.Now(state);C.M(state,"flags")["neighbor_signal_answered"]=true;
            string answer=StoryNeighborSystem.Enabled(state)?StoryNeighborSystem.ResponseText():D.S(config,"answer","Вы отвечаете соседнему окну тремя короткими вспышками.");JournalSystem.Add(state,"neighbor_answered","observation","Окно к соседнему дому",answer,"signal_house","answered");JournalSystem.Note(state,answer);return answer;
        }
    }
}
