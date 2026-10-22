using System;
using System.Reflection;
using AfterTheKnock;
public static class ThoughtLifetimeTests
{
    static int failures;
    static void Check(bool condition,string message){if(!condition){failures++;Console.WriteLine("FAIL: "+message);}}
    public static int Main()
    {
        var method=typeof(ThoughtSequence).GetMethod("Enqueue",new[]{typeof(string),typeof(Func<bool>)});
        Check(method!=null,"thoughts accept relevance conditions");
        if(method!=null)
        {
            var q=new ThoughtSequence();bool pending=true;
            method.Invoke(q,new object[]{"Проверю окно.",new Func<bool>(()=>pending)});
            q.Advance(.1,true);pending=false;q.Advance(.1,true);Check(q.Count==0,"completed action removes blocked hints before dialogue closes");
            pending=true;method.Invoke(q,new object[]{"Вечером прочту книгу.",new Func<bool>(()=>pending)});q.Advance(2.6,false);
            pending=false;q.Advance(.1,false);Check(q.Count==0&&q.Current=="","phase change removes even visible obsolete hints");
            q.Enqueue("Это стоит запомнить.");method.Invoke(q,new object[]{"Нужен ключ.",new Func<bool>(()=>false)});q.Advance(2.6,false);Check(q.Count==1&&q.Current=="Это стоит запомнить.","invalid hints do not discard unrelated observations");
        }
        Console.WriteLine("ThoughtLifetimeTests: "+failures+" failures");return failures==0?0:1;
    }
}
