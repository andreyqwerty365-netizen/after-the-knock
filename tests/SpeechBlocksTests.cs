using System;
using System.Linq;
using System.Text.RegularExpressions;
using AfterTheKnock;

public static class SpeechBlocksTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static string Compact(string text)=>Regex.Replace(text,@"\s+","");
    public static int Main()
    {
        var speakers=SpeechBlocks.Split("Вера: «Проверим воду». Герой: «Пойду в подвал».");
        Check(speakers.Count==2&&speakers[0].StartsWith("Вера:")&&speakers[1].StartsWith("Герой:"),"different speakers never share one block even on one line");
        var paragraphs=SpeechBlocks.Split("В подвале тихо.\n\nНа лестнице скрипнула доска.");
        Check(paragraphs.Count==2,"separate authored paragraphs remain separate meanings");
        var quoted=SpeechBlocks.Split("Вера: «Запас есть. Но безопасность ещё проверим».");
        Check(quoted.Count==1,"one short speaker statement retains its connected sentences");
        var mixed=SpeechBlocks.Split("Шум стих.\nДенис: «Вы вернётесь?»\nЯ: «Да».");
        Check(mixed.Count==3&&mixed[1].StartsWith("Денис:")&&mixed[2].StartsWith("Я:"),"narration and two explicit dialogue lines remain distinct");
        string longText="Вера: «"+string.Join(" ",Enumerable.Repeat("Проверим запас воды перед наступлением ночи.",12))+"»";
        var bounded=SpeechBlocks.Split(longText);
        Check(bounded.Count>1&&bounded.All(block=>block.Length<=220),"long speech is split into short readable blocks");
        Check(Compact(string.Concat(bounded))==Compact(longText),"splitting never drops or rewrites words and punctuation");
        Check(SpeechBlocks.Split("Вечер, 20:20. В доме тихо.").Count==1,"a clock value is not mistaken for a new speaker");
        Check(SpeechBlocks.Split(null).Count==0&&SpeechBlocks.Split(" \n ").Count==0,"empty speech has no placeholder page");
        Check(SpeechBlocks.ConsumedKey("vera","Вода есть")==SpeechBlocks.ConsumedKey("vera","Вода есть"),"consumed key is stable for actual speaker and source");
        Check(SpeechBlocks.ConsumedKey("vera","Вода есть")!=SpeechBlocks.ConsumedKey("lev","Вода есть")&&SpeechBlocks.ConsumedKey("vera","Вода есть")!=SpeechBlocks.ConsumedKey("vera","Воды нет"),"another speaker or changed source is a fresh speech");
        Console.WriteLine("SpeechBlocks: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
