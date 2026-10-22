using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        void OpenTesterLatestClock()
        {
            Model.Changed-=Refresh;
            try
            {
                Model.NewGame();
                Model.State["day"]=14;Model.State["minute"]=1260;
                Model.CampaignStatus();TimeCycleSystem.Begin(Model.State,Model.Content);
                var flags=Map(Get(Model.State,"flags"));
                flags["cycle_phase"]="night";
                flags["opening_complete"]=true;flags["opening_prologue_finished"]=true;
                foreach(string flag in new[]{"guide_read_rest","guide_read_watch","guide_read_radio","guide_read_window","opening_vera","generator_started","first_night_generator_failed","opening_radio","opening_sky","opening_ration","opening_prepared","opening_neighbor_greeted"})flags[flag]=true;
                Model.State["generator"]=90d;
                // Preserve the authored catalog; only arrivals before this quiet
                // night are marked seen, as in the direct record-player scene.
                int now=(Int(Model.State,"day")-1)*1440+Int(Model.State,"minute");
                foreach(var entry in List(Get(Model.Content,"events")).Select(Map))
                    if(entry.ContainsKey("day")&&entry.ContainsKey("minute")&&(Int(entry,"day")-1)*1440+Int(entry,"minute")<now)
                        flags["event_"+Str(entry,"id")]=true;
            }
            finally{Model.Changed+=Refresh;}
            BeginGame();ReturnToCorridor();OpenRoom("bedroom");
            var target=roomStage?.ObjectTarget("Будильник");
            if(target==null||target.Activate==null)throw new InvalidOperationException("В спальне нет действующего будильника.");
            target.Click();
            if(activeAlarmClock==null||modalKind!="alarm_clock")throw new InvalidOperationException("Настоящий будильник не открылся.");
        }

        IEnumerator TesterCaptureLatestClock()
        {
            testerCaptureContext="latest/alarm-clock-physical-preparation";
            string events=Json.Stringify(Get(TesterContent,"events"));
            LaunchTesterScenario("latest","alarm_clock");testerCaptureScenarios++;
            if(!TesterCapturePanel("alarm_clock")||!TesterCaptureCheck(activeAlarmClock!=null,"Latest alarm clock opens the original bedroom clock without progression"))yield break;
            yield return ClockSettle();var actor=activeAlarmClock;var model=Model;
            var state=Model.AlarmClockSnapshot();
            if(!TesterCaptureCheck(actor.IsSettled&&actor.InspectionLight.enabled&&Model.TimeCycleEnabled&&Model.Phase()=="Ночь"&&Bool(state,"enabled")&&Float(state,"wind")==0&&Float(state,"setting")==.25f&&Float(state,"lever")==0&&!Bool(state,"tested")&&!Bool(state,"armed"),"Direct clock begins untouched during the real quiet night with ordinary sleep available at the bed"))yield break;
            TesterCaptureCheck(events==Json.Stringify(Get(Model.Content,"events")),"Clock fixture retains the complete authored event catalog");
            int day=Int(Model.State,"day"),minute=Int(Model.State,"minute");double energy=Model.Energy;
            string stock=Json.Stringify(Get(Model.State,"resources"));
            yield return TesterCaptureFrame("latest_clock_front");
            string untouched=Json.Stringify(Model.AlarmClockSnapshot());
            TesterCaptureCheck(!ClockPointerMove("wind",.3f)&&untouched==Json.Stringify(Model.AlarmClockSnapshot()),"Front body blocks the real rear winding grip");
            if(!TesterCaptureCheck(ClockPointerMove("turn",1),"Actual clock body rotates to reveal rear controls"))yield break;
            yield return ClockSettle();yield return TesterCaptureFrame("latest_clock_back");

            // A partially wound real pointer gesture remains held across feedback.
            var input=ClockInput("wind");var pointer=ClockPointer(input);
            if(!TesterCaptureCheck(input!=null&&pointer!=null,"Rear wing grip has a real unoccluded pointer target"))yield break;
            int commits=0;float committed=-1;var original=input.Commit;
            input.Commit=value=>{commits++;committed=value;original?.Invoke(value);};
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
            Vector2 origin=pointer.position;
            Vector2 center=input.Eye.WorldToScreenPoint(input.Target.position),radial=origin-center;float angle=Mathf.Atan2(radial.y,radial.x),radius=Mathf.Max(28,radial.magnitude);
            pointer.position=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);
            for(int step=1;step<=40;step++)
            {
                float a=angle-.37f*4*Mathf.PI*step/40;pointer.position=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);
            }
            yield return ClockSettle();
            if(!TesterCaptureCheck(input.PointerActivated&&Math.Abs(input.Value-.37f)<.001f&&commits==0&&Float(Model.AlarmClockSnapshot(),"wind")==0,"Held clockwise orbit previews partial winding without committing"))yield break;
            var pose=input.Target.localToWorldMatrix;float turn=actor.Turn;
            yield return TesterCaptureLatestFeedback("alarm_clock",()=>{
                input.OnPointerUp(pointer);
                TesterCaptureCheck(commits==0&&Math.Abs(input.Value-.37f)<.001f&&input.Target.localToWorldMatrix==pose&&actor.Turn==turn&&ReferenceEquals(activeAlarmClock,actor)&&ReferenceEquals(Model,model),"F2 freezes the same partly wound clock and held gesture when the mouse releases");
            });
            yield return null;yield return null;yield return ClockSettle();
            if(!TesterCaptureCheck(commits==1&&Math.Abs(committed-.37f)<.001f&&Math.Abs(Float(Model.AlarmClockSnapshot(),"wind")-.37f)<.001f,"Resume finishes the preserved partial winding exactly once"))yield break;
            input.Commit=original;
            if(!TesterCaptureCheck(ClockPointerMove("wind",.63f),"Remaining physical key turn completes the original two clockwise turns"))yield break;
            yield return ClockSettle();
            if(!TesterCaptureCheck(ClockPointerMove("setting",5f/12f),"Actual rear setting wheel selects eight"))yield break;
            yield return ClockSettle();
            TesterCaptureCheck(Float(Model.AlarmClockSnapshot(),"wind")==1&&Math.Abs(Float(Model.AlarmClockSnapshot(),"setting")-2f/3f)<.00001f&&actor.Part("WindingKey").localRotation==Quaternion.identity,"Spring is wound, alarm hand snaps to eight and folding stand remains still");
            yield return TesterCaptureFrame("latest_clock_wound");
            if(!TesterCaptureCheck(ClockPointerMove("turn",-1),"Actual body returns to its front face"))yield break;
            yield return ClockSettle();
            if(!TesterCaptureCheck(ClockPointerMove("lever",1),"Actual top hook releases the manual bell"))yield break;
            float deadline=Time.realtimeSinceStartup+4;
            while(actor.ActualLever<.995f&&Time.realtimeSinceStartup<deadline)yield return null;
            yield return null;
            var audio=alarmRingAudio;
            if(!TesterCaptureCheck(actor.ActualLever>=.995f&&audio!=null&&audio.clip!=null&&audio.isPlaying&&audio.volume>0&&Bool(Model.AlarmClockSnapshot(),"ringing"),"Actual released hook starts audible bell on its original AudioSource"))yield break;
            var hammer=actor.Hammer.localToWorldMatrix;var hook=actor.Part("lever").localToWorldMatrix;var clip=audio.clip;int samples=audio.timeSamples;
            float progress=Float(Model.AlarmClockSnapshot(),"progress");
            yield return TesterCaptureLatestFeedback("alarm_clock",()=>{
                TesterCaptureCheck(ReferenceEquals(activeAlarmClock,actor)&&ReferenceEquals(Model,model)&&actor.Hammer.localToWorldMatrix==hammer&&actor.Part("lever").localToWorldMatrix==hook&&Float(Model.AlarmClockSnapshot(),"progress")==progress,"Ringing feedback freezes the actual hammer, hook and elapsed bell test on the same clock/model");
                TesterCaptureCheck(ReferenceEquals(alarmRingAudio,audio)&&audio.clip==clip&&AudioListener.pause&&Math.Abs(audio.timeSamples-samples)<=Math.Max(2048,clip.frequency*.08f),"Ringing feedback preserves and pauses the original bell audio playback position");
            });
            deadline=Time.realtimeSinceStartup+4;
            while(!Bool(Model.AlarmClockSnapshot(),"tested")&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!TesterCaptureCheck(Bool(Model.AlarmClockSnapshot(),"tested")&&audio.isPlaying&&ReferenceEquals(alarmRingAudio,audio)&&audio.clip==clip&&ClockPointerMove("lever",-1),"Same ringing clock resumes its actual elapsed test and original hook arms the morning"))yield break;
            yield return ClockSettle();state=Model.AlarmClockSnapshot();int due=Int(state,"due_at");
            if(!TesterCaptureCheck(Bool(state,"ready")&&due==AlarmClockSystem.NextMorning(Model.State)&&due%1440==480&&actor.CheckClearances(),"Prepared original mechanism retains safe clearances and next 08:00 deadline"))yield break;
            yield return TesterCaptureFrame("latest_clock_ready");
            yield return TesterCaptureLatestFeedback("alarm_clock");
            TesterCaptureCheck(ReferenceEquals(activeAlarmClock,actor)&&ReferenceEquals(Model,model)&&Bool(Model.AlarmClockSnapshot(),"ready")&&Int(Model.AlarmClockSnapshot(),"due_at")==due&&Int(Model.State,"day")==day&&Int(Model.State,"minute")==minute&&Model.Energy==energy&&Json.Stringify(Get(Model.State,"resources"))==stock,"Ready feedback preserves same clock, armed original deadline and zero extra time, energy or resource costs");
            TesterCaptureCheck(events==Json.Stringify(Get(Model.Content,"events")),"Complete clock QA retains authored story content");
            testerCaptureCounts["latest_alarm_clock"]=1;
        }
    }
}
