using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        string physicalStage="",physicalAction="",physicalRoom="",physicalKind="",lastStorySpeaker="";
        Button physicalFinish;Text physicalFeedback;Image physicalProgress;RectTransform physicalMotion;bool operationSurfaceVisible;
        public bool MainlineOperationSceneActive=>Model!=null&&Bool(Map(Get(Model.State,"flags")),"mainline_operation_active");
        public bool MainlineOperationAllows(string room)=>operationSurfaceVisible&&modalUI!=null&&room==Str(Model.MainlineSnapshot(),"room");
        string OperationPlace()
        {
            string id=Str(Model.MainlineSnapshot(),"id");return id=="bunker_entrance"?"Верхняя тропа / путь к бункеру":id=="rescue_return"?"Верхняя тропа / возвращение":id=="rescue_departure"?"Выход из усадьбы":"Бункер / спасательная группа";
        }
        void OpenMainlineOperationScene(){operationSurfaceVisible=true;OpenMainlinePoint(Str(Model.MainlineSnapshot(),"room"));}
        void AttachOperationVisual()
        {
            bool fieldWork=modalKind=="mainline_work"&&physicalKind=="walk";
            if((!MainlineOperationSceneActive&&!fieldWork)||modalUI==null)return;if(MainlineOperationSceneActive)operationSurfaceVisible=true;
            var surface=Node("Operation physical scene",modalUI.transform).gameObject.AddComponent<RawImage>();Fill(surface.rectTransform);surface.raycastTarget=false;surface.transform.SetAsFirstSibling();
            string id=Str(Model.MainlineSnapshot(),"id");
            if(id=="bunker_entrance"||id=="rescue_return"||fieldWork)surface.texture=Resources.Load<Texture2D>("Art/Events/first_hour_forest");
            else surface.gameObject.AddComponent<BunkerPrologueStage>().Configure(surface,()=>AfterTheKnock.C.Obj("opening_prologue_heard",true,"opening_prologue_hatch_open",true),0);
            var shade=Node("Operation reading shade",modalUI.transform).gameObject.AddComponent<Image>();Fill(shade.rectTransform);shade.color=new Color(.02f,.025f,.02f,.65f);shade.raycastTarget=false;shade.transform.SetSiblingIndex(1);
        }
        public bool TryOpenPhysicalMainlineWork(Dictionary<string,object> stage,Dictionary<string,object> option,string room)
        {
            string stageId=Str(stage,"id"),actionId=Str(option,"id"),kind=MainlineWorkSystem.Kind(stageId,actionId);if(kind=="")return false;
            if(!WorldMainlinePlace(room)){Notice("Подойдите к месту работы.");return true;}
            if(TryOpenStoryHatch(stage,option,room))return true;
            var started=Model.Perform("mainline_work_begin",AfterTheKnock.C.Obj("stage",stageId,"action",actionId,"room",room));if(!started.Ok){Notice(started.Message);return true;}
            physicalStage=stageId;physicalAction=actionId;physicalRoom=room;physicalKind=kind;
            if(kind=="door"&&StoryBoltSystem.Enabled(Model.State))
            {
                OpenStoryBolt("closed",()=>OpenMainlinePoint(room),false,()=>CommitPhysicalWork(stage,option),"Завершить: "+Str(option,"text")+QuotedActionLabel(option));
                return true;
            }
            var body=Overlay("mainline_work",920);AttachOperationVisual();Heading(body,Str(stage,"title"),37);
            if(stageId=="nina_injury")Paragraph(body,"У входа Денис оступается. Нина удерживает его, но ударяется кистью о косяк. Вера подхватывает Дениса; Лев приносит стул. Сначала помогу Нине.",20);
            Paragraph(body,WorkInstruction(stageId,kind),20);Small(body,"Завершение"+QuotedActionLabel(option),16,warm);
            string cost=StockText(Map(Get(option,"cost")),true);if(cost.Length>0)Small(body,"Нужно: "+cost,17,warm);
            var workSection=InteractionSection(body,"Работа");var board=Node("Physical mainline work surface",workSection);board.gameObject.AddComponent<LayoutElement>().preferredHeight=290;
            if(new[]{"pack","inventory","papers","route","roles","recovery"}.Contains(kind))BuildWorkPieces(board,stageId,kind,option);
            else if(kind=="radio")BuildWorkDial(board);
            else BuildWorkHold(board,kind);
            physicalFeedback=Small(workSection,"",18,sage);var footer=InteractionFooter(body);
            physicalFinish=Choice(footer,"Завершить: "+Str(option,"text"),()=>CommitPhysicalWork(stage,option),true,20);physicalFinish.name="Physical mainline finish";
            Choice(footer,"Отложить · сохранить работу",()=>{Model.AutoSave();CloseModal();if(MainlineOperationSceneActive)OpenMainlineOperationScene();},false,18);
            UpdatePhysicalWork();return true;
        }
        string WorkInstruction(string stage,string kind)
        {
            if(kind=="inventory")return "Перетащу отметки еды, воды и лекарств к соответствующим строкам описи. Числа — наш текущий запас; пересчёт ничего не расходует.";
            if(kind=="pack")return "Перетащу нужные припасы из запаса в отмеченные места сумки. Сначала проверю комплект, затем подтвержу выдачу.";
            if(kind=="recovery")return "Разложу карточки утренних поручений по местам.";
            if(kind=="route")return "Разложу отметки проверенного пути по порядку.";
            if(kind=="roles")return "Разложу карточки участников по участкам работы.";
            if(kind=="radio")return "Поверну ручку настройки мышью. Нужный канал отмечен на шкале: 68. Когда сигнал чистый, смогу прослушать запись.";
            if(kind=="walk")return "Удерживаю кнопку движения по проверенному маршруту. Время пути пройдёт при завершении участка; остановка сохраняет продвижение.";
            if(kind=="door")return "Прижму засов и удержу дверь. Затем решу, как отвечать людям снаружи. До подтверждения выбранный ответ не принят.";
            if(kind=="medicine")return "Удержу повязку, пока она не закреплена. Затем подтвержу осмотр и расход набора лекарств.";
            return stage=="pavel_evidence"?"Перетащу обе половины на стол и сведу рваные края. Только после проверки сделаю вывод.":"Перетащу нужные бумаги к отмеченным местам на столе. Подписи помогут понять, какую запись я проверяю.";
        }
        string WorkPieceLabel(string piece,string stage,Dictionary<string,object> option)
        {
            if(resources.ContainsKey(piece))return resources[piece]+" · "+(physicalKind=="inventory"?StockAmount(Map(Get(Model.State,"resources")),piece):StockAmount(Map(Get(option,"cost")),piece));
            switch(piece){case "radio":return "Рация · проверить связь";case "map":return "Карта снабженческого пути";case "nina_rest":return "Нина · отдых";case "denis_water":return "Денис · еда и отдых";case "vera_watch":return "Уход · Вера, Михаил и Ольга";case "lev_path":return "Лев · обследование пути";case "upper":return "1. Верхняя тропа";case "boardwalk":return "2. Настил";case "post":return "3. Аптечный пост";case "journal":return "Журнал · сообщение второго дня";case "order":return "Поручение · переход отложить";case "report":return "Доклад · помощь уже доставлена";case "reply":return "Ответ · удержание продолжать";case "first_half":return "Половина у Павла";case "second_half":return "Половина у Хозяина";case "help":return "Доклад о помощи";case "permission":return "Приказ ждать разрешения";case "page":return stage=="lantern_page"||stage=="lantern_deliver"?"Один лист о топливе":"Служебная папка";default:return Str(Npc(piece),"name",piece)+" · "+(piece=="vera"||piece=="nina"?"группа выхода":piece=="lev"?"проход":"радио");}
        }
        RectTransform WorkCard(Transform board,string name,string label,Vector2 pos,Color color)
        {
            var card=Node(name,board);card.anchorMin=card.anchorMax=new Vector2(.5f,.5f);card.sizeDelta=new Vector2(340,54);card.anchoredPosition=pos;card.gameObject.AddComponent<Image>().color=color;
            var text=Node(name+" label",card).gameObject.AddComponent<Text>();Fill(text.rectTransform,10,5,10,5);text.font=bodyFont;text.fontSize=16;text.color=paper;text.alignment=TextAnchor.MiddleCenter;text.text=label;text.raycastTarget=false;return card;
        }
        void BuildWorkPieces(RectTransform board,string stage,string kind,Dictionary<string,object> option)
        {
            string[] pieces=MainlineWorkSystem.Pieces(stage,kind);var placed=List(Get(MainlineWorkSystem.Work(Model.State),"placed"));
            for(int i=0;i<pieces.Length;i++)
            {
                string piece=pieces[i];float y=95-i*62;
                var target=WorkCard(board,"Work target: "+piece,"Место: "+WorkPieceLabel(piece,stage,option),new Vector2(230,y),new Color(.11f,.14f,.11f,.96f));
                var item=WorkCard(board,"Work piece: "+piece,WorkPieceLabel(piece,stage,option),new Vector2(-230,y),new Color(.25f,.22f,.16f,.98f));
                var drag=item.gameObject.AddComponent<MainlineDragItem>();drag.Target=target;drag.Accept=()=>PhysicalWorkInput(piece,1);if(placed.Contains(piece))drag.Snap();
            }
        }
        void BuildWorkDial(RectTransform board)
        {
            var surface=Node("Work radio close-up",board).gameObject.AddComponent<RawImage>();Fill(surface.rectTransform);surface.raycastTarget=false;
            var stage=surface.gameObject.AddComponent<BunkerPrologueStage>();stage.Configure(surface,()=>AfterTheKnock.C.Obj("opening_prologue_tuning",Float(MainlineWorkSystem.Work(Model.State),"tuning",.2f)),0);
            var dial=Node("Work radio dial",board);dial.gameObject.AddComponent<PrologueDialTarget>().Configure(stage,surface);
            var rotation=dial.gameObject.AddComponent<ItemRotationInput>();rotation.Pivot=stage.TuningDial;rotation.ViewCamera=stage.Eye;rotation.ViewSurface=surface;
            rotation.Turn=delta=>{double tuning=Float(MainlineWorkSystem.Work(Model.State),"tuning",.2f);PhysicalWorkInput("tune",Mathf.Clamp01((float)tuning+delta/360));atmosphere?.PlayRadioDialClick();};
            atmosphere?.SetRadioDirection(stage.Eye,stage.TuningDial.position);
        }
        void BuildWorkHold(RectTransform board,string kind)
        {
            physicalMotion=WorkCard(board,"Work motion",kind=="walk"?"Удерживать: идти по маршруту":kind=="door"?"Удерживать: прижать засов":"Удерживать: закрепить повязку",new Vector2(0,40),new Color(.24f,.29f,.23f,1));
            var hold=physicalMotion.gameObject.AddComponent<ItemHoldInput>();hold.Holding=seconds=>PhysicalWorkInput(kind=="walk"?"walk":"hold",Mathf.Min(.1f,seconds));
            var bar=Node("Work continuous progress",board);bar.anchorMin=bar.anchorMax=new Vector2(.5f,.5f);bar.anchoredPosition=new Vector2(-170,-50);bar.pivot=new Vector2(0,.5f);bar.sizeDelta=new Vector2(340,15);physicalProgress=bar.gameObject.AddComponent<Image>();physicalProgress.color=sage;
        }
        bool PhysicalWorkInput(string input,double value)
        {
            var result=Model.Perform("mainline_work_input",AfterTheKnock.C.Obj("stage",physicalStage,"action",physicalAction,"input",input,"value",value));UpdatePhysicalWork();return result.Ok;
        }
        void UpdatePhysicalWork()
        {
            if(modalKind!="mainline_work")return;var work=MainlineWorkSystem.Work(Model.State);bool ready=MainlineWorkSystem.Ready(Model.State,physicalStage,physicalAction);float progress=Float(work,"progress");
            if(physicalFinish!=null)physicalFinish.interactable=ready;
            if(physicalFeedback!=null)physicalFeedback.text=physicalKind=="radio"?"Шкала: "+Mathf.RoundToInt(Float(work,"tuning")*100)+" / 68 · "+(ready?"Канал чистый":"Слышны помехи"):ready?"Готово.":"Подготовлено: "+Mathf.RoundToInt(progress*100)+"%";
            if(physicalKind=="radio")atmosphere?.SetRadio(Mathf.Clamp01(1-Mathf.Abs(Float(work,"tuning")-.68f)/.16f));
            if(physicalProgress!=null)physicalProgress.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,340*progress);
            if(physicalMotion!=null&&physicalKind=="door")physicalMotion.anchoredPosition=new Vector2(progress*40,40);
            var scene=modalUI.GetComponentsInChildren<RawImage>().FirstOrDefault(x=>x.name=="Operation physical scene");if(scene!=null&&scene.texture is Texture2D)scene.uvRect=new Rect(progress*.05f,0,.95f,1);
        }
        void CommitPhysicalWork(Dictionary<string,object> stage,Dictionary<string,object> option)
        {
            if(!WorldMainlinePlace(physicalRoom)||!MainlineWorkSystem.Ready(Model.State,physicalStage,physicalAction)){Notice("Работа ещё не закончена.");return;}
            var result=Model.Perform("mainline_action",AfterTheKnock.C.Obj("stage",physicalStage,"action",physicalAction,"room",physicalRoom));if(!result.Ok){Notice(result.Message);return;}
            lastStorySpeaker=StorySpeaker(physicalStage);worldHostStage="";if(Str(Model.State,"ending").Length>0){CloseModal();Refresh();return;}ShowMainlineResult(Str(stage,"title"),result.Message);
        }
        string StorySpeaker(string stage)
        {switch(stage){case "pavel_useful":case "rescue_roles":return "pavel";case "recording_dispute":return "vera";case "nina_injury":case "morning_recovery":return "nina";case "denis_after":case "denis_evidence":case "denis_decision":return "denis";case "bunker_group":return "raisa";case "mark_return":case "mark_quarantine":return "mark";default:return "";}}
        bool TryOpenMainlineDiscussion(string npc)
        {
            if(!Model.MainlineEnabled||OpeningSystem.Active(Model.State))return false;
            var stage=Model.MainlineSnapshot();if(MainlineWorkSystem.DiscussionPerson(Str(stage,"id"))!=npc)return false;
            string room=Str(List(Get(stage,"actions")).Select(Map).FirstOrDefault()??stage,"room",Str(stage,"room"));
            if(!WorldMainlinePlace(room))return false;lastStorySpeaker=npc;OpenMainlinePoint(room);return true;
        }
        public IEnumerator DrivePhysicalMainlineCapture()
        {
            if(modalKind!="mainline_work")yield break;yield return null;
            if(physicalStage=="dated_evidence"){yield return DriveStoryEvolutionCapture();yield break;}
            foreach(var drag in modalUI.GetComponentsInChildren<MainlineDragItem>().Where(d=>!d.Placed).ToArray())
            {
                var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,drag.transform.position)};drag.OnBeginDrag(pointer);pointer.position=RectTransformUtility.WorldToScreenPoint(null,drag.Target.position);drag.OnDrag(pointer);drag.OnEndDrag(pointer);yield return null;
            }
            var rotation=modalUI.GetComponentInChildren<ItemRotationInput>();if(rotation!=null)
            {
                var pointer=new PointerEventData(UnityEngine.EventSystems.EventSystem.current);Vector2 center=rotation.ScreenCenter();pointer.position=center;rotation.OnBeginDrag(pointer);
                for(int i=0;i<20&&!MainlineWorkSystem.Ready(Model.State,physicalStage,physicalAction);i++){pointer.position+=Vector2.right*(8.64f/360)*PhysicalEquipmentInput.RotationPixels;rotation.OnDrag(pointer);yield return null;}rotation.OnEndDrag(pointer);
            }
            var hold=modalUI.GetComponentInChildren<ItemHoldInput>();if(hold!=null){hold.OnPointerDown(new PointerEventData(UnityEngine.EventSystems.EventSystem.current));float until=TesterPresentationPause.Time(this)+15;while(!MainlineWorkSystem.Ready(Model.State,physicalStage,physicalAction)&&TesterPresentationPause.Time(this)<until)yield return null;hold.OnPointerUp(null);}
            if(physicalFinish==null||!physicalFinish.interactable)throw new InvalidOperationException("PHYSICAL_MAINLINE_CAPTURE_FAIL: actual controls did not prepare "+physicalStage);
            MainlineCaptureClick("Physical mainline finish");yield return null;
        }
    }
}
