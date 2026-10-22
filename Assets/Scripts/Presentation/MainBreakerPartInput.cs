using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed class MainBreakerPartInput : MonoBehaviour,ICanvasRaycastFilter,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IDragHandler,IEndDragHandler,IPointerEnterHandler,IPointerExitHandler
    {
        public Transform Target;public Camera Eye;public Collider HitShape;public MainBreakerMechanism Mechanism;
        public RawImage Surface;
        Camera SurfaceCamera{get{var canvas=Surface.GetComponentInParent<Canvas>();return canvas!=null&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;}}
        public Ray PointerRay(Vector2 point)
        {
            if(Surface==null)return Eye.ScreenPointToRay(point);
            var rect=Surface.rectTransform;RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,point,SurfaceCamera,out var local);
            var uv=Surface.uvRect;
            return Eye.ViewportPointToRay(new Vector3(uv.x+(local.x-rect.rect.xMin)/rect.rect.width*uv.width,uv.y+(local.y-rect.rect.yMin)/rect.rect.height*uv.height,0));
        }
        public Vector3 ScreenPoint(Vector3 world)
        {
            if(Surface==null)return Eye.WorldToScreenPoint(world);
            var viewport=Eye.WorldToViewportPoint(world);var rect=Surface.rectTransform;var uv=Surface.uvRect;
            var screen=RectTransformUtility.WorldToScreenPoint(SurfaceCamera,rect.TransformPoint(new Vector3(rect.rect.xMin+(viewport.x-uv.x)/uv.width*rect.rect.width,rect.rect.yMin+(viewport.y-uv.y)/uv.height*rect.rect.height,0)));
            return new Vector3(screen.x,screen.y,viewport.z);
        }
        public Func<bool> Begin;public Func<float> Read;public Action<float> Preview,Commit;
        public Vector2 Direction=Vector2.up;
        public bool PointerActivated;public float Value {get;private set;}
        ObjectContour contour;Vector2 origin;float initial;bool pressed;
        Collider[] visibleShapes;
        Collider[] VisibleShapes()=>visibleShapes??(visibleShapes=Mechanism.Surfaces.Where(shape=>shape!=null&&(shape.transform==Target||shape.transform.IsChildOf(Target))).ToArray());
        public bool IsRaycastLocationValid(Vector2 point,Camera eventCamera)
        {
            if(Target==null||Eye==null||HitShape==null||!HitShape.enabled)return false;
            if(Surface!=null&&!RectTransformUtility.RectangleContainsScreenPoint(Surface.rectTransform,point,SurfaceCamera))return false;
            Vector2 mapped=Eye.WorldToScreenPoint(PointerRay(point).GetPoint(2));
            float scale=Surface==null?1:Mathf.Max(Vector2.Distance(mapped,Eye.WorldToScreenPoint(PointerRay(point+Vector2.right).GetPoint(2))),Vector2.Distance(mapped,Eye.WorldToScreenPoint(PointerRay(point+Vector2.up).GetPoint(2))));
            return PhysicalPointerHit.Accept(Eye,Target,HitShape,Mechanism.Surfaces,mapped,44*scale,VisibleShapes(),(transform.parent??transform).GetComponentsInChildren<MainBreakerPartInput>().Select(control=>control.Target));
        }
        public void OnPointerDown(PointerEventData e)
        {
            PointerActivated=false;Physics.SyncTransforms();
            if(e.button!=PointerEventData.InputButton.Left||!IsRaycastLocationValid(e.position,null)||Begin!=null&&!Begin())return;
            PointerActivated=pressed=true;origin=e.position;initial=Value=Read();Mechanism.Previewing=true;
        }
        public void OnBeginDrag(PointerEventData e){}
        public void OnDrag(PointerEventData e)
        {if(!pressed)return;Value=Mathf.Clamp01(initial+Vector2.Dot(e.position-origin,Direction)/Mathf.Max(70,Screen.height*.18f));Preview?.Invoke(Value);}
        public void Finish()
        {if(!pressed)return;pressed=false;Mechanism.Previewing=false;Value=Value>.9f?1:Value<.08f?0:Value;Commit?.Invoke(Value);contour?.SetHover(false);}
        public void OnPointerUp(PointerEventData e){Finish();}
        public void OnEndDrag(PointerEventData e){Finish();}
        public void OnPointerEnter(PointerEventData e){if(contour==null)contour=ObjectContour.Install(Target,.004f);contour.SetHover(true);}
        public void OnPointerExit(PointerEventData e){contour?.SetHover(false);}
        bool feedbackReleasePending;
        public void ResumeTesterInput(){feedbackReleasePending=pressed&&!Input.GetMouseButton(0);}
        void OnDisable(){if(TesterPresentationPause.IsPaused(this))return;Finish();contour?.SetHover(false);}
        void LateUpdate(){if(feedbackReleasePending){feedbackReleasePending=false;Finish();return;}UpdateProjection();}
        public void UpdateProjection()
        {
            if(Eye==null||HitShape==null)return;var rect=(RectTransform)transform;var parent=(RectTransform)rect.parent;var b=HitShape.bounds;
            Vector2 min=new Vector2(float.MaxValue,float.MaxValue),max=new Vector2(float.MinValue,float.MinValue);
            for(int i=0;i<8;i++){var screen=ScreenPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));if(screen.z<=0)return;RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,screen,null,out var local);min=Vector2.Min(min,local);max=Vector2.Max(max,local);}
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,Vector2.zero,null,out var zero);RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,Vector2.one*44,null,out var pixels);
            rect.anchorMin=rect.anchorMax=Vector2.one*.5f;rect.anchoredPosition=(min+max)*.5f;rect.sizeDelta=Vector2.Max(pixels-zero,max-min+pixels-zero);
        }
    }
}
