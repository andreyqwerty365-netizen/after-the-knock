using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        FuelInspectionMechanism activeFuelInspection;Text fuelInspectionHint;RectTransform fuelInspectionPanel;
        void OpenFuelInspection()
        {
            if(!FuelInspectionSystem.Enabled(Model.State)){Notice("Осмотр бака пока недоступен.",warm);return;}
            string problem=MainlineSystem.Problem(Model.State,"fuel_inspection_move");if(problem.Length==0)problem=OpeningSystem.Problem(Model.State,"opening_check_fuel",AfterTheKnock.C.Obj());if(problem.Length>0){Notice(problem,warm);return;}
            CloseModal(false);World.SyncFuelInspection(Model.FuelInspectionSnapshot());activeFuelInspection=World.FuelInspection;
            if(activeFuelInspection==null){Notice("Бак пока недоступен.",warm);return;}
            activeFuelInspection.SetState(Model.FuelInspectionSnapshot(),true);activeFuelInspection.InspectionLight.enabled=true;
            FocusId="fuel_inspection";modalKind="fuel_inspection";modalUI=Layer("Fuel physical inspection",.025f);
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;
            World.Eye.transform.position=activeFuelInspection.transform.TransformPoint(new Vector3(.10f,.80f,-.90f));World.Eye.transform.LookAt(activeFuelInspection.transform.TransformPoint(new Vector3(0,.17f,0)));World.Eye.fieldOfView=48;
            FuelControl("cap",activeFuelInspection.Cap);FuelControl("rod",activeFuelInspection.Grip);
            var panel=Image("Fuel compact instructions",modalUI.transform,InteractionRoundedSprite());panel.type=UnityEngine.UI.Image.Type.Sliced;panel.color=new Color(.025f,.033f,.029f,.93f);panel.rectTransform.anchorMin=panel.rectTransform.anchorMax=new Vector2(.5f,0);panel.rectTransform.pivot=new Vector2(.5f,0);panel.rectTransform.sizeDelta=new Vector2(940,132);panel.rectTransform.anchoredPosition=new Vector2(0,30);
            fuelInspectionPanel=panel.rectTransform;var text=Node("Fuel gesture text",panel.transform);Fill(text,22,16,245,16);Vertical(text,5);Eyebrow(text,"ГЕНЕРАТОР / УРОВЕНЬ ТОПЛИВА");fuelInspectionHint=Paragraph(text,"",19);
            var exit=Node("Fuel return",panel.transform);exit.anchorMin=exit.anchorMax=new Vector2(1,.5f);exit.pivot=new Vector2(1,.5f);exit.sizeDelta=new Vector2(205,64);exit.anchoredPosition=new Vector2(-18,0);Vertical(exit,0);Choice(exit,"Отойти",CloseModal,false,19);
            RefreshFuelInspectionHint();SyncInput();FadeIn(modalUI,.15f);
        }
        void FuelControl(string part,Transform target)
        {
            var image=Image("Fuel input: "+part,modalUI.transform);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
            var input=image.gameObject.AddComponent<FuelPartInput>();input.Target=target;input.Eye=World.Eye;input.HitShape=MainBreakerMechanism.ControlShape(target);input.Mechanism=activeFuelInspection;input.Part=part;input.Read=()=>Float(Model.FuelInspectionSnapshot(),part);
            input.Begin=()=>
            {
                var s=Model.FuelInspectionSnapshot();if(Bool(s,"checked")){RefreshFuelInspectionHint();return false;}
                if(part=="rod"&&Float(s,"cap")<.9f){if(fuelInspectionHint!=null)fuelInspectionHint.text="Сначала полностью открутите металлическую пробку.";return false;}
                if(part=="cap"&&Float(s,"rod")>.02f){if(fuelInspectionHint!=null)fuelInspectionHint.text="Сначала опустите щуп обратно в бак.";return false;}return activeFuelInspection!=null;
            };
            input.Preview=value=>activeFuelInspection?.Preview(part,value);input.Commit=value=>MoveFuelPart(part,value);
        }
        void MoveFuelPart(string part,float value)
        {
            var before=Model.FuelInspectionSnapshot();var result=Model.Perform("fuel_inspection_move",AfterTheKnock.C.Obj("source","fuel_inspection","part",part,"value",value));
            activeFuelInspection?.SetState(Model.FuelInspectionSnapshot(),!Application.isPlaying);
            if(!result.Ok){if(fuelInspectionHint!=null)fuelInspectionHint.text=result.Message;return;}
            if(Mathf.Abs(Float(before,part)-value)>.04f)PlayFuelGesture(part);
            if(FuelInspectionSystem.Ready(Model.State)&&!Bool(Model.FuelInspectionSnapshot(),"checked")){result=Model.Perform("opening_check_fuel");Refresh();if(result.Ok){if(modalKind!="event"&&modalKind!="ending")ShowTransientActionResult("fuel_inspection_result","Топливо проверено",result.Message);return;}}
            RefreshFuelInspectionHint();if(!result.Ok&&fuelInspectionHint!=null)fuelInspectionHint.text=result.Message;
        }
        void RefreshFuelInspectionHint()
        {
            if(fuelInspectionHint==null)return;var s=Model.FuelInspectionSnapshot();
            if(fuelInspectionPanel!=null)fuelInspectionPanel.sizeDelta=new Vector2(940,132);
            fuelInspectionHint.text=Bool(s,"checked")?"Топливо проверено. Щуп на месте, бак закрыт.":Float(s,"rod")>.02f?(Bool(s,"observed")?(Bool(s,"has_fuel")?"На щупе виден след топлива. Опустите чёрную ручку обратно в бак.":"Щуп сухой. Опустите чёрную ручку обратно в бак."):"Вытяните щуп до конца, чтобы увидеть отметки."):Bool(s,"observed")?"Зажмите пробку и обведите мышью круг по часовой стрелке, чтобы закрыть бак.":Float(s,"cap")<.9f?"Зажмите пробку и обведите мышью круг против часовой стрелки, чтобы открутить её.":"Захватите чёрную ручку и потяните щуп вверх.";
        }
        void PlayFuelGesture(string part)
        {
            if(activeFuelInspection==null)return;var audio=activeFuelInspection.GetComponent<AudioSource>();if(audio==null){audio=activeFuelInspection.gameObject.AddComponent<AudioSource>();audio.playOnAwake=false;audio.spatialBlend=0;}
            audio.volume=atmosphere==null?.5f:atmosphere.MasterVolume*atmosphere.EffectsVolume;var clip=Resources.Load<AudioClip>("Audio/Toolbox/"+(part=="cap"?"latch":"tray"));if(clip!=null)audio.PlayOneShot(clip,.25f);
        }
        void CloseFuelInspection()
        {
            if(activeFuelInspection==null)return;if(modalUI!=null)foreach(var input in modalUI.GetComponentsInChildren<FuelPartInput>())input.Finish();
            activeFuelInspection.Previewing=false;activeFuelInspection.SetState(Model.FuelInspectionSnapshot(),true);activeFuelInspection.InspectionLight.enabled=false;activeFuelInspection=null;fuelInspectionHint=null;fuelInspectionPanel=null;
        }
    }
}

