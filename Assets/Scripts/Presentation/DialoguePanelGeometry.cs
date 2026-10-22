using System;

namespace AfterTheKnock
{
    public readonly struct DialoguePanelMeasure
    {
        public readonly float Left,Top,Width,Height,FooterHeight,ContentCapacity;
        public readonly bool Overflow;
        public DialoguePanelMeasure(float left,float top,float width,float height,float footer,float capacity,bool overflow)
        {Left=left;Top=top;Width=width;Height=height;FooterHeight=footer;ContentCapacity=capacity;Overflow=overflow;}
    }
    public static class DialoguePanelGeometry
    {
        public static DialoguePanelMeasure Measure(float canvasWidth,float canvasHeight,float requestedWidth,float textScale,float contentHeight,float footerContentHeight)
        {
            float width=Math.Min(requestedWidth,canvasWidth*.46f),footer=Math.Max(44*textScale,footerContentHeight)+20;
            float maximum=canvasHeight*.76f,capacity=Math.Max(0,maximum-footer-56);
            float height=Math.Min(maximum,Math.Max(0,contentHeight)+footer+56);
            return new DialoguePanelMeasure(canvasWidth*.49f,canvasHeight*.14f,width,height,footer,capacity,contentHeight>capacity+.5f);
        }
        public static float RemainingBudget(float capacity,float contentHeight,float excludedHeight)
        {return Math.Max(0,capacity-Math.Max(0,contentHeight-excludedHeight));}
    }
}
