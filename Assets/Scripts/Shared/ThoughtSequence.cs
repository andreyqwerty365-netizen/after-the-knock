using System;
using System.Collections.Generic;
namespace AfterTheKnock
{
    /// <summary>Relevant observations and one current instruction, separated by quiet reading pauses.</summary>
    public sealed class ThoughtSequence
    {
        sealed class Entry {public string Text,Goal;public Func<bool> Relevant;public Entry(string text,string goal="",Func<bool> relevant=null){Text=text;Goal=goal;Relevant=relevant;}public bool Valid=>Relevant==null||Relevant();}
        readonly Queue<Entry> pending=new Queue<Entry>();
        const double QuietSeconds=2.5;
        double characters,readingTime,quietRemaining;
        string targetGoal="";
        Func<bool> currentRelevant;
        public string Current {get;private set;}="";
        public string CurrentGoal {get;private set;}="";
        public event Action<string> GoalShown;
        public string VisibleText=>Current.Substring(0,Math.Min(Current.Length,(int)characters));
        public bool IsVisible {get;private set;}
        public int Count=>pending.Count+(Current.Length>0?1:0);
        public void Enqueue(string text){Enqueue(text,null);}
        public void Enqueue(string text,Func<bool> relevant)
        {
            if(string.IsNullOrWhiteSpace(text))return;text=text.Trim();
            if(Current==text)return;foreach(var entry in pending)if(entry.Text==text)return;
            pending.Enqueue(new Entry(text,"",relevant));
        }
        public void ReplaceGoal(string key,string text){ReplaceGoal(key,text,null);}
        public void ReplaceGoal(string key,string text,Func<bool> relevant)
        {
            key=key??"";
            if(CurrentGoal.Length>0&&CurrentGoal!=key)ResetCurrent();
            if(targetGoal!=key&&Current.Length==0)quietRemaining=QuietSeconds;
            targetGoal=key;
            var retained=new Queue<Entry>();bool queued=false;
            while(pending.Count>0)
            {
                var entry=pending.Dequeue();if(entry.Goal.Length==0)retained.Enqueue(entry);
                else if(entry.Goal==key&&!queued){retained.Enqueue(entry);queued=true;}
            }
            while(retained.Count>0)pending.Enqueue(retained.Dequeue());
            if(key.Length>0&&CurrentGoal!=key&&!queued&&!string.IsNullOrWhiteSpace(text))pending.Enqueue(new Entry(text.Trim(),key,relevant));
        }
        public void Advance(double seconds,bool blocked)
        {
            if(currentRelevant!=null&&!currentRelevant())ResetCurrent();
            int remaining=pending.Count;while(remaining-->0){var candidate=pending.Dequeue();if(candidate.Valid)pending.Enqueue(candidate);}
            IsVisible=false;if(blocked){quietRemaining=QuietSeconds;return;}
            seconds=Math.Max(0,seconds);
            if(quietRemaining>0){quietRemaining-=seconds;if(quietRemaining>0)return;seconds=-quietRemaining;quietRemaining=0;}
            if(Current.Length==0&&pending.Count>0){var entry=pending.Dequeue();Current=entry.Text;CurrentGoal=entry.Goal;currentRelevant=entry.Relevant;characters=0;readingTime=0;if(CurrentGoal.Length>0)GoalShown?.Invoke(CurrentGoal);}
            if(Current.Length==0){IsVisible=false;return;}
            IsVisible=true;
            if(characters<Current.Length){characters=Math.Min(Current.Length,characters+seconds*34);return;}
            readingTime+=seconds;
            if(readingTime>=Math.Min(14,Math.Max(4,Current.Length/22d)))
            {ResetCurrent();}
        }
        void ResetCurrent(){Current="";CurrentGoal="";currentRelevant=null;characters=0;readingTime=0;quietRemaining=QuietSeconds;IsVisible=false;}
        public void Clear(){pending.Clear();ResetCurrent();quietRemaining=0;targetGoal="";}
    }
}
