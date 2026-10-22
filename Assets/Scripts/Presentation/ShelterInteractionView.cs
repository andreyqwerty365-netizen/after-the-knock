using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        Vector3 itemEyePosition;Quaternion itemEyeRotation;float itemEyeFov;bool itemCameraActive;GeneratorMechanism generatorMechanism;
        HouseRadioSpindle houseRadio;NeighborSignalMechanism neighborLamp;Text radioBroadcast,radioSignalLabel,radioProgressLabel;float shownRadioSignal;
        Text itemStatus,itemError,storyGeneratorGuide;RectTransform itemFooter;string itemSession="";
        string generatorControlStage="";readonly List<GameObject> physicalControls=new List<GameObject>();
        void FocusWorldObject(string id)
        {
            if(RoomOverlayActive||World==null||modalUI==null||modalKind=="guide"||itemCameraActive||!World.Points.TryGetValue(id,out var point))return;
            var visual=point.VisualRoot!=null?point.VisualRoot:point.transform;Bounds bounds=new Bounds(point.transform.position,Vector3.one*.5f);bool found=false;
            foreach(var r in visual.GetComponentsInChildren<MeshRenderer>())if(r.enabled&&!r.name.StartsWith("Object contour")){if(!found){bounds=r.bounds;found=true;}else bounds.Encapsulate(r.bounds);}
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;
            Vector3 target=bounds.center;Vector3 direction=(World.Eye.transform.position-target).normalized;float distance=Mathf.Clamp(bounds.size.magnitude*1.1f,.95f,2.5f);
            World.Eye.transform.position=target+direction*distance;World.Eye.transform.LookAt(target);World.Eye.fieldOfView=42;FrameRoomInteraction();
        }
        void RestoreItemCamera()
        {
            if(World!=null&&World.Thermometer!=null)World.Thermometer.InspectionLight.enabled=false;
            CloseMedicineCabinet();
            CloseAlarmClock();
            CloseRationCrate();
            CloseFuelTransfer();
            CloseRecordPlayer();
            CloseMapInspection();
            CloseFuelInspection();
            CloseCisternInspection();
            CloseMainBreakerInteraction();
            CloseToolboxInteraction();
            atmosphere?.SetPumpWorking(false);atmosphere?.SetGeneratorIsolated(false);neighborLamp?.EndSignal();generatorMechanism?.PreviewIsolation(0);
            if(itemSession.Length>0&&Model!=null)Model.Perform("interaction_cancel");itemSession="";physicalControls.Clear();
            RestoreRoomAfterItemInspection();
            if(!itemCameraActive||World==null)return;World.Eye.transform.position=itemEyePosition;World.Eye.transform.rotation=itemEyeRotation;World.Eye.fieldOfView=itemEyeFov;itemCameraActive=false;
        }
        PhysicalEquipmentInput PhysicalControl(string name,Transform target,string mode)
        {
            if(target==null)return null;var image=Image(name,modalUI.transform);image.color=Color.clear;image.raycastTarget=true;
            var input=image.gameObject.AddComponent<PhysicalEquipmentInput>();input.Target=target;input.Eye=World.Eye;input.Mode=mode;input.HitShape=PhysicalEquipmentInput.ControlShape(target);physicalControls.Add(image.gameObject);return input;
        }
        void FocusEquipment(string kind)
        {
            if(RoomOverlayActive)return;
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;
            if(kind=="generator")
            {
                var engine=World.Basement.transform.Find("Cellar generator");generatorMechanism=GeneratorMechanism.Install(engine);Vector3 target=engine.position+new Vector3(-.08f,-.075f,-.43f);
                World.Eye.transform.position=target+new Vector3(0,.14f,-.84f);World.Eye.transform.LookAt(target+Vector3.right*.23f);World.Eye.fieldOfView=54;return;
            }
            if(kind=="radio")
            {
                var radio=World.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Poly Haven / vintage_radio_transceiver");
                if(radio!=null){houseRadio=HouseRadioSpindle.Install(radio);Bounds bounds=new Bounds(radio.position,Vector3.one*.5f);foreach(var renderer in radio.GetComponentsInChildren<Renderer>())bounds.Encapsulate(renderer.bounds);Vector3 target=bounds.center;
                    World.Eye.transform.position=target+new Vector3(.95f,.10f,0);World.Eye.transform.LookAt(target+Vector3.forward*.24f);World.Eye.fieldOfView=44;atmosphere?.SetRadioDirection(World.Eye,target);return;}
            }
            if(kind=="neighbor_signal"&&World.Points.TryGetValue("neighbor",out var window))
            {neighborLamp=NeighborSignalMechanism.Install(window.transform);neighborLamp.BeginSignal();Vector3 target=neighborLamp.transform.position+new Vector3(0,-.10f,-.06f);World.Eye.transform.position=target+new Vector3(1.1f,.12f,0);World.Eye.transform.LookAt(target+Vector3.forward*.22f);World.Eye.fieldOfView=45;return;}
            if(World.Points.TryGetValue(kind,out var point)){Vector3 target=point.transform.position;World.Eye.transform.position=target+new Vector3(.15f,.25f,-.85f);World.Eye.transform.LookAt(target);World.Eye.fieldOfView=45;}
        }
        void OpenItemInteraction(string kind)
        {
            string radioEpisode=kind=="radio"?StoryRadioSystem.Current(Model.State,Model.Content):"";
            if(kind=="radio"&&radioEpisode==""&&OpeningSystem.NextStep(Model.State)=="bunker_contact"){OpenOpeningBunkerContact();return;}
            if(RequireMechanicGuide(kind,()=>OpenItemInteraction(kind)))return;
            CloseModal(false);storyRadioContext=radioEpisode;
            var result=radioEpisode!=""?Model.Perform("story_radio_begin",AfterTheKnock.C.Obj("episode",radioEpisode,"source","radio")):Model.Perform("interaction_begin",Payload("kind",kind));if(!result.Ok){Notice(result.Message,warm);return;}
            var state=Model.InteractionSnapshot();itemSession=Str(state,"id");modalKind="item";FocusId=kind;modalUI=Layer("Equipment: "+kind,.04f);if(noticeText!=null)noticeText.text="";FocusEquipment(kind);
            var panel=Image("Equipment reading panel",modalUI.transform,InteractionRoundedSprite());panel.type=UnityEngine.UI.Image.Type.Sliced;panel.rectTransform.anchorMin=new Vector2(1,0);panel.rectTransform.anchorMax=Vector2.one;panel.rectTransform.offsetMin=new Vector2(-488,34);panel.rectTransform.offsetMax=new Vector2(-48,-34);panel.color=new Color(.045f,.052f,.049f,kind=="radio"?.90f:.94f);panel.raycastTarget=true;
            var header=Node("Equipment fixed header",panel.transform);header.anchorMin=new Vector2(0,1);header.anchorMax=Vector2.one;header.pivot=new Vector2(.5f,1);header.offsetMin=new Vector2(24,-235);header.offsetMax=new Vector2(-24,-18);Vertical(header,7);
            Eyebrow(header,"ОСМОТР / РУЧНОЕ УПРАВЛЕНИЕ");Heading(header,kind=="generator"?"Генератор":kind=="radio"?"Настройка радио":kind=="neighbor_signal"?"Ответ соседу светом":"Работа с предметом",32);
            itemStatus=Paragraph(header,"",kind=="radio"?26:18);itemStatus.name="Equipment state";
            radioSignalLabel=radioProgressLabel=null;
            if(kind=="radio"){var metrics=Node("Radio signal and reception",header);var row=metrics.gameObject.AddComponent<HorizontalLayoutGroup>();row.spacing=18;row.childControlWidth=row.childControlHeight=true;row.childForceExpandWidth=true;row.childForceExpandHeight=false;radioSignalLabel=Small(metrics,"",16,InteractionCaptionColor);radioProgressLabel=Small(metrics,"",16,ConversationAccent);}
            itemError=Small(header,"",15,warm);itemError.name="Equipment feedback";
            itemFooter=Node("Equipment fixed actions",panel.transform);itemFooter.anchorMin=Vector2.zero;itemFooter.anchorMax=new Vector2(1,0);itemFooter.pivot=new Vector2(.5f,0);itemFooter.offsetMin=new Vector2(24,18);itemFooter.offsetMax=new Vector2(-24,165);Vertical(itemFooter,7);
            var scroll=panel.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;var viewport=Node("Equipment viewport",panel.transform);Fill(viewport,24,244,24,176);viewport.gameObject.AddComponent<RectMask2D>();scroll.viewport=viewport;
            if(storyRadioContext!=""){itemFooter.offsetMax=new Vector2(-24,300);viewport.offsetMin=new Vector2(24,310);}
            modalBody=Node("Equipment controls",viewport);modalBody.anchorMin=new Vector2(0,1);modalBody.anchorMax=Vector2.one;modalBody.pivot=new Vector2(.5f,1);modalBody.offsetMin=modalBody.offsetMax=Vector2.zero;Vertical(modalBody,10);modalBody.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=modalBody;
            if(kind=="radio"){var help=Choice(panel.transform,"?",()=>ShowMechanicGuide("radio",()=>OpenItemInteraction("radio")),false,17);var helpRect=help.GetComponent<RectTransform>();helpRect.anchorMin=helpRect.anchorMax=Vector2.one;helpRect.pivot=Vector2.one;helpRect.anchoredPosition=new Vector2(-14,-12);helpRect.sizeDelta=new Vector2(44,44);}
            generatorControlStage="";radioBroadcast=null;storyGeneratorGuide=null;
            if(kind=="generator")BuildGeneratorInteraction(state);
            else if(kind=="radio")BuildRadioInteraction(state);
            else if(kind=="neighbor_signal")
            {
                Paragraph(modalBody,"Ответ соседнему дому: длинная вспышка, короткая, длинная — примерно 0,65 / 0,22 / 0,65 секунды. Нажмите выключатель у окна и отпускайте между вспышками.",18);
                if(StoryNeighborSystem.Enabled(Model.State))Paragraph(modalBody,"Настройка ритма бесплатна. После трёх вспышек отдельно завершите ответ: "+StoryNeighborSystem.ResponseCost(Model.State,Model.Content)+". Сосед увидит сигнал; чем всё кончится, станет ясно позднее. Можно отложить и продолжить с сохранённой вспышки.",17);
                var control=PhysicalControl("Physical neighbor signal input",neighborLamp?.Switch,"hold");if(control!=null){control.Press=()=>{neighborLamp.Set(true);atmosphere?.PlayEnvironment("switch",.4f);};control.Released=seconds=>{ItemInput("pulse",Payload("seconds",seconds));neighborLamp.Set(false);};}
            }
            else {Paragraph(modalBody,kind=="infirmary"?"Удерживай кнопку, чтобы сверить стол с журналом выдачи.":"Удерживайте рабочую рукоять. Можно отпустить и продолжить позже.",18);var handle=Choice(modalBody,kind=="infirmary"?"Проверять стол и записи":"Удерживать рукоять",()=>{},true,20);var hold=handle.gameObject.AddComponent<ItemHoldInput>();hold.Holding=seconds=>{ItemInput("hold",Payload("seconds",seconds));if(kind=="pump")atmosphere?.SetPumpWorking(Str(Model.InteractionSnapshot(),"status")=="active");};hold.Released=seconds=>{if(kind=="pump")atmosphere?.SetPumpWorking(false);};}
            if(storyRadioContext!="")BuildStoryRadioActions();
            else if(kind!="generator"){Choice(itemFooter,kind=="radio"?"Запомнить сводку":"Завершить действие",FinishItem,true,20).name="Equipment finish";Choice(itemFooter,"Отложить · сохранить шаги",CloseModal,false,17);string cost=ItemCompletionCost(kind);if(cost.Length>0)Small(itemFooter,cost,13,sage);}
            modalUI.AddComponent<ItemUpdate>().Step=seconds=>{Model.Perform("interaction_tick",Payload("seconds",seconds));UpdateItemState();};UpdateItemState();SyncInput();FadeIn(modalUI,.2f);
        }
        string ItemCompletionCost(string kind)
        {
            if(kind=="neighbor_signal"&&StoryNeighborSystem.Enabled(Model.State))
            return "После завершения · "+StoryNeighborSystem.ResponseCost(Model.State,Model.Content);
            if(kind=="radio"&&Model.ActionDuration(kind)==0)return EnergyLabel(kind).TrimStart(' ','·');
            if(kind=="pump"||kind=="storage"||kind=="infirmary")return "После завершения"+DurationLabel(8)+EnergyLabel("room_action",Payload("source",kind));
            if(kind=="generator")
            {
                bool arrival=OpeningSystem.Active(Model.State)&&!Bool(Map(Get(Model.State,"flags")),"first_night_generator_failed")&&!Bool(Map(Get(Model.State,"flags")),"generator_started");
                return "После запуска"+DurationLabel(arrival||!FirstDaysSystem.GeneratorRunning(Model.State)?5:Model.ActionDuration("repair"))+EnergyLabel(arrival?"opening_generator_start":"generator_sequence")+(FirstDaysSystem.GeneratorRunning(Model.State)?" · 2 материала, 1 топливо":" · топливо уже в баке");
            }
            return "После завершения"+TimeLabel(kind);
        }
        string StoryGeneratorGuide()
        {
            if(!Bool(Model.ToolboxSnapshot(),"owned"))return "Лев: «Ключ на дне ящика, под лотком. Забери его и собери ящик; начатые шаги ремонта сохранятся».";
            if(!StoryToolboxSystem.Secured(Model.State))return "Лев: «Ключ уже у тебя. Верни лоток, опусти крышку и закрой обе защёлки; ремонт продолжишь с того же места».";
            var work=Model.InteractionSnapshot();
            if(Str(work,"status")=="ready")return "Лев: «Крепление держит, инструмент убран. Подтверди завершение ремонта; какую линию питать, выберем отдельно».";
            if(!Bool(work,"diagnosed"))return "Лев: «Ящик собран. Проверь крепление и следы на опоре, чтобы подтвердить причину стука».";
            if(!Bool(work,"isolated"))return "Лев: «Причину нашли. Опусти сервисный выключатель генератора, прежде чем работать ключом».";
            if(D.F(work,"tightening")<240)return "Лев: «Зажми ключ и веди мышь вправо. Отпускай, чтобы переставить его для следующего движения».";
            return "Лев: «Крепление затянуто. Подкачай топливо до зелёного сектора и нажми стартер; затем подтверди ремонт».";
        }
        void BuildGeneratorInteraction(Dictionary<string,object> state)
        {
            string fault=Str(state,"fault");bool repaired=fault=="fastening"?D.F(state,"tightening")>=240:fault=="fuel"?Bool(state,"valve"):Bool(state,"load");
            string step=!Bool(state,"diagnosed")?"inspect":!Bool(state,"isolated")?"isolate":!repaired?"repair":"start";
            bool story=StoryToolboxSystem.Current(Model.State),owned=Bool(Map(Get(Model.State,"flags")),"generator_wrench_owned");string stage=step+(owned?":key":":no_key")+(story?":story:"+StoryToolboxSystem.Secured(Model.State):"");if(generatorControlStage==stage)return;generatorControlStage=stage;
            foreach(var control in physicalControls)if(control!=null)Kill(control);physicalControls.Clear();
            foreach(Transform child in modalBody)Kill(child.gameObject);foreach(Transform child in itemFooter)Kill(child.gameObject);
            storyGeneratorGuide=null;
            if(story)
            {
                storyGeneratorGuide=Paragraph(modalBody,StoryGeneratorGuide(),18);storyGeneratorGuide.name="Story toolbox Lev guidance";
                if(!owned||!StoryToolboxSystem.Secured(Model.State)){var toolbox=Choice(modalBody,!owned?"Открыть ящик с инструментами":"Закрыть ящик перед запуском",()=>{CloseModal();SelectObject("basement_tools");},true,18);toolbox.name="Story generator open toolbox";}
            }
            Eyebrow(modalBody,step=="inspect"?"1 / 4 · НАЙТИ ПРИЧИНУ":step=="isolate"?"2 / 4 · ОТКЛЮЧИТЬ ПИТАНИЕ":step=="repair"?"3 / 4 · УСТРАНИТЬ НЕИСПРАВНОСТЬ":"4 / 4 · ПОДКАЧКА И ЗАПУСК");
            if(step=="inspect"){
                Paragraph(modalBody,fault=="fastening"?"Корпус качается. На опоре свежий след металла. Проверяю бак — топливо есть, а подводящая трубка влажная. Похоже, дело в креплении.":fault=="fuel"?"Подводящая трубка сухая. Кран подачи закрыт.":"Нагрузка у красной отметки. Подключено слишком много линий.",18);
                foreach(string diagnosis in new[]{"fastening","fuel","overload"}){string selected=diagnosis;Choice(modalBody,diagnosis=="fastening"?"Проверить крепление":diagnosis=="fuel"?"Проверить подачу топлива":"Проверить перегрузку",()=>ItemInput("diagnose",Payload("fault",selected)),false,17);}
            }
            else if(step=="isolate"){
                Paragraph(modalBody,"Опущу рукоять рубильника вниз. Перед работой двигатель нужно обесточить.",18);
                var lever=PhysicalControl("Physical breaker drag input",generatorMechanism?.IsolationControl,"pull");if(lever!=null)lever.Pull=amount=>{generatorMechanism.PreviewIsolation(amount);if(amount>=.75f&&!Bool(Model.InteractionSnapshot(),"isolated"))ItemInput("isolate");};
            }
            else if(step=="repair"&&fault=="fastening")
            {
                Paragraph(modalBody,owned?"Ключ у меня. Зажму его и поведу мышь вправо. Отпущу, чтобы переставить ключ для следующего движения.":"Рукой болт не затянуть. Нужен гаечный ключ — придётся поискать подходящий инструмент.",18);
                if(owned){var drag=PhysicalControl("Wrench rotation input",generatorMechanism?.BoltControl,"rotate");if(drag!=null){drag.Press=()=>ItemInput("tool",Payload("tool","wrench"));drag.Turn=delta=>ItemInput("turn",Payload("delta",delta));drag.Regrip=()=>ItemInput("regrip");}}
            }
            if(step=="repair"&&fault=="fuel"){Paragraph(modalBody,"Поворачиваю рукоять топливного крана на корпусе.",18);var valve=PhysicalControl("Physical fuel valve input",generatorMechanism?.FuelControl,"press");if(valve!=null)valve.Press=()=>ItemInput("fuel_valve");}
            if(step=="repair"&&fault=="overload")foreach(string circuit in new[]{"corridor","infirmary","pump"}){string selected=circuit;Choice(modalBody,"Оставить линию: "+(circuit=="corridor"?"коридор":circuit=="infirmary"?"лазарет":"насос"),()=>ItemInput("load",Payload("circuit",selected)),false,18);}
            if(step=="start"){
                Paragraph(modalBody,"Жму ручную помпу на корпусе. Стрелка должна встать в зелёный сектор, 58–97%. Дальше — кнопка стартера рядом.",18);
                var pump=PhysicalControl("Physical primer input",generatorMechanism?.PrimerControl,"press");if(pump!=null)pump.Press=()=>{ItemInput("pump");generatorMechanism.Pump();SoundSubtitle("[Ручная помпа. Давление растёт.]");};
                var start=PhysicalControl("Physical starter input",generatorMechanism?.StartControl,"press");if(start!=null)start.Press=()=>{ItemInput("start");if(Str(Model.InteractionSnapshot(),"status")=="ready"&&!StoryToolboxSystem.Current(Model.State))FinishItem();};
            }
            if(story)Choice(itemFooter,"Завершить ремонт",FinishItem,true,18).name="Equipment finish";
            Choice(itemFooter,"Отложить · сохранить шаги",CloseModal,false,17);Small(itemFooter,ItemCompletionCost("generator"),13,sage);
        }
        void BuildRadioInteraction(Dictionary<string,object> state)
        {
            if(storyRadioContext!="")Paragraph(modalBody,storyRadioContext=="opening_contact"?"Вера: «Поймай голос Дениса и дослушай ответ. Затем передадим проверенные сведения о доме».":"Вера: «Наше окно связи. Поймай голос Дениса и дослушай ответ. Что ему передать, решишь после приёма».",17);
            shownRadioSignal=(float)InteractionSystem.RadioSignal(state);
            
            var dial=PhysicalControl("House radio physical dial input",houseRadio?.Dial,"rotate");if(dial!=null){dial.Mode="press";var turn=dial.gameObject.AddComponent<ItemRotationInput>();turn.Pivot=houseRadio.Dial;turn.ViewCamera=World.Eye;turn.Turn=delta=>{ItemInput("tune",Payload("value",Mathf.Clamp01(Float(Model.InteractionSnapshot(),"tuning")+delta/HouseRadioSpindle.DialTravel)));atmosphere?.PlayRadioDialClick();};}
            var keys=modalUI.AddComponent<EquipmentRadioKeys>();keys.Tune=delta=>ItemInput("tune",Payload("value",Mathf.Clamp01(Float(Model.InteractionSnapshot(),"tuning")+delta)));
            Small(modalBody,storyRadioContext!=""?"Зажми ручку мышью; ← / → — плавная настройка.":"Зажми ручку и веди мышь влево или вправо. Удерживай ← / → для плавной настройки.",15,InteractionCaptionColor);
            var broadcastSection=InteractionSection(modalBody,"Эфир");radioBroadcast=Paragraph(broadcastSection,storyRadioContext!=""?StoryRadioSystem.Message(storyRadioContext,StoryRadioSystem.Ready(Model.State,storyRadioContext)):"Из помех проступает голос: «Местная сводка…»",17);radioBroadcast.name="Complete house broadcast";
            if(storyRadioContext!=""){radioBroadcast.name="Story bunker transmission";radioBroadcast.text=StoryRadioSystem.Message(storyRadioContext,StoryRadioSystem.Ready(Model.State,storyRadioContext));}
        }
        void ItemInput(string operation,Dictionary<string,object> payload=null)
        {payload=payload??new Dictionary<string,object>();payload["operation"]=operation;var result=Model.Perform("interaction_input",payload);if(itemError!=null)itemError.text=result.Ok?"":result.Message;UpdateItemState();if(result.Ok){Tick();if(FocusId=="generator"){string cue=operation=="pump"?"primer":operation=="isolate"||operation=="load"?"isolator":operation=="turn"||operation=="regrip"?"wrench":operation=="tool"?"key":operation=="fuel_valve"?"switch":"";if(cue.Length>0)atmosphere?.PlayEnvironment(cue,.65f);}else if(FocusId=="neighbor_signal"&&operation=="pulse")atmosphere?.PlayEnvironment("switch",.4f);}}
        void UpdateItemState()
        {
            if(modalKind!="item"||itemStatus==null)return;var s=Model.InteractionSnapshot();string kind=Str(s,"kind");bool ready=Str(s,"status")=="ready";
            if(kind=="generator")
            {atmosphere?.SetGeneratorIsolated(Bool(s,"isolated"));float p=Float(s,"pressure");string fault=Str(s,"fault"),detail=fault=="fastening"?"Крепление: "+Mathf.RoundToInt(Float(s,"tightening")/240*100)+"%":fault=="fuel"?"Подача: "+(Bool(s,"valve")?"открыта":"закрыта"):"Линия: "+Str(s,"load_route","не выбрана");itemStatus.text="Рубильник: "+(Bool(s,"isolated")?"отключён":"включён")+"\n"+detail+"\nДавление: "+Mathf.RoundToInt(p*100)+"%";generatorMechanism?.Set(p,Float(s,"tightening"),Float(s,"stroke"),Bool(s,"isolated"),FirstDaysSystem.GeneratorRunning(Model.State)&&!Bool(s,"isolated"),Str(s,"tool")=="wrench");generatorMechanism?.SetFuelValve(Bool(s,"valve"));BuildGeneratorInteraction(s);}
            else if(kind=="radio"){float strength=(float)InteractionSystem.RadioSignal(s);shownRadioSignal=Mathf.MoveTowards(shownRadioSignal,strength,Time.unscaledDeltaTime*.45f);itemStatus.text=(88+Float(s,"tuning")*20).ToString("F1")+" МГц";if(radioSignalLabel!=null)radioSignalLabel.text="Сигнал  "+Mathf.RoundToInt(shownRadioSignal*100)+"%";if(radioProgressLabel!=null)radioProgressLabel.text="Принято  "+Mathf.RoundToInt(Float(s,"stability")*100)+"%";houseRadio?.Set(Float(s,"tuning"));atmosphere?.SetRadio(shownRadioSignal);if(radioBroadcast!=null)radioBroadcast.text=storyRadioContext!=""?StoryRadioSystem.Message(storyRadioContext,StoryRadioSystem.Ready(Model.State,storyRadioContext)):ready?"«Местная сводка. После заката туман опускается к земле. Прямые солнечные лучи обжигают; туман и облака не защищают от ожогов. Нижняя дорога затоплена. К ночи ожидается едкий дождь: закройте оба окна — на сад и на соседний дом. Оставайтесь под крышей. Переходите только после заката, от укрытия к укрытию. Усадьба у лесной дороги: вода из цистерны, свет от генератора. На нижнюю затопленную дорогу не выходите до подтверждённого спада воды».":"Из помех проступает голос: «Местная сводка…»";}
            else if(kind=="neighbor_signal")itemStatus.text="Ответные вспышки: "+Int(s,"pulse_index")+" / 3";
            else itemStatus.text="Выполнено: "+Mathf.RoundToInt(Float(s,"progress")*100)+"%";
            if(kind=="generator"&&StoryToolboxSystem.Current(Model.State))
            {
                if(storyGeneratorGuide!=null)storyGeneratorGuide.text=StoryGeneratorGuide();
                string problem=StoryToolboxSystem.Problem(Model.State);if(itemError!=null&&problem.Length>0)itemError.text=problem;
            }
            var finish=CaptureButton("Equipment finish");if(finish!=null)finish.interactable=ready&&(kind!="generator"||!StoryToolboxSystem.Current(Model.State)||StoryToolboxSystem.Problem(Model.State)=="");
            UpdateStoryRadioActions();
        }
        void FinishItem()
        {
            string id=itemSession;var result=Model.Perform("interaction_finish",Payload("session",id));if(!result.Ok){if(itemError!=null)itemError.text=result.Message;return;}
            string kind=FocusId;itemSession="";CloseModal();if(kind=="generator"){generatorMechanism?.Set(.75f,240,0,false,FirstDaysSystem.GeneratorRunning(Model.State));SoundSubtitle("[Двигатель схватывает. Свет возвращается.]");}else if(kind=="pump")atmosphere?.PlayEnvironment("pour",.6f);else if(kind=="storage")atmosphere?.PlayEnvironment("drawer_open",.5f);else if(kind=="infirmary")atmosphere?.PlayEnvironment("bandage",.65f);Refresh();Notice(kind=="radio"?"Сводка записана в журнал.":result.Message);if(kind=="neighbor_signal")SelectObject("neighbor");
        }
    }
    public sealed class EquipmentRadioKeys : MonoBehaviour
    {
        public Action<float> Tune;void Update(){float direction=(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0);if(direction!=0)Tune?.Invoke(direction*Time.unscaledDeltaTime*.10f);}
    }
}
