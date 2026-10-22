using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    public sealed class DialoguePageLayout:MonoBehaviour
    {
        Text label;IList<string> pages;float lastWidth=-1;int lastFont=-1;bool compact;
        public void Configure(Text text,IList<string> sourcePages,bool compactReading=false){label=text;pages=sourcePages;compact=compactReading;lastWidth=-1;Refresh();}
        void LateUpdate(){Refresh();}
        void Refresh()
        {
            if(label==null||pages==null)return;float width=label.rectTransform.rect.width;
            if(width<40&&label.transform.parent is RectTransform parent)width=parent.rect.width;
            width=Mathf.Max(80,width);if(Mathf.Abs(width-lastWidth)<.5f&&lastFont==label.fontSize)return;lastWidth=width;lastFont=label.fontSize;
            float measured=0;var settings=label.GetGenerationSettings(new Vector2(width,0));settings.resizeTextForBestFit=false;
            foreach(string page in pages)measured=Mathf.Max(measured,label.cachedTextGeneratorForLayout.GetPreferredHeight(page,settings)/label.pixelsPerUnit);
            var element=label.GetComponent<LayoutElement>();element.minHeight=element.preferredHeight=compact?InteractionLayoutPolicy.ConversationPageHeight(measured,GamePreferences.TextScale):InteractionLayoutPolicy.PageHeight(measured,GamePreferences.TextScale);
            LayoutRebuilder.MarkLayoutForRebuild(label.rectTransform);
        }
    }
}
