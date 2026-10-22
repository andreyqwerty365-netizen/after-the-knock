using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    // Held-book clicks belong exclusively to its pages; room furniture behind it cannot activate.
    public sealed class PrayerBookInput : MonoBehaviour,IPointerClickHandler,IPointerMoveHandler,IPointerExitHandler
    {
        public RoomStage Stage;
        public Func<bool> Allowed;
        RoomObjectTarget hovered;
        public RoomObjectTarget Pick(Vector2 screenPoint,Camera eventCamera=null)
        {
            if(Stage==null||Stage.PrayerBook==null||!Stage.PrayerBook.IsOpen||TesterPresentationPause.IsPaused(this)||(Allowed!=null&&!Allowed()))return null;
            var rect=(RectTransform)transform;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,screenPoint,eventCamera,out var local))return null;
            var uv=new Vector2((local.x-rect.rect.xMin)/rect.rect.width,(local.y-rect.rect.yMin)/rect.rect.height);
            if(uv.x<0||uv.x>1||uv.y<0||uv.y>1)return null;
            Physics.SyncTransforms();
            if(!Physics.Raycast(Stage.Eye.ViewportPointToRay(uv),out var hit,Stage.Eye.farClipPlane,1<<RoomStage.StageLayer,QueryTriggerInteraction.Ignore))return null;
            var target=hit.collider.GetComponentInParent<RoomObjectTarget>();var book=Stage.PrayerBook;
            return target==book.RightPage||target==book.LeftPage?target:null;
        }
        public void OnPointerClick(PointerEventData data)
        {if(data.button==PointerEventData.InputButton.Left){var target=Pick(data.position,data.pressEventCamera);ClearHover();target?.Click();}}
        public void OnPointerMove(PointerEventData data)
        {var target=Pick(data.position,data.enterEventCamera);if(target==hovered)return;ClearHover();hovered=target;hovered?.SetHover(true);}
        public void OnPointerExit(PointerEventData data){ClearHover();}
        void ClearHover(){hovered?.SetHover(false);hovered=null;}
        void Update(){if(hovered!=null&&(Stage==null||Stage.PrayerBook==null||!Stage.PrayerBook.IsOpen||(Allowed!=null&&!Allowed())))ClearHover();}
        void OnDisable(){if(!TesterPresentationPause.IsPaused(this))ClearHover();}
    }
}
