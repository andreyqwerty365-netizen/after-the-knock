using System;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        AlarmClockMechanism alarmClock,activeAlarmClock;
        Text alarmHint,alarmProgress;
        AudioSource alarmRingAudio,alarmTickAudio,alarmWindAudio;
        bool closingAlarm;
        float alarmPreviousClock,alarmDueStarted=-1;
        void OpenAlarmClock()
        {
            if(StoryAlarmSystem.Enabled(Model.State)&&!AlarmClockSystem.Due(Model.State))
            {
                var preparation=Model.Perform("story_alarm_begin",AfterTheKnock.C.Obj("target",StoryAlarmSystem.TargetForPhase(Model.State),"source","alarm_clock"));
                if(!preparation.Ok){Notice(preparation.Message,warm);return;}
            }
            var result=Model.Perform("alarm_clock_enable");if(!result.Ok){Notice(result.Message,warm);return;}
            CloseModal(false);EnsureAlarmAudio();
            if(alarmClock==null)alarmClock=AlarmClockMechanism.Install(World.transform,bodyFont);
            activeAlarmClock=alarmClock;activeAlarmClock.gameObject.SetActive(true);activeAlarmClock.Apply(Model.AlarmClockSnapshot(),Int(Model.State,"minute"),true);activeAlarmClock.InspectionLight.enabled=true;
            FocusId="alarm_clock";modalKind="alarm_clock";modalUI=Layer("Physical alarm clock",.025f);
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;HideRoomForItemInspection();
            World.Eye.transform.position=activeAlarmClock.transform.TransformPoint(new Vector3(.06f,.34f,-.75f));World.Eye.transform.LookAt(activeAlarmClock.transform.TransformPoint(new Vector3(.09f,.16f,0)));World.Eye.fieldOfView=38;
            foreach(string part in new[]{"turn","wind","setting","lever"})
            {
                var image=Image("Clock physical input: "+part,modalUI.transform);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
                var input=image.gameObject.AddComponent<AlarmClockInput>();input.Mechanism=activeAlarmClock;input.Eye=World.Eye;input.Target=activeAlarmClock.Part(part);input.HitShape=activeAlarmClock.ControlShape(part);input.Part=part;
                input.Read=()=>part=="turn"?activeAlarmClock.Turn:Float(Model.AlarmClockSnapshot(),part);input.Begin=()=>AlarmBegin(part);input.Commit=value=>MoveAlarm(part,value);input.WindClick=PlayAlarmWind;
            }
            var panel=Image("Clock instructions",modalUI.transform,InteractionRoundedSprite());panel.type=UnityEngine.UI.Image.Type.Sliced;panel.color=new Color(.025f,.033f,.029f,.94f);
            var rect=panel.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(1,.5f);rect.pivot=new Vector2(1,.5f);rect.sizeDelta=new Vector2(390,700);rect.anchoredPosition=new Vector2(-30,0);
            var body=Node("Clock instruction contents",panel.transform);Fill(body,24,24,24,24);Vertical(body,12);Eyebrow(body,"СПАЛЬНЯ / ВРЕМЯ ПОДЪЁМА");Heading(body,"Механический будильник",30);alarmHint=Paragraph(body,"",19);alarmProgress=Small(body,"",18,sage);
            if(StoryAlarmSystem.Enabled(Model.State))Small(body,"Вера: «Сигнал на "+AlarmTargetTime()+". Проверишь звонок — вернись к кровати и реши, когда лечь».",17,paper);
            Small(body,"Потяните корпус вбок, чтобы развернуть часы. Заднюю головку ведите по кругу: два оборота заводят пружину. Правое колёсико двигает красную стрелку. Верхний рычажок: вправо — звонок, влево — остановка.",17,sage);
            Small(body,"Сигнал на "+AlarmTargetTime()+". Настройка не тратит время и энергию. После неё выберите сон у кровати.",17,sage);
            var close=Node("Leave bedside clock",modalUI.transform);BottomLeft(close,45,30,310,StoryAlarmSystem.Enabled(Model.State)?130:60);Vertical(close,0);Choice(close,"Положить будильник",CloseModal,false,19);
            if(StoryAlarmSystem.Enabled(Model.State))Choice(close,"Вернуться к своей кровати",()=>{CloseModal();OpenManualSleep();},false,19).name="Story alarm return to bed";
            alarmPreviousClock=TesterPresentationPause.Time(this);RefreshAlarmHint();SyncInput();FadeIn(modalUI,.15f);
        }
        bool AlarmBegin(string part)
        {
            var state=Model.AlarmClockSnapshot();string error="";
            if(!activeAlarmClock.IsSettled)error="Дождитесь, пока деталь остановится.";
            else if(part!="turn"&&part!="lever"&&(AlarmClockSystem.Due(Model.State)||Float(state,"lever")>.05f))error="Сначала остановите звонок верхним рычажком.";
            else if(part=="lever"&&Float(state,"lever")<.95f&&!Bool(state,"ringing")&&(Float(state,"wind")<.95f||Mathf.Abs(Float(state,"setting")-Float(state,"target"))>.025f))error="Заведите головку и выставьте красную стрелку на "+AlarmTargetTime()+".";
            if(error.Length>0){if(alarmHint!=null)alarmHint.text=error;return false;}
            RefreshAlarmHint();return true;
        }
        void MoveAlarm(string part,float value)
        {
            if(activeAlarmClock==null)return;
            if(part=="turn"){activeAlarmClock.PreviewPart(part,value);return;}
            var result=Model.Perform("alarm_clock_move",AfterTheKnock.C.Obj("source","alarm_clock","part",part,"value",Math.Round((double)value,6)));
            activeAlarmClock.CancelPreview();activeAlarmClock.Apply(Model.AlarmClockSnapshot(),Int(Model.State,"minute"));RefreshAlarmHint();
            if(!result.Ok&&alarmHint!=null)alarmHint.text=result.Message;
        }
        void EnsureAlarmAudio()
        {
            if(alarmRingAudio!=null)return;
            alarmRingAudio=AlarmSource("Audio/AlarmClock/morning-clock-alarm",true);
            alarmTickAudio=AlarmSource("Audio/Mixkit/clock",true);
            alarmWindAudio=AlarmSource("Audio/AlarmClock/winding-knob",false);
        }
        AudioSource AlarmSource(string path,bool loop)
        {
            var source=gameObject.AddComponent<AudioSource>();source.clip=Resources.Load<AudioClip>(path);source.playOnAwake=false;source.loop=loop;source.spatialBlend=0;return source;
        }
        void PlayAlarmWind()
        {
            EnsureAlarmAudio();alarmWindAudio.volume=AlarmGain*.65f;
            if(alarmWindAudio.clip!=null){alarmWindAudio.Stop();alarmWindAudio.time=.10f;alarmWindAudio.Play();}
        }
        float AlarmGain=>atmosphere==null?.3f:atmosphere.MasterVolume*atmosphere.EffectsVolume*.38f;
        static void ClockAudioPlaying(AudioSource source,bool play)
        {
            if(source==null)return;
            if(!play){if(source.isPlaying)source.Pause();return;}
            if(source.clip!=null&&!source.isPlaying){source.UnPause();if(!source.isPlaying){source.time=.10f;source.Play();}}
        }
        void UpdateAlarmClock()
        {
            if(Model==null)return;
            bool due=AlarmClockSystem.Due(Model.State);
            if(activeAlarmClock==null&&!due&&alarmRingAudio==null)return;
            EnsureAlarmAudio();
            if(TesterPresentationPause.IsPaused(this))return;
            float now=TesterPresentationPause.Time(this),dt=Mathf.Clamp(now-alarmPreviousClock,0,.05f);alarmPreviousClock=now;
            var state=Model.AlarmClockSnapshot();
            if(activeAlarmClock!=null)
            {
                activeAlarmClock.Apply(state,Int(Model.State,"minute"));
                if(!due&&activeAlarmClock.ActualLever>=.995f&&Float(state,"lever")>=.95f&&Float(state,"progress")<1)
                    Model.Perform("alarm_clock_tick",AfterTheKnock.C.Obj("source","alarm_clock","lever",Math.Round((double)activeAlarmClock.ActualLever,6),"dt",Math.Min(.1d,(double)dt)));
                state=Model.AlarmClockSnapshot();RefreshAlarmHint();
            }
            bool audible=playing&&modalKind!="ending"&&modalKind!="finale";
            bool manual=activeAlarmClock!=null&&activeAlarmClock.ActualLever>=.995f&&Float(state,"lever")>=.95f&&Bool(state,"ringing");
            if(due&&audible)
            {
                if(alarmDueStarted<0)alarmDueStarted=now;
                if(now-alarmDueStarted>=5)
                {
                    var stopped=Model.Perform("alarm_clock_dismiss",AfterTheKnock.C.Obj("source","alarm_clock"));
                    if(stopped.Ok){due=false;manual=false;activeAlarmClock?.Apply(Model.AlarmClockSnapshot(),Int(Model.State,"minute"));RefreshAlarmHint();}
                }
            }
            else alarmDueStarted=-1;
            alarmRingAudio.volume=AlarmGain;alarmTickAudio.volume=AlarmGain*.16f;
            ClockAudioPlaying(alarmRingAudio,audible&&(due||manual));ClockAudioPlaying(alarmTickAudio,audible&&activeAlarmClock!=null);
            activeAlarmClock?.SetBell(audible&&(due||manual));
        }
        void RefreshAlarmHint()
        {
            if(alarmHint==null)return;
            var state=Model.AlarmClockSnapshot();bool due=AlarmClockSystem.Due(Model.State);
            string time=AlarmTargetTime();alarmHint.text=due?"Время подъёма — "+time+". Потяните верхний рычажок влево, чтобы остановить сигнал.":Bool(state,"ready")?"Будильник заведён и проверен. Сигнал прозвучит в "+time+".":Float(state,"wind")<.95f?"Поверните будильник за корпус и заведите головку сзади слева.":Mathf.Abs(Float(state,"setting")-Float(state,"target"))>.025f?"Вращайте правое заднее колёсико. Красную стрелку поставьте на "+time+(Int(state,"target_minute")==980?" (04:20 на циферблате).":"."):!Bool(state,"tested")?"Потяните верхний рычажок вправо и дайте звонку прозвучать.":"Проверка пройдена. Потяните рычажок влево, чтобы поставить сигнал на "+time+".";
            float shownSetting=activeAlarmClock!=null?activeAlarmClock.ActualSetting:Float(state,"setting");
            int hour=Mathf.FloorToInt(Mathf.Repeat(shownSetting,1)*12),minute=Mathf.RoundToInt(Mathf.Repeat(shownSetting*12,1)*60);
            if(minute==60){hour=(hour+1)%12;minute=0;}if(hour==0)hour=12;
            alarmProgress.text="Завод: "+Mathf.RoundToInt(Float(state,"wind")*100)+"%  ·  Стрелка: "+hour.ToString("00")+":"+minute.ToString("00")+"\nПроверка звонка: "+Mathf.RoundToInt(Float(state,"progress")*100)+"%";
        }
        string AlarmTargetTime()
        {int minute=Int(Model.AlarmClockSnapshot(),"target_minute",480);return (minute/60).ToString("00")+":"+(minute%60).ToString("00");}
        void CloseAlarmClock()
        {
            if(activeAlarmClock==null||closingAlarm)return;
            closingAlarm=true;
            try
            {
                if(modalUI!=null)foreach(var input in modalUI.GetComponentsInChildren<AlarmClockInput>())input.Finish();
                activeAlarmClock.CancelPreview();activeAlarmClock.SetBell(false);activeAlarmClock.Apply(Model.AlarmClockSnapshot(),Int(Model.State,"minute"),true);activeAlarmClock.InspectionLight.enabled=false;activeAlarmClock.gameObject.SetActive(false);activeAlarmClock=null;alarmHint=alarmProgress=null;
                ClockAudioPlaying(alarmTickAudio,false);if(!AlarmClockSystem.Due(Model.State))ClockAudioPlaying(alarmRingAudio,false);if(alarmWindAudio!=null)alarmWindAudio.Stop();
            }
            finally{closingAlarm=false;}
        }
    }
}
