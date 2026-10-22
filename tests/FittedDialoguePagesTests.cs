using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

public static class FittedDialoguePagesTests
{
    static List<string> Split(string text,Func<string,bool> fits)
    {
        var type=Assembly.GetExecutingAssembly().GetType("AfterTheKnock.FittedDialoguePages");
        if(type==null)throw new Exception("Content fitting paginator is missing");
        return (List<string>)type.GetMethod("Split").Invoke(null,new object[]{text,fits});
    }
    static void Need(bool value,string message){if(!value)throw new Exception(message);}
    public static void Main()
    {
        string source="Ночью здесь слышен каждый шаг.\n\nЯ открыла дверь. Коридор был пуст, а на полу остался мокрый след.";
        var full=Split(source,s=>s.Length<=200);
        Need(full.Count==1&&full[0]==source,"A reply which fits remains whole, including paragraphs");
        var pages=Split(source,s=>s.Length<=37);
        Need(pages.Count>1&&pages.All(s=>s.Length<=37),"Every page respects the actual available text budget");
        Need(string.Concat(pages)==source,"Paging retains every authored character and paragraph break");
        string word=new string('я',200);
        Need(string.Concat(Split(word,s=>s.Length<=20))==word,"Long unbroken text cannot stall or lose characters");
        Need(Split("",s=>true).SequenceEqual(new[]{""}),"Empty content has one stable page");
        Console.WriteLine("FITTED_DIALOGUE_PAGES_OK: whole reply, measured budget, preserved text, long words and empty content");
    }
}
