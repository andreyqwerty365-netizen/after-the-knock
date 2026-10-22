using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public sealed class ToolboxPartInput : MonoBehaviour,ICanvasRaycastFilter,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IDragHandler,IEndDragHandler,IPointerEnterHandler,IPointerExitHandler
    {
        public Transform Target;public Camera Eye;public Collider HitShape;public ToolboxMechanism Mechanism;
        public Func<bool> Begin;public Func<float> Read;public Func<float,float> Limit;public Action<float> Preview,Commit;public Action Press;
        public bool DragControl,PointerActivated;public float Value {get;private set;}
        ObjectContour contour;Vector2 origin;float initial;bool pressed;
        public bool IsRaycastLocationValid(Vector2 point,Camera eventCamera)
        {
            if(Target==null||Eye==null||HitShape==null||!HitShape.enabled||Mechanism.PickingUp)return false;
            return PhysicalPointerHit.Accept(Eye,Target,HitShape,Mechanism.Surfaces,point,44,null,(transform.parent??transform).GetComponentsInChildren<ToolboxPartInput>().Select(control=>control.Target));
        }
        public void OnPointerDown(PointerEventData e)
        {
            PointerActivated=false;
            Physics.SyncTransforms();if(e.button!=PointerEventData.InputButton.Left||!IsRaycastLocationValid(e.position,null)||Begin!=null&&!Begin())return;
            PointerActivated=true;if(!DragControl){Press?.Invoke();return;}pressed=true;origin=e.position;initial=Value=Read();Mechanism.Previewing=true;
        }
        public void OnBeginDrag(PointerEventData e){}
        public void OnDrag(PointerEventData e)
        {if(!pressed)return;Value=Mathf.Clamp01(initial+(e.position.y-origin.y)/Mathf.Max(70,Screen.height*.18f));if(Limit!=null)Value=Limit(Value);Preview?.Invoke(Value);}
        public void Finish()
        {
            if(!pressed)return;pressed=false;Mechanism.Previewing=false;
            Value=Value>.88f?1:Value<.08f?0:Value;Commit?.Invoke(Value);contour?.SetHover(false);
        }
        public void OnPointerUp(PointerEventData e){Finish();}
        public void OnEndDrag(PointerEventData e){Finish();}
        public void OnPointerEnter(PointerEventData e){if(contour==null)contour=ObjectContour.Install(Target,.004f);contour.SetHover(true);}
        public void OnPointerExit(PointerEventData e){contour?.SetHover(false);}
        bool feedbackReleasePending;
        public void ResumeTesterInput(){feedbackReleasePending=pressed&&!Input.GetMouseButton(0);}
        void OnDisable(){if(TesterPresentationPause.IsPaused(this))return;Finish();contour?.SetHover(false);}
        void LateUpdate()
        {if(feedbackReleasePending){feedbackReleasePending=false;Finish();return;}UpdateProjection();}
        public void UpdateProjection()
        {
            PhysicalPointerHit.UpdateProjection((RectTransform)transform,Eye,Target,HitShape,44);
        }
    }
}
