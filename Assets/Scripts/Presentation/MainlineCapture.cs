using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    // Checkpoints accelerate presentation checks; every displayed decision uses GameModel.Perform.
    public static class MainlinePresentationFixture
    {
        public static void Need(bool value,string reason)
        {if(!value)throw new InvalidOperationException("MAINLINE_PRESENTATION_FAIL: "+reason);}
        static void Perform(GameModel model,string action,Dictionary<string,object> args=null)
        {var result=model.Perform(action,args);Need(result.Ok,action+": "+result.Message);}
        public static void Opening(GameModel model)
        {
            Need(MainlineSystem.Definition(model.Content).Count>0,"canonical mainline data is loaded");
            model.NewGame();Perform(model,"opening_start",C.Obj("manual_cycle",true));Perform(model,"mainline_start");
            Perform(model,"prologue_tune",C.Obj("value",.64d));Perform(model,"prologue_signal",C.Obj("seconds",1.5d));Perform(model,"prologue_reply");
            Perform(model,"prologue_step",C.Obj("index",1));Perform(model,"prologue_latch",C.Obj("operation","pin"));
            Perform(model,"prologue_latch",C.Obj("operation","turn","delta",55d));Perform(model,"prologue_latch",C.Obj("operation","turn","delta",55d));
            Perform(model,"prologue_latch",C.Obj("operation","slide"));Perform(model,"prologue_open",C.Obj("delta",55d));
            Perform(model,"prologue_step",C.Obj("index",2));Perform(model,"prologue_step",C.Obj("index",3));
            Perform(model,"opening_check_water");Perform(model,"opening_check_fuel");Perform(model,"opening_generator_start");
            Perform(model,"opening_bunker_contact");Perform(model,"opening_arrive");
            Need(model.MainlineEnabled&&D.B(C.M(model.State,"flags"),"opening_arrival_reported"),"authored opening reports arrival");
        }
        static void Checkpoint(GameModel model,int day,int minute,string stage)
        {
            var state=model.State;var flags=C.M(state,"flags");state["day"]=day;state["minute"]=minute;
            state["visitor"]="";state["pending_event"]=C.Obj();state["tasks"]=new List<object>();
            flags["opening_complete"]=true;flags["opening_visitor_resolved"]=true;flags["cycle_phase"]=minute>=1200||minute<480?"night":"morning";
            flags["energy"]=10d;flags["energy_limit"]=10d;flags["energy_day"]=day;flags["next_energy_penalty"]=0d;
            flags["generator_started"]=true;flags["house_condition"]=100d;flags["window_closed"]=true;flags["neighbor_closed"]=true;
            flags["mainline_operation_active"]=false;state["generator"]=100d;state["ending"]="";state["ending_reason"]="";
            C.M(state,"player")["health"]=100d;C.M(state,"player")["fatigue"]=20d;
            foreach(string resource in C.M(state,"resources").Keys.ToArray())C.M(state,"resources")[resource]=100d;
            foreach(var item in C.L(model.Content,"events").Select(D.Map).Where(e=>D.I(e,"day")<=day))flags["event_"+D.S(item,"id")]=true;
            foreach(var npc in ModernizationSystem.AllEntities(state)){npc["current_task"]="";npc["room_slot"]="";}
            var progress=C.M(state,"mainline_state");progress["stage"]=stage;progress["last_text"]="";progress["status"]="active";
            Need(MainlineSystem.Validate(state,model.Content),"checkpoint retains a valid mainline state");
        }
        public static void Radio(GameModel model)=>Checkpoint(model,2,480,"bunker_windows");
        static void AgreeFixtureResidence(GameModel model,string id)
        {
            if(id!="lev"&&id!="nina"&&id!="pavel")return;
            ResidenceAgreementSystem.RecordDecision(model.State,id,"door_admit");
            C.M(model.State,"flags")["mainline_contact_"+id]=true;
        }
        public static void Host(GameModel model,string stage)
        {Checkpoint(model,stage=="host_first"?3:4,1200,stage);var flags=C.M(model.State,"flags");flags["mainline_upper_route_available"]=true;flags["mainline_host_met"]=true;foreach(string id in new[]{"vera","lev","nina"}){C.Npc(model.State,id)["status"]="resident";AgreeFixtureResidence(model,id);}}
        public static void LateHost(GameModel model,string id,bool expired=false)
        {
            var stage=C.L(MainlineSystem.Definition(model.Content),"stages").Select(D.Map).First(s=>D.S(s,"id")==id);
            var action=C.L(stage,"actions").Select(D.Map).First();int day=Math.Max(D.I(stage,"day_min"),D.I(action,"at_day"));
            int minute=id=="enforce_contract"?108:id=="after_round"?1140:Math.Max(1200,D.I(action,"at_minute"));Checkpoint(model,day,minute,id);C.M(model.State,"mainline_state")["completed"]=new List<object>();
            var flags=C.M(model.State,"flags");foreach(var key in C.L(stage,"requires").Concat(C.L(action,"requires")))flags[Convert.ToString(key)]=true;
            foreach(string person in new[]{"vera","nina","lev","pavel","denis","mikhail","olga"}){MainlineSystem.UpdatePerson(model.State,person,C.Obj("status","resident","location","kitchen","current_task",""));AgreeFixtureResidence(model,person);}
            flags["mainline_trial_deadline"]=C.Now(model.State)+(expired?-1:60);flags["mainline_return_deadline"]=13*1440+120;
            RoomPlacementSystem.Normalize(model.State,model.Content);MainlineSystem.Tick(model.State,model.Content);
        }
        public static void Work(GameModel model,string id)
        {
            var stage=C.L(MainlineSystem.Definition(model.Content),"stages").Select(D.Map).First(s=>D.S(s,"id")==id);var action=C.L(stage,"actions").Select(D.Map).First();
            int day=Math.Max(D.I(stage,"day_min"),D.I(action,"at_day")),minute=D.B(stage,"night_only")?1200:480;
            switch(id){case "bunker_entrance":minute=1320;break;case "denis_evidence":minute=1380;break;case "bunker_supplies":minute=1420;break;case "rescue_return":minute=1428;break;case "nina_injury":day=14;minute=108;break;}
            minute=Math.Max(minute,D.I(action,"at_minute"));Checkpoint(model,day,minute,id);C.M(model.State,"mainline_state")["completed"]=new List<object>();model.State["mainline_work_state"]=C.Obj();
            var flags=C.M(model.State,"flags");flags["mainline_host_deferred"]=false;flags["mainline_host_waiting"]=false;flags["mainline_rescue_lateness"]=0;flags.Remove("mainline_rescue_appointment_at");
            foreach(var key in C.L(stage,"requires").Concat(C.L(action,"requires")))flags[Convert.ToString(key)]=true;
            foreach(string person in new[]{"vera","lev","nina","pavel","mark","denis","mikhail","olga"})
            {MainlineSystem.UpdatePerson(model.State,person,C.Obj("status","resident","location","kitchen","current_task","","health",80d,"fatigue",20d));AgreeFixtureResidence(model,person);flags["visitor_identified_"+person]=true;flags["mainline_contact_"+person]=true;}
            if(id=="mark_body"){C.Npc(model.State,"mark")["status"]="dead";C.Npc(model.State,"mark")["location"]="outside";}
            flags["mainline_operation_active"]=new[]{"bunker_entrance","denis_evidence","bunker_supplies","rescue_return"}.Contains(id);flags["mainline_rescue_started"]=D.B(flags,"mainline_operation_active");
            flags["mainline_trial_deadline"]=C.Now(model.State)+60;flags["mainline_return_deadline"]=13*1440+120;
            RoomPlacementSystem.Normalize(model.State,model.Content);MainlineSystem.Tick(model.State,model.Content);
            var option=MainlineSystem.Options(model.State,stage).First();Need(MainlineSystem.ActionProblem(model.State,stage,option,D.S(option,"room",D.S(stage,"room")),model.Content)=="","physical work checkpoint is available: "+id);
        }
        public static void RescueContract(GameModel model)
        {
            Checkpoint(model,13,1320,"rescue_contract");var flags=C.M(model.State,"flags");
            C.M(model.State,"mainline_state")["completed"]=new List<object>();
            // Earlier preparations are a fixture; the contract and the entire return are real actions.
            foreach(var stage in C.L(MainlineSystem.Definition(model.Content),"stages").Select(D.Map))
            {
                if(D.S(stage,"id")=="rescue_contract")break;
                var first=C.L(stage,"actions").Select(D.Map).FirstOrDefault();if(first==null)continue;
                foreach(var pair in C.M(D.Clone(first),"flags"))flags[pair.Key]=pair.Value;
            }
            foreach(string id in new[]{"vera","lev","nina","pavel"})
            {var npc=C.Npc(model.State,id);npc["status"]="resident";npc["location"]="kitchen";npc["current_task"]="";npc["health"]=80d;npc["fatigue"]=20d;AgreeFixtureResidence(model,id);}
            C.Npc(model.State,"mark")["status"]="dead";C.Npc(model.State,"mark")["location"]="outside";
            RoomPlacementSystem.Normalize(model.State,model.Content);
            Need(MainlineSystem.ActionProblem(model.State,MainlineSystem.Stage(model.State,model.Content),FirstAction(model),"door",model.Content)=="","rescue checkpoint satisfies the actual contract prerequisites");
        }
        public static Dictionary<string,object> FirstAction(GameModel model)
        {return C.L(MainlineSystem.Stage(model.State,model.Content),"actions").Select(D.Map).First();}
        public static string ActionButton(GameModel model)
        {return "Mainline action: "+D.S(MainlineSystem.Stage(model.State,model.Content),"id")+":"+D.S(FirstAction(model),"id");}
        public static void ConfirmFinished(GameModel model)
        {
            var flags=C.M(model.State,"flags");var progress=C.M(model.State,"mainline_state");
            Need(D.S(model.State,"ending")=="mainline_round"&&D.S(progress,"status")=="completed","UI decisions reach the actual mainline ending");
            Need(D.B(flags,"mainline_three_rescued")&&D.B(flags,"mainline_earned_rest_enforced")&&D.B(flags,"mainline_round_finished"),"rescue, contract and final decision are recorded");
            Need(C.IsResident(ModernizationSystem.Entity(model.State,"denis"))&&D.S(C.Npc(model.State,"pavel"),"status")=="refused"&&D.B(flags,"mainline_pavel_expelled"),"Denis is home and Pavel has been expelled");
            Need(MainlineSystem.Validate(model.State,model.Content),"completed mainline state validates");
        }
    }

    public sealed partial class ShelterView
    {
        bool mainlineCaptureException;
        void MainlineCaptureLog(string message,string trace,LogType type)
        {if(type==LogType.Exception)mainlineCaptureException=true;}
        public IEnumerator CaptureMainline(string directory)
        {
            Directory.CreateDirectory(directory);mainlineCaptureException=false;Application.logMessageReceived+=MainlineCaptureLog;
            var routines=new Stack<IEnumerator>();routines.Push(MainlineCaptureSteps(directory));
            while(routines.Count>0)
            {
                bool next=false;object current=null;Exception failure=null;
                try{next=routines.Peek().MoveNext();if(next)current=routines.Peek().Current;}catch(Exception error){failure=error;}
                if(failure!=null||mainlineCaptureException)
                {
                    File.WriteAllText(Path.Combine(directory,"capture-failure.json"),Json.Stringify(new Dictionary<string,object>{{"error",failure?.ToString()??"Unity logged an exception"},{"state",Model.State},{"focus",FocusId}}));
                    Debug.LogError("MAINLINE_CAPTURE_FAIL: "+(failure?.ToString()??"Unity logged an exception"));
                    Application.logMessageReceived-=MainlineCaptureLog;Application.Quit(1);yield break;
                }
                if(!next){routines.Pop();continue;}if(current is IEnumerator child)routines.Push(child);else yield return current;
            }
            Application.logMessageReceived-=MainlineCaptureLog;
        }
        Button MainlineCaptureButton(string name)=>CaptureButton(name)??modalUI?.GetComponentsInChildren<Button>().SingleOrDefault(b=>b.name.StartsWith(name+" · ",StringComparison.Ordinal));
        void MainlineCaptureClick(string name)
        {
            var button=MainlineCaptureButton(name);MainlinePresentationFixture.Need(button!=null&&button.interactable,"available UI action "+name);
            MainlinePresentationFixture.Need(CaptureClick(button.gameObject),"real pointer reaches "+name);
        }
        void MainlineCaptureLayout()
        {
            Canvas.ForceUpdateCanvases();MainlinePresentationFixture.Need(modalUI!=null,"mainline overlay is open");
            var scroll=modalUI.GetComponentInChildren<ScrollRect>();var fitted=modalUI.GetComponentInChildren<ConversationPanelLayout>();var viewport=scroll!=null?scroll.viewport:modalBody.parent as RectTransform;
            MainlinePresentationFixture.Need(viewport!=null&&viewport.rect.height>50&&(scroll!=null||fitted!=null&&!fitted.ContentOverflow),"mainline text has a usable scroll or fitted dialogue viewport");
            var corners=new Vector3[4];viewport.GetWorldCorners(corners);
            MainlinePresentationFixture.Need(corners.All(p=>p.x>=-1&&p.x<=Screen.width+1&&p.y>=-1&&p.y<=Screen.height+1),"mainline reading viewport fits the screen");
            foreach(var button in modalUI.GetComponentsInChildren<Button>())MainlinePresentationFixture.Need(button.GetComponent<RectTransform>().rect.height>=34,"button target height: "+button.name);
        }
        IEnumerator MainlineCaptureFrame(string directory,string name)
        {
            yield return new WaitForSecondsRealtime(.2f);MainlineCaptureLayout();
            var scroll=modalUI.GetComponentInChildren<ScrollRect>();if(scroll!=null)scroll.verticalNormalizedPosition=1;Canvas.ForceUpdateCanvases();
            var path=Path.Combine(directory,name+".png");CaptureBasementFrame(path);var image=new Texture2D(2,2);
            MainlinePresentationFixture.Need(image.LoadImage(File.ReadAllBytes(path))&&image.width==Screen.width&&image.height==Screen.height,"captured frame dimensions: "+name);
            Destroy(image);Debug.Log("MAINLINE_FRAME_OK: "+name+" "+Screen.width+"x"+Screen.height);
        }
        IEnumerator MainlineCaptureGoPoint(string room)
        {
            if(MainlineOperationSceneActive){CloseModal();OpenMainlineOperationScene();yield return null;MainlinePresentationFixture.Need(WorldMainlinePlace(room),"operation uses its real outside scene: "+room);yield break;}
            CloseModal();ReturnToCorridor();
            if(IsRoom(room)){World.FocusDoorForCapture(room);SelectObject(room);yield return new WaitForSecondsRealtime(1.2f);OpenMainlinePoint(room);}
            else{World.FocusPointForCapture(room);SelectObject(room);yield return new WaitForSecondsRealtime(.45f);}
            for(int guide=0;guide<4&&modalKind=="guide";guide++)
            {MainlineCaptureClick("Guide close");yield return new WaitForSecondsRealtime(.5f);}
            MainlinePresentationFixture.Need(modalKind!="guide","world point guide has been read and confirmed: "+room);
            Debug.Log("MAINLINE_POINT_READY: "+room+" focus="+FocusId+" modal="+modalKind+" current_room="+currentRoomId+" visitor="+ExteriorVisitorId);
            yield return null;
        }
        IEnumerator MainlineCaptureHost(string directory,string stageId)
        {
            MainlinePresentationFixture.Host(Model,stageId);Refresh();yield return MainlineCaptureGoPoint("door");
            MainlinePresentationFixture.Need(ExteriorVisitorId=="host"&&activePortrait!=null,"authored host is actually visible through the door");
            int before=(Int(Model.State,"day")-1)*1440+Int(Model.State,"minute");
            yield return MainlineCaptureFrame(directory,stageId+"_real_door");
            yield return ReadLateHostPages();
            MainlineCaptureClick(MainlinePresentationFixture.ActionButton(Model));yield return null;
            yield return DrivePhysicalMainlineCapture();
            MainlinePresentationFixture.Need((Int(Model.State,"day")-1)*1440+Int(Model.State,"minute")==before+(stageId=="host_first"?15:10),"authored host time is committed only once");
            MainlinePresentationFixture.Need(!Bool(Map(Get(Model.State,"flags")),"host_admitted")&&Str(Model.State,"ending")=="","authored conversation cannot trigger legacy host admission ending");
        }
        IEnumerator MainlineCaptureSteps(string directory)
        {
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(1);
            MainlinePresentationFixture.Opening(Model);MainlinePresentationFixture.Radio(Model);BeginGame();Refresh();yield return MainlineCaptureGoPoint("radio");
            MainlineCaptureClick(MainlinePresentationFixture.ActionButton(Model));yield return null;
            yield return DrivePhysicalMainlineCapture();
            MainlinePresentationFixture.Need(Str(Map(Get(Model.State,"mainline_state")),"stage")=="early_facts"&&AnswerVisible("Денис"),"radio pointer advances and shows the honest reply");
            yield return MainlineCaptureFrame(directory,"mainline_radio_result_1920");
            var earlyFlags=AfterTheKnock.C.M(Model.State,"flags");
            foreach(string key in new[]{"event_arrival_mark_d2","campaign_arrival_arrival_mark_d2","mainline_contact_mark","visitor_identified_mark"})earlyFlags.Remove(key);
            AfterTheKnock.C.L(AfterTheKnock.C.M(Model.State,"campaign_state"),"claimed_arrivals").Remove("arrival_mark_d2");
            foreach(string id in new[]{"lev","nina"}){var helper=AfterTheKnock.C.Npc(Model.State,id);helper["status"]="resident";helper["current_task"]="";helper["location"]="infirmary";}
            var mark=AfterTheKnock.C.Npc(Model.State,"mark");mark["status"]="outside";mark["location"]="outside";mark["current_task"]="";
            Refresh();OpenMainlinePlan();yield return null;
            MainlinePresentationFixture.Need(AnswerVisible("20:00")&&AnswerVisible("лазарете")&&Bool(Model.MainlineSnapshot(),"can_wait"),"early plan explains the door meeting and later infirmary");
            yield return MainlineCaptureFrame(directory,"early_facts_wait_plan");
            yield return MainlineCaptureGoPoint("clock");
            MainlineCaptureClick("Clock wait for mainline");Refresh();OpenMainlinePlan();yield return null;
            MainlinePresentationFixture.Need(Str(Model.State,"visitor")=="mark"&&Str(Model.MainlineSnapshot(),"next_room")=="door","real wait reaches Mark and redirects next step to door");
            MainlinePresentationFixture.Need(MainlineCaptureButton("Choice: Дождаться назначенного времени")==null,"door plan has no unusable waiting button");
            yield return MainlineCaptureFrame(directory,"early_facts_guest_plan");
            MainlinePresentationFixture.Need(MainlineCaptureButton("Mainline next step")==null,"B cannot execute the next story scene");
            yield return MainlineCaptureGoPoint("door");
            MainlinePresentationFixture.Need(FocusId=="door"&&ExteriorVisitorId=="mark","physical door opens actual guest encounter");
            MainlinePresentationFixture.Need(Model.Perform("door_admit").Ok,"real admission command accepts Mark");
            yield return MainlineCaptureGoPoint("infirmary");
            foreach(string helperId in new[]{"lev","nina"})
            {CloseModal();MainlinePresentationFixture.Need(CaptureClick(CaptureNode("Resident in room: "+helperId)),"actual resident click opens current interview at night");yield return null;var clue=MainlineSystem.ClueOptions(Model.State,Model.MainlineSnapshot(),helperId).First();MainlineCaptureClick("Choice: "+Str(clue,"text"));yield return null;CloseModal();}
            OpenJournal();yield return null;if(modalKind=="guide"){MainlineCaptureClick("Guide close");yield return null;}
            MainlineCaptureClick("Journal compare early facts");yield return null;
            MainlinePresentationFixture.Need(Bool(Map(Get(Model.State,"flags")),"mainline_clues_compared"),"two actual-room interviews are compared through the journal button");
            OpenMainlinePoint("infirmary");yield return null;
            MainlinePresentationFixture.Need(FocusId=="mainline:infirmary","physical infirmary enables the prepared medical action");
            yield return MainlineCaptureFrame(directory,"early_facts_infirmary_action");
            MainlineCaptureClick(MainlinePresentationFixture.ActionButton(Model));yield return null;
            yield return DrivePhysicalMainlineCapture();
            MainlinePresentationFixture.Need(Str(Model.MainlineSnapshot(),"id")=="upper_route","actual infirmary UI completes early facts and advances");
            yield return MainlineCaptureFrame(directory,"early_facts_completed");
            Debug.Log("EARLY_FACTS_PLAYER_OK: real night wait, guest plan pointer to door, admission command, infirmary plan pointer and actual completion; 4 frames");
            yield return MainlineCaptureHost(directory,"host_first");yield return MainlineCaptureHost(directory,"pharmacy_hint");
            Debug.Log("MAINLINE_HOST_WORLD_OK: physical closed-door host portrait, pages and single time commitment; no legacy ending");
            yield return CaptureLateHostProof(directory);
            yield return CaptureLateGameplayProof(directory);
            yield return CaptureSupplyTripProof(directory);
            MainlinePresentationFixture.RescueContract(Model);Refresh();yield return MainlineCaptureGoPoint("door");
            if(Bool(Model.MainlineSnapshot(),"world_host"))yield return ReadLateHostPages();
            MainlineCaptureClick(MainlinePresentationFixture.ActionButton(Model));yield return null;
            yield return DrivePhysicalMainlineCapture();
            Screen.SetResolution(1280,800,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);
            yield return MainlineCaptureGoPoint("map");
            MainlinePresentationFixture.Need(Str(Model.MainlineSnapshot(),"id")=="rescue_departure","signed contract leads to the actual departure map");
            yield return MainlineCaptureFrame(directory,"mainline_rescue_map_1280");
            bool denisCaptured=false;int decisions=1;
            while(Str(Model.State,"ending")==""&&decisions<24)
            {
                var stage=Model.MainlineSnapshot();string stageId=Str(stage,"id"),actionName=MainlinePresentationFixture.ActionButton(Model);
                bool wait=List(Get(stage,"actions")).Select(Map).All(a=>!Bool(a,"available"));
                if(wait)
                {
                    int before=(Int(Model.State,"day")-1)*1440+Int(Model.State,"minute");
                    yield return MainlineCaptureGoPoint("clock");MainlineCaptureClick("Clock wait for mainline");Refresh();decisions++;yield return null;
                    int after=(Int(Model.State,"day")-1)*1440+Int(Model.State,"minute");
                    MainlinePresentationFixture.Need(after>before||Str(Model.State,"ending")=="mainline_round","waiting advances the clock or finishes the round");continue;
                }
                yield return MainlineCaptureGoPoint(Str(stage,"next_room",Str(stage,"room")));if(Bool(stage,"world_host"))yield return ReadLateHostPages();MainlineCaptureClick(actionName);yield return DrivePhysicalMainlineCapture();
                decisions++;yield return null;
                MainlinePresentationFixture.Need(List(Get(Map(Get(Model.State,"mainline_state")),"completed")).Contains(stageId+":"+Str(Map(List(Get(stage,"actions"))[0]),"id")),"UI choice is durably completed: "+stageId);
                if(stageId=="rescue_return")
                {
                    OpenNpc("denis");yield return null;
                    var portrait=modalUI.GetComponentsInChildren<Image>().FirstOrDefault(i=>i.name=="Conversation illustration");
                    MainlinePresentationFixture.Need(AnswerVisible("Денис")&&portrait!=null&&portrait.sprite!=null&&portrait.sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.RoomPath("denis")),"rescued Denis has the correct visible portrait");
                    yield return MainlineCaptureFrame(directory,"mainline_denis_1280");denisCaptured=true;
                }
            }
            MainlinePresentationFixture.Need(denisCaptured,"rescue return and Denis portrait were reached through UI choices");MainlinePresentationFixture.ConfirmFinished(Model);
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.6f);Refresh();yield return null;
            yield return MainlineCaptureFrame(directory,"mainline_round_1920");
            MainlinePresentationFixture.Need(Model.SaveGame(Path.Combine(directory,"mainline-completed.save.json")),"completed progression saves");
            Debug.Log("MAINLINE_PLAYER_OK: canonical opening, early facts guidance, actual radio/rescue UI pointer choices, Denis portrait, completed round; 10 frames; decisions="+decisions);Application.Quit(0);
        }
    }
}
