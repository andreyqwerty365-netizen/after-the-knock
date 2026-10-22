using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        CisternMechanism activeCistern;Text cisternHint;
        void OpenCisternInspection()
        {
            if(!CisternInspectionSystem.Enabled(Model.State)){Notice("Осмотр цистерны пока недоступен.",warm);return;}
            string problem=MainlineSystem.Problem(Model.State,"cistern_inspection_move");if(problem.Length==0)problem=OpeningSystem.Problem(Model.State,"opening_check_water",AfterTheKnock.C.Obj());if(problem.Length>0){Notice(problem,warm);return;}
            CloseModal(false);World.SyncCistern(Model.CisternInspectionSnapshot());activeCistern=World.Cistern;
            if(activeCistern==null){Notice("Цистерна пока недоступна.",warm);return;}
            activeCistern.SetState(Model.CisternInspectionSnapshot(),true);activeCistern.InspectionLight.enabled=true;
            FocusId="cistern";modalKind="cistern";modalUI=Layer("Cistern physical inspection",.025f);
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;
            World.Eye.transform.position=activeCistern.transform.TransformPoint(new Vector3(0,1.48f,1.30f));World.Eye.transform.LookAt(activeCistern.transform.TransformPoint(new Vector3(0,.64f,0)));World.Eye.fieldOfView=52;
            CisternControl("water",activeCistern.Water,true);CisternControl("lid",activeCistern.Lid,false);
            var panel=Image("Cistern compact instructions",modalUI.transform,InteractionRoundedSprite());panel.type=UnityEngine.UI.Image.Type.Sliced;panel.color=new Color(.025f,.033f,.029f,.93f);panel.rectTransform.anchorMin=panel.rectTransform.anchorMax=new Vector2(.5f,0);panel.rectTransform.pivot=new Vector2(.5f,0);panel.rectTransform.sizeDelta=new Vector2(920,118);panel.rectTransform.anchoredPosition=new Vector2(0,30);
            var text=Node("Cistern gesture text",panel.transform);Fill(text,22,16,245,16);Vertical(text,5);Eyebrow(text,"ЦИСТЕРНА / ОСМОТР ВОДЫ");cisternHint=Paragraph(text,"",19);
            var exit=Node("Cistern return",panel.transform);exit.anchorMin=exit.anchorMax=new Vector2(1,.5f);exit.pivot=new Vector2(1,.5f);exit.sizeDelta=new Vector2(205,64);exit.anchoredPosition=new Vector2(-18,0);Vertical(exit,0);Choice(exit,"Отойти",CloseModal,false,19);
            RefreshCisternHint();SyncInput();FadeIn(modalUI,.15f);
        }
        void CisternControl(string part,Transform target,bool observe)
        {
            var image=Image("Cistern input: "+part,modalUI.transform);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
            var input=image.gameObject.AddComponent<CisternPartInput>();input.Target=target;input.Eye=World.Eye;input.HitShape=CisternMechanism.ControlShape(target);input.Mechanism=activeCistern;input.Observation=observe;
            input.Read=()=>Float(Model.CisternInspectionSnapshot(),observe?"progress":"lid");
            input.Begin=()=>
            {
                var s=Model.CisternInspectionSnapshot();if(observe&&Float(s,"lid")<.75f){if(cisternHint!=null)cisternHint.text="Сначала поднимите крышку — вода пока не видна.";return false;}
                if(observe&&Bool(s,"checked")){RefreshCisternHint();return false;}return activeCistern!=null;
            };
            input.Preview=value=>{if(activeCistern==null)return;if(observe){activeCistern.PreviewObservation(value);if(cisternHint!=null)cisternHint.text="Осмотр уровня и поверхности воды: "+Mathf.RoundToInt(value*100)+"%.";}else activeCistern.PreviewLid(value);};
            input.Commit=value=>MoveCisternPart(observe,value);
            if(observe)input.Completed=CompleteCisternInspection;
        }
        void MoveCisternPart(bool observe,float value)
        {
            var before=Model.CisternInspectionSnapshot();var result=Model.Perform(observe?"cistern_inspection_observe":"cistern_inspection_move",AfterTheKnock.C.Obj("source","cistern","part","lid","value",value));
            activeCistern?.SetState(Model.CisternInspectionSnapshot(),!Application.isPlaying);
            if(!result.Ok){if(cisternHint!=null)cisternHint.text=result.Message;return;}
            if(!observe&&Mathf.Abs(Float(before,"lid")-value)>.04f)PlayCisternLid();RefreshCisternHint();
        }
        void CompleteCisternInspection()
        {
            if(!CisternInspectionSystem.Ready(Model.State)||Bool(Model.CisternInspectionSnapshot(),"checked"))return;
            var result=Model.Perform("opening_check_water");Refresh();RefreshCisternHint();if(!result.Ok&&cisternHint!=null)cisternHint.text=result.Message;
        }
        void RefreshCisternHint()
        {
            if(cisternHint==null)return;var s=Model.CisternInspectionSnapshot();cisternHint.text=Bool(s,"checked")?"Уровень воды проверен и записан. Можно закрыть крышку.":Float(s,"lid")<.75f?"Захватите металлическую крышку и потяните вверх.":"Зажмите левую кнопку мыши над видимой водой на секунду, чтобы осмотреть уровень и поверхность. Осмотр: "+Mathf.RoundToInt(Float(s,"progress")*100)+"%.";
        }
        void PlayCisternLid()
        {
            if(activeCistern==null)return;var audio=activeCistern.GetComponent<AudioSource>();if(audio==null){audio=activeCistern.gameObject.AddComponent<AudioSource>();audio.playOnAwake=false;audio.spatialBlend=0;}
            audio.volume=atmosphere==null?.5f:atmosphere.MasterVolume*atmosphere.EffectsVolume;var clip=Resources.Load<AudioClip>("Audio/Toolbox/lid");if(clip!=null)audio.PlayOneShot(clip,.28f);
        }
        void CloseCisternInspection()
        {
            if(activeCistern==null)return;if(modalUI!=null)foreach(var input in modalUI.GetComponentsInChildren<CisternPartInput>())input.Finish();
            activeCistern.Previewing=false;activeCistern.WaterHover(false);activeCistern.SetState(Model.CisternInspectionSnapshot(),true);activeCistern.InspectionLight.enabled=false;activeCistern=null;cisternHint=null;
        }
    }
}
