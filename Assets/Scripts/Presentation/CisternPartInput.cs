using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public sealed class CisternPartInput : MonoBehaviour,ICanvasRaycastFilter,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IDragHandler,IEndDragHandler,IPointerEnterHandler,IPointerExitHandler
    {
        public Transform Target;public Camera Eye;public Collider HitShape;public CisternMechanism Mechanism;
        public Func<bool> Begin;public Func<float> Read;public Action<float> Preview,Commit;public Action Completed;
        public bool Observation,PointerActivated,DrivenForCapture;public float Value {get;private set;}
        Vector2 origin;float initial,lastClock;bool pressed;ObjectContour contour;
        public bool IsRaycastLocationValid(Vector2 point,Camera eventCamera)
        {
            if(Target==null||Eye==null||HitShape==null||!HitShape.enabled||!HitShape.gameObject.activeInHierarchy)return false;
            return PhysicalPointerHit.Accept(Eye,Target,HitShape,Mechanism.Surfaces,point,44,null,(transform.parent??transform).GetComponentsInChildren<CisternPartInput>().Select(control=>control.Target));
        }
        public void OnPointerDown(PointerEventData e)
        {
            PointerActivated=false;if(TesterPresentationPause.IsPaused(this))return;Physics.SyncTransforms();if(e.button!=PointerEventData.InputButton.Left||!IsRaycastLocationValid(e.position,null)||Begin!=null&&!Begin())return;
            PointerActivated=true;pressed=true;origin=e.position;initial=Value=Read();lastClock=TesterPresentationPause.Time(this);Mechanism.Previewing=true;if(Observation)Mechanism.WaterHover(true);
        }
        public void OnBeginDrag(PointerEventData e){}
        public void OnDrag(PointerEventData e)
        {if(!pressed||Observation||TesterPresentationPause.IsPaused(this))return;Value=Mathf.Clamp01(initial+(e.position.y-origin.y)/Mathf.Max(70,Screen.height*.18f));Preview?.Invoke(Value);}
        public bool AdvanceObservation(float seconds,Vector2 point)
        {
            if(!pressed||!Observation||TesterPresentationPause.IsPaused(this)||seconds<=0||!IsRaycastLocationValid(point,null))return false;
            Value=Mathf.Clamp01(Value+Mathf.Min(seconds,.1f)/.8f);Preview?.Invoke(Value);
            if(Value>=.999f){Value=1;Finish();Completed?.Invoke();}return true;
        }
        public void Finish()
        {if(!pressed)return;pressed=false;Mechanism.Previewing=false;if(!Observation)Value=Value>.92f?1:Value<.06f?0:Value;Commit?.Invoke(Value);contour?.SetHover(false);Mechanism.WaterHover(false);}
        public void OnPointerUp(PointerEventData e){if(!TesterPresentationPause.IsPaused(this))Finish();}
        public void OnEndDrag(PointerEventData e){if(!Observation&&!TesterPresentationPause.IsPaused(this))Finish();}
        public void OnPointerEnter(PointerEventData e){if(TesterPresentationPause.IsPaused(this))return;if(Observation){Mechanism.WaterHover(true);return;}if(contour==null)contour=ObjectContour.Install(Target,.003f);contour.SetHover(true);}
        public void OnPointerExit(PointerEventData e){if(TesterPresentationPause.IsPaused(this))return;contour?.SetHover(false);if(Observation)Mechanism.WaterHover(false);}
        void Update(){float clock=TesterPresentationPause.Time(this),delta=Mathf.Clamp(clock-lastClock,0,.1f);lastClock=clock;if(!pressed||!Observation||DrivenForCapture||TesterPresentationPause.IsPaused(this))return;if(!Input.GetMouseButton(0)){Finish();return;}AdvanceObservation(delta,Input.mousePosition);}
        void OnDisable(){if(TesterPresentationPause.IsPaused(this))return;Finish();contour?.SetHover(false);if(Mechanism!=null)Mechanism.WaterHover(false);}
        bool feedbackReleasePending;
        public void ResumeTesterInput(){feedbackReleasePending=pressed&&!Input.GetMouseButton(0);lastClock=TesterPresentationPause.Time(this);}
        void LateUpdate(){if(feedbackReleasePending){feedbackReleasePending=false;Finish();return;}UpdateProjection();}
        public void UpdateProjection()
        {
            PhysicalPointerHit.UpdateProjection((RectTransform)transform,Eye,Target,HitShape,44);
        }
    }
}
