using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UIEventSystem = UnityEngine.EventSystems.EventSystem;

namespace AfterTheKnock
{
    public sealed partial class ShelterView : MonoBehaviour
    {
        public GameModel Model { get; private set; }
        public CorridorWorld World { get; private set; }
        public bool UsesCorridorWorld => World != null;
        public int InteractableCount => World != null ? World.Points.Count : 0;
        public bool ClockSeen { get; private set; }
        public string FocusId { get; private set; } = "hub";
        public Vector3 CameraForward => World != null ? World.Eye.transform.forward : Vector3.zero;
        public bool MovementEnabled { get; private set; }
        public bool RoomOverlayActive => roomUI != null && roomUI.activeSelf;
        public bool RoomOverlayFullscreen => roomArtwork != null && roomArtwork.rectTransform.anchorMin == Vector2.zero && roomArtwork.rectTransform.anchorMax == Vector2.one;
        public int VisualDisturbanceCount { get; private set; }
        public bool VisualDisturbanceActive { get; private set; }
        public int PermanentSidePanelCount => 0;
        public bool ExteriorViewActive => exteriorScene!=null&&modalUI!=null&&modalKind=="exterior";
        public string ExteriorArtworkPath => ExteriorViewActive?exteriorScene.ArtworkPath:"";
        public string ExteriorVisitorId => ExteriorViewActive?exteriorScene.VisitorId:"";
        public string EventIllustrationPath => modalKind=="event"?eventArtworkPath:"";
        public string ActivePortraitMood => activePortrait!=null?activePortrait.ActiveMood:"";
        public bool ActivePortraitMotion => activePortrait!=null&&activePortrait.IsAnimated&&activePortrait.gameObject.activeInHierarchy;
        public int DoorQuestionButtonCount { get { int count=0;if(modalUI!=null)foreach(var button in modalUI.GetComponentsInChildren<Button>())if(button.name.StartsWith("Door question: ",StringComparison.Ordinal))count++;return count; } }
        public bool DialogueTyping => typingActive;
        public bool DialogueHasNext => dialoguePages!=null&&dialoguePage<dialoguePages.Count-1;
        public bool DialogueSpeechActive => dialogueSpeechActive;
        public bool DialogueSpeechConsumed => dialogueSpeechConsumed;
        public string CurrentDialogueText => typingLine!=null?typingLine.text:"";
        public float AudioSignalLevel => atmosphere!=null?atmosphere.AudibleSignalLevel:0;
        static Color C(string hex) => ShelterArt.C(hex);
        readonly Color paper=C("d8ceac"),sage=C("868e73"),warm=C("c4a06a"),blood=C("88443b"),coal=C("161713");
        readonly Dictionary<string,string> names=new Dictionary<string,string>{{"window","Окно во двор"},{"neighbor","Окно к соседу"},{"radio","Радио"},{"thermometer","Термометр"},{"clock","Часы"},{"generator","Генератор"},{"door","Входная дверь"},{"journal","Журнал"},{"map","Карта"},{"mirror","Зеркало"},{"music","Проигрыватель"},{"rooms","Комнаты"},{"rats","Следы крыс"}};
        readonly Dictionary<string,string> resources=new Dictionary<string,string>{{"food","еда"},{"water","вода"},{"medicine","лекарства"},{"fuel","топливо"},{"materials","материалы"},{"ammo","патроны"}};
        readonly Dictionary<string,Sprite> artCache=new Dictionary<string,Sprite>();
        Font bodyFont,displayFont,utilityFont; Canvas canvas; RectTransform canvasRoot;
        GameObject hud,menuUI,roomUI,modalUI; RectTransform modalBody;
        Text dayText,timeText,hintText,noticeText,visitorText; RawImage roomArtwork; RoomStage roomStage;
        AudioSource sounds; AudioClip knock,radioNoise,uiTick; AmbientAudio atmosphere;
        ExteriorSceneView exteriorScene;PortraitMotion activePortrait;string eventArtworkPath="";
        readonly Dictionary<string,string> portraitMoods=new Dictionary<string,string>();
        Vector3 approachPosition;float approachFov;bool cameraApproached;
        bool playing,transitioning,hallucinationSeen;string modalKind="",modalSignature="",lastVisitor="",journalFilter="current",selectedJournalId="",currentRoomId="",residentSignature="";float noticeUntil;Coroutine typingCoroutine;Text typingLine;bool typingActive;
        List<string> dialoguePages;int dialoguePage;string dialogueSpeaker="",dialogueSource="";Button dialogueNext;
        readonly OpeningSpeechTiming dialogueReading=new OpeningSpeechTiming();
        bool dialogueSpeechActive,dialogueSpeechConsumed;string dialogueConsumedKey="";object dialogueState;Action dialogueFinished;
        ScrollRect dialogueReadingScroll;
        bool visitorDecisionPage;string decisionVisitor="";int visitorTopicPage;bool pendingDialogueEvent;

        void Start()
        {
            GamePreferences.ApplyDisplay(Array.IndexOf(Environment.GetCommandLineArgs(),"-captureDir")<0);
            bodyFont=Resources.Load<Font>("Fonts/Manrope")??Font.CreateDynamicFontFromOSFont(new[]{"Cambria","Constantia","Times New Roman"},20);
            displayFont=Resources.Load<Font>("Fonts/RobotoSlab")??bodyFont;
            utilityFont=bodyFont;
            string[] args=Environment.GetCommandLineArgs();int captureIndex=Array.IndexOf(args,"-captureDir");string profile=captureIndex>=0&&captureIndex<args.Length-1?Path.Combine(args[captureIndex+1],"isolated-profile"):Application.persistentDataPath;
#if UNITY_EDITOR
            // Editor smoke methods invoke Start outside Play Mode; they must never share a player's save slots.
            if(!Application.isPlaying&&captureIndex<0)profile=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".runtime","editor-smoke-profiles",Guid.NewGuid().ToString("N")));
#endif
            if(TesterMode)profile=TesterCatalog.ProfileDirectory(profile);
            var content=Array.IndexOf(args,"-legacyCapture")>=0?Map(Json.Parse(File.ReadAllText(Path.Combine(Application.streamingAssetsPath,"content.json")))):GameContent.Load(Application.streamingAssetsPath);
            if(TesterMode)testerContent=D.Clone(content);
            Model=new GameModel(content,profile);Model.NewGame();Model.Changed+=Refresh;
            World=CorridorWorld.Build(transform,displayFont,SelectObject,OnRoomReady);
            BuildCanvas();BuildHUD();BuildMenu();SetupAudio();horrorAtmosphere=HorrorAtmosphere.Install(gameObject,World,atmosphere,canvasRoot);SyncInput();
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-residentAimCapture")>=0){base.StartCoroutine(CaptureResidentAim(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-alarmClockCapture")>=0){base.StartCoroutine(CaptureAlarmClock(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-medicineCabinetCapture")>=0){base.StartCoroutine(CaptureMedicineCabinet(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-rationCrateCapture")>=0){base.StartCoroutine(CaptureRationCrate(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-fuelTransferCapture")>=0){base.StartCoroutine(CaptureFuelTransfer(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-nightPreparationCapture")>=0){base.StartCoroutine(CaptureNightPreparation(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyToolboxCapture")>=0){base.StartCoroutine(CaptureStoryToolbox(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyItemEpisodeCapture")>=0){base.StartCoroutine(CaptureStoryItemEpisodes(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyRadioCapture")>=0){base.StartCoroutine(CaptureStoryRadio(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyAlarmCapture")>=0){base.StartCoroutine(CaptureStoryAlarm(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-recordPlayerCapture")>=0){base.StartCoroutine(CaptureRecordPlayer(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyRecordPlayerCapture")>=0){base.StartCoroutine(CaptureStoryRecordPlayer(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyTemperatureCapture")>=0){base.StartCoroutine(CaptureStoryTemperature(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyMirrorCapture")>=0){base.StartCoroutine(CaptureStoryMirror(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyRatsCapture")>=0){base.StartCoroutine(CaptureStoryRats(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyWindowCapture")>=0){base.StartCoroutine(CaptureStoryWindow(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyNeighborCapture")>=0){base.StartCoroutine(CaptureStoryNeighbor(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyPeepholeCapture")>=0){base.StartCoroutine(CaptureStoryPeephole(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyPrayerCapture")>=0){base.StartCoroutine(CaptureStoryPrayer(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyBoltCapture")>=0){base.StartCoroutine(CaptureStoryBolt(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyHatchCapture")>=0){base.StartCoroutine(CaptureStoryHatch(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyPumpCapture")>=0){base.StartCoroutine(CaptureStoryPump(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-storyWaterCapture")>=0){base.StartCoroutine(CaptureStoryWater(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-mapInspectionCapture")>=0){base.StartCoroutine(CaptureMapInspection(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-prayerBookCapture")>=0){base.StartCoroutine(CapturePrayerBook(args[captureIndex+1]));return;}
            if(TesterMode){OpenTesterMenu();if(Array.IndexOf(args,"-testerCapture")<0)return;}
            else if(Array.IndexOf(args,"-quickplay")>=0)BeginGame();
            if(captureIndex>=0)RememberCapturePreferences();
            if(captureIndex>=0&&captureIndex<args.Length-1&&OpeningNaturalCapture){StartOpeningNaturalCapture(args[captureIndex+1]);return;}
            if(TesterMode&&captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-testerCapture")>=0){base.StartCoroutine(CaptureTester(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-toolboxCapture")>=0){StartCoroutine(CaptureToolbox(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-mainBreakerCapture")>=0){StartCoroutine(CaptureMainBreaker(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-cisternCapture")>=0){StartCoroutine(CaptureCistern(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-fuelInspectionCapture")>=0){StartCoroutine(CaptureFuelInspection(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-userFeedbackCapture")>=0){StartCoroutine(CaptureUserFeedback(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-woodDialogueCapture")>=0){StartCoroutine(CaptureWoodDialogue());return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-mainlineCapture")>=0){StartCoroutine(CaptureMainline(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-mechanicClarityCapture")>=0){StartCoroutine(CaptureMechanicClarity(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-firstHourCapture")>=0){StartCoroutine(CaptureFirstHour(args[captureIndex+1]));return;}
            if(captureIndex>=0&&captureIndex<args.Length-1&&Array.IndexOf(args,"-auditFixesCapture")>=0){StartCoroutine(CaptureAuditFixes(args[captureIndex+1]));return;}
            for(int i=0;i<args.Length-1;i++)if(args[i]=="-captureDir"&&Array.IndexOf(args,"-referenceCapture")<0)StartCoroutine(Array.IndexOf(args,"-environmentAudioCapture")>=0?CaptureEnvironmentAudio():Array.IndexOf(args,"-feedbackCapture")>=0?CaptureFeedback(args[i+1]):Array.IndexOf(args,"-modernizationCapture")>=0?CaptureModernization(args[i+1]):Array.IndexOf(args,"-characterModelCapture")>=0?CaptureCharacterModels(args[i+1]):Array.IndexOf(args,"-corridorDetailsCapture")>=0?CaptureCorridorDetails(args[i+1]):Array.IndexOf(args,"-menuCapture")>=0?CaptureMenus(args[i+1]):Array.IndexOf(args,"-basementCapture")>=0?CaptureBasement(args[i+1]):Array.IndexOf(args,"-developmentCapture")>=0?CaptureDevelopment(args[i+1]):Array.IndexOf(args,"-horrorCapture")>=0?CaptureHorror(args[i+1]):Array.IndexOf(args,"-campaignCapture")>=0?CaptureCampaign(args[i+1]):Array.IndexOf(args,"-roomStageCapture")>=0?CaptureRoomStages(args[i+1]):AutoCapture(args[i+1]));
        }
        new Coroutine StartCoroutine(IEnumerator routine){return base.StartCoroutine(TesterPresentationPause.Run(this,routine));}
        void OnDestroy(){ReleaseTesterFeedbackPause();ClearThoughts();RestoreCapturePreferences();if(Model!=null)Model.Changed-=Refresh;if(roomStage!=null)roomStage.Release();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
        void Update()
        {
            UpdateTester();
            if(TesterMode&&(Input.GetKeyDown(KeyCode.F1)||Input.GetKeyDown(KeyCode.F2)))return;
            UpdateAlarmClock();
            UpdateMedicineCabinet();
            if(TesterMode&&!playing&&Input.GetKeyDown(KeyCode.Escape)){OpenTesterMenu();return;}
            if(Model!=null)Model.PresentationTransitionActive=transitioning||cinematicActive;
            if(cinematicActive){UpdateCinematicInput();return;}
            if(Rebinding)return;
            if(recordPlayer!=null&&atmosphere!=null)recordPlayer.SetAudioGain(atmosphere.MasterVolume,atmosphere.MusicVolume);
            if(activeFuelTransfer!=null&&atmosphere!=null)activeFuelTransfer.SetAudioGain(atmosphere.MasterVolume,atmosphere.EffectsVolume);
            // A final latch/cap commit precedes its visual settling. Refresh completion once per frame.
            if(activeFuelTransfer!=null)RefreshTransferHint();
            if(activeRationCrate!=null)RefreshRationHint();
            if(sounds!=null&&atmosphere!=null)sounds.volume=.45f*atmosphere.MasterVolume*atmosphere.EffectsVolume;UpdateFirstDaysHUD();
            if(!playing){if(Input.GetKeyDown(KeyCode.Escape)&&modalUI!=null)CloseModal();return;}
            if(Input.GetKeyDown(KeyCode.F1)&&!transitioning&&modalKind!="event"&&modalKind!="ending"&&modalKind!="finale"&&!GamePreferences.Actions.Any(action=>GamePreferences.Key(action)==KeyCode.F1)){OpenGlossary();return;}
            if(MainlineOperationSceneActive&&modalUI==null&&!transitioning){OpenMainlineOperationScene();return;}
            if(DialogueSpeechActive&&(GamePreferences.Down("complete")||Input.GetKeyDown(KeyCode.Return))){AdvanceDialogue();return;}
            TickDialogueSpeech(Time.unscaledDeltaTime);
            if(Input.GetKeyDown(KeyCode.Escape)){if(modalUI!=null){if(modalKind=="settings"){BackFromSettings();}else if(modalKind=="finale"){CancelFinalePresentation();}else if(modalKind!="event"&&modalKind!="ending"){bool outcome=modalKind=="outcome";CloseModal();if(outcome)Refresh();}}else if(RoomOverlayActive)ReturnToCorridor();else if(!transitioning)ShowPause();}
            if(modalUI==null&&!transitioning){if(GamePreferences.Down("journal"))OpenJournal();if(GamePreferences.Down("people"))OpenPeople();if(GamePreferences.Down("plan")&&Model.CampaignEnabled){if(FirstDaysSystem.Guided(Model.State))OpenFirstDaysPlan();else OpenDayPlan();}if(GamePreferences.Down("listen"))OpenHouseInvestigation();}
            if(!transitioning&&GamePreferences.Down("save"))Save();
            if(MovementEnabled){World.PreviewInteraction=PreviewMechanicThought;hintText.text=World.HoverName.Length>0?GamePreferences.KeyLabel("interact")+"   "+World.HoverName:"";}
            if(noticeText!=null&&TesterPresentationPause.Time(this)>noticeUntil){var color=noticeText.color;color.a=Mathf.MoveTowards(color.a,0,Time.unscaledDeltaTime*.4f);noticeText.color=color;}
        }
        void BuildCanvas()
        {
            if(UIEventSystem.current==null){var e=new GameObject("Event system");e.transform.SetParent(transform);e.AddComponent<UIEventSystem>();e.AddComponent<StandaloneInputModule>();}
            var o=new GameObject("Quiet interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));o.transform.SetParent(transform,false);canvas=o.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvasRoot=o.GetComponent<RectTransform>();
            var scaler=o.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1440,900);scaler.matchWidthOrHeight=.5f;
        }
        void BuildHUD()
        {
            hud=Node("Corridor HUD",canvasRoot).gameObject;Fill(hud.GetComponent<RectTransform>());
            var shade=Image("Header shadow",hud.transform,FadeSprite(false));Box(shade.rectTransform,0,0,1440,140);shade.raycastTarget=false;shade.color=new Color(0,0,0,.42f);
            dayText=At("ДЕНЬ 01",hud.transform,45,33,340,31,24,paper,displayFont);timeText=At("День · время неизвестно",hud.transform,46,70,380,25,14,sage,utilityFont);
            var dot=Text("·",hud.transform,26,paper);Center(dot.rectTransform,0,0,20,24);dot.alignment=TextAnchor.MiddleCenter;dot.color=new Color(paper.r,paper.g,paper.b,.48f);
            hintText=Text("",hud.transform,20,paper);Bottom(hintText.rectTransform,0,119,920,34);hintText.alignment=TextAnchor.MiddleCenter;Shadow(hintText);
            visitorText=Text("",hud.transform,18,warm);Bottom(visitorText.rectTransform,0,160,980,32);visitorText.alignment=TextAnchor.MiddleCenter;Shadow(visitorText);
            noticeText=Text("",canvasRoot,18,paper);Bottom(noticeText.rectTransform,0,76,1080,31);noticeText.alignment=TextAnchor.MiddleCenter;Shadow(noticeText);BuildFirstDaysHUD();hud.SetActive(false);
        }
        void BuildMenu(){BuildMainMenu();}
        public void BeginGame(){ClearThoughts();if(AuthoredPrologue&&OpeningSystem.Profile(Model.State)&&!Bool(Map(Get(Model.State,"flags")),"opening_prologue_finished")){playing=false;ShowPrologueScene(Int(Map(Get(Model.State,"flags")),"opening_prologue_step"));return;}playing=true;menuUI.SetActive(false);hud.SetActive(true);transitioning=false;CloseRoom();CloseModal();FocusId="hub";Refresh();SyncInput();}
        void OnRoomReady(string id){OpenRoom(id);}
        public void ReturnToCorridor(){CloseModal();CloseRoom();transitioning=false;FocusId="hub";if(playing)hud.SetActive(true);SyncInput();}
        void SyncInput(){SyncMenuBackdrop();bool overlay=modalUI!=null;if(menuUI!=null)menuUI.SetActive(!playing&&!overlay);if(hud!=null)hud.SetActive(playing&&!overlay&&roomUI==null&&!transitioning);MovementEnabled=playing&&!overlay&&roomUI==null&&!transitioning;if(World!=null)World.SetInputEnabled(MovementEnabled);if(atmosphere!=null&&World!=null)atmosphere.SetState(World.Lighting.IsNight,modalKind=="npc"||Str(Model.State,"visitor").Length>0,Map(Get(Model.State,"pending_event")).Count>0?.8f:Mathf.Max(Float(Map(Get(Model.State,"horror_state")),"pressure")/100f,Mathf.Clamp01((100-Float(Model.State,"sanity",80))/100f)),EngineSoundPower);SyncCellarPower();RefreshFirstDaysHUD();SyncHouseAtmosphere();RefreshManualPhase();if(Application.isPlaying){Cursor.lockState=MovementEnabled?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!MovementEnabled;}}
        public void SelectObject(string id)
        {
            if(TryOpenCellarHouseInvestigation(id))return;
            if(id=="basement_hatch"&&StoryHatchSystem.CanBegin(Model.State)){OpenStoryHatch();return;}
            if(id=="pump"&&StoryPumpSystem.Enabled(Model.State)&&StoryPumpSystem.CanPrepare(Model.State)){OpenStoryPump();return;}
            if(StoryWaterSystem.Enabled(Model.State)&&(id=="water_canister"||id=="cistern"&&Bool(Map(Get(Model.State,"flags")),"opening_water_checked")&&StoryWaterSystem.CanPrepare(Model.State))){OpenStoryWater();return;}
            if(id=="radio"&&OpeningSystem.NextStep(Model.State)=="bunker_contact"){OpenOpeningBunkerContact();return;}
            if(TryMainlinePoint(id))return;
            if(id=="electric_lights"&&Model.TimeCycleEnabled){ToggleElectricalLights();return;}
            if(id=="mirror"&&OpeningSystem.Profile(Model.State)&&!OpeningSystem.ReflectionReady(Model.State)){MirrorScene();return;}
            if(!IsRoom(id)&&id!="hub"&&id!="rooms"&&RequireMechanicGuide(id,()=>SelectObject(id)))return;
            if(SelectCellarObject(id)){FocusWorldObject(id);return;}if(IsRoom(id)){transitioning=true;SyncInput();World.BeginDoor(id);return;}if(id=="rooms"){SelectObject("kitchen");return;}if(id=="hub"){ReturnToCorridor();return;}if(id=="journal"){OpenJournal();return;}FocusId=id;if(id=="door"||id=="window"||id=="neighbor"){BeginExterior(id);return;}RenderObject(id);FocusWorldObject(id);Tick();
        }
        void BeginExterior(string id)
        {
            CloseModal(false);FocusId=id;transitioning=true;SyncInput();Tick();
            if(Application.isPlaying)StartCoroutine(ApproachExterior(id));else{RenderExterior(id);transitioning=false;SyncInput();}
        }
        IEnumerator ApproachExterior(string id)
        {
            approachPosition=World.Eye.transform.localPosition;approachFov=World.Eye.fieldOfView;cameraApproached=true;
            float elapsed=0;
            while(elapsed<.28f){if(FocusId!=id||!transitioning){RestoreApproach();yield break;}elapsed+=Time.unscaledDeltaTime;float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.28f));World.Eye.fieldOfView=Mathf.Lerp(approachFov,approachFov-7,t);World.Eye.transform.localPosition=approachPosition+Vector3.forward*(t*.10f);yield return null;}
            if(FocusId==id&&transitioning){RenderExterior(id);transitioning=false;SyncInput();}
        }
        void RestoreApproach(){if(!cameraApproached||World==null)return;World.Eye.transform.localPosition=approachPosition;World.Eye.fieldOfView=approachFov;cameraApproached=false;}
        void RenderExterior(string id)
        {
            if(id=="door"&&Model.ReturningEncounter().Count>0){ShowReturningEncounter();return;}
            if(id=="door"&&TryOpenStoryPeephole(()=>RenderExterior("door")))return;
            bool hadReadReply=modalUI!=null&&modalKind=="exterior"&&FocusId=="door"&&DialogueSpeechConsumed;
            string readSource=dialogueSource,readSpeaker=dialogueSpeaker,readEncounter=decisionVisitor;
            var snapshot=Model.ExteriorSnapshot(id);FocusId=id;
            string path=Str(snapshot,"art","Art/Exterior/porch"),visitor=Str(snapshot,"portrait_id");bool night=Bool(snapshot,"night");string lastQuestion=Str(snapshot,"last_question"),mood=lastQuestion.Length==0?Str(snapshot,"mood","neutral"):lastQuestion=="weather"?"neutral":"alert";
            if(id=="door"&&visitor.Length>0)path=CharacterArtwork.DoorPath(visitor,mood);
            var body=SceneOverlay("exterior",path,night,id,visitor);
            if(id=="door")
            {
                Eyebrow(body,"ЧЕРЕЗ ГЛАЗОК / КРЫЛЬЦО");StoryPeepholeReadAgain(body,()=>RenderExterior("door"));StoryBoltReadAgain(body,()=>RenderExterior("door"),visitor.Length==0);
                if(visitor.Length>0)
                {
                    var encounterFlags=Map(Get(Model.State,"flags"));string encounterKey=visitor+"|"+Str(encounterFlags,"campaign_encounter")+"|"+Int(encounterFlags,"campaign_meeting");
                    if(decisionVisitor!=encounterKey){decisionVisitor=encounterKey;visitorDecisionPage=false;visitorOtherTopics=false;visitorTopicPage=0;}
                    string questionAnchor=encounterKey+"|"+lastQuestion;if(visitorQuestionAnchor!=questionAnchor){visitorQuestionAnchor=questionAnchor;visitorOtherTopics=false;visitorTopicPage=0;}
                    var npc=Npc(visitor);Heading(body,NarrativeSystem.VisitorName(Model.State,visitor),43);
                    var image=exteriorScene.Artwork;activePortrait=image.gameObject.AddComponent<PortraitMotion>();activePortrait.ConfigureDoor(image,visitor,mood);
                    if(CharacterArtwork.IsHost(visitor))activePortrait.SetHostPose(Model.CampaignEnabled?Mathf.Clamp(Int(Model.HostVisit(),"meeting",1)*2-1,1,8):lastQuestion=="route"?2:lastQuestion=="weather"?3:lastQuestion=="companion"?4:1,0);
                    string answer=Str(snapshot,"last_answer");string current=answer.Length>0?answer:Str(snapshot,"description",Str(npc,"door_text",Str(npc,"description")));if(visitor=="lev"&&answer.Length==0&&FirstDaysSystem.Guided(Model.State)&&!OpeningSystem.Profile(Model.State))current+="\n\n«На нашу группу напали на дороге. Мы разбежались. Одному признаку не верь — проверяй слова, самочувствие и записи вместе».";if(visitor=="host"&&Model.CampaignEnabled&&answer.Length==0){var visitLines=List(Get(Model.HostVisit(),"pose_lines"));if(visitLines.Count>0)current+="\n\n"+Convert.ToString(visitLines[0]);current+="\n\n"+Model.HostComment();}if(visitorDecisionPage)current="Выслушав гостя, вы решаете, что делать с дверью.";var line=Paragraph(body,"",20);line.name="Current dialogue line";MakeDialogue(line,visitor,current,hadReadReply&&readSource==current&&readSpeaker==visitor&&readEncounter==encounterKey);
                    var responseOptions=Node("Visitor response options",body);Vertical(responseOptions,8);
                    if(!visitorDecisionPage){var questions=Model.QuestionOptions();bool contextualAvailable=questions.Any(q=>Bool(q,"contextual"));
                    var topics=questions.Where(q=>!Bool(q,"asked")&&(visitorOtherTopics?!Bool(q,"contextual"):!contextualAvailable||Bool(q,"contextual"))).ToList();
                    int topicsPerPage=GamePreferences.TextScale>=1.25f?1:2;
                    int topicPages=Mathf.Max(1,(topics.Count+topicsPerPage-1)/topicsPerPage);visitorTopicPage=Mathf.Clamp(visitorTopicPage,0,topicPages-1);
                    foreach(var option in topics.Skip(visitorTopicPage*topicsPerPage).Take(topicsPerPage))
                    {
                        string question=Str(option,"id"),label=Str(option,"label");bool asked=Bool(option,"asked");if(asked)continue;
                        var button=Choice(responseOptions,label+(asked?" · уже спросили":"")+TimeLabel("door_question"),()=>Act("door_question",Payload("question",question)),!asked,20);button.name="Door question: "+question;button.interactable=!asked;
                        if(asked){var text=button.GetComponentInChildren<Text>();text.color=new Color(sage.r,sage.g,sage.b,.48f);var hover=button.GetComponent<ShelterTextHover>();hover.BaseColor=hover.HoverColor=text.color;}
                    }
                    if(topicPages>1){var pages=Row(responseOptions,42);if(visitorTopicPage>0)Choice(pages,"← Предыдущие вопросы",()=>{visitorTopicPage--;RenderExterior("door");},false,17).name="Visitor previous topics";if(visitorTopicPage<topicPages-1)Choice(pages,"Следующие вопросы →",()=>{visitorTopicPage++;RenderExterior("door");},false,17).name="Visitor next topics";}
                    if(visitorOtherTopics)Choice(responseOptions,"Вернуться к разговору",()=>{visitorOtherTopics=false;visitorTopicPage=0;RenderExterior("door");},false,19);
                    else if(contextualAvailable&&questions.Any(q=>!Bool(q,"contextual")))Choice(responseOptions,"Другие темы",()=>{visitorOtherTopics=true;visitorTopicPage=0;RenderExterior("door");},false,19);
                    Choice(responseOptions,"Решить у порога",()=>{visitorDecisionPage=true;RenderExterior("door");},lastQuestion.Length>0,20);
                    }else{
                    Eyebrow(responseOptions,"РЕШЕНИЕ У ПОРОГА");
                    bool guide=OpeningSystem.HoldFirstVisitor(Model.State);var first=Row(responseOptions,48);Choice(first,guide?"Впустить гостя":CharacterArtwork.IsHost(visitor)?"Открыть дверь":"Впустить",()=>StoryBoltVisitorDecision("door_admit"),true,20);if(!guide&&!CharacterArtwork.IsHost(visitor))Choice(first,"В изоляцию",()=>StoryBoltVisitorDecision("door_isolate"),false,20);
                    if(!guide){var second=Row(responseOptions,48);if(!Model.CampaignEnabled||!CharacterArtwork.IsHost(visitor))Choice(second,"Дать припасы",()=>StoryBoltVisitorDecision("door_supply"),false,19);Choice(second,"Отказать",()=>StoryBoltVisitorDecision("door_refuse"),false,20);}
                    Choice(responseOptions,"Ещё спросить",()=>{visitorDecisionPage=false;RenderExterior("door");},false,18);
                    }responseOptions.gameObject.SetActive(false);StartCoroutine(AfterTyping(responseOptions.gameObject));
                }
                else{Heading(body,Str(snapshot,"title","Пустое крыльцо"),47);Paragraph(body,Str(snapshot,"description"),22);Gap(body,18);HouseObjectAction(body,"door");Choice(body,"Присмотреться к порогу"+TimeLabel("door_peek"),()=>Act("door_peek"),true,20);if(StoryMode)Choice(body,"Ход истории",OpenStoryProgression,false,20);else Choice(body,"Подождать 30 минут",()=>Act("wait",Payload("minutes",30)),false,20);AddRiskyTests(body,"door");}
            }
            else if(id=="window"&&StoryWindowSystem.Enabled(Model.State))RenderStoryWindow(body,snapshot);
            else if(id=="neighbor"&&StoryNeighborSystem.Enabled(Model.State))RenderStoryNeighbor(body,snapshot);
            else
            {
                Eyebrow(body,id=="neighbor"?"СЕВЕРНОЕ ОКНО / ДОМ СОСЕДА":"ОКНО / САД ЗА ДОМОМ");Heading(body,Str(snapshot,"title",names[id]),48);Paragraph(body,Str(snapshot,"description"),22).name="Exterior description";
                string eventId=Str(snapshot,"event_id");if(eventId.Length>0&&eventId!="garden_quiet"&&eventId!="neighbor_lamp"){Gap(body,18);Eyebrow(body,"ЧТО-ТО ИЗМЕНИЛОСЬ");Small(body,id=="neighbor"?"Запомните свет в окнах. Следующее наблюдение может оказаться другим.":"В саду появился новый след. Наблюдение останется в журнале.",18,paper);}
                Gap(body,20);Choice(body,(id=="neighbor"?"Понаблюдать за домом":"Осмотреть двор")+TimeLabel(id=="neighbor"?"neighbor":"window"),()=>Act(id=="neighbor"?"neighbor":"window"),true,21);
                if(id=="neighbor"&&(eventId=="neighbor_request"||eventId=="neighbor_smoke")){bool answered=Bool(Map(Get(Model.State,"exterior")),"neighbor_signaled");var signal=Choice(body,answered?"Вы уже ответили светом":"Ответить светом · 1 топливо",()=>OpenItemInteraction("neighbor_signal"),false,20);signal.name="Neighbor signal";signal.interactable=!answered;if(answered){Paragraph(body,Str(Map(Get(Map(Get(Model.Content,"exterior")),"signal")),"answer","Сосед увидел ваш ответ."),19);var hover=signal.GetComponent<ShelterTextHover>();hover.BaseColor=hover.HoverColor=new Color(sage.r,sage.g,sage.b,.6f);}}
                Choice(body,"Открыть журнал",OpenJournal,false,20);
            }
            if(!(id=="window"&&StoryWindowSystem.Enabled(Model.State)||id=="neighbor"&&StoryNeighborSystem.Enabled(Model.State))){Gap(body,20);Choice(body,RoomOverlayActive?"Вернуться в комнату":"Отойти от "+(id=="door"?"двери":"окна"),CloseModal,false,19);}
            BuildWindowLatch(id);SyncInput();
        }
        RectTransform SceneOverlay(string kind,string path,bool night,string viewId="",string visitor="",string effect="")
        {
            CloseModal(false);modalKind=kind;eventArtworkPath=kind=="event"?path:"";modalUI=Layer(kind=="event"?"Illustrated event":"Exterior scene",1);
            var image=Image(kind=="event"?"Event artwork":"Exterior artwork",modalUI.transform,Art(path,()=>null));Fill(image.rectTransform);
            exteriorScene=modalUI.AddComponent<ExteriorSceneView>();exteriorScene.Configure(image,path,viewId,visitor,night,Str(Map(Get(Model.State,"weather")),"id","clear"),effect);
            if(viewId=="door")image.gameObject.AddComponent<PeepholeLens>().Configure(image);
            var vignette=Image("Peephole shadows",modalUI.transform,Vignette());Fill(vignette.rectTransform);vignette.color=new Color(1,1,1,viewId=="door"?.94f:.65f);
            var shade=Image("Dialogue shade",modalUI.transform,HorizontalFade());Fill(shade.rectTransform);shade.color=new Color(.008f,.014f,.011f,.99f);
            var top=Image("Exterior upper shade",modalUI.transform,FadeSprite(false));Box(top.rectTransform,0,0,1440,125);top.color=new Color(0,0,0,.70f);
            var back=Node("Exterior back",modalUI.transform);back.anchorMin=new Vector2(.035f,.922f);back.anchorMax=new Vector2(.34f,.973f);back.offsetMin=back.offsetMax=Vector2.zero;var link=Choice(back,"← Вернуться",CloseModal,false,18);Fill(link.GetComponent<RectTransform>());Kill(link.GetComponent<LayoutElement>());
            if(kind=="event")back.gameObject.SetActive(false);
            var root=Node("Scene reading area",modalUI.transform);root.anchorMin=new Vector2(.61f,.105f);root.anchorMax=new Vector2(.956f,.906f);root.offsetMin=root.offsetMax=Vector2.zero;
            var scroll=root.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=34;
            var viewport=Image("Reading viewport",root);viewport.color=Color.clear;viewport.raycastTarget=true;Fill(viewport.rectTransform);viewport.gameObject.AddComponent<RectMask2D>();scroll.viewport=viewport.rectTransform;
            modalBody=Node("Reading content",viewport.transform);modalBody.anchorMin=new Vector2(0,1);modalBody.anchorMax=Vector2.one;modalBody.pivot=new Vector2(.5f,1);modalBody.offsetMin=modalBody.offsetMax=Vector2.zero;Vertical(modalBody,11);modalBody.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=modalBody;
            var caption=Text(night?"НОЧЬ / СВЕТА СНАРУЖИ ПОЧТИ НЕТ":"ДОМ ПОМНИТ. ВЫ СМОТРИТЕ.",modalUI.transform,12,sage,utilityFont);BottomLeft(caption.rectTransform,50,39,735,25);Shadow(caption);
            // Keep the full scene opaque when an action replaces its illustration.
            scroll.gameObject.AddComponent<ReadingScrollIndicator>().Configure(scroll,sage,utilityFont);FrameReadingArea(root,viewport.rectTransform);SyncInput();FadeIn(modalUI,.18f);return modalBody;
        }
        void ScenePortrait(string id,string mood,bool night)
        {
            var image=Image("Event participant",modalUI.transform,Art(CharacterArtwork.RoomPath(id,mood),()=>null));image.rectTransform.anchorMin=new Vector2(.07f,-.08f);image.rectTransform.anchorMax=new Vector2(.55f,.93f);image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;image.preserveAspect=true;
            image.transform.SetSiblingIndex(2);activePortrait=image.gameObject.AddComponent<PortraitMotion>();activePortrait.Configure(image,id,mood,night?new Color(.66f,.87f,.81f):new Color(.91f,.95f,.88f));
        }
        Sprite HorizontalFade()
        {
            if(artCache.TryGetValue("scene_side_fade",out var cached))return cached;var t=new Texture2D(128,2,TextureFormat.RGBA32,false);for(int x=0;x<128;x++){float a=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.43f,.62f,x/127f));t.SetPixel(x,0,new Color(1,1,1,a));t.SetPixel(x,1,new Color(1,1,1,a));}t.Apply();return artCache["scene_side_fade"]=Sprite.Create(t,new Rect(0,0,128,2),new Vector2(.5f,.5f));
        }
        public void OpenRoom(string id)
        {
            if(id=="basement"){OpenBasement();return;}
            transitioning=true;CloseRoom();CloseModal(false);FocusId=id;currentRoomId=id;roomUI=Layer("Room: "+id,0);
            var roomSurface=new GameObject("Room artwork",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));roomSurface.transform.SetParent(roomUI.transform,false);roomArtwork=roomSurface.GetComponent<RawImage>();roomArtwork.raycastTarget=true;Fill(roomArtwork.rectTransform);roomStage=RoomStage.Create(transform,id,roomArtwork);roomStage.SetState(Model.State);var pointer=roomSurface.AddComponent<RoomObjectInput>();pointer.Stage=roomStage;pointer.Allowed=()=>roomUI!=null&&modalUI==null;AddGuideAccess(roomUI.transform);
            var top=Image("Room upper shade",roomUI.transform,FadeSprite(false));Box(top.rectTransform,0,0,1440,230);top.color=new Color(0,0,0,.54f);
            At("УСАДЬБА",roomUI.transform,64,48,450,25,12,sage,utilityFont);var title=At(RoomName(id),roomUI.transform,59,81,870,83,55,paper,displayFont);Shadow(title);DesignUpdate.BuildReturnControl(roomUI.transform,"В коридор",bodyFont,paper,ReturnToCorridor);
            switch(id)
            {
                case "kitchen":Hotspot("Печь",Vector2.zero,OpenStove);Hotspot("Пайки",Vector2.zero,RationDialog);Hotspot("Поручения",Vector2.zero,OpenDutyBoard);break;
                case "infirmary":Hotspot("Кушетка",Vector2.zero,()=>OpenRest("infirmary"));Hotspot("Лекарства",Vector2.zero,OpenMedical);Hotspot("Записи",Vector2.zero,OpenJournal);break;
                case "bedroom":Hotspot("Кровать",Vector2.zero,()=>OpenRest("bedroom"));Hotspot("Дежурство",Vector2.zero,OpenWatch);Hotspot("Зеркало",Vector2.zero,()=>SelectObject("mirror"));break;
                case "storage":Hotspot("Запасы",Vector2.zero,OpenStorage);Hotspot("Следы",Vector2.zero,OpenStoryRatsOrLegacy);Hotspot("Канистры",Vector2.zero,OpenStorage);break;
            }
            if(Model.TimeCycleEnabled&&id=="bedroom"){roomStage.ConfigureManualCycle(OpenPrayerBook,ToggleElectricalLights);roomStage.RegisterHousekeeping(OpenHousekeeping);}
            if(id=="bedroom"){roomStage.ConfigureAlarmClock(OpenAlarmClock);roomStage.SetAlarmClockState(Model.State);}
            DevelopmentRoomControls(id);if(id=="infirmary")roomStage.ConfigureMedicineCabinet(OpenMedical,bodyFont,Model.MedicineCabinetSnapshot());InstallHouseMemoryRoomControl(id);PlaceRoomResidents(id);roomControlsWidth=-1;ArrangeRoomControls();atmosphere?.SetRoom(id,ResidentsInRoom(id).Count);hud.SetActive(false);transitioning=false;SyncInput();RefreshManualPhase();FadeIn(roomUI,.35f);IntroduceRoomThought(id);
        }
        void PlaceRoomResidents(string roomId)
        {
            roomStage.SetState(Model.State);var visible=ResidentsInRoom(roomId);residentSignature=string.Join("|",visible.Select(id=>id+":"+Str(Npc(id),"room_slot")));
            for(int i=0;i<visible.Count;i++)
            {
                string id=visible[i];
                string character=Str(Npc(id),"character_id",id);var image=Image("Resident in room: "+id,roomUI.transform,Art(CharacterArtwork.RoomPath(character),()=>null));image.preserveAspect=true;image.raycastTarget=true;var rect=image.rectTransform;rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;roomStage.AddResident(image,id,i,visible.Count,character);
                var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;Style(button);button.onClick.AddListener(()=>OpenNpc(id));var hover=image.gameObject.AddComponent<ResidentRoomHover>();hover.image=image;hover.baseColor=Color.white;hover.highlightColor=new Color(1f,.88f,.66f,1f);hover.stage=roomStage;hover.residentId=id;
                if(Resources.Load<GameObject>("Environment/Characters/"+character)==null)image.gameObject.AddComponent<PortraitMotion>().Configure(image,character,portraitMoods.TryGetValue(id,out var residentMood)?residentMood:"neutral",Color.white);
            }
            foreach(var button in roomUI.GetComponentsInChildren<Button>())if(button.name.Contains("Return"))button.transform.SetAsLastSibling();
        }
        List<string> ResidentsInRoom(string roomId)
        {var visible=new List<string>();foreach(var npc in Model.Entities()){string status=Str(npc,"status"),location=Str(npc,"location");if(status!="resident"&&status!="isolated")continue;if(location=="hub")location="bedroom";if(location==roomId)visible.Add(Str(npc,"entity_id"));}return visible;}
        void RefreshRoomResidents()
        {
            if(roomUI==null)return;var old=new List<GameObject>();foreach(Transform child in roomUI.transform)if(child.name.StartsWith("Resident in room: ",StringComparison.Ordinal))old.Add(child.gameObject);
            if(residentSignature==string.Join("|",ResidentsInRoom(currentRoomId).Select(id=>id+":"+Str(Npc(id),"room_slot")))){foreach(var item in old){var motion=item.GetComponent<PortraitMotion>();string id=item.name.Substring("Resident in room: ".Length),wanted=portraitMoods.TryGetValue(id,out var mood)?mood:"neutral";if(motion!=null&&motion.ActiveMood!=wanted)motion.SetMood(id,wanted);}return;}
            foreach(var item in old)Kill(item);roomStage.ClearResidents();PlaceRoomResidents(currentRoomId);
        }
        void Hotspot(string label,Vector2 anchor,Action action)
        {
            roomStage.RegisterObject(label);
            Action activate=()=>{Tick();if(RequireMechanicGuide(MechanicGuideSystem.Key(currentRoomId,label),action))return;action();if(modalKind!="guide"){roomStage?.FocusObject(label);FrameRoomInteraction();}};roomStage.BindObject(label,activate);var target=roomStage.ObjectTarget(label);if(target!=null)target.Hovered=()=>PreviewMechanicThought(MechanicGuideSystem.Key(currentRoomId,label));
        }
        void RoomNote(string message){ShowThought(message);}
        void CloseRoom(){ClearThoughts();atmosphere?.SetRoom("corridor",0);if(roomStage!=null)roomStage.Release();roomStage=null;Kill(roomUI);roomUI=null;roomArtwork=null;currentRoomId="";residentSignature="";}

        void RenderObject(string id)
        {
            if(id=="rats"&&StoryRatsSystem.Enabled(Model.State)){OpenStoryRats();return;}
            if(id=="thermometer"&&StoryTemperatureSystem.Enabled(Model.State)){OpenStoryTemperature();return;}
            if(id=="alarm_clock"){OpenAlarmClock();return;}
            if(id=="medicine_cabinet"){OpenMedicineCabinet();return;}
            if(id=="music"){OpenRecordPlayer();return;}
            if(id=="map"){OpenMapInspection();return;}
            if(id=="window"||id=="door"||id=="neighbor"){RenderExterior(id);return;}
            if(id=="mirror"){MirrorScene();return;}
            var body=Overlay("object",680);Eyebrow(body,"УСАДЬБА / "+(names.ContainsKey(id)?names[id].ToUpperInvariant():"ОСМОТР"));Heading(body,names.ContainsKey(id)?names[id]:"Дом",id=="generator"||id=="map"?43:57);
            if(id=="generator"||id=="map"){if(id=="generator")RenderGeneratorControls(body);else RenderMap(body);Choice(body,"Отойти",CloseModal,false,18);return;}
            switch(id)
            {
                case "clock":if(StoryMode){Heading(body,Model.StoryPhaseLabel,46);RenderStoryProgression(body);break;}Heading(body,ClockSeen?Model.ClockText():"— : —",67,warm);Paragraph(body,"Осмотр предметов не двигает время. Разговоры и законченные дела занимают указанные минуты; сон переводит к утру или вечеру.");Choice(body,"Проверить часы",()=>Act("clock"),true);
                    AddSupplyTripClockAction(body);
                    if(Model.MainlineEnabled){var clockPlan=Model.MainlineSnapshot();if(Bool(clockPlan,"can_wait")){Small(body,"До следующего события: "+Int(clockPlan,"wait_minutes")+" мин. Можно заняться припасами и жильцами или дождаться встречи здесь. Еда, вода и работа генератора продолжают расходовать запас.",18,warm);Choice(body,"Дождаться встречи · "+Int(clockPlan,"wait_minutes")+" мин",()=>{var result=Model.Perform("mainline_wait");CloseModal();Refresh();Notice(result.Message,result.Ok?paper:warm);},true,21).name="Clock wait for mainline";}else if(Str(Model.State,"visitor").Length>0)Small(body,"Слышен стук: сначала ответьте у двери.",18,warm);}
                    break;
                case "window":Paragraph(body,"Стекло холодное. Цвет неба, осадки и движение во дворе могут подсказать больше, чем чужой прогноз.");Choice(body,"Посмотреть наружу",()=>Act("window"),true);break;
                case "radio":Eyebrow(body,"ЭФИР / СИГНАЛ ТЕРЯЕТСЯ");Paragraph(body,"Кто-то читает предупреждения между волнами помех. Голос звучит близко, будто динамик стоит в соседней комнате.");Choice(body,"Настроить частоту",()=>OpenItemInteraction("radio"),true);break;
                case "thermometer":Heading(body,LastTemperature(),67,warm);Paragraph(body,"Ртутный столбик дрожит. Сравните показание с небом и радиопомехами: окисленный датчик не расскажет всего.");Choice(body,"Снять показание",()=>Act("thermometer"),true);break;
                case "generator":RenderGeneratorControls(body);break;
                case "map":RenderMap(body);break;
                case "music":Paragraph(body,"На пластинке нет этикетки. Музыка на несколько минут заполняет промежутки между стуками за стеной.");Choice(body,"Поставить пластинку",()=>Act("music"),true);break;
                case "rats":Paragraph(body,"Крошки обрываются у плинтуса. Крысы замечают перемены раньше людей, но голод может заставить их остаться даже перед бедой.");Choice(body,"Проверить следы",()=>Act("rats"),true);Choice(body,"Пойти в кладовую",()=>{CloseModal();SelectObject("storage");});break;
                default:Paragraph(body,"Вы прислушиваетесь к дому.");break;
            }
            if(id=="generator")Choice(body,"Проверить признаки и метку",()=>OpenAuthoredInvestigation("generator"),false,19);if(id=="radio"&&Int(Model.State,"day")>1)Choice(body,"Сравнить голос и источник",()=>OpenAuthoredInvestigation("voice"),false,19);
            if(id=="radio"&&Int(Model.State,"day")>1){HouseObjectAction(body,"radio");AddRiskyTests(body,"radio");}if(RoomPlacementSystem.Enabled(Model.Content)&&(id=="door"||id=="generator"||id=="radio"&&Int(Model.State,"day")>1))Choice(body,"Осмотреть следы"+DurationLabel(8),()=>InspectDevelopment(id),false,20);if(id=="generator"&&RoomPlacementSystem.Enabled(Model.Content))Choice(body,"Подвал и насос",OpenBasement,false,20);
            Gap(body,15);Choice(InteractionFooter(body),RoomOverlayActive?"Вернуться в комнату":"Отойти",CloseModal,false,19);
        }
        void RenderMap(Transform body)
        {
            var viewport=body.parent.GetComponent<Image>();if(viewport!=null)viewport.color=new Color(.018f,.024f,.022f,.94f);
            if(Model.CampaignEnabled){RenderCampaignMap(body);return;}
            MapArtworkAside();Eyebrow(body,"ЛЕС / СТАРАЯ СТАНЦИЯ");Paragraph(body,"Маршрут обрывается у леса. Вылазка займёт несколько часов. Пока человек идёт по дороге, дом продолжает жить без него.");ShowTasks(body);
            foreach(var pair in Map(Get(Model.State,"npcs"))){if(Str(Map(pair.Value),"status")!="resident")continue;string id=pair.Key;Choice(body,"Отправить: "+Str(Map(pair.Value),"name",id),()=>Act("expedition",Payload("npc",id)));}Gap(body,12);Choice(body,"Уйти по найденному маршруту",()=>Act("leave"),true);Small(body,"Перед уходом проверьте путь, связь и готовность группы.",15);
        }
        public void OpenPeople()
        {
            FocusId="people";var body=Overlay("people",990);Eyebrow(body,"ЖИЛЬЦЫ УСАДЬБЫ");Heading(body,"Люди под одной крышей",49);Paragraph(body,"Поговорите с жильцами и проверьте их состояние. Готовку поручают у печи на кухне, отдых — у кровати, лечение — в лазарете. Пока вы обходите дом, люди продолжают свои дела.",20);
            foreach(var entity in Model.Entities())
            {
                var npc=entity;string status=Str(npc,"status");if(status=="outside"||status=="refused"||status=="dead"||status=="bunker")continue;string id=Str(npc,"entity_id"),character=Str(npc,"character_id",id);var row=Row(body,148);
                var portrait=Image("Resident portrait",row,Art(CharacterArtwork.RoomPath(character),()=>null));portrait.preserveAspect=true;var le=portrait.gameObject.AddComponent<LayoutElement>();le.preferredWidth=108;le.preferredHeight=145;le.minWidth=108;
                var copy=Column(row);Heading(copy,Str(npc,"name",id),30);Small(copy,Str(npc,"role"),16);Small(copy,StatusName(status)+" · "+HealthName(Int(npc,"health",100)),14,sage,utilityFont);Choice(copy,"Поговорить",()=>OpenNpc(id),false,19);Gap(body,7);
            }
            ShowTasks(body);Choice(body,RoomOverlayActive?"Вернуться в комнату":"Вернуться в коридор",CloseModal,false,19);
        }
        public void OpenNpc(string id)
        {
            if(BlockNightConversation(id))return;
            if(TryOpenMainlineDiscussion(id)||TryOpenWorldMainlinePerson(id))return;
            if(RenderMainlinePerson(id))return;
            if(Model.CampaignEnabled){RenderCampaignNpc(id);return;}
            FocusId="npc:"+id;var npc=Npc(id);var body=Overlay("npc",640);PortraitAside(id);Eyebrow(body,StatusName(Str(npc,"status")).ToUpperInvariant());Heading(body,Str(npc,"name",id),50);Small(body,Str(npc,"role"),17,warm);
            var current=Map(Get(npc,"current_dialogue"));string lineText=current.Count>0?Str(current,"text"):Str(npc,"description");var line=Paragraph(body,"",21);line.name="Current dialogue line";MakeDialogue(line,id,lineText);
            var actions=InteractionSection(body,"Разговор");actions.name="Resident response options";Small(actions,HealthName(Int(npc,"health",100))+". "+(Int(npc,"fatigue")>65?"Нужен отдых.":Int(npc,"fatigue")>30?"Усталость заметна.":"Силы ещё есть."),18,sage);Choice(actions,Model.TimeCycleEnabled?"Поговорить":"Поговорить · 25 минут",()=>Act("talk",Payload("npc",id)),true);Choice(InteractionFooter(body),"Закончить разговор",CloseModal,false,19);StartCoroutine(AfterTyping(actions.gameObject));
        }
        public void OpenJournal()
        {
            if(RequireMechanicGuide("evidence",OpenJournal))return;
            atmosphere?.PlayEnvironment("page",.35f);
            FocusId="journal";var body=Overlay("journal",1000);Eyebrow(body,"ЗАПИСИ, КОТОРЫЕ МОЖНО ПРОВЕРИТЬ");Heading(body,"Журнал",61);Paragraph(body,"Наблюдения, чужие слова и найденные страницы. Противоречие — повод подумать, а не готовый приговор.",20);
            var tabs=Row(body,46);foreach(string filter in new[]{"current","all","contradiction"}){string chosen=filter;string label=filter=="current"?"Текущее дело":filter=="all"?"Архив записей":"Расхождения";Choice(tabs,label,()=>{journalFilter=chosen;OpenJournal();},journalFilter==filter,18);}Gap(body,15);
            if(journalFilter=="current"){RenderFocusedJournal(body);Gap(body,10);Choice(body,"Убрать журнал",CloseModal,false,19);return;}
            var entries=List(Get(Model.State,"journal"));var filtered=new List<Dictionary<string,object>>();for(int i=entries.Count-1;i>=0;i--){var e=Map(entries[i]);string type=Str(e,"type",Str(e,"kind","observation"));if(journalFilter=="all"||type==journalFilter)filtered.Add(e);}
            if(filtered.Count==0)Paragraph(body,"На этой странице пока ничего нет. Посмотрите в окно, проверьте приборы и поговорите с людьми.",22);
            else
            {
                if(selectedJournalId==""||!filtered.Exists(x=>Str(x,"id")==selectedJournalId))selectedJournalId=Str(filtered[0],"id");var columns=Row(body,0);var list=Column(columns);var detail=Column(columns);list.GetComponent<LayoutElement>().preferredWidth=445;list.GetComponent<LayoutElement>().flexibleWidth=0;detail.GetComponent<LayoutElement>().preferredWidth=450;detail.GetComponent<LayoutElement>().flexibleWidth=0;
                for(int i=0;i<filtered.Count;i++){var e=filtered[i];string id=Str(e,"id"),type=Str(e,"type",Str(e,"kind","observation")),title=Str(e,"source","Запись");string text=Str(e,"text",Str(e,"body"));string summary=text.Length>84?text.Substring(0,81)+"…":text;DesignUpdate.BuildJournalEntry(list,type,title,summary,id==selectedJournalId,utilityFont,paper,sage,()=>{selectedJournalId=id;OpenJournal();});}
                var selected=filtered.Find(x=>Str(x,"id")==selectedJournalId);int discoveredMinute=Int(selected,"minute");Small(detail,"ДЕНЬ "+Int(selected,"day",1)+(!StoryMode&&ClockSeen?" · "+(discoveredMinute/60).ToString("00")+":"+(discoveredMinute%60).ToString("00"):"")+" · "+JournalType(Str(selected,"type",Str(selected,"kind","observation"))).ToUpperInvariant(),13,warm,utilityFont);Heading(detail,Str(selected,"source","Запись"),29);var selectedText=Paragraph(detail,Str(selected,"text",Str(selected,"body")),20);selectedText.name="Selected journal detail";
                if(Str(selected,"claim")=="unresolved")Small(detail,"Причина расхождения пока неизвестна.",14,sage);
                foreach(var linkedId in List(Get(selected,"contradictions"))){string linked=Convert.ToString(linkedId);var linkedEntry=entries.Find(x=>Str(Map(x),"id")==linked);if(linkedEntry!=null)Choice(detail,"Связано: "+Str(Map(linkedEntry),"source","Запись"),()=>{selectedJournalId=linked;journalFilter="all";OpenJournal();},false,16);}
                DevelopmentJournalControls(detail,selected);Small(detail,"Выберите запись слева, чтобы открыть подробности.",13,sage);
            }
            Gap(body,10);Choice(body,RoomOverlayActive?"Закрыть журнал":"Убрать журнал",CloseModal,false,19);
        }
        void RationDialog()
        {
            if(currentRoomId!="kitchen"){var prompt=Overlay("ration_location",760);Heading(prompt,"Пайки выбирают за кухонным столом",38);Choice(prompt,"Перейти на кухню",()=>GoToActivityRoom("kitchen"),true,21);Choice(prompt,"Вернуться",CloseModal,false,19);return;}
            if(RequireMechanicGuide("rations",RationDialog))return;
            if(TryOpenNightPreparation("rations"))return;
            var body=Overlay("ration",740);Eyebrow(body,"ЗАПАСЫ / РАБОТОСПОСОБНОСТЬ");Heading(body,"За общим столом",54);Paragraph(body,"Сокращение пайков оставит еду на завтра. Но голод накапливается: люди хуже работают, а терпения становится меньше.");
            var balance=Map(Get(Map(Get(Model.Content,"campaign")),"balance"));double food=Float(balance,"food_per_person_meal",1),water=Float(balance,"water_per_person_meal",.8f);int people=Model.Entities().Count(n=>Str(n,"status")=="resident"||Str(n,"status")=="isolated")+1;
            foreach(string mode in new[]{"full","economy","minimum"})
            {
                string chosen=mode;double factor=mode=="full"?1:mode=="economy"?.7:.4;
                Choice(body,RationName(mode)+(Str(Model.State,"ration")==mode?" · сейчас":""),()=>{CloseModal();Act("ration",new Dictionary<string,object>{{"mode",chosen},{"room","kitchen"}});},Str(Model.State,"ration")==mode,24);
                Small(body,(food*factor).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+" еды на человека за приём · всего "+(food*factor*people).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+" еды на "+people+" человек.",16,warm);
                Small(body,mode=="full"?"При достатке еды и воды: здоровье +2, голод −8, усталость −5; доверие жильцов +1. Утром +1 к энергии.":mode=="economy"?"Экономия 30%. Голод +3, усталость +3 за приём; здоровья и дополнительной энергии не восстанавливает.":"Экономия 60%. Голод +15, усталость +10, здоровье −4 и доверие −4 за приём.",16,sage);
            }
            Gap(body,15);Small(body,"Питание дважды в сутки. Вода: "+water.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+" на человека, всего "+(water*people).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+" за приём при любом пайке. Если еды или воды не хватит всем, здоровье игрока −20, жильцов −15.",16,warm);Small(body,SupplySentence(),17,sage);Choice(body,"Вернуться",CloseModal,false,19);
        }
        void SleepDialog()
        {
            if(Model.TimeCycleEnabled){OpenManualSleep();return;}
            if(currentRoomId!="bedroom"){var prompt=Overlay("sleep_location",760);Heading(prompt,"Сначала вернитесь к кровати",40);Choice(prompt,"Перейти в спальню",()=>GoToActivityRoom("bedroom"),true,21);Choice(prompt,"Вернуться",CloseModal,false,19);return;}
            if(RequireMechanicGuide("rest",SleepDialog))return;
            var body=Overlay("sleep",750);Eyebrow(body,"ПОКА ВАС НЕ БУДЕТ");Heading(body,"Закрыть глаза",58);Paragraph(body,"Сон вернёт силы. За эти часы могут исчезнуть припасы, замолчать генератор или прийти кто-то к двери. Решения будет принимать дежурный.");ShowTasks(body);foreach(int hours in new[]{4,6,8}){int chosen=hours;Choice(body,"Спать "+hours+" часов",()=>{CloseModal();Act("sleep",new Dictionary<string,object>{{"hours",chosen},{"room","bedroom"}});},hours==8,25);}Choice(body,"Ещё не время",CloseModal,false,19);
        }
        void ShowTasks(Transform body){var tasks=List(Get(Model.State,"tasks"));if(tasks.Count==0){Small(body,"Сейчас никто не занят. Можно поручить людям работу.",17,sage);return;}foreach(var t in tasks){var task=Map(t);Small(body,Str(Npc(Str(task,"npc")),"name",Str(task,"npc"))+" — "+TaskName(Str(task,"task")),18,sage);}}
        void ShowIntro(){prologueReplay=false;if(AuthoredPrologue)PrepareAuthoredPrologue();if(DiagnosticCapture||!Application.isPlaying)ShowPrologueScene(0);else ShowCinematicCard("Последние пайки мы оставили тем, кто не смог идти. Вода у всех на исходе.",()=>ShowPrologueScene(0));}
        void ShowIntroCard(int index){ShowPrologueScene(index);}
        void ShowEvent(Dictionary<string,object> ev)
        {
            string id=Str(ev,"id"),category=Str(ev,"type"),art="Art/Events/night_watch",effect="wind";
            if(id=="resource_issue"||category=="resource"){art="Art/Events/water_leak";effect="water";}
            else if(id=="generator_failure"||category=="generator"){art="Art/Events/generator";effect="generator";}
            else if(id=="expedition_warning"||category=="expedition")art="Art/Events/expedition";
            else if(id=="anomaly"||category=="anomaly"){art="Art/Events/weather";effect="rain";}
            else if(category=="visitor")art="Art/Exterior/porch";
            if(Str(ev,"artwork").Length>0)art=Str(ev,"artwork");bool night=Int(Model.State,"minute",480)<420||Int(Model.State,"minute",480)>=1200;
            var body=SceneOverlay("event",art,night,"event","",effect);Eyebrow(body,"ДОМ НЕ ЖДЁТ");Heading(body,Str(ev,"title","Что-то случилось"),49);
            string npc=Str(ev,"npc");if(category=="visitor"&&npc.Length>0)ScenePortrait(npc,"alert",night);
            var line=Paragraph(body,"",22);MakeDialogue(line,npc,Str(ev,"text",Str(ev,"description")));
            var responses=Node("Event response options",body);Vertical(responses,8);Eyebrow(responses,"ЧТО ВЫ СДЕЛАЕТЕ");
            var choices=List(Get(ev,"choices"));for(int i=0;i<choices.Count;i++){int chosen=i;var option=Map(choices[i]);bool learned=List(Get(option,"requires")).All(key=>Bool(Map(Get(Model.State,"flags")),Convert.ToString(key)));var button=Choice(responses,Str(option,"text",choices[i] is string?(string)choices[i]:"Выбрать")+(learned?"":" · правило пока не проверено")+(Model.CampaignEnabled?DurationLabel(Int(option,"time_cost",20)):""),()=>{CloseModal(false);modalSignature="";Act("choice",Payload("index",chosen));SyncInput();},i==0&&learned,20);button.interactable=learned;}
            responses.gameObject.SetActive(false);StartCoroutine(AfterTyping(responses.gameObject));
            if(category=="house_horror"||category=="chapter_climax"){int day=Int(Model.State,"day",1),chapter=day>=14?4:day>=9?3:day>=4?2:1;horrorAtmosphere?.PlayCue(Str(ev,"cue","whisper"),false,category=="chapter_climax"?chapter:0);}
            if(choices.Count==0)Choice(responses,"Осмотреть порог",()=>{CloseModal(false);BeginExterior("door");},true,22);
        }
        void ShowEnding(string id)
        {
            if(modalSignature=="ending:"+id&&modalUI!=null)return;modalSignature="ending:"+id;var ending=ContentById("endings",id);var body=Overlay("ending",850);Eyebrow(body,"ДЕНЬ "+Int(Model.State,"day",1));Heading(body,Str(Model.State,"ending_title",Str(ending,"title","Последний свет")),65);
            string speech=Str(Model.State,"ending_text",Str(ending,"text"));
            if(id=="mainline_round"){string epilogue=HouseMemorySystem.Epilogue(Model.State,Model.Content);if(epilogue.Length>0)speech+="\n\n"+epilogue;}
            var line=Paragraph(body,"",25);line.name="Ending speech";MakeDialogue(line,"ending:"+id,speech);
            var actions=Node("Ending actions",body);Vertical(actions,10);Small(actions,Str(Model.State,"ending_reason")=="deprivation"?"Усадьба осталась без света.":"Эта история останется в коллекции.",17,sage);Choice(actions,"Найденные финалы",OpenCollection,true,23);Choice(actions,"Начать другую историю",ShowIntro,false,23);Choice(actions,"Главное меню",ReturnToMenu,false,21);
            actions.gameObject.SetActive(false);StartCoroutine(AfterTyping(actions.gameObject));
        }
        void OpenCollection()
        {
            var body=Overlay("collection",830);Eyebrow(body,"ДВЕРИ, КОТОРЫЕ ВЫ ОТКРЫЛИ");Heading(body,"Найденные финалы",57);var found=List(Get(Model.State,"collection"));foreach(var raw in List(Get(Model.Content,"endings"))){var ending=Map(raw);string id=Str(ending,"id");bool known=false;foreach(var f in found)if((f is string?(string)f:Str(Map(f),"id"))==id)known=true;Gap(body,18);Heading(body,known?Str(ending,"title"):"Неизвестная история",32,known?paper:sage);Paragraph(body,known?Str(Map(Get(ending,"unlock_card")),"quote",Str(ending,"text")):"Эта дверь ещё не открыта.",21);}Gap(body,22);Choice(body,"Вернуться",()=>{CloseModal();if(playing&&Str(Model.State,"ending").Length>0){modalSignature="";ShowEnding(Str(Model.State,"ending"));}},true,21);
        }
        void ShowHelp()
        {
            var body=Overlay("help",900);Eyebrow(body,"ПАМЯТКА У ПОРОГА");Heading(body,"Как остаться человеком",50);
            Paragraph(body,GamePreferences.KeyLabel("forward")+" / "+GamePreferences.KeyLabel("left")+" / "+GamePreferences.KeyLabel("backward")+" / "+GamePreferences.KeyLabel("right")+" — ходьба по коридору и лестнице. "+GamePreferences.KeyLabel("sprint")+" — быстрый шаг. Мышь — оглядеться. "+GamePreferences.KeyLabel("interact")+" — осмотреть предмет. В комнатах выбирайте предметы и людей мышью; дополнительный ракурс доступен внизу сцены.",21);
            Paragraph(body,GamePreferences.KeyLabel("listen")+" — прислушаться. "+GamePreferences.KeyLabel("plan")+" — дневные дела. "+GamePreferences.KeyLabel("journal")+" — журнал. "+GamePreferences.KeyLabel("people")+" — люди. Esc — вернуться или открыть паузу. "+GamePreferences.KeyLabel("save")+" — ручной слот 1. "+GamePreferences.KeyLabel("complete")+" — раскрыть реплику или продолжить текстовую сцену.",21);
            Heading(body,"Предметы требуют участия",31);Paragraph(body,"У генератора сначала найдите причину и отключите рубильник. Поворачивайте ключ по часовой стрелке вокруг крепления. Отпускайте мышь, чтобы переставить ключ. Подкачивайте топливо до рабочей зоны прибора и запускайте двигатель. У радио подберите частоту по силе сигнала и подержите её несколько секунд. Отложенное действие сохраняет подготовку; припасы расходуются только при завершении.",21);
            Heading(body,"Дом выдаёт себя звуком",31);Paragraph(body,"Прислушайтесь, запомните деталь и проверьте подходящий предмет. Сопоставляйте конкретные записи в журнале. Перед вылазкой договоритесь о пароле и детали дома; возвращающегося расспрашивают у закрытой двери. Ответ соседу подают лампой: длинный, короткий, длинный.",21);
            Heading(body,"Время — тоже запас",31);Paragraph(body,"Часы движутся после действий. Чтение, пауза и исследование не расходуют игровое время. Перед сном назначьте дежурного, перед вылазкой проверьте погоду. Три ручных и три автосохранения доступны из паузы. Шрифты, клавиши, разрешение и визуальные эффекты настраиваются отдельно.",21);Choice(body,"Открыть справочник",OpenGlossary,false,20);Choice(body,"Понятно",CloseModal,true,23);
        }
        void ShowPause(){BuildPauseMenu();}
        void ReturnToMenu(){if(TesterMode){OpenTesterMenu();return;}ClearThoughts();CloseModal();CloseRoom();playing=false;transitioning=false;hud.SetActive(false);menuUI.SetActive(true);FocusId="hub";SyncInput();}
        void Save(){if(transitioning){Notice("Дождитесь завершения перехода.");return;}if(World?.Basement!=null)Map(Get(Model.State,"flags"))["basement_switch_on"]=World.Basement.SwitchOn;Notice(Model.SaveSlot(1)?"Сохранено в ручной слот 1.":"Не удалось записать сохранение.");}
        void Load(){OpenSaveSlots(false);}
        void LoadLegacySave(){if(Model.LoadGame()){EnableLoadedStoryProgression();RestoreCellarSwitch();BeginGame();Notice(Model.LastLoadRecovered?"Прежняя история восстановлена из резервной копии.":"Прежнее сохранение загружено.");}else{var body=Overlay("load",650);Heading(body,"Нет сохранения",54);Paragraph(body,"Подходящее сохранение не найдено или повреждено.");Choice(body,"Вернуться",CloseModal,true);}}
        public void Act(string action,Dictionary<string,object> payload=null)
        {
            int beforeDay=Int(Model.State,"day");bool firstGuide=action=="door_admit"&&OpeningSystem.HoldFirstVisitor(Model.State);var result=Model.Perform(action,payload);
            if(result.Ok){if(action=="ration")atmosphere?.PlayEnvironment("dish",.7f);else if(action=="sleep")atmosphere?.PlayEnvironment("bed_creak",.55f);else if(action=="room_action"&&payload!=null){string source=Str(payload,"source");if(source=="infirmary")atmosphere?.PlayEnvironment("bandage",.65f);else if(source=="storage")atmosphere?.PlayEnvironment("drawer_open",.5f);}}
            if(result.Ok&&action=="talk"&&payload!=null){string npc=Str(payload,"npc");portraitMoods[npc]=portraitMoods.TryGetValue(npc,out var mood)&&mood=="alert"?"neutral":"alert";}
            Tick();Refresh();if(result.Ok&&MorningCinematic(beforeDay))return;
            if(result.Ok&&Model.CampaignEnabled&&(action=="story_begin"||action=="talk"||action=="conversation_question"||action=="story_choice")){if(payload!=null)OpenNpc(Str(payload,"npc"));return;}
            if(result.Ok&&Model.CampaignEnabled&&(action=="choice"||action=="day_job"||action=="gather_group")){ShowCampaignOutcome();return;}
            if(result.Ok&&action=="mirror"&&modalUI!=null){var motion=modalUI.GetComponentInChildren<MirrorReflectionMotion>();if(motion!=null)motion.React();atmosphere?.PlayRustle(.7f);}
            if(!result.Ok&&modalBody!=null)
            {
                var reason=modalBody.GetComponentsInChildren<Text>(true).FirstOrDefault(text=>text.name=="Action refusal");
                if(reason==null){reason=Paragraph(modalBody,"",19);reason.name="Action refusal";reason.color=warm;reason.transform.SetSiblingIndex(Mathf.Min(3,modalBody.childCount-1));}
                MakeDialogue(reason,"system",result.Message);
            }
            else if(result.Ok&&(action=="door_admit"||action=="door_isolate"||action=="door_refuse"||action=="door_supply")){atmosphere?.PlayDoor(false);StartCoroutine(ExitDoorTransition(firstGuide?result.Message:null));}
            else if(!result.Ok||modalKind!="exterior"&&modalKind!="event")Notice(result.Message,result.Ok?paper:warm);
        }
        void MakeDialogue(Text line,string speaker,string source,bool alreadyRead=false)
        {
            BeginDialogueSpeech(line,speaker,source,alreadyRead,null);
        }
        void MakeTransientDialogue(Text line,string speaker,string source,Action onFinished)
        {
            BeginDialogueSpeech(line,speaker,source,false,onFinished);
        }
        void BeginDialogueSpeech(Text line,string speaker,string source,bool alreadyRead,Action onFinished)
        {
            StopTyping();if(UIEventSystem.current!=null)UIEventSystem.current.SetSelectedGameObject(null);typingLine=line;
            dialogueFinished=onFinished;dialogueState=Model==null?null:Model.State;dialogueSpeaker=speaker??"";dialogueSource=source??"";
            dialogueConsumedKey=SpeechBlocks.ConsumedKey(dialogueSpeaker,dialogueSource);dialoguePage=0;
            dialoguePages=SpeechBlocks.Split(dialogueSource);dialogueSpeechActive=dialoguePages.Count>0;dialogueSpeechConsumed=false;
            bool consumed=Model!=null&&Bool(Map(Get(Model.State,"flags")),dialogueConsumedKey);
            if(line==null||!dialogueSpeechActive||alreadyRead||consumed){FinishDialogueSpeech();return;}
            line.gameObject.SetActive(true);line.raycastTarget=true;
            dialogueReadingScroll=line.GetComponentInParent<ScrollRect>();if(dialogueReadingScroll!=null){dialogueReadingScroll.verticalNormalizedPosition=1;dialogueReadingScroll.enabled=false;}
            if(modalKind=="npc"||dialogueSpeaker.Length>0&&dialogueSpeaker!="radio"&&(modalKind=="exterior"||modalKind=="event"))line.GetComponent<PreferenceTextSize>()?.Configure(19);
            ResetConversationFit(false);
            ReserveDialogueBlock(line);
            dialogueNext=Choice(line.transform.parent,"Далее",AdvanceDialogue,true,18);dialogueNext.name="Dialogue next page";
            StartDialoguePage(GamePreferences.MotionScale>0);
        }
        void StartDialoguePage(bool animate=true)
        {
            if(typingLine==null||!dialogueSpeechActive||dialoguePages==null)return;string page=dialoguePages[dialoguePage].Trim();typingLine.text="";
            ResetConversationFit(false);dialogueReading.Reset(page);
            var reveal=typingLine.GetComponent<DialogueRevealInput>()??typingLine.gameObject.AddComponent<DialogueRevealInput>();reveal.FullText=page;reveal.Reveal=AdvanceDialogue;
            ReserveDialogueBlock(typingLine);
            if(dialogueNext!=null)dialogueNext.gameObject.SetActive(true);
            typingActive=animate;if(animate)typingCoroutine=StartCoroutine(TypeDialogue(page,dialogueSpeaker,typingLine));else{typingLine.text=page;dialogueReading.Reveal();}
            if(modalBody!=null){var scroll=modalBody.GetComponentInParent<ScrollRect>();if(scroll!=null)scroll.verticalNormalizedPosition=1;}
        }
        public void AdvanceDialogue()
        {
            if(!dialogueSpeechActive)return;if(typingActive){CompleteTyping();return;}
            var voice=GetComponent<ProtagonistVoicePlayer>();if(voice!=null&&voice.VoiceSource!=null&&voice.VoiceSource.clip!=null&&!voice.VoiceSource.loop)voice.Stop();
            if(DialogueHasNext){dialoguePage++;StartDialoguePage(GamePreferences.MotionScale>0);return;}
            FinishDialogueSpeech();
        }
        void TickDialogueSpeech(float seconds)
        {
            if(!dialogueSpeechActive||TesterPresentationPause.IsPaused(this))return;
            if(Model!=null&&!ReferenceEquals(Model.State,dialogueState)){StopTyping();return;}
            dialogueReading.Advance(seconds);
            var voice=GetComponent<ProtagonistVoicePlayer>();var clip=voice==null?null:voice.VoiceSource;
            bool recordedVoice=clip!=null&&clip.clip!=null&&!clip.loop&&clip.isPlaying;
            if(!typingActive&&dialogueReading.AutoAdvanceReady&&!recordedVoice)AdvanceDialogue();
        }
        void FinishDialogueSpeech()
        {
            if(typingCoroutine!=null)StopCoroutine(typingCoroutine);typingCoroutine=null;typingActive=false;
            dialogueSpeechActive=false;dialogueSpeechConsumed=true;
            if(Model!=null&&ReferenceEquals(Model.State,dialogueState)&&!string.IsNullOrWhiteSpace(dialogueSource))Map(Get(Model.State,"flags"))[dialogueConsumedKey]=true;
            if(typingLine!=null){typingLine.text="";typingLine.raycastTarget=false;typingLine.gameObject.SetActive(false);}
            if(dialogueNext!=null)dialogueNext.gameObject.SetActive(false);
            dialoguePages=null;dialogueReading.Reset("");atmosphere?.StopSpeech();
            if(dialogueReadingScroll!=null){dialogueReadingScroll.enabled=true;dialogueReadingScroll=null;}
            var done=dialogueFinished;dialogueFinished=null;done?.Invoke();
        }
        IEnumerator TypeDialogue(string source,string speaker,Text line)
        {
            int lastPulse=-8;
            for(int i=0;i<source.Length;i++)
            {
                if(line==null||typingLine!=line)yield break;line.text=source.Substring(0,i+1);char c=source[i];
                if(atmosphere!=null&&i-lastPulse>=7&&"аеёиоуыэюяАЕЁИОУЫЭЮЯ".IndexOf(c)>=0){atmosphere.PlaySpeechPulse(speaker,.26f);lastPulse=i;}
                if(c=='.'||c=='!'||c=='?'||c=='…')yield return new WaitForSecondsRealtime(.24f);
                else if(c==','||c==';'||c==':'||c=='—')yield return new WaitForSecondsRealtime(.12f);
                else yield return new WaitForSecondsRealtime(.028f);
            }
            typingActive=false;typingCoroutine=null;dialogueReading.Reveal();
        }
        IEnumerator AfterTyping(GameObject target)
        {
            if(target==null)yield break;target.SetActive(false);
            while(target!=null&&DialogueSpeechActive)yield return null;
            // Let the final page finish its layout before exposing its answers.
            yield return null;
            if(target!=null&&!pendingDialogueEvent){target.SetActive(true);if(WoodConversationSurface)SetupConversationResponsePager(target);FadeIn(target,.18f);}
        }
        void CompleteTyping(){if(!typingActive)return;if(typingCoroutine!=null)StopCoroutine(typingCoroutine);typingCoroutine=null;if(typingLine!=null)typingLine.text=typingLine.GetComponent<DialogueRevealInput>().FullText;typingActive=false;dialogueReading.Reveal();if(atmosphere!=null)atmosphere.StopSpeech();}
        void StopTyping(){if(typingCoroutine!=null)StopCoroutine(typingCoroutine);typingCoroutine=null;typingActive=false;dialogueSpeechActive=false;dialogueSpeechConsumed=false;dialogueFinished=null;if(typingLine!=null){typingLine.text="";typingLine.gameObject.SetActive(false);}typingLine=null;dialoguePages=null;dialoguePage=0;if(dialogueReadingScroll!=null){dialogueReadingScroll.enabled=true;dialogueReadingScroll=null;}if(dialogueNext!=null)Kill(dialogueNext.gameObject);dialogueNext=null;if(atmosphere!=null)atmosphere.StopSpeech();}
        IEnumerator ExitDoorTransition(string guideWelcome=null)
        {
            CloseModal(false);transitioning=true;SyncInput();var cover=Image("Visitor door closing fade",canvasRoot);Fill(cover.rectTransform);cover.raycastTarget=false;cover.color=new Color(.025f,.032f,.027f,0);var group=cover.gameObject.AddComponent<CanvasGroup>();
            float elapsed=0;while(elapsed<.46f){elapsed+=Time.unscaledDeltaTime;group.alpha=Mathf.Lerp(0,.8f,Mathf.Sin(Mathf.Clamp01(elapsed/.46f)*Mathf.PI));yield return null;}
            Kill(cover.gameObject);transitioning=false;FocusId="hub";Refresh();SyncInput();if(!string.IsNullOrWhiteSpace(guideWelcome))ShowFirstGuideWelcome(guideWelcome);
        }
        void ShowFirstGuideWelcome(string text)
        {
            var body=Overlay("guide_welcome",870);FocusId="npc:lev";PortraitAside("lev");Eyebrow(body,"ПЕРВАЯ НОЧЬ / СОЮЗНИК");Heading(body,Str(Npc("lev"),"name","Лев Климов"),43);
            var line=Paragraph(body,"",21);line.name="First guide welcome";MakeDialogue(line,"lev",text);
            var actions=Node("First guide welcome actions",body);Vertical(actions,8);Choice(actions,"Проверить двигатель",CloseModal,true,21);actions.gameObject.SetActive(false);StartCoroutine(AfterTyping(actions.gameObject));
        }
        IEnumerator HostRefusal()
        {
            if(Model.CampaignEnabled){yield return CampaignHostRefusal();yield break;}
            var options=CaptureNode("Visitor response options");if(options!=null)options.SetActive(false);var lines=List(Get(Npc("host"),"pose_lines"));
            for(int pose=5;pose<=8;pose++)
            {
                if(activePortrait==null||ExteriorVisitorId!="host")yield break;activePortrait.SetHostPose(pose);var line=CaptureNode("Current dialogue line");if(line==null)yield break;
                string reply=lines.Count>pose-5?Convert.ToString(lines[pose-5]):"Вы называете эту дверь своей. Забавно.";MakeDialogue(line.GetComponent<Text>(),"host",reply);
                while(DialogueSpeechActive)yield return null;yield return new WaitForSecondsRealtime(.45f);
            }
            Act("door_refuse");
        }
        void VolumeSlider(Transform parent,string label,string key,float fallback,Action<float,float,float> changed)
        {
            var group=Node("Setting: "+key,parent);Vertical(group,2);group.gameObject.AddComponent<LayoutElement>().minHeight=60;
            var labels=MenuRow(group,24);var caption=Small(labels,label,17,paper);caption.GetComponent<LayoutElement>().flexibleWidth=1;
            var amount=Small(labels,"",15,warm,utilityFont);var amountSize=amount.GetComponent<LayoutElement>();amountSize.minWidth=amountSize.preferredWidth=50;amount.alignment=TextAnchor.MiddleRight;
            var slot=Node("Volume slider: "+key,group);var layout=slot.gameObject.AddComponent<LayoutElement>();layout.minHeight=layout.preferredHeight=34;
            var hit=slot.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            var slider=slot.gameObject.AddComponent<Slider>();slider.minValue=0;slider.maxValue=1;
            var track=Image("Track",slot);track.rectTransform.anchorMin=new Vector2(0,.5f);track.rectTransform.anchorMax=new Vector2(1,.5f);track.rectTransform.offsetMin=new Vector2(8,-3);track.rectTransform.offsetMax=new Vector2(-8,3);track.color=menuPanel;
            var fillArea=Node("Fill area",slot);fillArea.anchorMin=new Vector2(0,.5f);fillArea.anchorMax=new Vector2(1,.5f);fillArea.offsetMin=new Vector2(8,-3);fillArea.offsetMax=new Vector2(-8,3);
            var fill=Image("Fill",fillArea);Fill(fill.rectTransform);fill.color=warm;slider.fillRect=fill.rectTransform;
            var handleArea=Node("Handle area",slot);Fill(handleArea,8,5,8,5);var handle=Image("Handle",handleArea);handle.rectTransform.sizeDelta=new Vector2(14,0);handle.color=paper;slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;slider.direction=Slider.Direction.LeftToRight;
            float initial=PlayerPrefs.GetFloat(key,fallback);if(float.IsNaN(initial)||float.IsInfinity(initial))initial=fallback;slider.value=Mathf.Clamp01(initial);amount.text=Mathf.RoundToInt(slider.value*100)+"%";
            slider.onValueChanged.AddListener(v=>{amount.text=Mathf.RoundToInt(v*100)+"%";PlayerPrefs.SetFloat(key,v);PlayerPrefs.Save();changed?.Invoke(PlayerPrefs.GetFloat("volume_master",.8f),PlayerPrefs.GetFloat("volume_music",.42f),PlayerPrefs.GetFloat("volume_effects",.72f));});
        }
        void MirrorScene()
        {
            if(StoryMirrorSystem.Enabled(Model.State)){OpenStoryMirror();return;}
            if(OpeningSystem.Profile(Model.State)&&!OpeningSystem.ReflectionReady(Model.State))
            {CloseModal();ShowThought("На стекле пыль и след от чьей-то ладони. Пока больше ничего не заметил.");return;}
            var source=RoomOverlayActive&&roomStage!=null?roomStage.Eye:World.Eye;
            var planar=RoomOverlayActive&&roomStage!=null?roomStage.GetComponent<PlanarRoomMirror>():World.GetComponent<PlanarRoomMirror>();
            if(planar==null){Notice("Здесь нет зеркала, которое можно проверить.");return;}
            if(!RoomOverlayActive&&Bool(Map(Get(Model.State,"flags")),"opening_mirror_covered"))
            {
                var covered=Overlay("mirror",760);FocusId="mirror";Heading(covered,"Зеркало под полотенцем",41);Paragraph(covered,"Зеркало закрыто — отражения света не видно. Полотенце осталось там, где я его положил. Запись о задержке уже в журнале.",21);
                Choice(covered,"Снять полотенце",()=>{Model.Perform("opening_uncover");planar.SetCovered(false);MirrorScene();},false,21);Choice(covered,"Оставить закрытым",CloseModal,true,21);return;
            }
            var body=Overlay("mirror",510);FocusId="mirror";Notice("");
            var area=modalBody.GetComponentInParent<ScrollRect>().GetComponent<RectTransform>();Box(area,890,100,460,680);
            var frame=Image("Mirror inspection frame",modalUI.transform);Box(frame.rectTransform,75,65,745,745);frame.color=new Color(.15f,.085f,.04f);
            var raw=Node("Live mirror reflection",frame.transform).gameObject.AddComponent<RawImage>();Fill(raw.rectTransform,16,16,16,16);raw.raycastTarget=false;
            bool baseline=OpeningSystem.Active(Model.State)&&!OpeningSystem.ReflectionReady(Model.State);
            var probe=modalUI.AddComponent<MirrorProbe>();probe.Configure(source,planar,raw,baseline?0:1.35f);
            Heading(body,"Проверка отражения",36);
            var line=Paragraph(body,"Вера говорит — свет в стекле отстаёт. Проведу лампой перед зеркалом, проверю сам.",20);
            Choice(body,"Повести лампой",()=>{probe.Test();line.text="Медленно веду лампу вправо. Свет в стекле пока стоит на месте.";},true,20);
            modalUI.AddComponent<ItemUpdate>().Step=seconds=>{if(probe!=null&&probe.Settled&&line!=null)line.text=baseline?"Свет и отражение переместились вместе. Пока ничего странного.":"Лампа уже сдвинулась, а отражение догнало её с запозданием. Вере не показалось. Стоит записать.";};
            Choice(body,(baseline?"Запомнить обычное отражение":"Записать расхождение")+DurationLabel(Model.ActionDuration("mirror")),()=>{if(!probe.Settled){Notice("Сначала проведите лампой и сравните отражение.",warm);return;}Act("mirror");CloseModal();Notice(baseline?"Обычное отражение сохранено для сравнения.":"Наблюдение об отражении сохранено в журнале.");},false,19).name="Mirror record observation";
            if(OpeningSystem.ReflectionReady(Model.State))
            {
                Choice(body,"Накрыть полотенцем",()=>{var result=Model.Perform("opening_cover");if(result.Ok){if(!RoomOverlayActive)planar.SetCovered(true);CloseModal();Refresh();}Notice(result.Message);},false,19).name="Opening cover mirror";
                Choice(body,"Вернуться к этому утром",()=>{Act("opening_reflection_defer");CloseModal();},false,18);
            }
            HouseObjectAction(body,"mirror");Choice(body,"Отвернуться",CloseModal,false,20);SyncInput();
        }
        float Float(Dictionary<string,object> map,string key,float fallback=0){try{return Convert.ToSingle(Get(map,key,fallback),System.Globalization.CultureInfo.InvariantCulture);}catch{return fallback;}}
        void Refresh()
        {
            if(Model==null||dayText==null)return;RefreshManualPhase();ClockSeen=Bool(Map(Get(Model.State,"flags")),"clock_seen");dayText.text="ДЕНЬ "+Int(Model.State,"day",1).ToString("00");timeText.text=StoryMode?Model.Phase():Model.Phase()+" · "+(ClockSeen?Model.ClockText():"время неизвестно");
            World.Thermometer?.SetTemperature(Float(Map(Get(Model.State,"weather")),"temperature"));World.SetClockTime(Int(Model.State,"minute",480));World.Lighting.SetDay(Int(Model.State,"day",1));World.Lighting.SetTime(Int(Model.State,"minute",480),Str(Map(Get(Model.State,"weather")),"id","clear"));string visitor=Str(Model.State,"visitor");visitorText.text=visitor.Length>0?"В прихожей слышен стук.":Str(HorrorSystem.Snapshot(Model.State,Model.Content),"active").Length>0?Str(HorrorSystem.Snapshot(Model.State,Model.Content),"hint"):"";if(visitor.Length>0&&visitor!=lastVisitor&&sounds&&knock)sounds.PlayOneShot(knock,.8f);if(visitor.Length>0&&visitor!=lastVisitor)SoundSubtitle("[В прихожей — стук в дверь.]");lastVisitor=visitor;RefreshWorldMainlineNotice();
            if(visitor.Length==0){decisionVisitor="";visitorDecisionPage=false;}
            float generatorPower=ActualGeneratorPower();SyncCellarPower();RefreshFirstDaysHUD();float tension=Map(Get(Model.State,"pending_event")).Count>0?.8f:Mathf.Max(Mathf.Clamp01((100-Float(Model.State,"sanity",80))/100f),Float(Map(Get(Model.State,"horror_state")),"pressure")/100f);World.Lighting.SetAtmosphere(VisibleElectricPower(),tension);if(atmosphere!=null)atmosphere.SetState(World.Lighting.IsNight,modalKind=="npc"||visitor.Length>0,tension,EngineSoundPower);SyncHouseAtmosphere();
            if(Model.ReturningEncounter().Count>0)visitorText.text="За запертой дверью ждут вернувшегося. Проверьте договорённость.";
            bool flag=Bool(Map(Get(Model.State,"flags")),"hallucination");if(!flag)hallucinationSeen=false;if(flag&&!hallucinationSeen){hallucinationSeen=true;VisualDisturbanceCount++;if(Application.isPlaying)StartCoroutine(VisualDisturbance());}
            if(modalKind=="mirror"&&modalUI!=null){var reflectionMotion=modalUI.GetComponentInChildren<MirrorReflectionMotion>();if(reflectionMotion!=null)reflectionMotion.strain=Mathf.Clamp01((80-Float(Model.State,"sanity",80))/50f);}
            if(RoomOverlayActive&&modalUI==null){roomStage?.SetState(Model.State);RefreshRoomResidents();}if(!playing)return;if(showingCampaignOutcome&&modalUI!=null)return;string ending=Str(Model.State,"ending");if(ending.Length>0){ShowEnding(ending);return;}var ev=Map(Get(Model.State,"pending_event"));
            if(ev.Count>0)
            {
                if(pendingDialogueEvent)return;
                if(modalUI!=null&&(modalKind=="npc"||modalKind=="exterior"&&FocusId=="door"&&visitor.Length>0))
                {
                    // An action may schedule a house event while producing the reply.
                    // Let the player read that reply before switching to the event.
                    pendingDialogueEvent=true;if(modalKind=="npc")OpenNpc(FocusId.Substring(4));else RenderExterior("door");
                    StartCoroutine(ShowEventAfterDialogue());return;
                }
                string signature=Str(ev,"id",Str(ev,"title"));if(signature!=modalSignature||modalUI==null){modalSignature=signature;ShowEvent(ev);}return;
            }
            modalSignature="";
            if(MainlineOperationSceneActive&&modalUI==null){OpenMainlineOperationScene();return;}
            if(modalUI!=null){if(modalKind=="exterior"&&!windowLatchChanging)RenderExterior(FocusId);else if(modalKind=="object")RenderObject(FocusId);else if(modalKind=="npc"&&FocusId.StartsWith("npc:"))OpenNpc(FocusId.Substring(4));else if(modalKind=="people")OpenPeople();else if(modalKind=="journal")OpenJournal();else if(modalKind=="dayplan")OpenDayPlan();else if(modalKind=="house")OpenHouseInvestigation();}
        }
        IEnumerator ShowEventAfterDialogue()
        {
            var state=Model.State;
            // Perform can notify once before stamping the reply and again after
            // it. Follow the final dialogue rather than an intermediate modal.
            yield return null;
            while(ReferenceEquals(Model.State,state)&&DialogueSpeechActive)yield return null;
            if(!ReferenceEquals(Model.State,state)){pendingDialogueEvent=false;yield break;}
            var reply=modalUI;
            if(reply!=null&&modalUI==reply&&modalBody!=null&&playing&&Map(Get(Model.State,"pending_event")).Count>0)
            {
                bool acknowledged=false;
                Transform footer=WoodConversationSurface&&conversationFooterActions!=null?conversationFooterActions:modalBody;
                var next=Choice(footer,"Продолжить",()=>acknowledged=true,true,20);next.name="Pending event continue";
                // Finishing the typewriter or pressing Enter reveals text; it does
                // not acknowledge that the player has read the last page.
                while(!acknowledged&&reply!=null&&modalUI==reply&&playing&&ReferenceEquals(Model.State,state))yield return null;
            }
            pendingDialogueEvent=false;
            if(!ReferenceEquals(Model.State,state))yield break;
            var pending=Map(Get(Model.State,"pending_event"));if(pending.Count==0||!playing||Str(Model.State,"ending").Length>0)yield break;
            modalSignature=Str(pending,"id",Str(pending,"title"));ShowEvent(pending);
        }
        IEnumerator VisualDisturbance(){VisualDisturbanceActive=true;World.TriggerHallucination();yield return new WaitForSecondsRealtime(4.5f);VisualDisturbanceActive=false;}
        void Notice(string message,Color? color=null){if(noticeText==null)return;noticeText.transform.SetAsLastSibling();noticeText.text=message;noticeText.color=color??paper;noticeUntil=TesterPresentationPause.Time(this)+6;}
        void Recent(Transform parent){string text=LatestLog();if(text.Length>0){Gap(parent,17);Eyebrow(parent,"ПОСЛЕДНЯЯ ЗАПИСЬ");Paragraph(parent,text,19);}}
        string LatestLog(){var logs=List(Get(Model.State,"log"));if(logs.Count==0)return "";string text=logs[logs.Count-1] is string?(string)logs[logs.Count-1]:Str(Map(logs[logs.Count-1]),"text");return ClockSeen?text:Regex.Replace(text,@", \d{2}:\d{2} —"," —");}
        string LastTemperature(){var entries=List(Get(Model.State,"journal"));for(int i=entries.Count-1;i>=0;i--){var e=Map(entries[i]);if(!Str(e,"source").StartsWith("Термометр",StringComparison.Ordinal))continue;string text=Str(e,"text");var matches=Regex.Matches(text,@"[-+]?\d+(?:[.,]\d+)?\s*°C");if(matches.Count>0)return matches[matches.Count-1].Value;matches=Regex.Matches(text,@"[+-]\d+(?:[.,]\d+)?");if(matches.Count>0)return matches[matches.Count-1].Value+" °C";}return "— °C";}
        string StockAmount(Dictionary<string,object> stock,string key)=>(Math.Floor(D.F(stock,key)*100)/100).ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
        string SupplySentence(){var stock=Map(Get(Model.State,"resources"));return "Еда: "+StockAmount(stock,"food")+". Вода: "+StockAmount(stock,"water")+". Лекарства: "+StockAmount(stock,"medicine")+". Топливо: "+StockAmount(stock,"fuel")+". Материалы: "+StockAmount(stock,"materials")+". Патроны: "+StockAmount(stock,"ammo")+".";}

        RectTransform Node(string name,Transform parent){var o=new GameObject(name,typeof(RectTransform));o.transform.SetParent(parent,false);return o.GetComponent<RectTransform>();}
        Image Image(string name,Transform parent,Sprite sprite=null){var node=Node(name,parent);var image=node.gameObject.AddComponent<Image>();image.sprite=sprite;image.color=Color.white;image.raycastTarget=false;return image;}
        Text Text(string content,Transform parent,int size,Color color,Font font=null){var node=Node(content.Length>40?content.Substring(0,40):content,parent);var t=node.gameObject.AddComponent<Text>();t.text=content;t.font=font??(WoodConversationSurface?ConversationBook:bodyFont);t.fontSize=size;t.gameObject.AddComponent<PreferenceTextSize>().Configure(size);t.color=WoodConversationSurface?ConversationPaper:color;t.supportRichText=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;t.lineSpacing=1.15f;t.raycastTarget=false;return t;}
        Text At(string content,Transform parent,float x,float y,float width,float height,int size,Color color,Font font=null){var t=Text(content,parent,size,color,font);Box(t.rectTransform,x,y,width,height);return t;}
        void Box(RectTransform r,float x,float y,float width,float height){r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(width,height);}
        void Fill(RectTransform r,float left=0,float top=0,float right=0,float bottom=0){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(left,bottom);r.offsetMax=new Vector2(-right,-top);}
        void Center(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
        void Bottom(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(.5f,0);r.pivot=new Vector2(.5f,0);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
        void BottomLeft(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=Vector2.zero;r.pivot=Vector2.zero;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
        void BottomRight(RectTransform r,float x,float y,float w,float h){r.anchorMin=r.anchorMax=new Vector2(1,0);r.pivot=new Vector2(1,0);r.anchoredPosition=new Vector2(-x,y);r.sizeDelta=new Vector2(w,h);}
        void BottomFull(RectTransform r,float bottom,float height){r.anchorMin=new Vector2(0,0);r.anchorMax=new Vector2(1,0);r.pivot=new Vector2(.5f,0);r.offsetMin=new Vector2(0,bottom);r.offsetMax=new Vector2(0,bottom+height);}
        void Vertical(RectTransform r,float space){var l=r.gameObject.AddComponent<VerticalLayoutGroup>();l.spacing=space;l.childControlHeight=true;l.childControlWidth=true;l.childForceExpandHeight=false;l.childForceExpandWidth=true;}
        void Horizontal(RectTransform r,float space){var l=r.gameObject.AddComponent<HorizontalLayoutGroup>();l.spacing=space;l.childControlHeight=true;l.childControlWidth=true;l.childForceExpandHeight=false;l.childForceExpandWidth=false;}
        RectTransform Column(Transform parent){var r=Node("Text column",parent);Vertical(r,7);r.gameObject.AddComponent<LayoutElement>().flexibleWidth=1;return r;}
        RectTransform Row(Transform parent,float height){var r=Node("Text row",parent);Horizontal(r,14);if(height>0){var e=r.gameObject.AddComponent<LayoutElement>();e.minHeight=e.preferredHeight=height;r.gameObject.AddComponent<InteractionRowLayout>().MinimumHeight=height;}return r;}
        Text Heading(Transform parent,string value,int size=52,Color? color=null){if(WoodConversationSurface&&parent==modalBody&&!conversationHeadingMade)return ConversationHeading(parent,value,color??paper);var t=Text(value,parent,size,color??paper,displayFont);t.gameObject.AddComponent<LayoutElement>().minHeight=size+7;return t;}
        Text Paragraph(Transform parent,string value,int size=23){var t=Text(value,parent,WoodConversationSurface?19:size,paper);t.lineSpacing=1.25f;t.gameObject.AddComponent<LayoutElement>().minHeight=t.fontSize+8;return t;}
        Text Small(Transform parent,string value,int size=16,Color? color=null,Font face=null){var t=Text(value,parent,size,color??sage,WoodConversationSurface?ConversationBook:face??bodyFont);t.gameObject.AddComponent<LayoutElement>().minHeight=size+7;return t;}
        void Eyebrow(Transform parent,string text){Small(parent,text,12,warm,utilityFont);Gap(parent,9);}
        void Gap(Transform parent,float height){var r=Node("Breathing space",parent);r.gameObject.AddComponent<LayoutElement>().minHeight=height;}
        void Shadow(Text text){var shadow=text.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.75f);shadow.effectDistance=new Vector2(1.2f,-1.3f);}
        Button Choice(Transform parent,string label,Action action,bool primary=false,int size=23)
        {
            var originalParent=parent;parent=ConversationChoiceParent(parent,label);
            bool conversational=ConversationSurface,answer=ConversationAnswer(parent,label);if(conversational)size=Mathf.Min(size,18);var accent=WoodConversationSurface?ConversationPaper:conversational||modalKind=="item"&&FocusId=="radio"?ConversationAccent:warm;var baseText=WoodConversationSurface?ConversationPaper:primary?paper:conversational||modalKind=="item"?new Color(paper.r,paper.g,paper.b,.92f):sage;
            var r=Node("Choice: "+label,parent);var e=r.gameObject.AddComponent<LayoutElement>();e.minHeight=e.preferredHeight=44;e.flexibleWidth=1;
            if(parent==conversationFooterActions&&originalParent!=parent)r.gameObject.AddComponent<ConversationFooterOwner>().Responses=originalParent.gameObject;
            var surface=r.gameObject.AddComponent<Image>();surface.sprite=InteractionRoundedSprite();surface.type=UnityEngine.UI.Image.Type.Sliced;surface.raycastTarget=true;var fill=conversational?Color.clear:primary?new Color(.145f,.132f,.102f,.965f):new Color(.103f,.105f,.091f,.965f);surface.color=fill;
            var text=Text(label,r,size,baseText);Fill(text.rectTransform,answer?40:18,12,18,12);text.alignment=WoodConversationSurface&&parent==conversationFooterActions?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;text.raycastTarget=false;
            r.gameObject.AddComponent<InteractionCardLayout>().Configure(text);
            var button=r.gameObject.AddComponent<Button>();button.targetGraphic=surface;Style(button);button.onClick.AddListener(()=>{Tick();action();});
            var edge=Image("Choice brass edge",r);edge.color=new Color(warm.r,warm.g,warm.b,primary?.5f:.28f);edge.rectTransform.anchorMin=new Vector2(0,0);edge.rectTransform.anchorMax=new Vector2(0,1);edge.rectTransform.offsetMin=new Vector2(answer?18:0,conversational?0:10);edge.rectTransform.offsetMax=new Vector2(answer?19:primary?3:1,conversational?0:-10);if(conversational&&!answer)edge.gameObject.SetActive(false);
            Image knot=null;if(answer){knot=Image("Conversation answer knot",r,InteractionKnotSprite());knot.rectTransform.anchorMin=knot.rectTransform.anchorMax=new Vector2(0,.5f);knot.rectTransform.pivot=new Vector2(.5f,.5f);knot.rectTransform.anchoredPosition=new Vector2(18,0);knot.rectTransform.sizeDelta=new Vector2(14,14);knot.color=warm;}
            var line=Image("Hover underline",r);line.color=new Color(warm.r,warm.g,warm.b,0);line.rectTransform.anchorMin=new Vector2(0,0);line.rectTransform.anchorMax=new Vector2(1,0);line.rectTransform.offsetMin=new Vector2(18,0);line.rectTransform.offsetMax=new Vector2(-18,1);
            var hover=r.gameObject.AddComponent<ShelterTextHover>();hover.Label=text;hover.Line=line;hover.BaseColor=baseText;hover.HoverColor=accent;
            r.gameObject.AddComponent<InteractionCardFeedback>().Configure(surface,edge,button,hover,fill,accent,knot,WoodConversationSurface);return button;
        }
        void Style(Button button){var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=Color.white;colors.selectedColor=Color.white;colors.pressedColor=C("bba783");colors.fadeDuration=.12f;button.colors=colors;}
        void LinkAt(string label,Transform parent,float x,float y,float w,float h,Action action,int size=20){var r=Node("Link",parent);Box(r,x,y,w,h);var button=Choice(r,"← "+label,action,false,size);Fill(button.GetComponent<RectTransform>());Kill(button.GetComponent<LayoutElement>());}
        GameObject Layer(string name,float darkAlpha){var r=Node(name,canvasRoot);Fill(r);if(darkAlpha>0){var shade=r.gameObject.AddComponent<Image>();shade.color=new Color(coal.r*.3f,coal.g*.3f,coal.b*.3f,darkAlpha);shade.raycastTarget=true;}PhysicalInteractionGuide.Install(r.gameObject,bodyFont);return r.gameObject;}
        RectTransform Overlay(string kind,float width=760)
        {
            CloseModal(false);modalKind=kind;conversationIdentity="";conversationHeadingMade=false;conversationFooterActions=null;modalUI=Layer("Conversation: "+kind,kind=="journal"?.78f:IsWoodConversationKind(kind)?.18f:.38f);var vignette=Image("Conversation atmosphere",modalUI.transform,Vignette());Fill(vignette.rectTransform);vignette.color=new Color(1,1,1,.24f);
            var root=Node("Reading area",modalUI.transform);Box(root,96,86,width,746);ScrollRect scroll=null;
            if(!IsWoodConversationKind(kind)){scroll=root.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=34;}
            var viewport=Image("Reading viewport",root);viewport.color=Color.clear;viewport.raycastTarget=true;Fill(viewport.rectTransform);if(scroll!=null){viewport.gameObject.AddComponent<RectMask2D>();scroll.viewport=viewport.rectTransform;}
            modalBody=Node("Reading content",viewport.transform);modalBody.anchorMin=new Vector2(0,1);modalBody.anchorMax=Vector2.one;modalBody.pivot=new Vector2(.5f,1);modalBody.offsetMin=modalBody.offsetMax=Vector2.zero;Vertical(modalBody,IsWoodConversationKind(kind)?6:13);modalBody.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            if(scroll!=null){scroll.content=modalBody;scroll.gameObject.AddComponent<ReadingScrollIndicator>().Configure(scroll,sage,utilityFont);}else root.gameObject.AddComponent<ConversationTextFitDriver>().Configure(this);
            FrameReadingArea(root,viewport.rectTransform);SyncInput();FadeIn(modalUI,.18f);return modalBody;
        }
        void CloseModal(){CloseModal(true);}
        void CloseModal(bool sync){if(modalKind=="intro")StopHeroVoice();RestoreConversationRoomFigures();operationSurfaceVisible=false;CancelCinematicPresentation();CloseStoryHatch();CloseStoryPump();CloseStoryWater();RestoreItemCamera();roomStage?.ClosePrayerBook();roomStage?.RestoreObjectFocus();atmosphere?.StopRadioTuning();roomStage?.SetSpeaker("",false);showingCampaignOutcome=false;StopTyping();Kill(modalUI);modalUI=null;modalBody=null;modalKind="";exteriorScene=null;activePortrait=null;eventArtworkPath="";RestoreApproach();if(RoomOverlayActive){RefreshRoomResidents();if(sync)FocusId=currentRoomId;}if(sync)SyncInput();}
        void PortraitAside(string id){string mood=portraitMoods.TryGetValue(id,out var value)?value:"neutral",character=Str(Npc(id),"character_id",id);conversationIdentity=character;IllustrationAside(Art(CharacterArtwork.RoomPath(character,mood),()=>null),true);var image=modalUI.GetComponentsInChildren<Image>();foreach(var current in image)if(current.name=="Conversation illustration"){activePortrait=current.gameObject.AddComponent<PortraitMotion>();activePortrait.Configure(current,character,mood,Color.white,WoodConversationSurface);if(WoodConversationSurface)HideConversationRoomFigures();break;}}
        void IllustrationAside(Sprite sprite,bool portrait=false){var image=Image("Conversation illustration",modalUI.transform,sprite);if(portrait&&WoodConversationSurface){image.rectTransform.anchorMin=Vector2.zero;image.rectTransform.anchorMax=new Vector2(.46f,.94f);image.rectTransform.offsetMin=new Vector2(6,-12);image.rectTransform.offsetMax=Vector2.zero;image.transform.SetSiblingIndex(2);}else Box(image.rectTransform,900,145,460,570);image.preserveAspect=true;image.color=new Color(.94f,.91f,.83f,.95f);image.raycastTarget=false;}
        void MapArtworkAside()
        {
            var image=Image("Expedition map artwork",modalUI.transform,Art("Art/Textures/noticeboard",()=>null));
            Box(image.rectTransform,865,90,490,720);image.preserveAspect=true;image.color=Color.white;image.raycastTarget=false;
        }
        void FadeIn(GameObject o,float seconds){if(!Application.isPlaying||o==null)return;float duration=InteractionLayoutPolicy.FadeSeconds(GamePreferences.MotionScale);if(duration>0)duration=Mathf.Clamp(seconds,.16f,.22f);var group=o.GetComponent<CanvasGroup>()??o.AddComponent<CanvasGroup>();group.interactable=true;group.blocksRaycasts=true;group.alpha=duration>0?0:1;if(duration>0)StartCoroutine(Fade(group,duration));}
        IEnumerator Fade(CanvasGroup group,float seconds){float elapsed=0;while(group!=null&&elapsed<seconds){elapsed+=Time.unscaledDeltaTime;group.alpha=Mathf.Clamp01(elapsed/seconds);yield return null;}if(group!=null)group.alpha=1;}
        void Kill(UnityEngine.Object value){if(value==null)return;if(value is GameObject o)o.SetActive(false);if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}
        Sprite Art(string path,Func<Sprite> fallback){if(artCache.TryGetValue(path,out var cached))return cached;var texture=Resources.Load<Texture2D>(path);return artCache[path]=texture!=null?Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100):fallback();}
        Sprite FadeSprite(bool lower){string key=lower?"fade_lower":"fade_upper";if(artCache.TryGetValue(key,out var cached))return cached;var t=new Texture2D(2,128,TextureFormat.RGBA32,false);for(int y=0;y<128;y++){float a=lower?1-y/127f:y/127f;t.SetPixel(0,y,new Color(0,0,0,a));t.SetPixel(1,y,new Color(0,0,0,a));}t.Apply();return artCache[key]=Sprite.Create(t,new Rect(0,0,2,128),new Vector2(.5f,.5f));}
        Sprite Vignette(){if(artCache.TryGetValue("vignette",out var cached))return cached;const int n=256;var t=new Texture2D(n,n,TextureFormat.RGBA32,false);var pixels=new Color32[n*n];var rand=new System.Random(905);for(int y=0;y<n;y++)for(int x=0;x<n;x++){float xx=(x-n*.5f)/(n*.5f),yy=(y-n*.5f)/(n*.5f);pixels[y*n+x]=new Color(.015f,.018f,.012f,Mathf.Clamp01((xx*xx+yy*yy)*.24f)+(float)rand.NextDouble()*.014f);}t.SetPixels32(pixels);t.Apply();return artCache["vignette"]=Sprite.Create(t,new Rect(0,0,n,n),new Vector2(.5f,.5f));}
        void SetupAudio(){atmosphere=AmbientAudio.Install(gameObject);atmosphere.SetVolumes(PlayerPrefs.GetFloat("volume_master",.8f),PlayerPrefs.GetFloat("volume_music",.42f),PlayerPrefs.GetFloat("volume_effects",.72f));World.SetAmbientAudio(atmosphere);sounds=gameObject.AddComponent<AudioSource>();sounds.volume=.45f*atmosphere.MasterVolume*atmosphere.EffectsVolume;knock=atmosphere.GetEnvironmentRecording("knock")??Resources.Load<AudioClip>("Audio/knock");radioNoise=atmosphere.GetEnvironmentRecording("radio_static")??Resources.Load<AudioClip>("Audio/radio_static");uiTick=Resources.Load<AudioClip>("Audio/ui_tick");}
        void Tick(){if(sounds&&uiTick)sounds.PlayOneShot(uiTick,.17f);}

        public void Capture(string path){StartCoroutine(CaptureRoutine(path));}
        IEnumerator CaptureRoutine(string path){yield return null;Canvas.ForceUpdateCanvases();CaptureBasementFrame(Path.GetFullPath(path));}
        bool VerifyScrollRouting()
        {
            Canvas.ForceUpdateCanvases();Text paragraph=null;foreach(var t in modalBody.GetComponentsInChildren<Text>())if(!t.raycastTarget&&t.font==bodyFont&&t.text.Length>60){paragraph=t;break;}
            if(paragraph==null)return false;var pointer=new PointerEventData(UIEventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,paragraph.rectTransform.TransformPoint(paragraph.rectTransform.rect.center)),scrollDelta=new Vector2(0,-1)};var hits=new List<RaycastResult>();UIEventSystem.current.RaycastAll(pointer,hits);if(hits.Count==0||hits[0].gameObject.GetComponentInParent<ScrollRect>()==null)return false;
            var handler=ExecuteEvents.ExecuteHierarchy<IScrollHandler>(hits[0].gameObject,pointer,ExecuteEvents.scrollHandler);return handler!=null&&handler.GetComponent<ScrollRect>()!=null;
        }
        bool ValidateCaptures(string dir,string[] expected)
        {
            foreach(string name in expected){Texture2D decoded=null;try{string path=Path.Combine(dir,name+".png");if(!File.Exists(path))throw new IOException("Missing screenshot "+name);var bytes=File.ReadAllBytes(path);if(bytes.Length<2048||bytes[0]!=137||bytes[1]!=80)throw new IOException("Invalid PNG "+name);decoded=new Texture2D(2,2);if(!ImageConversion.LoadImage(decoded,bytes,false)||decoded.width!=Screen.width||decoded.height!=Screen.height)throw new IOException("Wrong image size "+name);float lightest=0,darkest=1;int bright=0,samples=0;for(int y=0;y<decoded.height;y+=Math.Max(1,decoded.height/80))for(int x=0;x<decoded.width;x+=Math.Max(1,decoded.width/120)){var p=decoded.GetPixel(x,y);float l=p.r*.2126f+p.g*.7152f+p.b*.0722f;lightest=Mathf.Max(lightest,l);darkest=Mathf.Min(darkest,l);if(l>.12f)bright++;samples++;}if((float)bright/samples<.002f||lightest-darkest<.06f)throw new IOException("Unexpected black/flat image "+name);
                if(name=="entrance_night"){float brightness=0;int nightSamples=0;for(float u=.4f;u<=.6f;u+=.01f)for(float v=.2f;v<=.75f;v+=.025f){Color pixel=decoded.GetPixel((int)(u*decoded.width),(int)(v*decoded.height));brightness+=pixel.r*.2126f+pixel.g*.7152f+pixel.b*.0722f;nightSamples++;}brightness/=nightSamples;if(brightness<.015f)throw new IOException("Night entrance remains unreadable: "+brightness);Debug.Log("NIGHT_ENTRANCE_IMAGE_OK: actual door-region luminance "+brightness.ToString("F4"));}
            }catch(Exception e){Debug.LogError("CAPTURE_FAIL: "+e.Message);return false;}finally{if(decoded!=null)Destroy(decoded);}}return true;
        }
        bool CaptureCheck(bool condition,string message){if(condition)return true;Debug.LogError("CAPTURE_FAIL: "+message);Application.Quit(1);return false;}
        Button CaptureButton(string name){if(modalUI!=null)foreach(var button in modalUI.GetComponentsInChildren<Button>())if(button.name==name)return button;return null;}
        bool AnswerVisible(string answer){if(modalUI==null||answer.Length==0)return false;foreach(var text in modalUI.GetComponentsInChildren<Text>())if(text.text.Contains(answer))return true;return false;}
        bool HostPosePresented(int pose)
        {return activePortrait!=null&&activePortrait.ActiveHostPose==pose&&exteriorScene.Artwork.sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.HostPosePath(pose));}
        GameObject CaptureNode(string name)
        {foreach(var root in new[]{modalUI,roomUI,hud})if(root!=null)foreach(var child in root.GetComponentsInChildren<Transform>(true))if(child.name==name)return child.gameObject;return null;}
        bool CaptureClick(GameObject target)
        {
            if(target!=null){var scroll=target.GetComponentInParent<ScrollRect>();if(scroll!=null){Canvas.ForceUpdateCanvases();var relative=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.content,target.transform);float excess=scroll.content.rect.height-scroll.viewport.rect.height;if(excess>0)scroll.verticalNormalizedPosition=Mathf.Clamp01(1-(-relative.center.y-scroll.viewport.rect.height*.5f)/excess);Canvas.ForceUpdateCanvases();}}
            if(target==null||!target.activeInHierarchy){Debug.Log("CAPTURE_POINTER: missing/inactive target "+(target!=null?target.name:"null"));return false;}Canvas.ForceUpdateCanvases();foreach(var mask in target.GetComponentsInParent<RectMask2D>())mask.PerformClipping();var rect=target.GetComponent<RectTransform>();var pointer=new PointerEventData(UIEventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};var hits=new List<RaycastResult>();
            if(target.name.StartsWith("Resident in room: ")){bool found=false;foreach(float across in new[]{.5f,.35f,.65f}){foreach(float fraction in new[]{.86f,.72f,.58f,.45f,.93f}){pointer.position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(new Vector2(Mathf.Lerp(rect.rect.xMin,rect.rect.xMax,across),Mathf.Lerp(rect.rect.yMin,rect.rect.yMax,fraction))));hits.Clear();UIEventSystem.current.RaycastAll(pointer,hits);if(hits.Count>0&&(hits[0].gameObject==target||hits[0].gameObject.transform.IsChildOf(target.transform))){found=true;break;}}if(found)break;}}
            else UIEventSystem.current.RaycastAll(pointer,hits);
            if(hits.Count==0||hits[0].gameObject!=target&&!hits[0].gameObject.transform.IsChildOf(target.transform)){Debug.Log("CAPTURE_POINTER: target="+target.name+" point="+pointer.position+" rect="+rect.rect+" hit="+(hits.Count>0?hits[0].gameObject.name:"none"));foreach(var graphic in target.GetComponentsInChildren<Graphic>())Debug.Log("CAPTURE_GRAPHIC: "+graphic.name+" raycast="+graphic.raycastTarget+" culled="+graphic.canvasRenderer.cull+" contains="+RectTransformUtility.RectangleContainsScreenPoint(graphic.rectTransform,pointer.position));return false;}
            return ExecuteEvents.ExecuteHierarchy<IPointerClickHandler>(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler)!=null;
        }
        bool CaptureResolveEvents()
        {
            for(int attempt=0;attempt<30;attempt++){var pending=Map(Get(Model.State,"pending_event"));if(pending.Count==0)return true;bool resolved=false;var options=List(Get(pending,"choices"));for(int i=0;i<options.Count;i++){var result=Model.Perform("choice",Payload("index",i));if(result.Ok){resolved=true;break;}}if(!resolved)return false;}return false;
        }
        void DiagnosticTime(int day,int minute)
        {
            Model.State["day"]=day;Model.State["minute"]=minute;Model.State["pending_event"]=new Dictionary<string,object>();Model.State["ending"]="";
            Dictionary<string,object> current=null;int now=(day-1)*1440+minute;
            foreach(var item in List(Get(Model.Content,"weather"))){var weather=Map(item);if((Int(weather,"day",1)-1)*1440+Int(weather,"minute",480)<=now)current=weather;}
            if(current!=null)Model.State["weather"]=D.Clone(current);Refresh();
        }
        IEnumerator AutoCapture(string dir)
        {
            // Windows DPI scaling can resize the initial command-line window.
            // Request and verify physical render pixels before recording any frame.
            int captureWidth=Screen.width,captureHeight=Screen.height;var args=Environment.GetCommandLineArgs();
            for(int i=0;i<args.Length-1;i++){int value;if(args[i]=="-screen-width"&&int.TryParse(args[i+1],out value))captureWidth=value;if(args[i]=="-screen-height"&&int.TryParse(args[i+1],out value))captureHeight=value;}
            Screen.SetResolution(captureWidth,captureHeight,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(1);
            if(!CaptureCheck(Screen.width==captureWidth&&Screen.height==captureHeight,"Requested render resolution "+captureWidth+"x"+captureHeight+" became "+Screen.width+"x"+Screen.height))yield break;
            atmosphere.SetVolumes(.8f,.42f,.72f);yield return new WaitForSeconds(2);
            if(!CaptureCheck(atmosphere.MusicAtmosphereSignalLevel>.00001f,"No live music/air audio output"))yield break;
            float bedSignal=atmosphere.MusicAtmosphereSignalLevel;
            atmosphere.SetVolumes(0,.42f,.72f);yield return new WaitForSecondsRealtime(.2f);if(!CaptureCheck(atmosphere.AudibleSignalLevel<.00001f,"Master volume zero must mute actual output promptly"))yield break;atmosphere.SetVolumes(.8f,.42f,.72f);yield return new WaitForSecondsRealtime(.5f);
            Debug.Log("VOLUME_MUTE_RUNTIME_OK: master zero silenced the real output");
            if(!CaptureCheck(CaptureNode("Compact resource HUD")==null,"Resource counters must not clutter the corridor"))yield break;
            Debug.Log("HUD_QUIET_RUNTIME_OK: no permanent resource strip");Capture(Path.Combine(dir,"title.png"));yield return new WaitForSeconds(.7f);ShowIntro();yield return new WaitForSeconds(.5f);
            if(!CaptureCheck(!menuUI.activeSelf&&!hud.activeSelf&&modalKind=="intro","Prologue retained main menu or corridor HUD"))yield break;
            Capture(Path.Combine(dir,"intro.png"));yield return new WaitForSeconds(.6f);Debug.Log("INTRO_REPLACEMENT_OK: real menu/HUD inactive during prologue");BeginGame();yield return new WaitForSeconds(.8f);Capture(Path.Combine(dir,"corridor.png"));yield return new WaitForSeconds(.6f);
            int actualMinute=Int(Model.State,"minute",720);string actualWeather=Str(Map(Get(Model.State,"weather")),"id","clear");
            Vector3 spawnPosition=World.Controller.transform.position;Quaternion spawnRotation=World.Controller.transform.rotation,spawnLook=World.Eye.transform.localRotation;
            World.FocusPointForCapture("window");var walkingStart=World.Controller.transform.position;float stepOutput=0;
            for(float elapsed=0;elapsed<.85f;elapsed+=Time.unscaledDeltaTime){World.MovePlayer(new Vector2(1,0),Time.unscaledDeltaTime);stepOutput=Mathf.Max(stepOutput,atmosphere.EffectSpeechSignalLevel);yield return null;}
            if(!CaptureCheck(Vector3.Distance(walkingStart,World.Controller.transform.position)>.6f&&stepOutput>.000001f,"Walking must move the real CharacterController and produce live footstep output"))yield break;
            Debug.Log("FOOTSTEP_AUDIO_RUNTIME_OK: actual player travel and live RMS "+stepOutput.ToString("F6"));
            World.SetInputEnabled(false);World.Controller.enabled=false;World.Controller.transform.SetPositionAndRotation(spawnPosition,spawnRotation);World.Eye.transform.localRotation=spawnLook;World.Controller.enabled=true;Physics.SyncTransforms();
            World.Lighting.SetTime(720,"clear");yield return new WaitForSeconds(.4f);if(!CaptureCheck(World.MainLamp.enabled&&World.MainLamp.intensity>.5f,"Daytime candles must illuminate the corridor"))yield break;
            Capture(Path.Combine(dir,"corridor_day.png"));yield return new WaitForSeconds(.6f);World.Lighting.SetAtmosphere(0,0);yield return null;if(!CaptureCheck(World.MainLamp.enabled&&World.MainLamp.intensity>.5f,"Wax candles must burn when the electrical generator is off"))yield break;
            World.Lighting.SetAtmosphere(.68f,.8f);for(int sample=0;sample<10;sample++){if(!CaptureCheck(World.MainLamp.enabled&&World.MainLamp.intensity>.5f,"Threat flicker retains a burning candle source"))yield break;yield return new WaitForSecondsRealtime(.1f);}
            World.Lighting.SetAtmosphere(Mathf.Clamp01(Float(Model.State,"generator",68)/100f),0);Debug.Log("CEILING_STATE_RUNTIME_OK: daytime candles, independent of generator, subtle threat flicker");
            World.Lighting.SetTime(1380,"clear");yield return new WaitForSeconds(.4f);if(!CaptureCheck(World.Lighting.IsNight&&World.Lighting.SunIntensity<=.001f&&World.MainLamp.enabled&&World.Lighting.MoonIntensity>0&&World.Lighting.MoonIntensity<.2f&&World.Lighting.EntranceNavigationIntensity==0,"night requires visible warm candle lanterns, faint moonlight and no detached fill"))yield break;
            Debug.Log("NIGHT_SECOND_WINDOW_RUNTIME_OK: warm physical lanterns and two faint lunar apertures, no navigation fill");
            Capture(Path.Combine(dir,"corridor_night.png"));yield return new WaitForSeconds(.6f);World.FocusPointForCapture("door");yield return new WaitForSeconds(.4f);Capture(Path.Combine(dir,"entrance_night.png"));yield return new WaitForSeconds(.6f);World.Lighting.SetTime(actualMinute,actualWeather);Debug.Log("LIGHTING_RUNTIME_OK: physical candles by day and night, subtle window shafts, zero ambient fill");
            var controller=World.Controller;Vector3 origin=controller.transform.position;var collision=controller.Move(Vector3.right*8);Physics.SyncTransforms();if(Mathf.Abs(controller.transform.position.x-origin.x)>2||(collision&CollisionFlags.Sides)==0){Debug.LogError("CAPTURE_FAIL: corridor collision");Application.Quit(1);yield break;}controller.enabled=false;controller.transform.position=origin;controller.enabled=true;Physics.SyncTransforms();Debug.Log("CORRIDOR_COLLISION_OK: CharacterController stopped at wall");
            World.SetInputEnabled(false);World.SetClockTime(480);World.FocusPointForCapture("clock");yield return new WaitForSeconds(.4f);
            var clockFace=World.GetComponentInChildren<ClockHands>();var clockCenter=World.Eye.WorldToViewportPoint(clockFace.transform.position);var hourTip=World.Eye.WorldToViewportPoint(clockFace.transform.Find("Clock hour hand").TransformPoint(new Vector3(0,.1f,0)));
            if(!CaptureCheck(hourTip.x<clockCenter.x&&hourTip.y<clockCenter.y,"Eight o'clock must point lower-left in the actual camera view"))yield break;
            Capture(Path.Combine(dir,"physical_clock.png"));yield return new WaitForSeconds(.6f);World.SetClockTime(actualMinute);World.FocusPointForCapture("window");yield return new WaitForSeconds(.4f);Capture(Path.Combine(dir,"physical_window.png"));yield return new WaitForSeconds(.6f);
            Renderer dial=null,glazing=null;foreach(var renderer in World.GetComponentsInChildren<Renderer>()){if(renderer.name=="Detailed clock dial")dial=renderer;if(renderer.name=="window outdoor view")glazing=renderer;}
            if(!CaptureCheck(dial!=null&&dial.sharedMaterial.mainTexture!=null&&dial.sharedMaterial.mainTexture.width>=1024&&dial.sharedMaterial.shader.name=="AfterTheKnock/Clock Cutout"&&dial.sharedMaterial.shader.isSupported&&dial.sharedMaterial.GetFloat("_Cutoff")>0&&glazing!=null&&glazing.sharedMaterial.mainTexture!=null&&glazing.sharedMaterial.shader.name.IndexOf("Unlit",StringComparison.OrdinalIgnoreCase)>=0,"physical clock/window lack actual detailed cutout/unlit materials"))yield break;Debug.Log("WORLD_ART_RUNTIME_OK: real detailed cutout clock dial and unlit window glazing");
            foreach(string room in new[]{"kitchen","infirmary","bedroom","storage"})
            {
                ReturnToCorridor();World.FocusDoorForCapture(room);SelectObject(room);yield return new WaitForSecondsRealtime(.34f);float angle=World.DoorAngle(room);
                if(room=="kitchen"){if(!CaptureCheck(atmosphere.EffectSpeechSignalLevel>.000001f,"Real room door transition has no live audio output"))yield break;Debug.Log("DOOR_AUDIO_RUNTIME_OK: live door transition output "+atmosphere.EffectSpeechSignalLevel.ToString("F6"));}
                if(!World.DoorMoving||angle<=2||angle>=88||RoomOverlayActive){Debug.LogError("CAPTURE_FAIL: door must visibly open before room callback: "+room);Application.Quit(1);yield break;}
                if(room=="kitchen")Capture(Path.Combine(dir,"door_mid.png"));yield return new WaitForSecondsRealtime(.65f);
                if(!RoomOverlayActive||FocusId!=room||!RoomOverlayFullscreen||MovementEnabled||World.DoorAngle(room)<89){Debug.LogError("CAPTURE_FAIL: room callback/fullscreen/input: "+room);Application.Quit(1);yield break;}
                if(!CaptureCheck(roomStage!=null&&roomArtwork.texture==roomStage.Texture&&roomStage.Eye.targetTexture==roomStage.Texture&&roomStage.GetComponentsInChildren<MeshRenderer>().Length>30&&roomStage.GetComponentsInChildren<CharacterController>().Length==0,"Room must render furnished meshes through a fixed 3D camera: "+room))yield break;
                foreach(var figure in roomStage.GetComponentsInChildren<SpriteRenderer>())if(!CaptureCheck(figure.sprite!=null&&figure.sharedMaterial.shader.isSupported,"Actual 3D resident portrait must render in the room depth buffer"))yield break;
                yield return new WaitForSeconds(.4f);Capture(Path.Combine(dir,room+".png"));yield return new WaitForSeconds(.6f);
            }
            Debug.Log("DOOR_ANIMATION_OK: 4 intermediate hinge angles before callbacks");Debug.Log("ROOM_OVERLAY_OK: 4 fullscreen room images");Debug.Log("ROOM_STAGE_RUNTIME_OK: four furnished mesh scenes, fixed cameras, depth-rendered residents");ReturnToCorridor();yield return new WaitForSeconds(.3f);
            if(!MovementEnabled||Cursor.lockState!=CursorLockMode.Locked||Cursor.visible){Debug.LogError("CAPTURE_FAIL: corridor input/cursor was not restored");Application.Quit(1);yield break;}
            SelectObject("bedroom");yield return new WaitForSeconds(1.1f);var veraInRoom=CaptureNode("Resident in room: vera");
            if(!CaptureCheck(veraInRoom!=null&&veraInRoom.GetComponent<Image>().sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.RoomPath("vera"))&&CaptureClick(veraInRoom),"Starting Vera must be present in bedroom and clickable by real pointer raycast"))yield break;
            yield return new WaitForSeconds(.3f);if(!CaptureCheck(DialogueTyping&&CurrentDialogueText.Length>0&&CurrentDialogueText.Length<Str(Npc("vera"),"description").Length&&!CaptureNode("Resident response options").activeSelf,"Resident dialogue must be partial and actions hidden"))yield break;
            float voiceOutput=0;for(int sample=0;sample<12;sample++){voiceOutput=Mathf.Max(voiceOutput,atmosphere.EffectSpeechSignalLevel);yield return new WaitForSecondsRealtime(.025f);}if(!CaptureCheck(voiceOutput>.000001f,"Typed character syllables must have actual live audio output"))yield break;
            Debug.Log("AUDIO_SIGNAL_OK: music/air="+bedSignal.ToString("F6")+" walking="+stepOutput.ToString("F6")+" speech="+voiceOutput.ToString("F6"));
            if(!CaptureCheck(CaptureClick(CaptureNode("Current dialogue line")),"Dialogue click must reach its reveal handler"))yield break;yield return null;yield return null;
            if(!CaptureCheck(!DialogueTyping&&CurrentDialogueText==Str(Npc("vera"),"description")&&CaptureNode("Resident response options").activeSelf,"Dialogue reveal must finish only the line and show options next frame"))yield break;
            if(MovementEnabled||Cursor.lockState!=CursorLockMode.None||!Cursor.visible){Debug.LogError("CAPTURE_FAIL: conversation must unlock cursor and suspend movement");Application.Quit(1);yield break;}Debug.Log("INPUT_ROUTING_OK: corridor locked / conversation unlocked");
            if(!CaptureCheck(activePortrait!=null&&activePortrait.ArtworkPath==CharacterArtwork.RoomPath("vera")&&activePortrait.GetComponent<Image>().sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.RoomPath("vera")),"Resident must render newly supplied room portrait"))yield break;
            Capture(Path.Combine(dir,"portrait.png"));yield return new WaitForSeconds(.6f);var neutralTexture=activePortrait.GetComponent<Image>().sprite.texture;
            if(!CaptureCheck(CaptureClick(CaptureButton("Choice: Поговорить · 25 минут").gameObject),"Resident conversation choice must be clicked through real UI"))yield break;yield return new WaitForSeconds(.35f);
            if(!CaptureCheck(activePortrait!=null&&activePortrait.ActiveMood=="alert"&&activePortrait.ArtworkPath==CharacterArtwork.RoomPath("vera","alert")&&activePortrait.GetComponent<Image>().sprite.texture!=neutralTexture,"Dialogue must switch actual resident expression texture"))yield break;
            var residentRect=activePortrait.GetComponent<RectTransform>();var poseStart=residentRect.anchoredPosition;float displacement=0;for(int i=0;i<7;i++){yield return new WaitForSeconds(.12f);displacement=Mathf.Max(displacement,Vector2.Distance(poseStart,residentRect.anchoredPosition));}
            if(!CaptureCheck(displacement>.12f,"Resident breathing/sway did not change its actual rendered transform"))yield break;
            if(DialogueTyping){if(!CaptureCheck(CaptureClick(CaptureNode("Current dialogue line")),"Reveal next resident line"))yield break;yield return null;}
            if(!CaptureCheck(CurrentDialogueText==Str(Map(Get(Npc("vera"),"current_dialogue")),"text"),"Conversation must replace the previous line"))yield break;
            Capture(Path.Combine(dir,"portrait_alert.png"));yield return new WaitForSeconds(.6f);Debug.Log("PORTRAIT_MOTION_OK: actual room pose displacement "+displacement.ToString("F3")+" and real neutral/alert texture change");
            CloseModal();yield return null;if(!CaptureCheck(CaptureNode("Resident in room: vera")!=null&&FocusId=="bedroom","Returning from a resident conversation must retain its room and resident"))yield break;
            ReturnToCorridor();SelectObject("mirror");yield return new WaitForSeconds(.45f);var reflection=CaptureNode("Moving mirror reflection");
            if(!CaptureCheck(reflection!=null&&reflection.GetComponent<Image>().sprite.texture==Resources.Load<Texture2D>("Art/Events/mirror")&&reflection.GetComponent<Image>().material.shader.name=="AfterTheKnock/UI Mirror","Mirror must render its generated illustration with live glass shader"))yield break;
            Capture(Path.Combine(dir,"mirror.png"));yield return new WaitForSeconds(.6f);float sanityBefore=Float(Model.State,"sanity");var stare=CaptureButton("Choice: Не отводить взгляд · 10 минут");if(!CaptureCheck(stare!=null&&CaptureClick(stare.gameObject),"Mirror action must be actually clickable"))yield break;yield return new WaitForSeconds(.4f);
            var mirrorMotion=CaptureNode("Moving mirror reflection").GetComponent<MirrorReflectionMotion>();if(!CaptureCheck(mirrorMotion.ReactionActive&&Float(Model.State,"sanity")<sanityBefore&&mirrorMotion.GetComponent<Image>().material.GetFloat("_Reaction")>.1f,"Mirror action must distort glass, sound and affect sanity"))yield break;Capture(Path.Combine(dir,"mirror_reaction.png"));yield return new WaitForSeconds(.6f);Debug.Log("MIRROR_RUNTIME_OK: actual artwork, glass shader, player action and sanity reaction");
            ReturnToCorridor();Act("window");Act("radio");OpenJournal();yield return new WaitForSeconds(.8f);if(!VerifyScrollRouting()){Debug.LogError("CAPTURE_FAIL: paragraph wheel routing");Application.Quit(1);yield break;}Debug.Log("SCROLL_ROUTING_OK: real paragraph wheel reached ScrollRect");Capture(Path.Combine(dir,"journal.png"));yield return new WaitForSeconds(.7f);
            SelectObject("window");yield return new WaitForSeconds(.65f);Capture(Path.Combine(dir,"window.png"));yield return new WaitForSeconds(.6f);SelectObject("door");yield return new WaitForSeconds(.65f);Capture(Path.Combine(dir,"door.png"));yield return new WaitForSeconds(.6f);ReturnToCorridor();
            Dictionary<string,object> arrival=null;foreach(var item in List(Get(Model.Content,"events"))){var ev=Map(item);if(Str(ev,"type")=="visitor"){arrival=ev;break;}}
            if(!CaptureCheck(arrival!=null,"No scheduled visitor"))yield break;
            int scheduled=(Int(arrival,"day",1)-1)*1440+Int(arrival,"minute");
            for(int attempt=0;attempt<40&&Str(Model.State,"visitor")=="";attempt++)
            {
                if(!CaptureCheck(CaptureResolveEvents(),"Scheduled daytime crisis must be resolved before arrival"))yield break;
                int remaining=scheduled-(Int(Model.State,"day",1)-1)*1440-Int(Model.State,"minute");
                var waited=Model.Perform("wait",Payload("minutes",Math.Min(60,Math.Max(1,remaining))));if(!CaptureCheck(waited.Ok,"Actual wait action failed before night visitor"))yield break;
            }
            if(!CaptureCheck(CaptureResolveEvents(),"Pending crisis must be resolved before visitor conversation"))yield break;Refresh();ReturnToCorridor();
            string guest=Str(arrival,"npc");if(!CaptureCheck(Str(Model.State,"visitor")==guest,"First visitor did not arrive from actual content schedule"))yield break;
            SelectObject("door");yield return new WaitForSeconds(.65f);var doorImage=exteriorScene!=null?exteriorScene.Artwork:null;var lens=doorImage!=null?doorImage.GetComponent<PeepholeLens>():null;
            if(!CaptureCheck(ExteriorViewActive&&ExteriorVisitorId==guest&&lens!=null&&lens.IsActive&&lens.DistortionStrength>0&&lens.EdgeBlur>0&&doorImage.material.shader.name=="AfterTheKnock/UI Peephole"&&doorImage.sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.DoorPath(guest))&&doorImage.color==Color.white&&doorImage.rectTransform.anchorMin==Vector2.zero&&doorImage.rectTransform.anchorMax==Vector2.one,"Visitor must be the ready door scene inside active peephole optics, without tint or cutout overlay"))yield break;
            var eyeStart=doorImage.material.GetVector("_EyeOffset");var doorRectStart=doorImage.rectTransform.anchoredPosition;float eyeMotion=0;for(int i=0;i<6;i++){yield return new WaitForSeconds(.12f);eyeMotion=Mathf.Max(eyeMotion,Vector4.Distance(eyeStart,doorImage.material.GetVector("_EyeOffset")));}
            if(!CaptureCheck(eyeMotion>.00002f&&Vector2.Distance(doorRectStart,doorImage.rectTransform.anchoredPosition)<.001f,"Peephole must animate actual shader eye offset while keeping image geometry fixed"))yield break;
            foreach(var image in modalUI.GetComponentsInChildren<Image>())if(!CaptureCheck(image.name!="Visitor portrait","Obsolete cutout visitor still overlays ready door composition"))yield break;
            if(!CaptureCheck(DialogueTyping&&!CaptureNode("Visitor response options").activeSelf,"Door opening line must type with options hidden"))yield break;
            if(!CaptureCheck(CaptureClick(CaptureNode("Current dialogue line")),"Door line reveal must route a real pointer click"))yield break;yield return null;yield return null;
            Capture(Path.Combine(dir,"door_visitor.png"));yield return new WaitForSeconds(.6f);var answers=new HashSet<string>();
            foreach(string question in new[]{"route","weather","companion"})
            {
                yield return new WaitForEndOfFrame();
                var button=CaptureButton("Door question: "+question);if(!CaptureCheck(button!=null&&button.interactable&&DoorQuestionButtonCount==3,"Visitor question button unavailable: "+question))yield break;
                if(!CaptureCheck(CaptureClick(button.gameObject),"Door question must be pointer-clickable: "+question))yield break;yield return new WaitForSeconds(.35f);
                if(!CaptureCheck(DialogueTyping&&!CaptureNode("Visitor response options").activeSelf&&CaptureClick(CaptureNode("Current dialogue line")),"Answer must type before offering new choices: "+question))yield break;yield return null;yield return null;
                var asked=CaptureButton("Door question: "+question);string answer=Str(Model.ExteriorSnapshot("door"),"last_answer");
                if(!CaptureCheck(asked!=null&&!asked.interactable&&answers.Add(answer)&&AnswerVisible(answer),"Actual question button did not preserve its distinct visible answer/disabled state: "+question))yield break;
            }
            if(!CaptureCheck(ActivePortraitMood=="alert"&&activePortrait!=null&&activePortrait.ArtworkPath==CharacterArtwork.DoorPath(guest,"alert")&&exteriorScene.Artwork.sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.DoorPath(guest,"alert")),"Companion question must display the new alert door expression"))yield break;
            Capture(Path.Combine(dir,"door_answer.png"));yield return new WaitForSeconds(.6f);Debug.Log("VISITOR_QUESTIONS_OK: three real distinct Button clicks/visible answers, used questions disabled");Debug.Log("PEEPHOLE_RUNTIME_OK: shader optics, UV motion "+eyeMotion.ToString("F6")+", unmoved untinted ready scene and actual alert variation");Debug.Log("CHARACTER_ART_RUNTIME_OK: new Characters/Room and Characters/Door resources actually rendered, no obsolete cutout visitor");
            var admit=CaptureButton("Choice: Впустить");if(!CaptureCheck(admit!=null&&CaptureClick(admit.gameObject),"Admit must be clicked in visitor UI"))yield break;yield return new WaitForSeconds(.7f);
            if(!CaptureCheck(Str(Model.State,"visitor")==""&&!ExteriorViewActive&&MovementEnabled&&Cursor.lockState==CursorLockMode.Locked&&!Cursor.visible,"Admission must automatically close peephole and restore corridor input"))yield break;
            Debug.Log("AUTO_ADMISSION_EXIT_OK: real admit click restored corridor/cursor");Capture(Path.Combine(dir,"admitted_corridor.png"));yield return new WaitForSeconds(.6f);
            SelectObject("kitchen");yield return new WaitForSeconds(1.35f);var admitted=CaptureNode("Resident in room: "+guest);
            if(!CaptureCheck(admitted!=null&&admitted.GetComponent<Image>().sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.RoomPath(guest))&&CaptureClick(admitted),"Admitted visitor must appear in assigned room with archive sprite and clickable dialogue"))yield break;yield return new WaitForSeconds(.3f);
            if(!CaptureCheck(FocusId=="npc:"+guest&&DialogueTyping&&!CaptureNode("Resident response options").activeSelf&&CaptureClick(CaptureNode("Current dialogue line")),"Admitted room visitor must have progressive dialogue and delayed choices"))yield break;yield return null;yield return null;
            Capture(Path.Combine(dir,"admitted_dialogue.png"));yield return new WaitForSeconds(.6f);CloseModal();yield return null;
            if(!CaptureCheck(CaptureNode("Resident in room: "+guest)!=null&&FocusId=="kitchen","Admitted resident must survive closing conversation"))yield break;
            yield return new WaitForSeconds(.35f);Capture(Path.Combine(dir,"admitted_room.png"));yield return new WaitForSeconds(.6f);Debug.Log("ROOM_RESIDENT_RUNTIME_OK: actual night arrival -> admission -> assigned room archive sprite -> pointer conversation -> return");Debug.Log("DIALOGUE_REVEAL_RUNTIME_OK: progressive line, delayed choices, real reveal pointer, single current reply");
            string placementSave=Path.Combine(dir,"room-placement.save.json");if(!CaptureCheck(Model.SaveGame(placementSave),"Save admitted resident placement"))yield break;Model.NewGame();if(!CaptureCheck(Model.LoadGame(placementSave)&&CaptureNode("Resident in room: "+guest)!=null,"Loading must restore the actual room resident"))yield break;
            Debug.Log("ROOM_SAVE_LOAD_RUNTIME_OK: saved visitor placement was restored in actual room UI");
            var extraCaptures=new List<string>();
            foreach(string id in new[]{"arkady","asya","tamara","savva","pavel","efim","stepan","roman","ilya","anya","grigory"})
            {
                ReturnToCorridor();Model.NewGame();DiagnosticTime(1,1260);foreach(var item in List(Get(Model.Content,"events")))Map(Get(Model.State,"flags"))["event_"+Str(Map(item),"id")]=true;
                Model.State["visitor"]=id;Map(Get(Model.State,"flags"))["visitor_until"]=1440;SelectObject("door");yield return new WaitForSeconds(.5f);
                if(!CaptureCheck(ExteriorVisitorId==id&&exteriorScene.Artwork.sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.DoorPath(id)),"New archive door texture must match visitor "+id))yield break;
                if(DialogueTyping){if(!CaptureCheck(CaptureClick(CaptureNode("Current dialogue line")),"New visitor line reveal "+id))yield break;yield return null;yield return null;}
                string doorCapture="new_door_"+id;extraCaptures.Add(doorCapture);Capture(Path.Combine(dir,doorCapture+".png"));yield return new WaitForSeconds(.4f);
                var admitNew=CaptureButton("Choice: Впустить");if(!CaptureCheck(admitNew!=null&&CaptureClick(admitNew.gameObject),"New visitor admission button "+id))yield break;yield return new WaitForSeconds(.6f);
                string placement=Str(Npc(id),"location");SelectObject(placement);yield return new WaitForSeconds(1.35f);var resident=CaptureNode("Resident in room: "+id);
                if(!CaptureCheck(resident!=null&&resident.GetComponent<Image>().sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.RoomPath(id))&&resident.GetComponent<Image>().color.a>.99f&&roomUI.GetComponent<CanvasGroup>().alpha>.99f&&resident.GetComponent<PortraitMotion>()!=null,"New archive visitor must be fully visible in assigned room with its own sprite "+id))yield break;
                string roomCapture="new_room_"+id;extraCaptures.Add(roomCapture);Capture(Path.Combine(dir,roomCapture+".png"));yield return new WaitForSeconds(.4f);
                if(!CaptureCheck(CaptureClick(resident),"New room resident must be actually clickable "+id))yield break;yield return new WaitForSeconds(.1f);
                if(!CaptureCheck(FocusId=="npc:"+id&&activePortrait!=null&&activePortrait.ArtworkPath==CharacterArtwork.RoomPath(id),"New resident must open their own dialogue "+id))yield break;
            }
            Debug.Log("NEW_ARCHIVE_RUNTIME_OK: eleven night scenes, real admission buttons, assigned room sprites and pointer conversations");
            ReturnToCorridor();Model.NewGame();foreach(string id in new[]{"vera","mark","savva","efim","roman"}){Npc(id)["status"]="resident";Npc(id)["location"]="bedroom";}OpenRoom("bedroom");yield return new WaitForSeconds(1.35f);
            string crowdCapture="crowded_bedroom";extraCaptures.Add(crowdCapture);Capture(Path.Combine(dir,crowdCapture+".png"));yield return new WaitForSeconds(.4f);
            foreach(string id in new[]{"vera","mark","savva","efim","roman"}){if(!CaptureCheck(CaptureClick(CaptureNode("Resident in room: "+id)),"Every resident in a crowded room must receive their own pointer click: "+id))yield break;yield return new WaitForSeconds(.1f);if(!CaptureCheck(FocusId=="npc:"+id,"Crowded room click opened the wrong resident: "+id))yield break;CloseModal();yield return new WaitForEndOfFrame();}
            Debug.Log("ROOM_ROSTER_POINTER_OK: all five simultaneous residents independently clickable");
            ReturnToCorridor();Model.NewGame();DiagnosticTime(1,1260);foreach(var item in List(Get(Model.Content,"events")))Map(Get(Model.State,"flags"))["event_"+Str(Map(item),"id")]=true;Model.State["visitor"]="host";Map(Get(Model.State,"flags"))["visitor_until"]=1440;SelectObject("door");yield return new WaitForSeconds(.5f);
            if(DialogueTyping){if(!CaptureCheck(CaptureClick(CaptureNode("Current dialogue line")),"Host opening reveal"))yield break;yield return null;yield return null;}
            if(!CaptureCheck(HostPosePresented(1),"Host must use first supplied pose"))yield break;
            extraCaptures.Add("host_01");Capture(Path.Combine(dir,"host_01.png"));yield return new WaitForSeconds(.4f);
            int hostPose=2;foreach(string question in new[]{"route","weather","companion"})
            {
                yield return new WaitForEndOfFrame();
                var askHost=CaptureButton("Door question: "+question);if(!CaptureCheck(askHost!=null&&CaptureClick(askHost.gameObject),"Host question pointer "+question))yield break;yield return new WaitForSeconds(.25f);if(DialogueTyping){if(!CaptureCheck(CaptureClick(CaptureNode("Current dialogue line")),"Host answer reveal"))yield break;yield return null;yield return null;}
                if(!CaptureCheck(HostPosePresented(hostPose),"Host question must show supplied pose "+hostPose))yield break;string poseName="host_"+hostPose.ToString("00");extraCaptures.Add(poseName);Capture(Path.Combine(dir,poseName+".png"));yield return new WaitForSeconds(.4f);hostPose++;
            }
            var refuseHost=CaptureButton("Choice: Отказать");if(!CaptureCheck(refuseHost!=null&&CaptureClick(refuseHost.gameObject),"Host refusal pointer"))yield break;
            for(int pose=5;pose<=8;pose++)
            {
                for(int frame=0;frame<100&&!HostPosePresented(pose);frame++)yield return null;
                if(!CaptureCheck(HostPosePresented(pose),"Refusal must display antagonist pose "+pose))yield break;yield return new WaitForSeconds(.4f);
                if(DialogueTyping){if(!CaptureCheck(CaptureClick(CaptureNode("Current dialogue line")),"Host threat line reveal "+pose))yield break;}yield return new WaitForEndOfFrame();if(!CaptureCheck(!DialogueTyping&&activePortrait.ActiveHostPose==pose,"Host pose and complete threat line must remain together "+pose))yield break;
                string poseName="host_"+pose.ToString("00");extraCaptures.Add(poseName);Capture(Path.Combine(dir,poseName+".png"));yield return new WaitForSeconds(.44f);
            }
            yield return new WaitForSeconds(.8f);if(!CaptureCheck(!ExteriorViewActive&&MovementEnabled&&Str(Npc("host"),"status")=="refused","Host refusal sequence must end outside and restore player movement"))yield break;
            Debug.Log("HOST_POSES_RUNTIME_OK: all eight supplied textures through real question/refusal interaction");
            ReturnToCorridor();DiagnosticTime(1,990);SelectObject("window");yield return new WaitForSeconds(.65f);if(!CaptureCheck(ExteriorArtworkPath=="Art/Exterior/garden_watcher","Garden event must replace the actual garden artwork"))yield break;Capture(Path.Combine(dir,"window_watch.png"));yield return new WaitForSeconds(.6f);
            ReturnToCorridor();DiagnosticTime(1,660);SelectObject("neighbor");yield return new WaitForSeconds(.65f);Capture(Path.Combine(dir,"neighbor.png"));yield return new WaitForSeconds(.6f);
            ReturnToCorridor();DiagnosticTime(2,660);SelectObject("neighbor");yield return new WaitForSeconds(.65f);if(!CaptureCheck(ExteriorArtworkPath=="Art/Exterior/neighbor_signal","Neighbor signal must change actual house artwork"))yield break;Capture(Path.Combine(dir,"neighbor_signal.png"));yield return new WaitForSeconds(.6f);
            ReturnToCorridor();DiagnosticTime(3,660);SelectObject("neighbor");yield return new WaitForSeconds(.65f);if(!CaptureCheck(ExteriorArtworkPath=="Art/Exterior/neighbor_smoke","Neighbor smoke must change actual house artwork"))yield break;Capture(Path.Combine(dir,"neighbor_smoke.png"));yield return new WaitForSeconds(.6f);
            ReturnToCorridor();DiagnosticTime(3,1000);Map(Get(Model.State,"exterior"))["neighbor_signaled"]=true;SelectObject("neighbor");yield return new WaitForSeconds(.65f);if(!CaptureCheck(ExteriorArtworkPath=="Art/Exterior/neighbor_safe","Answered house must render saved state"))yield break;Capture(Path.Combine(dir,"neighbor_safe.png"));yield return new WaitForSeconds(.6f);
            ReturnToCorridor();Map(Get(Model.State,"exterior"))["neighbor_signaled"]=false;SelectObject("neighbor");yield return new WaitForSeconds(.65f);if(!CaptureCheck(ExteriorArtworkPath=="Art/Exterior/neighbor_burned","Unanswered house must render burned state"))yield break;Capture(Path.Combine(dir,"neighbor_burned.png"));yield return new WaitForSeconds(.6f);Debug.Log("EXTERIOR_VIEWS_OK: garden visitor and all five distinct neighbor illustrations rendered from real snapshots");
            ReturnToCorridor();Model.NewGame();foreach(string eventId in new[]{"resource_issue","generator_failure"})
            {
                Model.State["pending_event"]=D.Clone(ContentById("events",eventId));modalSignature="";Refresh();yield return new WaitForSeconds(.45f);string expectedPath=eventId=="resource_issue"?"Art/Events/water_leak":"Art/Events/generator";
                if(!CaptureCheck(EventIllustrationPath==expectedPath&&exteriorScene!=null&&exteriorScene.Artwork.sprite!=null&&exteriorScene.Artwork.sprite.texture==Resources.Load<Texture2D>(expectedPath)&&!MovementEnabled&&!hud.activeSelf,"Crisis must render real illustration and block walking/HUD"))yield break;
                Capture(Path.Combine(dir,eventId=="resource_issue"?"event_water.png":"event_generator.png"));yield return new WaitForSeconds(.6f);CloseModal(false);
            }
            Debug.Log("EVENT_ILLUSTRATION_OK: actual animated water leak and generator scenes with choices");ReturnToCorridor();Model.NewGame();float fov=World.Eye.fieldOfView;
            Map(Get(Model.State,"flags"))["hallucination"]=true;Refresh();yield return new WaitForSeconds(1.7f);if(!VisualDisturbanceActive||Mathf.Abs(World.Eye.fieldOfView-fov)<2){Debug.LogError("CAPTURE_FAIL: missing visible distortion");Application.Quit(1);yield break;}Capture(Path.Combine(dir,"hallucination.png"));yield return new WaitForSeconds(3.1f);if(VisualDisturbanceActive||Mathf.Abs(World.Eye.fieldOfView-fov)>.05f){Debug.LogError("CAPTURE_FAIL: visual distortion not restored");Application.Quit(1);yield break;}Capture(Path.Combine(dir,"restored.png"));yield return new WaitForSeconds(2);
            string[] expected={"title","corridor","corridor_day","corridor_night","door_mid","kitchen","infirmary","bedroom","storage","portrait","journal","window","door","hallucination","restored","intro","portrait_alert","door_visitor","door_answer","window_watch","neighbor","neighbor_signal","neighbor_smoke","neighbor_safe","neighbor_burned","event_water","event_generator","physical_clock","physical_window","admitted_corridor","admitted_dialogue","admitted_room","mirror","mirror_reaction","entrance_night"};var allCaptures=new List<string>(expected);allCaptures.AddRange(extraCaptures);if(!ValidateCaptures(dir,allCaptures.ToArray())){Application.Quit(1);yield break;}Debug.Log("CAPTURE_OK: "+allCaptures.Count+" rendered images at "+Screen.width+"x"+Screen.height+"; HALLUCINATION_OK");Application.Quit(0);
        }
        static Dictionary<string,object> Map(object value)=>value as Dictionary<string,object>??new Dictionary<string,object>();
        static List<object> List(object value)=>value as List<object>??new List<object>();
        static object Get(Dictionary<string,object> m,string key,object fallback=null)=>m!=null&&m.TryGetValue(key,out var value)?value:fallback;
        static string Str(Dictionary<string,object> m,string key,string fallback="")=>Get(m,key)==null?fallback:Convert.ToString(Get(m,key),System.Globalization.CultureInfo.InvariantCulture);
        static int Int(Dictionary<string,object> m,string key,int fallback=0){try{return Convert.ToInt32(Get(m,key,fallback));}catch{return fallback;}}
        static bool Bool(Dictionary<string,object> m,string key)=>Get(m,key) is bool b&&b;
        static Dictionary<string,object> Payload(string key,object value)=>new Dictionary<string,object>{{key,value}};
        Dictionary<string,object> Npc(string id)=>Map(Get(Map(Get(Model.State,"npcs")),id)).Count>0?Map(Get(Map(Get(Model.State,"npcs")),id)):Model.EntitySnapshot(id);
        Dictionary<string,object> ContentById(string list,string id){foreach(var value in List(Get(Model.Content,list))){var d=Map(value);if(Str(d,"id")==id)return d;}return new Dictionary<string,object>();}
        bool IsRoom(string id)=>id=="kitchen"||id=="infirmary"||id=="bedroom"||id=="storage";
        string RoomName(string id)=>id=="basement"?"Подвал":id=="kitchen"?"Кухня":id=="infirmary"?"Лазарет":id=="bedroom"?"Спальня":"Кладовая";
        string RoomDescription(string id)=>id=="kitchen"?"Остывшая печь и общий стол. Хватит ли припасов до завтра?":id=="infirmary"?"Лекарства заканчиваются. Инструменты лежат на чужой простыне.":id=="bedroom"?"Ночью каждый вздох звучит как шёпот.":"Мешки, канистры и царапины у плинтуса.";
        string RationName(string id)=>id=="full"?"Полный":id=="economy"?"Экономный":"Минимальный";
        string TaskName(string id)=>id=="repair"?"Ремонт генератора":id=="watch"?"Дежурство":id=="cook"?"Готовка":id=="rest"?"Отдых":id=="treat"?"Лечение":id=="expedition"?"Вылазка":id;
        string StatusName(string id)=>id=="resident"?"В доме":id=="away"?"На вылазке":id=="isolated"?"В изоляции":id=="dead"?"Погиб":id=="refused"?"Ушёл":"Снаружи";
        string HealthName(int value)=>value<25?"Тяжёлое состояние":value<60?"Нужна помощь":value<90?"Ослаблен":"Без видимых травм";
        string JournalType(string id)=>id=="fact"?"Подтверждено":id=="rumor"?"Слух":id=="hypothesis"?"Предположение":id=="contradiction"?"Противоречие":"Наблюдение";
    }
    public sealed class DialogueRevealInput : MonoBehaviour, IPointerClickHandler
    {
        public string FullText="";public Action Reveal;
        public void OnPointerClick(PointerEventData eventData){if(Reveal!=null)Reveal();}
    }
    public sealed class MirrorReflectionMotion : MonoBehaviour
    {
        public RectTransform target;public Vector2 original;public Vector3 baseScale;public float strain;
        Material mirrorMaterial;float reactionStarted=-100;
        public bool ReactionActive=>TesterPresentationPause.Time(this)-reactionStarted<1.6f;
        public void React(){reactionStarted=TesterPresentationPause.Time(this);}
        void Start(){var shader=Resources.Load<Shader>("Shaders/Mirror");if(shader!=null&&target!=null){mirrorMaterial=new Material(shader);target.GetComponent<Image>().material=mirrorMaterial;}}
        void Update(){if(target==null)return;float t=TesterPresentationPause.Time(this),pulse=Mathf.Sin(t*1.23f),reaction=ReactionActive?Mathf.Sin(Mathf.Clamp01((t-reactionStarted)/1.6f)*Mathf.PI):0;target.anchoredPosition=original+new Vector2(Mathf.Sin(t*.47f)*2f,Mathf.Sin(t*1.7f)*1.4f);target.localScale=new Vector3(baseScale.x*(1+reaction*.008f),baseScale.y*(1+pulse*.002f),baseScale.z);if(mirrorMaterial!=null){mirrorMaterial.SetFloat("_Strain",strain);mirrorMaterial.SetFloat("_Reaction",reaction);}}
        void OnDestroy(){if(mirrorMaterial!=null)Destroy(mirrorMaterial);}
    }
    public sealed class ResidentRoomHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ICanvasRaycastFilter
    {
        public Image image;public Color baseColor=Color.white,highlightColor=Color.white;public RoomStage stage;public string residentId;
        public bool IsRaycastLocationValid(Vector2 point,Camera camera)
        {if(image==null)return false;if(stage!=null)return stage.CanInteract(residentId,point,camera);Vector2 local;if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(image.rectTransform,point,camera,out local))return false;var rect=image.rectTransform.rect;return Mathf.Abs(local.x-rect.center.x)<rect.width*.34f&&Mathf.Abs(local.y-rect.center.y)<rect.height*.47f;}
        public void OnPointerEnter(PointerEventData eventData){stage?.SetResidentHover(residentId,true);if(image!=null){image.color=highlightColor;image.GetComponent<PortraitMotion>()?.SetTint(highlightColor);}}
        public void OnPointerExit(PointerEventData eventData){stage?.SetResidentHover(residentId,false);if(image!=null){image.color=baseColor;image.GetComponent<PortraitMotion>()?.SetTint(baseColor);}}
        void OnDisable(){stage?.SetResidentHover(residentId,false);}
    }
    public sealed class ShelterTextHover : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,ISelectHandler,IDeselectHandler
    {
        public Text Label;public Image Line;public Color BaseColor,HoverColor;
        bool pointing,selected;
        void Apply(bool hover){var card=GetComponent<InteractionCardFeedback>();if(card!=null){card.Emphasize(hover);return;}if(Label)Label.color=hover?HoverColor:BaseColor;if(Line){var c=HoverColor;c.a=hover?.6f:0;Line.color=c;}}
        public void OnPointerEnter(PointerEventData e){pointing=true;Apply(true);}public void OnPointerExit(PointerEventData e){pointing=false;Apply(selected);}public void OnSelect(BaseEventData e){selected=true;Apply(true);}public void OnDeselect(BaseEventData e){selected=false;Apply(pointing);}
    }
}
