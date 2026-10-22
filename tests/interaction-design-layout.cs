using System;
using System.Reflection;

public static class InteractionDesignLayoutTests
{
    static int failures;
    static object Policy(string name, params object[] args)
    {
        var type=Assembly.GetExecutingAssembly().GetType("AfterTheKnock.InteractionLayoutPolicy");
        if(type==null)throw new Exception("Interaction layout policy is missing");
        return type.GetMethod(name,BindingFlags.Public|BindingFlags.Static).Invoke(null,args);
    }
    static void Check(string label,Action body)
    {try{body();Console.WriteLine("PASS: "+label);}catch(Exception e){failures++;Console.WriteLine("FAIL: "+label+" — "+e.GetBaseException().Message);}}
    static void Equal(object actual,object expected){if(!actual.Equals(expected))throw new Exception("expected "+expected+", got "+actual);}
    public static int Main()
    {
        Check("Wide short responses use two columns",()=>Equal(Policy("Columns",720f,200f,1f),2));
        Check("Narrow object panel keeps one column",()=>Equal(Policy("Columns",450f,200f,1f),1));
        Check("Long answer keeps a full width card",()=>Equal(Policy("Columns",720f,700f,1f),1));
        Check("Large text keeps answers readable",()=>Equal(Policy("Columns",720f,220f,1.4f),1));
        Check("Conversation answers keep a single narrative thread",()=>Equal(Policy("AnswerColumns",720f,200f,1f,true),1));
        Check("Object choices retain responsive pairs",()=>Equal(Policy("AnswerColumns",720f,200f,1f,false),2));
        Check("Choice target never becomes shorter than 44",()=>Equal(Policy("CardHeight",12f),44f));
        Check("Wrapped response includes vertical padding",()=>Equal(Policy("CardHeight",90f),114f));
        Check("Dialogue page reserves measured text height",()=>Equal(Policy("PageHeight",242f,1f),254f));
        Check("Short pages reserve stable scaled reading block",()=>Equal(Policy("PageHeight",50f,1.4f),238f));
        Check("Short NPC reply keeps compact stable space",()=>Equal(Policy("ConversationPageHeight",45f,1f),84f));
        Check("Long NPC reply reserves actual text height",()=>Equal(Policy("ConversationPageHeight",140f,1f),148f));
        Check("NPC reading space follows large text",()=>Equal(Policy("ConversationPageHeight",45f,1.4f),118f));
        Check("Widescreen NPC panel stays in lower half",()=>Equal(Policy("ConversationPanelHeight",848f,1f),441f));
        Check("Small canvas keeps panel below its upper margin",()=>Equal(Policy("ConversationPanelHeight",420f,1.4f),324f));
        Check("Reduced motion removes reveal animation",()=>Equal(Policy("FadeSeconds",0f),0f));
        Check("Normal reveal stays within approved interval",()=>Equal(Policy("FadeSeconds",1f),.18f));
        Console.WriteLine("INTERACTION_LAYOUT_CHECKS: 17 checks, "+failures+" failures");return failures==0?0:1;
    }
}
