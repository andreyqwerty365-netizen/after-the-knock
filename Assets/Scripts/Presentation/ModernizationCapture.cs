using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Debug=UnityEngine.Debug;
using CoreData=AfterTheKnock.C;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        bool modernizationCaptureFailed;
        readonly List<object> modernizationMeasurements=new List<object>();

        // Invoked only by the explicit Player acceptance command-line flag.
        public IEnumerator CaptureModernization(string dir)
        {
            Directory.CreateDirectory(dir);if(capturePreferences==null)RememberCapturePreferences();
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(1);
            if(!ModernizationNeed(Screen.width==1920&&Screen.height==1080,"physical 1920x1080 render pixels"))yield break;
            WriteModernizationHardware(dir);

            int before=CoreData.Now(Model.State),callbacks=0;string supplies=Json.Stringify(CoreData.M(Model.State,"resources"));
            ShowCinematicCard("В доме не горел свет. Мы слушали тишину за дверью и вспоминали дорогу через лес. До первого стука ещё оставалось время. Вера положила чашку на стол и попросила проверить генератор.",()=>callbacks++);
            yield return new WaitForSecondsRealtime(.08f);
            if(!ModernizationNeed(cinematicActive&&!cinematicRevealed&&cinematicText.text.Length>0&&cinematicText.text.Length<cinematicFullText.Length,"black card reveals text progressively"))yield break;
            if(!ModernizationNeed(!Model.SaveSlot(1)&&Model.PresentationTransitionActive,"manual slot rejects a live cinematic transition"))yield break;
            if(!ModernizationNeed(CaptureClick(modalUI)&&cinematicRevealed&&callbacks==0,"first real card click reveals without executing continuation"))yield break;
            yield return null;ModernizationFrame(dir,"black_card");
            if(!ModernizationNeed(CaptureClick(modalUI),"second card click continues"))yield break;
            FinishCinematicCard();AdvanceCinematic();
            if(!ModernizationNeed(callbacks==1&&CoreData.Now(Model.State)==before&&Json.Stringify(CoreData.M(Model.State,"resources"))==supplies,"cinematic continuation runs once and does not spend campaign time/resources"))yield break;
            ShowIntro();yield return new WaitForSecondsRealtime(.25f);
            if(!ModernizationNeed(CaptureClick(CaptureButton("Choice: Поймать сообщение радио")?.gameObject),"actual prologue radio message control"))yield break;
            if(!ModernizationNeed(CaptureClick(CaptureButton("Choice: Пропустить вступление")?.gameObject),"real skip-prologue button enters the guided campaign"))yield break;
            yield return null;
            // Finishing the legacy prologue starts a new game and restores its content.
            // Scope this physical-equipment capture only after that real reset.
            Model.Content["events"]=D.List(D.Get(Model.Content,"events")).Where(e=>D.S(D.Map(e),"type")=="visitor"&&D.S(D.Map(e),"npc")=="lev").ToList();Model.Content["horror"]=CoreData.Obj("enabled",false);
            if(!ModernizationNeed(FirstDaysSystem.Guided(Model.State)&&!FirstDaysSystem.PowerOn(Model.State),"arrival starts with Vera and an actual power outage"))yield break;

            before=CoreData.Now(Model.State);StartCoroutine(ExitDoorTransition());yield return null;
            if(!ModernizationNeed(transitioning&&!Model.SaveSlot(1),"manual save is blocked during the real closing-fade coroutine"))yield break;
            yield return new WaitForSecondsRealtime(.6f);
            if(!ModernizationNeed(!transitioning&&CoreData.Now(Model.State)==before,"presentation transition finishes without spending minutes"))yield break;

            OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.45f);
            if(!ModernizationNeed(Resources.Load<Font>("Fonts/Manrope")!=null&&Resources.Load<Font>("Fonts/RobotoSlab")!=null,"bundled Cyrillic interface fonts"))yield break;
            if(!ModernizationNeed(roomStage!=null&&roomStage.GetComponentsInChildren<RoomResident>().Any(r=>r.Id=="vera")&&roomStage.GetComponentsInChildren<Transform>().Any(t=>t.name=="Poly Haven / tea_set_01"),"first kitchen has Vera and the real tea-set geometry"))yield break;
            ModernizationFrame(dir,"kitchen");
            var vera=CaptureNode("Resident in room: vera");
            if(!ModernizationNeed(CaptureClick(vera),"Vera selected through her actual room hotspot"))yield break;
            yield return new WaitForSecondsRealtime(.08f);
            if(DialogueTyping&&!ModernizationNeed(CaptureClick(CaptureNode("Current dialogue line")),"real conversation reveal control"))yield break;
            yield return null;ModernizationFrame(dir,"kitchen_vera");ReturnToCorridor();

            World.FocusPointForCapture("generator");SelectObject("generator");yield return new WaitForSecondsRealtime(.25f);
            if(!ModernizationNeed(CaptureClick(CaptureButton("Choice: Подготовить запуск")?.gameObject),"generator opened through its physical object UI"))yield break;
            yield return null;
            before=CoreData.Now(Model.State);supplies=Json.Stringify(CoreData.M(Model.State,"resources"));string generatorSession=D.S(Model.InteractionSnapshot(),"id");
            if(!ModernizationNeed(CaptureClick(CaptureButton("Choice: Проверить крепление")?.gameObject),"diagnosis"))yield break;yield return null;
            if(!ModernizationNeed(PhysicalBreakerPull(),"downward physical breaker"))yield break;yield return null;
            yield return PhysicalFetchWrench();
            var drag=PhysicalInput("Wrench rotation input");
            if(!ModernizationNeed(drag!=null&&drag.Target!=null&&drag.Eye==World.Eye,"rotation targets the actual mounting bolt"))yield break;
            float boltLuma=ModernizationBoltLuminance(drag);
            if(!ModernizationNeed(boltLuma>.02f,"physical mounting bolt remains visible during outage; ROI luminance="+boltLuma.ToString("F4")))yield break;
            yield return ModernizationWrenchStroke(drag,false);if(modernizationCaptureFailed)yield break;
            if(!ModernizationNeed(D.F(Model.InteractionSnapshot(),"tightening")==0,"reverse mouse stroke does not tighten the mounting"))yield break;
            for(int i=0;i<3;i++){yield return ModernizationWrenchStroke(drag,true);if(modernizationCaptureFailed)yield break;}
            double tightened=D.F(Model.InteractionSnapshot(),"tightening");
            if(!ModernizationNeed(tightened>=130&&tightened<240,"clockwise mouse strokes produce partial saved progress"))yield break;
            if(!ModernizationNeed(CaptureClick(CaptureButton("Choice: Отложить · сохранить шаги")?.gameObject),"actual postpone button"))yield break;
            yield return null;
            if(!ModernizationNeed(CoreData.Now(Model.State)==before&&Json.Stringify(CoreData.M(Model.State,"resources"))==supplies,"inspection, wrong movement and cancellation have no cost"))yield break;
            OpenSaveSlots(true);yield return null;
            if(!ModernizationNeed(CaptureClick(ModernizationSlotButton(2,false)),"partial operation saved through manual slot 2 UI"))yield break;
            OpenSaveSlots(false);yield return null;
            if(!ModernizationNeed(CaptureClick(ModernizationSlotButton(2,false)),"partial operation restored through manual slot 2 UI"))yield break;
            yield return null;World.FocusPointForCapture("generator");OpenItemInteraction("generator");yield return null;
            if(!ModernizationNeed(D.S(Model.InteractionSnapshot(),"id")==generatorSession&&D.F(Model.InteractionSnapshot(),"tightening")==tightened,"loaded generator resumes the same completed steps/session"))yield break;
            drag=PhysicalInput("Wrench rotation input");for(int i=0;i<3;i++){yield return ModernizationWrenchStroke(drag,true);if(modernizationCaptureFailed)yield break;}
            if(!ModernizationNeed(D.F(Model.InteractionSnapshot(),"tightening")>=240,"six clockwise strokes and regrips complete the mounting"))yield break;
            for(int i=0;i<5;i++){if(!ModernizationNeed(PhysicalPress("Physical primer input"),"player-controlled primer stroke"))yield break;yield return null;}
            double pressure=D.F(Model.InteractionSnapshot(),"pressure");yield return new WaitForSecondsRealtime(.2f);
            if(!ModernizationNeed(D.F(Model.InteractionSnapshot(),"pressure")>0&&D.F(Model.InteractionSnapshot(),"pressure")<pressure,"pressure rises from input and decays without pumping"))yield break;
            ModernizationFrame(dir,"physical_generator");
            if(!ModernizationNeed(PhysicalPress("Physical starter input")&&FirstDaysSystem.PowerOn(Model.State),"real start control commits power restoration"))yield break;
            yield return null;
            if(!ModernizationNeed(CoreData.Now(Model.State)==before+5,"first start applies its five-minute operation once"))yield break;
            if(!ModernizationNeed(ModernizationRepeatCommit(generatorSession),"replayed generator completion has no second time/resource charge"))yield break;

            // Ordinary maintenance retains the existing repair price, after a real manual sequence.
            ReturnToCorridor();World.FocusPointForCapture("generator");OpenItemInteraction("generator");yield return null;
            string maintenanceSession=D.S(Model.InteractionSnapshot(),"id"),fault=D.S(Model.InteractionSnapshot(),"fault");int repairBefore=CoreData.Now(Model.State),duration=Model.ActionDuration("repair");double materialBefore=D.F(CoreData.M(Model.State,"resources"),"materials"),fuelBefore=D.F(CoreData.M(Model.State,"resources"),"fuel");
            string diagnosis=fault=="fastening"?"Проверить крепление":fault=="fuel"?"Проверить подачу топлива":"Проверить перегрузку";
            if(!ModernizationNeed(CaptureClick(CaptureButton("Choice: "+diagnosis)?.gameObject),"maintenance diagnosis"))yield break;yield return null;
            if(!ModernizationNeed(PhysicalBreakerPull(),"maintenance downward breaker"))yield break;yield return null;
            if(fault=="fastening")
            {
                drag=PhysicalInput("Wrench rotation input");for(int i=0;i<6;i++){yield return ModernizationWrenchStroke(drag,true);if(modernizationCaptureFailed)yield break;}
            }
            else if(!ModernizationNeed(fault=="fuel"?PhysicalPress("Physical fuel valve input"):CaptureClick(CaptureButton("Choice: Оставить линию: коридор")?.gameObject),"fault-specific physical maintenance"))yield break;
            for(int i=0;i<5;i++){if(!ModernizationNeed(PhysicalPress("Physical primer input"),"maintenance primer"))yield break;yield return null;}
            if(!ModernizationNeed(PhysicalPress("Physical starter input"),"ordinary maintenance start"))yield break;yield return null;
            if(!ModernizationNeed(CoreData.Now(Model.State)==repairBefore+duration&&Math.Abs(D.F(CoreData.M(Model.State,"resources"),"materials")-(materialBefore-2))<.0001&&D.F(CoreData.M(Model.State,"resources"),"fuel")<=fuelBefore-1,"ordinary repair retains two materials, one fuel plus elapsed-time consumption, and existing duration"))yield break;
            if(!ModernizationNeed(ModernizationRepeatCommit(maintenanceSession),"ordinary repair completion is charged once"))yield break;

            ReturnToCorridor();World.FocusPointForCapture("radio");SelectObject("radio");yield return new WaitForSecondsRealtime(.2f);
            if(!ModernizationNeed(CaptureClick(CaptureButton("Choice: Настроить частоту")?.gameObject),"radio opened through real object UI"))yield break;yield return null;
            var radio=PhysicalInput("House radio physical dial input");float frequency=(float)D.F(Model.InteractionSnapshot(),"frequency");before=CoreData.Now(Model.State);string radioSession=D.S(Model.InteractionSnapshot(),"id");
            if(!ModernizationNeed(PhysicalRadioTune(frequency)&&Math.Abs(D.F(Model.InteractionSnapshot(),"tuning")-frequency)<.002,"radio dial pointer reaches the saved working frequency"))yield break;
            yield return new WaitForSecondsRealtime(.1f);
            if(!ModernizationNeed(D.F(Model.InteractionSnapshot(),"stability")>0&&D.F(Model.InteractionSnapshot(),"stability")<1&&CoreData.Now(Model.State)==before,"actual signal hold progresses without spending game minutes"))yield break;
            ModernizationFrame(dir,"radio");float radioDeadline=Time.realtimeSinceStartup+12;
            yield return PhysicalRadioTracking();
            if(!ModernizationNeed(D.S(Model.InteractionSnapshot(),"status")=="ready"&&D.F(Model.InteractionSnapshot(),"stability")==1,"drifting signal stabilized by physical tracking"))yield break;
            if(!ModernizationNeed(CaptureClick(CaptureButton("Equipment finish")?.gameObject),"radio commits through the actual finish button"))yield break;yield return null;
            if(!ModernizationNeed(CoreData.Now(Model.State)==before+Model.ActionDuration("radio")&&ModernizationRepeatCommit(radioSession),"radio commit has its single legacy cost"))yield break;

            ReturnToCorridor();int arrivalGuard=0;
            while(D.S(Model.State,"visitor")==""&&arrivalGuard++<30){var wait=Model.Perform("wait",Payload("minutes",60));if(!ModernizationNeed(wait.Ok,"campaign time advances toward the authored first visitor"+(wait.Ok?"":": "+wait.Message+" · "+D.S(CoreData.M(Model.State,"pending_event"),"id"))))yield break;}
            if(!ModernizationNeed(D.S(Model.State,"visitor")=="lev","first visitor arrives from the campaign schedule"))yield break;
            Refresh();SelectObject("door");yield return new WaitForSecondsRealtime(.5f);
            if(!ModernizationNeed(activePortrait!=null&&activePortrait.ArtworkPath==CharacterArtwork.DoorPath("lev")&&exteriorScene.Artwork.sprite.texture==Resources.Load<Texture2D>(CharacterArtwork.DoorPath("lev"))&&exteriorScene.Artwork.GetComponent<PeepholeLens>().IsActive,"first visitor preserves the original 2D door artwork and peephole optics"))yield break;
            yield return FinishFeedbackDialogue();
            ModernizationFrame(dir,"first_visitor");
            yield return ReachCapturedVisitorQuestion("route");
            if(!ModernizationNeed(CaptureClick(CaptureButton("Door question: route")?.gameObject),"first visitor route question is pointer reachable"))yield break;yield return new WaitForSecondsRealtime(.08f);yield return FinishFeedbackDialogue();
            if(!ModernizationNeed(D.S(Model.ExteriorSnapshot("door"),"last_answer").Length>0&&CaptureButton("Door question: route")==null,"visitor answer remains visible and the used question retires"))yield break;
            ModernizationFrame(dir,"first_visitor");
            if(!ModernizationNeed(CaptureClick(CaptureButton("Choice: Решить у порога")?.gameObject),"decision page is reachable after the answer"))yield break;yield return FinishFeedbackDialogue();
            if(!ModernizationNeed(CaptureClick(CaptureButton("Choice: Впустить")?.gameObject),"first visitor admitted through the actual decision control"))yield break;yield return new WaitForSecondsRealtime(.6f);
            int morningGuard=0;
            while(CoreData.Now(Model.State)<1860&&morningGuard++<25){var wait=Model.Perform("wait",Payload("minutes",Math.Min(60,1860-CoreData.Now(Model.State))));if(!ModernizationNeed(wait.Ok,"campaign reaches the first morning through ordinary wait actions"+(wait.Ok?"":": "+wait.Message+" · "+D.S(CoreData.M(Model.State,"pending_event"),"id"))))yield break;}
            if(!ModernizationNeed(D.B(CoreData.M(Model.State,"flags"),"first_morning_observed")&&D.S(CoreData.M(CoreData.M(Model.State,"modernization"),"world_changes"),"first_visitor_decision")=="admit","first-morning observation follows the saved admission decision"))yield break;
            Refresh();OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.3f);
            if(!ModernizationNeed(roomStage.GetComponentsInChildren<Transform>().Any(t=>t.name=="Morning consequence / additional place at table"&&t.gameObject.activeInHierarchy),"first morning shows the added table setting in the actual kitchen"))yield break;
            ModernizationFrame(dir,"first_morning");ReturnToCorridor();

            ReturnToCorridor();string replayState=Json.Stringify(Model.State);ReturnToMenu();yield return null;
            if(!ModernizationNeed(CaptureClick(MenuCaptureButton("Повторить вступление")),"replay opened through main menu"))yield break;yield return null;AdvanceCinematic();AdvanceCinematic();yield return null;
            if(!ModernizationNeed(CaptureClick(CaptureButton("Choice: Пропустить вступление")?.gameObject),"replayed prologue can be skipped"))yield break;yield return null;
            if(!ModernizationNeed(Json.Stringify(Model.State)==replayState,"replay does not reset or alter the campaign"))yield break;BeginGame();

            for(int slot=1;slot<=3;slot++){OpenSaveSlots(true);yield return null;if(!ModernizationNeed(CaptureClick(ModernizationSlotButton(slot,false)),"manual save-slot UI "+slot))yield break;}
            for(int i=0;i<3;i++)if(!ModernizationNeed(Model.AutoSave(),"rotating autosave "+(i+1)))yield break;
            OpenSaveSlots(false);yield return null;
            if(!ModernizationNeed(Model.SlotSnapshot(false).All(s=>D.B(D.Map(s),"exists"))&&Model.SlotSnapshot(true).All(s=>D.B(D.Map(s),"exists"))&&modalUI.GetComponentsInChildren<Button>().Count(b=>b.name.StartsWith("Choice: Слот ")||b.name.StartsWith("Choice: Авто "))==6,"three manual slots and three rotating autosaves are available in Player UI"))yield break;
            ModernizationFrame(dir,"save_slots");ReturnToCorridor();

            foreach(var resolution in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1440),new Vector2Int(2560,1080)})
            {
                Screen.SetResolution(resolution.x,resolution.y,FullScreenMode.Windowed);
                float resolutionDeadline=Time.realtimeSinceStartup+4;
                while((Screen.width!=resolution.x||Screen.height!=resolution.y)&&Time.realtimeSinceStartup<resolutionDeadline)yield return null;
                yield return new WaitForEndOfFrame();
                if(!ModernizationNeed(Screen.width==resolution.x&&Screen.height==resolution.y,"requested settings resolution "+resolution.x+"x"+resolution.y+", actual "+Screen.width+"x"+Screen.height))yield break;
                ReturnToMenu();yield return null;
                if(!ModernizationNeed(ModernizationKeyboardFocus(menuUI),"main menu responds to keyboard navigation"))yield break;
                ShowSettings("sound");yield return new WaitForSecondsRealtime(.2f);
                if(!ModernizationNeed(ModernizationKeyboardFocus(modalUI),"settings menu responds to keyboard navigation"))yield break;
                ModernizationFrame(dir,"settings_"+resolution.x+"x"+resolution.y);
                if(!ModernizationNeed(CaptureClick(MenuCaptureButton("Изображение")),"image settings pointer at "+resolution))yield break;yield return null;
                if(!ModernizationNeed(modalUI.GetComponentsInChildren<Slider>().Length==8&&modalUI.GetComponentsInChildren<Toggle>().Any(t=>t.name=="Setting: camera_retro"),"independent image effects and optional retro control"))yield break;
                ModernizationFrame(dir,"image_"+resolution.x+"x"+resolution.y);
                var grain=modalUI.GetComponentsInChildren<Slider>().Single(s=>s.name=="Volume slider: camera_grain");float grade=GamePreferences.Grade;
                if(!ModernizationNeed(ModernizationSliderPointer(grain,.12f)&&Math.Abs(GamePreferences.Grade-grade)<.001f,"actual grain slider leaves color grading independent"))yield break;
                if(resolution.x==1280)
                {
                    GamePreferences.Set("text_scale",1.4f);yield return null;ModernizationFrame(dir,"image_large_text_1280x720");
                    BeginGame();ShowPause();yield return null;if(!ModernizationNeed(ModernizationKeyboardFocus(modalUI),"large-text pause retains keyboard navigation"))yield break;
                    if(!ModernizationNeed(CaptureClick(MenuCaptureButton("Главное меню")),"last large-text pause actions remain pointer reachable after scrolling"))yield break;yield return null;
                    ShowPause();yield return null;ModernizationFrame(dir,"pause_large_text_1280x720");ReturnToMenu();GamePreferences.Set("text_scale",1);ShowSettings("image");yield return null;
                }
                if(!ModernizationNeed(CaptureClick(MenuCaptureButton("Вернуться в меню")),"settings return remains reachable at "+resolution))yield break;
            }
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(.8f);BeginGame();
            yield return BenchmarkModernization(dir);if(modernizationCaptureFailed)yield break;
            RestoreCapturePreferences();Debug.Log("MODERNIZATION_PLAYER_OK: real cinematic/transition safeguards, Vera kitchen and CC0 props, clockwise and reverse mounting input, saved partial operation, generator/radio single commits, 3+3 slots, keyboard menus and four display sizes; benchmark scope is manual render/readback without present");Application.Quit(0);
        }

        bool ModernizationNeed(bool condition,string message)
        {
            if(condition){Debug.Log("MODERNIZATION_PLAYER_CHECK: "+message);return true;}
            modernizationCaptureFailed=true;RestoreCapturePreferences();return CaptureCheck(false,message);
        }
        void ModernizationFrame(string dir,string name)
        {if(menuBackdrop!=null&&menuBackdrop.Eye.enabled)menuBackdrop.Eye.Render();Canvas.ForceUpdateCanvases();CaptureBasementFrame(Path.Combine(dir,name+".png"));}
        GameObject ModernizationSlotButton(int slot,bool automatic)
        {return modalUI.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name.StartsWith("Choice: "+(automatic?"Авто ":"Слот ")+slot+" ·",StringComparison.Ordinal))?.gameObject;}
        bool ModernizationRepeatCommit(string session)
        {int minutes=CoreData.Now(Model.State);string resources=Json.Stringify(CoreData.M(Model.State,"resources"));var result=Model.Perform("interaction_finish",Payload("session",session));return result.Ok&&minutes==CoreData.Now(Model.State)&&resources==Json.Stringify(CoreData.M(Model.State,"resources"));}
        IEnumerator ModernizationWrenchStroke(PhysicalEquipmentInput drag,bool clockwise)
        {
            if(drag==null){ModernizationNeed(D.F(Model.InteractionSnapshot(),"tightening")>=240,"rotation control retires only after fastening");yield break;}
            double before=D.F(Model.InteractionSnapshot(),"tightening");yield return PhysicalWrenchStroke(clockwise);
            ModernizationNeed(clockwise?D.F(Model.InteractionSnapshot(),"tightening")>before:D.F(Model.InteractionSnapshot(),"tightening")==before,"physical pointer stroke accepts clockwise rotation only");
        }
        bool ModernizationSliderPointer(Slider slider,float normalized)
        {
            if(slider==null)return false;var scroll=slider.GetComponentInParent<ScrollRect>();
            if(scroll!=null){Canvas.ForceUpdateCanvases();var relative=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.content,slider.transform);float excess=scroll.content.rect.height-scroll.viewport.rect.height;if(excess>0)scroll.verticalNormalizedPosition=Mathf.Clamp01(1-(-relative.center.y-scroll.viewport.rect.height*.5f)/excess);}
            Canvas.ForceUpdateCanvases();var rect=slider.handleRect.parent as RectTransform;
            var position=rect.TransformPoint(new Vector2(Mathf.Lerp(rect.rect.xMin,rect.rect.xMax,normalized),rect.rect.center.y));
            var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,position),button=PointerEventData.InputButton.Left};
            var hits=new List<RaycastResult>();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);if(hits.Count==0||!hits[0].gameObject.transform.IsChildOf(slider.transform)&&hits[0].gameObject!=slider.gameObject)return false;
            var destination=pointer.position;pointer.position=RectTransformUtility.WorldToScreenPoint(null,slider.handleRect.TransformPoint(slider.handleRect.rect.center));hits.Clear();UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer,hits);
            if(hits.Count==0||!hits[0].gameObject.transform.IsChildOf(slider.transform))return false;pointer.pointerPressRaycast=hits[0];pointer.pointerCurrentRaycast=hits[0];ExecuteEvents.Execute(slider.gameObject,pointer,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(slider.gameObject,pointer,ExecuteEvents.initializePotentialDrag);pointer.position=destination;ExecuteEvents.Execute(slider.gameObject,pointer,ExecuteEvents.dragHandler);ExecuteEvents.Execute(slider.gameObject,pointer,ExecuteEvents.pointerUpHandler);return Math.Abs(slider.normalizedValue-normalized)<.003f;
        }
        bool ModernizationKeyboardFocus(GameObject root)
        {
            Canvas.ForceUpdateCanvases();SelectMenuEntry();var events=UnityEngine.EventSystems.EventSystem.current;var first=events.currentSelectedGameObject;
            if(first==null||!first.activeInHierarchy||!first.transform.IsChildOf(root.transform))return false;
            ExecuteEvents.Execute(first,new AxisEventData(events){moveDir=MoveDirection.Down,moveVector=Vector2.down},ExecuteEvents.moveHandler);
            var next=events.currentSelectedGameObject;return next!=null&&next!=first&&next.activeInHierarchy&&next.transform.IsChildOf(root.transform)&&next.GetComponent<Selectable>().interactable;
        }
        float ModernizationBoltLuminance(PhysicalEquipmentInput drag)
        {
            var target=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);target.Create();var old=World.Eye.targetTexture;var previous=RenderTexture.active;var pixels=new Texture2D(32,32,TextureFormat.RGB24,false);
            try
            {
                World.Eye.targetTexture=target;World.Eye.Render();Vector2 center=drag.ScreenCenter();int x=Mathf.Clamp(Mathf.RoundToInt(center.x)-16,0,target.width-32),y=Mathf.Clamp(Mathf.RoundToInt(center.y)-16,0,target.height-32);
                RenderTexture.active=target;pixels.ReadPixels(new Rect(x,y,32,32),0,0,false);var colors=pixels.GetPixels();return colors.Average(c=>c.r*.2126f+c.g*.7152f+c.b*.0722f);
            }
            finally{World.Eye.targetTexture=old;RenderTexture.active=previous;target.Release();Destroy(target);Destroy(pixels);}
        }
        void WriteModernizationHardware(string dir)
        {
            File.WriteAllText(Path.Combine(dir,"hardware.json"),Json.Stringify(CoreData.Obj("captured_utc",DateTime.UtcNow.ToString("O"),"unity_version",Application.unityVersion,"player_version",Application.version,"os",SystemInfo.operatingSystem,"cpu",SystemInfo.processorType,"cpu_count",SystemInfo.processorCount,"system_memory_mb",SystemInfo.systemMemorySize,"gpu",SystemInfo.graphicsDeviceName,"gpu_vendor",SystemInfo.graphicsDeviceVendor,"graphics_api",SystemInfo.graphicsDeviceType.ToString(),"gpu_memory_mb",SystemInfo.graphicsMemorySize,"shader_level",SystemInfo.graphicsShaderLevel,"screen_width",Screen.width,"screen_height",Screen.height,"quality_level",QualitySettings.GetQualityLevel(),"vsync_count",QualitySettings.vSyncCount,"target_frame_rate",Application.targetFrameRate)));
        }

        IEnumerator BenchmarkModernization(string dir)
        {
            var original=D.Clone(Model.State);ReturnToCorridor();World.PlacePlayer(new Vector3(0,.06f,-3.1f),180);yield return new WaitForSecondsRealtime(.25f);
            yield return ModernizationRenderSamples("corridor",12);if(modernizationCaptureFailed)yield break;
            World.PlacePlayer(new Vector3(3.25f,BasementWorld.Floor+.03f,9.72f),17,5);yield return new WaitForSecondsRealtime(.25f);
            yield return ModernizationRenderSamples("basement",12);if(modernizationCaptureFailed)yield break;
            foreach(string id in new[]{"vera","lev","nina","mark","asya","tamara","pavel","ilya","grigory"})
            {var person=CoreData.Npc(Model.State,id);person["status"]="resident";person["location"]="bedroom";person["current_task"]="";person.Remove("room_slot");}
            RoomPlacementSystem.Normalize(Model.State,Model.Content);Refresh();OpenRoom("bedroom");yield return new WaitForSecondsRealtime(.4f);
            int bedroomCapacity=RoomPlacementSystem.Slots(Model.Content,"bedroom").Count;
            if(!ModernizationNeed(roomStage.GetComponentsInChildren<RoomResident>().Length==bedroomCapacity&&Model.Entities().Count(p=>D.S(p,"status")=="resident")==9,"benchmark renders a full bedroom at its real capacity within a nine-person group"))yield break;
            yield return ModernizationRenderSamples("bedroom_full_"+bedroomCapacity+"_residents",12);if(modernizationCaptureFailed)yield break;
            ReturnToCorridor();Model.State.Clear();foreach(var pair in original)Model.State[pair.Key]=pair.Value;Refresh();
            var setupTimes=new List<double>();var renderTimes=new List<double>();
            for(int i=0;i<8;i++)
            {
                ReturnToCorridor();var timer=Stopwatch.StartNew();OpenRoom(i%2==0?"kitchen":"bedroom");timer.Stop();setupTimes.Add(timer.Elapsed.TotalMilliseconds);yield return null;
                renderTimes.Add(ModernizationRenderTimed());yield return null;
            }
            modernizationMeasurements.Add(CoreData.Obj("scene","room_transitions","samples",renderTimes.Count,"manual_render_ms",ModernizationStatistics(renderTimes),"synchronous_room_setup_cpu_ms",ModernizationStatistics(setupTimes),"scope","Room construction/open call measured separately from manual camera rendering. Coroutine wait and present are excluded."));
            ReturnToCorridor();File.WriteAllText(Path.Combine(dir,"performance.json"),Json.Stringify(CoreData.Obj("captured_utc",DateTime.UtcNow.ToString("O"),"resolution",new List<object>{1920,1080},"scope","Windows Player explicit room camera.Render (when open), walking camera.Render, real UI camera.Render, canvas rebuild and synchronous 1x1 ReadPixels GPU flush. Allocations and target setup are outside the timed render section. Ordinary Update, frame pacing and swapchain present are excluded.","not_a_full_frame_benchmark",true,"stable_60_fps_verified",false,"warmup_samples_per_static_scene",3,"fixtures","Only the authored first Lev arrival remains enabled during acceptance; other timed crises are disabled. A nine-person group is staged for the crowd benchmark: six fill the bedroom at its real slot capacity and three occupy other rooms. Campaign state is restored afterwards.","scenes",modernizationMeasurements)));
        }
        IEnumerator ModernizationRenderSamples(string scene,int count)
        {
            var values=new List<double>();for(int i=0;i<count+3;i++){double measured=ModernizationRenderTimed();if(i>=3)values.Add(measured);yield return null;}
            modernizationMeasurements.Add(CoreData.Obj("scene",scene,"samples",count,"manual_render_ms",ModernizationStatistics(values)));
        }
        double ModernizationRenderTimed()
        {
            var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);target.Create();var pixel=new Texture2D(1,1,TextureFormat.RGB24,false);var oldTarget=World.Eye.targetTexture;var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;float oldDistance=canvas.planeDistance;var previous=RenderTexture.active;
            var layers=new Dictionary<GameObject,int>();var cameraObject=new GameObject("Manual benchmark UI camera");var ui=cameraObject.AddComponent<Camera>();ui.enabled=false;ui.transform.position=new Vector3(2000,2000,2000);ui.clearFlags=CameraClearFlags.Depth;ui.cullingMask=1<<5;ui.orthographic=true;ui.orthographicSize=5;ui.nearClipPlane=.1f;ui.farClipPlane=10;ui.targetTexture=target;
            try
            {
                foreach(var transform in canvasRoot.GetComponentsInChildren<Transform>(true)){layers[transform.gameObject]=transform.gameObject.layer;transform.gameObject.layer=5;}
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=ui;canvas.planeDistance=1;World.Eye.targetTexture=target;
                var timer=Stopwatch.StartNew();roomStage?.Eye.Render();World.Eye.Render();Canvas.ForceUpdateCanvases();ui.Render();RenderTexture.active=target;pixel.ReadPixels(new Rect(960,540,1,1),0,0,false);timer.Stop();return timer.Elapsed.TotalMilliseconds;
            }
            finally
            {canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;canvas.planeDistance=oldDistance;foreach(var pair in layers)if(pair.Key!=null)pair.Key.layer=pair.Value;Canvas.ForceUpdateCanvases();World.Eye.targetTexture=oldTarget;RenderTexture.active=previous;ui.targetTexture=null;target.Release();Destroy(target);Destroy(pixel);Destroy(cameraObject);}
        }
        static Dictionary<string,object> ModernizationStatistics(List<double> values)
        {var sorted=values.OrderBy(v=>v).ToArray();return CoreData.Obj("p50",sorted[(int)Math.Ceiling((sorted.Length-1)*.50)],"p95",sorted[(int)Math.Ceiling((sorted.Length-1)*.95)],"min",sorted.First(),"max",sorted.Last());}
    }
}
