using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    // The transparent UI surface follows the actual control. Its raycast filter
    // accepts only the projected collider, rather than an arbitrary screen zone.
    public sealed class PhysicalEquipmentInput : MonoBehaviour,ICanvasRaycastFilter,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        public Transform Target;public Camera Eye;public Collider HitShape;
        public string Mode="press";public Action Press,Regrip;public Action<float> Released,Turn,Pull;
        public Func<bool> Allowed;public bool PointerActivated {get;private set;}
        RectTransform rect;float started,pull;bool pressed,dragging;Vector2 origin,previous;
        public static float RotationPixels=>Mathf.Max(120,Screen.height*.36f);
        bool feedbackReleasePending;
        public void ResumeTesterInput(){feedbackReleasePending=pressed&&!Input.GetMouseButton(0);}
        public static Collider ControlShape(Transform target)
        {
            if(target==null)return null;
            return MainBreakerMechanism.ControlShape(target);
        }
        public bool IsRaycastLocationValid(Vector2 point,Camera eventCamera)
        {return PhysicalPointerHit.Accept(Eye,Target,HitShape,null,point,44,null,(transform.parent??transform).GetComponentsInChildren<PhysicalEquipmentInput>().Select(control=>control.Target));}
        public Vector2 ScreenCenter(){return Eye==null||Target==null?Vector2.zero:(Vector2)Eye.WorldToScreenPoint(Target.position);}
        public void OnPointerDown(PointerEventData e)
        {
            PointerActivated=false;
            if(!IsRaycastLocationValid(e.position,e.pressEventCamera)||Allowed!=null&&!Allowed())return;
            PointerActivated=true;pressed=true;started=TesterPresentationPause.Time(this);origin=previous=e.position;pull=0;Press?.Invoke();
        }
        public void OnPointerUp(PointerEventData e)
        {if(!pressed)return;pressed=false;Released?.Invoke(TesterPresentationPause.Time(this)-started);if(Mode=="pull")Pull?.Invoke(0);}
        public void OnBeginDrag(PointerEventData e){dragging=pressed;previous=origin;}
        public void OnDrag(PointerEventData e)
        {
            if(!dragging)return;
            if(Mode=="rotate"){float delta=(e.position.x-previous.x)/RotationPixels*360;previous=e.position;Turn?.Invoke(Mathf.Clamp(delta,-55,55));}
            else if(Mode=="pull"){pull=Mathf.Clamp01((origin.y-e.position.y)/Mathf.Max(32,Screen.height*.10f));Pull?.Invoke(pull);}
        }
        public void OnEndDrag(PointerEventData e){if(!dragging)return;dragging=false;Regrip?.Invoke();}
        void LateUpdate()
        {
            if(feedbackReleasePending){feedbackReleasePending=false;dragging=false;OnPointerUp(null);return;}
            if(Target==null||Eye==null||HitShape==null)return;if(rect==null)rect=GetComponent<RectTransform>();
            PhysicalPointerHit.UpdateProjection(rect,Eye,Target,HitShape,44);
        }
        void OnDisable(){if(TesterPresentationPause.IsPaused(this))return;if(pressed){pressed=false;Released?.Invoke(TesterPresentationPause.Time(this)-started);}if(Mode=="pull")Pull?.Invoke(0);dragging=false;}
    }
}

