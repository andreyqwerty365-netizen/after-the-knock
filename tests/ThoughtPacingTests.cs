using System;
using AfterTheKnock;
public static class ThoughtPacingTests
{
    static int checks,failures;
    static void Check(bool condition,string message){checks++;if(!condition){failures++;Console.WriteLine("FAIL: "+message);}}
    public static int Main()
    {
        var q=new ThoughtSequence();int shown=0;q.GoalShown+=key=>shown++;
        q.ReplaceGoal("water","Проверю цистерну.");q.Advance(.1,false);
        Check(q.Current==""&&shown==0,"a new instruction waits for a quiet pause before appearing");
        q.Advance(2.5,false);Check(q.CurrentGoal=="water"&&shown==1,"current instruction appears after the pause");
        q.ReplaceGoal("fuel","Проверю запас топлива.");q.Advance(.1,false);
        Check(q.Current==""&&shown==1,"completing a step removes it without immediately issuing the next one");
        q.Advance(20,true);q.Advance(2.4,false);
        Check(q.Current==""&&shown==1,"time spent in an interaction does not count toward the quiet pause");
        q.Advance(.2,false);Check(q.CurrentGoal=="fuel"&&shown==2,"only the latest step appears after an interaction and a pause");

        q.Clear();q.Enqueue("Двигатель работает ровно.");q.Enqueue("Двигатель работает ровно.");
        Check(q.Count==1,"repeated feedback does not flood the queue");
        q.Advance(2,false);q.Advance(20,false);q.Enqueue("Проверю эфир.");q.Advance(.1,false);
        Check(q.Current=="","separate thoughts have a breathing space between them");
        q.Advance(2.5,false);Check(q.Current=="Проверю эфир.","the next observation can appear after the breathing space");

        q.Clear();bool inRoom=true;q.Enqueue("На стекле свежий след.",()=>inRoom);q.Advance(.1,false);
        inRoom=false;q.Enqueue("Проверю дверь.");q.Advance(.1,false);
        Check(q.Current==""&&q.Count==1,"leaving an observation behind removes it and pauses before the next thought");
        q.Advance(2.5,false);Check(q.Current=="Проверю дверь.","discarded contextual text does not block a later relevant thought");
        Console.WriteLine("Thought pacing: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
