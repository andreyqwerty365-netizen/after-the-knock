using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed class MainlineDragItem:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler
    {
        public RectTransform Target;public Func<bool> Accept;public bool Placed{get;private set;}
        Vector2 origin;bool dragging;
        public void OnBeginDrag(PointerEventData p){if(Placed)return;origin=((RectTransform)transform).anchoredPosition;dragging=true;transform.SetAsLastSibling();}
        public void OnDrag(PointerEventData p)
        {if(!dragging)return;Vector2 pos;if(RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform.parent,p.position,p.pressEventCamera,out pos))((RectTransform)transform).anchoredPosition=pos;}
        public void OnEndDrag(PointerEventData p)
        {
            if(!dragging)return;dragging=false;
            if(Target!=null&&RectTransformUtility.RectangleContainsScreenPoint(Target,p.position,p.pressEventCamera)&&(Accept==null||Accept()))Snap();
            else ((RectTransform)transform).anchoredPosition=origin;
        }
        public void Snap(){Placed=true;transform.position=Target.position;Target.gameObject.SetActive(false);var image=GetComponent<Image>();if(image!=null)image.color=new Color(.34f,.43f,.31f,.96f);}
    }
}
