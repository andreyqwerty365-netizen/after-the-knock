using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public sealed class MapPartInput : MonoBehaviour,ICanvasRaycastFilter,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IDragHandler,IEndDragHandler,IPointerEnterHandler,IPointerExitHandler
    {
        public MapInspectionMechanism Mechanism;public Transform Target;public Collider HitShape;public Camera Eye;public string Part;
        public Func<bool> Begin;public Func<float> Read;public Action<float> Preview,Commit;public Action<string> Select;
        public bool PointerActivated;public float Value {get;private set;}bool pressed,feedbackReleasePending;Vector2 origin;float initial;Vector3 markerPosition;ObjectContour contour;
        public bool IsRaycastLocationValid(Vector2 p,Camera ignored)
        {
            return PhysicalPointerHit.Accept(Eye,Target,HitShape,Mechanism.Surfaces,p,44,null,(transform.parent??transform).GetComponentsInChildren<MapPartInput>().Select(control=>control.Target));
        }
        public void OnPointerDown(PointerEventData e)
        {
            PointerActivated=false;if(TesterPresentationPause.IsPaused(this))return;Physics.SyncTransforms();if(e.button!=PointerEventData.InputButton.Left||!IsRaycastLocationValid(e.position,null)||Begin!=null&&!Begin())return;
            pressed=PointerActivated=true;origin=e.position;initial=Value=Part=="marker"?0:Read();markerPosition=Mechanism.Marker.localPosition;Mechanism.Previewing=true;
        }
        public void OnBeginDrag(PointerEventData e){}
        public void OnDrag(PointerEventData e)
        {
            if(!pressed||TesterPresentationPause.IsPaused(this))return;
            if(Part=="marker")
            {var plane=new Plane(Mechanism.transform.up,Mechanism.transform.position);var ray=Eye.ScreenPointToRay(e.position);if(!plane.Raycast(ray,out var distance))return;markerPosition=Mechanism.transform.InverseTransformPoint(ray.GetPoint(distance));Mechanism.PreviewMarker(markerPosition);return;}
            Vector2 direction=Part=="first"?Vector2.left:Vector2.right;Value=Mathf.Clamp01(initial+Vector2.Dot(e.position-origin,direction)/Mathf.Max(80,Screen.height*.22f));Preview?.Invoke(Value);
        }
        public void Finish()
        {
            if(!pressed)return;pressed=false;Mechanism.Previewing=false;
            if(Part=="marker")Select?.Invoke(Mechanism.RouteAt(markerPosition));else{Value=Value>.93f?1:Value<.05f?0:Value;Commit?.Invoke(Value);}contour?.SetHover(false);
        }
        public void OnPointerUp(PointerEventData e){if(!TesterPresentationPause.IsPaused(this))Finish();}
        public void OnEndDrag(PointerEventData e){if(!TesterPresentationPause.IsPaused(this))Finish();}
        public void OnPointerEnter(PointerEventData e){if(TesterPresentationPause.IsPaused(this))return;if(contour==null)contour=ObjectContour.Install(Target,.0015f);contour.SetHover(true);}
        public void OnPointerExit(PointerEventData e){if(!TesterPresentationPause.IsPaused(this))contour?.SetHover(false);}
        void OnDisable(){if(TesterPresentationPause.IsPaused(this))return;Finish();contour?.SetHover(false);}
        public void ResumeTesterInput(){feedbackReleasePending=pressed&&!Input.GetMouseButton(0);}
        void LateUpdate(){if(feedbackReleasePending){feedbackReleasePending=false;Finish();return;}UpdateProjection();}
        public void UpdateProjection()
        {
            PhysicalPointerHit.UpdateProjection((RectTransform)transform,Eye,Target,HitShape,44);
        }
    }
}
