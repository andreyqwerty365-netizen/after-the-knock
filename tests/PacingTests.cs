using System;
using System.Collections.Generic;
using System.IO;
using AfterTheKnock;

public static class PacingTests
{
    static int checks,failures;
    static Dictionary<string,object> Obj(params object[] pairs){var d=new Dictionary<string,object>();for(int i=0;i<pairs.Length;i+=2)d[(string)pairs[i]]=pairs[i+1];return d;}
    static Dictionary<string,object> Map(object v)=>(Dictionary<string,object>)v;
    static void Check(bool value,string label){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
    public static int Main()
    {
        var content=Map(Json.Parse(File.ReadAllText("Assets/StreamingAssets/content.json")));
        content["events"]=new List<object>();
        content["pacing"]=Obj("enabled",true,"action_minutes",Obj("clock",1,"window",60,"repair",180,"talk",45),"day_start",480,"night_start",1200);
        var model=new GameModel(content,Path.Combine("tests/artifacts/pacing",Guid.NewGuid().ToString("N")));model.NewGame();
        int minute=Convert.ToInt32(model.State["minute"]);var clock=model.Perform("clock");
        Check(clock.Ok&&Convert.ToInt32(model.State["minute"])-minute==1,"clock uses campaign timing, not legacy constant");
        minute=Convert.ToInt32(model.State["minute"]);var observe=model.Perform("window");
        Check(observe.Ok&&Convert.ToInt32(model.State["minute"])-minute==60,"substantive observation consumes a daytime hour");
        model.State["minute"]=1170;var before=Json.Stringify(model.State);var lateRepair=model.Perform("repair");
        Check(!lateRepair.Ok&&Json.Stringify(model.State)==before,"house work that cannot finish before night is refused atomically");
        model.State["minute"]=1260;before=Json.Stringify(model.State);var nightRepair=model.Perform("repair");
        Check(!nightRepair.Ok&&Json.Stringify(model.State)==before,"night is for arrivals; direct household work is unavailable");
        model.State["minute"]=600;model.State["visitor"]="lev";Map(model.State["flags"])["visitor_until"]=10000;before=Json.Stringify(model.State);
        var daytimeAdmission=model.Perform("door_admit");
        Check(!daytimeAdmission.Ok&&Json.Stringify(model.State)==before,"legacy pending visitors cannot be admitted during daytime");
        Console.WriteLine("Pacing checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}
