using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UIEventSystem = UnityEngine.EventSystems.EventSystem;

namespace AfterTheKnock.EditorTools
{
    public static class TesterClockSmoke
    {
        static int checks;
        static void Need(bool value,string reason){checks++;if(!value)throw new InvalidOperationException("TESTER_CLOCK_SMOKE_FAIL: "+reason);}
        static object Call(ShelterView view,string method,params object[] args)
            =>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Single(m=>m.Name==method&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static T Field<T>(ShelterView view,string name)=>(T)typeof(ShelterView).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static bool Move(ShelterView view,string part,float value)=>(bool)Call(view,"ClockPointerMove",part,value);
        public static void Run()
        {
            GameObject root=null;checks=0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Tester alarm clock isolated smoke");root.AddComponent<TesterBuildMarker>();var view=root.AddComponent<ShelterView>();Call(view,"Start");
                if(UIEventSystem.current==null)typeof(UIEventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UIEventSystem>(),null);
                string events=Json.Stringify(D.Get(view.Model.Content,"events"));
                view.LaunchTesterScenario("latest","alarm_clock");
                // Batch Editor does not drive the normal enable/frame lifecycle after
                // the tester replaces its overlay. Register the actual new raycasters.
                if(UIEventSystem.current==null)typeof(UIEventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UIEventSystem>(),null);
                foreach(var raycaster in root.GetComponentsInChildren<UnityEngine.EventSystems.BaseRaycaster>(true))typeof(UnityEngine.EventSystems.BaseRaycaster).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(raycaster,null);
                Canvas.ForceUpdateCanvases();
                Need(view.TesterCurrentPanel=="alarm_clock","latest/alarm_clock opens the actual clock directly without playthrough");
                var actor=Field<AlarmClockMechanism>(view,"activeAlarmClock");var modal=Field<GameObject>(view,"modalUI");var room=Field<RoomStage>(view,"roomStage");
                Need(actor!=null&&actor.IsSettled&&actor.InspectionLight.enabled&&view.FocusId=="alarm_clock"&&room!=null&&room.RoomId=="bedroom","fixture enters through the existing bedroom clock and real inspection light");
                var state=view.Model.AlarmClockSnapshot();
                Need(D.B(state,"enabled")&&D.F(state,"wind")==0&&D.F(state,"setting")==.25&&D.F(state,"lever")==0&&!D.B(state,"tested")&&!D.B(state,"armed")&&!D.B(state,"ready"),"clock begins untouched, unwound and unarmed at three");
                Need(view.Model.TimeCycleEnabled&&view.Model.Phase()=="Ночь"&&D.I(view.Model.State,"day")==14&&D.I(view.Model.State,"minute")==1260,"fixture supplies the real quiet night and original bed sleep context");
                Need(events==Json.Stringify(D.Get(view.Model.Content,"events"))&&D.List(D.Get(view.Model.Content,"events")).Count>0,"fixture preserves authored story events");
                Need(modal.GetComponentsInChildren<AlarmClockInput>().Length==4,"all four original clock pointer controls exist");
                foreach(string part in new[]{"turn","wind","setting","lever"})
                {
                    var input=(AlarmClockInput)Call(view,"ClockInput",part);
                    Need(input!=null&&input.Mechanism==actor&&input.Target==actor.Part(part)&&input.HitShape==actor.ControlShape(part)&&input.Eye==view.World.Eye&&input.Begin!=null&&input.Read!=null&&input.Commit!=null,"actual projected collider and production callbacks for "+part);
                }
                string profile=Convert.ToString(typeof(GameModel).GetField("saveDirectory",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view.Model));
                Need(profile.Contains("editor-smoke-profiles")&&profile.Contains("tester-profile"),"clock smoke uses an isolated tester profile");
                int day=D.I(view.Model.State,"day"),minute=D.I(view.Model.State,"minute");double energy=view.Model.Energy;string stock=Json.Stringify(D.Get(view.Model.State,"resources"));
                string before=Json.Stringify(state);
                Need(!Move(view,"wind",.3f)&&before==Json.Stringify(view.Model.AlarmClockSnapshot()),"front body physically blocks the rear winding key");
                Need(Move(view,"turn",1)&&actor.Turn>.995f,"real body rotation exposes the actual winding grip");
                Need((bool)Call(view,"ClockPointerRadial","wind")&&D.F(view.Model.AlarmClockSnapshot(),"wind")==0,"radial drag cannot wind the original spring");
                Need((bool)Call(view,"ClockPointerRadial","setting")&&D.F(view.Model.AlarmClockSnapshot(),"setting")==.25,"radial drag cannot move the original setting wheel");
                Need(Move(view,"wind",.37f),"clockwise orbit advances actual winding grip");
                Need(Math.Abs(D.F(view.Model.AlarmClockSnapshot(),"wind")-.37)<.0001&&actor.Part("WindingKey").localRotation==Quaternion.identity,"partial clockwise winding persists while folding stand remains static");
                Need(Move(view,"wind",-.2f)&&Math.Abs(D.F(view.Model.AlarmClockSnapshot(),"wind")-.37)<.0001,"reverse winding cannot discharge the spring");
                Need(Move(view,"wind",.63f)&&Move(view,"setting",5f/12f)&&Math.Abs(D.F(view.Model.AlarmClockSnapshot(),"setting")-2d/3d)<.00001,"actual remaining key rotation and setting wheel select eight");
                Need(Move(view,"turn",-1)&&Move(view,"lever",1)&&actor.ActualLever>.995f,"actual front hook releases the prepared signal");
                for(int tick=0;tick<10;tick++)Need(view.Model.Perform("alarm_clock_tick",new System.Collections.Generic.Dictionary<string,object>{{"source","alarm_clock"},{"lever",(double)actor.ActualLever},{"dt",.1d}}).Ok,"production elapsed ringing tick "+tick);
                Need(D.B(view.Model.AlarmClockSnapshot(),"tested")&&Move(view,"lever",-1)&&D.B(view.Model.AlarmClockSnapshot(),"ready"),"actual hook return arms the tested clock");
                int due=D.I(view.Model.AlarmClockSnapshot(),"due_at");
                int now=(day-1)*1440+minute,next=(day-1)*1440+480;if(next<=now)next+=1440;
                Need(due==next&&due%1440==480,"armed deadline is the original next 08:00");
                Call(view,"OpenTesterFeedback");Need(view.TesterFeedbackActive&&ReferenceEquals(actor,Field<AlarmClockMechanism>(view,"activeAlarmClock"))&&ReferenceEquals(modal,Field<GameObject>(view,"modalUI")),"F2 retains the same clock and modal");Call(view,"CloseTesterFeedback");
                Need(D.B(view.Model.AlarmClockSnapshot(),"ready")&&D.I(view.Model.AlarmClockSnapshot(),"due_at")==due&&D.I(view.Model.State,"day")==day&&D.I(view.Model.State,"minute")==minute&&view.Model.Energy==energy&&Json.Stringify(D.Get(view.Model.State,"resources"))==stock&&actor.CheckClearances(),"F2 and full preparation retain original deadline, clear geometry and zero time, energy or resource costs");
                Need(events==Json.Stringify(D.Get(view.Model.Content,"events")),"complete clock QA preserves authored events");
                Debug.Log("TESTER_CLOCK_SMOKE_OK: "+checks+" checks; direct real clock fixture, original pointer callbacks, partial winding, original 08:00, F2 and free preparation");
                UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);if(root!=null)UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(1);}
        }
    }
}
