using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string clockCaptureDirectory;
        AlarmClockInput ClockInput(string part)=>modalUI?.GetComponentsInChildren<AlarmClockInput>().FirstOrDefault(i=>i.Part==part);
        PointerEventData ClockPointer(AlarmClockInput input)
        {
            if(input==null)return null;
            #if UNITY_EDITOR
            if(!Application.isPlaying&&input.GetComponent<UnityEngine.UI.Image>().depth<0)
            {
                // Batch Editor has no rendered overlay frame yet. Render the real canvas
                // once so GraphicRaycaster can use native graphic depth and ordering.
                var canvas=input.GetComponentInParent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=input.Eye;canvas.planeDistance=.3f;Canvas.ForceUpdateCanvases();input.Eye.Render();canvas.renderMode=RenderMode.ScreenSpaceOverlay;Canvas.ForceUpdateCanvases();
            }
            #endif
            Canvas.ForceUpdateCanvases();Physics.SyncTransforms();input.UpdateProjection();var bounds=input.HitShape.bounds;
            for(int y=0;y<23;y++)for(int x=0;x<23;x++)
            {
                Vector3 sample=bounds.center+input.Eye.transform.right*bounds.extents.magnitude*(x-11)*.065f+input.Eye.transform.up*bounds.extents.magnitude*(y-11)*.065f;
                var data=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.Eye.WorldToScreenPoint(sample),button=PointerEventData.InputButton.Left};
                if(!input.IsRaycastLocationValid(data.position,null))continue;
                var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
                if(hits.Count>0&&hits[0].gameObject==input.gameObject)return data;
            }
            var centreData=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=input.Eye.WorldToScreenPoint(bounds.center),button=PointerEventData.InputButton.Left};var centreHits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(centreData,centreHits);
            Debug.Log("ALARM_POINTER_MISS: "+input.Part+" bounds="+bounds+" filter="+input.IsRaycastLocationValid(centreData.position,null)+" depth="+input.GetComponent<UnityEngine.UI.Image>().depth+" hits="+string.Join(",",centreHits.Take(5).Select(hit=>hit.gameObject.name)));return null;
        }
        bool ClockPointerMove(string part,float amount)
        {
            var input=ClockInput(part);var data=ClockPointer(input);if(data==null)return false;
            try
            {
                ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
                ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.beginDragHandler);
                Vector2 origin=data.position;
                Vector2 center=input.Eye.WorldToScreenPoint(input.Target.position),radial=origin-center;
                float angle=Mathf.Atan2(radial.y,radial.x),radius=Mathf.Max(28,radial.magnitude);
                bool circular=part=="wind"||part=="setting";
                if(circular){data.position=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.dragHandler);}
                const int samples=72;
                for(int i=1;i<=samples;i++)
                {
                    float a=angle-amount*(part=="wind"?2:1)*Mathf.PI*2*i/samples;
                    data.position=circular?center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius:origin+Vector2.right*amount*Mathf.Max(80,Screen.height*(part=="turn"?.25f:.14f))*i/samples;
                    ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.dragHandler);
                }
                ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.endDragHandler);return true;
            }
            finally{if(input!=null)ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerUpHandler);}
        }
        bool ClockPointerRadial(string part)
        {
            var input=ClockInput(part);var data=ClockPointer(input);if(data==null)return false;
            ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerDownHandler);if(!input.PointerActivated)return false;
            Vector2 center=input.Eye.WorldToScreenPoint(input.Target.position),radial=data.position-center;
            if(radial.sqrMagnitude<.01f)radial=Vector2.right;
            for(int i=1;i<=24;i++){data.position=center+radial.normalized*(radial.magnitude+i*5);ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.dragHandler);}
            ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.endDragHandler);ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerUpHandler);return true;
        }
        bool ClockCheck(bool ok,string message)
        {
            if(ok)return true;
            Debug.LogError("ALARM_CLOCK_FAILED: "+message);CaptureBasementFrame(Path.Combine(clockCaptureDirectory,"failure.png"));File.WriteAllText(Path.Combine(clockCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",false,"message",message)));Application.Quit(1);return false;
        }
        bool ClockOpenBedroom()
        {
            OpenRoom("bedroom");var target=roomStage?.ObjectTarget("Будильник");
            if(!ClockCheck(target!=null&&target.Activate!=null,"existing bedside clock has real room activation"))return false;
            target.Click();return ClockCheck(activeAlarmClock!=null&&!RoomOverlayActive,"bedroom clock opens visible physical inspection");
        }
        IEnumerator ClockSettle()
        {
            float end=Time.realtimeSinceStartup+6;
            while(activeAlarmClock!=null&&!activeAlarmClock.IsSettled&&Time.realtimeSinceStartup<end)yield return null;
            yield return new WaitForSecondsRealtime(.12f);
        }
        IEnumerator ClockFrame(string name){yield return ClockSettle();CaptureBasementFrame(Path.Combine(clockCaptureDirectory,name+".png"));}
        IEnumerator ClockBodyGrabChecks()
        {
            foreach(string name in new[]{"BellLeft","BellRight"})
            {
                Canvas.ForceUpdateCanvases();Physics.SyncTransforms();foreach(var control in modalUI.GetComponentsInChildren<AlarmClockInput>())control.UpdateProjection();var input=ClockInput("turn");var shape=activeAlarmClock.Part(name).GetComponent<Collider>();var data=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=World.Eye.WorldToScreenPoint(shape.bounds.center),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
                Debug.Log("CLOCK_PLAYER_GRAB: part="+name+" point="+data.position+" depth="+input.GetComponent<UnityEngine.UI.Image>().depth+" filter="+input.IsRaycastLocationValid(data.position,null)+" hits="+string.Join(",",hits.Select(h=>h.gameObject.name)));
                if(!ClockCheck(hits.Count>0&&hits[0].gameObject==input.gameObject,"visible "+name+" grabs clock body on first press"))yield break;
                ExecuteEvents.Execute(hits[0].gameObject,data,ExecuteEvents.pointerDownHandler);if(!ClockCheck(input.PointerActivated,"wide body target accepts first press"))yield break;var origin=data.position;float before=World.Eye.WorldToScreenPoint(input.Target.TransformPoint(new Vector3(0,.12f,-.06f))).x;
                data.position=origin+Vector2.up*50;ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.dragHandler);if(!ClockCheck(Mathf.Abs(input.Value)<.0001f,"vertical clock drag cannot cause horizontal turn"))yield break;
                data.position=origin+Vector2.right*Mathf.Max(80,Screen.height*.25f)*.15f;ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.dragHandler);ExecuteEvents.Execute(input.gameObject,data,ExecuteEvents.pointerUpHandler);yield return ClockSettle();if(!ClockCheck(World.Eye.WorldToScreenPoint(input.Target.TransformPoint(new Vector3(0,.12f,-.06f))).x>before,"visible clock surface follows rightward mouse without inversion"))yield break;
                if(!ClockCheck(ClockPointerMove("turn",-1),"body returns after wide grab regression"))yield break;yield return ClockSettle();
            }
        }
        IEnumerator ClockSettingWrapChecks()
        {
            float previous=activeAlarmClock.Part("setting").localEulerAngles.z;if(!ClockCheck(ClockPointerMove("setting",1.2f),"rear setting wheel accepts clockwise orbit through twelve"))yield break;
            float end=Time.realtimeSinceStartup+6;while(!activeAlarmClock.IsSettled&&Time.realtimeSinceStartup<end)
            {
                yield return null;float next=activeAlarmClock.Part("setting").localEulerAngles.z;if(!ClockCheck(Mathf.DeltaAngle(previous,next)>=-.1f,"released wheel continues original direction across twelve without shortest-arc reversal"))yield break;previous=next;
            }
            if(!ClockCheck(activeAlarmClock.IsSettled&&Mathf.Abs(Float(Model.AlarmClockSnapshot(),"setting")-.45f)<.00001f,"complete setting turns settle at normalized saved angle"))yield break;
            if(!ClockCheck(ClockPointerMove("setting",-.2f),"setting wheel follows counter-clockwise return orbit"))yield break;yield return ClockSettle();ClockCheck(Mathf.Abs(Float(Model.AlarmClockSnapshot(),"setting")-.25f)<.00001f,"wrapped gesture probe restores original setting physically");
        }
        void ClockQaNow(int now){Model.State["day"]=now/1440+1;Model.State["minute"]=now%1440;UpdateAlarmClock();}
        IEnumerator CaptureAlarmClock(string directory)
        {
            clockCaptureDirectory=directory;Directory.CreateDirectory(directory);var stack=new Stack<IEnumerator>();stack.Push(CaptureAlarmClockSteps());
            while(stack.Count>0)
            {
                bool more=false;object value=null;Exception error=null;
                try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){error=e;}
                if(error!=null){ClockCheck(false,error.ToString());yield break;}
                if(!more){stack.Pop();continue;}
                if(value is IEnumerator nested)stack.Push(nested);else yield return value;
            }
        }
        IEnumerator CaptureAlarmClockSteps()
        {
            var args=Environment.GetCommandLineArgs();int width=1920,height=1080,wi=Array.IndexOf(args,"-clockCaptureWidth"),hi=Array.IndexOf(args,"-clockCaptureHeight");if(wi>=0&&wi+1<args.Length)int.TryParse(args[wi+1],out width);if(hi>=0&&hi+1<args.Length)int.TryParse(args[hi+1],out height);
            Screen.SetResolution(Mathf.Max(640,width),Mathf.Max(480,height),FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.3f);
            if(!TesterMode)gameObject.AddComponent<TesterBuildMarker>();
            Model.NewGame();Model.State["day"]=2;Model.State["minute"]=1000;Model.CampaignStatus();TimeCycleSystem.Begin(Model.State,Model.Content);Model.Content["events"]=new List<object>();
            atmosphere?.SetVolumes(.8f,.42f,.72f);BeginGame();ReturnToCorridor();
            if(!ClockOpenBedroom())yield break;yield return ClockSettle();yield return ClockBodyGrabChecks();yield return ClockFrame("01_front");
            int minute=Int(Model.State,"minute");double energy=Model.Energy;string resources=Json.Stringify(Map(Get(Model.State,"resources")));
            string before=Json.Stringify(Model.AlarmClockSnapshot());if(!ClockCheck(!ClockPointerMove("wind",.3f)&&before==Json.Stringify(Model.AlarmClockSnapshot()),"front body physically blocks rear winding key"))yield break;
            if(!ClockCheck(ClockPointerMove("turn",1),"actual body turns to reveal rear key and setting wheel"))yield break;yield return ClockFrame("02_back");
            if(!ClockCheck(activeAlarmClock.Turn>.995f&&ClockPointerMove("wind",.37f),"rear key winds through a real circular pointer orbit"))yield break;yield return ClockSettle();
            if(!ClockCheck(activeAlarmClock.Part("WindingKey").localRotation==Quaternion.identity,"original rectangular folding stand remains static while actual round winding control turns"))yield break;
            string save=Path.Combine(clockCaptureDirectory,"isolated-profile","partial.json");if(!ClockCheck(Model.SaveGame(save),"partial winding saves"))yield break;
            CloseModal();if(!ClockCheck(RoomOverlayActive,"closing partial clock returns to same bedroom"))yield break;Destroy(alarmClock.gameObject);yield return null;
            if(!ClockCheck(Model.LoadGame(save),"partial clock reloads into fresh actor"))yield break;Model.Content["events"]=new List<object>();
            if(!ClockOpenBedroom())yield break;yield return ClockSettle();if(!ClockCheck(Mathf.Abs(Float(Model.AlarmClockSnapshot(),"wind")-.37f)<.0001f&&ClockPointerMove("turn",1),"reopened actor preserves partial winding and turns again"))yield break;yield return ClockFrame("03_partial_wind_reload");
            if(!ClockCheck(ClockPointerMove("wind",1-Float(Model.AlarmClockSnapshot(),"wind")),"remaining physical key turns complete spring winding"))yield break;yield return ClockSettle();
            yield return ClockSettingWrapChecks();
            if(!ClockCheck(ClockPointerMove("setting",5f/12f),"rear alarm wheel turns clockwise from three to eight"))yield break;yield return ClockSettle();
            if(!ClockCheck(Mathf.Abs(Float(Model.AlarmClockSnapshot(),"setting")-2f/3f)<.00001f&&ClockPointerMove("turn",-1),"alarm hand snaps to eight and body returns front"))yield break;yield return ClockSettle();
            if(!ClockCheck(ClockPointerMove("lever",1),"top hook actually releases manual bell from front"))yield break;
            float end=Time.realtimeSinceStartup+5;while(activeAlarmClock.ActualLever<.995f&&Time.realtimeSinceStartup<end)yield return null;
            yield return null;
            if(!ClockCheck(activeAlarmClock.ActualLever>=.995f&&alarmRingAudio!=null&&alarmRingAudio.isPlaying&&alarmRingAudio.volume>0,"actual released hook starts bell audio"))yield break;
            Quaternion hammer=activeAlarmClock.Hammer.localRotation;bool moved=false;end=Time.realtimeSinceStartup+.18f;
            while(Time.realtimeSinceStartup<end){yield return null;moved|=Quaternion.Angle(hammer,activeAlarmClock.Hammer.localRotation)>.05f;}
            if(!ClockCheck(moved,"actual imported hammer oscillates during manual signal"))yield break;CaptureBasementFrame(Path.Combine(clockCaptureDirectory,"04_manual_ring.png"));
            var actor=activeAlarmClock;var pose=actor.Hammer.localToWorldMatrix;var hook=actor.Part("lever").localToWorldMatrix;string paused=Json.Stringify(Model.State);var modal=modalUI;OpenTesterFeedback();yield return new WaitForSecondsRealtime(.3f);
            if(!ClockCheck(TesterFeedbackActive&&ReferenceEquals(modal,modalUI)&&pose==actor.Hammer.localToWorldMatrix&&hook==actor.Part("lever").localToWorldMatrix&&paused==Json.Stringify(Model.State),"F2 freezes hammer hook and manual test state"))yield break;CloseTesterFeedback();
            end=Time.realtimeSinceStartup+3;while(!Bool(Model.AlarmClockSnapshot(),"tested")&&Time.realtimeSinceStartup<end)yield return null;
            if(!ClockCheck(Bool(Model.AlarmClockSnapshot(),"tested")&&ClockPointerMove("lever",-1),"real elapsed manual signal test arms only after lever returns"))yield break;yield return ClockSettle();
            if(!ClockCheck(Bool(Model.AlarmClockSnapshot(),"ready")&&activeAlarmClock.CheckClearances()&&Int(Model.State,"minute")==minute&&Model.Energy==energy&&resources==Json.Stringify(Map(Get(Model.State,"resources"))),"physical preparation has clear geometry and no time resources or energy cost"))yield break;
            int due=Int(Model.AlarmClockSnapshot(),"due_at");save=Path.Combine(clockCaptureDirectory,"isolated-profile","armed.json");if(!ClockCheck(Model.SaveGame(save),"armed deadline saves"))yield break;
            CloseModal();Destroy(alarmClock.gameObject);yield return null;if(!ClockCheck(Model.LoadGame(save),"armed deadline reloads"))yield break;Model.Content["events"]=new List<object>();
            if(!ClockOpenBedroom())yield break;yield return ClockFrame("05_ready");if(!ClockCheck(Bool(Model.AlarmClockSnapshot(),"ready")&&Int(Model.AlarmClockSnapshot(),"due_at")==due,"fresh actor retains original armed morning"))yield break;
            CloseModal();if(!ClockCheck(RoomOverlayActive,"closing armed inspection returns to same actual bedroom"))yield break;
            ClockQaNow(due-1);yield return null;if(!ClockCheck(!Bool(Model.AlarmClockSnapshot(),"ringing")&&!alarmRingAudio.isPlaying,"global signal stays silent before exact deadline"))yield break;
            ClockQaNow(due);yield return null;if(!ClockCheck(Bool(Model.AlarmClockSnapshot(),"ringing")&&activeAlarmClock==null&&alarmRingAudio.isPlaying,"08:00 rings globally outside clock inspection"))yield break;CaptureBasementFrame(Path.Combine(clockCaptureDirectory,"06_due_outside.png"));
            if(!ClockOpenBedroom())yield break;yield return ClockSettle();if(!ClockCheck(ClockPointerMove("lever",-1),"actual top hook stops due bell"))yield break;yield return ClockFrame("07_due_stopped");
            if(!ClockCheck(!Bool(Model.AlarmClockSnapshot(),"armed")&&!Bool(Model.AlarmClockSnapshot(),"ringing")&&Float(Model.AlarmClockSnapshot(),"wind")==0&&!alarmRingAudio.isPlaying,"manual due stop clears deadline and consumes signal spring"))yield break;
            if(!ClockCheck(ClockPointerMove("turn",1),"second cycle rear access"))yield break;yield return ClockSettle();if(!ClockCheck(ClockPointerMove("wind",1),"second cycle winds its spring manually"))yield break;yield return ClockSettle();if(!ClockCheck(ClockPointerMove("turn",-1),"second cycle front access"))yield break;yield return ClockSettle();if(!ClockCheck(ClockPointerMove("lever",1),"second cycle manual signal"))yield break;
            end=Time.realtimeSinceStartup+4;while(!Bool(Model.AlarmClockSnapshot(),"tested")&&Time.realtimeSinceStartup<end)yield return null;
            if(!ClockCheck(Bool(Model.AlarmClockSnapshot(),"tested")&&ClockPointerMove("lever",-1),"second cycle completes manual test and rearms"))yield break;yield return ClockFrame("08_second_ready");
            int nextDue=Int(Model.AlarmClockSnapshot(),"due_at");if(!ClockCheck(nextDue>due,"new winding targets a strictly later morning"))yield break;CloseModal();ClockQaNow(nextDue);yield return null;
            if(!ClockCheck(alarmRingAudio.isPlaying&&Bool(Model.AlarmClockSnapshot(),"ringing"),"second morning starts global bell"))yield break;CaptureBasementFrame(Path.Combine(clockCaptureDirectory,"09_auto_ring_outside.png"));yield return new WaitForSecondsRealtime(5.7f);
            if(!ClockCheck(!alarmRingAudio.isPlaying&&!Bool(Model.AlarmClockSnapshot(),"armed")&&!Bool(Model.AlarmClockSnapshot(),"ringing")&&Float(Model.AlarmClockSnapshot(),"wind")==0&&RoomOverlayActive,"five-second automatic silence consumes spring without leaving bedroom"))yield break;CaptureBasementFrame(Path.Combine(clockCaptureDirectory,"10_auto_silent.png"));
            File.WriteAllText(Path.Combine(clockCaptureDirectory,"result.json"),Json.Stringify(AfterTheKnock.C.Obj("ok",true,"captures",10,"isolatedProfile",true,"manualStop",true,"autoSilence",true,"width",Screen.width,"height",Screen.height)));Debug.Log("ALARM_CLOCK_PLAYER_OK: actual bedroom entry, broad first body grab, body/lever directions, circular rear key and setting, live hammer/audio, F2, fresh partial and armed reload, global morning signal, manual stop and automatic silence");Application.Quit();
        }
    }
}
