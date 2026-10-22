using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        int TesterRecordMusicNotes()=>List(Get(Model.State,"log")).Count(note=>Convert.ToString(note).Contains("Старая пластинка скрыла шум дождя на несколько минут."));
        IEnumerator TesterCaptureLatestRecord()
        {
            testerCaptureContext="latest/record-player-physical-playback";
            string events=Json.Stringify(Get(TesterContent,"events"));
            LaunchTesterScenario("latest","record_player");testerCaptureScenarios++;
            if(!TesterCapturePanel("record_player")||!TesterCaptureCheck(activeRecordPlayer!=null,"Latest record fixture opens the actual physical player"))yield break;
            yield return RecordSettle();var actor=activeRecordPlayer;var state=Model.RecordPlayerSnapshot();
            if(!TesterCaptureCheck(actor.IsSettled&&Bool(state,"enabled")&&Bool(state,"has_power")&&FirstDaysSystem.PowerOn(Model.State)&&Float(state,"disc")==0&&Float(state,"power")==0&&Float(state,"arm")==0&&Float(state,"needle")==0&&Math.Abs(Float(state,"volume")-.65f)<.001f&&!Bool(state,"charged")&&!Bool(state,"playing"),"Latest record begins empty, motor off, arm parked and cue up with actual house power"))yield break;
            TesterCaptureCheck(events==Json.Stringify(Get(Model.Content,"events"))&&List(Get(Model.Content,"events")).Count>0,"Record fixture retains the ordinary authored events");
            TesterCaptureCheck(actor.CheckClearances()&&actor.CheckEnvironmentClearance(),"Imported arm vertices, real spindle hole, lifted record path and table have measured clearance");
            int minute=Int(Model.State,"minute"),notes=TesterRecordMusicNotes();double sanity=Float(Model.State,"sanity"),energy=Model.Energy;
            string stock=Json.Stringify(Map(Get(Model.State,"resources")));
            yield return TesterCaptureFrame("latest_record_empty");
            TesterCaptureCheck(!RecordPointerMove("needle",1),"Empty platter rejects the actual cue-drop gesture");
            if(!TesterCaptureCheck(RecordPointerPlace(true),"Real hand drag installs the vinyl record on the existing spindle"))yield break;
            yield return RecordSettle();
            if(!TesterCaptureCheck(actor.IsSettled&&Float(Model.RecordPlayerSnapshot(),"disc")==1&&Vector3.Distance(actor.Part("disc").localPosition,actor.SeatPosition)<.001f,"Installed record settles with its actual hole centred on the spindle"))yield break;
            yield return TesterCaptureFrame("latest_record_disc");
            if(!TesterCaptureCheck(RecordPointerMove("power",1),"Real clockwise motor knob starts the platter"))yield break;
            yield return RecordSettle();
            if(!TesterCaptureCheck(actor.IsSettled&&Float(Model.RecordPlayerSnapshot(),"power")>.99f,"Motor reaches its physical running speed before the arm gesture"))yield break;

            // Hold the real arm drag across F2. A mouse release during feedback must not
            // commit until the existing ResumeTesterInput/LateUpdate path returns it.
            var input=RecordInput("arm");var pointer=RecordPointer(input);
            if(!TesterCaptureCheck(input!=null&&pointer!=null,"Raised headshell has a visible actual pointer target before F2"))yield break;
            int commits=0;float committedValue=-1;var originalCommit=input.Commit;
            input.Commit=value=>{commits++;committedValue=value;originalCommit?.Invoke(value);};
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
            Vector2 origin=pointer.position;var parkedRotation=input.Target.rotation;
            for(int step=1;step<=16;step++)
            {
                pointer.position=origin+Vector2.right*.42f*Mathf.Max(80,Screen.height*.18f)*step/16f;
                ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);
            }
            float deadline=Time.unscaledTime+3;
            while(Quaternion.Angle(input.Target.rotation,parkedRotation)<1&&Time.unscaledTime<deadline)yield return null;
            if(!TesterCaptureCheck(input.PointerActivated&&Math.Abs(input.Value-.42f)<.02f&&commits==0&&Float(Model.RecordPlayerSnapshot(),"arm")==0&&Quaternion.Angle(input.Target.rotation,parkedRotation)>1,"Held drag previews an actual partial raised arm without committing model or music"))yield break;
            var armPosition=input.Target.position;var armRotation=input.Target.rotation;
            var discPosition=actor.Part("disc").position;var discRotation=actor.Part("disc").rotation;
            yield return TesterCaptureLatestFeedback("record_player",()=>{
                input.OnPointerUp(pointer);
                TesterCaptureCheck(commits==0&&Float(Model.RecordPlayerSnapshot(),"arm")==0&&Math.Abs(input.Value-.42f)<.02f&&input.Target.position==armPosition&&Quaternion.Angle(input.Target.rotation,armRotation)<.001f,"F2 keeps the same partial arm preview when the mouse is released during feedback");
                TesterCaptureCheck(ReferenceEquals(activeRecordPlayer,actor)&&actor.Part("disc").position==discPosition&&Quaternion.Angle(actor.Part("disc").rotation,discRotation)<.001f&&!Bool(Model.RecordPlayerSnapshot(),"charged"),"Partial-arm feedback freezes the same platter and actor without starting music");
            });
            yield return null;yield return null;yield return RecordSettle();
            if(!TesterCaptureCheck(commits==1&&Math.Abs(committedValue-.42f)<.02f&&Math.Abs(Float(Model.RecordPlayerSnapshot(),"arm")-.42f)<.02f&&actor.IsSettled,"ResumeTesterInput finishes the held partial arm exactly once after feedback returns"))yield break;
            yield return new WaitForSecondsRealtime(.15f);
            TesterCaptureCheck(commits==1,"The resumed arm cannot duplicate its commit on a later frame");
            input.Commit=originalCommit;
            if(!TesterCaptureCheck(RecordPointerMove("arm",1),"Real raised-arm drag completes the sweep over the vinyl"))yield break;
            yield return RecordSettle();
            TesterCaptureCheck(actor.IsSettled&&Float(Model.RecordPlayerSnapshot(),"arm")>.99f&&Float(Model.RecordPlayerSnapshot(),"needle")==0&&actor.CheckClearances(),"The arm settles above the disc with the cue still raised and safe sweep clearance");
            TesterCaptureCheck(Int(Model.State,"minute")==minute&&Float(Model.State,"sanity")==sanity&&Model.Energy==energy&&Json.Stringify(Map(Get(Model.State,"resources")))==stock&&TesterRecordMusicNotes()==notes,"Installation, motor, partial arm and F2 add no game costs or music effects");
            yield return TesterCaptureFrame("latest_record_arm");

            if(!TesterCaptureCheck(RecordPointerMove("needle",1),"Real separate cue lever lowers the stylus onto the prepared record"))yield break;
            yield return RecordSettle();state=Model.RecordPlayerSnapshot();
            if(!TesterCaptureCheck(actor.IsSettled&&Bool(state,"ready")&&Bool(state,"charged")&&Bool(state,"playing")&&Int(Model.State,"minute")==minute+20&&Math.Abs(Float(Model.State,"sanity")-Math.Min(100,sanity+6))<.001&&TesterRecordMusicNotes()==notes+1,"Needle contact applies the original 20-minute music and capped sanity effect exactly once"))yield break;
            var music=actor.MusicSource;
            if(!TesterCaptureCheck(music!=null&&music.clip!=null&&music.isPlaying&&music.volume>.001f,"The actual supplied record audibly plays from its real AudioSource"))yield break;
            yield return TesterCaptureFrame("latest_record_playing");
            int chargedMinute=Int(Model.State,"minute");double chargedSanity=Float(Model.State,"sanity"),chargedEnergy=Model.Energy;
            string chargedStock=Json.Stringify(Map(Get(Model.State,"resources")));
            discPosition=actor.Part("disc").position;discRotation=actor.Part("disc").rotation;
            armPosition=actor.Part("arm").position;armRotation=actor.Part("arm").rotation;
            var clip=music.clip;int samples=music.timeSamples;float playbackTime=music.time;
            yield return TesterCaptureLatestFeedback("record_player",()=>{
                TesterCaptureCheck(ReferenceEquals(activeRecordPlayer,actor)&&ReferenceEquals(actor.MusicSource,music)&&music.clip==clip&&AudioListener.pause&&Math.Abs(music.timeSamples-samples)<=Math.Max(2048,clip.frequency*.08f),"Playing F2 preserves the same recording and freezes its playback position");
                TesterCaptureCheck(actor.Part("disc").position==discPosition&&Quaternion.Angle(actor.Part("disc").rotation,discRotation)<.001f&&actor.Part("arm").position==armPosition&&Quaternion.Angle(actor.Part("arm").rotation,armRotation)<.001f&&Bool(Model.RecordPlayerSnapshot(),"playing"),"Playing feedback freezes the same rotating disc, seated needle and charged model");
            });
            yield return RecordSettle();
            TesterCaptureCheck(ReferenceEquals(activeRecordPlayer,actor)&&ReferenceEquals(actor.MusicSource,music)&&music.clip==clip&&music.isPlaying&&music.volume>.001f&&(music.time+.08f>=playbackTime||playbackTime>clip.length-.5f&&music.time<.5f)&&Int(Model.State,"minute")==chargedMinute&&Float(Model.State,"sanity")==chargedSanity&&TesterRecordMusicNotes()==notes+1,"Playing F2 resumes the same music position without restarting the disc or applying another effect");
            TesterCaptureCheck(!RecordPointerMove("arm",-1)&&!RecordPointerPlace(false),"A lowered stylus blocks arm sweep and disc removal");
            if(!TesterCaptureCheck(RecordPointerMove("volume",-1)&&!Bool(Model.RecordPlayerSnapshot(),"playing"),"Actual volume knob mutes the charged record"))yield break;
            yield return RecordSettle();
            TesterCaptureCheck(music.volume<.001f,"The mute knob silences the actual record AudioSource");
            if(!TesterCaptureCheck(RecordPointerMove("volume",.65f)&&Bool(Model.RecordPlayerSnapshot(),"playing"),"Actual volume knob resumes the same charged record"))yield break;
            yield return RecordSettle();
            TesterCaptureCheck(music.isPlaying&&music.volume>.001f&&!Model.Perform("music").Ok&&Int(Model.State,"minute")==chargedMinute&&Float(Model.State,"sanity")==chargedSanity&&TesterRecordMusicNotes()==notes+1,"Volume resume is audible and cannot repeat the original music charge or effects");

            if(!TesterCaptureCheck(RecordPointerMove("needle",-1),"Real cue lever lifts the stylus before parking"))yield break;
            yield return RecordSettle();
            TesterCaptureCheck(!Bool(Model.RecordPlayerSnapshot(),"playing")&&music.volume<.001f,"Lifting the cue stops audible contact with the record");
            if(!TesterCaptureCheck(RecordPointerMove("arm",-1),"Real raised arm returns safely to its support"))yield break;
            yield return RecordSettle();
            if(!TesterCaptureCheck(RecordPointerMove("power",-1),"Real reverse motor knob stops the platter"))yield break;
            yield return RecordSettle();
            if(!TesterCaptureCheck(RecordPointerPlace(false),"Real drag returns the stopped record to its tray"))yield break;
            yield return RecordSettle();state=Model.RecordPlayerSnapshot();
            if(!TesterCaptureCheck(actor.IsSettled&&Float(state,"disc")==0&&Float(state,"power")==0&&Float(state,"arm")==0&&Float(state,"needle")==0&&!Bool(state,"charged")&&!Bool(state,"playing")&&Vector3.Distance(actor.Part("disc").localPosition,actor.TrayPosition)<.001f,"Lift, park, stop and removal restore the actual empty player with no lingering playback charge"))yield break;
            yield return TesterCaptureFrame("latest_record_stopped");
            TesterCaptureCheck(actor.CheckClearances()&&actor.CheckEnvironmentClearance()&&Int(Model.State,"minute")==chargedMinute&&Float(Model.State,"sanity")==chargedSanity&&Model.Energy==chargedEnergy&&Json.Stringify(Map(Get(Model.State,"resources")))==chargedStock&&TesterRecordMusicNotes()==notes+1,"All gestures after original music preserve costs and its single log effect with safe geometry");
            TesterCaptureCheck(events==Json.Stringify(Get(Model.Content,"events")),"Full record QA leaves all ordinary authored events intact");
            testerCaptureCounts["latest_record"]=1;
            testerCaptureCounts["latest_record_resume"]=2;
        }
    }
}
