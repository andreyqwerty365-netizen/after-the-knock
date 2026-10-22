using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public sealed class FuelTransferInput : MonoBehaviour, ICanvasRaycastFilter, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public FuelTransferMechanism Mechanism; public Transform Target; public Collider HitShape; public Camera Eye; public string Part;
        public Func<bool> Begin; public Func<float> Read; public Action<float> Commit, Pour; public Action Stopped,Changed;
        public bool PointerActivated; public float Value {get;private set;} public bool Holding=>pressed;
        bool pressed,releasePending,dragged,alreadyCarried;float initial,lastClock;Vector2 origin,lastPointer;Vector3 grabOffset;ObjectContour contour;string lastCarried="";
        bool turningCap;
        readonly CircularPointerGesture rotation=new CircularPointerGesture();
        bool Destination=>Part.EndsWith("_destination");
        string SourcePart=>Destination?Part.Substring(0,Part.Length-12):Part;
        public bool IsRaycastLocationValid(Vector2 point,Camera unused)
        {
            if(Eye==null||Mechanism==null)return false;
            if(Destination)return Mechanism.IsCarrying&&Mechanism.CarriedPart==SourcePart&&NearDrop(point);
            if(HitShape==null||!HitShape.enabled||!HitShape.gameObject.activeInHierarchy||Mechanism.CarriedPart.Length>0&&Mechanism.CarriedPart!=Part)return false;
            var others=(transform.parent??transform).GetComponentsInChildren<FuelTransferInput>().Where(input=>input.Mechanism==Mechanism&&!input.Destination&&input.Target!=Target&&(Mechanism.CarriedPart.Length==0||Mechanism.CarriedPart==input.Part)).Select(input=>input.Target);
            return PhysicalPointerHit.Accept(Eye,Target,HitShape,Mechanism.Surfaces,point,44,new[]{HitShape},others);
        }
        float DropRadius()
        {
            Vector3 world=Mechanism.transform.TransformPoint(Mechanism.DropPosition(SourcePart));Vector2 center=Eye.WorldToScreenPoint(world),edge=Eye.WorldToScreenPoint(world+Eye.transform.right*.105f);return Mathf.Max(30,Vector2.Distance(center,edge));
        }
        bool NearDrop(Vector2 point){Vector3 p=Eye.WorldToScreenPoint(Mechanism.transform.TransformPoint(Mechanism.DropPosition(SourcePart)));return p.z>0&&Vector2.Distance(point,(Vector2)p)<=DropRadius();}
        bool CarryPlane(Vector2 point,float height,out Vector3 local)
        {
            var plane=new Plane(Mechanism.transform.up,Mechanism.transform.TransformPoint(Vector3.up*height));var ray=Eye.ScreenPointToRay(point);
            if(plane.Raycast(ray,out float distance)){local=Mechanism.transform.InverseTransformPoint(ray.GetPoint(distance));return true;}local=Vector3.zero;return false;
        }
        public void OnPointerDown(PointerEventData e)
        {
            PointerActivated=false;if(TesterPresentationPause.IsPaused(this))return;Physics.SyncTransforms();
            if(e.button!=PointerEventData.InputButton.Left||!IsRaycastLocationValid(e.position,null))return;
            alreadyCarried=Mechanism.IsCarrying&&Mechanism.CarriedPart==SourcePart;
            if(!Destination&&!alreadyCarried&&Begin!=null&&!Begin())return;
            pressed=PointerActivated=true;dragged=false;origin=lastPointer=e.position;initial=Value=Read();lastClock=TesterPresentationPause.Time(this);
            turningCap=!Destination&&Part=="cap"&&!alreadyCarried&&initial<=FuelTransferMechanism.CapThreadTravel;
            if(turningCap){Vector2 center=Eye.WorldToScreenPoint(Target.position);rotation.Begin(e.position.x,e.position.y,center.x,center.y,8);}
            else if(!Destination&&Part!="tilt")
            {
                if(!alreadyCarried&&!Mechanism.BeginCarry(Part)){pressed=PointerActivated=false;return;}
                if(CarryPlane(e.position,Target.localPosition.y,out var point))grabOffset=Target.localPosition-point;
            }
            Changed?.Invoke();
        }
        public void OnBeginDrag(PointerEventData e){}
        public void OnDrag(PointerEventData e)
        {
            if(!pressed||TesterPresentationPause.IsPaused(this))return;lastPointer=e.position;if(Vector2.Distance(origin,e.position)>8)dragged=true;
            if(Destination)return;
            if(turningCap){Value=Mathf.Clamp(initial+(float)rotation.Move(e.position.x,e.position.y)*FuelTransferMechanism.CapThreadTravel,0,FuelTransferMechanism.CapThreadTravel);Mechanism.PreviewPart(Part,Value);return;}
            if(Part!="tilt"){if(CarryPlane(e.position,FuelTransferMechanism.CarryHeight,out var point))Mechanism.MoveCarried(point+grabOffset);return;}
            Value=Mathf.Clamp01(initial+(e.position.x-origin.x)/Mathf.Max(80,Screen.height*.20f));Mechanism.PreviewPart(Part,Value);
        }
        void PlaceCarried(){Value=initial>=.5f?(SourcePart=="cap"?FuelTransferMechanism.CapThreadTravel:0):1;Mechanism.EndCarry(Value);Commit?.Invoke(Value);}
        public void Finish()
        {
            if(!pressed)return;pressed=false;Stopped?.Invoke();
            if(turningCap)
            {
                // A cap can only leave its thread after a full counter-clockwise turn.
                if(Value>=FuelTransferMechanism.CapThreadTravel-.001f)Value=FuelTransferMechanism.CapThreadTravel;
                else if(Value<.002f)Value=0;
                Commit?.Invoke(Value);
                if(Value==FuelTransferMechanism.CapThreadTravel)Mechanism.BeginCarry("cap");
                turningCap=false;
            }
            else if(Destination){if(!dragged&&Mechanism.IsCarrying&&NearDrop(lastPointer))PlaceCarried();}
            else if(Part!="tilt")
            {
                if(dragged){if(NearDrop(lastPointer))PlaceCarried();else Mechanism.CancelCarry(!Application.isPlaying);}
                else if(alreadyCarried)Mechanism.CancelCarry(!Application.isPlaying);
            }
            else{Value=Value>.95f?1:Value<.05f?0:Value;Commit?.Invoke(Value);}
            contour?.SetHover(false);
            Changed?.Invoke();
        }
        public void OnPointerUp(PointerEventData e){if(!TesterPresentationPause.IsPaused(this)){lastPointer=e.position;Finish();}}
        public void OnEndDrag(PointerEventData e){if(!TesterPresentationPause.IsPaused(this)){lastPointer=e.position;Finish();}}
        public void OnPointerEnter(PointerEventData e){if(TesterPresentationPause.IsPaused(this)||Destination)return;if(contour==null)contour=ObjectContour.Install(Target,.0015f);contour.SetHover(true);}
        public void OnPointerExit(PointerEventData e){if(!TesterPresentationPause.IsPaused(this))contour?.SetHover(false);}
        public void ResumeTesterInput(){releasePending=pressed&&!Input.GetMouseButton(0);lastClock=TesterPresentationPause.Time(this);}
        void OnDisable(){if(!TesterPresentationPause.IsPaused(this)){Finish();contour?.SetHover(false);}}
        void LateUpdate()
        {
            if(TesterPresentationPause.IsPaused(this))return;if(releasePending){releasePending=false;Finish();}
            float now=TesterPresentationPause.Time(this),dt=Mathf.Clamp(now-lastClock,0,.05f);lastClock=now;
            if(pressed&&Part=="tilt"&&dt>0)Pour?.Invoke(dt);UpdateProjection();
            if(lastCarried!=Mechanism.CarriedPart){lastCarried=Mechanism.CarriedPart;Changed?.Invoke();}
        }
        public void UpdateProjection()
        {
            if(Eye==null||Mechanism==null)return;var rect=(RectTransform)transform;var parent=(RectTransform)rect.parent;Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
            if(!Destination){PhysicalPointerHit.UpdateProjection(rect,Eye,Target,HitShape,44,new[]{HitShape});return;}
            if(Destination)
            {
                Vector3 p=Eye.WorldToScreenPoint(Mechanism.transform.TransformPoint(Mechanism.DropPosition(SourcePart)));RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,p,null,out var center);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,(Vector2)p+Vector2.one*DropRadius(),null,out var edge);var radius=Vector2.one*Vector2.Distance(center,edge)/Mathf.Sqrt(2);min=center-radius;max=center+radius;
            }
            rect.anchorMin=rect.anchorMax=Vector2.one*.5f;rect.anchoredPosition=(min+max)*.5f;rect.sizeDelta=Vector2.Max(Vector2.one*18,max-min);
        }
    }
}
