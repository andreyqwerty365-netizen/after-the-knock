using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UIEventSystem = UnityEngine.EventSystems.EventSystem;

namespace AfterTheKnock.EditorTools
{
    public static class TesterMedicineSmoke
    {
        static int checks;
        static void Need(bool value,string reason){checks++;if(!value)throw new InvalidOperationException("TESTER_MEDICINE_SMOKE_FAIL: "+reason);}
        static object Call(ShelterView view,string method,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Single(m=>m.Name==method&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static T Field<T>(ShelterView view,string name)=>(T)typeof(ShelterView).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static void Settle(ShelterView view){Field<MedicineCabinetMechanism>(view,"activeMedicineCabinet").Apply(view.Model.MedicineCabinetSnapshot(),true);Call(view,"UpdateMedicineCabinet");}
        static bool Move(ShelterView view,string part,float amount){bool ok=(bool)Call(view,"MedicinePointerMove",part,amount,false);Settle(view);return ok;}
        static bool Click(ShelterView view,string part){bool ok=(bool)Call(view,"MedicinePointerClick",part);Settle(view);return ok;}
        public static void Run()
        {
            GameObject root=null;checks=0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Tester medicine cabinet isolated smoke");root.AddComponent<TesterBuildMarker>();var view=root.AddComponent<ShelterView>();Call(view,"Start");
                if(UIEventSystem.current==null)typeof(UIEventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UIEventSystem>(),null);
                string events=Json.Stringify(D.Get(view.Model.Content,"events"));
                view.LaunchTesterScenario("latest","medicine_cabinet");
                Need(view.TesterCurrentPanel=="medicine_cabinet","latest/medicine_cabinet opens the actual physical cabinet without playthrough");
                var actor=Field<MedicineCabinetMechanism>(view,"activeMedicineCabinet");var modal=Field<GameObject>(view,"modalUI");var stage=Field<RoomStage>(view,"roomStage");
                Need(actor!=null&&actor.IsSettled&&actor.InspectionLight.enabled&&view.FocusId=="medicine_cabinet"&&!view.RoomOverlayActive,"direct fixture opens the actual inspection actor and hides the room artwork");
                Need(stage!=null&&stage.RoomId=="infirmary"&&stage.ObjectTarget("Лекарства")?.Activate!=null,"cabinet retains the real existing infirmary entry and room context");
                Need(view.Model.TimeCycleEnabled&&D.I(view.Model.State,"day")==2&&D.I(view.Model.State,"minute")==1000,"direct fixture supplies the real day-2 manual-cycle context");
                var state=view.Model.MedicineCabinetSnapshot();
                int good=D.I(state,"target_index"),bad=(good+1)%3,other=(good+2)%3;
                Need(D.B(state,"enabled")&&D.F(state,"door")==0&&D.F(state,"latch")==0&&D.I(state,"held",-1)==-1&&D.I(state,"selected",-1)==-1&&!D.B(state,"ready"),"direct cabinet starts secured, with all bottles on shelves and no selected treatment");
                for(int index=0;index<3;index++)Need(D.F(state,"angle_"+index)==0&&!D.B(state,"read_"+index),"bottle starts unread and unturned: "+index);
                Need(events==Json.Stringify(D.Get(view.Model.Content,"events"))&&D.List(D.Get(view.Model.Content,"events")).Count>0,"fixture retains all original events");
                Need(modal.GetComponentsInChildren<MedicineCabinetInput>().Length==9,"all original door, latch, bottle, tray and shelf controls exist");
                foreach(string part in new[]{"door","latch","bottle_"+good,"bottle_"+bad,"bottle_"+other,"tray","shelf_"+good,"shelf_"+bad,"shelf_"+other})
                {
                    var input=(MedicineCabinetInput)Call(view,"MedicineInput",part);
                    Need(input!=null&&input.Mechanism==actor&&input.Target==actor.Part(part)&&input.HitShape!=null&&input.Begin!=null&&input.Read!=null&&input.Commit!=null&&input.Click!=null,"real projected input and original callbacks exist for "+part);
                }
                foreach(int index in Enumerable.Range(0,3))
                {
                    var label=actor.Part("bottle_"+index).GetComponentsInChildren<TextMesh>().Single(t=>t.name=="Readable stock label");var ink=label.GetComponent<Renderer>().sharedMaterial;
                    Need(ink!=null&&ink!=label.font.material&&ink.shader.name=="AfterTheKnock/Clock Cutout"&&ink.mainTexture==label.font.material.mainTexture,"actual bottle label uses current depth-tested ink: "+index);
                }
                string profile=Convert.ToString(typeof(GameModel).GetField("saveDirectory",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view.Model));
                Need(profile.Contains("editor-smoke-profiles")&&profile.Contains("tester-profile"),"smoke stays in its isolated tester profile");
                int minute=D.I(view.Model.State,"minute");double energy=view.Model.Energy;
                string resources=Json.Stringify(D.Get(view.Model.State,"resources")),tasks=Json.Stringify(D.Get(view.Model.State,"tasks"));
                string health=string.Join("|",view.Model.Entities().Select(person=>D.S(person,"entity_id")+":"+D.F(person,"health")));
                Need(!Field<Button>(view,"medicineContinue").interactable&&!Move(view,"door",1)&&!Click(view,"bottle_"+good),"secured cabinet blocks opening, bottle pickup and treatment continuation");
                Need(Move(view,"latch",1)&&Move(view,"door",1)&&Mathf.Abs(actor.DoorValue-1)<.001f,"actual latch and fixed left hinge open the glass door fully");
                Need(Click(view,"bottle_"+bad)&&!Move(view,"door",-1),"real wrong bottle lifts and blocks door closure");
                Need(Move(view,"bottle_"+bad,.25f)&&!D.B(view.Model.MedicineCabinetSnapshot(),"read_"+bad),"quarter rotation cannot observe the hidden back label");
                Need(Move(view,"bottle_"+bad,.25f)&&D.B(view.Model.MedicineCabinetSnapshot(),"read_"+bad)&&Click(view,"tray"),"actual half turn reveals the wrong label and permits trying the tray");
                Need(D.I(view.Model.MedicineCabinetSnapshot(),"held",-1)==-1&&D.I(view.Model.MedicineCabinetSnapshot(),"selected",-1)==-1&&resources==Json.Stringify(D.Get(view.Model.State,"resources")),"wrong bottle returns to its shelf without medicine stock loss");
                Need(Click(view,"bottle_"+other)&&Click(view,"shelf_"+other),"third bottle and its physical return slot remain usable");
                Need(Click(view,"bottle_"+good)&&Move(view,"bottle_"+good,.5f)&&D.B(view.Model.MedicineCabinetSnapshot(),"read_"+good)&&Click(view,"tray"),"correct bottle reaches the real tray after actual label observation");
                Need(Move(view,"door",-1)&&Move(view,"latch",-1)&&D.B(view.Model.MedicineCabinetSnapshot(),"ready")&&Field<Button>(view,"medicineContinue").interactable,"closing and securing the prepared cabinet unlocks the original treatment choice");
                Need(actor.CheckClearances()&&D.I(view.Model.State,"minute")==minute&&view.Model.Energy==energy&&resources==Json.Stringify(D.Get(view.Model.State,"resources"))&&tasks==Json.Stringify(D.Get(view.Model.State,"tasks"))&&health==string.Join("|",view.Model.Entities().Select(person=>D.S(person,"entity_id")+":"+D.F(person,"health"))),"all physical preparation preserves stocks, time, energy, health and assignments");
                // Editor executeMethod has no rendered GraphicRaycaster frame; native QA
                // clicks the same Continue button through the actual EventSystem.
                Field<Button>(view,"medicineContinue").onClick.Invoke();
                Need(view.TesterCurrentPanel=="room_task"&&D.I(view.Model.State,"minute")==minute&&resources==Json.Stringify(D.Get(view.Model.State,"resources"))&&tasks==Json.Stringify(D.Get(view.Model.State,"tasks")),"Continue enters the original treatment chooser without assigning or charging treatment");
                var assignment=Field<GameObject>(view,"modalUI").GetComponentsInChildren<Button>().FirstOrDefault(button=>button.interactable&&button.name.StartsWith("Room assignment: treat:",StringComparison.Ordinal));
                Need(assignment!=null,"real treatment chooser offers an available resident and patient");
                var taskType=typeof(GameModel).Assembly.GetType("AfterTheKnock.TaskSystem");var cost=(Dictionary<string,object>)taskType.GetMethod("Cost",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{view.Model.Content,"treat"});
                var before=D.Clone(D.Map(D.Get(view.Model.State,"resources")));int count=D.List(D.Get(view.Model.State,"tasks")).Count;
                var confirmation=assignment.onClick;confirmation.Invoke();
                Need(D.List(D.Get(view.Model.State,"tasks")).Count==count+1&&cost.All(pair=>Math.Abs(D.F(D.Map(D.Get(view.Model.State,"resources")),pair.Key)-(D.F(before,pair.Key)-Convert.ToDouble(pair.Value)))<.001),"only an explicit original treatment assignment charges its original cost once");
                string after=Json.Stringify(view.Model.State);confirmation.Invoke();
                Need(after==Json.Stringify(view.Model.State),"duplicate treatment confirmation cannot repeat stock costs or assignment");
                Need(events==Json.Stringify(D.Get(view.Model.Content,"events")),"authored events remain intact after the original treatment confirmation");
                Debug.Log("TESTER_MEDICINE_SMOKE_OK: "+checks+" checks; actual direct cabinet, real pointer gestures, labels, wrong return, tray, free preparation and explicit once-only original treatment");
                UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);if(root!=null)UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(1);}
        }
    }
}
