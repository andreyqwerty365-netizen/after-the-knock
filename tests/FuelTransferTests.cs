using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class FuelTransferTests
{
    static int checks,failures;static readonly List<string> directories=new List<string>();
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Flags(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snapshot(GameModel m)
    {var method=m.GetType().GetMethod("FuelTransferSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh()
    {
        var content=D.Clone(GameContent.Load("Assets/StreamingAssets"));content["events"]=new List<object>();content["horror"]=C.Obj("enabled",false);content["pacing"]=C.Obj("enabled",false);
        content["campaign"]=C.Obj("chapters",new List<object>(),"rules",C.Obj(),"daily_work",new List<object>{C.Obj("day",2,"offers",new List<object>{C.Obj("id","test_fuel","title","Слить топливо","duration",30,"cost",C.Obj("materials",1d),"reward",C.Obj("fuel",4d),"flags_set",new List<object>{"test_fuel_completed"},"completion","Топливо собрано."),C.Obj("id","other_fuel","duration",40,"reward",C.Obj("fuel",3d),"completion","Второе топливо собрано."),C.Obj("id","test_food","duration",20,"reward",C.Obj("food",2d),"completion","Еда приготовлена.")}),C.Obj("day",3,"offers",new List<object>{C.Obj("id","next_fuel","duration",25,"reward",C.Obj("fuel",2d),"completion","Новый запас топлива.")})},"finale",C.Obj());
        string directory=Path.Combine(Path.GetTempPath(),"fuel-transfer-"+Guid.NewGuid().ToString("N"));directories.Add(directory);var m=new GameModel(content,directory);m.NewGame();m.State["day"]=2;m.State["minute"]=1000;m.CampaignStatus();TimeCycleSystem.Begin(m.State,m.Content);return m;
    }
    static ActionResult Enable(GameModel m,string id="test_fuel")=>m.Perform("fuel_transfer_enable",C.Obj("id",id));
    static ActionResult Move(GameModel m,string part,object value,string source="fuel_transfer")=>m.Perform("fuel_transfer_move",C.Obj("source",source,"part",part,"value",value));
    static ActionResult Tick(GameModel m,object tilt,object dt,string source="fuel_transfer")=>m.Perform("fuel_transfer_tick",C.Obj("source",source,"tilt",tilt,"dt",dt));
    static bool Fill(GameModel m)
    {if(!Enable(m).Ok||!Move(m,"cap",1d).Ok||!Move(m,"filter",1d).Ok)return false;for(int i=0;i<42;i++)if(!Tick(m,.5d,.1d).Ok)return false;return true;}
    static string Story(GameModel m)
    {var s=D.Clone(m.State);var f=C.M(s,"flags");foreach(string key in f.Keys.Where(k=>k.StartsWith("fuel_transfer_",StringComparison.Ordinal)).ToArray())f.Remove(key);C.M(s,"modernization").Remove("next_auto_slot");return Json.Stringify(s);}
    static void InvalidMove(GameModel m,string part,object value,string label,string source="fuel_transfer")
    {string before=Json.Stringify(m.State);Check(!Move(m,part,value,source).Ok&&before==Json.Stringify(m.State),label);}
    public static int Main()
    {
        try
        {
            var m=Fresh();string before=Json.Stringify(m.State);Snapshot(m);Check(before==Json.Stringify(m.State)&&!D.B(Snapshot(m),"enabled"),"snapshot leaves legacy state unchanged");
            Check(!Enable(m,"missing").Ok&&!Enable(m,"test_food").Ok&&before==Json.Stringify(m.State),"enable accepts only an available authored job with positive fuel reward");
            string story=Story(m);Check(Enable(m).Ok&&D.B(Snapshot(m),"enabled")&&D.S(Snapshot(m),"job")=="test_fuel"&&Story(m)==story,"explicit enable selects fuel job without story or economic effects");
            Check(D.F(Snapshot(m),"cap")==0&&D.F(Snapshot(m),"filter")==0&&D.F(Snapshot(m),"tilt")==0&&D.F(Snapshot(m),"progress")==0&&!D.B(Snapshot(m),"done")&&!D.B(Snapshot(m),"ready"),"new job starts upright sealed and empty");
            InvalidMove(m,"tilt",.5d,"sealed can cannot tip to pour");Check(Move(m,"cap",1d).Ok,"cap opens continuously");InvalidMove(m,"tilt",.5d,"filter is required before pouring");
            Check(Move(m,"filter",1d).Ok&&Move(m,"tilt",.5d).Ok,"opened and filtered can may tilt");InvalidMove(m,"cap",0d,"tilted can cannot be capped");InvalidMove(m,"filter",0d,"filter cannot move on tilted can");
            Check(Move(m,"tilt",0d).Ok&&Move(m,"cap",.43d).Ok,"upright partial cap is retained");before=Json.Stringify(m.State);Check(Enable(m).Ok&&before==Json.Stringify(m.State),"same job opt-in preserves partial progress and controls");
            foreach(object value in new object[]{-.1d,1.1d,double.NaN,double.PositiveInfinity,double.NegativeInfinity,".5",true,null})InvalidMove(m,"cap",value,"invalid control value fails atomically: "+(value??"null"));
            InvalidMove(m,"unknown",.5d,"unknown control fails atomically");InvalidMove(m,"cap",.5d,"wrong source fails atomically","fuel_inspection");
            before=Json.Stringify(m.State);foreach(object value in new object[]{-.01d,.11d,double.NaN,double.PositiveInfinity,".1",true,null})Check(!Tick(m,.5d,value).Ok&&before==Json.Stringify(m.State),"invalid tick dt fails atomically: "+(value??"null"));
            foreach(object value in new object[]{-.1d,1.01d,double.NaN,double.NegativeInfinity,".5",true,null})Check(!Tick(m,value,.1d).Ok&&before==Json.Stringify(m.State),"invalid actual tilt fails atomically: "+(value??"null"));
            Check(!Tick(m,.5d,.1d,"map_inspection").Ok&&before==Json.Stringify(m.State),"tick validates physical source");
            Check(Tick(m,.5d,.1d).Ok&&D.F(Snapshot(m),"progress")==0,"partly opened cap cannot gain progress");Move(m,"cap",1d);Move(m,"filter",0d);Check(Tick(m,.5d,.1d).Ok&&D.F(Snapshot(m),"progress")==0,"missing filter cannot gain progress");Move(m,"filter",1d);
            int notifications=0;m.Changed+=()=>notifications++;string autosave=Json.Stringify(C.M(m.State,"modernization"));story=Story(m);
            Check(Tick(m,.26d,.1d).Ok&&Tick(m,.81d,.1d).Ok&&Tick(m,1d,.1d).Ok&&D.F(Snapshot(m),"progress")==0,"under and over tilt do not pour or lose resources");
            Check(Tick(m,.27d,.1d).Ok&&Math.Abs(D.F(Snapshot(m),"progress")-.025d)<.000001&&D.F(Snapshot(m),"tilt")==0,"tick uses actual physical tilt while saved commit is upright");
            Check(Tick(m,.80d,.1d).Ok&&Math.Abs(D.F(Snapshot(m),"progress")-.05d)<.000001,"both pour window boundaries are inclusive");
            Check(notifications==0&&autosave==Json.Stringify(C.M(m.State,"modernization"))&&story==Story(m),"per-frame ticks never notify autosave tick world or alter economics");
            Check(Tick(m,.5d,0d).Ok&&Math.Abs(D.F(Snapshot(m),"progress")-.05d)<.000001,"zero dt produces no progress");
            string save=Path.Combine(directories[directories.Count-1],"partial.json");Check(Move(m,"tilt",.47d).Ok&&m.SaveGame(save),"input commit persists partial tilt and pouring progress");var loaded=Fresh();Check(loaded.LoadGame(save)&&Json.Stringify(Snapshot(loaded))==Json.Stringify(Snapshot(m)),"partial transfer survives save reload");
            for(int i=0;i<50;i++)Tick(m,.5d,.1d);Check(D.F(Snapshot(m),"progress")==1&&!D.B(Snapshot(m),"ready")&&!D.B(Snapshot(m),"done"),"full pour is capped at one and still requires upright sealed can");
            before=Json.Stringify(m.State);Check(!m.Perform("day_job",C.Obj("id","test_fuel")).Ok&&before==Json.Stringify(m.State),"original reward cannot bypass safe return and cap");
            Check(Move(m,"tilt",0d).Ok&&!D.B(Snapshot(m),"ready")&&Move(m,"cap",0d).Ok&&D.B(Snapshot(m),"ready")&&D.F(Snapshot(m),"filter")==1,"ready requires full pour upright tilt and closed cap while filter may remain installed");
            double energy=m.Energy;int minute=D.I(m.State,"minute");double materials=D.F(C.M(m.State,"resources"),"materials");Check(m.Perform("day_job",C.Obj("id","test_fuel")).Ok&&D.B(Snapshot(m),"done")&&D.B(Flags(m),"test_fuel_completed")&&D.I(m.State,"minute")==minute+30&&m.Energy==energy-3&&D.F(C.M(m.State,"resources"),"materials")==materials-1,"only outer original job commits original time energy cost authored effects and completion");
            var original=Fresh();Check(original.Perform("day_job",C.Obj("id","test_fuel")).Ok&&Json.Stringify(C.M(original.State,"resources"))==Json.Stringify(C.M(m.State,"resources")),"physical completion yields exactly the original authored rewards and resource consumption");
            save=Path.Combine(directories[directories.Count-2],"done.json");Check(m.SaveGame(save),"completed transfer can be saved");loaded=Fresh();Check(loaded.LoadGame(save)&&D.B(Snapshot(loaded),"done")&&!loaded.Perform("day_job",C.Obj("id","test_fuel")).Ok,"completion and original duplicate reward guard survive reload");
            before=Json.Stringify(m.State);Check(!m.Perform("day_job",C.Obj("id","test_fuel")).Ok&&before==Json.Stringify(m.State),"original authored completion prevents farming duplicate fuel reward");
            Check(Enable(m,"other_fuel").Ok&&D.S(Snapshot(m),"job")=="other_fuel"&&!D.B(Snapshot(m),"done")&&D.F(Snapshot(m),"progress")==0,"selecting another available fuel job resets physical session");
            m.State["day"]=3;Check(!Enable(m,"test_fuel").Ok&&Enable(m,"next_fuel").Ok&&D.S(Snapshot(m),"job")=="next_fuel","job selection respects authored current-day availability");
            var legacy=Fresh();Check(legacy.Perform("day_job",C.Obj("id","test_fuel")).Ok&&!D.B(Snapshot(legacy),"enabled"),"legacy save keeps original direct fuel job");
            m=Fresh();Enable(m);Check(m.Perform("day_job",C.Obj("id","test_food")).Ok&&!D.B(Snapshot(m),"done"),"physical transfer does not gate or mark unrelated authored chores");
            m=Fresh();Fill(m);Move(m,"cap",0d);C.M(m.State,"resources")["materials"]=0d;before=Json.Stringify(m.State);Check(!m.Perform("day_job",C.Obj("id","test_fuel")).Ok&&before==Json.Stringify(m.State)&&!D.B(Snapshot(m),"done"),"physical readiness cannot override original resource cost");
            m=Fresh();Flags(m)["cycle_phase"]="morning";m.State["minute"]=600;Check(Fill(m)&&Move(m,"cap",0d).Ok&&D.B(Snapshot(m),"ready"),"preparation is available in morning");before=Json.Stringify(m.State);Check(!m.Perform("day_job",C.Obj("id","test_fuel")).Ok&&before==Json.Stringify(m.State)&&!D.B(Snapshot(m),"done"),"original evening restriction remains authoritative");
            m=Fresh();Enable(m);Flags(m)["cycle_phase"]="night";Flags(m)["cycle_rain_forecast"]=true;Flags(m)["energy"]=0d;m.State["minute"]=1200;story=Story(m);Check(Move(m,"cap",1d).Ok&&Move(m,"filter",1d).Ok&&Tick(m,.5d,.1d).Ok&&Move(m,"tilt",.5d).Ok&&story==Story(m),"night gestures and ticks remain free without triggering rain or dialogue updates");
            foreach(string gate in new[]{"pending","ending","mainline"})
            {m=Fresh();Enable(m);if(gate=="pending")m.State["pending_event"]=C.Obj("id","blocked");if(gate=="ending")m.State["ending"]="death";if(gate=="mainline"){Flags(m)["mainline_enabled"]=true;Flags(m)["mainline_operation_active"]=true;}before=Json.Stringify(m.State);Check(!Enable(m).Ok&&!Move(m,"cap",1d).Ok&&!Tick(m,.5d,.1d).Ok&&before==Json.Stringify(m.State),gate+" existing global guards protect all physical transfer actions");}
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{foreach(string directory in directories)if(Directory.Exists(directory))Directory.Delete(directory,true);}
        Console.WriteLine("FuelTransfer: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
