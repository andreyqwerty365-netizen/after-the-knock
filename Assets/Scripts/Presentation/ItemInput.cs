using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    // Shared input primitives; neither owns supplies nor advances the game clock.
    public sealed class ItemRotationInput : MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        public Action<float> Turn;public Action Regrip;public Func<bool> Allowed;public Transform Pivot;public Camera ViewCamera;public RawImage ViewSurface;Vector2 previous;bool dragging;
        public Vector2 ScreenCenter(Camera eventCamera=null){if(Pivot!=null&&ViewCamera!=null){if(ViewSurface!=null){var v=ViewCamera.WorldToViewportPoint(Pivot.position);var r=ViewSurface.rectTransform;return RectTransformUtility.WorldToScreenPoint(eventCamera,r.TransformPoint(new Vector3(r.rect.xMin+v.x*r.rect.width,r.rect.yMin+v.y*r.rect.height)));}return ViewCamera.WorldToScreenPoint(Pivot.position);}var rect=(RectTransform)transform;return RectTransformUtility.WorldToScreenPoint(eventCamera,rect.TransformPoint(rect.rect.center));}
        public void OnBeginDrag(PointerEventData p){if(Allowed!=null&&!Allowed())return;dragging=true;previous=p.pressPosition==Vector2.zero?p.position:p.pressPosition;}
        public void OnDrag(PointerEventData p){if(!dragging)return;float delta=(p.position.x-previous.x)/PhysicalEquipmentInput.RotationPixels*360;previous=p.position;Turn?.Invoke(delta);}
        public void OnEndDrag(PointerEventData p){if(!dragging)return;dragging=false;Regrip?.Invoke();}
        public void ResumeTesterInput(){if(dragging&&!Input.GetMouseButton(0))OnEndDrag(null);}
        void OnDisable(){if(!TesterPresentationPause.IsPaused(this))OnEndDrag(null);}
    }
    public sealed class ItemHoldInput : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
    {
        public Action<float> Released;public Action<float> Holding;float started;bool pressed,keyboard;
        public bool PointerActivated {get;private set;}
        bool feedbackReleasePending;
        public void ResumeTesterInput(){feedbackReleasePending=pressed&&!keyboard&&!Input.GetMouseButton(0);}
        public void OnPointerDown(PointerEventData p){PointerActivated=false;if(TesterPresentationPause.IsPaused(this)||p!=null&&p.button!=PointerEventData.InputButton.Left)return;PointerActivated=true;keyboard=false;started=TesterPresentationPause.Time(this);pressed=true;}
        public void OnPointerUp(PointerEventData p){if(!pressed)return;pressed=false;Released?.Invoke(TesterPresentationPause.Time(this)-started);}
        public void OnPointerExit(PointerEventData p){} // The press owns the hold until physical release, even outside the moving control.
        void OnDisable(){if(!TesterPresentationPause.IsPaused(this)){OnPointerUp(null);keyboard=false;}}
        void Update()
        {
            if(TesterPresentationPause.IsPaused(this))return;
            if(feedbackReleasePending){feedbackReleasePending=false;OnPointerUp(null);return;}
            bool selected=UnityEngine.EventSystems.EventSystem.current!=null&&UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject==gameObject;
            bool held=selected&&(GamePreferences.Held("complete")||Input.GetKey(KeyCode.Return));
            if(held&&!pressed){keyboard=true;started=TesterPresentationPause.Time(this);pressed=true;}
            if(keyboard&&!held){OnPointerUp(null);keyboard=false;}
            if(pressed)Holding?.Invoke(Time.unscaledDeltaTime);
        }
    }
    public sealed class ItemUpdate : MonoBehaviour {public Action<float> Step;void Update(){Step?.Invoke(Mathf.Min(.1f,Time.unscaledDeltaTime));}}
}
