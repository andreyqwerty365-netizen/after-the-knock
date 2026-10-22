using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        RationCrateMechanism rationCrate,activeRationCrate;
        Text rationHint,rationProgress;
        Button rationFinish;
        bool closingRation;
        void OpenRationCrate(string id)
        {
            var job=NightPreparationOffer(id)??Model.DayJobs().FirstOrDefault(j=>Str(j,"id")==id);
            if(job==null){Notice("Этот запас уже разобран.",warm);return;}
            var result=Model.Perform("ration_crate_enable",AfterTheKnock.C.Obj("id",id));
            if(!result.Ok){Notice(result.Message,warm);return;}
            CloseModal(false);
            if(rationCrate==null)rationCrate=RationCrateMechanism.Install(World.transform,bodyFont);
            activeRationCrate=rationCrate;activeRationCrate.gameObject.SetActive(true);activeRationCrate.Apply(Model.RationCrateSnapshot(),true);activeRationCrate.InspectionLight.enabled=true;
            FocusId="ration_crate";modalKind="ration_crate";modalUI=Layer("Physical ration crate",.025f);
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;
            HideRoomForItemInspection();
            World.Eye.transform.position=activeRationCrate.transform.TransformPoint(new Vector3(.10f,1.13f,-1.50f));World.Eye.transform.LookAt(activeRationCrate.transform.TransformPoint(new Vector3(.23f,.10f,.10f)));World.Eye.fieldOfView=48;
            foreach(string part in new[]{"latch_left","latch_right","lid","package_0","package_1","package_2","stock_destination","reject_destination"})
            {
                var image=Image("Ration crate input: "+part,modalUI.transform);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
                var input=image.gameObject.AddComponent<RationCrateInput>();input.Mechanism=activeRationCrate;input.Target=activeRationCrate.Part(part);input.HitShape=activeRationCrate.ControlShape(part);input.Eye=World.Eye;input.Part=part;
                input.Read=()=>Float(Model.RationCrateSnapshot(),part);input.Begin=()=>RationBegin(part);input.Commit=value=>MoveRation(part,value);input.Place=PlaceRation;input.Changed=RefreshRationHint;
            }
            var panel=Image("Ration crate instructions",modalUI.transform,InteractionRoundedSprite());panel.type=UnityEngine.UI.Image.Type.Sliced;panel.color=new Color(.025f,.033f,.029f,.94f);
            var rect=panel.rectTransform;rect.anchorMin=rect.anchorMax=new Vector2(1,.5f);rect.pivot=new Vector2(1,.5f);rect.sizeDelta=new Vector2(390,650);rect.anchoredPosition=new Vector2(-30,0);
            var body=Node("Ration instructions contents",panel.transform);Fill(body,24,24,24,24);Vertical(body,10);Eyebrow(body,NightPreparationJob(id)?"КУХНЯ / НОЧНОЙ ПАЁК":"КЛАДОВАЯ / АВАРИЙНЫЙ ЗАПАС");Heading(body,"Разобрать пайки",31);rationHint=Paragraph(body,"",19);rationProgress=Small(body,"",19,sage);
            bool nightPreparation=NightPreparationJob(id);
            if(nightPreparation)rect.sizeDelta=new Vector2(390,740);
            Small(body,nightPreparation?"Поднимите обе скобы и откройте крышку. Банку с рваной этикеткой и красным крестом — «Отдельно», две целые — «В запас». Щёлкните по банке, затем по лотку или перетащите. Повторный щелчок вернёт банку в ящик.":"Поднимите скобы мышью вверх или щёлкните по ним. Откройте крышку. Берите банки в любом порядке: две — «В запас», одну — «Отдельно». Щёлкните по банке, затем по лотку или перетащите. Повторный щелчок по поднятой банке вернёт её в ящик.",17,sage);
            if(nightPreparation)NightPreparationInstructions(body,"rations");
            else{string cost=StockText(Map(Get(job,"cost")),true);if(cost.Length>0)Small(body,"После завершения: "+cost,17,warm);Small(body,"Получится: "+StockText(Map(Get(job,"reward")),false),17,sage);}
            rationFinish=Choice(body,nightPreparation?"Закончить подготовку · бесплатно":"Закончить работу"+DurationLabel(Int(job,"duration",150))+EnergyLabel("day_job",Payload("id",id)),FinishRationCrate,true,19);rationFinish.name=nightPreparation?"Night preparation finish: rations":"Finish ration crate job";
            var exit=Node("Postpone ration crate",modalUI.transform);BottomLeft(exit,45,30,nightPreparation?420:290,nightPreparation?120:60);Vertical(exit,0);Choice(exit,"Отложить работу",CloseModal,false,19);
            if(nightPreparation)Choice(exit,"Отказаться · потеря до 1 еды ночью",()=>OpenNightPreparationRefusal("rations"),false,17).name="Night preparation skip: rations";
            RefreshRationHint();SyncInput();FadeIn(modalUI,.15f);
        }
        bool RationBegin(string part)
        {
            var state=Model.RationCrateSnapshot();string error="";
            if(Bool(state,"done"))error="Эта партия уже разобрана.";
            else if(!activeRationCrate.IsSettled)error="Дождитесь, пока предмет остановится.";
            else if(part.StartsWith("package_")&&Float(state,"lid")<.95f)error="Сначала полностью сдвиньте крышку.";
            else if(part=="lid"&&(Float(state,"latch_left")<.95f||Float(state,"latch_right")<.95f))error="Сначала отведите обе скобы.";
            else if(part.StartsWith("latch_")&&Float(state,"lid")>.05f)error="Сначала задвиньте крышку ящика.";
            if(error.Length==0){RefreshRationHint();return true;}
            if(rationHint!=null)rationHint.text=error;return false;
        }
        void MoveRation(string part,float value)
        {
            var result=Model.Perform("ration_crate_move",AfterTheKnock.C.Obj("source","ration_crate","part",part,"value",System.Math.Round((double)value,6)));
            activeRationCrate.CancelPreview();activeRationCrate.Apply(Model.RationCrateSnapshot());RefreshRationHint();
            if(!result.Ok){if(rationHint!=null)rationHint.text=result.Message;return;}
            RationSound(part=="lid"?"Audio/Toolbox/lid":"Audio/Toolbox/latch");
        }
        void PlaceRation(int index,string bin)
        {
            var result=Model.Perform("ration_crate_place",AfterTheKnock.C.Obj("source","ration_crate","index",index,"bin",bin));
            activeRationCrate.Apply(Model.RationCrateSnapshot());RefreshRationHint();
            if(!result.Ok){if(rationHint!=null)rationHint.text=result.Message;return;}
            RationSound("Audio/Toolbox/tray");
        }
        void RationSound(string path){var clip=Resources.Load<AudioClip>(path);if(clip!=null&&sounds!=null)sounds.PlayOneShot(clip,.20f);}
        void RefreshRationHint()
        {
            if(rationHint==null)return;
            var state=Model.RationCrateSnapshot();int count=Enumerable.Range(0,3).Count(i=>Str(state,"package_"+i).Length>0);
            rationProgress.text="Разобрано упаковок: "+count+" / 3";
            rationHint.text=Bool(state,"done")?"Партия уже разобрана.":Bool(state,"ready")?"Ящик закрыт. Можно закончить работу и учесть пригодные порции.":count==3?Float(state,"lid")>.05f?"Верните крышку вперёд, затем закройте обе скобы.":"Закройте обе скобы ящика.":Float(state,"latch_left")<.95f||Float(state,"latch_right")<.95f?"Поднимите две скобы на ящике.":Float(state,"lid")<.95f?"Сдвиньте крышку назад, чтобы достать упаковки.":"Берите банки в любом порядке. Выберите две в запас, одну отложите отдельно. Уже отложенную банку можно взять снова.";
            if(activeRationCrate.CarriedPackage>=0)rationHint.text="Банка в руке. Выберите лоток «В запас» или «Отдельно». Повторный щелчок по банке вернёт её в ящик и освободит место.";
            bool nightPreparation=NightPreparationJob(Str(state,"job"));
            bool safe=Str(state,"package_2")=="reject";
            if(nightPreparation&&Bool(state,"ready"))rationHint.text=safe?"Повреждённая банка отдельно, ящик закрыт. Подтвердите подготовку пайков.":"Банка с красным крестом попала в запас. Откройте ящик, верните банки и отложите повреждённую отдельно.";
            if(Bool(state,"ready")&&!nightPreparation&&Model.TimeCycleEnabled&&TimeCycleSystem.Phase(Model.State)!="evening")rationHint.text="Пайки подготовлены. Закончить работу можно вечером; подготовка сохранится.";
            rationFinish.interactable=Bool(state,"ready")&&!Bool(state,"done")&&activeRationCrate.IsSettled&&activeRationCrate.CarriedPackage<0&&(!Model.TimeCycleEnabled||TimeCycleSystem.Phase(Model.State)=="evening")&&(!nightPreparation||safe&&NightPreparationPending("rations"));
        }
        void FinishRationCrate()
        {
            var state=Model.RationCrateSnapshot();if(!Bool(state,"ready")||Bool(state,"done")||activeRationCrate==null||!activeRationCrate.IsSettled||activeRationCrate.CarriedPackage>=0)return;
            string id=Str(state,"job");CloseModal();var result=NightPreparationJob(id)?Model.Perform("night_preparation_finish",Payload("kind","rations")):Model.Perform("day_job",Payload("id",id));Refresh();
            if(!result.Ok){Notice(result.Message,warm);return;}
            if(modalKind=="event"||modalKind=="ending")return;
            ShowTransientActionResult("supply_work_result","Пайки разобраны",result.Message);
        }
        void CloseRationCrate()
        {
            if(activeRationCrate==null||closingRation)return;
            closingRation=true;
            try
            {
                if(modalUI!=null)foreach(var input in modalUI.GetComponentsInChildren<RationCrateInput>())input.Cancel();
                activeRationCrate.CancelPreview();activeRationCrate.EndPackage();activeRationCrate.Apply(Model.RationCrateSnapshot(),true);activeRationCrate.InspectionLight.enabled=false;activeRationCrate.gameObject.SetActive(false);activeRationCrate=null;rationHint=rationProgress=null;rationFinish=null;
            }
            finally{closingRation=false;}
        }
    }
}
