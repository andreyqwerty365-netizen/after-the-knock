using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        FuelTransferMechanism waterTransfer, activeWaterTransfer;
        Text waterHint, waterProgress; Button waterFinish; bool closingWater;
        void OpenStoryWater()
        {
            if(!StoryWaterSystem.Enabled(Model.State))return;
            if(StoryWaterSystem.Resolved(Model.State)){OpenStoryWaterOutcome();return;}
            if(StoryWaterSystem.CanPrepare(Model.State)&&Float(Map(Get(Model.State,"resources")),"water")<=0){OpenStoryWaterRefusal();return;}
            var result=Model.Perform("story_water_begin",AfterTheKnock.C.Obj("source","water_canister"));
            if(!result.Ok){Notice(result.Message,warm);return;}
            CloseModal(false);
            if(waterTransfer==null){waterTransfer=FuelTransferMechanism.Install(World.transform);StoryWaterAppearance.Install(waterTransfer);}
            activeWaterTransfer=waterTransfer;activeWaterTransfer.gameObject.SetActive(true);activeWaterTransfer.Apply(Model.StoryWaterSnapshot(),true);activeWaterTransfer.InspectionLight.enabled=true;
            FocusId="water_canister";modalKind="story_water";modalUI=Layer("Drinking water / separate physical workbench",.025f);
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;HideRoomForItemInspection();
            World.Eye.transform.position=activeWaterTransfer.transform.TransformPoint(new Vector3(.05f,1.15f,-1.28f));World.Eye.transform.LookAt(activeWaterTransfer.transform.TransformPoint(new Vector3(.28f,.31f,0)));World.Eye.fieldOfView=48;
            foreach(string part in new[]{"cap","filter","tilt","cap_destination","filter_destination"})
            {
                string sourcePart=part.EndsWith("_destination")?part.Substring(0,part.Length-12):part;
                var image=Image("Water preparation input: "+part,modalUI.transform);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
                var input=image.gameObject.AddComponent<FuelTransferInput>();input.Mechanism=activeWaterTransfer;input.Target=activeWaterTransfer.Part(sourcePart);input.HitShape=FuelTransferMechanism.ControlShape(input.Target);input.Eye=World.Eye;input.Part=part;
                input.Read=()=>Float(Model.StoryWaterSnapshot(),sourcePart);input.Begin=()=>WaterBegin(sourcePart);input.Commit=v=>MoveWater(sourcePart,v);input.Pour=TickWater;input.Stopped=()=>activeWaterTransfer?.SetPouring(false);input.Changed=RefreshWaterHint;
            }
            var panel=Image("Water preparation instructions",modalUI.transform,InteractionRoundedSprite());panel.type=UnityEngine.UI.Image.Type.Sliced;panel.color=new Color(.021f,.043f,.057f,.96f);
            var r=panel.rectTransform;r.anchorMin=r.anchorMax=new Vector2(1,.5f);r.pivot=new Vector2(1,.5f);r.sizeDelta=new Vector2(390,750);r.anchoredPosition=new Vector2(-30,0);
            var body=Node("Water preparation contents",panel.transform);Fill(body,22,22,22,22);Vertical(body,8);
            Eyebrow(body,"ПОДВАЛ / ПИТЬЕВАЯ ВОДА");Heading(body,"Ночной запас",31);waterHint=Paragraph(body,"",19);var h=waterHint.GetComponent<LayoutElement>();h.minHeight=h.preferredHeight=93;
            waterProgress=Small(body,"",19,new Color(.55f,.81f,.89f));
            Small(body,"Канистра наполнена из уже проверенной цистерны. Отмерьте порцию дежурному. Чистая ткань задерживает сор; она не обеззараживает воду.",17,sage);
            Small(body,"Крышка — кругом против часовой стрелки. Снятый предмет перенесите щелчком или перетаскиванием. Ткань положите в воронку. Ручку тяните вправо; для возврата — влево. Затем верните крышку и закрутите по часовой стрелке.",17,sage);
            Small(body,"Подготовка бесплатна. Запас учитывается при наступлении ночи. Без подготовки при ночной раздаче можно пролить до 1 воды, один раз за эту ночь.",17,warm);
            waterFinish=Choice(body,"Подтвердить подготовку воды",FinishStoryWater,true,19);waterFinish.name="Story water finish";
            var exit=Node("Water preparation separate decisions",modalUI.transform);BottomLeft(exit,35,24,475,120);Vertical(exit,2);
            Choice(exit,"Отложить · подготовка сохранится",CloseModal,false,18).name="Story water postpone";
            Choice(exit,"Отказаться от подготовки…",OpenStoryWaterRefusal,false,18).name="Story water skip preview";
            modalUI.AddComponent<StoryWaterHintPulse>().Refresh=RefreshWaterHint;RefreshWaterHint();SyncInput();FadeIn(modalUI,.15f);
        }
        bool WaterBegin(string part)
        {
            var s=Model.StoryWaterSnapshot();string error="";
            if(activeWaterTransfer==null||StoryWaterSystem.Resolved(Model.State))return false;
            if(activeWaterTransfer.CarriedPart.Length>0)error="Сначала положите предмет на подсвеченное место.";
            else if(!activeWaterTransfer.IsReady(part))error="Дождитесь, пока предмет остановится.";
            else if(part!="tilt"&&Float(s,"tilt")>.05f)error="Сначала поставьте канистру вертикально.";
            else if(part=="tilt"&&(Float(s,"cap")<.95f||Float(s,"filter")<.95f))error="Сначала снимите крышку и положите чистую ткань в воронку.";
            if(error.Length>0){if(waterHint!=null)waterHint.text=error;return false;}return true;
        }
        void MoveWater(string part,float value)
        {
            var r=Model.Perform("story_water_move",AfterTheKnock.C.Obj("source","water_canister","part",part,"value",TransferModelValue(value)));
            activeWaterTransfer?.CancelPreview();activeWaterTransfer?.Apply(Model.StoryWaterSnapshot(),!Application.isPlaying);RefreshWaterHint();if(!r.Ok&&waterHint!=null)waterHint.text=r.Message;
        }
        void TickWater(float dt)
        {
            if(activeWaterTransfer==null)return;bool flow=activeWaterTransfer.CanFlow&&Float(Model.StoryWaterSnapshot(),"progress")<1;
            activeWaterTransfer.SetPouring(flow);if(!flow){RefreshWaterHint();return;}
            var r=Model.Perform("story_water_tick",AfterTheKnock.C.Obj("source","water_canister","tilt",TransferModelValue(activeWaterTransfer.ActualTilt),"dt",System.Math.Min(.1d,(double)dt)));
            activeWaterTransfer.SetProgress(Float(Model.StoryWaterSnapshot(),"progress"));RefreshWaterHint();if(!r.Ok){activeWaterTransfer.SetPouring(false);if(waterHint!=null)waterHint.text=r.Message;}
        }
        void RefreshWaterHint()
        {
            if(waterHint==null||activeWaterTransfer==null)return;var s=Model.StoryWaterSnapshot();string carried=activeWaterTransfer.CarriedPart;
            waterHint.text=carried.Length>0?activeWaterTransfer.IsCarrying?carried=="cap"?Float(s,"cap")<.5f?"Положите крышку на подсвеченное место на столе.":"Верните крышку на горловину и закрутите по кругу.":Float(s,"filter")<.5f?"Положите чистую ткань в подсвеченную воронку.":"Верните ткань на стол.":"Предмет опускается на место.":Bool(s,"ready")?"Порция дежурному отмерена, канистра с остатком закрыта. Подтвердите подготовку отдельно.":Float(s,"progress")>=1?Float(s,"tilt")>.05f?"Достаточно. Поставьте канистру вертикально.":Float(s,"cap")<=FuelTransferMechanism.CapThreadTravel?"Закрутите крышку по часовой стрелке.":"Возьмите крышку и верните на горловину.":Float(s,"cap")<.95f?"Открутите крышку круговым движением против часовой стрелки.":Float(s,"filter")<.95f?"Положите чистую ткань в воронку.":activeWaterTransfer.ActualTilt>.8f?"Слишком сильный наклон. Верните ручку немного влево.":"Наклоните за ручку вправо и удерживайте до отметки.";
            if(waterProgress!=null)waterProgress.text="Питьевая вода · налито "+Mathf.RoundToInt(Float(s,"progress")*100)+"%";
            if(waterFinish!=null)waterFinish.interactable=Bool(s,"ready")&&!StoryWaterSystem.Resolved(Model.State)&&carried.Length==0&&activeWaterTransfer.IsSettled;
            if(atmosphere!=null)activeWaterTransfer.SetAudioGain(atmosphere.MasterVolume,atmosphere.EffectsVolume);
        }
        void FinishStoryWater()
        {
            if(activeWaterTransfer==null||!activeWaterTransfer.IsSettled||activeWaterTransfer.CarriedPart.Length>0||!Bool(Model.StoryWaterSnapshot(),"ready"))return;
            var result=Model.Perform("story_water_finish");if(!result.Ok){Notice(result.Message,warm);return;}CloseModal();Refresh();ShowStoryWaterResult(result.Message);
        }
        void OpenStoryWaterRefusal()
        {
            var body=Overlay("story_water_refusal",710);Eyebrow(body,"НОЧНОЙ ЗАПАС / РЕШЕНИЕ");Heading(body,"Оставить как есть?",36);
            bool empty=Float(Map(Get(Model.State,"resources")),"water")<=0;
            var line=Paragraph(body,"",21);line.name="Story water refusal explanation";
            Choice(body,"Вернуться к воде",OpenStoryWater,true,20).name="Story water return";
            Choice(body,"Подтвердить отказ · потеря до 1 воды ночью",()=>{var r=Model.Perform("story_water_skip");if(!r.Ok){Notice(r.Message,warm);return;}CloseModal();Refresh();ShowStoryWaterResult(r.Message);},false,19).name="Story water refuse";
            Choice(body,"Отложить решение",CloseModal,false,18).name="Story water refusal postpone";
            MakeTransientDialogue(line,"",empty?"В запасе нет воды для переливания. Можно явно пропустить подготовку: отсутствующая вода не спишется. Пайки и дежурного выберете отдельно.":"Без отмеренной порции при ночной раздаче в спешке прольётся до 1 воды. Сам отказ не тратит время и не меняет запас. Частичная работа сохранится, пока решение не подтверждено.",()=>{});
        }
        void OpenStoryWaterOutcome()
        {
            var body=Overlay("story_water_outcome",730);Eyebrow(body,"НОЧНОЙ ЗАПАС / ПИТЬЕВАЯ ВОДА");Heading(body,Bool(Model.StoryWaterSnapshot(),"done")?"Вода подготовлена":"Подготовка пропущена",36);
            Paragraph(body,Bool(Model.StoryWaterSnapshot(),"done")?"Порция дежурному готова. Канистра закрыта.":"Порция не подготовлена. При ночной раздаче возможна потеря воды.",21);Choice(body,"Вернуться к обходу",CloseModal,true,20).name="Story water outcome close";
        }
        void ShowStoryWaterResult(string message)=>ShowTransientActionResult("story_water_outcome","Питьевая вода",message);
        void CloseStoryWater()
        {
            if(activeWaterTransfer==null||closingWater)return;closingWater=true;var actor=activeWaterTransfer;
            try{if(modalUI!=null)foreach(var i in modalUI.GetComponentsInChildren<FuelTransferInput>())i.Finish();actor.CancelPreview();actor.SetPouring(false);actor.Apply(Model.StoryWaterSnapshot(),true);actor.InspectionLight.enabled=false;actor.gameObject.SetActive(false);activeWaterTransfer=null;waterHint=waterProgress=null;waterFinish=null;}finally{closingWater=false;}
        }
    }
    public sealed class StoryWaterHintPulse:MonoBehaviour
    {
        public System.Action Refresh;void LateUpdate(){if(!TesterPresentationPause.IsPaused(this))Refresh?.Invoke();}
    }
}
