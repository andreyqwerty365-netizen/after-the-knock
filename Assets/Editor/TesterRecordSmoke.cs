using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UIEventSystem = UnityEngine.EventSystems.EventSystem;

namespace AfterTheKnock.EditorTools
{
    public static class TesterRecordSmoke
    {
        static int checks;
        static void Need(bool value,string reason){checks++;if(!value)throw new InvalidOperationException("TESTER_RECORD_SMOKE_FAIL: "+reason);}
        static object Call(ShelterView view,string method,params object[] args)
            =>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Single(m=>m.Name==method&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static T Field<T>(ShelterView view,string name)=>(T)typeof(ShelterView).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static bool Move(ShelterView view,string part,float value)=>(bool)Call(view,"RecordPointerMove",part,value);
        static bool Place(ShelterView view,bool install)=>(bool)Call(view,"RecordPointerPlace",install);
        static int MusicNotes(ShelterView view)=>D.List(D.Get(view.Model.State,"log")).Count(note=>Convert.ToString(note).Contains("Старая пластинка скрыла шум дождя на несколько минут."));
        public static void Run()
        {
            GameObject root=null;checks=0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Tester record player isolated smoke");root.AddComponent<TesterBuildMarker>();var view=root.AddComponent<ShelterView>();Call(view,"Start");
                if(UIEventSystem.current==null)typeof(UIEventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UIEventSystem>(),null);
                string events=Json.Stringify(D.Get(view.Model.Content,"events"));
                view.LaunchTesterScenario("latest","record_player");
                Need(view.TesterCurrentPanel=="record_player","latest/record_player opens the existing physical player without playthrough");
                var actor=Field<RecordPlayerMechanism>(view,"activeRecordPlayer");var modal=Field<GameObject>(view,"modalUI");
                Need(actor!=null&&actor.IsSettled&&actor.InspectionLight.enabled&&view.FocusId=="music","direct fixture uses the actual record actor, inspection light and original music focus");
                var state=view.Model.RecordPlayerSnapshot();
                Need(D.B(state,"enabled")&&D.B(state,"has_power")&&FirstDaysSystem.PowerOn(view.Model.State),"direct fixture enables the physical flow with real house power");
                Need(D.F(state,"disc")==0&&D.F(state,"power")==0&&D.F(state,"arm")==0&&D.F(state,"needle")==0&&Math.Abs(D.F(state,"volume")-.65)<.001&&!D.B(state,"charged")&&!D.B(state,"playing"),"direct fixture begins empty, motor off, arm parked, cue up and volume .65");
                Need(D.I(view.Model.State,"day")==14&&D.I(view.Model.State,"minute")==1000&&D.F(view.Model.State,"sanity")==50,"direct fixture supplies the agreed quiet day-14 context and uncapped sanity for the original effect");
                Need(events==Json.Stringify(D.Get(view.Model.Content,"events"))&&D.List(D.Get(view.Model.Content,"events")).Count>0,"direct fixture retains all authored events rather than removing ordinary content");
                Need(modal.GetComponentsInChildren<RecordPartInput>().Length==5,"all five production record controls are present");
                foreach(string part in new[]{"disc","power","volume","arm","needle"})
                {
                    var input=(RecordPartInput)Call(view,"RecordInput",part);
                    Need(input!=null&&input.Mechanism==actor&&input.Target==actor.Part(part)&&input.HitShape!=null&&input.Eye==view.World.Eye,"actual projected collider input exists for "+part);
                    Need(input.Begin!=null&&input.Read!=null&&input.Commit!=null&&input.Place!=null,"original callbacks remain attached for "+part);
                }
                Need(actor.CheckClearances()&&actor.CheckEnvironmentClearance(),"imported moving geometry, spindle hole, carry path and table have safe measured clearances");
                string profile=Convert.ToString(typeof(GameModel).GetField("saveDirectory",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view.Model));
                Need(profile.Contains("editor-smoke-profiles")&&profile.Contains("tester-profile"),"record smoke cannot write into ordinary player saves");
                int minute=D.I(view.Model.State,"minute"),notes=MusicNotes(view);double sanity=D.F(view.Model.State,"sanity"),energy=view.Model.Energy;
                Need(!Move(view,"needle",1),"empty platter rejects a real cue-drop gesture");
                Need(Place(view,true)&&D.F(view.Model.RecordPlayerSnapshot(),"disc")==1,"actual record drag places the disc on its spindle");
                Need(Move(view,"power",1)&&Move(view,"arm",.42f)&&Math.Abs(D.F(view.Model.RecordPlayerSnapshot(),"arm")-.42)<.02,"real motor knob and partial raised-arm drag commit through production callbacks");
                Need(D.I(view.Model.State,"minute")==minute&&D.F(view.Model.State,"sanity")==sanity&&view.Model.Energy==energy&&!D.B(view.Model.RecordPlayerSnapshot(),"charged"),"preparing physical parts has no original music effect or extra costs");
                Need(Move(view,"arm",1)&&Move(view,"needle",1),"real arm and separate cue lever reach playback contact");
                state=view.Model.RecordPlayerSnapshot();
                Need(D.B(state,"ready")&&D.B(state,"charged")&&D.B(state,"playing")&&D.I(view.Model.State,"minute")==minute+20&&Math.Abs(D.F(view.Model.State,"sanity")-Math.Min(100,sanity+6))<.001&&MusicNotes(view)==notes+1,"physical contact applies the original 20-minute music effect exactly once");
                int chargedMinute=D.I(view.Model.State,"minute");double chargedSanity=D.F(view.Model.State,"sanity");
                Need(!Move(view,"arm",-1)&&!Place(view,false),"lowered needle blocks sweep and removal");
                Need(Move(view,"volume",-1)&&!D.B(view.Model.RecordPlayerSnapshot(),"playing"),"real volume knob mutes playback");
                Need(Move(view,"volume",.65f)&&D.B(view.Model.RecordPlayerSnapshot(),"playing"),"real volume knob resumes the same charged disc");
                Need(!view.Model.Perform("music").Ok&&D.I(view.Model.State,"minute")==chargedMinute&&D.F(view.Model.State,"sanity")==chargedSanity&&MusicNotes(view)==notes+1,"mute/resume and duplicate music cannot repeat time, sanity or log effects");
                Need(Move(view,"needle",-1)&&Move(view,"arm",-1)&&Move(view,"power",-1)&&Place(view,false),"real lift, park, stop and removal return the record safely");
                state=view.Model.RecordPlayerSnapshot();
                Need(D.F(state,"disc")==0&&D.F(state,"power")==0&&D.F(state,"arm")==0&&D.F(state,"needle")==0&&!D.B(state,"charged")&&!D.B(state,"playing")&&D.I(view.Model.State,"minute")==chargedMinute&&D.F(view.Model.State,"sanity")==chargedSanity&&view.Model.Energy==energy&&MusicNotes(view)==notes+1,"stopping and removing clears hardware charge with exactly one original music effect");
                Need(events==Json.Stringify(D.Get(view.Model.Content,"events")),"all authored events survive the full record interaction");
                Debug.Log("TESTER_RECORD_SMOKE_OK: "+checks+" checks; actual direct fixture, original callbacks and pointer helpers, untouched events, free preparation, once-only music, safe removal");
                UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);if(root!=null)UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(1);}
        }
    }
}
