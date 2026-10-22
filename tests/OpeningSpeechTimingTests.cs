using System;
using AfterTheKnock;

public static class OpeningSpeechTimingTests
{
    static int checks,failures;
    static void Check(bool value,string message){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+message);}}
    const string TenWords="один два три четыре пять шесть семь восемь девять десять";

    public static int Main()
    {
        var page=new OpeningSpeechTiming();
        page.Reset(TenWords);
        Check(page.Elapsed==0&&!page.IsRevealed&&!page.AutoAdvanceReady,"reset starts a hidden page at zero");
        page.Advance(8);
        Check(!page.AutoAdvanceReady,"time alone cannot skip an unrevealed page");
        page.Reveal();
        Check(page.IsRevealed&&!page.AutoAdvanceReady,"full reveal always retains its reading grace period");
        page.Advance(1.99f);Check(!page.AutoAdvanceReady,"late reveal waits at least two more seconds");
        page.Advance(.02f);Check(page.AutoAdvanceReady,"late reveal advances after its two-second grace period");

        page.Reset(TenWords);page.Reveal();page.Advance(2);
        Check(!page.AutoAdvanceReady,"early manual completion cannot shorten the word reading duration");
        page.Advance(1.99f);Check(!page.AutoAdvanceReady,"ten words require four seconds at 150 words per minute");
        page.Advance(.02f);Check(page.AutoAdvanceReady,"early reveal becomes ready once the reading duration expires");

        page.Reset("Коротко.");page.Advance(.5f);page.Reveal();page.Advance(1);
        page.Reveal();page.Advance(1);
        Check(page.AutoAdvanceReady,"repeated reveal cannot move the first reveal timestamp");

        page.Reset("Новая страница");
        Check(page.Elapsed==0&&!page.IsRevealed&&!page.AutoAdvanceReady,"reset clears timing and reveal state from the old page");
        foreach(float invalid in new[]{-1f,float.NaN,float.PositiveInfinity,float.NegativeInfinity})page.Advance(invalid);
        Check(page.Elapsed==0,"negative and non-finite deltas are ignored");
        page.Advance(0);page.Advance(.5f);
        Check(page.Elapsed==.5,"zero delta is harmless and finite positive time accumulates");
        page.Reveal();page.Advance(float.NaN);page.Advance(float.PositiveInfinity);
        Check(!page.AutoAdvanceReady&&page.Elapsed==.5,"invalid input cannot bypass the grace period");
        page.Advance(2);Check(page.AutoAdvanceReady,"the clock remains usable after invalid input");

        foreach(string empty in new[]{null,""," \t\n\r\u00a0"})
        {
            page.Reset(empty);page.Reveal();page.Advance(100);
            Check(!page.AutoAdvanceReady,"empty or whitespace text is never an automatic page");
        }
        page.Reset("один\tдва\nтри\r\nчетыре\u00a0пять шесть семь восемь девять десять");
        page.Reveal();page.Advance(3.99f);Check(!page.AutoAdvanceReady,"Unicode whitespace separates words consistently");
        page.Advance(.02f);Check(page.AutoAdvanceReady,"mixed whitespace retains the same reading duration");

        Console.WriteLine("OpeningSpeechTimingTests: "+checks+" checks, "+failures+" failures");
        return failures==0?0:1;
    }
}
