using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed class ConversationReplyLayout:MonoBehaviour
    {
        Text label;IList<string> pages;float lastWidth=-1;int lastFont=-1;
        public void Configure(Text text,IList<string> sourcePages){label=text;pages=sourcePages;lastWidth=-1;Refresh();}
        public void Refresh()
        {
            if(label==null||pages==null)return;
            float width=label.rectTransform.rect.width;if(width<40&&label.transform.parent is RectTransform parent)width=parent.rect.width;width=Mathf.Max(80,width);
            if(Mathf.Abs(width-lastWidth)<.5f&&lastFont==label.fontSize)return;lastWidth=width;lastFont=label.fontSize;
            var settings=label.GetGenerationSettings(new Vector2(width,0));settings.resizeTextForBestFit=false;float measured=0;
            foreach(string page in pages)measured=Mathf.Max(measured,label.cachedTextGeneratorForLayout.GetPreferredHeight(page,settings)/label.pixelsPerUnit);
            var element=label.GetComponent<LayoutElement>()??label.gameObject.AddComponent<LayoutElement>();element.minHeight=element.preferredHeight=Mathf.Ceil(measured)+2;
            LayoutRebuilder.MarkLayoutForRebuild(label.rectTransform);
        }
        void LateUpdate(){Refresh();}
    }
}
