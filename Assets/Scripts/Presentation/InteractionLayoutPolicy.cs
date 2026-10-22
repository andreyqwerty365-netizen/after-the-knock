using System;

namespace AfterTheKnock
{
    // Geometry only; shared by real UI layout and the standalone acceptance checks.
    public static class InteractionLayoutPolicy
    {
        public static int Columns(float width,float widestLabelWidth,float textScale)
        {
            float scale=Math.Max(.85f,Math.Min(1.4f,textScale));
            float column=(width-12)/2;
            return width>=560*scale&&widestLabelWidth<=Math.Max(0,column-36)*1.55f?2:1;
        }
        public static int AnswerColumns(float width,float widestLabelWidth,float textScale,bool conversation)=>conversation?1:Columns(width,widestLabelWidth,textScale);
        public static float CardHeight(float measuredTextHeight)=>Math.Max(44,(float)Math.Ceiling(measuredTextHeight)+24);
        public static float PageHeight(float measuredTextHeight,float textScale)=>Math.Max((float)Math.Round(170*textScale),(float)Math.Ceiling(measuredTextHeight)+12);
        public static float ConversationPageHeight(float measuredTextHeight,float textScale)=>Math.Max((float)Math.Round(84*textScale),(float)Math.Ceiling(measuredTextHeight)+8);
        public static float ConversationPanelHeight(float canvasHeight,float textScale)=>Math.Min(Math.Max(200,canvasHeight-96),(float)Math.Round(Math.Max(360,Math.Min(500,canvasHeight*.52f+(textScale-1)*80))));
        public static float FadeSeconds(float motionScale)=>motionScale<=0?0:.18f;
    }
}
