using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public sealed class FuelPartInput : MonoBehaviour,ICanvasRaycastFilter,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IDragHandler,IEndDragHandler,IPointerEnterHandler,IPointerExitHandler
    {
        public Transform Target;public Camera Eye;public Collider HitShape;public FuelInspectionMechanism Mechanism;
        public string Part;public Func<bool> Begin;public Func<float> Read;public Action<float> Preview,Commit;
        public bool PointerActivated;public float Value {get;private set;}
        Vector2 origin;float initial;bool pressed;ObjectContour contour;
        readonly CircularPointerGesture rotation=new CircularPointerGesture();
        public bool IsRaycastLocationValid(Vector2 point,Camera eventCamera)
        {
            if(Target==null||Eye==null||HitShape==null||!HitShape.enabled||!HitShape.gameObject.activeInHierarchy)return false;
            return PhysicalPointerHit.Accept(Eye,Target,HitShape,Mechanism.Surfaces,point,44,null,(transform.parent??transform).GetComponentsInChildren<FuelPartInput>().Select(control=>control.Target));
        }
        public void OnPointerDown(PointerEventData e)
        {
            PointerActivated=false;if(TesterPresentationPause.IsPaused(this))return;Physics.SyncTransforms();if(e.button!=PointerEventData.InputButton.Left||!IsRaycastLocationValid(e.position,null)||Begin!=null&&!Begin())return;
            PointerActivated=pressed=true;origin=e.position;initial=Value=Read();Mechanism.Previewing=true;
            if(Part=="cap"){Vector2 center=Eye.WorldToScreenPoint(Target.position);rotation.Begin(e.position.x,e.position.y,center.x,center.y,8);}
        }
        public void OnBeginDrag(PointerEventData e){}
        public void OnDrag(PointerEventData e)
        {
            if(!pressed||TesterPresentationPause.IsPaused(this))return;
            if(Part=="cap")Value=Mathf.Clamp01(initial+(float)rotation.Move(e.position.x,e.position.y));
            else Value=Mathf.Clamp01(initial+(e.position.y-origin.y)/Mathf.Max(70,Screen.height*.18f));
            Preview?.Invoke(Value);
        }
        public void Finish(){if(!pressed)return;pressed=false;Mechanism.Previewing=false;Value=Part=="cap"?(Value>.98f?1:Value<.02f?0:Value):(Value>.92f?1:Value<.06f?0:Value);Commit?.Invoke(Value);contour?.SetHover(false);}
        public void OnPointerUp(PointerEventData e){if(!TesterPresentationPause.IsPaused(this))Finish();}
        public void OnEndDrag(PointerEventData e){if(!TesterPresentationPause.IsPaused(this))Finish();}
        public void OnPointerEnter(PointerEventData e){if(TesterPresentationPause.IsPaused(this))return;if(contour==null)contour=ObjectContour.Install(Target,.002f);contour.SetHover(true);}
        public void OnPointerExit(PointerEventData e){if(!TesterPresentationPause.IsPaused(this))contour?.SetHover(false);}
        void OnDisable(){if(TesterPresentationPause.IsPaused(this))return;Finish();contour?.SetHover(false);}
        bool feedbackReleasePending;
        public void ResumeTesterInput(){feedbackReleasePending=pressed&&!Input.GetMouseButton(0);}
        void LateUpdate(){if(feedbackReleasePending){feedbackReleasePending=false;Finish();return;}UpdateProjection();}
        public void UpdateProjection()
        {
            PhysicalPointerHit.UpdateProjection((RectTransform)transform,Eye,Target,HitShape,44);
        }
    }
}
