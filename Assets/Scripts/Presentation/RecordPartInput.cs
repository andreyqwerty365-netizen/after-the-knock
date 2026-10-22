using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
namespace AfterTheKnock
{
    public sealed class RecordPartInput : MonoBehaviour, ICanvasRaycastFilter, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public RecordPlayerMechanism Mechanism; public Transform Target; public Collider HitShape; public Camera Eye; public string Part;
        public Func<bool> Begin; public Func<float> Read; public Action<float> Commit; public Action<bool> Place; public Action Click;
        public bool PointerActivated; public float Value { get; private set; }
        bool pressed, releasePending, dragged; Vector2 origin, grabOffset, pointerPosition; float initial; Vector3 discPosition, dragPlaneOffset; ObjectContour contour;
        public bool IsRaycastLocationValid(Vector2 p, Camera ignored)
        {
            if (Eye == null || Mechanism == null || HitShape == null || !HitShape.enabled || !HitShape.gameObject.activeInHierarchy) return false;
            if ((Part == "platter" || Part == "tray") && (!Mechanism.DiscHeld || (Part == "platter") == Mechanism.DiscSeated)) return false;
            bool destination=Part=="platter"||Part=="tray";
            var surfaces=destination?Mechanism.Surfaces.Where(shape=>shape!=null&&!shape.transform.IsChildOf(Mechanism.Part("disc"))):Mechanism.Surfaces;
            var others=(transform.parent??transform).GetComponentsInChildren<RecordPartInput>().Where(input=>input.Mechanism==Mechanism&&input.Target!=Target&&((input.Part!="platter"&&input.Part!="tray")||Mechanism.DiscHeld&&(input.Part=="platter")!=Mechanism.DiscSeated)).Select(input=>input.Target);
            return PhysicalPointerHit.Accept(Eye,Target,HitShape,surfaces,p,44,Mechanism.PartShapes(Part),others);
        }
        public void OnPointerDown(PointerEventData e)
        {
            PointerActivated = false; if (TesterPresentationPause.IsPaused(this)) return; Physics.SyncTransforms();
            if (e.button != PointerEventData.InputButton.Left || !IsRaycastLocationValid(e.position, null) || Begin != null && !Begin()) return;
            pressed = PointerActivated = true; dragged = false; origin = pointerPosition = e.position; initial = Value = Read(); discPosition = Target.localPosition;
            grabOffset = e.position - (Vector2)Eye.WorldToScreenPoint(Target.position);
            if(Part=="disc") { var plane=new Plane(Mechanism.transform.up,Mechanism.transform.TransformPoint(new Vector3(0,.22f,0)));var ray=Eye.ScreenPointToRay(e.position);if(plane.Raycast(ray,out float d)){dragPlaneOffset=discPosition-Mechanism.transform.InverseTransformPoint(ray.GetPoint(d));dragPlaneOffset.y=0;} }
        }
        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e)
        {
            if (!pressed || TesterPresentationPause.IsPaused(this)) return;
            if (Vector2.Distance(origin, e.position) < Mathf.Max(7, Screen.height * .008f) && !dragged) return;
            dragged = true; pointerPosition = e.position;
            if (Part == "disc")
            {
                var plane = new Plane(Mechanism.transform.up, Mechanism.transform.TransformPoint(new Vector3(0, .22f, 0)));
                var ray = Eye.ScreenPointToRay(e.position); if (!plane.Raycast(ray, out float d)) return;
                discPosition = Mechanism.transform.InverseTransformPoint(ray.GetPoint(d)) + dragPlaneOffset; Mechanism.PreviewDisc(discPosition); return;
            }
            if (Part == "platter" || Part == "tray") return;
            Value = Mathf.Clamp01(initial + Vector2.Dot(e.position - origin, Part == "needle" ? Vector2.down : Vector2.right) / Mathf.Max(80, Screen.height * .18f));
            Mechanism.PreviewPart(Part, Value);
        }
        public void Finish()
        {
            if (!pressed) return; pressed = false;
            if (!dragged) { Click?.Invoke(); contour?.SetHover(false); return; }
            if (Part == "disc")
            {
                if (Mechanism.IsDiscDropTarget(Eye, pointerPosition - grabOffset, initial < .5f)) Place?.Invoke(initial < .5f); else Mechanism.CancelPreview();
            }
            else { Value = Value > .93f ? 1 : Value < .05f ? 0 : Value; Commit?.Invoke(Value); }
            contour?.SetHover(false);
        }
        public void OnPointerUp(PointerEventData e) { if (!TesterPresentationPause.IsPaused(this)) Finish(); }
        public void OnEndDrag(PointerEventData e) { if (!TesterPresentationPause.IsPaused(this)) Finish(); }
        public void OnPointerEnter(PointerEventData e) { if (TesterPresentationPause.IsPaused(this)) return; if (contour == null) contour = ObjectContour.Install(Target, .001f); contour.SetHover(true); }
        public void OnPointerExit(PointerEventData e) { if (!TesterPresentationPause.IsPaused(this)) contour?.SetHover(false); }
        void OnDisable() { if (!TesterPresentationPause.IsPaused(this)) { pressed = false; Mechanism?.CancelPreview(); contour?.SetHover(false); } }
        public void ResumeTesterInput() { releasePending = pressed && !Input.GetMouseButton(0); }
        void LateUpdate() { if (releasePending) { releasePending = false; Finish(); } UpdateProjection(); }
        public void UpdateProjection()
        {
            if(Mechanism==null)return;
            PhysicalPointerHit.UpdateProjection((RectTransform)transform,Eye,Target,HitShape,44,Mechanism.PartShapes(Part));
        }
    }
}
