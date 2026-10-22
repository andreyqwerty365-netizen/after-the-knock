#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class FuelTransferSmoke
    {
        static object Call(ShelterView v,string name,params object[] args)=>typeof(ShelterView).GetMethods(BindingFlags.Instance|BindingFlags.NonPublic).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(v,args);
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        static void Move(ShelterView v,string part,double value){Need(v.Model.Perform("fuel_transfer_move",new System.Collections.Generic.Dictionary<string,object>{{"source","fuel_transfer"},{"part",part},{"value",value}}).Ok,"fixture detent "+part);}
        static void Frame(ShelterView v,string name)
        {
            var target=new RenderTexture(1920,1080,24);target.Create();var old=v.World.Eye.targetTexture;var previous=RenderTexture.active;Texture2D pixels=null;
            try{v.World.Eye.targetTexture=target;v.World.Eye.Render();RenderTexture.active=target;pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,1920,1080),0,0);pixels.Apply();string dir=System.IO.Path.GetFullPath("tests/artifacts/fuel-transfer-editor");System.IO.Directory.CreateDirectory(dir);System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,name+".png"),pixels.EncodeToPNG());}
            finally{v.World.Eye.targetTexture=old;RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(target);if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);}
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Fuel transfer acceptance");var v=root.AddComponent<ShelterView>();Call(v,"Start");v.Model.NewGame();v.Model.State["day"]=2;v.Model.State["minute"]=1000;v.Model.Content["events"]=new System.Collections.Generic.List<object>();
                v.Model.CampaignStatus();typeof(ShelterView).GetField("currentRoomId",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(v,"basement");var offer=v.Model.DayJobs().First(j=>D.F(D.Map(D.Get(j,"reward")),"fuel")>0);Call(v,"OpenSupplyWorkDetail",D.S(offer,"id"),"basement");
                var f=typeof(ShelterView).GetField("activeFuelTransfer",BindingFlags.Instance|BindingFlags.NonPublic);var actor=f?.GetValue(v) as Component;Need(actor!=null,"Fuel day job opens a physical canister, filter and funnel instead of a text-only action");
                if(UnityEngine.EventSystems.EventSystem.current==null)typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(),null);
                foreach(var raycaster in root.GetComponentsInChildren<UnityEngine.EventSystems.BaseRaycaster>())typeof(UnityEngine.EventSystems.BaseRaycaster).GetMethod("OnEnable",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(raycaster,null);
                Frame(v,"00_before_input");
                var mechanism=(FuelTransferMechanism)actor;
                Need(!(bool)Call(v,"TransferPointerMove","tilt",.6f),"sealed canister cannot tilt");
                Need((bool)Call(v,"TransferPointerClick","cap")&&D.F(v.Model.FuelTransferSnapshot(),"cap")==0&&mechanism.CarriedPart.Length==0,"cap click cannot bypass unscrewing");
                Need(!mechanism.BeginCarry("cap"),"threaded cap cannot be lifted by the carry path");
                Need((bool)Call(v,"TransferPointerRadial","cap")&&D.F(v.Model.FuelTransferSnapshot(),"cap")==0,"radial stroke cannot unscrew cap");
                Need((bool)Call(v,"TransferPointerMove","cap",.5f)&&Math.Abs(D.F(v.Model.FuelTransferSnapshot(),"cap")-.11)<.001&&mechanism.CarriedPart.Length==0,"half orbit keeps partially threaded cap attached");
                Need((bool)Call(v,"TransferPointerClick","cap")&&Math.Abs(D.F(v.Model.FuelTransferSnapshot(),"cap")-.11)<.001&&mechanism.CarriedPart.Length==0,"partial thread cannot be bypassed by clicking");
                Need((bool)Call(v,"TransferPointerMove","cap",.5f)&&mechanism.CarriedPart=="cap"&&(bool)Call(v,"TransferPointerClick","cap_destination"),"remaining circular motion frees cap for table placement");
                Need((bool)Call(v,"TransferPointerClick","filter")&&(bool)Call(v,"TransferPointerClick","filter_destination"),"ordinary filter click and funnel click seat filter");
                Need((bool)Call(v,"TransferPointerClick","cap")&&(bool)Call(v,"TransferPointerClick","cap_destination")&&Math.Abs(D.F(v.Model.FuelTransferSnapshot(),"cap")-.22)<.001,"nozzle placement leaves cap awaiting circular tightening");
                Need((bool)Call(v,"TransferPointerMove","cap",-1f)&&D.F(v.Model.FuelTransferSnapshot(),"cap")==0,"clockwise orbit seals cap");
                Need((bool)Call(v,"TransferPointerMove","cap",1f)&&(bool)Call(v,"TransferPointerClick","cap"),"new orbit frees cap before carrying");
                Need((bool)Call(v,"TransferPointerClick","cap")&&(bool)Call(v,"TransferPointerDrop","cap",true)&&Math.Abs(D.F(v.Model.FuelTransferSnapshot(),"cap")-.22)<.001,"wrong cap drop preserves unscrewed thread state");
                Need((bool)Call(v,"TransferPointerClick","cap")&&(bool)Call(v,"TransferPointerDrop","cap",false)&&D.F(v.Model.FuelTransferSnapshot(),"cap")==1,"picked-up loose cap can be dragged to table");
                Need((bool)Call(v,"TransferPointerDrop","filter",false)&&D.F(v.Model.FuelTransferSnapshot(),"filter")==0,"direct filter drag returns cloth from funnel to table");
                Need((bool)Call(v,"TransferPointerDrop","filter",true)&&D.F(v.Model.FuelTransferSnapshot(),"filter")==0,"wrong filter drop preserves table state");
                Need((bool)Call(v,"TransferPointerDrop","filter",false)&&D.F(v.Model.FuelTransferSnapshot(),"filter")==1,"direct filter drag seats cloth by destination rather than direction");
                Frame(v,"01_filter_ready");Need((bool)Call(v,"TransferPointerMove","tilt",.55f),"actual visible carry handle is reachable and tilts opened canister");Frame(v,"02_tilted");
                Move(v,"tilt",0d);Move(v,"cap",.95d);Move(v,"filter",.95d);var rig=(FuelTransferMechanism)actor;rig.Apply(v.Model.FuelTransferSnapshot(),true);rig.PreviewPart("tilt",.8f);Need(rig.CanFlow,"saved .95 cap/filter and .8 tilt reach usable physical detents");Call(v,"TickTransfer",.05f);Need(D.F(v.Model.FuelTransferSnapshot(),"progress")>0,"exact .8 float tilt increments Core progress with visible stream");
                rig.SetProgress(.5f);var liquid=rig.GetComponentsInChildren<MeshRenderer>().Single(m=>m.name.StartsWith("Actual recovered fuel"));Need(liquid.bounds.size.y>.06f&&liquid.bounds.size.y<.09f,"recovered fuel occupies volume from vessel bottom to half-height, not a floating surface");
                Need((bool)actor.GetType().GetMethod("CheckClearances").Invoke(actor,null),"sampled canister rotation clears funnel, receiving vessel and tabletop, stream stays inside opening");
                Call(v,"CloseModal");Debug.Log("FUEL_TRANSFER_SMOKE_OK: required cap orbits, cap/table and filter/funnel placement, loose-part drags, wrong-drop return, blocked sealed tilt and sampled geometric clearances");UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
