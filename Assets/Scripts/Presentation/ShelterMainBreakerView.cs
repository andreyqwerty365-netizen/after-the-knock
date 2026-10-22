using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        MainBreakerMechanism activeMainBreaker;Text mainBreakerHint;Light mainBreakerInspectionLight;
        bool mainBreakerInPrologue;
        void OpenMainBreakerInteraction()
        {
            var state=Model.MainBreakerSnapshot();if(!Bool(state,"enabled"))return;World?.SyncMainBreaker(state);var breaker=World?.MainBreaker;if(breaker==null)return;
            string problem=MainlineSystem.Problem(Model.State,"main_breaker_move");if(problem.Length>0){Notice(problem,warm);return;}
            CloseModal(false);FocusId="main_breaker";modalKind="main_breaker";modalUI=Layer("Main breaker hands interaction",.025f);
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;
            ConfigureMainBreaker(World.Eye,false);
            var panel=Image("Main breaker compact instructions",modalUI.transform,InteractionRoundedSprite());panel.type=UnityEngine.UI.Image.Type.Sliced;panel.color=new Color(.025f,.033f,.029f,.93f);panel.rectTransform.anchorMin=panel.rectTransform.anchorMax=new Vector2(.5f,0);panel.rectTransform.pivot=new Vector2(.5f,0);panel.rectTransform.sizeDelta=new Vector2(920,118);panel.rectTransform.anchoredPosition=new Vector2(0,30);
            var text=Node("Main breaker gesture text",panel.transform);Fill(text,22,16,245,16);Vertical(text,5);Eyebrow(text,"ГЛАВНЫЙ РУБИЛЬНИК ДОМА");mainBreakerHint=Paragraph(text,"",19);
            var exit=Node("Main breaker return",panel.transform);exit.anchorMin=exit.anchorMax=new Vector2(1,.5f);exit.pivot=new Vector2(1,.5f);exit.sizeDelta=new Vector2(205,64);exit.anchoredPosition=new Vector2(-18,0);Vertical(exit,0);Choice(exit,"Отойти",CloseModal,false,19);
            RefreshMainBreakerHint();SyncInput();FadeIn(modalUI,.15f);
        }
        void ConfigureMainBreaker(Camera eye,bool inPrologue,RawImage surface=null)
        {
            mainBreakerInPrologue=inPrologue;World.SyncMainBreaker((inPrologue?PrologueModel:Model).MainBreakerSnapshot());activeMainBreaker=World.MainBreaker;
            activeMainBreaker.SetState((inPrologue?PrologueModel:Model).MainBreakerSnapshot(),true);
            eye.transform.position=activeMainBreaker.transform.TransformPoint(new Vector3(-.01f,.97f,-.19f));eye.transform.LookAt(activeMainBreaker.transform.TransformPoint(new Vector3(0,.075f,inPrologue?.20f:0)));eye.fieldOfView=42;
            if(inPrologue)atmosphere?.SetAcousticListener(eye.transform);
            if(mainBreakerInspectionLight==null){var lamp=new GameObject("Main breaker inspection light");lamp.transform.SetParent(transform,false);mainBreakerInspectionLight=lamp.AddComponent<Light>();mainBreakerInspectionLight.type=LightType.Spot;mainBreakerInspectionLight.color=new Color(.79f,.84f,.88f);mainBreakerInspectionLight.intensity=1.1f;mainBreakerInspectionLight.range=1.8f;mainBreakerInspectionLight.spotAngle=70;mainBreakerInspectionLight.shadows=LightShadows.Soft;mainBreakerInspectionLight.shadowBias=.01f;mainBreakerInspectionLight.shadowNormalBias=.02f;}
            mainBreakerInspectionLight.transform.position=activeMainBreaker.transform.TransformPoint(new Vector3(-.18f,.65f,.23f));mainBreakerInspectionLight.transform.LookAt(activeMainBreaker.transform.TransformPoint(new Vector3(0,.07f,0)));mainBreakerInspectionLight.enabled=true;
            MainBreakerControl("lever",activeMainBreaker.Lever,eye,Vector2.up,surface);MainBreakerControl("cover",activeMainBreaker.Cover,eye,Vector2.left,surface);
        }
        GameModel MainBreakerModel=>mainBreakerInPrologue?PrologueModel:Model;
        void MainBreakerControl(string part,Transform target,Camera eye,Vector2 direction,RawImage surface)
        {
            var image=Image("Main breaker input: "+part,modalUI.transform);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
            var input=image.gameObject.AddComponent<MainBreakerPartInput>();input.Target=target;input.Eye=eye;input.Surface=surface;input.Mechanism=activeMainBreaker;input.HitShape=MainBreakerMechanism.ControlShape(target);input.Direction=direction;
            input.Read=()=>Float(MainBreakerModel.MainBreakerSnapshot(),part);
            input.Begin=()=>{if(part=="lever"&&Float(MainBreakerModel.MainBreakerSnapshot(),"cover")<.75f){ShowMainBreakerHint("Сначала откройте защитную крышку до конца.");return false;}return true;};
            input.Preview=value=>activeMainBreaker?.Preview(part,value);input.Commit=value=>MoveMainBreakerPart(part,value);
        }
        void MoveMainBreakerPart(string part,float value)
        {
            if(activeMainBreaker==null)return;var model=MainBreakerModel;float before=Float(model.MainBreakerSnapshot(),part);var result=model.Perform("main_breaker_move",AfterTheKnock.C.Obj("source","main_breaker","part",part,"value",value));
            activeMainBreaker.SetState(model.MainBreakerSnapshot(),!Application.isPlaying);
            if(!result.Ok){ShowMainBreakerHint(result.Message);return;}
            if(Mathf.Abs(before-value)>.04f){if(part=="cover")PlayMainBreakerCover();else atmosphere?.PlayEnvironment("switch",.65f);}
            if(mainBreakerInPrologue)
            {
                float power=FirstDaysSystem.PowerOn(model.State)?Mathf.Clamp01(Float(model.State,"generator",68)/100f):0;World.Lighting.SetAtmosphere(power,0);World.Basement.SetPower(power>0);
                UpdateAuthoredPrologue();SavePrologue();
            }
            else Refresh();
            RefreshMainBreakerHint();
        }
        void PlayMainBreakerCover()
        {
            if(activeMainBreaker==null)return;var audio=activeMainBreaker.GetComponent<AudioSource>();if(audio==null){audio=activeMainBreaker.gameObject.AddComponent<AudioSource>();audio.playOnAwake=false;audio.spatialBlend=0;}
            audio.volume=atmosphere==null?.5f:atmosphere.MasterVolume*atmosphere.EffectsVolume;var clip=Resources.Load<AudioClip>("Audio/Toolbox/lid");if(clip!=null)audio.PlayOneShot(clip,.38f);
        }
        string MainBreakerGesture()
        {
            var state=MainBreakerModel.MainBreakerSnapshot();
            if(Float(state,"cover")<.75f)return "Зажмите крышку и потяните влево — за ней находится рычаг.";
            if(!Bool(state,"first_on"))return "Зажмите чёрную рукоятку и поднимите вверх до отметки «ВКЛ».";
            if(Bool(state,"failed"))return "Рубильник исправен. Двигатель в подвале остановился — нужно проверить генератор.";
            return Bool(state,"powered")?"Питание подключено. Рычаг можно опустить; крышку — закрыть движением вправо.":"Поднимите рукоятку до «ВКЛ», чтобы подать питание в дом.";
        }
        void ShowMainBreakerHint(string text)
        {if(mainBreakerInPrologue)ShowPrologueDoorHint(text);else if(mainBreakerHint!=null)mainBreakerHint.text=text;}
        void RefreshMainBreakerHint(){if(activeMainBreaker!=null&&!mainBreakerInPrologue&&mainBreakerHint!=null)mainBreakerHint.text=MainBreakerGesture();}
        void CloseMainBreakerInteraction()
        {
            if(mainBreakerInspectionLight!=null)mainBreakerInspectionLight.enabled=false;if(activeMainBreaker==null)return;
            if(modalUI!=null)foreach(var input in modalUI.GetComponentsInChildren<MainBreakerPartInput>())input.Finish();
            activeMainBreaker.Previewing=false;activeMainBreaker.SetState(MainBreakerModel.MainBreakerSnapshot(),true);activeMainBreaker=null;mainBreakerHint=null;mainBreakerInPrologue=false;
            if(World!=null)atmosphere?.SetAcousticListener(World.Eye.transform);
        }
    }
}
