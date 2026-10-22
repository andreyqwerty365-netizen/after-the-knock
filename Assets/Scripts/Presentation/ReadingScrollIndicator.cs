using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public sealed class ReadingScrollIndicator:MonoBehaviour
    {
        ScrollRect scroll;Scrollbar bar;Text hint;
        static RectTransform Rect(string name,Transform parent)
        {var node=new GameObject(name,typeof(RectTransform));node.transform.SetParent(parent,false);return (RectTransform)node.transform;}
        public void Configure(ScrollRect target,Color color,Font font)
        {
            scroll=target;var root=(RectTransform)target.transform;
            var track=Rect("Reading scrollbar",root);track.anchorMin=new Vector2(1,0);track.anchorMax=Vector2.one;track.offsetMin=new Vector2(7,0);track.offsetMax=new Vector2(15,0);
            var background=track.gameObject.AddComponent<Image>();background.color=new Color(color.r,color.g,color.b,.18f);
            bar=track.gameObject.AddComponent<Scrollbar>();bar.direction=Scrollbar.Direction.BottomToTop;
            var handle=Rect("Reading scrollbar thumb",track);handle.anchorMin=Vector2.zero;handle.anchorMax=Vector2.one;handle.offsetMin=handle.offsetMax=Vector2.zero;
            var thumb=handle.gameObject.AddComponent<Image>();thumb.color=new Color(color.r,color.g,color.b,.85f);bar.handleRect=handle;bar.targetGraphic=thumb;scroll.verticalScrollbar=bar;
            var caption=Rect("Continue reading hint",root);caption.anchorMin=Vector2.zero;caption.anchorMax=new Vector2(1,0);caption.offsetMin=new Vector2(0,-26);caption.offsetMax=new Vector2(0,-4);
            hint=caption.gameObject.AddComponent<Text>();hint.font=font;hint.fontSize=13;hint.color=color;hint.alignment=TextAnchor.MiddleRight;hint.raycastTarget=false;Refresh();
        }
        public void Refresh()
        {
            if(scroll==null||scroll.content==null||scroll.viewport==null)return;
            bool overflow=scroll.content.rect.height>scroll.viewport.rect.height+8;
            if(bar!=null)bar.gameObject.SetActive(overflow);
            if(hint!=null){hint.gameObject.SetActive(overflow);hint.text=scroll.verticalNormalizedPosition>.015f?"↓ Есть продолжение · колесо мыши":"↑ Начало выше · колесо мыши";}
        }
        void LateUpdate(){Refresh();}
    }
}
