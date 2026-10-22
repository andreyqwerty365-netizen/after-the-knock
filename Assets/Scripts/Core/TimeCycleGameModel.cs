using System.Collections.Generic;
namespace AfterTheKnock
{
    public sealed partial class GameModel
    {
        int performDepth;string rootAction;bool phaseTransition;
        public bool TimeCycleEnabled=>TimeCycleSystem.Enabled(State);
        public double Energy=>D.F(C.M(State,"flags"),"energy",10);
        public double EnergyLimit=>D.F(C.M(State,"flags"),"energy_limit",10);
        public bool PlayerWatch=>TaskSystem.PlayerWatch(State);
        public ActionResult Perform(string action,Dictionary<string,object> payload=null)
        {
            payload=payload??C.Obj();bool outer=performDepth==0;if(outer)rootAction=action;
            if(outer){var progression=PerformStoryProgression(action,payload);if(progression!=null)return progression;}
            if(State.Count>0&&TimeCycleEnabled)
            {
                string problem=TimeCycleSystem.Problem(State,action,payload);if(problem!="")return Error(problem);
                if(D.S(State,"ending")!="")return Error("История завершена. Можно начать новое прохождение.");
                if(!StoryProgressionEnabled&&action=="music"&&TimeCycleSystem.Remaining(State)<ActionDuration(action))return Error("На отдых под пластинку в этой смене уже нет времени. Вернусь к ней после перехода в следующую фазу.");
            }
            bool bill=outer&&action!="interaction_finish"||performDepth==1&&rootAction=="interaction_finish";
            bool physicalInput=action.StartsWith("story_hatch_",System.StringComparison.Ordinal)||action.StartsWith("story_pump_",System.StringComparison.Ordinal)||action.StartsWith("story_water_",System.StringComparison.Ordinal)||action.StartsWith("story_bolt_",System.StringComparison.Ordinal)||action.StartsWith("story_prayer_",System.StringComparison.Ordinal)||action.StartsWith("story_neighbor_",System.StringComparison.Ordinal)||action.StartsWith("story_rats_",System.StringComparison.Ordinal)||action.StartsWith("story_mirror_",System.StringComparison.Ordinal)||action.StartsWith("story_temperature_",System.StringComparison.Ordinal)||action=="thermometer"&&StoryTemperatureSystem.Enabled(State)||action.StartsWith("story_record_",System.StringComparison.Ordinal)||action.StartsWith("story_alarm_",System.StringComparison.Ordinal)||action.StartsWith("story_radio_",System.StringComparison.Ordinal)||action.StartsWith("story_item_",System.StringComparison.Ordinal)||action=="story_map_mark"||action.StartsWith("mainline_work_",System.StringComparison.Ordinal)||action.StartsWith("map_inspection_",System.StringComparison.Ordinal)||action.StartsWith("record_player_",System.StringComparison.Ordinal)||action.StartsWith("fuel_transfer_",System.StringComparison.Ordinal)||action.StartsWith("ration_crate_",System.StringComparison.Ordinal)||action.StartsWith("alarm_clock_",System.StringComparison.Ordinal)||action.StartsWith("medicine_cabinet_",System.StringComparison.Ordinal);
            var priorDialogues=physicalInput||action=="interaction_input"||action=="interaction_tick"?null:SnapshotDialogues();
            double cost=bill?TimeCycleSystem.Cost(State,action,payload):0;performDepth++;ActionResult result;
            try{result=PerformAction(action,payload);}finally{performDepth--;}
            if(result.Ok&&TimeCycleEnabled)
            {if(bill)TimeCycleSystem.Spend(State,action,payload,cost);
                if(outer&&StoryProgressionEnabled&&!physicalInput&&!action.StartsWith("interaction_",System.StringComparison.Ordinal))StoryProgressionSystem.Tick(State,Content);
                if(outer&&!physicalInput&&(!action.StartsWith("interaction_",System.StringComparison.Ordinal)||action=="interaction_finish")){TimeCycleSystem.Tick(State,Content);UnlockEnding();}}
            if(result.Ok)
            {
                bool dialogueChanged=StampChangedDialogues(priorDialogues);
                if(outer&&!physicalInput&&(dialogueChanged||TimeCycleEnabled&&(!action.StartsWith("interaction_",System.StringComparison.Ordinal)||action=="interaction_finish")))
                {AutoSave();Notify();}
            }
            return result;
        }
        Dictionary<string,string> SnapshotDialogues()
        {
            var result=new Dictionary<string,string>();
            foreach(var person in ModernizationSystem.AllEntities(State))
            {string id=D.S(person,"entity_id",D.S(person,"id"));result[id]=Json.Stringify(D.Get(person,"current_dialogue"));}
            return result;
        }
        bool StampChangedDialogues(Dictionary<string,string> prior)
        {
            if(prior==null)return false;bool changed=false;
            foreach(var person in ModernizationSystem.AllEntities(State))
            {
                string id=D.S(person,"entity_id",D.S(person,"id")),before;
                if(C.M(person,"current_dialogue").Count==0||prior.TryGetValue(id,out before)&&before==Json.Stringify(D.Get(person,"current_dialogue")))continue;
                NarrativeSystem.StampCurrentDialogue(State,id);changed=true;
            }
            return changed;
        }
        ActionResult PerformTimeCycle(string action,Dictionary<string,object> p)
        {
            if(!TimeCycleEnabled)return null;var f=C.M(State,"flags");
            if(action=="electric_lights"){f["electric_lights_on"]=D.B(p,"on");return Success(D.B(p,"on")?"Электрический свет включён.":"Электрический свет погашен. Свечи горят, генератор продолжает работать.");}
            if(action=="window_close"||action=="window_open"){f[D.S(p,"view","window")=="window"?"window_closed":"neighbor_closed"]=action=="window_close";return Success(action=="window_close"?"Окно закрыто. Наблюдать можно через стекло.":"Окно открыто. При опасном дожде вода попадёт в дом.");}
            if(action=="dry_room")
            {
                if(!D.B(f,"room_damp")&&D.F(f,"house_condition",100)>=100)return Error("В доме сухо. Сейчас это не нужно.");
                if(!TaskSystem.Affordable(State,C.Obj("materials",1)))return Error("Нужен 1 материал для восстановления повреждённой комнаты.");
                TaskSystem.Spend(State,C.Obj("materials",1));f["room_damp"]=false;f["house_condition"]=System.Math.Min(100,D.F(f,"house_condition",100)+20);
                return Success("Вы убрали воду и восстановили повреждённую раму. Комната сухая; дом снова защищает лучше.");
            }
            if(action!="read_book"&&action!="sleep_until")return null;
            string target=action=="read_book"?"night":D.S(p,"target");int minute=D.I(State,"minute"),remaining=target=="night"?System.Math.Max(0,1200-minute):target=="morning"?(minute<480?480-minute:1920-minute):(minute<980?980-minute:2420-minute);
            phaseTransition=true;string previous=TimeCycleSystem.Phase(State);
            try{Advance(target=="night"&&remaining==0?1:remaining,target!="night",target!="night");}finally{phaseTransition=false;}
            int after=D.I(State,"minute");bool reached=target=="night"?after>=1200:target=="morning"?after==480:after==980;
            if(reached){f=C.M(State,"flags");f["cycle_phase"]=target;if(target=="night")OpeningSystem.FirstNightFailure(State);if(target=="morning")TimeCycleSystem.Morning(State);if(target=="evening")TimeCycleSystem.Forecast(State,Content);if(target!="night")C.Add(C.M(State,"player"),"fatigue",-40);}
            else if(target=="night")C.M(State,"flags")["cycle_phase"]=previous;
            TimeCycleSystem.Tick(State,Content);string alarmResult=StoryAlarmSystem.AfterTransition(State,target,reached);if(target=="night"&&reached){string pumpResult=D.I(State,"day")==1?StoryPumpSystem.Outcome(State):"";if(pumpResult!="")alarmResult+=(alarmResult==""?"":"\n\n")+pumpResult;string waterResult=D.I(State,"day")==1?StoryWaterSystem.Outcome(State):"";if(waterResult!="")alarmResult+=(alarmResult==""?"":"\n\n")+waterResult;string hatchResult=StoryHatchSystem.AfterNight(State);if(hatchResult!="")alarmResult+=(alarmResult==""?"":"\n\n")+hatchResult;string boltResult=StoryBoltSystem.AfterNight(State);if(boltResult!="")alarmResult+=(alarmResult==""?"":"\n\n")+boltResult;string prayerResult=StoryPrayerSystem.AfterNight(State);if(prayerResult!="")alarmResult+=(alarmResult==""?"":"\n\n")+prayerResult;string temperatureResult=StoryTemperatureSystem.AfterNight(State);if(temperatureResult!="")alarmResult+=(alarmResult==""?"":"\n\n")+temperatureResult;}return Success((reached?(target=="night"?"Страницы перелистнуты. Началась ночная смена.":target=="morning"?"Утро. Пора проверить последствия ночи.":"Вы проснулись вечером. Дом ждёт подготовки к ночи."):"Отдых прерван. Сначала разберитесь с происходящим.")+(alarmResult==""?"":"\n\n"+alarmResult));
        }
    }
}
