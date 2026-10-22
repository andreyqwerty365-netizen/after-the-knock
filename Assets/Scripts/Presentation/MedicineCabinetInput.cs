using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public sealed class MedicineCabinetInput : MonoBehaviour,ICanvasRaycastFilter,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IDragHandler,IEndDragHandler,IPointerEnterHandler,IPointerExitHandler
    {
        public MedicineCabinetMechanism Mechanism;
        public Transform Target;
        public Collider HitShape;
        public Camera Eye;
        public string Part;
        public Func<bool> Begin;
        public Func<float> Read;
        public Action<float> Commit;
        public Action Click;
        public bool PointerActivated {get;private set;}
        public float Value {get;private set;}
        bool pressed,dragged,startedHeld,releasePending;
        Vector2 origin;
        float initial;
        ObjectContour contour;
        int Index=>Part.StartsWith("bottle_")?int.Parse(Part.Substring(7)):-1;
        public bool IsRaycastLocationValid(Vector2 point,Camera unused)
        {
            return Mechanism!=null&&PhysicalPointerHit.Accept(Eye,Target,HitShape,Mechanism.Surfaces,point,44,Mechanism.PartShapes(Part));
        }
        public void OnPointerDown(PointerEventData data)
        {
            PointerActivated=false;if(TesterPresentationPause.IsPaused(this))return;Physics.SyncTransforms();
            if(data.button!=PointerEventData.InputButton.Left||!IsRaycastLocationValid(data.position,null)||Begin!=null&&!Begin())return;
            pressed=PointerActivated=true;dragged=false;origin=data.position;initial=Value=Read!=null?Read():0;startedHeld=Index>=0&&Mechanism.HeldIndex==Index;
            if(startedHeld)initial=Value=Mechanism.BottleTurns(Index);
        }
        public void OnBeginDrag(PointerEventData data){}
        public void OnDrag(PointerEventData data)
        {
            if(!pressed||TesterPresentationPause.IsPaused(this))return;
            Vector2 delta=data.position-origin;if(delta.magnitude>5)dragged=true;
            if(Index>=0)
            {
                if(!startedHeld)return;
                Value=initial-delta.x/Mathf.Max(100,Screen.height*.36f);
            }
            else if(Part=="door")Value=Mathf.Clamp01(initial-delta.x/Mathf.Max(100,Screen.height*.32f));
            else if(Part=="latch")Value=Mathf.Clamp01(initial+delta.y/Mathf.Max(80,Screen.height*.16f));
            else return;
            Mechanism.PreviewPart(Part,Value);
        }
        public void Finish()
        {
            if(!pressed)return;pressed=false;
            if(Part=="door"||Part=="latch")
            {Value=Value>=.95f?1:Value<=.05f?0:Value;Commit?.Invoke(Value);}
            else if(Index>=0&&startedHeld&&dragged)
            {Commit?.Invoke(Mathf.Repeat(Value,1));}
            else Click?.Invoke();
            ClearHover();
        }
        void ClearHover(){contour?.SetHover(Mechanism.PlacementHighlighted(Part));}
        public void Cancel(){pressed=false;Mechanism.CancelPreview();ClearHover();}
        public void OnPointerUp(PointerEventData data){if(!TesterPresentationPause.IsPaused(this))Finish();}
        public void OnEndDrag(PointerEventData data){if(!TesterPresentationPause.IsPaused(this))Finish();}
        public void ResumeTesterInput(){releasePending=pressed&&!Input.GetMouseButton(0);}
        public void OnPointerEnter(PointerEventData data){if(TesterPresentationPause.IsPaused(this))return;if((Part=="tray"||Part.StartsWith("shelf_"))&&!Mechanism.PlacementHighlighted(Part))return;if(contour==null)contour=Mechanism.InstallContour(Target,.0015f);contour.SetHover(true);}
        public void OnPointerExit(PointerEventData data){if(!TesterPresentationPause.IsPaused(this))ClearHover();}
        void OnDisable(){if(!TesterPresentationPause.IsPaused(this))Cancel();}
        void LateUpdate(){if(TesterPresentationPause.IsPaused(this))return;if(releasePending){releasePending=false;Finish();}UpdateProjection();}
        public void UpdateProjection()
        {
            if(Mechanism!=null)PhysicalPointerHit.UpdateProjection((RectTransform)transform,Eye,Target,HitShape,44,Mechanism.PartShapes(Part));
        }
    }
}
