using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        FuelTransferMechanism fuelTransfer,activeFuelTransfer; Text transferHint,transferProgress; Button transferFinish; bool closingTransfer;
        static double TransferModelValue(float value)=>System.Math.Round((double)value,6);
        void OpenFuelTransfer(string id)
        {
            var offer=NightPreparationOffer(id)??Model.DayJobs().FirstOrDefault(j=>Str(j,"id")==id);if(offer==null){Notice("Этот источник уже разобран.",warm);return;}
            var result=Model.Perform("fuel_transfer_enable",AfterTheKnock.C.Obj("id",id));if(!result.Ok){Notice(result.Message,warm);return;}
            CloseModal(false);if(fuelTransfer==null)fuelTransfer=FuelTransferMechanism.Install(World.transform);activeFuelTransfer=fuelTransfer;activeFuelTransfer.gameObject.SetActive(true);activeFuelTransfer.Apply(Model.FuelTransferSnapshot(),true);activeFuelTransfer.InspectionLight.enabled=true;
            FocusId="fuel_transfer";modalKind="fuel_transfer";modalUI=Layer("Physical fuel transfer",.025f);
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;
            HideRoomForItemInspection();
            World.Eye.transform.position=activeFuelTransfer.transform.TransformPoint(new Vector3(.05f,1.15f,-1.28f));World.Eye.transform.LookAt(activeFuelTransfer.transform.TransformPoint(new Vector3(.28f,.31f,0)));World.Eye.fieldOfView=48;
            foreach(string part in new[]{"cap","filter","tilt","cap_destination","filter_destination"})
            {
                string sourcePart=part.EndsWith("_destination")?part.Substring(0,part.Length-12):part;
                var image=Image("Fuel transfer input: "+part,modalUI.transform);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
                var input=image.gameObject.AddComponent<FuelTransferInput>();input.Mechanism=activeFuelTransfer;input.Target=activeFuelTransfer.Part(sourcePart);input.HitShape=FuelTransferMechanism.ControlShape(input.Target);input.Eye=World.Eye;input.Part=part;
                input.Read=()=>Float(Model.FuelTransferSnapshot(),sourcePart);input.Begin=()=>TransferBegin(sourcePart);input.Commit=value=>MoveTransfer(sourcePart,value);input.Pour=TickTransfer;input.Stopped=()=>activeFuelTransfer?.SetPouring(false);input.Changed=RefreshTransferHint;
            }
            var panel=Image("Fuel transfer instructions",modalUI.transform,InteractionRoundedSprite());panel.type=UnityEngine.UI.Image.Type.Sliced;panel.color=new Color(.025f,.033f,.029f,.94f);var r=panel.rectTransform;r.anchorMin=r.anchorMax=new Vector2(1,.5f);r.pivot=new Vector2(1,.5f);r.sizeDelta=new Vector2(390,720);r.anchoredPosition=new Vector2(-30,0);
            var body=Node("Fuel transfer instructions contents",panel.transform);Fill(body,24,24,24,24);Vertical(body,10);Eyebrow(body,"ПОДВАЛ / ЧИСТОЕ ТОПЛИВО");Heading(body,"Слив через фильтр",31);transferHint=Paragraph(body,"",19);transferProgress=Small(body,"",19,sage);
            var hintLayout=transferHint.GetComponent<LayoutElement>();hintLayout.minHeight=hintLayout.preferredHeight=96;
            Small(body,"Крышку откручивайте круговым движением против часовой стрелки; на горловине закручивайте по часовой. Снятый предмет перенесите на подсвеченное место щелчком или перетаскиванием. Ручку канистры тяните вправо для наклона, влево для возврата.",17,sage);
            bool nightPreparation=NightPreparationJob(id);
            if(nightPreparation)NightPreparationInstructions(body,"fuel");
            else{string cost=StockText(Map(Get(offer,"cost")),true),reward=StockText(Map(Get(offer,"reward")),false);if(cost.Length>0)Small(body,"После завершения: "+cost,17,warm);Small(body,"Получится: "+reward,17,sage);}
            transferFinish=Choice(body,nightPreparation?"Закончить подготовку · бесплатно":"Закончить работу"+DurationLabel(Int(offer,"duration",180))+EnergyLabel("day_job",Payload("id",id)),FinishFuelTransfer,true,19);transferFinish.name=nightPreparation?"Night preparation finish: fuel":"Finish fuel transfer job";
            var exit=Node("Postpone fuel transfer",modalUI.transform);BottomLeft(exit,45,30,nightPreparation?420:290,nightPreparation?120:60);Vertical(exit,0);Choice(exit,"Отложить работу",CloseModal,false,19);
            if(nightPreparation)Choice(exit,"Отказаться · потеря до 1 топлива ночью",()=>OpenNightPreparationRefusal("fuel"),false,17).name="Night preparation skip: fuel";
            RefreshTransferHint();SyncInput();FadeIn(modalUI,.15f);
        }
        bool TransferBegin(string part)
        {
            var s=Model.FuelTransferSnapshot();string error="";
            if(activeFuelTransfer.CarriedPart.Length>0)error="Сначала положите предмет на подсвеченное место или верните повторным щелчком.";
            else if(!activeFuelTransfer.IsReady(part))error="Дождитесь, пока предмет остановится.";
            else if(Bool(s,"done"))error="Эта партия уже разобрана.";
            else if(part!="tilt"&&Float(s,"tilt")>.05f)error="Сначала верните канистру в вертикальное положение.";
            else if(part=="tilt"&&(Float(s,"cap")<.95f||Float(s,"filter")<.95f))error="Сначала открутите крышку и установите фильтр в воронку.";
            if(error.Length>0){if(transferHint!=null)transferHint.text=error;return false;}return true;
        }
        void MoveTransfer(string part,float value)
        {
            var result=Model.Perform("fuel_transfer_move",AfterTheKnock.C.Obj("source","fuel_transfer","part",part,"value",TransferModelValue(value)));activeFuelTransfer?.CancelPreview();activeFuelTransfer?.Apply(Model.FuelTransferSnapshot(),!Application.isPlaying);RefreshTransferHint();if(!result.Ok&&transferHint!=null)transferHint.text=result.Message;
            else if(part!="tilt"){var clip=Resources.Load<AudioClip>(part=="cap"?"Audio/Mixkit/switch":"Audio/Mixkit/page");if(clip!=null&&sounds!=null)sounds.PlayOneShot(clip,.18f);}
        }
        void TickTransfer(float dt)
        {
            if(activeFuelTransfer==null)return;var s=Model.FuelTransferSnapshot();bool flow=activeFuelTransfer.CanFlow&&Float(s,"progress")<1;
            activeFuelTransfer.SetPouring(flow);if(!flow){RefreshTransferHint();return;}
            var result=Model.Perform("fuel_transfer_tick",AfterTheKnock.C.Obj("source","fuel_transfer","tilt",TransferModelValue(activeFuelTransfer.ActualTilt),"dt",System.Math.Min(.1d,(double)dt)));
            activeFuelTransfer.SetProgress(Float(Model.FuelTransferSnapshot(),"progress"));RefreshTransferHint();if(!result.Ok){activeFuelTransfer.SetPouring(false);if(transferHint!=null)transferHint.text=result.Message;}
        }
        void RefreshTransferHint()
        {
            if(transferHint==null)return;var s=Model.FuelTransferSnapshot();float p=Float(s,"progress");
            string carried=activeFuelTransfer==null?"":activeFuelTransfer.CarriedPart;
            transferHint.text=carried.Length>0?activeFuelTransfer.IsCarrying?carried=="cap"?Float(s,"cap")<.5f?"Крышка откручена. Щёлкните по подсвеченному месту на столе.":"Положите крышку на подсвеченную горловину, затем закрутите по кругу.":Float(s,"filter")<.5f?"Фильтр в руке. Щёлкните по подсвеченной воронке.":"Щёлкните по подсвеченному месту на столе, чтобы убрать фильтр.":"Предмет плавно возвращается на место.":Bool(s,"done")?"Партия топлива разобрана.":Bool(s,"ready")?"Всё закрыто. Можно закончить работу и учесть топливо в запасе.":p>=1?Float(s,"tilt")>.05f?"Чистое топливо слито до отметки. Верните канистру в исходное положение.":Float(s,"cap")<.5f?"Зажмите крышку и обведите мышью круг по часовой стрелке.":"Возьмите крышку со стола и нажмите на подсвеченную горловину.":Float(s,"cap")<.95f?"Зажмите крышку и обведите мышью круг против часовой стрелки.":Float(s,"filter")<.95f?"Возьмите тканевый фильтр и положите в воронку.":activeFuelTransfer!=null&&activeFuelTransfer.ActualTilt>.80f?"Слишком сильный наклон. Немного верните ручку влево — потерь топлива нет.":"Наклоните канистру за ручку и удерживайте, пока уровень не достигнет отметки.";
            bool nightPreparation=NightPreparationJob(Str(s,"job"));
            if(Bool(s,"ready")&&nightPreparation)transferHint.text="Чистое топливо готово, крышка закрыта. Подтвердите подготовку ночного запаса.";
            if(Bool(s,"ready")&&!nightPreparation&&Model.TimeCycleEnabled&&TimeCycleSystem.Phase(Model.State)!="evening")transferHint.text="Топливо подготовлено. Закончить работу можно вечером; подготовка сохранится.";
            if(transferProgress!=null)transferProgress.text="Налито до отметки: "+Mathf.RoundToInt(p*100)+"%";
            if(transferFinish!=null)transferFinish.interactable=carried.Length==0&&activeFuelTransfer.IsSettled&&Bool(s,"ready")&&!Bool(s,"done")&&(!Model.TimeCycleEnabled||TimeCycleSystem.Phase(Model.State)=="evening")&&(!nightPreparation||NightPreparationPending("fuel"));
        }
        void FinishFuelTransfer()
        {
            var s=Model.FuelTransferSnapshot();if(!Bool(s,"ready")||Bool(s,"done")||activeFuelTransfer==null||activeFuelTransfer.CarriedPart.Length>0||!activeFuelTransfer.IsSettled)return;string id=Str(s,"job");CloseModal();var result=NightPreparationJob(id)?Model.Perform("night_preparation_finish",Payload("kind","fuel")):Model.Perform("day_job",Payload("id",id));Refresh();if(!result.Ok){Notice(result.Message,warm);return;}
            if(modalKind=="event"||modalKind=="ending")return;ShowTransientActionResult("supply_work_result","Топливо подготовлено",result.Message);
        }
        void CloseFuelTransfer()
        {
            if(activeFuelTransfer==null||closingTransfer)return;closingTransfer=true;var actor=activeFuelTransfer;
            try{if(modalUI!=null)foreach(var input in modalUI.GetComponentsInChildren<FuelTransferInput>())input.Finish();actor.CancelPreview();actor.SetPouring(false);actor.Apply(Model.FuelTransferSnapshot(),true);actor.InspectionLight.enabled=false;actor.gameObject.SetActive(false);activeFuelTransfer=null;transferHint=transferProgress=null;transferFinish=null;}finally{closingTransfer=false;}
        }
    }
}
