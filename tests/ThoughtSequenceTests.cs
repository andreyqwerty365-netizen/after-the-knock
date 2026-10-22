using System;
using AfterTheKnock;
public static class ThoughtSequenceTests
{
    static int checks,failures;
    static void Check(bool value,string message){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+message);}}
    public static int Main()
    {
        var thoughts=new ThoughtSequence();thoughts.Enqueue("  ");thoughts.Enqueue("Первая мысль.");thoughts.Enqueue("Вторая мысль.");
        Check(thoughts.Count==2,"blank thoughts never occupy the queue");
        thoughts.Advance(1,true);Check(!thoughts.IsVisible&&thoughts.VisibleText=="","critical dialogue prevents thoughts from appearing");
        thoughts.Advance(2.6,false);Check(thoughts.Current=="Первая мысль."&&thoughts.VisibleText.Length>0&&thoughts.VisibleText.Length<thoughts.Current.Length,"thoughts type progressively in FIFO order after dialogue and a quiet pause");
        string partial=thoughts.VisibleText;thoughts.Advance(20,true);Check(!thoughts.IsVisible&&thoughts.VisibleText==partial&&thoughts.Count==2,"dialogue pauses typing and lifetime without dropping thoughts");
        thoughts.Advance(3.5,false);Check(thoughts.VisibleText==thoughts.Current&&thoughts.Count==2,"fully typed thought remains readable");
        thoughts.Advance(20,false);thoughts.Advance(2.6,false);Check(thoughts.Current=="Вторая мысль.","next queued thought waits until the first expires and the pause ends");
        thoughts.Clear();Check(thoughts.Count==0&&!thoughts.IsVisible&&thoughts.Current==""&&thoughts.VisibleText=="","leaving a scene removes current and queued thoughts");
        thoughts.Enqueue("Новая история.");thoughts.Advance(.1,false);Check(thoughts.Current=="Новая история.","cleared queue accepts a fresh lifecycle");
        thoughts.Clear();int shown=0;thoughts.GoalShown+=key=>shown++;
        thoughts.Enqueue("Осмотр комнаты.");thoughts.ReplaceGoal("generator","Проверю генератор.");thoughts.ReplaceGoal("radio","Проверю эфир.");thoughts.ReplaceGoal("window","Посмотрю на двор.");
        Check(thoughts.Count==2&&shown==0,"hidden goal changes keep only the latest stage and preserve unrelated thoughts");
        thoughts.Advance(1,true);Check(shown==0,"blocked goal stages are not recorded as shown");
        thoughts.Advance(3.5,false);thoughts.Advance(20,false);thoughts.Advance(2.6,false);
        Check(thoughts.Current=="Посмотрю на двор."&&thoughts.CurrentGoal=="window"&&shown==1,"only the current stage is marked when it actually appears");
        thoughts.ReplaceGoal("window",null);Check(thoughts.Count==1,"refresh preserves a currently visible remembered goal");
        thoughts.ReplaceGoal("watch","Договорюсь о смене.");Check(thoughts.Current==""&&thoughts.Count==1,"obsolete visible goal is replaced promptly");
        thoughts.ReplaceGoal("",null);Check(thoughts.Count==0,"completed orientation removes pending goal without stale instructions");
        Console.WriteLine("Thought sequence: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
