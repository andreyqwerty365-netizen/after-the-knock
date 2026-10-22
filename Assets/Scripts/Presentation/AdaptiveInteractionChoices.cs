using UnityEngine;
using UnityEngine.UI;

namespace AfterTheKnock
{
    // A row shares the taller response height; labels retain their readable font size.
    public sealed class AdaptiveInteractionChoices:LayoutGroup
    {
        const float Gap=12;
        public bool Conversation;
        int columns=1;float cardWidth,measuredContentHeight;
        public override void CalculateLayoutInputHorizontal()
        {base.CalculateLayoutInputHorizontal();SetLayoutInputForAxis(0,560,1,0);}
        public override void CalculateLayoutInputVertical()
        {
            MeasureColumns();measuredContentHeight=0;
            for(int start=0;start<rectChildren.Count;start+=columns)
            {
                float rowHeight=44;for(int index=start;index<Mathf.Min(start+columns,rectChildren.Count);index++)rowHeight=Mathf.Max(rowHeight,Height(rectChildren[index]));
                measuredContentHeight+=rowHeight+(start>0?Gap:0);
            }
            SetLayoutInputForAxis(measuredContentHeight,measuredContentHeight,0,1);
        }
        void MeasureColumns()
        {
            float widest=0;
            foreach(var child in rectChildren){var label=child.GetComponentInChildren<Text>();if(label!=null)widest=Mathf.Max(widest,label.preferredWidth);}
            columns=InteractionLayoutPolicy.AnswerColumns(rectTransform.rect.width,widest,GamePreferences.TextScale,Conversation);
            cardWidth=Mathf.Max(1,(rectTransform.rect.width-(columns-1)*Gap)/columns);
        }
        float Height(RectTransform child)
        {
            var label=child.GetComponentInChildren<Text>();if(label==null)return Mathf.Max(44,LayoutUtility.GetPreferredHeight(child));
            float insets=label.rectTransform.offsetMin.x-label.rectTransform.offsetMax.x;
            var settings=label.GetGenerationSettings(new Vector2(Mathf.Max(1,cardWidth-insets),0));settings.resizeTextForBestFit=false;
            return InteractionLayoutPolicy.CardHeight(label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text,settings)/label.pixelsPerUnit);
        }
        public override void SetLayoutHorizontal()
        {MeasureColumns();for(int i=0;i<rectChildren.Count;i++)SetChildAlongAxis(rectChildren[i],0,(i%columns)*(cardWidth+Gap),cardWidth);}
        public override void SetLayoutVertical()
        {
            float y=0;
            for(int start=0;start<rectChildren.Count;start+=columns)
            {
                float rowHeight=44;for(int index=start;index<Mathf.Min(start+columns,rectChildren.Count);index++)rowHeight=Mathf.Max(rowHeight,Height(rectChildren[index]));
                for(int index=start;index<Mathf.Min(start+columns,rectChildren.Count);index++)SetChildAlongAxis(rectChildren[index],1,y,rowHeight);
                y+=rowHeight+Gap;
            }
        }
    }

    public sealed class InteractionCardLayout:MonoBehaviour,ILayoutElement
    {
        Text label;
        public void Configure(Text text){label=text;}
        public void CalculateLayoutInputHorizontal(){}
        public void CalculateLayoutInputVertical(){}
        public float minWidth=>0;public float preferredWidth=>label==null?0:Mathf.Min(720,label.preferredWidth+label.rectTransform.offsetMin.x-label.rectTransform.offsetMax.x);public float flexibleWidth=>1;
        public float minHeight=>44;public float flexibleHeight=>0;public int layoutPriority=>2;
        public float preferredHeight
        {
            get
            {
                if(label==null)return 44;var rect=(RectTransform)transform;
                float width=rect.rect.width;if(width<40&&rect.parent is RectTransform parent)width=parent.rect.width;
                float insets=label.rectTransform.offsetMin.x-label.rectTransform.offsetMax.x;
                var settings=label.GetGenerationSettings(new Vector2(Mathf.Max(40,width-insets),0));settings.resizeTextForBestFit=false;
                return InteractionLayoutPolicy.CardHeight(label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text,settings)/label.pixelsPerUnit);
            }
        }
    }

    public sealed class InteractionRowLayout:MonoBehaviour,ILayoutElement
    {
        public float MinimumHeight=44;
        public void CalculateLayoutInputHorizontal(){}
        public void CalculateLayoutInputVertical(){}
        public float minWidth=>-1;public float preferredWidth=>-1;public float flexibleWidth=>-1;
        public float minHeight=>MinimumHeight;public float flexibleHeight=>0;public int layoutPriority=>2;
        public float preferredHeight
        {
            get
            {
                float height=MinimumHeight;foreach(Transform child in transform)if(child.gameObject.activeSelf&&child is RectTransform rect)height=Mathf.Max(height,LayoutUtility.GetPreferredHeight(rect));return height;
            }
        }
    }
}
