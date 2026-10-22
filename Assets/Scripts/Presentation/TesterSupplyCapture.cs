using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        void PrepareTesterLatestSupply()
        {
            Model.Changed-=Refresh;
            try
            {
                Model.NewGame();Model.State["day"]=2;Model.State["minute"]=1000;Model.CampaignStatus();TimeCycleSystem.Begin(Model.State,Model.Content);
                var flags=Map(Get(Model.State,"flags"));
                int now=(Int(Model.State,"day")-1)*1440+Int(Model.State,"minute");
                foreach(var entry in List(Get(Model.Content,"events")).Select(Map))
                    if(entry.ContainsKey("day")&&entry.ContainsKey("minute")&&(Int(entry,"day")-1)*1440+Int(entry,"minute")<now)flags["event_"+Str(entry,"id")]=true;
            }
            finally{Model.Changed+=Refresh;}
            BeginGame();ReturnToCorridor();
        }
        void OpenTesterLatestFuelTransfer()
        {
            PrepareTesterLatestSupply();currentRoomId="basement";
            var job=Model.DayJobs().First(j=>Float(Map(Get(j,"reward")),"fuel")>0);
            OpenSupplyWorkDetail(Str(job,"id"),"basement");
        }
        void OpenTesterLatestRationCrate()
        {
            PrepareTesterLatestSupply();OpenRoom("storage");
            var job=Model.DayJobs().First(j=>Float(Map(Get(j,"reward")),"food")>0);
            OpenSupplyWorkDetail(Str(job,"id"),"storage");
        }
        GameModel TesterSupplyBaseline(string id,string flow)
        {
            string directory=Path.Combine(testerCaptureDirectory,"isolated-profile","latest-"+flow);
            Directory.CreateDirectory(directory);string save=Path.Combine(directory,"ready.json");
            if(!TesterCaptureCheck(Model.SaveGame(save),"Ready supply state saves for independent original-job comparison"))return null;
            var baseline=new GameModel(D.Clone(Model.Content),Path.Combine(directory,"original-job"));baseline.NewGame();
            if(!TesterCaptureCheck(baseline.LoadGame(save),"Independent original-job model loads identical supply snapshot"))return null;
            Map(Get(baseline.State,"flags"))[flow+"_flow"]=false;
            return TesterCaptureCheck(baseline.Perform("day_job",AfterTheKnock.C.Obj("id",id)).Ok,"Original day_job succeeds on independent snapshot without physical gate")?baseline:null;
        }
        bool TesterSupplyMatches(GameModel baseline,string id)
        {
            bool same=Json.Stringify(Get(Model.State,"resources"))==Json.Stringify(Get(baseline.State,"resources"))&&Int(Model.State,"day")==Int(baseline.State,"day")&&Int(Model.State,"minute")==Int(baseline.State,"minute")&&Model.Energy==baseline.Energy;
            if(!TesterCaptureCheck(same&&!Model.DayJobs().Any(j=>Str(j,"id")==id),"Explicit finish applies exactly original day_job resources, duration and energy once"))return false;
            string stocks=Json.Stringify(Get(Model.State,"resources"));int minute=Int(Model.State,"minute"),day=Int(Model.State,"day");double energy=Model.Energy;
            return TesterCaptureCheck(!Model.Perform("day_job",AfterTheKnock.C.Obj("id",id)).Ok&&stocks==Json.Stringify(Get(Model.State,"resources"))&&minute==Int(Model.State,"minute")&&day==Int(Model.State,"day")&&energy==Model.Energy,"Duplicate original job cannot charge time, energy or reward again");
        }
        IEnumerator TesterCaptureLatestSupply()
        {
            yield return TesterCaptureLatestTransfer();
            yield return TesterCaptureLatestRations();
        }
        IEnumerator TesterCaptureLatestTransfer()
        {
            testerCaptureContext="latest/fuel-transfer-physical-job";string events=Json.Stringify(Get(TesterContent,"events"));
            LaunchTesterScenario("latest","fuel_transfer");testerCaptureScenarios++;
            if(!TesterCapturePanel("fuel_transfer")||!TesterCaptureCheck(activeFuelTransfer!=null,"Direct supply opens actual fuel actor"))yield break;
            yield return TransferSettle();var actor=activeFuelTransfer;var state=Model.FuelTransferSnapshot();string id=Str(state,"job");
            if(!TesterCaptureCheck(actor.IsSettled&&Bool(state,"enabled")&&!Bool(state,"ready")&&!Bool(state,"done")&&Float(state,"cap")==0&&Float(state,"filter")==0&&Float(state,"tilt")==0&&Float(state,"progress")==0&&Model.DayJobs().Any(j=>Str(j,"id")==id&&Float(Map(Get(j,"reward")),"fuel")>0),"Latest transfer starts sealed with a real available fuel DayJob"))yield break;
            int minute=Int(Model.State,"minute");double energy=Model.Energy;string stocks=Json.Stringify(Get(Model.State,"resources"));
            yield return TesterCaptureFrame("latest_transfer_closed");
            if(!TesterCaptureCheck(!TransferPointerMove("tilt",.55f)&&TransferPointerClick("cap"),"Sealed handle blocks tilt and the cap accepts a real pointer press"))yield break;
            yield return TransferSettle();
            if(!TesterCaptureCheck(actor.CarriedPart.Length==0&&Float(Model.FuelTransferSnapshot(),"cap")==0,"A cap tap leaves the threaded cap sealed and uncarried"))yield break;
            if(!TesterCaptureCheck(TransferPointerMove("cap",1),"Real counterclockwise orbit unscrews the cap"))yield break;
            yield return TransferSettle();
            if(!TesterCaptureCheck(actor.CarriedPart=="cap"&&Mathf.Abs(Float(Model.FuelTransferSnapshot(),"cap")-FuelTransferMechanism.CapThreadTravel)<.001f&&!TransferPointerMove("tilt",.55f)&&TransferPointerClick("cap_destination"),"Unscrewed carried cap retains its thread state and blocks pouring until the real table click parks it"))yield break;
            yield return TransferSettle();
            if(!TesterCaptureCheck(Float(Model.FuelTransferSnapshot(),"cap")==1&&TransferPointerClick("filter"),"Parked cap opens the real filter pickup"))yield break;
            yield return TransferSettle();
            if(!TesterCaptureCheck(actor.CarriedPart=="filter"&&Float(Model.FuelTransferSnapshot(),"filter")==0&&TransferPointerClick("filter_destination"),"Ordinary funnel click seats the carried cloth filter"))yield break;
            yield return TransferSettle();yield return TesterCaptureFrame("latest_transfer_filter");
            if(!TesterCaptureCheck(TransferPointerMove("tilt",.95f,true),"Actual canister handle reaches excess tilt"))yield break;
            yield return TransferSettle();float before=Float(Model.FuelTransferSnapshot(),"progress");yield return new WaitForSecondsRealtime(.3f);
            TesterCaptureCheck(actor.ActualTilt>.8f&&Float(Model.FuelTransferSnapshot(),"progress")==before,"Excess tilt has no progress or resource penalty");TransferRelease();yield return TransferSettle();
            if(!TesterCaptureCheck(TransferPointerMove("tilt",-.40f,true),"Real handle returns to moderate pouring angle"))yield break;
            yield return new WaitForSecondsRealtime(.85f);var pose=actor.Part("tilt").localToWorldMatrix;
            yield return TesterCaptureLatestFeedback("fuel_transfer",()=>{
                heldTransfer.OnPointerUp(heldTransferPointer);
                TesterCaptureCheck(ReferenceEquals(actor,activeFuelTransfer)&&actor.Part("tilt").localToWorldMatrix==pose,"F2 preserves the exact live canister pose when released during feedback");
            });
            TransferRelease();yield return TransferSettle();before=Float(Model.FuelTransferSnapshot(),"progress");yield return new WaitForSecondsRealtime(.25f);
            if(!TesterCaptureCheck(before>0&&before<1&&Float(Model.FuelTransferSnapshot(),"progress")==before,"Release preserves partial batch without automatic flow"))yield break;
            string save=Path.Combine(testerCaptureDirectory,"isolated-profile","latest-transfer-partial.json");Directory.CreateDirectory(Path.GetDirectoryName(save));
            if(!TesterCaptureCheck(Model.SaveGame(save),"Partial fuel preparation saves"))yield break;
            CloseModal();Destroy(fuelTransfer.gameObject);yield return null;
            if(!TesterCaptureCheck(Model.LoadGame(save),"Partial fuel preparation loads"))yield break;
            currentRoomId="basement";OpenSupplyWorkDetail(id,"basement");yield return TransferSettle();actor=activeFuelTransfer;
            if(!TesterCaptureCheck(Math.Abs(Float(Model.FuelTransferSnapshot(),"progress")-before)<.0001f&&TransferPointerMove("tilt",0,true),"Recreated actor restores partial batch and real handle resumes it"))yield break;
            float deadline=Time.realtimeSinceStartup+12,target=Mathf.Min(.88f,before+.12f);
            while(Float(Model.FuelTransferSnapshot(),"progress")<target&&Time.realtimeSinceStartup<deadline)yield return null;
            var stream=actor.GetComponentInChildren<LineRenderer>();
            if(!TesterCaptureCheck(stream!=null&&stream.enabled&&actor.CanFlow&&Vector3.Distance(stream.transform.TransformPoint(stream.GetPosition(stream.positionCount-1)),actor.Part("filter").position+actor.transform.up*.0011f)<.0002f,"Visible live stream ends precisely inside the seated filter"))yield break;
            yield return TesterCaptureFrame("latest_transfer_pouring");
            while(Float(Model.FuelTransferSnapshot(),"progress")<1&&Time.realtimeSinceStartup<deadline)yield return null;
            TransferRelease();yield return TransferSettle();
            if(!TesterCaptureCheck(Float(Model.FuelTransferSnapshot(),"progress")==1&&TransferPointerMove("tilt",-1),"Fill reaches its mark and real handle returns upright"))yield break;
            yield return TransferSettle();
            if(!TesterCaptureCheck(TransferPointerClick("cap"),"Ordinary parked-cap click picks it up after the canister returns upright"))yield break;
            yield return TransferSettle();
            if(!TesterCaptureCheck(actor.CarriedPart=="cap"&&TransferPointerClick("cap_destination"),"Ordinary nozzle click seats the returned cap on its thread"))yield break;
            yield return TransferSettle();
            if(!TesterCaptureCheck(actor.CarriedPart.Length==0&&Mathf.Abs(Float(Model.FuelTransferSnapshot(),"cap")-FuelTransferMechanism.CapThreadTravel)<.001f&&!Bool(Model.FuelTransferSnapshot(),"ready"),"A seated cap remains unsealed and cannot finish the fuel job"))yield break;
            if(!TesterCaptureCheck(TransferPointerMove("cap",-1),"Real clockwise orbit tightens the returned cap"))yield break;
            yield return TransferSettle();yield return TesterCaptureFrame("latest_transfer_ready");
            if(!TesterCaptureCheck(Bool(Model.FuelTransferSnapshot(),"ready")&&actor.CheckClearances()&&Int(Model.State,"minute")==minute&&Model.Energy==energy&&stocks==Json.Stringify(Get(Model.State,"resources")),"All fuel gestures and rejected tilt preserve game costs with safe geometry"))yield break;
            var baseline=TesterSupplyBaseline(id,"fuel_transfer");if(baseline==null)yield break;FinishFuelTransfer();yield return null;
            if(!TesterCaptureCheck(Bool(Model.FuelTransferSnapshot(),"done"),"Production fuel finish records completed batch")||!TesterSupplyMatches(baseline,id))yield break;
            TesterCaptureCheck(events==Json.Stringify(Get(Model.Content,"events"))&&List(Get(Model.Content,"events")).Count>0,"Transfer QA retains authored events");testerCaptureCounts["latest_fuel_transfer"]=1;
        }
        IEnumerator TesterCaptureLatestRations()
        {
            testerCaptureContext="latest/ration-crate-physical-job";string events=Json.Stringify(Get(TesterContent,"events"));
            LaunchTesterScenario("latest","ration_crate");testerCaptureScenarios++;
            if(!TesterCapturePanel("ration_crate")||!TesterCaptureCheck(activeRationCrate!=null&&!RoomOverlayActive,"Direct food work opens visible actual crate"))yield break;
            yield return RationSettle();var actor=activeRationCrate;var state=Model.RationCrateSnapshot();string id=Str(state,"job");
            if(!TesterCaptureCheck(actor.IsSettled&&Bool(state,"enabled")&&!Bool(state,"done")&&!Bool(state,"ready")&&Float(state,"lid")==0&&Float(state,"latch_left")==0&&Float(state,"latch_right")==0&&Enumerable.Range(0,3).All(i=>Str(state,"package_"+i)=="")&&Model.DayJobs().Any(j=>Str(j,"id")==id&&Float(Map(Get(j,"reward")),"food")>0),"Latest rations starts closed and unsorted with actual available food DayJob"))yield break;
            int minute=Int(Model.State,"minute");double energy=Model.Energy;string stocks=Json.Stringify(Get(Model.State,"resources"));
            yield return TesterCaptureFrame("latest_rations_closed");
            if(!TesterCaptureCheck(!RationPointerMove("lid",1)&&!RationPointerPlace(0,"stock",false)&&RationPointerMove("latch_left",1),"Closed crate blocks lid and hidden packages; actual left latch opens"))yield break;
            yield return RationSettle();
            if(!TesterCaptureCheck(!RationPointerMove("lid",1)&&RationPointerMove("latch_right",1),"Real right latch is required before lid"))yield break;
            yield return RationSettle();
            if(!TesterCaptureCheck(RationPointerMove("lid",.43f),"Real lid slides partially"))yield break;
            yield return RationSettle();string save=Path.Combine(testerCaptureDirectory,"isolated-profile","latest-rations-partial.json");Directory.CreateDirectory(Path.GetDirectoryName(save));
            if(!TesterCaptureCheck(Model.SaveGame(save),"Partial lid saves"))yield break;
            CloseModal();Destroy(rationCrate.gameObject);yield return null;
            if(!TesterCaptureCheck(Model.LoadGame(save),"Partial lid loads"))yield break;
            OpenRoom("storage");OpenSupplyWorkDetail(id,"storage");yield return RationSettle();actor=activeRationCrate;
            if(!TesterCaptureCheck(Math.Abs(Float(Model.RationCrateSnapshot(),"lid")-.43f)<.0001f&&RationPointerMove("lid",1),"Recreated crate restores exact partial lid and opens"))yield break;
            yield return RationSettle();yield return TesterCaptureFrame("latest_rations_open");
            string before=Json.Stringify(Model.RationCrateSnapshot());Vector3 origin=actor.Part("package_2").position;
            if(!TesterCaptureCheck(RationPointerPlace(2,"stock",true),"Rear package is dragged first to freely chosen stock tray"))yield break;
            yield return new WaitForSecondsRealtime(1.35f);
            TesterCaptureCheck(Vector3.Distance(actor.Part("package_2").position,origin)>.12f&&actor.CheckClearances(),"Free-choice drag physically lifts and transports package");RationRelease();yield return RationSettle();
            if(!TesterCaptureCheck(Str(Model.RationCrateSnapshot(),"package_2")=="stock","Placement accepts chosen tray without a fixed package destination"))yield break;
            before=Json.Stringify(Model.RationCrateSnapshot());
            if(!TesterCaptureCheck(RationPointerClick("package_2")&&actor.CarriedPackage==2,"An ordinary package click keeps it lifted after releasing the mouse"))yield break;
            yield return new WaitForSecondsRealtime(.4f);var carriedPose=actor.Part("package_2").localToWorldMatrix;
            yield return TesterCaptureLatestFeedback("ration_crate",()=>{
                TesterCaptureCheck(ReferenceEquals(actor,activeRationCrate)&&actor.CarriedPackage==2&&actor.Part("package_2").localToWorldMatrix==carriedPose,"F2 retains the same click-carried package without dropping or committing it");
            });
            if(!TesterCaptureCheck(actor.CarriedPackage==2&&RationPointerClick("stock_destination"),"After feedback the second ordinary click targets the stock tray"))yield break;
            yield return RationSettle();
            if(!TesterCaptureCheck(actor.CarriedPackage==-1&&before==Json.Stringify(Model.RationCrateSnapshot())&&stocks==Json.Stringify(Get(Model.State,"resources")),"Repeated placement is idempotent and leaves supplies unchanged"))yield break;
            if(!TesterCaptureCheck(RationPointerPlace(0,"reject",true),"A different package is freely chosen for separate tray and lifted for F2"))yield break;
            yield return new WaitForSecondsRealtime(.45f);var pose=actor.Part("package_0").localToWorldMatrix;
            yield return TesterCaptureLatestFeedback("ration_crate",()=>{
                heldRation.OnPointerUp(heldRationPointer);
                TesterCaptureCheck(ReferenceEquals(actor,activeRationCrate)&&actor.Part("package_0").localToWorldMatrix==pose,"F2 preserves same lifted package when mouse releases during feedback");
            });
            RationRelease();yield return RationSettle();
            if(!TesterCaptureCheck(Str(Model.RationCrateSnapshot(),"package_0")=="reject"&&Model.SaveGame(save),"Resumed package places once and partial sorting saves"))yield break;
            CloseModal();Destroy(rationCrate.gameObject);yield return null;
            if(!TesterCaptureCheck(Model.LoadGame(save),"Partial sorting loads"))yield break;
            OpenRoom("storage");OpenSupplyWorkDetail(id,"storage");yield return RationSettle();actor=activeRationCrate;
            if(!TesterCaptureCheck(Str(Model.RationCrateSnapshot(),"package_0")=="reject"&&Str(Model.RationCrateSnapshot(),"package_2")=="stock"&&RationPointerClick("package_1")&&actor.CarriedPackage==1&&RationPointerClick("stock_destination"),"Freely chosen sorted slots survive fresh actor and ordinary two-click placement sorts the last package"))yield break;
            yield return RationSettle();
            before=Json.Stringify(Model.RationCrateSnapshot());if(!TesterCaptureCheck(RationPointerClick("package_2")&&actor.CarriedPackage==2&&RationPointerClick("reject_destination"),"Already sorted package can be picked again and aimed at the full separate tray"))yield break;
            yield return RationSettle();yield return TesterCaptureFrame("latest_rations_sorted");
            if(!TesterCaptureCheck(before==Json.Stringify(Model.RationCrateSnapshot()),"Full separate tray preserves previous placement without changing resources"))yield break;
            if(!TesterCaptureCheck(RationPointerMove("lid",-1),"Actual crate lid closes"))yield break;
            yield return RationSettle();
            if(!TesterCaptureCheck(RationPointerMove("latch_left",-1),"Actual left latch closes"))yield break;
            yield return RationSettle();
            if(!TesterCaptureCheck(RationPointerMove("latch_right",-1),"Actual right latch closes"))yield break;
            yield return RationSettle();yield return TesterCaptureFrame("latest_rations_ready");
            if(!TesterCaptureCheck(Bool(Model.RationCrateSnapshot(),"ready")&&actor.CheckClearances()&&Int(Model.State,"minute")==minute&&Model.Energy==energy&&stocks==Json.Stringify(Get(Model.State,"resources")),"All crate gestures, persistence and wrong moves preserve game costs and clearances"))yield break;
            var baseline=TesterSupplyBaseline(id,"ration_crate");if(baseline==null)yield break;FinishRationCrate();yield return null;
            if(!TesterCaptureCheck(Bool(Model.RationCrateSnapshot(),"done"),"Production food finish records completed batch")||!TesterSupplyMatches(baseline,id))yield break;
            TesterCaptureCheck(events==Json.Stringify(Get(Model.Content,"events"))&&List(Get(Model.Content,"events")).Count>0,"Ration QA retains authored events");testerCaptureCounts["latest_ration_crate"]=1;
        }
    }
}

