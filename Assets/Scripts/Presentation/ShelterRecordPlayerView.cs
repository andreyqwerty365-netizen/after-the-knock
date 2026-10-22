using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        RecordPlayerMechanism recordPlayer, activeRecordPlayer; Text recordHint,recordStoryGuide,recordStoryTitle; bool recordClosing;
        string recordStoryProblem="";
        string RecordSourceFeedback(string message)=>message.Contains("снимите установленную пластинку")?"Поднимите иглу, верните тонарм, выключите мотор. Уберите пластинку в конверт.":message;
        Button recordHostConfirm,recordRest,recordSourceHost,recordSourceMusic;
        void SyncRecordPlayer()
        {
            if (World == null || Model == null) return;
            if (recordPlayer == null) { recordPlayer = RecordPlayerMechanism.Create(World.transform, this); var point = recordPlayer.gameObject.AddComponent<ShelterPoint>(); point.Id = "music"; point.VisualRoot = recordPlayer.transform; World.Points["music"] = point; }
            recordPlayer.Apply(Model.RecordPlayerSnapshot()); recordPlayer.SetAudioGain(atmosphere == null ? .8f : atmosphere.MasterVolume, atmosphere == null ? .42f : atmosphere.MusicVolume);
            atmosphere?.SetRecordMusicActive(Bool(Model.RecordPlayerSnapshot(), "playing"));
        }
        void OpenRecordPlayer(string purpose="")
        {
            var result = Model.Perform("record_player_enable"); if (!result.Ok) { Notice(result.Message, warm); return; }
            string beginProblem="";
            if(StoryRecordPlayerSystem.Enabled(Model.State))
            {
                if(purpose=="")purpose="music";
                result=Model.Perform("story_record_begin",AfterTheKnock.C.Obj("source","record_player","purpose",purpose));
                if(!result.Ok)beginProblem=result.Message;
            }
            CloseModal(false); SyncRecordPlayer(); activeRecordPlayer = recordPlayer; activeRecordPlayer.InspectionLight.enabled = true;
            FocusId = "music"; modalKind = "record_player"; modalUI = Layer("Physical record player", .025f);
            itemEyePosition = World.Eye.transform.position; itemEyeRotation = World.Eye.transform.rotation; itemEyeFov = World.Eye.fieldOfView; itemCameraActive = true;
            HideRoomForItemInspection();
            World.Eye.transform.position = recordPlayer.transform.TransformPoint(new Vector3(-.12f, .60f, -.85f)); World.Eye.transform.LookAt(recordPlayer.transform.TransformPoint(new Vector3(.28f, .17f, 0))); World.Eye.fieldOfView = 50;
            foreach (string part in new[] { "platter", "tray", "disc", "power", "volume", "arm", "needle" })
            {
                var target = activeRecordPlayer.Part(part); var image = Image("Record input: " + part, modalUI.transform); image.color = Color.clear; image.raycastTarget = true; image.canvasRenderer.cullTransparentMesh = false;
                var input = image.gameObject.AddComponent<RecordPartInput>(); input.Mechanism = activeRecordPlayer; input.Target = target; input.HitShape = RecordPlayerMechanism.ControlShape(target); input.Eye = World.Eye; input.Part = part;
                input.Read = () => Float(Model.RecordPlayerSnapshot(), part); input.Begin = () => RecordBegin(part); input.Commit = value => MoveRecord(part, value); input.Place = install => MoveRecord("disc", install ? 1 : 0);
                input.Click = () => ClickRecord(part);
            }
            var panel = Image("Record player instructions", modalUI.transform, InteractionRoundedSprite()); panel.type = UnityEngine.UI.Image.Type.Sliced; panel.color = new Color(.025f, .033f, .029f, .94f);
            var pr = panel.rectTransform; pr.anchorMin = pr.anchorMax = new Vector2(1, 1); pr.pivot = new Vector2(1, 1); pr.sizeDelta = new Vector2(350, 290); pr.anchoredPosition = new Vector2(-25, -25);
            var content = Node("Record player instructions content", panel.transform); Fill(content, 24, 24, 24, 24); Vertical(content, 12); Eyebrow(content, "ПРОИГРЫВАТЕЛЬ"); recordStoryTitle=Heading(content, "Тихая музыка", 32); recordHint = Paragraph(content, "", 20);
            var hintLayout=recordHint.GetComponent<LayoutElement>();hintLayout.minHeight=hintLayout.preferredHeight=125;
            var exit = Node("Leave record player", modalUI.transform); BottomLeft(exit, 50, 35, 260, 60); Vertical(exit, 0); Choice(exit, "Отойти", CloseModal, false, 20);
            if(StoryRecordPlayerSystem.Enabled(Model.State))BuildStoryRecordPlayerActions();
            RefreshRecordHint(); SyncInput(); FadeIn(modalUI, .15f);
            recordStoryProblem=RecordSourceFeedback(beginProblem);if(beginProblem!=""){if(recordHint!=null)recordHint.text=recordStoryProblem;Notice(beginProblem);}
        }
        bool TryOpenStoryRecordPlayer(System.Collections.Generic.Dictionary<string,object> stage,System.Collections.Generic.Dictionary<string,object> option,string room)
        {
            if(!StoryRecordPlayerSystem.Enabled(Model.State)||Str(stage,"id")!="denis_recording"||Str(option,"id")!="hear_denis_recording")return false;
            OpenRecordPlayer("host");return true;
        }
        void BuildStoryRecordPlayerActions()
        {
            var guide=Image("Record source and purpose",modalUI.transform,InteractionRoundedSprite());guide.type=UnityEngine.UI.Image.Type.Sliced;guide.color=new Color(.025f,.033f,.029f,.94f);
            var gr=guide.rectTransform;gr.anchorMin=gr.anchorMax=new Vector2(0,1);gr.pivot=new Vector2(0,1);gr.anchoredPosition=new Vector2(25,-90);gr.sizeDelta=new Vector2(610,145);
            var gc=Node("Record source and purpose content",guide.transform);Fill(gc,18,14,18,14);Vertical(gc,4);recordStoryGuide=Paragraph(gc,"",18);
            var actions=Node("Story record actions",modalUI.transform);actions.anchorMin=actions.anchorMax=new Vector2(1,0);actions.pivot=new Vector2(1,0);actions.anchoredPosition=new Vector2(-25,30);actions.sizeDelta=new Vector2(430,155);Vertical(actions,6);
            recordHostConfirm=Choice(actions,"Записать слова и заявленную дату"+DurationLabel(10),CommitStoryRecordHost,true,18);recordHostConfirm.name="Story record host confirm";
            recordRest=Choice(actions,"Отдохнуть"+DurationLabel(20)+" · +6 рассудка"+EnergyLabel("music"),CommitStoryRecordRest,true,18);recordRest.name="Story record rest";
            recordSourceHost=Choice(actions,"Поставить запись Хозяина",()=>ChangeStoryRecordSource("host"),false,18);recordSourceHost.name="Story record source host";
            recordSourceMusic=Choice(actions,"Выбрать музыкальную пластинку",()=>ChangeStoryRecordSource("music"),false,18);recordSourceMusic.name="Story record source music";
            modalUI.AddComponent<ItemUpdate>().Step=seconds=>
            {
                if(activeRecordPlayer==null||TesterFeedbackActive)return;
                if(activeRecordPlayer.IsSettled)Model.Perform("story_record_tick",AfterTheKnock.C.Obj("source","record_player","dt",(double)Mathf.Clamp(seconds,0,.1f)));
                UpdateStoryRecordPlayerActions();
            };
            UpdateStoryRecordPlayerActions();
        }
        void ChangeStoryRecordSource(string purpose)
        {
            var r=Model.Perform("story_record_begin",AfterTheKnock.C.Obj("source","record_player","purpose",purpose));recordStoryProblem=r.Ok?"":RecordSourceFeedback(r.Message);SyncRecordPlayer();RefreshRecordHint();
            if(!r.Ok){if(recordHint!=null)recordHint.text=recordStoryProblem;Notice(r.Message);}UpdateStoryRecordPlayerActions();
        }
        void UpdateStoryRecordPlayerActions()
        {
            if(activeRecordPlayer==null||!StoryRecordPlayerSystem.Enabled(Model.State))return;
            var s=Model.RecordPlayerSnapshot();bool host=Str(s,"story_source")=="host",current=StoryRecordPlayerSystem.Current(Model.State)=="host";
            if(recordStoryTitle!=null)recordStoryTitle.text=host?"Запись Дениса":"Тихая музыка";
            if(recordStoryGuide!=null)recordStoryGuide.text=host&&Float(s,"story_progress")>=1?"Запись Дениса: «До нас никто не дошёл. Пока держимся». Хозяин называет её записью с утра девятого дня. Вера: «Голос отдельно, дату — отдельно». Заявленная дата пока не проверена.":StoryRecordPlayerSystem.Guide(Model.State,host?"host":"music");
            if(recordHostConfirm!=null){recordHostConfirm.gameObject.SetActive(host&&current);recordHostConfirm.interactable=Bool(s,"story_ready");}
            if(recordRest!=null){recordRest.gameObject.SetActive(!host);recordRest.interactable=Bool(s,"ready")&&!Bool(s,"charged");}
            if(recordSourceHost!=null)recordSourceHost.gameObject.SetActive(!host&&current);
            if(recordSourceMusic!=null)recordSourceMusic.gameObject.SetActive(host);
            if(host&&recordHint!=null&&Bool(s,"ready")&&recordStoryProblem=="")recordHint.text=!current?"Запись уже зафиксирована. Для отдыха замените её музыкальной пластинкой.":Bool(s,"story_ready")?"Запись дослушана. Голос знаком; дату назвал Хозяин. Подтвердите запись в журнале.":"Дослушайте дорожку: "+Mathf.RoundToInt(Float(s,"story_progress")*100)+"%. Подъём иглы или нулевая громкость сохранят услышанное.";
            if(!host&&recordHint!=null&&Bool(s,"ready")&&recordStoryProblem=="")recordHint.text=Bool(s,"charged")?"Отдых уже учтён. Для замены: игла вверх, тонарм на опору, мотор выключить.":(StoryMode?"Музыка звучит. Отдых требует 1 силу и даст +6 рассудка. Подтвердите кнопкой справа.":"Музыка звучит. Отдых — 20 минут и +6 рассудка. Подтвердите кнопкой справа.");
            if(recordHint!=null&&recordStoryProblem!="")recordHint.text=recordStoryProblem;
        }
        void CommitStoryRecordHost()
        {
            if(!Bool(Model.RecordPlayerSnapshot(),"story_ready"))return;
            string title=Str(Model.MainlineSnapshot(),"title");CloseModal();
            var r=Model.Perform("mainline_action",AfterTheKnock.C.Obj("stage","denis_recording","action","hear_denis_recording","room","radio"));
            if(!r.Ok){Notice(r.Message);return;}lastStorySpeaker="vera";ShowMainlineResult(title,r.Message);
        }
        void CommitStoryRecordRest()
        {
            int started=AfterTheKnock.C.Now(Model.State),duration=Model.ActionDuration("music");
            var r=Model.Perform("music");int elapsed=AfterTheKnock.C.Now(Model.State)-started;
            recordStoryProblem=r.Ok?(!StoryMode&&elapsed<duration?"Отдых прерван через "+elapsed+" мин. Эффект учтён. Сначала разберитесь с происходящим.":""):r.Message;SyncRecordPlayer();RefreshRecordHint();
            if(r.Ok&&!string.IsNullOrEmpty(r.Message))Notice(r.Message);
            if(recordHint!=null&&recordStoryProblem!="")recordHint.text=recordStoryProblem;
            UpdateStoryRecordPlayerActions();
        }
        bool RecordBegin(string part)
        {
            var s = Model.RecordPlayerSnapshot(); string error = "";
            if (!activeRecordPlayer.IsReady(part)) error = "Дождитесь, пока деталь остановится.";
            else if ((part == "disc" || part == "platter" || part == "tray") && (Float(s, "power") > .05f || Float(s, "arm") > .05f || Float(s, "needle") > .05f)) error = "Выключите мотор, поднимите иглу и верните её к упору.";
            else if(activeRecordPlayer.DiscHeld && part!="disc" && part!="platter" && part!="tray")error="Сначала положите пластинку на подсвеченное место.";
            else if (part == "arm" && Float(s, "needle") > .05f) error = "Сначала поднимите иглу рычажком.";
            else if (part == "needle" && Float(s, "needle") < .05f && (Float(s, "disc") < .95f || Float(s, "power") < .95f || Float(s, "arm") < .95f || !Bool(s, "has_power"))) error = "Установите пластинку, включите мотор и перенесите иглу над её краем.";
            if (error.Length > 0) { if (recordHint != null) recordHint.text = error; return false; } return true;
        }
        void ClickRecord(string part)
        {
            if(part=="disc") { if(activeRecordPlayer.DiscHeld) activeRecordPlayer.CancelPreview(); else activeRecordPlayer.PickUpDisc(); RefreshRecordHint(); return; }
            if(part=="platter" || part=="tray") { if(activeRecordPlayer.DiscHeld)MoveRecord("disc",part=="platter"?1:0); return; }
            if(part=="volume")return;
            MoveRecord(part,Float(Model.RecordPlayerSnapshot(),part)>.5f?0:1);
        }
        void MoveRecord(string part, float value)
        {
            var result = Model.Perform("record_player_move", AfterTheKnock.C.Obj("source", "record_player", "part", part, "value", value));
            recordStoryProblem=result.Ok?"":result.Message;
            recordPlayer.CancelPreview(); SyncRecordPlayer(); if (!result.Ok) { if (recordHint != null) recordHint.text = result.Message; return; }
            var clip=Resources.Load<AudioClip>(part=="power"||part=="needle"?"Audio/Mixkit/switch":part=="disc"?"Audio/Mixkit/page":"Audio/Toolbox/latch"); if(clip!=null&&sounds!=null)sounds.PlayOneShot(clip,part=="disc"?.16f:.10f);
            var s = Model.RecordPlayerSnapshot(); if (!StoryRecordPlayerSystem.Enabled(Model.State)&&Bool(s, "ready") && !Bool(s, "charged")) { result = Model.Perform("music"); SyncRecordPlayer(); }
            RefreshRecordHint(); if (!result.Ok && recordHint != null) recordHint.text = result.Message;
            UpdateStoryRecordPlayerActions();
        }
        void RefreshRecordHint()
        {
            if (recordHint == null) return; var s = Model.RecordPlayerSnapshot(); recordHint.text = activeRecordPlayer.DiscHeld ? (activeRecordPlayer.DiscSeated?"Нажмите на подсвеченный конверт, чтобы убрать пластинку.":"Нажмите на подсвеченный диск, чтобы поставить пластинку.") : Float(s, "disc") < .95f ? "Нажмите на пластинку справа, чтобы взять её. Или перетащите на большой диск проигрывателя." : !Bool(s, "has_power") ? "В доме нет электричества. Пластинка уже установлена." : Float(s, "power") < .95f ? "Нажмите на правую ручку, чтобы включить мотор." : Float(s, "arm") < .95f ? "Нажмите на головку иглы: она плавно переместится к краю пластинки." : Float(s, "needle") < .95f ? "Нажмите на рычажок слева: игла плавно опустится на дорожку." : Float(s, "volume") <= .001f ? "Громкость на нуле. Потяните левую ручку вправо." : Bool(s,"playing") ? "Музыка играет. Для остановки поднимите иглу, верните её к упору и выключите мотор." : (StoryMode?"Сейчас отдых недоступен. Поднимите иглу и вернитесь позже.":"Для отдыха под музыку нужны 20 свободных минут. Поднимите иглу и вернитесь позже.");
            UpdateStoryRecordPlayerActions();
        }
        void CloseRecordPlayer()
        {
            if (activeRecordPlayer == null || recordClosing) return; recordClosing=true; var mechanism=activeRecordPlayer;
            try { if (modalUI != null) foreach (var input in modalUI.GetComponentsInChildren<RecordPartInput>()) input.Finish(); if(StoryRecordPlayerSystem.Enabled(Model.State))Model.Perform("story_record_checkpoint",AfterTheKnock.C.Obj("source","record_player")); if(mechanism!=null){mechanism.CancelPreview();mechanism.InspectionLight.enabled=false;} activeRecordPlayer=null; recordHint=null;recordStoryGuide=null;recordStoryTitle=null;recordHostConfirm=recordRest=recordSourceHost=recordSourceMusic=null; }
            finally { recordClosing=false;recordStoryProblem=""; }
        }
    }
}

