using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UIEventSystem = UnityEngine.EventSystems.EventSystem;
namespace AfterTheKnock.EditorTools
{
    public static class TesterSupplySmoke
    {
        static int checks;
        static void Need(bool value,string message){checks++;if(!value)throw new InvalidOperationException("TESTER_SUPPLY_SMOKE_FAIL: "+message);}
        static object Call(ShelterView view,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(view,args);
        static T Field<T>(ShelterView view,string name)=>(T)typeof(ShelterView).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
        static bool Transfer(ShelterView view,string part,float amount)=>(bool)Call(view,"TransferPointerMove",part,amount);
        static bool Ration(ShelterView view,string part,float amount)=>(bool)Call(view,"RationPointerMove",part,amount);
        static bool Place(ShelterView view,int index,string bin)=>(bool)Call(view,"RationPointerPlace",index,bin,false);
        public static void Run()
        {
            GameObject root=null;checks=0;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Tester supply isolated smoke");root.AddComponent<TesterBuildMarker>();var view=root.AddComponent<ShelterView>();Call(view,"Start");
                if(UIEventSystem.current==null)typeof(UIEventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UIEventSystem>(),null);
                string events=Json.Stringify(D.Get(view.Model.Content,"events"));
                view.LaunchTesterScenario("latest","fuel_transfer");
                Need(view.TesterCurrentPanel=="fuel_transfer","latest/fuel_transfer opens production canister directly");
                var transfer=Field<FuelTransferMechanism>(view,"activeFuelTransfer");var modal=Field<GameObject>(view,"modalUI");var state=view.Model.FuelTransferSnapshot();
                Need(transfer!=null&&transfer.IsSettled&&transfer.InspectionLight.enabled&&D.B(state,"enabled")&&!D.B(state,"done")&&!D.B(state,"ready"),"real transfer actor starts fresh with enabled light");
                string id=D.S(state,"job");Need(view.Model.DayJobs().Any(j=>D.S(j,"id")==id&&D.F(D.Map(D.Get(j,"reward")),"fuel")>0),"transfer uses actual available fuel DayJob");
                Need(D.F(state,"cap")==0&&D.F(state,"filter")==0&&D.F(state,"tilt")==0&&D.F(state,"progress")==0,"fresh canister is closed, upright and empty");
                Need(modal.GetComponentsInChildren<FuelTransferInput>().Length==3,"all production transfer controls exist");
                foreach(var input in modal.GetComponentsInChildren<FuelTransferInput>())Need(input.Mechanism==transfer&&input.Target==transfer.Part(input.Part)&&input.HitShape!=null&&input.Eye==view.World.Eye&&input.Begin!=null&&input.Read!=null&&input.Commit!=null&&input.Pour!=null,"actual collider and callbacks for "+input.Part);
                int minute=D.I(view.Model.State,"minute");double energy=view.Model.Energy;string stocks=Json.Stringify(D.Get(view.Model.State,"resources"));
                Need(!Transfer(view,"tilt",.55f)&&Transfer(view,"cap",1)&&Transfer(view,"filter",1)&&Transfer(view,"tilt",.55f),"real handle rejects closed canister then cap/filter/handle gestures work");
                Need(D.F(view.Model.FuelTransferSnapshot(),"cap")>=.95&&D.F(view.Model.FuelTransferSnapshot(),"filter")>=.95&&D.F(view.Model.FuelTransferSnapshot(),"tilt")>.5,"gestures change actual Core positions");
                Need(transfer.CheckClearances()&&D.I(view.Model.State,"minute")==minute&&view.Model.Energy==energy&&stocks==Json.Stringify(D.Get(view.Model.State,"resources")),"transfer preparation preserves costs and clearances");
                Need(events==Json.Stringify(D.Get(view.Model.Content,"events"))&&D.List(D.Get(view.Model.Content,"events")).Count>0,"transfer retains authored events");
                view.LaunchTesterScenario("latest","ration_crate");
                Need(view.TesterCurrentPanel=="ration_crate","latest/ration_crate opens production crate directly");
                var ration=Field<RationCrateMechanism>(view,"activeRationCrate");modal=Field<GameObject>(view,"modalUI");state=view.Model.RationCrateSnapshot();
                Need(ration!=null&&ration.IsSettled&&ration.InspectionLight.enabled&&!view.RoomOverlayActive&&D.B(state,"enabled")&&!D.B(state,"done")&&!D.B(state,"ready"),"real crate starts closed and visible with enabled light");
                id=D.S(state,"job");Need(view.Model.DayJobs().Any(j=>D.S(j,"id")==id&&D.F(D.Map(D.Get(j,"reward")),"food")>0),"crate uses actual available food DayJob");
                Need(D.F(state,"lid")==0&&D.F(state,"latch_left")==0&&D.F(state,"latch_right")==0&&Enumerable.Range(0,3).All(i=>D.S(state,"package_"+i)==""),"fresh crate has closed latches/lid and unsorted packages");
                Need(modal.GetComponentsInChildren<RationCrateInput>().Length==6,"all six production crate controls exist");
                foreach(var input in modal.GetComponentsInChildren<RationCrateInput>())Need(input.Mechanism==ration&&input.Target==ration.Part(input.Part)&&input.HitShape!=null&&input.Eye==view.World.Eye&&input.Begin!=null&&input.Read!=null&&input.Commit!=null&&input.Place!=null,"actual collider and callbacks for "+input.Part);
                minute=D.I(view.Model.State,"minute");energy=view.Model.Energy;stocks=Json.Stringify(D.Get(view.Model.State,"resources"));
                Need(!Ration(view,"lid",1)&&!Place(view,0,"stock")&&Ration(view,"latch_left",1)&&!Ration(view,"lid",1)&&Ration(view,"latch_right",1)&&Ration(view,"lid",1),"real latches gate lid and hidden packages");
                string before=Json.Stringify(view.Model.RationCrateSnapshot());Need(Place(view,2,"stock")&&before==Json.Stringify(view.Model.RationCrateSnapshot()),"wrong tray returns package without mutation");
                Need(Place(view,0,"stock")&&Place(view,1,"stock")&&Place(view,2,"reject")&&ration.CheckClearances(),"all real packages move to supported trays");
                Need(Ration(view,"lid",-1)&&Ration(view,"latch_left",-1)&&Ration(view,"latch_right",-1)&&D.B(view.Model.RationCrateSnapshot(),"ready"),"actual lid and latches close to ready");
                Need(D.I(view.Model.State,"minute")==minute&&view.Model.Energy==energy&&stocks==Json.Stringify(D.Get(view.Model.State,"resources"))&&events==Json.Stringify(D.Get(view.Model.Content,"events")),"crate preparation preserves costs and authored events");
                Debug.Log("TESTER_SUPPLY_SMOKE_OK: "+checks+" checks; real direct DayJobs, controls, pointer movement, guards, trays, free preparation and authored events");
                UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);if(root!=null)UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(1);}
        }
    }
}
