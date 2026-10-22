using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class GeneratorDailyRegressionTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static bool Near(double a,double b)=>Math.Abs(a-b)<.00001;
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(double condition=70,double fuel=3,bool started=true)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.Combine(Path.GetTempPath(),"generator-daily-"+Guid.NewGuid().ToString("N")));
        m.NewGame();m.State["generator"]=condition;var r=C.M(m.State,"resources");r["fuel"]=fuel;r["food"]=100d;r["water"]=100d;
        F(m)["tutorial_active"]=true;F(m)["generator_started"]=started;StoryProgressionSystem.Enable(m.State,m.Content);return m;
    }
    static void Daily(GameModel m,bool running,string label)
    {
        var r=C.M(m.State,"resources");double fuel=D.F(r,"fuel"),condition=D.F(m.State,"generator"),food=D.F(r,"food"),water=D.F(r,"water");
        int now=C.Now(m.State);double energy=m.Energy;
        var balance=C.M(C.M(m.Content,"campaign"),"balance");int mouths=ModernizationSystem.AllEntities(m.State).Count(C.IsResident)+1;
        double ration=D.S(m.State,"ration")=="full"?1:D.S(m.State,"ration")=="economy"?.7:.4;
        TaskSystem.Daily(m.State,m.Content);
        Check(Near(D.F(r,"fuel"),Math.Max(0,fuel-(running?.72:0))),label+": only a working engine burns daily fuel");
        double expected=running?Math.Max(0,condition-D.F(balance,"generator_decay_repaired",.7)*24):condition;
        if(D.F(r,"fuel")<=0)expected=0; // Existing empty-tank failure consequence is preserved.
        Check(Near(D.F(m.State,"generator"),expected),label+": only a working engine wears");
        Check(Near(D.F(r,"food"),food-2*mouths*ration*D.F(balance,"food_per_person_meal",1))&&Near(D.F(r,"water"),water-2*mouths*D.F(balance,"water_per_person_meal",.8)),label+": two daily meals remain charged");
        Check(C.Now(m.State)==now&&m.Energy==energy,label+": daily consumption adds no time or energy");
        string note=Convert.ToString(C.L(m.State,"log").Last());
        Check(note.Contains("0,72")==running,label+": journal reports actual fuel consumption");
    }
    static void RepairAndRestart()
    {
        var m=Fresh(10);Daily(m,false,"stopped before repair");
        F(m)["manual_cycle"]=true;F(m)["cycle_phase"]="evening";F(m)["energy"]=8d;F(m)["energy_day"]=D.I(m.State,"day");
        var result=m.Perform("generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));
        Check(result.Ok,"stopped motor can be serviced and restarted: "+result.Message);
        Check(D.F(m.State,"generator")>10&&FirstDaysSystem.GeneratorRunning(m.State),"restart restores a working engine");
        Daily(m,true,"after real restart");
    }
    static void Persistence()
    {
        foreach(double condition in new[]{70d,10d})
        {
            var m=Fresh(condition);string file=Path.Combine(Path.GetTempPath(),"generator-daily-save-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                Check(m.SaveGame(file),"daily fixture saves at condition "+condition);
                var loaded=Fresh();Check(loaded.LoadGame(file),"daily fixture reloads at condition "+condition);
                Check(D.F(loaded.State,"generator")==condition&&D.F(C.M(loaded.State,"resources"),"fuel")==3&&D.B(F(loaded),"generator_started"),"load retains condition, fuel and startup flag");
                Daily(loaded,condition>10,"loaded condition "+condition);
                Check(loaded.SaveGame(file),"post-daily state saves");
                double fuel=D.F(C.M(loaded.State,"resources"),"fuel"),wear=D.F(loaded.State,"generator");
                Check(loaded.LoadGame(file)&&Near(D.F(C.M(loaded.State,"resources"),"fuel"),fuel)&&Near(D.F(loaded.State,"generator"),wear),"post-daily values survive reload");
            }
            finally{if(File.Exists(file))File.Delete(file);}
        }
    }
    public static int Main()
    {
        Daily(Fresh(),true,"working");Daily(Fresh(10),false,"threshold stopped");Daily(Fresh(0),false,"fully broken");
        var empty=Fresh(70,0);Daily(empty,false,"empty tank");Check(D.B(F(empty),"generator_failed"),"empty tank retains failure consequence");
        Daily(Fresh(70,3,false),false,"never started");
        var off=Fresh();F(off)["main_breaker_flow"]=true;F(off)["main_breaker_version"]=1;F(off)["main_breaker_lever"]=0d;
        Check(!FirstDaysSystem.PowerOn(off.State),"fixture breaker is disconnected");Daily(off,true,"breaker disconnected");
        RepairAndRestart();Persistence();
        Console.WriteLine("GeneratorDailyRegression: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
