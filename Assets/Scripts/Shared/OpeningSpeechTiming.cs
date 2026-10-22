using System;

namespace AfterTheKnock
{
    /// <summary>Reading time for one speech block, independent of its reveal animation.</summary>
    public sealed class OpeningSpeechTiming
    {
        double readingSeconds,revealedAt;
        bool hasPage;

        public double Elapsed { get; private set; }
        public bool IsRevealed { get; private set; }
        public bool AutoAdvanceReady=>hasPage&&IsRevealed&&Elapsed>=Math.Max(readingSeconds,revealedAt+2d);

        public void Reset(string text)
        {
            int words=(text??"").Split((char[])null,StringSplitOptions.RemoveEmptyEntries).Length;
            hasPage=words>0;readingSeconds=words*.4d;
            Elapsed=0;revealedAt=0;IsRevealed=false;
        }

        public void Reveal()
        {
            if(IsRevealed)return;
            IsRevealed=true;revealedAt=Elapsed;
        }

        public void Advance(float seconds)
        {
            if(float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<0)return;
            Elapsed+=seconds;
        }
    }
}
