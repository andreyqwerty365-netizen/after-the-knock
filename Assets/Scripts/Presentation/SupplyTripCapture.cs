using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        void MainlineCaptureSupplyTripPreview(string plan)
        {
            string info=string.Join("\n",modalUI.GetComponentsInChildren<Text>().Select(t=>t.text));
            var cost=SupplyTripSystem.Cost();
            MainlinePresentationFixture.Need(SupplyTripSystem.Duration==90&&Float(cost,"food")==1&&Float(cost,"water")==1&&cost.Count==2&&info.Contains("90 минут")&&info.Contains("На дорогу: "+StockText(cost,true)),"supply chooser displays the actual ninety-minute duration and one food/one water road cost");
            MainlinePresentationFixture.Need(SupplyTripPreparationSystem.Plan(Model.State)==plan,"real supply plan selection: "+plan);
            string water=plan=="careful"?"3":"2";
            MainlinePresentationFixture.Need(info.Contains("3 еды, "+water+" воды, 1 лекарство")&&info.Contains("усталость +"+(plan=="salvage"?26:18)),"selected supply preview displays its exact loot and fatigue: "+plan);
            if(plan=="careful")MainlinePresentationFixture.Need(info.Contains("Защитная стяжка")&&info.Contains("дополнительно 1 материал")&&Float(SupplyTripPreparationSystem.Cost(Model.State),"materials")==1,"careful preview includes its additional material cost and water reward");
            else if(plan=="salvage")MainlinePresentationFixture.Need(info.Contains("Поднять добавочный груз")&&info.Contains(SupplyTripPreparationSystem.Wet(Model.State)?"1 материал из-за мокрого настила":"2 материала")&&SupplyTripPreparationSystem.Cost(Model.State).Count==0,"salvage preview uses the actual wet/dry material reward without extra equipment cost");
            else MainlinePresentationFixture.Need(info.Contains("Проверенный минимум")&&SupplyTripPreparationSystem.Cost(Model.State).Count==0,"steady preview has no additional equipment cost");
        }
        IEnumerator CaptureSupplyTripProof(string directory)
        {
            var prior=AfterTheKnock.D.Clone(Model.State);
            try
            {
                MainlinePresentationFixture.Work(Model,"pavel_useful");
                var flags=Map(Get(Model.State,"flags"));flags["mainline_pharmacy_verified"]=true;
                flags["mainline_host_waiting"]=false;flags["mainline_operation_active"]=false;flags["story_supply_plan"]="steady";
                var actor=Npc("lev");actor["health"]=90d;actor["fatigue"]=10d;actor["trust"]=80d;
                MainlinePresentationFixture.Need(SupplyTripSystem.Problem(Model.State,Model.Content,"lev")=="","pharmacy-done checkpoint has a free known supplier");
                Refresh();yield return MainlineCaptureGoPoint("storage");OpenStorage();yield return null;
                for(int guide=0;guide<4&&modalKind=="guide";guide++){MainlineCaptureClick("Guide close");yield return new WaitForSecondsRealtime(.4f);}
                MainlineCaptureClick("Choice: Короткая вылазка за припасами");yield return null;
                MainlineCaptureSupplyTripPreview("steady");
                foreach(string plan in new[]{"careful","salvage","steady"})
                {MainlineCaptureClick("Supply plan: "+plan);yield return null;MainlineCaptureSupplyTripPreview(plan);}
                yield return MainlineCaptureFrame(directory,"supply_trip_prepare");
                foreach(string blocked in new[]{"isolated","away","busy","operation"})
                {
                    actor=Npc("lev");actor["status"]=blocked=="isolated"?"isolated":blocked=="away"?"away":"resident";actor["current_task"]=blocked=="busy"?"rest":"";flags["mainline_operation_active"]=blocked=="operation";
                    OpenSupplyTripPrepare("lev");yield return null;
                    var disabled=MainlineCaptureButton("Supply trip choice: lev");
                    MainlinePresentationFixture.Need(disabled==null||!disabled.interactable,"blocked actor cannot be dispatched through UI: "+blocked);
                    string before=Json.Stringify(Model.State);var refused=Model.Perform("supply_trip_start",Payload("npc","lev"));
                    MainlinePresentationFixture.Need(!refused.Ok&&before==Json.Stringify(Model.State),"blocked supply dispatch has no side effects: "+blocked);
                }
                actor["status"]="resident";actor["current_task"]="";flags["mainline_operation_active"]=false;
                int npcOpenedAt=AfterTheKnock.C.Now(Model.State);string npcStage=Str(Map(Get(Model.State,"mainline_state")),"stage");
                CloseModal();yield return MainlineCaptureGoPoint(Str(Npc("lev"),"location"));CloseModal();OpenNpc("lev");yield return null;
                MainlinePresentationFixture.Need(modalKind=="night_resident"&&AnswerVisible("Обычный разговор оставлю до утра."),"night checkpoint honestly defers the ordinary resident conversation");
                foreach(string removed in new[]{"Choice: Поручения и отдых","Choice: Поручить работу","Choice: Короткая вылазка за припасами"})
                    MainlinePresentationFixture.Need(MainlineCaptureButton(removed)==null,"NPC conversation contains no duty or supply crosslink: "+removed);
                MainlineCaptureClick("Choice: Вернуться");yield return null;
                MainlinePresentationFixture.Need(AfterTheKnock.C.Now(Model.State)==npcOpenedAt&&Str(Map(Get(Model.State,"mainline_state")),"stage")==npcStage,"night resident close preserves the supply checkpoint and game time");
                yield return MainlineCaptureGoPoint("storage");OpenStorage();yield return null;
                MainlineCaptureClick("Choice: Короткая вылазка за припасами");yield return null;
                MainlineCaptureClick("Supply plan: careful");yield return null;MainlineCaptureSupplyTripPreview("careful");
                MainlinePresentationFixture.Need(MainlineCaptureButton("Supply trip choice: lev")?.interactable==true,"storage roster permits the actual known supplier");
                yield return MainlineCaptureFrame(directory,"supply_trip_lev_storage_choice");
                var stock=Map(Get(Model.State,"resources"));double food=Float(stock,"food"),water=Float(stock,"water"),medicine=Float(stock,"medicine"),materials=Float(stock,"materials");int started=AfterTheKnock.C.Now(Model.State);
                MainlineCaptureClick("Supply trip choice: lev");yield return null;
                MainlinePresentationFixture.Need(Str(Npc("lev"),"status")=="away"&&Str(Npc("lev"),"current_task")=="expedition","actual dispatch makes the real supplier unavailable");
                var task=List(Get(Model.State,"tasks")).Select(Map).Single(SupplyTripSystem.IsSupplyTrip);
                MainlinePresentationFixture.Need(Int(task,"finish_at")==started+90&&Str(task,"supply_plan")=="careful"&&!task.ContainsKey("prepared_return")&&Map(Get(Model.State,"pending_event")).Count==0,"real task stamps the selected plan, ninety-minute deadline and no legacy returning encounter");
                MainlinePresentationFixture.Need(Float(stock,"food")==food-1&&Float(stock,"water")==water-1&&Float(stock,"materials")==materials-1,"dispatch costs match the stated road supplies and protective equipment");
                int departureLeft=Int(task,"finish_at")-AfterTheKnock.C.Now(Model.State);
                MainlinePresentationFixture.Need(AfterTheKnock.C.Now(Model.State)==started+3&&departureLeft==87,"three preparation minutes count toward the ninety-minute deadline");
                string departure=string.Join("\n",modalUI.GetComponentsInChildren<Text>().Select(t=>t.text));
                MainlinePresentationFixture.Need(departure.Contains(Str(Npc("lev"),"name"))&&departure.Contains("через "+departureLeft+" мин")&&departure.Contains("В пути к аптечному посту")&&!departure.Contains("3 еды")&&MainlineCaptureButton("Supply plan: careful")==null,"departure shows only the dispatched supplier, status and actual remaining ETA");
                OpenSupplyTripPrepare();yield return null;
                MainlinePresentationFixture.Need(MainlineCaptureButton("Supply trip choice: lev")==null&&MainlineCaptureButton("Supply plan: careful")==null&&modalUI.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("через "+departureLeft+" мин")),"reopening in-flight supplies keeps status without redispatch or preparation menus");
                string save=Path.Combine(directory,"supply-trip-inflight-isolated.json");
                MainlinePresentationFixture.Need(Model.SaveGame(save)&&Model.LoadGame(save),"isolated real in-flight save/load succeeds");
                MainlinePresentationFixture.Need(Str(Npc("lev"),"status")=="away"&&List(Get(Model.State,"tasks")).Select(Map).Any(t=>SupplyTripSystem.IsSupplyTrip(t)&&Str(t,"supply_plan")=="careful"),"in-flight actor, subtype and selected preparation survive actual load");
                CloseModal();Refresh();yield return MainlineCaptureGoPoint("clock");
                MainlinePresentationFixture.Need(AfterTheKnock.C.Now(Model.State)<started+90,"supplier remains away before waiting");
                yield return MainlineCaptureFrame(directory,"supply_trip_clock_wait");
                MainlineCaptureClick("Clock wait for supply trip");yield return null;
                MainlinePresentationFixture.Need(AfterTheKnock.C.Now(Model.State)==started+90,"real clock waiting reaches the exact task deadline");
                MainlinePresentationFixture.Need(Str(Npc("lev"),"status")=="resident"&&Str(Npc("lev"),"current_task")==""&&!List(Get(Model.State,"tasks")).Select(Map).Any(SupplyTripSystem.IsSupplyTrip),"same NPC returns through ordinary game time rather than direct TaskSystem.Finish");
                stock=Map(Get(Model.State,"resources"));MainlinePresentationFixture.Need(Float(stock,"food")==food+2&&Float(stock,"water")==water+2&&Float(stock,"medicine")==medicine+1&&Float(stock,"materials")==materials-1,"actual timed return pays exactly the selected protective plan's displayed net supplies");
                MainlinePresentationFixture.Need(Str(Model.State,"visitor")==""&&Map(Get(Model.State,"pending_event")).Count==0,"actual return introduces no legacy guest or mimic");
                File.WriteAllText(Path.Combine(directory,"supply-trip-proof.json"),Json.Stringify(AfterTheKnock.C.Obj("actor","lev","duration",90,"plan","careful","previewed_plans",3,"save_load",true,"storage_entry",true,"npc_night_window",true,"npc_supply_crosslinks",false,"real_clock_wait",true,"blocked_states",4)));
                Debug.Log("SUPPLY_TRIP_WORLD_OK: storage dispatch, three honest plan previews, protective cost/reward, isolated save/load and real clock return without NPC crosslinks or legacy guests");
            }
            finally
            {
                CloseModal();Model.State.Clear();foreach(var pair in prior)Model.State[pair.Key]=pair.Value;Refresh();
            }
        }
    }
}
