using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AfterTheKnock
{
    public sealed class DoorBoltInput : MonoBehaviour,ICanvasRaycastFilter,IPointerDownHandler,IPointerUpHandler,IBeginDragHandler,IDragHandler,IEndDragHandler,IPointerExitHandler
    {
        public DoorBoltStage Stage;public string Part;
        public Action<bool> Lift;public Action<float> Slide;public Action<float> Check;public Func<bool> CanCheck;
        public Action<string> Feedback;
        public bool PointerActivated {get;private set;}
        public bool Pressed=>pressed;
        bool pressed,dragged,initialCatch,catchMoved,releasePending;Vector2 origin,previous,lastPointer;
        float lastClock;
        public bool IsRaycastLocationValid(Vector2 point,Camera unused)=>Stage!=null&&Stage.Hit(Part,point);
        public void OnPointerDown(PointerEventData pointer)
        {
            PointerActivated=false;if(TesterPresentationPause.IsPaused(this)||pointer.button!=PointerEventData.InputButton.Left)return;
            Physics.SyncTransforms();if(!IsRaycastLocationValid(pointer.position,null))return;
            pressed=PointerActivated=true;dragged=catchMoved=false;initialCatch=Stage.CatchUp;origin=previous=lastPointer=pointer.position;lastClock=TesterPresentationPause.Time(this);
            Feedback?.Invoke(Part=="catch"?(initialCatch?"Фиксатор захвачен. Потяните вниз, чтобы закрепить брус.":"Фиксатор захвачен. Потяните вверх, чтобы освободить брус."):Stage.CatchUp?"Брус захвачен. Ведите его горизонтально до упора.":CanCheck!=null&&CanCheck()?"Проверяю засов. Можно слегка двигать мышь; отпустите, чтобы сделать паузу.":"Брус закреплён. Сначала поднимите фиксатор, затем сдвиньте брус.");
        }
        public void OnBeginDrag(PointerEventData pointer){}
        public void OnDrag(PointerEventData pointer)
        {
            if(!pressed||TesterPresentationPause.IsPaused(this))return;lastPointer=pointer.position;
            // A held, locked bar is a grip, not a drag. Small pointer drift must
            // neither cancel its check nor require another precise metal hit.
            if(Part=="bar"&&!Stage.CatchUp){previous=pointer.position;return;}
            if(Vector2.Distance(origin,pointer.position)<7&&!dragged)return;dragged=true;
            if(Part=="catch")
            {
                float vertical=pointer.position.y-origin.y;
                if(!catchMoved&&Mathf.Abs(vertical)>=18&&((!initialCatch&&vertical>0)||(initialCatch&&vertical<0))){catchMoved=true;Lift?.Invoke(!initialCatch);Stage.Refresh();}
            }
            else if(Stage.CatchUp)
            {
                float remaining=Stage.SlideDelta(pointer.position-previous);
                while(Mathf.Abs(remaining)>.0005f){float step=Mathf.Clamp(remaining,-.2f,.2f);Slide?.Invoke(step);remaining-=step;}
                Stage.Refresh();
            }
            previous=pointer.position;
        }
        public void OnPointerUp(PointerEventData pointer){if(!TesterPresentationPause.IsPaused(this))Finish();}
        public void OnEndDrag(PointerEventData pointer){if(!TesterPresentationPause.IsPaused(this))Finish();}
        // EventSystem retains the pressed target until release. Leaving a thin
        // Meshy pin before its drag threshold is reached must retain that grab.
        public void OnPointerExit(PointerEventData pointer){}
        public void Finish(){pressed=false;}
        public void ResumeTesterInput(){releasePending=pressed&&!Input.GetMouseButton(0);lastClock=TesterPresentationPause.Time(this);}
        void OnDisable(){if(!TesterPresentationPause.IsPaused(this))pressed=false;}
        void Update()
        {
            if(TesterPresentationPause.IsPaused(this))return;
            if(releasePending){releasePending=false;Finish();}
            float now=TesterPresentationPause.Time(this),seconds=Mathf.Clamp(now-lastClock,0,.1f);lastClock=now;
            if(pressed&&!dragged&&Part=="bar"&&CanCheck!=null&&CanCheck()&&seconds>0)Check?.Invoke(seconds);
        }
    }
}
