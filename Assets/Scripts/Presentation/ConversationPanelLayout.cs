using System;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed class ConversationPanelLayout:MonoBehaviour
    {
        RectTransform root,viewport,footer,content;float requestedWidth,lastWidth=-1,lastHeight=-1,lastScale=-1,lastContent=-1,lastFooter=-1;
        int configuredFrame;bool audited;
        public float AvailableContentHeight{get;private set;}
        public bool ContentOverflow{get;private set;}
        public void Configure(RectTransform reading,RectTransform readingViewport,RectTransform fixedFooter,float width)
        {root=reading;viewport=readingViewport;footer=fixedFooter;requestedWidth=width;configuredFrame=Time.frameCount;content=viewport.childCount>0?viewport.GetChild(0) as RectTransform:null;Refresh(true);}
        public void Refresh(bool force=false)
        {
            if(root==null||viewport==null||footer==null||!(root.parent is RectTransform canvas))return;
            float canvasWidth=canvas.rect.width>0?canvas.rect.width:1440,canvasHeight=canvas.rect.height>0?canvas.rect.height:900,scale=GamePreferences.TextScale;
            float width=Mathf.Min(requestedWidth,canvasWidth*.46f);
            bool dimensionsChanged=force||Mathf.Abs(canvasWidth-lastWidth)>.5f||Mathf.Abs(canvasHeight-lastHeight)>.5f||Mathf.Abs(scale-lastScale)>.001f;
            root.anchorMin=root.anchorMax=new Vector2(0,1);root.pivot=new Vector2(0,1);root.anchoredPosition=new Vector2(canvasWidth*.49f,-canvasHeight*.14f);root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
            viewport.offsetMin=new Vector2(32,viewport.offsetMin.y);viewport.offsetMax=new Vector2(-32,-24);
            if(content==null&&viewport.childCount>0)content=viewport.GetChild(0) as RectTransform;
            if(content!=null&&dimensionsChanged){LayoutRebuilder.ForceRebuildLayoutImmediate(content);foreach(var reply in content.GetComponentsInChildren<ConversationReplyLayout>())reply.Refresh();LayoutRebuilder.ForceRebuildLayoutImmediate(content);}
            float contentHeight=content!=null?LayoutUtility.GetPreferredHeight(content):0;
            var actions=footer.Find("Conversation footer actions") as RectTransform;float actionHeight=actions!=null?LayoutUtility.GetPreferredHeight(actions):44*scale;
            if(!dimensionsChanged&&Mathf.Abs(contentHeight-lastContent)<.5f&&Mathf.Abs(actionHeight-lastFooter)<.5f)return;
            lastWidth=canvasWidth;lastHeight=canvasHeight;lastScale=scale;lastContent=contentHeight;lastFooter=actionHeight;
            var measure=DialoguePanelGeometry.Measure(canvasWidth,canvasHeight,requestedWidth,scale,contentHeight,actionHeight);
            AvailableContentHeight=measure.ContentCapacity;ContentOverflow=measure.Overflow;
            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,measure.Height);
            footer.anchorMin=Vector2.zero;footer.anchorMax=new Vector2(1,0);footer.pivot=new Vector2(.5f,0);footer.offsetMin=new Vector2(32,20);footer.offsetMax=new Vector2(-32,20+measure.FooterHeight);
            viewport.offsetMin=new Vector2(32,measure.FooterHeight+32);viewport.offsetMax=new Vector2(-32,-24);
            LayoutRebuilder.MarkLayoutForRebuild(root);
        }
        public float GetContentBudget(RectTransform excluded=null)
        {
            Refresh(true);float height=content!=null?LayoutUtility.GetPreferredHeight(content):0;
            return DialoguePanelGeometry.RemainingBudget(AvailableContentHeight,height,excluded!=null?LayoutUtility.GetPreferredHeight(excluded):0);
        }
        public static Rect ScreenBoundsOf(RectTransform rect)
        {
            var corners=new Vector3[4];rect.GetWorldCorners(corners);var min=new Vector2(float.PositiveInfinity,float.PositiveInfinity);var max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
            foreach(var corner in corners){var pixel=RectTransformUtility.WorldToScreenPoint(null,corner);min=Vector2.Min(min,pixel);max=Vector2.Max(max,pixel);}return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        void LateUpdate()
        {
            Refresh();
            if(audited||!Application.isPlaying||Time.frameCount<=configuredFrame+2||Array.IndexOf(Environment.GetCommandLineArgs(),"-captureDir")<0)return;
            if(footer==null)return;var buttons=footer.GetComponentsInChildren<Button>();if(buttons.Length==0)return;audited=true;bool visible=true;
            foreach(var button in buttons){var rect=ScreenBoundsOf(button.GetComponent<RectTransform>());visible&=rect.xMin>=0&&rect.xMax<=Screen.width&&rect.yMin>=Screen.height*.025f&&rect.yMax<=Screen.height;}
            if(visible)Debug.Log("CONVERSATION_FIXED_FOOTER_RUNTIME_OK: "+buttons.Length+" actions inside "+Screen.width+"x"+Screen.height+" with bottom margin");
            else Debug.LogError("CONVERSATION_FIXED_FOOTER_RUNTIME_FAIL: conversation actions must remain on screen");
        }
    }
    public sealed class ConversationFooterOwner:MonoBehaviour
    {
        public GameObject Responses;
    }
}
