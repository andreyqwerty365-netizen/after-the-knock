using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AfterTheKnock
{
    /// <summary>Drag the pictured mechanism; render texture pixels are mapped to the UI surface.</summary>
    public sealed class PrologueDoorInput:MonoBehaviour,IPointerDownHandler,IBeginDragHandler,IDragHandler,IEndDragHandler,IPointerUpHandler,IPointerMoveHandler,IPointerExitHandler,IInitializePotentialDragHandler
    {
        RawImage surface;Camera eye;BunkerDoorAssembly door;
        Func<Dictionary<string,object>> flags;Action<string,Dictionary<string,object>> perform;Action<string> hint;
        int grabbed=-1;Vector2 origin,last;Camera eventEye;bool committed;
        public int CurrentStage=>flags==null?0:Mathf.Clamp(D.I(flags(),"opening_latch_stage"),0,3);
        public Transform CurrentPart=>door==null?null:CurrentStage==0?door.Pin:CurrentStage==1?door.Wheel:CurrentStage==2?door.Bar:door.Edge;
        public void Configure(RawImage view,Camera camera,BunkerDoorAssembly assembly,Func<Dictionary<string,object>> progress,Action<string,Dictionary<string,object>> action,Action<string> hoverHint=null)
        {surface=view;eye=camera;door=assembly;flags=progress;perform=action;hint=hoverHint;view.raycastTarget=true;}
        public void OnInitializePotentialDrag(PointerEventData p){p.useDragThreshold=false;}
        public Vector2 ScreenPoint(Vector3 world,Camera uiCamera=null)
        {
            var v=eye.WorldToViewportPoint(world);var r=surface.rectTransform;var uv=surface.uvRect;
            return RectTransformUtility.WorldToScreenPoint(uiCamera,r.TransformPoint(new Vector3(r.rect.xMin+(v.x-uv.x)/uv.width*r.rect.width,r.rect.yMin+(v.y-uv.y)/uv.height*r.rect.height,0)));
        }
        public Rect ScreenBounds(Transform part,Camera uiCamera=null)
        {
            var rs=part.GetComponentsInChildren<Renderer>();if(rs.Length==0){var p=ScreenPoint(part.position,uiCamera);return new Rect(p.x-32,p.y-32,64,64);}
            var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
            Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=new Vector2(float.MinValue,float.MinValue);
            for(int i=0;i<8;i++){var p=ScreenPoint(new Vector3((i&1)==0?bounds.min.x:bounds.max.x,(i&2)==0?bounds.min.y:bounds.max.y,(i&4)==0?bounds.min.z:bounds.max.z),uiCamera);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            var size=Vector2.Max(Vector2.one*44,max-min+Vector2.one*24);return new Rect((min+max-size)*.5f,size);
        }
        public int TargetAt(Vector2 screen,Camera uiCamera=null)
        {
            if(door==null||flags==null)return -1;int stage=D.I(flags(),"opening_latch_stage");
            var t=stage==0?door.Pin:stage==1?door.Wheel:stage==2?door.Bar:door.Edge;
            if(stage==1){var b=ScreenBounds(t,uiCamera);return Vector2.Distance(screen,b.center)<=Mathf.Max(b.width,b.height)*.5f?stage:-1;}
            var targetBounds=ScreenBounds(t,uiCamera);
            if(stage>=3)
            {
                // A real grip plus a finger-sized margin remains easy to catch at any resolution.
                var size=new Vector2(Mathf.Max(80,targetBounds.width),Mathf.Max(110,targetBounds.height));
                targetBounds=new Rect(targetBounds.center-size*.5f,size);
            }
            return targetBounds.Contains(screen)?stage:-1;
        }
        public void OnPointerDown(PointerEventData p)
        {
            if(p.button!=PointerEventData.InputButton.Left)return;eventEye=p.pressEventCamera;grabbed=TargetAt(p.position,eventEye);
            origin=last=p.position;committed=false;ShowHint(grabbed,true);
        }
        public void OnBeginDrag(PointerEventData p){}
        public void OnDrag(PointerEventData p)
        {
            if(grabbed<0||door==null)return;int stage=D.I(flags(),"opening_latch_stage");
            if(grabbed!=stage){last=p.position;return;}
            var movement=p.position-origin;
            if(grabbed==0)
            {
                door.PinPull=Mathf.Clamp01(movement.y/70f);
                if(door.PinPull>=1&&!committed){committed=true;perform("prologue_latch",new Dictionary<string,object>{{"operation","pin"}});}
            }
            else if(grabbed==1)
            {
                float delta=(p.position.x-last.x)/PhysicalEquipmentInput.RotationPixels*360;
                if(Mathf.Abs(delta)>.05f)perform("prologue_latch",new Dictionary<string,object>{{"operation","turn"},{"delta",(double)Mathf.Clamp(delta,-55,55)}});
            }
            else if(grabbed==2)
            {
                door.BarPull=Mathf.Clamp01(-movement.x/90f);
                if(door.BarPull>=1&&!committed){committed=true;perform("prologue_latch",new Dictionary<string,object>{{"operation","slide"}});}
            }
            else
            {
                float delta=(last.x-p.position.x)*.22f;
                if(Mathf.Abs(delta)>.01f)perform("prologue_open",new Dictionary<string,object>{{"delta",(double)Mathf.Clamp(delta,-55,55)}});
            }
            last=p.position;
        }
        public void OnPointerUp(PointerEventData p){Release();}
        public void OnEndDrag(PointerEventData p){Release();}
        void Release(){grabbed=-1;if(door!=null){door.PinPull=0;door.BarPull=0;}hint?.Invoke("");}
        public void OnPointerMove(PointerEventData p){if(grabbed<0)ShowHint(TargetAt(p.position,p.enterEventCamera),false);}
        public void OnPointerExit(PointerEventData p){if(grabbed<0)hint?.Invoke("");}
        void ShowHint(int stage,bool held)
        {
            string[] prompts={"Зажми стопор и потяни вверх","Зажми колесо и веди мышь вправо","Зажми засов и отведи влево","Зажми ручку справа и потяни дверь влево"};
            hint?.Invoke(stage<0?"":prompts[Mathf.Clamp(stage,0,3)]);
        }
        public void ResumeTesterInput(){if(grabbed>=0&&!Input.GetMouseButton(0))Release();}
        void OnDisable(){if(!TesterPresentationPause.IsPaused(this))Release();}
    }
}
