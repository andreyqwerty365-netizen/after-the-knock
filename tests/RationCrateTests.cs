using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class RationCrateTests
{
    static int checks,failures;static readonly List<string> directories=new List<string>();
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Flags(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snapshot(GameModel m)
    {var method=m.GetType().GetMethod("RationCrateSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh()
    {
        var content=D.Clone(GameContent.Load("Assets/StreamingAssets"));content["events"]=new List<object>();content["horror"]=C.Obj("enabled",false);content["pacing"]=C.Obj("enabled",false);
        content["campaign"]=C.Obj("chapters",new List<object>(),"rules",C.Obj(),"daily_work",new List<object>{C.Obj("day",2,"offers",new List<object>{C.Obj("id","test_ration","title","Разобрать аварийный паёк","duration",30,"cost",C.Obj("materials",1d),"reward",C.Obj("food",4d),"flags_set",new List<object>{"test_ration_completed"},"completion","Паёк разобран."),C.Obj("id","other_ration","duration",20,"reward",C.Obj("food",2d),"completion","Другой ящик разобран."),C.Obj("id","test_fuel","duration",30,"reward",C.Obj("fuel",3d),"completion","Топливо собрано.")}),C.Obj("day",3,"offers",new List<object>{C.Obj("id","next_ration","duration",25,"reward",C.Obj("food",3d),"completion","Новый ящик разобран.")})},"finale",C.Obj());
        string directory=Path.Combine(Path.GetTempPath(),"ration-crate-"+Guid.NewGuid().ToString("N"));directories.Add(directory);var m=new GameModel(content,directory);m.NewGame();m.State["day"]=2;m.State["minute"]=1000;m.CampaignStatus();TimeCycleSystem.Begin(m.State,m.Content);return m;
    }
    static ActionResult Enable(GameModel m,string id="test_ration")=>m.Perform("ration_crate_enable",C.Obj("id",id));
    static ActionResult Move(GameModel m,string part,object value,string source="ration_crate")=>m.Perform("ration_crate_move",C.Obj("source",source,"part",part,"value",value));
    static ActionResult Place(GameModel m,object index,string bin,string source="ration_crate")=>m.Perform("ration_crate_place",C.Obj("source",source,"index",index,"bin",bin));
    static bool Open(GameModel m)=>Enable(m).Ok&&Move(m,"latch_left",1d).Ok&&Move(m,"latch_right",1d).Ok&&Move(m,"lid",1d).Ok;
    static bool Sort(GameModel m)=>Open(m)&&Place(m,0,"stock").Ok&&Place(m,1,"stock").Ok&&Place(m,2,"reject").Ok;
    static bool Seal(GameModel m)=>Move(m,"lid",0d).Ok&&Move(m,"latch_left",0d).Ok&&Move(m,"latch_right",0d).Ok;
    static string Story(GameModel m)
    {var s=D.Clone(m.State);var f=C.M(s,"flags");foreach(string key in f.Keys.Where(k=>k.StartsWith("ration_crate_",StringComparison.Ordinal)).ToArray())f.Remove(key);C.M(s,"modernization").Remove("next_auto_slot");return Json.Stringify(s);}
    static void InvalidMove(GameModel m,string part,object value,string label,string source="ration_crate")
    {string before=Json.Stringify(m.State);Check(!Move(m,part,value,source).Ok&&before==Json.Stringify(m.State),label);}
    static void InvalidPlace(GameModel m,object index,string bin,string label,string source="ration_crate")
    {string before=Json.Stringify(m.State);Check(!Place(m,index,bin,source).Ok&&before==Json.Stringify(m.State),label);}
    public static int Main()
    {
        try
        {
            var m=Fresh();string before=Json.Stringify(m.State);Snapshot(m);Check(!D.B(Snapshot(m),"enabled")&&before==Json.Stringify(m.State),"snapshot never opts legacy state in");
            Check(!Enable(m,"missing").Ok&&!Enable(m,"test_fuel").Ok&&before==Json.Stringify(m.State),"enable validates available authored positive food reward");
            InvalidMove(m,"lid",1d,"move before enable is atomic");InvalidPlace(m,0,"stock","place before enable is atomic");string story=Story(m);
            Check(Enable(m).Ok&&D.B(Snapshot(m),"enabled")&&D.S(Snapshot(m),"job")=="test_ration"&&story==Story(m),"explicit opt-in selects food job without story economics");
            Check(D.F(Snapshot(m),"latch_left")==0&&D.F(Snapshot(m),"latch_right")==0&&D.F(Snapshot(m),"lid")==0&&D.S(Snapshot(m),"package_0")==""&&D.S(Snapshot(m),"package_1")==""&&D.S(Snapshot(m),"package_2")==""&&!D.B(Snapshot(m),"ready")&&!D.B(Snapshot(m),"done"),"new crate starts latched with three unsorted packages");
            Check(Snapshot(m).ContainsKey("repeat")&&!D.B(Snapshot(m),"repeat")&&!D.B(Flags(m),"ration_crate_mastered"),"first physical crate explicitly starts without repeat or mastery");
            InvalidMove(m,"lid",.4d,"latched crate blocks lid");Check(Move(m,"latch_left",1d).Ok,"left latch opens");InvalidMove(m,"lid",1d,"remaining right latch still blocks lid");
            Check(Move(m,"latch_right",.94d).Ok,"partial right latch is continuous");InvalidMove(m,"lid",.1d,"both latches must reach full clearance threshold");
            Check(Move(m,"latch_right",1d).Ok&&Move(m,"lid",.45d).Ok,"released latches allow partial lid");InvalidPlace(m,0,"stock","partial lid cannot access contents");
            InvalidMove(m,"latch_left",0d,"left latch cannot close into open lid");InvalidMove(m,"latch_right",.5d,"right latch cannot close into open lid");
            Check(Move(m,"lid",0d).Ok&&Move(m,"latch_left",0d).Ok&&Move(m,"latch_right",0d).Ok&&!D.B(Snapshot(m),"ready"),"unsorted crate may be safely closed and postponed");
            foreach(object value in new object[]{-.1d,1.1d,double.NaN,double.PositiveInfinity,double.NegativeInfinity,".5",true,null})InvalidMove(m,"latch_left",value,"invalid value is atomic: "+(value??"null"));
            InvalidMove(m,"unknown",.5d,"unknown part is rejected");InvalidMove(m,"latch_left",1d,"another physical source is rejected","fuel_transfer");
            Check(Open(m),"crate reopens after postponement");foreach(object index in new object[]{-1,3,.5d,double.NaN,double.PositiveInfinity,"0",true,null})InvalidPlace(m,index,"stock","invalid package index is atomic: "+(index??"null"));
            foreach(int separate in new[]{0,1,2})
            {
                var choice=Fresh();Check(Open(choice),"free-choice crate opens");
                int[] order={2,0,1};foreach(int i in order)Check(Place(choice,i,i==separate?"reject":"stock").Ok,"any package/order can choose destination: "+i+" / "+separate);
                Check(Seal(choice)&&D.B(Snapshot(choice),"ready"),"readiness counts two stock and one separate without fixed indices");
                Check(Open(choice)&&Place(choice,separate,"").Ok&&!D.B(Snapshot(choice),"ready"),"placed package can return to crate to revise choice");
                int replacement=(separate+1)%3;Check(Place(choice,replacement,"reject").Ok&&Place(choice,separate,"stock").Ok&&Seal(choice)&&D.B(Snapshot(choice),"ready"),"destinations can be changed after all three were sorted");
            }
            var capacity=Fresh();Open(capacity);Check(Place(capacity,1,"reject").Ok,"any package may use separate tray");InvalidPlace(capacity,0,"reject","separate tray capacity remains one");Check(Place(capacity,0,"stock").Ok&&Place(capacity,2,"stock").Ok,"stock capacity remains two");InvalidPlace(capacity,1,"stock","full stock tray rejects third package atomically");
            InvalidPlace(m,0,"missing","unknown bin is rejected");InvalidPlace(m,0,null,"missing bin is rejected");InvalidPlace(m,0,"stock","place validates physical source","fuel_transfer");
            story=Story(m);Check(Place(m,0,"stock").Ok&&D.S(Snapshot(m),"package_0")=="stock"&&!D.B(Snapshot(m),"ready")&&story==Story(m),"correct placement fixes first package without any reward or cost");
            before=Json.Stringify(m.State);Check(Place(m,0,"stock").Ok&&before==Json.Stringify(m.State),"correct placement is idempotent");
            before=Json.Stringify(m.State);Check(Enable(m).Ok&&before==Json.Stringify(m.State),"same job enabling preserves sorted contents and controls");
            string save=Path.Combine(directories[directories.Count-1],"partial.json");Check(Move(m,"lid",.6d).Ok&&m.SaveGame(save),"partial lid and sorted package can be saved");var loaded=Fresh();Check(loaded.LoadGame(save)&&Json.Stringify(Snapshot(loaded))==Json.Stringify(Snapshot(m)),"partial crate survives reload without rewards");m=loaded;
            Check(Move(m,"lid",1d).Ok&&Place(m,1,"stock").Ok&&Place(m,2,"reject").Ok&&!D.B(Snapshot(m),"ready"),"three correct packages still require safe full crate closure");
            before=Json.Stringify(m.State);Check(!m.Perform("day_job",C.Obj("id","test_ration")).Ok&&before==Json.Stringify(m.State),"open sorted crate cannot directly claim original job");
            Check(Move(m,"lid",0d).Ok&&!D.B(Snapshot(m),"ready")&&Move(m,"latch_left",0d).Ok&&!D.B(Snapshot(m),"ready")&&Move(m,"latch_right",0d).Ok&&D.B(Snapshot(m),"ready")&&!D.B(Snapshot(m),"done"),"ready requires sorted contents closed lid and both latches");
            int minute=D.I(m.State,"minute");double energy=m.Energy;Check(m.Perform("day_job",C.Obj("id","test_ration")).Ok&&D.B(Snapshot(m),"done")&&D.B(Flags(m),"test_ration_completed")&&D.I(m.State,"minute")==minute+30&&m.Energy==energy-3,"only successful outer original job marks done and applies original time and energy");
            Check(D.B(Flags(m),"ration_crate_mastered")&&!D.B(Snapshot(m),"repeat"),"successful first crate masters future batches without changing current first-batch speed");
            var original=Fresh();Check(original.Perform("day_job",C.Obj("id","test_ration")).Ok&&Json.Stringify(C.M(original.State,"resources"))==Json.Stringify(C.M(m.State,"resources")),"sorting preserves exactly original authored costs rewards and hourly resource consumption");
            before=Json.Stringify(m.State);Check(!m.Perform("day_job",C.Obj("id","test_ration")).Ok&&before==Json.Stringify(m.State),"duplicate job cannot farm food");InvalidMove(m,"latch_left",1d,"completed crate is immutable to moves");InvalidPlace(m,2,"reject","completed crate is immutable even to repeated correct place");
            save=Path.Combine(directories[directories.Count-2],"done.json");Check(m.SaveGame(save),"completed crate saves");loaded=Fresh();Check(loaded.LoadGame(save)&&D.B(Snapshot(loaded),"done")&&!loaded.Perform("day_job",C.Obj("id","test_ration")).Ok,"reload retains done and original duplicate reward protection");
            Check(D.B(Flags(loaded),"ration_crate_mastered")&&!D.B(Snapshot(loaded),"repeat"),"mastery and first-batch repeat choice persist through reload");
            Check(Enable(m,"other_ration").Ok&&D.S(Snapshot(m),"job")=="other_ration"&&!D.B(Snapshot(m),"done")&&D.S(Snapshot(m),"package_0")==""&&D.F(Snapshot(m),"lid")==0,"new available food job resets the physical crate");
            Check(D.B(Snapshot(m),"repeat")&&!D.B(Snapshot(m),"ready")&&D.S(Snapshot(m),"package_0")=="","next food batch is repeat but still requires all manual sorting");
            Check(Move(m,"latch_left",1d).Ok&&Move(m,"latch_right",1d).Ok&&Move(m,"lid",.4d).Ok,"repeat batch retains ordinary physical controls");save=Path.Combine(directories[directories.Count-1],"repeat-partial.json");Check(m.SaveGame(save),"repeat partial batch saves");loaded=Fresh();Check(loaded.LoadGame(save)&&D.B(Snapshot(loaded),"repeat")&&D.S(Snapshot(loaded),"job")=="other_ration"&&D.F(Snapshot(loaded),"lid")==.4d,"repeat speed choice survives partial save and reload");
            before=Json.Stringify(loaded.State);Check(Enable(loaded,"other_ration").Ok&&D.B(Snapshot(loaded),"repeat")&&before==Json.Stringify(loaded.State),"same repeat job enabling cannot reset saved partial batch or speed");
            m.State["day"]=3;Check(!Enable(m,"test_ration").Ok&&Enable(m,"next_ration").Ok,"selection respects current authored day");
            m=Fresh();Enable(m);Check(m.Perform("day_job",C.Obj("id","test_fuel")).Ok&&!D.B(Snapshot(m),"done"),"ration flow never gates unrelated fuel job");
            m=Fresh();Check(m.Perform("day_job",C.Obj("id","test_ration")).Ok&&!D.B(Snapshot(m),"enabled"),"legacy direct food job remains available without opting in");
            m=Fresh();Sort(m);Seal(m);C.M(m.State,"resources")["materials"]=0d;before=Json.Stringify(m.State);Check(!m.Perform("day_job",C.Obj("id","test_ration")).Ok&&before==Json.Stringify(m.State)&&!D.B(Snapshot(m),"done"),"readiness cannot bypass original material costs");
            Check(!D.B(Flags(m),"ration_crate_mastered")&&!D.B(Snapshot(m),"repeat"),"failed original job never masters crate sorting");
            m=Fresh();Flags(m)["cycle_phase"]="morning";m.State["minute"]=600;Check(Sort(m)&&Seal(m)&&D.B(Snapshot(m),"ready"),"physical preparation is allowed in morning");before=Json.Stringify(m.State);Check(!m.Perform("day_job",C.Obj("id","test_ration")).Ok&&before==Json.Stringify(m.State),"original evening restriction is preserved");
            m=Fresh();Enable(m);Flags(m)["cycle_phase"]="night";Flags(m)["cycle_rain_forecast"]=true;Flags(m)["energy"]=0d;m.State["minute"]=1200;story=Story(m);Check(Move(m,"latch_left",1d).Ok&&Move(m,"latch_right",1d).Ok&&Move(m,"lid",1d).Ok&&Place(m,0,"stock").Ok&&Place(m,1,"stock").Ok&&Place(m,2,"reject").Ok&&Seal(m)&&story==Story(m),"night sorting and closure cost nothing and never tick rain or story state");
            foreach(string gate in new[]{"pending","ending","mainline"})
            {m=Fresh();Open(m);if(gate=="pending")m.State["pending_event"]=C.Obj("id","blocked");if(gate=="ending")m.State["ending"]="death";if(gate=="mainline"){Flags(m)["mainline_enabled"]=true;Flags(m)["mainline_operation_active"]=true;}before=Json.Stringify(m.State);Check(!Enable(m).Ok&&!Move(m,"lid",0d).Ok&&!Place(m,0,"stock").Ok&&before==Json.Stringify(m.State),gate+" global guards apply before physical crate handling");}
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{foreach(string directory in directories)if(Directory.Exists(directory))Directory.Delete(directory,true);}
        Console.WriteLine("RationCrate: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
