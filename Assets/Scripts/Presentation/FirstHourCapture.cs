using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CoreData=AfterTheKnock.C;
using UIEventSystem=UnityEngine.EventSystems.EventSystem;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string firstHourCaptureDirectory;bool firstHourFailureRecorded;
        void FirstHourRecordFailure(string message)
        {
            if(firstHourFailureRecorded||string.IsNullOrEmpty(firstHourCaptureDirectory))return;firstHourFailureRecorded=true;
            try
            {
                Directory.CreateDirectory(firstHourCaptureDirectory);
                var diagnostic=new System.Collections.Generic.Dictionary<string,object>{{"message",message},{"focus",FocusId},{"modal",modalKind},{"phase",Model.Phase()},{"typing",typingActive},{"dialogue_has_next",DialogueHasNext},{"dialogue_page",dialoguePage},{"dialogue_pages",dialoguePages},{"dialogue_text",CurrentDialogueText},{"interaction",Model.InteractionSnapshot()},{"state",Model.State},{"visible_buttons",GetComponentsInChildren<Button>().Select(b=>(object)b.name).ToList()},{"physical_controls",GetComponentsInChildren<PhysicalEquipmentInput>().Select(i=>(object)i.name).ToList()}};
                File.WriteAllText(Path.Combine(firstHourCaptureDirectory,"capture-failure.json"),Json.Stringify(diagnostic));
                CaptureBasementFrame(Path.Combine(firstHourCaptureDirectory,"capture-failure.png"));
                Debug.Log("FIRST_HOUR_DIAGNOSTIC: capture-failure.png and capture-failure.json in "+firstHourCaptureDirectory);
            }
            catch(Exception error){Debug.Log("FIRST_HOUR_DIAGNOSTIC_ERROR: "+error);}
        }
        void FirstHourCaptureLog(string message,string trace,LogType type)
        {if(message.StartsWith("CAPTURE_FAIL",StringComparison.Ordinal)||type==LogType.Exception)FirstHourRecordFailure(message+"\n"+trace);}
        bool FirstHourCheck(bool condition,string message)
        {if(condition)return true;FirstHourRecordFailure(message);return CaptureCheck(false,message);}
        bool FirstHourPhysicalVisible(string name)
        {
            var input=PhysicalInput(name);if(!FirstHourCheck(input!=null,"physical control exists: "+name))return false;
            var pointer=PhysicalPointer(input);var hits=new System.Collections.Generic.List<RaycastResult>();UIEventSystem.current.RaycastAll(pointer,hits);
            return FirstHourCheck(input.IsRaycastLocationValid(pointer.position,null)&&hits.Count>0&&hits[0].gameObject==input.gameObject,"pointer reaches actual control: "+name);
        }
        bool FirstHourPhysicalPress(string name)
        {return FirstHourPhysicalVisible(name)&&FirstHourCheck(PhysicalPress(name),"pointer presses actual control: "+name);}
        bool FirstHourClick(string name)
        {
            var button=CaptureButton(name);if(button!=null&&!FirstHourCheck(button.IsInteractable(),"button is ready before clicking: "+name))return false;
            return FirstHourCheck(CaptureClick(button?.gameObject??CaptureNode(name)),"pointer reaches "+name);
        }
        IEnumerator FirstHourReachResponse(Func<Button,bool> match,string description)
        {
            for(int page=0;modalUI!=null&&!modalUI.GetComponentsInChildren<Button>().Any(match)&&page<40;page++)
            {
                var next=CaptureButton("Conversation response next");
                if(!FirstHourCheck(next!=null&&CaptureClick(next.gameObject),"actual response navigation reaches "+description))yield break;
                yield return null;Canvas.ForceUpdateCanvases();
            }
            FirstHourCheck(modalUI!=null&&modalUI.GetComponentsInChildren<Button>().Any(match),"response is visible before choosing "+description);
        }
        bool FirstHourStep(string expected)=>FirstHourCheck(OpeningSystem.NextStep(Model.State)==expected,"current opening step is "+expected+", got "+OpeningSystem.NextStep(Model.State));
        bool FirstHourEarlyRestBlocked(string stage)
        {
            foreach(string action in new[]{"read_book","sleep_until"})
            {
                string before=Json.Stringify(Model.State);var result=Model.Perform(action,action=="sleep_until"?Payload("target","morning"):null);
                if(!FirstHourCheck(!result.Ok&&before==Json.Stringify(Model.State),stage+": early "+action+" is refused without changing the game"))return false;
            }
            return true;
        }
        bool FirstHourAdmit()
        {
            var button=modalUI==null?null:modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name.StartsWith("Choice: Впустить",StringComparison.Ordinal));
            return FirstHourCheck(CaptureClick(button?.gameObject),"actual visitor admission choice is reachable");
        }
        bool FirstHourReadDialogue(string source)=>source.Length>0&&!DialogueSpeechActive&&!typingActive&&CurrentDialogueText==""&&dialogueSource==source;
        bool FirstHourQuestionRead(string person,string topic)
        {
            var current=Map(Get(Npc(person),"current_dialogue"));var flags=Map(Get(Model.State,"flags"));
            return Str(current,"topic")=="question"&&Str(current,"question_id")==topic&&Bool(flags,"conversation_heard_"+person+"_"+topic)&&Str(flags,"conversation_last_"+person)==topic&&Str(Model.LastSceneResult,"text")==Str(current,"text")&&FirstHourReadDialogue(Str(current,"text"));
        }
        bool FirstHourRoomPointer(string label,string inputName)
        {
            Canvas.ForceUpdateCanvases();var input=GetComponentsInChildren<MonoBehaviour>().Single(i=>(i is RoomObjectInput||i is PrayerBookInput)&&i.name==inputName);var target=roomStage.ObjectTarget(label);var rect=input.GetComponent<RectTransform>();
            var uv=roomStage.Eye.WorldToViewportPoint(target.GetComponent<Renderer>().bounds.center);var point=rect.TransformPoint(new Vector3(rect.rect.xMin+uv.x*rect.rect.width,rect.rect.yMin+uv.y*rect.rect.height,0));
            var pointer=new PointerEventData(UIEventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,point),button=PointerEventData.InputButton.Left};
            var hits=new System.Collections.Generic.List<RaycastResult>();UIEventSystem.current.RaycastAll(pointer,hits);
            var actual=input is RoomObjectInput room?room.Pick(pointer.position):((PrayerBookInput)input).Pick(pointer.position);if(!FirstHourCheck(actual==target&&hits.Count>0&&hits[0].gameObject==input.gameObject,"real room pointer reaches "+label))return false;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerClickHandler);return true;
        }
        IEnumerator FirstHourDutyBoard(string dir)
        {
            if(!FirstHourCheck(modalKind=="npc"&&modalUI!=null&&!modalUI.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("Resident assignment: ",StringComparison.Ordinal)||b.name=="Choice: Поручения и отдых"),"the actual resident conversation contains no assignment controls"))yield break;
            ReturnToCorridor();OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.2f);
            int beforeTasks=List(Get(Model.State,"tasks")).Count;
            var residents=Map(Get(Model.State,"npcs")).Where(p=>Str(Map(p.Value),"status")=="resident").Select(p=>Str(Map(p.Value),"name")).ToArray();
            if(!FirstHourRoomPointer("Поручения","Room artwork"))yield break;yield return null;
            if(!FirstHourCheck(modalKind=="duty_board"&&modalUI!=null&&residents.All(name=>modalUI.GetComponentsInChildren<Text>().Any(t=>t.text.StartsWith(name+"\n",StringComparison.Ordinal)))&&List(Get(Model.State,"tasks")).Count==beforeTasks,"the physical kitchen board lists every resident without assigning a task"))yield break;
            yield return FirstHourFrame(dir,"duty_board");
            var lev=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name.StartsWith("Choice: "+Str(Npc("lev"),"name")+"\n",StringComparison.Ordinal));
            if(!FirstHourCheck(lev!=null,"the board exposes Lev's real resident button")||!FirstHourClick(lev.name))yield break;yield return null;
            if(!FirstHourCheck(modalKind=="assignments"&&CaptureButton("Resident assignment: rest")!=null,"assignment choices open from the board's resident row"))yield break;
            if(!FirstHourClick("Resident assignment: rest"))yield break;yield return null;yield return FirstHourReadGuide();
            if(firstHourFailureRecorded||!FirstHourCheck(modalKind=="resident_assignment"&&List(Get(Model.State,"tasks")).Count==beforeTasks,"rest is previewed without starting before confirmation"))yield break;
            yield return FirstHourFrame(dir,"duty_assignment");
            if(!FirstHourClick("Confirm resident assignment: lev:rest"))yield break;yield return null;
            if(!FirstHourCheck(modalUI==null&&RoomOverlayActive&&Str(Npc("lev"),"current_task")=="rest"&&List(Get(Model.State,"tasks")).Select(Map).Any(t=>Str(t,"npc")=="lev"&&Str(t,"task")=="rest"),"the real board confirmation assigns Lev's rest and returns directly to the room"))yield break;
            Debug.Log("DUTY_BOARD_PLAYER_OK: kitchen pointer hit, resident roster, assignment preview and confirmation, no assignment controls in conversation");
        }
        IEnumerator FirstHourReadGuide()
        {
            for(int chapter=0;modalKind=="guide"&&chapter<4;chapter++)
            {
                yield return new WaitForSecondsRealtime(.35f);Canvas.ForceUpdateCanvases();
                var confirm=CaptureButton("Guide close")??CaptureButton("Guide continue");
                if(!FirstHourCheck(confirm!=null,"first instruction exposes a real acknowledgement button"))yield break;
                if(!FirstHourClick(confirm.name))yield break;
                yield return new WaitForSecondsRealtime(.35f);Canvas.ForceUpdateCanvases();
            }
            if(!FirstHourCheck(modalKind!="guide","acknowledging instruction resumes its original interaction"))yield break;
        }
        IEnumerator FirstHourFrame(string dir,string name)
        {if(!FirstHourCheck(CaptureAudioPolicy.Muted,"capture audio output stays muted"))yield break;if(modalUI!=null)for(int pass=0;pass<2;pass++)foreach(var reveal in modalUI.GetComponentsInChildren<PrologueTextReveal>())reveal.Complete();if(modalKind=="intro")UpdateAuthoredPrologue();yield return new WaitForSecondsRealtime(.2f);Canvas.ForceUpdateCanvases();CaptureBasementFrame(Path.Combine(dir,name+".png"));}
        IEnumerator FirstHourFinishPrologueSpeech()
        {
            for(int click=0;prologueSpeechActive&&click<24;click++)
            {
                if(!FirstHourClick("Prologue continue"))yield break;
                yield return null;
            }
            FirstHourCheck(!prologueSpeechActive,"all authored speech clears before continuing the physical scene");
        }
        IEnumerator FirstHourWindowCycle(string dir,string view)
        {
            var sash=modalUI==null?null:modalUI.GetComponentInChildren<WindowSashGraphic>();string flag=view=="window"?"window_closed":"neighbor_closed";
            if(!FirstHourCheck(sash!=null&&!sash.Closed&&sash.OpenAmount>.99f,"initial "+view+" sash is visibly open"))yield break;
            yield return FirstHourFrame(dir,view+"_open");
            yield return null;yield return null;
            if(!FirstHourClick("Window latch"))yield break;
            if(!FirstHourCheck(Bool(Map(Get(Model.State,"flags")),flag)&&modalUI.GetComponentInChildren<WindowSashGraphic>()==sash,"closing "+view+" saves the state without replacing its moving sash"))yield break;
            yield return new WaitForSecondsRealtime(.16f);
            if(!FirstHourCheck(sash.OpenAmount>.05f&&sash.OpenAmount<.95f,"closing "+view+" has an intermediate visible position"))yield break;
            Canvas.ForceUpdateCanvases();CaptureBasementFrame(Path.Combine(dir,view+"_closing.png"));yield return new WaitForSecondsRealtime(.5f);
            if(!FirstHourCheck(sash.Closed&&sash.OpenAmount<.001f,"closed "+view+" sash reaches its frame"))yield break;
            yield return FirstHourFrame(dir,view+"_closed");
            yield return null;yield return null;
            if(!FirstHourClick("Window latch"))yield break;
            if(!FirstHourCheck(!Bool(Map(Get(Model.State,"flags")),flag)&&modalUI.GetComponentInChildren<WindowSashGraphic>()==sash,"opening "+view+" preserves the same animated sash"))yield break;
            yield return new WaitForSecondsRealtime(.16f);
            if(!FirstHourCheck(sash.OpenAmount>.05f&&sash.OpenAmount<.95f,"opening "+view+" has an intermediate visible position"))yield break;
            Canvas.ForceUpdateCanvases();CaptureBasementFrame(Path.Combine(dir,view+"_opening.png"));yield return new WaitForSecondsRealtime(.5f);
            if(!FirstHourCheck(!sash.Closed&&sash.OpenAmount>.999f,"opened "+view+" sash visibly swings inward"))yield break;
            yield return FirstHourFrame(dir,view+"_opened");
            if(!FirstHourClick("Window latch"))yield break;yield return new WaitForSecondsRealtime(.55f);
            if(!FirstHourCheck(Bool(Map(Get(Model.State,"flags")),flag)&&sash.Closed&&sash.OpenAmount<.001f,"final "+view+" closure is ready for the night"))yield break;
            yield return FirstHourFrame(dir,view+"_closed");
        }
        IEnumerator FirstHourRepairGenerator(string dir)
        {
            if(!FirstHourStep("repair"))yield break;
            ReturnToCorridor();World.FocusPointForCapture("generator");SelectObject("generator");yield return new WaitForSecondsRealtime(.2f);yield return FirstHourReadGuide();
            if(!FirstHourClick("Choice: Подготовить запуск"))yield break;yield return null;
            var diagnose=CaptureButton("Choice: Проверить крепление")??CaptureButton("Choice: Осмотреть крепление");if(!FirstHourCheck(CaptureClick(diagnose?.gameObject),"actual mounting inspection choice"))yield break;yield return null;
            if(!FirstHourPhysicalVisible("Physical breaker drag input")||!FirstHourCheck(PhysicalBreakerPull(),"actual breaker dragged down"))yield break;yield return null;
            yield return PhysicalFetchWrench();
            if(!FirstHourCheck(Bool(Map(Get(Model.State,"flags")),"generator_wrench_owned"),"wrench is picked up at its real basement workbench"))yield break;
            for(int i=0;i<6&&Float(Model.InteractionSnapshot(),"tightening")<240;i++){if(!FirstHourPhysicalVisible("Wrench rotation input"))yield break;yield return PhysicalWrenchStroke(true);}
            if(!FirstHourCheck(Float(Model.InteractionSnapshot(),"tightening")>=240,"clockwise wrench strokes tighten the actual mounting bolt"))yield break;
            for(int i=0;i<5;i++){if(!FirstHourPhysicalPress("Physical primer input"))yield break;yield return new WaitForSecondsRealtime(.08f);}
            if(!FirstHourCheck(Float(Model.InteractionSnapshot(),"pressure")>=.58f&&Float(Model.InteractionSnapshot(),"pressure")<=.97f,"physical primer reaches the green pressure band"))yield break;
            yield return FirstHourFrame(dir,"generator");if(!FirstHourPhysicalPress("Physical starter input"))yield break;yield return null;
            if(StoryToolboxSystem.Current(Model.State)){if(!FirstHourClick("Equipment finish"))yield break;yield return null;}
            if(!FirstHourCheck(FirstDaysSystem.PowerOn(Model.State)&&Bool(Map(Get(Model.State,"flags")),"first_night_generator_fixed"),"guided repair restores power after Lev's actual admission"))yield break;
            CloseModal();yield return new WaitForSecondsRealtime(3.1f);
            if(!FirstHourCheck(!thoughts.Current.Contains("вернуться к генератору")&&!thoughts.Current.Contains("Вернусь к генератору"),"completed repair cannot reveal the queued wrench instruction behind its closed panel"))yield break;
            if(Bool(Map(Get(Model.State,"flags")),"opening_radio"))
            {if(!FirstHourCheck(!GetComponentsInChildren<Text>().Any(t=>t.gameObject.activeInHierarchy&&t.text.Contains("Теперь можно подняться к радио")),"a later repair never suggests repeating the radio that was already heard"))yield break;}
            else if(MainBreakerSystem.Enabled(Model.State)&&!FirstHourCheck(OpeningSystem.NextStep(Model.State)=="bunker_contact"&&!Bool(Map(Get(Model.State,"flags")),"opening_arrival_reported"),"evening repair points to the still-pending first honest bunker report"))yield break;
            yield return FirstHourFrame(dir,"generator_repaired_hints");
        }
        IEnumerator FirstHourPeepholeObservation()
        {
            if(!StoryPeepholeSystem.Enabled(Model.State))yield break;
            yield return FirstHourReadGuide();
            if(modalKind!="story_peephole")yield break;
            if(!FirstHourCheck(!StoryPeepholeSystem.Fresh(Model.State,Model.Content),"opening the real peephole creates no observation"))yield break;
            if(!FirstHourClick("Story peephole observe"))yield break;yield return null;
            if(!FirstHourCheck(StoryPeepholeSystem.Fresh(Model.State,Model.Content),"first-night caller is explicitly observed through the real peephole"))yield break;
            if(!FirstHourClick("Story peephole continue"))yield break;yield return null;yield return FirstHourReadGuide();
        }
        IEnumerator FirstHourBoltAdmission()
        {
            if(!StoryBoltSystem.Enabled(Model.State)||modalKind!="story_bolt")yield break;
            yield return StoryBoltPhysicalPrepare("open",false,FirstHourCheck);if(firstHourFailureRecorded)yield break;
            if(!FirstHourClick("Story bolt continue"))yield break;yield return null;yield return FinishFeedbackDialogue();
            if(CaptureButton("Choice: Решить у порога")!=null){if(!FirstHourClick("Choice: Решить у порога"))yield break;yield return FinishFeedbackDialogue();}
            if(!FirstHourAdmit())yield break;
        }
        string FirstHourMorningButton(bool unguarded=false)=>StoryMode?"Story progression advance":StoryAlarmSystem.Enabled(Model.State)?"Story alarm sleep: morning":unguarded?"Choice: Спать без дежурного до утра":"Choice: Спать до утра";
        IEnumerator FirstHourSecureBoltBeforeSleep()
        {
            if(Model.Phase()!="Ночь")yield break;
            if(StoryBoltSystem.Enabled(Model.State)&&!StoryBoltSystem.NightReady(Model.State))
            {if(!FirstHourClick("Story bolt night prepare"))yield break;yield return StoryBoltPhysicalPrepare("closed",true,FirstHourCheck);if(firstHourFailureRecorded)yield break;if(!FirstHourClick("Story bolt continue"))yield break;yield return null;}
            if(StoryHatchSystem.Enabled(Model.State)&&!StoryHatchSystem.Ready(Model.State))
            {if(!FirstHourClick("Story hatch night prepare"))yield break;yield return StoryHatchPhysicalPrepare(FirstHourCheck,OpenManualSleep);if(firstHourFailureRecorded)yield break;}
        }
        IEnumerator FirstHourMeetLevAndRepair(string dir)
        {
            if(!FirstHourCheck(Str(Model.State,"visitor")=="lev"&&OpeningSystem.NextStep(Model.State)=="visitor","the authored outage brings Lev to the actual door"))yield break;
            ReturnToCorridor();SelectObject("door");yield return new WaitForSecondsRealtime(.5f);yield return FirstHourReadGuide();yield return FirstHourPeepholeObservation();yield return FinishFeedbackDialogue();
            yield return ReachCapturedVisitorQuestion("route");
            if(!FirstHourClick("Door question: route"))yield break;yield return FinishFeedbackDialogue();
            yield return ReachCapturedVisitorQuestion("world");
            if(!FirstHourClick("Door question: world"))yield break;yield return FinishFeedbackDialogue();
            var levMemory=Map(Get(Map(Get(Model.State,"visitor_questions")),"lev"));string levAnswer=Str(levMemory,"last_answer");
            if(!FirstHourCheck(Str(levMemory,"last_question")=="world"&&List(Get(levMemory,"asked")).Contains("world")&&Str(Model.ExteriorSnapshot("door"),"last_answer")==levAnswer&&FirstHourReadDialogue(levAnswer)&&OpeningSystem.NextStep(Model.State)=="visitor","Lev's chosen world answer is remembered and fully read through the locked door"))yield break;
            yield return FirstHourFrame(dir,"lev_world");if(!FirstHourClick("Choice: Решить у порога"))yield break;yield return FinishFeedbackDialogue();
            if(!FirstHourAdmit())yield break;yield return FirstHourBoltAdmission();yield return new WaitForSecondsRealtime(.7f);
            if(!FirstHourCheck(Bool(Map(Get(Model.State,"flags")),"lev_guide_admitted")&&!FirstDaysSystem.PowerOn(Model.State),"admitted Lev explains the authored generator breakdown"))yield break;
            yield return FinishFeedbackDialogue();
            if(!FirstHourCheck(modalKind=="guide_welcome"&&Bool(Map(Get(Model.State,"flags")),"lev_generator_guidance_heard")&&FirstHourReadDialogue(Str(Model.LastSceneResult,"text"))&&OpeningSystem.NextStep(Model.State)=="repair","Lev's actual repair advice is fully read before the engine goal"))yield break;
            yield return FirstHourFrame(dir,"lev_guidance");if(!FirstHourClick("Choice: Проверить двигатель"))yield break;yield return null;
            yield return FirstHourRepairGenerator(dir);
            FirstHourCheck(!firstHourFailureRecorded&&FirstDaysSystem.PowerOn(Model.State),"physical guided repair restores power before continuing the current route");
        }
        IEnumerator FirstHourInspectArrivalSupplies(string dir)
        {
            if(!FirstHourStep("water")||!FirstHourEarlyRestBlocked("before physical arrival supply checks"))yield break;
            ReturnToCorridor();World.FocusPointForCapture("pump");SelectObject("pump");yield return null;yield return FirstHourReadGuide();
            if(!FirstHourCheck(CisternInspectionSystem.Enabled(Model.State)&&CisternPointerMove(1),"actual cistern lid opens before observation"))yield break;yield return new WaitForSecondsRealtime(.25f);
            if(!FirstHourCheck(CisternPointerObserve(.8f)&&Bool(Map(Get(Model.State,"flags")),"opening_water_checked")&&FirstDaysSystem.PowerOn(Model.State),"visible cistern surface completes water inspection while power is still on"))yield break;
            yield return FirstHourFrame(dir,"water_checked");CloseModal();
            if(!FirstHourStep("fuel"))yield break;
            World.FocusPointForCapture("generator");SelectObject("generator");yield return null;yield return FirstHourReadGuide();
            if(!FirstHourCheck(FuelInspectionSystem.Enabled(Model.State)&&FuelPointerMove("cap",1),"actual generator inspection cap unscrews"))yield break;yield return new WaitForSecondsRealtime(.2f);
            if(!FirstHourCheck(FuelPointerMove("rod",1),"actual dipstick lifts for fuel observation"))yield break;yield return new WaitForSecondsRealtime(.2f);
            if(!FirstHourCheck(FuelPointerMove("rod",-1)&&FuelPointerMove("cap",-1),"dipstick returns and cap closes after observing fuel"))yield break;
            yield return FirstHourFrame(dir,"fuel_checked");CloseModal();
            if(!FirstHourCheck(Bool(Map(Get(Model.State,"flags")),"opening_fuel_checked")&&Bool(Map(Get(Model.State,"flags")),"main_breaker_inspection_failed")&&!FirstDaysSystem.PowerOn(Model.State)&&Model.Phase()=="Вечер"&&Str(Model.State,"visitor")=="lev","completed real supply inspections trigger the authored outage and first knock in the evening"))yield break;
            yield return FirstHourMeetLevAndRepair(dir);if(firstHourFailureRecorded)yield break;
            yield return FirstHourFrame(dir,"arrival_generator");
            if(!FirstHourStep("bunker_contact")||!FirstHourEarlyRestBlocked("before reporting actual supply inspection and repair"))yield break;
            ReturnToCorridor();World.FocusPointForCapture("radio");SelectObject("radio");yield return null;yield return FirstHourReadGuide();
            if(StoryRadioSystem.Current(Model.State,Model.Content)=="opening_contact")
            {
                yield return PhysicalRadioTracking();
                if(!FirstHourCheck(StoryRadioSystem.Ready(Model.State,"opening_contact")&&!Bool(Map(Get(Model.State,"flags")),"opening_arrival_reported"),"actual house dial receives first bunker voice before explicit report"))yield break;
            }
            if(!FirstHourClick("Opening bunker contact"))yield break;yield return FinishFeedbackDialogue();
            if(!FirstHourCheck(Bool(Map(Get(Model.State,"flags")),"opening_arrival_reported")&&FirstHourReadDialogue(Str(Model.LastSceneResult,"text")),"the first bunker reply is saved and fully heard after actual checks and repair"))yield break;
            yield return FirstHourFrame(dir,"bunker_contact");if(!FirstHourClick("Choice: Закончить сеанс"))yield break;yield return null;
            FirstHourStep("radio");
        }
        bool FirstHourDoorDrag(PrologueDoorInput input,Transform part,Vector2 movement,Vector2 grabOffset=default(Vector2))
        {
            Canvas.ForceUpdateCanvases();var pointer=new PointerEventData(UIEventSystem.current){position=input.ScreenBounds(part).center+grabOffset,button=PointerEventData.InputButton.Left};
            if(!FirstHourCheck(input.TargetAt(pointer.position)>=0,"physical target accepts grab near "+part.name))return false;
            var hits=new System.Collections.Generic.List<RaycastResult>();UIEventSystem.current.RaycastAll(pointer,hits);
            if(!FirstHourCheck(hits.Count>0&&hits[0].gameObject==input.gameObject,"pointer grabs physical "+part.name))return false;
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.beginDragHandler);
            var start=pointer.position;for(int i=1;i<=8;i++){pointer.position=start+movement*i/8;ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.dragHandler);}
            ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(input.gameObject,pointer,ExecuteEvents.endDragHandler);return true;
        }
        IEnumerator CaptureFirstHour(string dir)
        {
            firstHourCaptureDirectory=dir;firstHourFailureRecorded=false;Application.logMessageReceived+=FirstHourCaptureLog;
            var routines=new System.Collections.Generic.Stack<IEnumerator>();routines.Push(CaptureFirstHourSteps(dir));
            while(routines.Count>0)
            {
                bool next=false;object current=null;Exception failure=null;
                try{next=routines.Peek().MoveNext();if(next)current=routines.Peek().Current;}catch(Exception error){failure=error;}
                if(failure!=null){FirstHourCheck(false,"first-hour coroutine: "+failure);Application.logMessageReceived-=FirstHourCaptureLog;yield break;}
                if(!next){routines.Pop();continue;}
                if(current is IEnumerator child)routines.Push(child);else yield return current;
            }
            Application.logMessageReceived-=FirstHourCaptureLog;
        }
        IEnumerator CaptureFirstHourSteps(string dir)
        {
            // Respect the launcher's actual render dimensions, including 720p.
            Directory.CreateDirectory(dir);int firstHourWidth=Screen.width,firstHourHeight=Screen.height;yield return new WaitForSecondsRealtime(1);
            GamePreferences.SetCaptureFloat("image_shake",.25f);ShowIntro();atmosphere.SetVolumes(.8f,0,.72f);yield return null;
            if(!FirstHourCheck(OpeningSystem.Active(Model.State)&&modalUI.GetComponent<BunkerPrologueStage>()!=null,"new-game menu starts the native guided prologue"))yield break;
            var radioGrip=modalUI.GetComponentInChildren<ItemRotationInput>();Canvas.ForceUpdateCanvases();Vector2 radioCenter=radioGrip.ScreenCenter(),radioRadius=Vector2.right*26;
            var radioPointer=new PointerEventData(UIEventSystem.current){position=radioCenter+radioRadius,button=PointerEventData.InputButton.Left};
            var radioHits=new System.Collections.Generic.List<RaycastResult>();UIEventSystem.current.RaycastAll(radioPointer,radioHits);
            if(!FirstHourCheck(radioHits.Count>0&&radioHits[0].gameObject==radioGrip.gameObject,"pointer reaches the imported radio spindle"))yield break;
            ExecuteEvents.Execute(radioGrip.gameObject,radioPointer,ExecuteEvents.beginDragHandler);
            for(int i=1;i<=8;i++){radioPointer.position=radioCenter+radioRadius+Vector2.right*(302.4f/360)*PhysicalEquipmentInput.RotationPixels*i/8;ExecuteEvents.Execute(radioGrip.gameObject,radioPointer,ExecuteEvents.dragHandler);yield return null;}
            ExecuteEvents.Execute(radioGrip.gameObject,radioPointer,ExecuteEvents.endDragHandler);
            if(!FirstHourCheck(Mathf.Abs(Float(PrologueFlags,"opening_prologue_tuning")-.64f)<.001f,"turning the physical spindle changes the saved frequency"))yield break;
            yield return new WaitForSecondsRealtime(1.6f);
            if(!FirstHourCheck(Bool(Map(Get(Model.State,"flags")),"opening_prologue_heard"),"bunker message is revealed through live signal ticks"))yield break;
            yield return new WaitForSecondsRealtime(2.5f);
            yield return FirstHourFrame(dir,"bunker_context");
            float radioPeak=0;for(int i=0;i<12;i++){radioPeak=Mathf.Max(radioPeak,atmosphere.RadioOutputLevel);yield return new WaitForSecondsRealtime(.04f);}
            Debug.Log("PROLOGUE_AUDIO_PROBE: peak="+radioPeak+" master="+atmosphere.MasterVolume+" effects="+atmosphere.EffectsVolume+" listener="+AudioListener.volume+" pause="+AudioListener.pause+" sources="+string.Join(";",atmosphere.GetComponentsInChildren<AudioSource>().Where(s=>s.name.StartsWith("Radio /")).Select(s=>s.name+" playing="+s.isPlaying+" volume="+s.volume+" clip="+(s.clip==null?"none":s.clip.name)+" distance="+Vector3.Distance(s.transform.position,World.Eye.transform.position))));
            if(!FirstHourCheck(radioPeak>.000001f,"radio carrier is audible in live output buffers"))yield break;
            if(!FirstHourCheck(protagonistVoice!=null&&protagonistVoice.LoadedCatalogCount==7&&protagonistVoice.MissingClipCount==0,"all seven Harry recordings are packaged in the Player"))yield break;
            yield return CaptureHeroVoiceOutput("01-bunker");
            atmosphere.SetVolumes(.8f,0,0);yield return new WaitForSecondsRealtime(.2f);if(!FirstHourCheck(atmosphere.RadioOutputLevel<.000001f,"effects zero mutes radio output"))yield break;atmosphere.SetVolumes(.8f,0,.72f);
            if(!FirstHourClick("Prologue continue"))yield break;yield return null;
            yield return FirstHourFrame(dir,"bunker_radio");
            if(!FirstHourCheck(prologueSpeechSpeaker.text=="Из эфира"&&prologueNarrator.text.Contains("Всем выжившим")&&!prologueNarrator.text.Contains("Я нажал"),"broadcast occupies its own speech block"))yield break;
            if(!FirstHourClick("Prologue continue"))yield break;yield return null;
            yield return FirstHourFrame(dir,"bunker_radio_vera");
            if(!FirstHourCheck(prologueSpeechSpeaker.text=="Вера"&&!prologueNarrator.text.Contains("Всем выжившим"),"Vera replaces the broadcast"))yield break;
            if(!FirstHourClick("Prologue continue"))yield break;yield return null;
            yield return FirstHourFrame(dir,"bunker_radio_hero");
            if(!FirstHourCheck(prologueSpeechSpeaker.text=="Я"&&prologueNarrator.text.Contains("Я нажал передачу"),"hero replaces Vera"))yield break;
            if(!FirstHourClick("Prologue continue"))yield break;yield return null;
            yield return FirstHourFrame(dir,"bunker_radio_clear");
            if(!FirstHourCheck(!prologueSpeechActive&&!prologueSpeechRoot.gameObject.activeInHierarchy&&prologueNarrator.text==""&&prologueTuning.gameObject.activeInHierarchy,"read speeches disappear and radio controls stay available"))yield break;
            if(!FirstHourClick("Prologue continue"))yield break;yield return null;
            var direct=modalUI.GetComponentInChildren<PrologueDoorInput>();var mechanism=modalUI.GetComponent<BunkerPrologueStage>().Door;
            yield return new WaitForSecondsRealtime(2.8f);yield return FirstHourFrame(dir,"bunker_hatch_closed");
            if(!FirstHourDoorDrag(direct,mechanism.Pin,Vector2.up*85))yield break;yield return new WaitForSecondsRealtime(.2f);
            Canvas.ForceUpdateCanvases();Vector2 center=direct.ScreenPoint(mechanism.Wheel.position),radius=Vector2.right*Mathf.Min(90,direct.ScreenBounds(mechanism.Wheel).width*.38f);
            var pointer=new PointerEventData(UIEventSystem.current){position=center+radius,button=PointerEventData.InputButton.Left};
            var hits=new System.Collections.Generic.List<RaycastResult>();UIEventSystem.current.RaycastAll(pointer,hits);
            if(!FirstHourCheck(hits.Count>0&&hits[0].gameObject==direct.gameObject,"native wheel receives pointer over visible wheel"))yield break;
            ExecuteEvents.Execute(direct.gameObject,pointer,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(direct.gameObject,pointer,ExecuteEvents.beginDragHandler);
            for(int i=1;i<=6;i++){pointer.position=center+radius+Vector2.right*(132f/360)*PhysicalEquipmentInput.RotationPixels*i/6;ExecuteEvents.Execute(direct.gameObject,pointer,ExecuteEvents.dragHandler);yield return null;}
            ExecuteEvents.Execute(direct.gameObject,pointer,ExecuteEvents.endDragHandler);
            string save=Path.Combine(dir,"during-prologue.json");if(!FirstHourCheck(Model.SaveGame(save),"partially opened physical hatch saves"))yield break;
            Model.NewGame();if(!FirstHourCheck(Model.LoadGame(save),"prologue save reloads"))yield break;BeginGame();yield return null;
            if(!FirstHourCheck(modalUI.GetComponent<BunkerPrologueStage>()!=null&&Int(Map(Get(Model.State,"flags")),"opening_prologue_step")==1,"continue resumes hatch scene rather than resetting into house"))yield break;
            direct=modalUI.GetComponentInChildren<PrologueDoorInput>();mechanism=modalUI.GetComponent<BunkerPrologueStage>().Door;
            if(!FirstHourDoorDrag(direct,mechanism.Bar,Vector2.left*110))yield break;yield return new WaitForSecondsRealtime(.3f);
            if(!FirstHourCheck(Float(PrologueFlags,"opening_door_angle")==0,"released bolt leaves door closed until player pulls"))yield break;
            if(!FirstHourDoorDrag(direct,mechanism.Edge,Vector2.left*300,new Vector2(35,25)))yield break;yield return new WaitForSecondsRealtime(.5f);
            if(!FirstHourCheck(Mathf.Abs(modalUI.GetComponent<BunkerPrologueStage>().Bar.localPosition.x-1.52f)<.025f,"saved bar state drives real geometric movement"))yield break;
            float openingYaw=modalUI.GetComponent<BunkerPrologueStage>().Wheel.parent.localEulerAngles.y;
            if(!FirstHourCheck(openingYaw>=55&&openingYaw<85,"physical pull opens the door far enough for passage"))yield break;
            yield return new WaitForSecondsRealtime(2.0f);
            yield return FirstHourFrame(dir,"bunker_hatch");yield return FirstHourFinishPrologueSpeech();if(!FirstHourClick("Prologue continue"))yield break;yield return null;
            yield return FirstHourFrame(dir,"forest");yield return FirstHourFinishPrologueSpeech();if(!FirstHourClick("Prologue continue"))yield break;yield return null;
            if(!FirstHourEarlyRestBlocked("before arrival preparations"))yield break;
            yield return FirstHourFrame(dir,"arrival_switch");
            bool physicalArrival=MainBreakerSystem.Enabled(Model.State);
            if(physicalArrival)
            {
                string arrivalEconomy=NightEconomy();
                if(!FirstHourCheck(BreakerInput("cover")!=null&&BreakerInput("lever")!=null&&prologueArrivalSwitch==null,"current arrival exposes the actual protective cover and lever"))yield break;
                if(!FirstHourCheck(BreakerPointerMove("cover",1),"real pointer opens arrival switchboard cover"))yield break;yield return new WaitForSecondsRealtime(.3f);
                if(!FirstHourCheck(BreakerPointerMove("lever",1),"real pointer raises arrival main breaker"))yield break;yield return new WaitForSecondsRealtime(.6f);
                yield return FirstHourFrame(dir,"arrival_switch");
                if(!FirstHourCheck(MainBreakerSystem.Connected(Model.State)&&FirstDaysSystem.PowerOn(Model.State)&&World.Basement.HasPower&&World.Lighting.GeneratorLightLevel>.5f&&prologueNext.interactable&&NightEconomy()==arrivalEconomy,"actual breaker powers house and cellar without spending time, energy or supplies"))yield break;
                if(!FirstHourCheck(!Bool(PrologueFlags,"opening_water_checked")&&!Bool(PrologueFlags,"opening_fuel_checked")&&!Bool(PrologueFlags,"opening_arrival_reported"),"entry leaves supply inspections and honest bunker report pending"))yield break;
                if(!FirstHourCheck(BreakerPointerMove("cover",-1),"arrival cover closes over connected lever"))yield break;yield return new WaitForSecondsRealtime(.3f);
            }
            else
            {
                if(!FirstHourClick("Prologue arrival switch"))yield break;yield return FirstHourFrame(dir,"arrival_switch");
                string[] arrivalFlags={"opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported"};
                string[] arrivalFrames={"water_checked","fuel_checked","arrival_generator","bunker_contact"};
                for(int preparation=0;preparation<arrivalFlags.Length;preparation++)
                {
                    if(!FirstHourCheck(!Bool(PrologueFlags,arrivalFlags[preparation]),"arrival action is still pending: "+arrivalFlags[preparation]))yield break;
                    if(!FirstHourClick("Prologue arrival switch"))yield break;yield return FirstHourFrame(dir,arrivalFrames[preparation]);
                    if(!FirstHourCheck(Bool(PrologueFlags,arrivalFlags[preparation]),"the shown arrival action completes "+arrivalFlags[preparation]))yield break;
                }
            }
            yield return FirstHourFrame(dir,"arrival");yield return FirstHourFinishPrologueSpeech();if(!FirstHourClick("Prologue continue"))yield break;yield return null;
            if(!FirstHourCheck(MovementEnabled&&OpeningSystem.Active(Model.State)&&FirstDaysSystem.PowerOn(Model.State),physicalArrival?"actual connected breaker permits free exploration before supply inspections":"native legacy arrival enters the house after shown water, fuel, startup and bunker contact"))yield break;
            if(!FirstHourStep("vera")||!FirstHourEarlyRestBlocked("before Vera's plan"))yield break;

            OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.2f);
            string beforeHover=Json.Stringify(Model.State);int beforeThoughts=thoughts.Count;
            foreach(string label in new[]{"Печь","Общий стол"}){var target=roomStage.ObjectTarget(label);if(target!=null){target.SetHover(true);target.SetHover(false);}}
            foreach(string kind in new[]{"radio","mirror","generator","pump","rest","watch","medicine","rations","supplies","expedition","door","window","neighbor"})PreviewMechanicThought(kind);
            if(!FirstHourCheck(beforeHover==Json.Stringify(Model.State)&&thoughts.Count==beforeThoughts&&thoughts.Count<=1,"passing kitchen objects and future mechanics produces neither extra thoughts nor learned chapters"))yield break;
            if(!FirstHourClick("Resident in room: vera"))yield break;yield return FinishFeedbackDialogue();
            if(!FirstHourClick("Conversation question: sit"))yield break;yield return FinishFeedbackDialogue();
            if(!FirstHourClick("Conversation question: plan"))yield break;yield return null;
            if(DialogueTyping&&!FirstHourClick("Dialogue next page"))yield break;
            yield return FirstHourFrame(dir,"vera_plan_speech");yield return FinishFeedbackDialogue();
            if(!FirstHourCheck(Bool(Map(Get(Model.State,"flags")),"opening_vera")&&FirstHourQuestionRead("vera","plan")&&OpeningSystem.NextStep(Model.State)==(physicalArrival?"water":"radio"),"Vera's actual plan is remembered, fully read and points to the pending goal"))yield break;
            string veraPlanReply=Str(Map(Get(Npc("vera"),"current_dialogue")),"text");
            if(!physicalArrival)
            {
                if(!FirstHourCheck(!veraPlanReply.Contains("Сначала проверим цистерну")&&!veraPlanReply.Contains("Когда будет питание, свяжемся с бункером"),"Vera's legacy plan never asks to repeat completed water, power and bunker checks"))yield break;
                if(!FirstHourCheck(!Model.ConversationOptions("vera").Any(t=>new[]{"rest_offer","keep_moving","settled"}.Contains(Str(t,"id"))),"Vera's legacy conversation hides preparation branches after the completed arrival checks"))yield break;
            }
            else if(!FirstHourCheck(!Bool(Map(Get(Model.State,"flags")),"opening_water_checked")&&!Bool(Map(Get(Model.State,"flags")),"opening_fuel_checked")&&!Bool(Map(Get(Model.State,"flags")),"opening_arrival_reported")&&OpeningSystem.Goal(Model.State).Contains("цистерн"),"Vera introduces the still-unfinished real supply inspection before the bunker report"))yield break;
            yield return FirstHourFrame(dir,"vera_plan");ReturnToCorridor();
            if(physicalArrival){yield return FirstHourInspectArrivalSupplies(dir);if(firstHourFailureRecorded)yield break;}

            if(!FirstHourStep("radio"))yield break;
            ReturnToCorridor();World.FocusPointForCapture("radio");SelectObject("radio");yield return new WaitForSecondsRealtime(.2f);
            yield return FirstHourReadGuide();
            if(!FirstHourClick("Choice: Настроить частоту"))yield break;yield return null;
            if(!FirstHourPhysicalVisible("House radio physical dial input")||!FirstHourCheck(PhysicalRadioTune(Float(Model.InteractionSnapshot(),"frequency")),"house radio uses the physical spindle"))yield break;
            yield return FirstHourFrame(dir,"radio_controls");float radioDeadline=Time.unscaledTime+18;
            while(Str(Model.InteractionSnapshot(),"status")!="ready"&&Time.unscaledTime<radioDeadline){if(!FirstHourCheck(PhysicalRadioTune(Float(Model.InteractionSnapshot(),"frequency")),"pointer tracks drifting house radio frequency"))yield break;yield return new WaitForSecondsRealtime(.1f);}
            if(!FirstHourCheck(Str(Model.InteractionSnapshot(),"status")=="ready"&&RadioReceivedSource.Contains("Нижняя дорога затоплена")&&RadioReceivedSource.Contains("закройте оба окна")&&RadioReceivedSource.Contains("после заката"),"full received bulletin is retained separately from its current speech block"))yield break;
            if(DialogueTyping&&!FirstHourClick("Dialogue next page"))yield break;
            yield return FirstHourFrame(dir,"local_radio");
            yield return FinishFeedbackDialogue();
            if(!FirstHourCheck(RadioReceivedSpeechComplete&&radioBroadcast.text=="","received bulletin disappears after reading and awaits manual confirmation"))yield break;
            yield return FirstHourFrame(dir,"local_radio_clear");
            if(!FirstHourClick("Equipment finish"))yield break;yield return null;
            var radioFlags=Map(Get(Model.State,"flags"));
            if(!FirstHourCheck(Bool(radioFlags,"opening_radio")&&Bool(radioFlags,"radio_checked")&&modalUI==null&&modalKind!="opening_radio"&&List(Get(Model.State,"log")).OfType<string>().Any(t=>t.Contains("Нижняя дорога затоплена")&&t.Contains("Закройте оба окна")),"confirming the heard broadcast saves its knowledge and journal without a second radio window"))yield break;
            if(!FirstHourStep("sky")||!FirstHourEarlyRestBlocked("before sky and window checks"))yield break;
            ReturnToCorridor();SelectObject("window");yield return new WaitForSecondsRealtime(.5f);yield return FirstHourReadGuide();
            if(!FirstHourClick("Choice: Осмотреть двор"+TimeLabel("window")))yield break;yield return null;yield return FirstHourFrame(dir,"window");
            if(StoryTemperatureSystem.Enabled(Model.State))
            {
                if(!FirstHourStep("temperature"))yield break;
                yield return TemperatureReadAndCompare(FirstHourCheck);if(firstHourFailureRecorded)yield break;
                ReturnToCorridor();SelectObject("window");yield return new WaitForSecondsRealtime(.5f);yield return FirstHourReadGuide();
            }
            if(!FirstHourStep("window_close"))yield break;
            yield return FirstHourWindowCycle(dir,"window");if(firstHourFailureRecorded||!FirstHourStep("neighbor_close"))yield break;
            ReturnToCorridor();SelectObject("neighbor");yield return new WaitForSecondsRealtime(.5f);yield return FirstHourReadGuide();
            yield return FirstHourWindowCycle(dir,"neighbor");if(firstHourFailureRecorded)yield break;
            if(NightPreparationSystem.Enabled(Model.State)){yield return NightPreparationCapturedWork(dir);if(nightCaptureFailed||firstHourFailureRecorded)yield break;}
            if(StoryPumpSystem.Enabled(Model.State)){yield return StoryPumpPrepare(FirstHourCheck);if(firstHourFailureRecorded)yield break;}
            if(StoryWaterSystem.Enabled(Model.State)){yield return StoryWaterPrepare(FirstHourCheck);if(firstHourFailureRecorded)yield break;}
            if(!FirstHourStep("ration"))yield break;
            if(!FirstHourCheck(OpeningSystem.WindowsReady(Model.State),"both actual window closures are saved before rations and the night watch"))yield break;
            if(!FirstHourCheck(CaptureButton("Opening neighbor greeting")==null&&Int(Model.State,"day")==1,"first-day neighbor observation has no premature response button"))yield break;
            string beforeEarlySignal=Json.Stringify(Model.State);var earlySignal=Model.Perform("interaction_begin",Payload("kind","neighbor_signal"));
            if(!FirstHourCheck(!earlySignal.Ok&&beforeEarlySignal==Json.Stringify(Model.State),"first-day lamp response is unavailable without time, energy or state changes"))yield break;
            ReturnToCorridor();OpenRoom("kitchen");yield return null;RationDialog();yield return null;yield return FirstHourReadGuide();if(!FirstHourClick("Choice: Экономный · сейчас"))yield break;yield return null;
            if(!FirstHourStep("watch")||!FirstHourEarlyRestBlocked("before choosing the actual night watch"))yield break;
            ReturnToCorridor();OpenRoom("bedroom");yield return null;
            if(!FirstHourRoomPointer("Дежурство","Room artwork"))yield break;yield return null;yield return FirstHourReadGuide();
            yield return FirstHourFrame(dir,"night_preparation");if(!FirstHourClick("Opening watch: vera"))yield break;yield return null;
            if(!FirstHourStep("night_start"))yield break;
            if(Model.TimeCycleEnabled)
            {
                yield return StoryAlarmPhysicalArm("morning",FirstHourCheck);yield return null;if(firstHourFailureRecorded)yield break;
                if(!FirstHourRoomPointer("Молитвенник","Room artwork"))yield break;yield return null;
                if(StoryPrayerSystem.Enabled(Model.State)){if(!FirstHourClick("Story prayer read"))yield break;yield return null;}
                yield return new WaitForSecondsRealtime(.9f);yield return FirstHourFrame(dir,"prayer_book");
                if(!FirstHourRoomPointer("Правая страница","Prayer book physical page input"))yield break;
                float nightDeadline=Time.unscaledTime+8;
                if(StoryPrayerSystem.Enabled(Model.State))
                {
                    while(!StoryPrayerSystem.Ready(Model.State)&&Time.unscaledTime<nightDeadline)yield return null;
                    if(!FirstHourCheck(StoryPrayerSystem.Ready(Model.State)&&Model.Phase()=="Вечер"&&modalKind=="story_prayer","real prayer reading prepares the shift without choosing it automatically"))yield break;
                    yield return null;if(StoryBoltSystem.Enabled(Model.State)&&!StoryBoltSystem.NightReady(Model.State)){if(!FirstHourClick("Story bolt night prepare"))yield break;yield return StoryBoltPhysicalPrepare("closed",true,FirstHourCheck);if(firstHourFailureRecorded)yield break;if(!FirstHourClick("Story bolt continue"))yield break;yield return null;}if(StoryHatchSystem.Enabled(Model.State)&&!StoryHatchSystem.Ready(Model.State)){if(!FirstHourClick("Story hatch night prepare"))yield break;yield return StoryHatchPhysicalPrepare(FirstHourCheck,OpenStoryPrayer);if(firstHourFailureRecorded)yield break;}if(!FirstHourClick("Story prayer confirm night"))yield break;
                }
                while(Model.Phase()!="Ночь"&&Time.unscaledTime<nightDeadline)yield return null;
                if(!FirstHourCheck(Model.Phase()=="Ночь","real prayer pages and explicit story confirmation reach night; legacy remains automatic"))yield break;
            }
            else {if(!FirstHourClick("Opening rest until knock"))yield break;yield return null;}
            if(!physicalArrival)
            {
                for(int waiting=0;Str(Model.State,"visitor")==""&&waiting<8;waiting++)
                {
                    if(!FirstHourStep("night_wait"))yield break;
                    var wait=Model.Perform("wait",Payload("minutes",30));if(!FirstHourCheck(wait.Ok,"real waiting advances to the first knock: "+wait.Message))yield break;yield return null;
                }
                yield return FirstHourMeetLevAndRepair(dir);if(firstHourFailureRecorded)yield break;
            }
            else if(!FirstHourCheck(Bool(Map(Get(Model.State,"flags")),"lev_guide_admitted")&&Bool(Map(Get(Model.State,"flags")),"lev_generator_guidance_heard")&&Bool(Map(Get(Model.State,"flags")),"first_night_generator_fixed")&&FirstDaysSystem.PowerOn(Model.State)&&Str(Model.State,"visitor")!="lev","night transition retains the actual earlier Lev admission and repair without repeating the outage or first knock"))yield break;
            ReturnToCorridor();OpenRoom("kitchen");yield return null;OpenNpc("lev");yield return FinishFeedbackDialogue();
            if(!FirstHourCheck(!modalUI.GetComponentsInChildren<Button>().Any(b=>b.name=="Conversation question: work"||b.name=="Conversation question: generator_repair")&&modalUI.GetComponentsInChildren<Button>().Any(b=>b.name=="Conversation question: first_night"||b.name=="Conversation question: world"),"Lev's real night dialogue shows an allowed topic and never repeats the completed repair lesson"))yield break;
            yield return FirstHourFrame(dir,"lev_repaired_dialogue");
            ReturnToCorridor();SelectObject("mirror");yield return null;yield return FirstHourReadGuide();
            if(!FirstHourCheck(modalKind!="mirror"&&!OpeningSystem.ReflectionReady(Model.State),"First night has no unintroduced mirror inspection"))yield break;
            if(Model.TimeCycleEnabled)
            {
                if(Str(Model.State,"visitor")==""){OpenRoom("bedroom");yield return null;SleepDialog();yield return null;yield return FirstHourReadGuide();yield return FirstHourSecureBoltBeforeSleep();if(firstHourFailureRecorded)yield break;if(!FirstHourClick(FirstHourMorningButton()))yield break;yield return null;}
                if(!FirstHourCheck(Str(Model.State,"visitor")=="nina","Another visitor arrives during the same first night"))yield break;
                if(Str(Model.State,"visitor")=="nina")
                {ReturnToCorridor();SelectObject("door");yield return new WaitForSecondsRealtime(.5f);yield return FirstHourPeepholeObservation();yield return FinishFeedbackDialogue();var question=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name.StartsWith("Door question: "));if(!FirstHourCheck(CaptureClick(question?.gameObject),"Nina can be questioned at the door"))yield break;yield return FinishFeedbackDialogue();if(!FirstHourClick("Choice: Решить у порога"))yield break;yield return FinishFeedbackDialogue();if(!FirstHourAdmit())yield break;yield return FirstHourBoltAdmission();yield return new WaitForSecondsRealtime(.7f);}
                var personalWatch=Model.Perform("opening_prepare",Payload("watch","player"));
                if(!FirstHourCheck(personalWatch.Ok,"the player can choose a personal watch before sleeping"))yield break;
                Screen.SetResolution(1280,720,false);yield return new WaitForSecondsRealtime(.3f);
                ReturnToCorridor();OpenRoom("bedroom");yield return null;SleepDialog();yield return null;yield return FirstHourReadGuide();
                yield return FirstHourSecureBoltBeforeSleep();if(firstHourFailureRecorded)yield break;
                string watchWarning=OpeningSystem.SleepWatchWarning(Model.State);
                var sleepButton=CaptureButton(FirstHourMorningButton(true));
                if(!FirstHourCheck(watchWarning.Length>0&&modalUI.GetComponentsInChildren<Text>().Any(t=>t.text.Contains(watchWarning))&&sleepButton!=null&&(!StoryMode||sleepButton.GetComponentInChildren<Text>().text.Contains("без дежурного")),"the actual sleep screen explains cancelling a personal watch and labels unguarded sleep"))yield break;
                var sleepCorners=new Vector3[4];sleepButton.GetComponent<RectTransform>().GetWorldCorners(sleepCorners);
                if(!FirstHourCheck(sleepCorners.All(p=>p.x>=0&&p.y>=0&&p.x<=Screen.width&&p.y<=Screen.height),"the new personal-watch sleep choice fits the actual 1280 by 720 screen"))yield break;
                yield return FirstHourFrame(dir,"personal_watch_sleep");if(!FirstHourCheck(ValidateCaptures(dir,new[]{"personal_watch_sleep"}),"personal-watch screenshot validates at its actual 1280 by 720 resolution"))yield break;CloseModal();
                Screen.SetResolution(firstHourWidth,firstHourHeight,false);yield return new WaitForSecondsRealtime(.3f);
                var companionWatch=Model.Perform("opening_prepare",Payload("watch","vera"));
                if(!FirstHourCheck(companionWatch.Ok&&OpeningSystem.SleepWatchWarning(Model.State)=="","restoring Vera's watch restores guarded sleep advice"))yield break;
                SleepDialog();yield return null;yield return FirstHourReadGuide();yield return FirstHourSecureBoltBeforeSleep();if(firstHourFailureRecorded)yield break;if(!FirstHourClick(FirstHourMorningButton()))yield break;yield return null;
            }
            else {OpenFirstDaysPlan();yield return null;if(!FirstHourClick("Choice: Передохнуть до утра"))yield break;yield return null;}
            if(!FirstHourCheck(!OpeningSystem.Active(Model.State)&&Int(Model.State,"day")==2,"first morning releases full gameplay"))yield break;
            OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.2f);yield return FirstHourFrame(dir,"first_morning");
            OpenRoom(Str(Npc("vera"),"location"));yield return null;
            if(!FirstHourClick("Resident in room: vera"))yield break;yield return FinishFeedbackDialogue();
            var morning=Map(Get(Npc("vera"),"current_dialogue"));var morningFlags=Map(Get(Model.State,"flags"));string morningLine=Str(morningFlags,"first_morning_vera_line");
            if(!FirstHourCheck(Bool(morningFlags,"first_morning_observed"),"the first morning observation is recorded"))yield break;
            if(!FirstHourCheck(Str(morning,"topic")=="first_morning"&&Str(morning,"text")==morningLine,"Vera's current dialogue retains the saved morning observation"))yield break;
            string originalMorning=MorningAftermathSystem.Text(Str(Map(Get(Map(Get(Model.State,"campaign_state")),"outcomes")),"lev"));
            bool matchesMorning=StoryRecordPlayerSystem.Enabled(Model.State)?morningLine.StartsWith(originalMorning+"\n\n",StringComparison.Ordinal)&&morningLine.Substring(originalMorning.Length).Contains("проигрывателя")&&morningLine.Substring(originalMorning.Length).Contains(StoryMode?"1 энергии":"двадцать минут"):morningLine==originalMorning;
            if(!FirstHourCheck(matchesMorning,"the saved morning retains the complete original admission outcome and the new optional music guidance"))yield break;
            if(!FirstHourCheck(FirstHourReadDialogue(morningLine),"the real NPC conversation displays every page of Vera's morning observation and finishes on its last page"))yield break;
            yield return FirstHourReachResponse(b=>b.name=="Conversation question: reflection_lead","Vera's mirror introduction");if(firstHourFailureRecorded)yield break;
            if(!FirstHourClick("Conversation question: reflection_lead"))yield break;yield return FinishFeedbackDialogue();
            if(!FirstHourCheck(OpeningSystem.ReflectionReady(Model.State)&&FirstHourQuestionRead("vera","reflection_lead"),"Vera's selected reflection introduction is remembered and fully read on the second day"))yield break;
            ReturnToCorridor();World.FocusPointForCapture("mirror");SelectObject("mirror");yield return null;yield return FirstHourReadGuide();
            if(!FirstHourClick("Choice: Повести лампой"))yield break;yield return new WaitForSecondsRealtime(1.6f);
            yield return FirstHourFrame(dir,"reflection");if(!FirstHourClick("Mirror record observation"))yield break;yield return null;
            SelectObject("mirror");yield return null;yield return FirstHourReadGuide();if(!FirstHourClick("Opening cover mirror"))yield break;yield return null;
            if(!FirstHourCheck(World.GetComponent<PlanarRoomMirror>().Covered,"towel choice changes actual hallway mirror"))yield break;
            save=Path.Combine(dir,"covered-mirror.json");if(!FirstHourCheck(Model.SaveGame(save)&&Model.LoadGame(save)&&World.GetComponent<PlanarRoomMirror>().Covered,"saved cloth restores its actual world material"))yield break;
            if(TaskSystem.Busy(Model.State,"vera")&&Str(Npc("vera"),"current_task")=="watch")
            {
                var watch=List(Get(Model.State,"tasks")).Select(Map).First(t=>Str(t,"npc")=="vera");
                int remaining=Math.Max(1,Int(watch,"finish_at")-((Int(Model.State,"day")-1)*1440+Int(Model.State,"minute")));
                var waitForWatch=Model.Perform("wait",CoreData.Obj("minutes",remaining));
                if(!FirstHourCheck(waitForWatch.Ok&&!TaskSystem.Busy(Model.State,"vera"),"Vera finishes her actual watch before a personal story"))yield break;
            }
            OpenRoom(Str(Npc("vera"),"location"));yield return null;if(!FirstHourClick("Resident in room: vera"))yield break;yield return FinishFeedbackDialogue();
            if(!FirstHourCheck(!modalUI.GetComponentsInChildren<Button>().Any(b=>b.name=="Choice: Личная история"),"personal scenes are offered directly without an empty intermediate menu"))yield break;
            yield return FirstHourReachResponse(b=>b.name.StartsWith("Choice: Обсудить: "),"Vera's personal scene");if(firstHourFailureRecorded)yield break;
            var storyButton=modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name.StartsWith("Choice: Обсудить: "));if(!FirstHourCheck(CaptureClick(storyButton?.gameObject),"authored personal scene opens after first morning"))yield break;yield return FinishFeedbackDialogue();
            string storyActive=Str(Map(Get(Model.State,"flags")),"story_active_vera");if(!FirstHourCheck(storyActive.Length>0,"Vera's chosen personal scene is active"))yield break;
            var storyScene=CharacterStorySystem.Begin(Model.State,Model.Content,"vera");var storyChoice=List(Get(storyScene,"choices")).Select(Map).FirstOrDefault(c=>Str(c,"id")=="listen");
            if(!FirstHourCheck(Str(storyScene,"id")==storyActive&&storyChoice!=null&&FirstHourReadDialogue(Str(storyScene,"opening")),"the current story runner's scene and final opening page are shown before answering"))yield break;
            yield return FirstHourFrame(dir,"vera_story");if(!FirstHourClick("Story answer: listen"))yield break;yield return FinishFeedbackDialogue();
            var storyReply=Map(Get(Npc("vera"),"current_dialogue"));string actualReply=Str(storyChoice,"npc_reply");
            if(!FirstHourCheck(Bool(Map(Get(Model.State,"flags")),"story_done_vera_"+storyActive)&&Str(storyReply,"topic")=="personal_story"&&Str(storyReply,"text")==actualReply&&Str(Model.LastSceneResult,"text").Contains(actualReply)&&FirstHourReadDialogue(actualReply),"the selected personal reply is recorded and remains fully read on screen"))yield break;
            yield return FirstHourDutyBoard(dir);if(firstHourFailureRecorded)yield break;
            ReturnToCorridor();OpenRoom("bedroom");yield return null;OpenNpc("lev");yield return FinishFeedbackDialogue();
            if(!FirstHourCheck(NarrativeSystem.CurrentDialogue(Model.State,Model.Content,"lev").Count==0&&FirstHourReadDialogue(NarrativeSystem.Greeting(Model.State,Model.Content,"lev"))&&!modalUI.GetComponentsInChildren<Button>().Any(b=>b.name.StartsWith("Conversation question: ",StringComparison.Ordinal)),"resting Lev's actual UI replaces old speech with a current greeting and offers no blocked questions"))yield break;
            if(!FirstHourCheck(TaskSystem.Busy(Model.State,"lev")&&Str(Npc("lev"),"current_task")=="rest"&&!modalUI.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("Можно обсудить работу.")),"the resting resident's actual task agrees with his reply and offers no contradictory work caption"))yield break;
            yield return FirstHourFrame(dir,"lev_resting_dialogue");
            string beforeReplay=Json.Stringify(Model.State);ReturnToCorridor();ReturnToMenu();ReplayPrologue();AdvanceCinematic();AdvanceCinematic();yield return null;
            if(!FirstHourClick("Prologue skip"))yield break;yield return null;if(!FirstHourCheck(Json.Stringify(Model.State)==beforeReplay,"replaying native prologue leaves campaign progress untouched"))yield break;
            string[] frames={"bunker_radio","bunker_hatch_closed","bunker_hatch","forest","arrival_switch","water_checked","fuel_checked","arrival_generator","bunker_contact","arrival","vera_plan","radio_controls","local_radio","window","window_open","window_closing","window_closed","window_opening","window_opened","neighbor_open","neighbor_closing","neighbor_closed","neighbor_opening","neighbor_opened","night_preparation","prayer_book","lev_world","lev_guidance","generator","reflection","first_morning","vera_story"};
            frames=frames.Concat(new[]{"generator_repaired_hints","lev_repaired_dialogue","duty_board","duty_assignment","lev_resting_dialogue"}).ToArray();
            if(NightPreparationSystem.Enabled(Model.State))frames=frames.Concat(NightPreparationWorkFrames).ToArray();
            if(Model.TimeCycleEnabled)frames=frames.Concat(new[]{"personal_watch_sleep"}).ToArray();
            if(firstHourFailureRecorded||!FirstHourCheck(ValidateCaptures(dir,frames.Where(name=>name!="personal_watch_sleep").ToArray()),"all remaining first-hour screenshots validate at 1920 by 1080"))yield break;
            Debug.Log("FIRST_HOUR_PLAYER_OK: real arrival checks and bunker report, one current goal without hover flooding, rejected early rest without mutation, two animated window cycles and saved closure, actual night repair after Lev, remembered morning and personal dialogue, "+frames.Length+" real frames");RestoreCapturePreferences();Application.Quit(0);
        }
    }
}
