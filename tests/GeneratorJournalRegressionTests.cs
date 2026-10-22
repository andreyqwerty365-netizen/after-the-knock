using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class GeneratorJournalRegressionTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static bool Near(double a,double b)=>Math.Abs(a-b)<.00001;
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(double fuel=0,bool started=true,bool connected=true)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.Combine(Path.GetTempPath(),"generator-journal-"+Guid.NewGuid().ToString("N")));
        m.NewGame();StoryProgressionSystem.Enable(m.State,m.Content);
        m.State["day"]=2;m.State["minute"]=980;m.State["generator"]=0d;
        m.State["pending_event"]=C.Obj();m.State["visitor"]="";
        var f=F(m);f["tutorial_active"]=true;f["generator_started"]=started;f["main_breaker_flow"]=true;f["main_breaker_version"]=1;f["main_breaker_lever"]=connected?1d:0d;
        f["cycle_phase"]="evening";f["energy"]=8d;f["energy_day"]=2;
        var r=C.M(m.State,"resources");r["fuel"]=fuel;r["food"]=100d;r["water"]=100d;r["materials"]=20d;
        return m;
    }
    static string Last(GameModel m)=>Convert.ToString(C.L(m.State,"log").Last());
    static void RepairMessages()
    {
        var m=Fresh();var r=C.M(m.State,"resources");double materials=D.F(r,"materials"),energy=m.Energy;int now=C.Now(m.State);
        string problem=TaskSystem.Assign(m.State,m.Content,"vera","repair",room:"basement");Check(problem=="","real Vera repair assignment: "+problem);
        StoryProgressionSystem.FinishTasks(m.State,m.Content);Check(C.L(m.State,"tasks").Count==0,"real task completion");
        Check(Near(D.F(m.State,"generator"),48)&&D.F(r,"fuel")==0,"repair restores condition without inventing fuel");
        Check(Near(D.F(r,"materials"),materials-2)&&m.Energy==energy&&C.Now(m.State)==now,"task preserves real materials, energy and phase costs");
        Check(D.B(F(m),"generator_repaired")&&!D.B(F(m),"generator_failed"),"repair consequences preserved");
        string note=string.Join("\n",C.L(m.State,"log").Select(Convert.ToString));
        Check(!note.Contains("Насос и передатчик снова работают"),"empty tank never reports restored power");
        Check(note.Contains("бак пуст"),"empty tank explains missing fuel");
        string file=Path.Combine(Path.GetTempPath(),"generator-journal-save-"+Guid.NewGuid().ToString("N")+".json");
        try{Check(m.SaveGame(file),"save empty-tank repair");var loaded=Fresh();Check(loaded.LoadGame(file),"reload empty-tank repair");Check(string.Join("\n",C.L(loaded.State,"log").Select(Convert.ToString)).Contains("бак пуст"),"truthful repair journal survives reload");}
        finally{if(File.Exists(file))File.Delete(file);}
        var powered=Fresh(2);TaskSystem.Repair(powered.State);Check(Last(powered).Contains("Насос и передатчик снова работают"),"working engine reports restored power");
        var off=Fresh(2,true,false);TaskSystem.Repair(off.State);Check(Last(off).Contains("рубильник дома отключён"),"disconnected breaker is explained");
        var unstarted=Fresh(2,false);TaskSystem.Repair(unstarted.State);Check(Last(unstarted).Contains("первый ручной запуск"),"unstarted engine still needs startup");
        var weak=Fresh(2);TaskSystem.Repair(weak.State,5);Check(!Last(weak).Contains("снова работают"),"insufficient condition does not report restored power");
    }
    static void Daily(double fuel,double condition,bool started,string spent)
    {
        var m=Fresh(fuel,started);m.State["generator"]=condition;var r=C.M(m.State,"resources");int now=C.Now(m.State);double energy=m.Energy;
        TaskSystem.Daily(m.State,m.Content);double actual=fuel-D.F(r,"fuel");bool running=started&&condition>10&&fuel>0;
        Check(Near(actual,running?Math.Min(.72,fuel):0),"daily resource charge for fuel="+fuel+", condition="+condition);
        Check(Last(m).Contains(spent),"journal matches actual charge "+spent+": "+Last(m));
        Check(m.Energy==energy&&C.Now(m.State)==now,"daily accounting adds no energy or phase cost");
        double decay=D.F(C.M(C.M(m.Content,"campaign"),"balance"),"generator_decay_repaired",.7);
        double expected=running?Math.Max(0,condition-decay*24):condition;if(D.F(r,"fuel")<=0)expected=0;
        Check(Near(D.F(m.State,"generator"),expected),"daily wear and empty-tank consequence preserved");
        if(D.F(r,"fuel")<=0)Check(D.B(F(m),"generator_failed"),"empty tank retains failure flag");
    }
    public static int Main()
    {
        RepairMessages();Daily(2,70,true,"0,72 топлива");Daily(.64,70,true,"0,64 топлива");Daily(.005,70,true,"0,005 топлива");
        Daily(0,70,true,"не расходовал топливо");Daily(2,10,true,"не расходовал топливо");Daily(2,70,false,"не расходовал топливо");
        Console.WriteLine("GeneratorJournalRegression: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
