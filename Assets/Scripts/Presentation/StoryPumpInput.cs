using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public sealed class StoryPumpInput:MonoBehaviour,ICanvasRaycastFilter,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        public StoryPumpStage Stage;public string Part;public Action<float> Move;
        public bool PointerActivated{get;private set;}bool pressed,releasePending,dragged;Vector2 origin,previous;float lastTurn;
        readonly CircularPointerGesture turn=new CircularPointerGesture();
        public bool IsRaycastLocationValid(Vector2 point,Camera unused)=>Stage!=null&&Stage.Hit(Part,point);
        public void OnPointerDown(PointerEventData p)
        {
            PointerActivated=false;if(TesterPresentationPause.IsPaused(this)||p.button!=PointerEventData.InputButton.Left||!IsRaycastLocationValid(p.position,null))return;
            pressed=PointerActivated=true;dragged=false;origin=previous=p.position;lastTurn=0;if(Part=="valve"){var center=Stage.Center(Part);turn.Begin(p.position.x,p.position.y,center.x,center.y,8);}
        }
        public void OnBeginDrag(PointerEventData p){}
        public void OnDrag(PointerEventData p)
        {
            if(!pressed||TesterPresentationPause.IsPaused(this))return;if(!dragged&&Vector2.Distance(origin,p.position)<7)return;dragged=true;
            float delta;if(Part=="valve"){float current=(float)turn.Move(p.position.x,p.position.y);delta=current-lastTurn;lastTurn=current;}else delta=Stage.LeverDelta(p.position-previous);
            while(Mathf.Abs(delta)>.00001f){float step=Mathf.Clamp(delta,-.2f,.2f);Move?.Invoke(step);delta-=step;}previous=p.position;Stage.Refresh();
        }
        public void OnPointerUp(PointerEventData p){if(!TesterPresentationPause.IsPaused(this))Finish();}public void OnEndDrag(PointerEventData p){if(!TesterPresentationPause.IsPaused(this))Finish();}
        public void Finish(){pressed=false;dragged=false;}public void ResumeTesterInput(){releasePending=pressed&&!Input.GetMouseButton(0);}void OnDisable(){if(!TesterPresentationPause.IsPaused(this))Finish();}
        void Update(){if(TesterPresentationPause.IsPaused(this))return;if(releasePending){releasePending=false;Finish();}}
    }
}
