using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        sealed class TesterFeedbackDraft
        {
            public Dictionary<string,object> Report;
            public byte[] Screenshot;
            public string Directory;
        }
        TesterFeedbackDraft testerFeedbackDraft;
        GameObject testerFeedbackUI;
        sealed class FeedbackCanvasState
        {
            public CanvasGroup Group;public float Alpha;public bool Interactable,Raycasts,Added;
        }
        readonly List<FeedbackCanvasState> testerFeedbackCanvas=new List<FeedbackCanvasState>();
        readonly List<MonoBehaviour> testerFeedbackBehaviours=new List<MonoBehaviour>();
        readonly Dictionary<Animator,float> testerFeedbackAnimators=new Dictionary<Animator,float>();
        sealed class FeedbackScrollState
        {public ScrollRect Scroll;public Vector2 Position,Velocity;}
        readonly List<FeedbackScrollState> testerFeedbackScrolls=new List<FeedbackScrollState>();
        float testerFeedbackStarted,testerFeedbackElapsed,testerFeedbackTimeScale;
        bool testerFeedbackAudioPaused,testerFeedbackViewEnabled,testerFeedbackMovement;
        CursorLockMode testerFeedbackCursorLock;bool testerFeedbackCursorVisible;
        GameObject testerFeedbackSelection;
        Texture2D testerFeedbackPreview;
        Text testerFeedbackStatus;
        InputField testerFeedbackComment;
        TesterFeedbackRegion testerFeedbackRegion;
        Button testerFeedbackCopy;
        public string TesterLastFeedbackPath { get; private set; } = "";
        public bool TesterFeedbackActive => testerFeedbackDraft!=null;
        public float TesterPresentationTime => Time.unscaledTime-testerFeedbackElapsed-(TesterFeedbackActive?Time.unscaledTime-testerFeedbackStarted:0);

        string TesterFeedbackDirectory()
        {
            string[] args=Environment.GetCommandLineArgs();int capture=Array.IndexOf(args,"-captureDir");
            if(capture>=0&&capture<args.Length-1)return Path.GetFullPath(Path.Combine(args[capture+1],"Feedback"));
#if UNITY_EDITOR
            if(!Application.isPlaying)
            {
                // Start already gives editor smoke a unique, isolated tester save profile.
                var field=typeof(GameModel).GetField("saveDirectory",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                string profile=Convert.ToString(field.GetValue(Model));
                return Path.GetFullPath(Path.Combine(profile,"Feedback"));
            }
#endif
            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath),"Feedback"));
        }

        public void OpenTesterFeedback()
        {
            if(!TesterMode||Model==null||TesterFeedbackActive)return;
            TesterLastFeedbackPath="";
            var texts=canvasRoot.GetComponentsInChildren<Text>().Where(t=>t.gameObject.activeInHierarchy&&!string.IsNullOrWhiteSpace(t.text)).Select(t=>(object)t.text).Distinct().ToList();
            var state=AfterTheKnock.D.Clone(Model.State);
            string fullDialogue=typingLine!=null?dialogueSource??"":"";
            var context=AfterTheKnock.C.Obj("focus_id",FocusId,"modal_kind",modalKind,"tester_category",testerLastCategory,"tester_id",testerLastId,
                "menu_category",testerCategory,"selected_text_id",testerSelectedTextId,"selected_dialogue_scene",testerSelectedDialogueScene,
                "dialogue_speaker",typingLine!=null?dialogueSpeaker:"","dialogue_source",fullDialogue,"current_dialogue",CurrentDialogueText,
                "room",currentRoomId,"camera_position",AfterTheKnock.C.Obj("x",World.Eye.transform.position.x,"y",World.Eye.transform.position.y,"z",World.Eye.transform.position.z));
            string directory=TesterFeedbackDirectory();Directory.CreateDirectory(directory);
            string temporary=Path.Combine(directory,".draft-"+Guid.NewGuid().ToString("N")+".png");
            byte[] screenshot;
            // Capture the live scene without closing or rebuilding its controls.
            // Screenshot encoding blocks the main thread while the audio thread runs.
            // Freeze audio before capture and retain its original state for resume.
            bool audioWasPaused=AudioListener.pause;
            AudioListener.pause=true;
            try{Canvas.ForceUpdateCanvases();CaptureBasementFrame(temporary);screenshot=File.ReadAllBytes(temporary);}
            catch{AudioListener.pause=audioWasPaused;throw;}
            finally{if(File.Exists(temporary))File.Delete(temporary);}
            testerFeedbackStarted=Time.unscaledTime;
            testerFeedbackDraft=new TesterFeedbackDraft{Directory=directory,Screenshot=screenshot,Report=AfterTheKnock.C.Obj(
                "schema",1,"utc_time",DateTime.UtcNow.ToString("O",CultureInfo.InvariantCulture),"build_version",Application.version,"unity_version",Application.unityVersion,
                "selected_id",testerSelectedTextId.Length>0?testerSelectedTextId:testerLastId,"context",context,"state_snapshot",state,
                "visible_texts",texts,"full_dialogue_text",fullDialogue,"screen",AfterTheKnock.C.Obj("width",Screen.width,"height",Screen.height))};
            PauseTesterFeedback(audioWasPaused);
            testerFeedbackUI=Layer("Tester feedback",1);
            testerFeedbackUI.GetComponent<Image>().color=new Color(.018f,.024f,.026f,.98f);
            var controller=testerFeedbackUI.AddComponent<TesterFeedbackController>();controller.Close=CloseTesterFeedback;controller.Catalog=()=>FinishTesterFeedback(true);
            At("Замечание к проверке",testerFeedbackUI.transform,42,25,1030,56,32,paper,displayFont);
            At("Выделите место на снимке мышью и опишите, что нужно исправить.",testerFeedbackUI.transform,44,84,1160,34,19,sage);
            var frame=Node("Tester feedback image area",testerFeedbackUI.transform);frame.anchorMin=new Vector2(.03f,.20f);frame.anchorMax=new Vector2(.68f,.85f);frame.offsetMin=frame.offsetMax=Vector2.zero;
            var imageNode=Node("Tester feedback screenshot",frame);Fill(imageNode);
            var image=imageNode.gameObject.AddComponent<RawImage>();image.color=Color.white;image.raycastTarget=true;
            testerFeedbackPreview=new Texture2D(2,2,TextureFormat.RGB24,false);ImageConversion.LoadImage(testerFeedbackPreview,screenshot);image.texture=testerFeedbackPreview;
            var ownedPreview=testerFeedbackPreview;controller.Released=()=>{if(testerFeedbackPreview==ownedPreview)ReleaseTesterFeedbackPreview();};
            var fit=imageNode.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=(float)testerFeedbackPreview.width/testerFeedbackPreview.height;
            testerFeedbackRegion=imageNode.gameObject.AddComponent<TesterFeedbackRegion>();testerFeedbackRegion.Configure();
            var form=Node("Tester feedback form",testerFeedbackUI.transform);form.anchorMin=new Vector2(.71f,.16f);form.anchorMax=new Vector2(.97f,.85f);form.offsetMin=form.offsetMax=Vector2.zero;Vertical(form,8);
            Small(form,"ПРОВЕРКА: "+TesterCaption(testerLastId.Length>0?testerLastId:"каталог"),15,warm);
            Small(form,"Ваше замечание",20,paper);
            var fieldNode=Node("Tester feedback comment",form);fieldNode.gameObject.AddComponent<LayoutElement>().preferredHeight=180;
            fieldNode.gameObject.AddComponent<Image>().color=new Color(.085f,.10f,.10f,1);fieldNode.gameObject.AddComponent<RectMask2D>();
            testerFeedbackComment=fieldNode.gameObject.AddComponent<InputField>();testerFeedbackComment.lineType=InputField.LineType.MultiLineNewline;testerFeedbackComment.characterLimit=6000;
            var line=Text("",fieldNode,18,paper,bodyFont);Fill(line.rectTransform,12,10,12,10);testerFeedbackComment.textComponent=line;
            var placeholder=Text("Короткий комментарий — по желанию",fieldNode,18,sage,bodyFont);Fill(placeholder.rectTransform,12,10,12,10);testerFeedbackComment.placeholder=placeholder;
            testerFeedbackComment.customCaretColor=true;testerFeedbackComment.caretColor=paper;testerFeedbackComment.selectionColor=new Color(.75f,.65f,.4f,.35f);
            testerFeedbackStatus=Small(form,"Снимок и контекст уже готовы. Без выделения сохраняется весь экран.",15,sage);testerFeedbackStatus.name="Tester feedback save status";
            Choice(form,"Сохранить и продолжить",SaveTesterFeedbackFromUI,true,20);
            Choice(form,"Открыть папку",()=>Application.OpenURL(new Uri(TesterLastFeedbackPath.Length>0?Path.GetDirectoryName(TesterLastFeedbackPath):directory).AbsoluteUri),false,18);
            testerFeedbackCopy=Choice(form,"Скопировать для чата",()=>{GUIUtility.systemCopyBuffer="Исправь замечание из отчёта: "+TesterLastFeedbackPath;testerFeedbackStatus.text="Путь с просьбой исправить скопирован. Вставьте его в чат.";},false,18);
            testerFeedbackCopy.interactable=TesterLastFeedbackPath.Length>0;
            Choice(form,"Продолжить без сохранения",CloseTesterFeedback,false,18);
            var warning=At("Проверка на паузе. После сохранения вы продолжите с этого же места. Просьба исправить замечание скопируется для вставки в чат.",testerFeedbackUI.transform,44,745,925,70,17,warm);warning.name="Tester feedback resume notice";
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            Canvas.ForceUpdateCanvases();
        }

        void SaveTesterFeedbackFromUI()
        {
            try
            {
                string path=SaveTesterFeedback(testerFeedbackComment.text,testerFeedbackRegion.NormalizedRect);
                GUIUtility.systemCopyBuffer="Исправь замечание из отчёта: "+path;
                Debug.Log("TESTER_FEEDBACK_SAVED: "+path);
                CloseTesterFeedback();
                Notice("Замечание сохранено. Просьба исправить скопирована — вставьте её в чат.");
            }
            catch(Exception error){testerFeedbackStatus.text="Не удалось сохранить: "+error.Message;Debug.LogException(error);}
        }

        public string SaveTesterFeedback(string comment,Rect normalizedArea)
        {
            if(testerFeedbackDraft==null)throw new InvalidOperationException("Сначала откройте окно замечания, чтобы сохранить исходный снимок и контекст.");
            var area=ClampFeedbackArea(normalizedArea);
            if(string.IsNullOrWhiteSpace(comment))comment=area==new Rect(0,0,1,1)?"Замечание к текущей сцене":"Замечание к выделенной области";
            string directory=Path.Combine(testerFeedbackDraft.Directory,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture)+"-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);
            string screenshotPath=Path.Combine(directory,"screenshot.png"),annotatedPath=Path.Combine(directory,"annotated.png"),reportPath=Path.Combine(directory,"report.json");
            File.WriteAllBytes(screenshotPath,testerFeedbackDraft.Screenshot);
            var pixels=new Texture2D(2,2,TextureFormat.RGB24,false);
            try
            {
                if(!ImageConversion.LoadImage(pixels,testerFeedbackDraft.Screenshot))throw new IOException("Исходный снимок не удалось прочитать.");
                int left=Mathf.Clamp(Mathf.FloorToInt(area.xMin*pixels.width),0,pixels.width-1),right=Mathf.Clamp(Mathf.CeilToInt(area.xMax*pixels.width)-1,left,pixels.width-1);
                int bottom=Mathf.Clamp(Mathf.FloorToInt(area.yMin*pixels.height),0,pixels.height-1),top=Mathf.Clamp(Mathf.CeilToInt(area.yMax*pixels.height)-1,bottom,pixels.height-1);
                int thickness=Mathf.Max(4,Mathf.RoundToInt(Mathf.Min(pixels.width,pixels.height)/180f));
                for(int edge=0;edge<thickness;edge++)
                {
                    if(bottom+edge<=top)FeedbackRedStrip(pixels,left,bottom+edge,right-left+1,1);
                    if(top-edge>=bottom)FeedbackRedStrip(pixels,left,top-edge,right-left+1,1);
                    if(left+edge<=right)FeedbackRedStrip(pixels,left+edge,bottom,1,top-bottom+1);
                    if(right-edge>=left)FeedbackRedStrip(pixels,right-edge,bottom,1,top-bottom+1);
                }
                pixels.Apply();File.WriteAllBytes(annotatedPath,pixels.EncodeToPNG());
            }
            finally{if(Application.isPlaying)Destroy(pixels);else DestroyImmediate(pixels);}
            var report=AfterTheKnock.D.Clone(testerFeedbackDraft.Report);
            report["comment"]=comment??"";report["normalized_rect"]=AfterTheKnock.C.Obj("x",area.x,"y",area.y,"width",area.width,"height",area.height,"origin","bottom_left");
            report["saved_at_utc"]=DateTime.UtcNow.ToString("O",CultureInfo.InvariantCulture);report["screenshot_path"]=screenshotPath;report["annotated_path"]=annotatedPath;
            File.WriteAllText(reportPath,Json.Stringify(report),new UTF8Encoding(false));
            var context=Map(Get(report,"context"));
            string readable="ЗАМЕЧАНИЕ К ТЕСТИРОВЩИКУ\r\nВремя кадра (UTC): "+Str(report,"utc_time")+"\r\nСборка: "+Str(report,"build_version")+
                "\r\nПроверка: "+Str(context,"tester_category")+" / "+Str(context,"tester_id")+"\r\nМесто: "+Str(context,"focus_id")+"\r\nИсходное окно: "+Str(context,"modal_kind")+
                "\r\nВыбранный текст: "+Str(context,"selected_text_id")+"\r\nДиалог: "+Str(context,"selected_dialogue_scene")+
                "\r\nОбласть: x="+area.x.ToString("F4",CultureInfo.InvariantCulture)+" y="+area.y.ToString("F4",CultureInfo.InvariantCulture)+" width="+area.width.ToString("F4",CultureInfo.InvariantCulture)+" height="+area.height.ToString("F4",CultureInfo.InvariantCulture)+" (начало внизу слева)"+
                "\r\n\r\n"+(comment??"")+"\r\n\r\nСнимок: "+screenshotPath+"\r\nС выделением: "+annotatedPath+"\r\nОтчёт и полный снимок состояния: "+reportPath+
                "\r\n\r\nДля чата: Исправь замечание из отчёта: "+reportPath+"\r\n";
            File.WriteAllText(Path.Combine(directory,"report.txt"),readable,new UTF8Encoding(false));
            TesterLastFeedbackPath=reportPath;return reportPath;
        }

        static Rect ClampFeedbackArea(Rect value)
        {
            if(float.IsNaN(value.x)||float.IsNaN(value.y)||float.IsNaN(value.width)||float.IsNaN(value.height)||float.IsInfinity(value.x)||float.IsInfinity(value.y)||float.IsInfinity(value.width)||float.IsInfinity(value.height))return new Rect(0,0,1,1);
            float left=Mathf.Clamp01(Mathf.Min(value.x,value.x+value.width)),right=Mathf.Clamp01(Mathf.Max(value.x,value.x+value.width));
            float bottom=Mathf.Clamp01(Mathf.Min(value.y,value.y+value.height)),top=Mathf.Clamp01(Mathf.Max(value.y,value.y+value.height));
            return right-left<.002f||top-bottom<.002f?new Rect(0,0,1,1):Rect.MinMaxRect(left,bottom,right,top);
        }
        static void FeedbackRedStrip(Texture2D pixels,int x,int y,int width,int height)
        {var colors=new Color[width*height];for(int i=0;i<colors.Length;i++)colors[i]=Color.red;pixels.SetPixels(x,y,width,height,colors);}
        void CloseTesterFeedback(){FinishTesterFeedback(false);}
        void FinishTesterFeedback(bool catalog)
        {
            if(!TesterFeedbackActive)return;
            Kill(testerFeedbackUI);testerFeedbackUI=null;ReleaseTesterFeedbackPreview();
            ResumeTesterFeedback();
            if(catalog)OpenTesterMenu();
        }
        void PauseTesterFeedback(bool audioWasPaused)
        {
            testerFeedbackTimeScale=Time.timeScale;testerFeedbackAudioPaused=audioWasPaused;
            testerFeedbackViewEnabled=enabled;testerFeedbackMovement=MovementEnabled;
            testerFeedbackCursorLock=Cursor.lockState;testerFeedbackCursorVisible=Cursor.visible;
            testerFeedbackSelection=UnityEngine.EventSystems.EventSystem.current!=null?UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject:null;
            // Preserve the live hierarchy, scroll positions, dialogue pages, drags,
            // camera and coroutine iterators. Only the sibling note layer receives input.
            foreach(Transform child in canvasRoot)
            {
                var group=child.GetComponent<CanvasGroup>();bool added=group==null;
                if(added)group=child.gameObject.AddComponent<CanvasGroup>();
                testerFeedbackCanvas.Add(new FeedbackCanvasState{Group=group,Alpha=group.alpha,Interactable=group.interactable,Raycasts=group.blocksRaycasts,Added=added});
                group.alpha=0;group.interactable=false;group.blocksRaycasts=false;
            }
            foreach(var behaviour in GetComponentsInChildren<MonoBehaviour>())
            {
                if(!behaviour.enabled||behaviour==this||behaviour is HorrorCameraEffect||behaviour.GetType().Namespace!=typeof(ShelterView).Namespace)continue;
                testerFeedbackBehaviours.Add(behaviour);behaviour.enabled=false;
            }
            foreach(var animator in GetComponentsInChildren<Animator>())
            {testerFeedbackAnimators[animator]=animator.speed;animator.speed=0;}
            foreach(var scroll in canvasRoot.GetComponentsInChildren<ScrollRect>())if(scroll.enabled&&scroll.content!=null)
            {
                testerFeedbackScrolls.Add(new FeedbackScrollState{Scroll=scroll,Position=scroll.content.anchoredPosition,Velocity=scroll.velocity});
                scroll.enabled=false;
            }
            enabled=false;MovementEnabled=false;Time.timeScale=0;AudioListener.pause=true;
            if(UnityEngine.EventSystems.EventSystem.current!=null)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        }
        void ResumeTesterFeedback()
        {
            float pauseDuration=Time.unscaledTime-testerFeedbackStarted;
            // Restore groups before controls, while the pause flag still protects
            // OnDisable cleanup. Leave modalUI and all presentation fields untouched.
            foreach(var entry in testerFeedbackCanvas)if(entry.Group!=null)
            {
                entry.Group.alpha=entry.Alpha;entry.Group.interactable=entry.Interactable;entry.Group.blocksRaycasts=entry.Raycasts;
                if(entry.Added)Kill(entry.Group);
            }
            testerFeedbackCanvas.Clear();
            foreach(var behaviour in testerFeedbackBehaviours)if(behaviour!=null)
            {
                if(behaviour is ItemHoldInput hold)hold.ResumeTesterInput();
                if(behaviour is ItemRotationInput rotation)rotation.ResumeTesterInput();
                if(behaviour is PrologueDoorInput prologueDoor)prologueDoor.ResumeTesterInput();
                if(behaviour is PhysicalEquipmentInput physical)physical.ResumeTesterInput();
                if(behaviour is ToolboxPartInput toolbox)toolbox.ResumeTesterInput();
                if(behaviour is MainBreakerPartInput breaker)breaker.ResumeTesterInput();
                if(behaviour is CisternPartInput cistern)cistern.ResumeTesterInput();
                if(behaviour is FuelPartInput fuel)fuel.ResumeTesterInput();
                if(behaviour is MapPartInput mapInput)mapInput.ResumeTesterInput();
                if(behaviour is RecordPartInput recordInput)recordInput.ResumeTesterInput();
                if(behaviour is FuelTransferInput transferInput)transferInput.ResumeTesterInput();
                if(behaviour is StoryHatchInput hatchInput)hatchInput.ResumeTesterInput();
                if(behaviour is DoorBoltInput boltInput)boltInput.ResumeTesterInput();
                if(behaviour is StoryPumpInput pumpInput)pumpInput.ResumeTesterInput();
                if(behaviour is PhysicalControlCue cue)cue.ResumeTesterInput();
                if(behaviour is RationCrateInput rationInput)rationInput.ResumeTesterInput();
                if(behaviour is AlarmClockInput alarmInput)alarmInput.ResumeTesterInput();
                if(behaviour is MedicineCabinetInput medicineInput)medicineInput.ResumeTesterInput();
                behaviour.enabled=true;
            }
            testerFeedbackBehaviours.Clear();
            foreach(var entry in testerFeedbackAnimators)if(entry.Key!=null)entry.Key.speed=entry.Value;
            testerFeedbackAnimators.Clear();
            foreach(var entry in testerFeedbackScrolls)if(entry.Scroll!=null)
            {entry.Scroll.enabled=true;entry.Scroll.content.anchoredPosition=entry.Position;entry.Scroll.velocity=entry.Velocity;}
            testerFeedbackScrolls.Clear();
            Time.timeScale=testerFeedbackTimeScale;AudioListener.pause=testerFeedbackAudioPaused;
            enabled=testerFeedbackViewEnabled;MovementEnabled=testerFeedbackMovement;
            testerFeedbackElapsed+=pauseDuration;testerFeedbackDraft=null;
            if(UnityEngine.EventSystems.EventSystem.current!=null)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(testerFeedbackSelection);
            Cursor.lockState=testerFeedbackCursorLock;Cursor.visible=testerFeedbackCursorVisible;
        }
        void ReleaseTesterFeedbackPause()
        {if(TesterFeedbackActive){Time.timeScale=testerFeedbackTimeScale;AudioListener.pause=testerFeedbackAudioPaused;testerFeedbackDraft=null;}}
        void ReleaseTesterFeedbackPreview()
        {
            if(testerFeedbackPreview==null)return;var texture=testerFeedbackPreview;testerFeedbackPreview=null;
            if(Application.isPlaying)Destroy(texture);else DestroyImmediate(texture);
        }

        public sealed class TesterFeedbackController : MonoBehaviour
        {
            public Action Close,Catalog,Released;
            void Update(){if(Input.GetKeyDown(KeyCode.F1))Catalog?.Invoke();else if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.F2))Close?.Invoke();}
            void OnDestroy(){Released?.Invoke();}
        }
        public sealed class TesterFeedbackRegion : MonoBehaviour,IPointerDownHandler,IBeginDragHandler,IDragHandler,IPointerUpHandler
        {
            public Rect NormalizedRect { get; private set; } = new Rect(0,0,1,1);
            RectTransform outline;Vector2 origin;bool dragging;
            public void Configure()
            {
                outline=new GameObject("Tester feedback selected area",typeof(RectTransform)).GetComponent<RectTransform>();outline.SetParent(transform,false);
                foreach(string side in new[]{"bottom","top","left","right"})
                {
                    var edge=new GameObject("Selection "+side,typeof(RectTransform),typeof(Image)).GetComponent<Image>();edge.transform.SetParent(outline,false);edge.color=Color.red;edge.raycastTarget=false;
                    var rect=edge.rectTransform;
                    if(side=="bottom"||side=="top"){float y=side=="top"?1:0;rect.anchorMin=new Vector2(0,y);rect.anchorMax=new Vector2(1,y);rect.pivot=new Vector2(.5f,y);rect.sizeDelta=new Vector2(0,4);rect.anchoredPosition=Vector2.zero;}
                    else{float x=side=="right"?1:0;rect.anchorMin=new Vector2(x,0);rect.anchorMax=new Vector2(x,1);rect.pivot=new Vector2(x,.5f);rect.sizeDelta=new Vector2(4,0);rect.anchoredPosition=Vector2.zero;}
                }
                outline.gameObject.SetActive(false);
            }
            Vector2 Point(PointerEventData data)
            {
                var target=(RectTransform)transform;Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(target,data.position,data.pressEventCamera,out local);
                return new Vector2(Mathf.Clamp01((local.x-target.rect.xMin)/target.rect.width),Mathf.Clamp01((local.y-target.rect.yMin)/target.rect.height));
            }
            void Select(Vector2 end)
            {
                NormalizedRect=Rect.MinMaxRect(Mathf.Min(origin.x,end.x),Mathf.Min(origin.y,end.y),Mathf.Max(origin.x,end.x),Mathf.Max(origin.y,end.y));
                outline.anchorMin=NormalizedRect.min;outline.anchorMax=NormalizedRect.max;outline.offsetMin=outline.offsetMax=Vector2.zero;outline.gameObject.SetActive(true);
            }
            public void OnPointerDown(PointerEventData data){if(data.button!=PointerEventData.InputButton.Left)return;origin=Point(data);dragging=true;Select(origin);}
            public void OnBeginDrag(PointerEventData data){}
            public void OnDrag(PointerEventData data){if(dragging)Select(Point(data));}
            public void OnPointerUp(PointerEventData data){if(!dragging)return;Select(Point(data));dragging=false;if(NormalizedRect.width<.002f||NormalizedRect.height<.002f){NormalizedRect=new Rect(0,0,1,1);outline.gameObject.SetActive(false);}}
        }
    }
}
