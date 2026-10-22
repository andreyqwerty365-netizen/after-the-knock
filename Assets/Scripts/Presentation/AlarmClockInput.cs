using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public sealed class AlarmClockInput : MonoBehaviour,ICanvasRaycastFilter,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IDragHandler,IEndDragHandler,IPointerEnterHandler,IPointerExitHandler
    {
        public AlarmClockMechanism Mechanism;
        public Transform Target;
        public Collider HitShape;
        public Camera Eye;
        public string Part;
        public Func<bool> Begin;
        public Func<float> Read;
        public Action<float> Commit;
        public Action WindClick;
        public bool PointerActivated {get;private set;}
        public float Value {get;private set;}
        bool pressed,releasePending;
        Vector2 origin;
        float initial,clickValue;
        readonly CircularPointerGesture rotation=new CircularPointerGesture();
        ObjectContour contour;
        public bool IsRaycastLocationValid(Vector2 point,Camera unused)
        {
            return PhysicalPointerHit.Accept(Eye,Target,HitShape,Mechanism.Surfaces,point,44,Mechanism.ControlShapes(Part));
        }
        public void OnPointerDown(PointerEventData data)
        {
            PointerActivated=false;if(TesterPresentationPause.IsPaused(this))return;Physics.SyncTransforms();
            if(data.button!=PointerEventData.InputButton.Left||!IsRaycastLocationValid(data.position,null)||Begin!=null&&!Begin())return;
            pressed=PointerActivated=true;origin=data.position;initial=Value=Read();clickValue=Value;
            if(Part=="wind"||Part=="setting")
            {
                Vector2 center=Eye.WorldToScreenPoint(Target.position);
                rotation.Begin(data.position.x,data.position.y,center.x,center.y,8);
            }
        }
        public void OnBeginDrag(PointerEventData data) { }
        public void OnDrag(PointerEventData data)
        {
            if(!pressed||TesterPresentationPause.IsPaused(this))return;
            // Rear heads follow the pointer's clockwise orbit; the body and lever slide.
            float travel=Part=="wind"||Part=="setting"?-(float)rotation.Move(data.position.x,data.position.y)/(Part=="wind"?2:1):(data.position.x-origin.x)/Mathf.Max(80,Screen.height*(Part=="turn"?.25f:.14f));
            Value=Part=="setting"?initial+travel:Mathf.Clamp01(initial+travel);
            if(Part=="wind")Value=Mathf.Max(initial,Value);
            if(Part=="wind"&&Value-clickValue>=.20f){clickValue=Value;WindClick?.Invoke();}
            Mechanism.PreviewPart(Part,Value);
        }
        public void Finish()
        {
            if(!pressed)return;pressed=false;
            if(Part=="setting")Value=Mathf.Repeat(Value,1);else Value=Value>=.95f?1:Value<=.05f?0:Value;
            Commit?.Invoke(Value);contour?.SetHover(false);
        }
        public void OnPointerUp(PointerEventData data){if(!TesterPresentationPause.IsPaused(this))Finish();}
        public void OnEndDrag(PointerEventData data){if(!TesterPresentationPause.IsPaused(this))Finish();}
        public void OnPointerEnter(PointerEventData data)
        {
            if(TesterPresentationPause.IsPaused(this))return;
            if(contour==null)contour=ObjectContour.Install(Target,.0012f);contour.SetHover(true);
        }
        public void OnPointerExit(PointerEventData data){if(!TesterPresentationPause.IsPaused(this))contour?.SetHover(false);}
        public void ResumeTesterInput(){releasePending=pressed&&!Input.GetMouseButton(0);}
        void OnDisable(){if(!TesterPresentationPause.IsPaused(this)){Finish();contour?.SetHover(false);}}
        void LateUpdate(){if(TesterPresentationPause.IsPaused(this))return;if(releasePending){releasePending=false;Finish();}UpdateProjection();}
        public void UpdateProjection()
        {
            PhysicalPointerHit.UpdateProjection((RectTransform)transform,Eye,Target,HitShape,44,Mechanism.ControlShapes(Part));
        }
    }
}
