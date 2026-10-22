using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public sealed class StoryHatchInput:MonoBehaviour,ICanvasRaycastFilter,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        public StoryHatchStage Stage;public string Part;public Action Inspect;public Action<float> Move,Hold;
        public bool PointerActivated{get;private set;}bool pressed,dragged,releasePending;Vector2 origin,previous;float clock;
        public bool IsRaycastLocationValid(Vector2 point,Camera unused)=>Stage!=null&&Stage.Hit(Part,point);
        public void OnPointerDown(PointerEventData p){PointerActivated=false;if(TesterPresentationPause.IsPaused(this)||p.button!=PointerEventData.InputButton.Left||!IsRaycastLocationValid(p.position,null))return;pressed=PointerActivated=true;dragged=false;origin=previous=p.position;clock=TesterPresentationPause.Time(this);}
        public void OnBeginDrag(PointerEventData p){}
        public void OnDrag(PointerEventData p)
        {
            if(!pressed||TesterPresentationPause.IsPaused(this)||Part!="handle")return;if(!dragged&&Vector2.Distance(origin,p.position)<7)return;dragged=true;
            float delta=Stage.PullDelta(p.position-previous);while(Mathf.Abs(delta)>.00001f){float step=Mathf.Clamp(delta,-.2f,.2f);Move?.Invoke(step);delta-=step;}previous=p.position;Stage.Refresh();
        }
        public void OnPointerUp(PointerEventData p){if(!TesterPresentationPause.IsPaused(this)){if(pressed&&Part!="handle"&&!dragged&&IsRaycastLocationValid(p.position,null))Inspect?.Invoke();Finish();}}
        public void OnEndDrag(PointerEventData p){if(!TesterPresentationPause.IsPaused(this))Finish();}
        public void Finish(){if(!pressed)return;pressed=false;if(Part=="handle"&&Stage!=null){float remaining=-Stage.HandleValue;while(Mathf.Abs(remaining)>.00001f){float step=Mathf.Clamp(remaining,-.2f,.2f);Move?.Invoke(step);remaining-=step;}Stage.Refresh();}}
        public void ResumeTesterInput(){releasePending=pressed&&!Input.GetMouseButton(0);clock=TesterPresentationPause.Time(this);}void OnDisable(){if(!TesterPresentationPause.IsPaused(this))Finish();}
        void Update(){if(TesterPresentationPause.IsPaused(this))return;if(releasePending){releasePending=false;Finish();}float now=TesterPresentationPause.Time(this),dt=Mathf.Clamp(now-clock,0,.1f);clock=now;if(pressed&&Part=="handle"&&Stage!=null&&Stage.HandleValue>=.95f&&dt>0)Hold?.Invoke(dt);}
    }
}
