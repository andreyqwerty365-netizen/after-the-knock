using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        ToolboxMechanism activeToolbox;Text toolboxHint;Button storyToolboxReturn;Coroutine toolboxPickup;AudioSource toolboxSound;Light toolboxInspectionLight;
        void OpenToolboxInteraction()
        {
            var box=World?.Basement?.Toolbox;if(box==null){Notice("Ящик пока недоступен.",warm);return;}
            string problem=OpeningSystem.Problem(Model.State,"interaction_pickup_wrench",Payload("source","basement_tools"));
            if(problem!=""){Notice(problem,warm);return;}
            bool story=StoryToolboxSystem.Current(Model.State);
            if(story){var brief=Model.Perform("interaction_story_toolbox");if(!brief.Ok){Notice(brief.Message,warm);return;}}
            CloseModal(false);activeToolbox=box;box.SetState(Model.ToolboxSnapshot(),true);FocusId="basement_tools";modalKind="toolbox";modalUI=Layer("Toolbox hands interaction",.025f);
            itemEyePosition=World.Eye.transform.position;itemEyeRotation=World.Eye.transform.rotation;itemEyeFov=World.Eye.fieldOfView;itemCameraActive=true;
            World.Eye.transform.position=box.transform.TransformPoint(new Vector3(-.16f,.80f,.62f));World.Eye.transform.LookAt(box.transform.TransformPoint(new Vector3(-.17f,.10f,0)));World.Eye.fieldOfView=45;
            if(toolboxInspectionLight==null){var lamp=new GameObject("Toolbox inspection light");lamp.transform.SetParent(transform,false);toolboxInspectionLight=lamp.AddComponent<Light>();toolboxInspectionLight.type=LightType.Spot;toolboxInspectionLight.color=new Color(1,.91f,.79f);toolboxInspectionLight.intensity=.8f;toolboxInspectionLight.range=1.5f;toolboxInspectionLight.spotAngle=70;toolboxInspectionLight.shadows=LightShadows.Soft;toolboxInspectionLight.shadowBias=.015f;toolboxInspectionLight.shadowNormalBias=.025f;}
            toolboxInspectionLight.transform.position=box.transform.TransformPoint(new Vector3(0,.72f,-.18f));toolboxInspectionLight.transform.LookAt(box.transform.TransformPoint(new Vector3(0,.045f,0)));toolboxInspectionLight.enabled=true;
            ToolboxControl("tray",box.Tray,true);ToolboxControl("wrench",box.Wrench,false);ToolboxControl("lid",box.Lid,true);ToolboxControl("left",box.Left,false);ToolboxControl("right",box.Right,false);
            var panel=Image("Toolbox compact instructions",modalUI.transform,InteractionRoundedSprite());panel.type=UnityEngine.UI.Image.Type.Sliced;panel.color=new Color(.025f,.033f,.029f,.93f);panel.rectTransform.anchorMin=new Vector2(.5f,0);panel.rectTransform.anchorMax=new Vector2(.5f,0);panel.rectTransform.pivot=new Vector2(.5f,0);panel.rectTransform.sizeDelta=new Vector2(920,story?230:118);panel.rectTransform.anchoredPosition=new Vector2(0,30);
            var text=Node("Toolbox gesture text",panel.transform);Fill(text,22,16,245,16);Vertical(text,5);Eyebrow(text,"ЯЩИК С ИНСТРУМЕНТАМИ");toolboxHint=Paragraph(text,"",story?16:19);toolboxHint.name="Toolbox current gesture";
            var exit=Node("Toolbox return",panel.transform);exit.anchorMin=exit.anchorMax=new Vector2(1,.5f);exit.pivot=new Vector2(1,.5f);exit.sizeDelta=new Vector2(205,64);exit.anchoredPosition=new Vector2(-18,0);Vertical(exit,0);Choice(exit,"Отойти",CloseModal,false,19);
            storyToolboxReturn=null;
            if(story){exit.sizeDelta=new Vector2(205,148);storyToolboxReturn=Choice(exit,"Вернуться к генератору",ReturnFromStoryToolbox,true,17);storyToolboxReturn.name="Story toolbox return to generator";}
            RefreshToolboxHint();SyncInput();FadeIn(modalUI,.15f);
        }
        void ToolboxControl(string part,Transform target,bool drag)
        {
            var image=Image("Toolbox input: "+part,modalUI.transform);image.color=Color.clear;image.raycastTarget=true;image.canvasRenderer.cullTransparentMesh=false;
            var input=image.gameObject.AddComponent<ToolboxPartInput>();input.Target=target;input.Eye=World.Eye;input.Mechanism=activeToolbox;input.HitShape=ToolboxMechanism.ControlShape(target,part=="left"||part=="right"?.012f:.004f);input.DragControl=drag;
            input.Read=()=>Float(Model.ToolboxSnapshot(),part);
            input.Limit=value=>part=="lid"&&Float(Model.ToolboxSnapshot(),"tray")>.025f?Mathf.Max((float)ToolboxSystem.OpenEnough,value):value;
            input.Begin=()=>
            {
                if(activeToolbox==null||activeToolbox.PickingUp)return false;
                string problem=part=="wrench"?Bool(Model.ToolboxSnapshot(),"owned")?"Ключ уже при мне.":ToolboxSystem.CanTake(Model.State)?"":"Ключ пока под лотком.":ToolboxSystem.Problem(Model.State,part,drag?(object)1d:!Bool(Model.ToolboxSnapshot(),part));
                if(problem.Length>0){if(toolboxHint!=null)toolboxHint.text=problem;return false;}return true;
            };
            input.Preview=value=>activeToolbox?.Preview(part,value);
            input.Commit=value=>MoveToolboxPart(part,value);
            input.Press=()=>{if(part=="wrench"){if(Application.isPlaying)toolboxPickup=StartCoroutine(TakeToolboxWrench());else FinishToolboxPickup(activeToolbox);}else MoveToolboxPart(part,!Bool(Model.ToolboxSnapshot(),part));};
        }
        void MoveToolboxPart(string part,object value)
        {
            var before=Model.ToolboxSnapshot();var result=Model.Perform("interaction_toolbox",AfterTheKnock.C.Obj("source","basement_tools","part",part,"value",value));
            activeToolbox?.SetState(Model.ToolboxSnapshot(),!Application.isPlaying);
            if(!result.Ok){if(toolboxHint!=null)toolboxHint.text=result.Message;return;}
            bool moved=value is bool?(bool)value!=Bool(before,part):Mathf.Abs(System.Convert.ToSingle(value)-Float(before,part))>.04f;
            if(moved)PlayToolboxSound(part=="left"||part=="right"?"latch":part,part=="lid"?.42f:.55f);
            RefreshToolboxHint();
        }
        IEnumerator TakeToolboxWrench()
        {
            var box=activeToolbox;box.PickingUp=true;float elapsed=0;
            while(elapsed<.28f){elapsed+=Time.unscaledDeltaTime;box.PreviewPickup(Mathf.SmoothStep(0,1,elapsed/.28f));yield return null;}
            FinishToolboxPickup(box);
        }
        void FinishToolboxPickup(ToolboxMechanism box)
        {
            var result=Model.Perform("interaction_pickup_wrench",Payload("source","basement_tools"));box.ResetPickup();toolboxPickup=null;
            if(result.Ok){PlayToolboxSound("wrench_pickup",.6f);box.Wrench.GetComponent<ObjectContour>()?.SetHover(false);RefreshToolboxHint();}
            else if(toolboxHint!=null)toolboxHint.text=result.Message;
        }
        void RefreshToolboxHint()
        {
            if(toolboxHint==null)return;var state=Model.ToolboxSnapshot();
            toolboxHint.text=Bool(state,"owned")?"Ключ при мне. Можно вернуться к генератору или закрыть ящик.":!Bool(state,"left")||!Bool(state,"right")?"Нажмите на обе металлические защёлки на передней кромке.":Float(state,"lid")<ToolboxSystem.OpenEnough?"Захватите крышку мышью и потяните вверх.":Float(state,"tray")<ToolboxSystem.TrayClear?"Потяните лоток вверх — он выйдет из ящика и встанет рядом.":"Гаечный ключ на дне. Нажмите на него, чтобы забрать.";
            if(StoryToolboxSystem.Current(Model.State))
            {
                if(Bool(state,"owned"))toolboxHint.text=Float(state,"tray")>.025f?"Верну лоток внутрь ящика: потяну вниз.":Float(state,"lid")>.025f?"Опущу крышку до конца.":Bool(state,"left")||Bool(state,"right")?"Закрою обе металлические защёлки.":"Ящик закрыт. Вернусь к уже начатому ремонту.";
                toolboxHint.text=StoryToolboxSystem.Guide(Model.State)+"\n\n"+toolboxHint.text;
                if(storyToolboxReturn!=null)storyToolboxReturn.interactable=Bool(state,"owned")&&StoryToolboxSystem.Secured(Model.State);
            }
        }
        void ReturnFromStoryToolbox()
        {
            if(!StoryToolboxSystem.Secured(Model.State)||!Bool(Model.ToolboxSnapshot(),"owned"))return;
            CloseModal();SelectObject("generator");OpenItemInteraction("generator");
        }
        void PlayToolboxSound(string clip,float gain)
        {
            if(activeToolbox==null)return;if(toolboxSound==null){toolboxSound=activeToolbox.gameObject.AddComponent<AudioSource>();toolboxSound.playOnAwake=false;toolboxSound.spatialBlend=0;}
            toolboxSound.volume=atmosphere==null?.5f:atmosphere.MasterVolume*atmosphere.EffectsVolume;var audio=Resources.Load<AudioClip>("Audio/Toolbox/"+clip);if(audio!=null)toolboxSound.PlayOneShot(audio,gain);
        }
        void CloseToolboxInteraction()
        {
            if(toolboxInspectionLight!=null)toolboxInspectionLight.enabled=false;if(activeToolbox==null)return;
            if(modalUI!=null)foreach(var input in modalUI.GetComponentsInChildren<ToolboxPartInput>())input.Finish();
            if(toolboxPickup!=null){StopCoroutine(toolboxPickup);toolboxPickup=null;}activeToolbox.ResetPickup();activeToolbox.Previewing=false;activeToolbox.SetState(Model.ToolboxSnapshot(),true);activeToolbox=null;toolboxHint=null;storyToolboxReturn=null;
        }
    }
}
