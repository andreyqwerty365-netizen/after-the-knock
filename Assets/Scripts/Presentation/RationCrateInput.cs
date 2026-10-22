using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public sealed class RationCrateInput : MonoBehaviour, ICanvasRaycastFilter, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public RationCrateMechanism Mechanism;
        public Transform Target;
        public Collider HitShape;
        public Camera Eye;
        public string Part;
        public Func<bool> Begin;
        public Func<float> Read;
        public Action<float> Commit;
        public Action<int,string> Place;
        public Action Changed;
        public bool PointerActivated { get; private set; }
        public float Value { get; private set; }
        public bool Holding => pressed;
        public int PackageIndex => Part.StartsWith("package_") ? int.Parse(Part.Substring(8)) : -1;
        bool pressed, releasePending,dragged,alreadyCarried;
        bool Destination=>Part.EndsWith("_destination");
        string DestinationBin=>Destination?Part.Substring(0,Part.Length-12):"";
        Vector2 origin, pointer, direction;
        float initial;
        ObjectContour contour;

        public bool IsRaycastLocationValid(Vector2 point,Camera unused)
        {
            if(Eye==null||HitShape==null||!HitShape.enabled||!HitShape.gameObject.activeInHierarchy)return false;
            if(Destination&&Mechanism.CarriedPackage<0)return false;
            if(!Destination&&Mechanism.CarriedPackage>=0&&Mechanism.CarriedPackage!=PackageIndex)return false;
            var surfaces=Destination&&Mechanism.CarriedPackage>=0?Mechanism.Surfaces.Where(shape=>shape==null||!shape.transform.IsChildOf(Mechanism.Part("package_"+Mechanism.CarriedPackage))):Mechanism.Surfaces;
            if(!PhysicalPointerHit.Accept(Eye,Target,HitShape,surfaces,point,44))return false;
            if(Part=="lid")foreach(var latch in transform.parent.GetComponentsInChildren<RationCrateInput>())
                if(latch.Part.StartsWith("latch_")&&PhysicalPointerHit.Accept(Eye,latch.Target,latch.HitShape,Mechanism.Surfaces,point,44))return false;
            return true;
        }
        public Vector2 DragDirection()
        {
            if(Part!="lid")return Vector2.up;
            Vector2 a=Eye.WorldToScreenPoint(Target.position),b=Eye.WorldToScreenPoint(Target.position+Mechanism.transform.forward*.2f);
            return (b-a).normalized;
        }
        public void OnPointerDown(PointerEventData e)
        {
            PointerActivated=false;
            if(TesterPresentationPause.IsPaused(this))return;
            Physics.SyncTransforms();
            if(e.button!=PointerEventData.InputButton.Left||!IsRaycastLocationValid(e.position,null))return;
            alreadyCarried=PackageIndex>=0&&Mechanism.CarriedPackage==PackageIndex;
            if(!Destination&&!alreadyCarried&&Begin!=null&&!Begin())return;
            pressed=PointerActivated=true;dragged=false;origin=pointer=e.position;initial=Value=Read();direction=DragDirection();
            if(PackageIndex>=0&&!alreadyCarried)Mechanism.BeginPackage(PackageIndex);
            Changed?.Invoke();
        }
        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e)
        {
            if(!pressed||TesterPresentationPause.IsPaused(this))return;
            pointer=e.position;
            if(!dragged&&Vector2.Distance(origin,pointer)<Mathf.Max(7,Screen.height*.008f))return;
            dragged=true;
            if(Destination)return;
            if(PackageIndex>=0)Mechanism.DragPackage(pointer,Eye);
            else
            {
                Value=Mathf.Clamp01(initial+Vector2.Dot(pointer-origin,direction)/Mathf.Max(90,Screen.height*.20f));
                Mechanism.PreviewPart(Part,Value);
            }
        }
        public void Finish()
        {
            if(!pressed)return;
            pressed=false;
            if(Destination)
            {
                int index=Mechanism.CarriedPackage;
                if(index>=0&&!dragged&&IsRaycastLocationValid(pointer,null)){Mechanism.EndPackage();Place?.Invoke(index,DestinationBin);}
            }
            else if(PackageIndex>=0)
            {
                if(dragged){string bin=Mechanism.BinAt(pointer,Eye);Mechanism.EndPackage();Place?.Invoke(PackageIndex,bin);}
                else{if(alreadyCarried){Mechanism.EndPackage();Place?.Invoke(PackageIndex,"");}Changed?.Invoke();}
            }
            else{Value=!dragged?(initial<.5f?1:0):Value>=.95f?1:Value<=.05f?0:Value;Commit?.Invoke(Value);}
            contour?.SetHover(false);
        }
        public void Cancel()
        {
            if(PackageIndex<0&&!Destination&&dragged){Finish();return;}
            pressed=false;releasePending=false;Mechanism.EndPackage();contour?.SetHover(false);
        }
        public void OnPointerUp(PointerEventData e){if(!TesterPresentationPause.IsPaused(this)){pointer=e.position;Finish();}}
        public void OnEndDrag(PointerEventData e){if(!TesterPresentationPause.IsPaused(this)){pointer=e.position;Finish();}}
        public void OnPointerEnter(PointerEventData e)
        {
            if(TesterPresentationPause.IsPaused(this))return;
            if(contour==null)contour=ObjectContour.Install(Target,.002f);contour.SetHover(true);
        }
        public void OnPointerExit(PointerEventData e){if(!TesterPresentationPause.IsPaused(this))contour?.SetHover(false);}
        public void ResumeTesterInput(){releasePending=pressed&&!Input.GetMouseButton(0);}
        void OnDisable(){if(!TesterPresentationPause.IsPaused(this)){Cancel();contour?.SetHover(false);}}
        void LateUpdate()
        {
            if(TesterPresentationPause.IsPaused(this))return;
            if(releasePending){releasePending=false;Finish();}
            UpdateProjection();
        }
        public void UpdateProjection()
        {
            PhysicalPointerHit.UpdateProjection((RectTransform)transform,Eye,Target,HitShape,44);
        }
    }
}
