using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class RecordPlayerTests
{
    static int checks,failures;
    static readonly List<string> directories=new List<string>();
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Flags(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snapshot(GameModel m)
    {var method=m.GetType().GetMethod("RecordPlayerSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh()
    {
        var content=D.Clone(GameContent.Load("Assets/StreamingAssets"));content["events"]=new List<object>();content["horror"]=C.Obj("enabled",false);content["pacing"]=C.Obj("enabled",false);
        content["campaign"]=C.Obj("chapters",new List<object>(),"rules",C.Obj(),"daily_work",new List<object>(),"finale",C.Obj());
        string directory=Path.Combine(Path.GetTempPath(),"record-player-"+Guid.NewGuid().ToString("N"));directories.Add(directory);
        var m=new GameModel(content,directory);m.NewGame();m.State["day"]=2;m.State["minute"]=1000;return m;
    }
    static ActionResult Move(GameModel m,string part,object value,string source="record_player")=>m.Perform("record_player_move",C.Obj("source",source,"part",part,"value",value));
    static bool Enable(GameModel m)=>m.Perform("record_player_enable").Ok;
    static bool Prepare(GameModel m)=>Enable(m)&&Move(m,"disc",1d).Ok&&Move(m,"power",1d).Ok&&Move(m,"arm",1d).Ok&&Move(m,"needle",1d).Ok;
    static string Story(GameModel m)
    {var state=D.Clone(m.State);var flags=C.M(state,"flags");foreach(string key in flags.Keys.Where(k=>k.StartsWith("record_player_",StringComparison.Ordinal)).ToArray())flags.Remove(key);C.M(state,"modernization").Remove("next_auto_slot");return Json.Stringify(state);}
    static void Rejected(GameModel m,string part,object value,string label,string source="record_player")
    {string before=Json.Stringify(m.State);Check(!Move(m,part,value,source).Ok&&before==Json.Stringify(m.State),label);}
    public static int Main()
    {
        try
        {
            var m=Fresh();string before=Json.Stringify(m.State);Snapshot(m);Check(before==Json.Stringify(m.State)&&!D.B(Snapshot(m),"enabled"),"snapshot does not opt legacy save into physical flow");
            Check(Enable(m)&&D.B(Snapshot(m),"enabled")&&D.I(Snapshot(m),"version")==1,"physical player explicitly enables version one");
            Check(D.F(Snapshot(m),"disc")==0&&D.F(Snapshot(m),"power")==0&&D.F(Snapshot(m),"arm")==0&&D.F(Snapshot(m),"needle")==0&&D.F(Snapshot(m),"volume")>.001,"player starts empty and safe with audible volume");
            string story=Story(m);Check(Move(m,"volume",.36d).Ok&&Move(m,"arm",.4d).Ok&&Move(m,"power",.4d).Ok&&Story(m)==story,"physical moves do not alter resources time sanity log or story");
            before=Json.Stringify(m.State);Check(Enable(m)&&before==Json.Stringify(m.State),"reenabling is idempotent and retains partial hardware");
            Rejected(m,"disc",1d,"disc cannot be installed with nonparked arm and powered switch");
            Check(Move(m,"power",0d).Ok&&Move(m,"arm",0d).Ok&&Move(m,"disc",1d).Ok,"parked powered-off player accepts disc");
            Rejected(m,"disc",.5d,"disc commits only installed or removed endpoints");
            Rejected(m,"needle",.4d,"needle cannot lower without player power and record alignment");
            Check(Move(m,"power",1d).Ok&&Move(m,"arm",.4d).Ok,"arm can move continuously with lifted needle");
            Rejected(m,"needle",1d,"needle cannot lower until arm aligns with record");
            Check(Move(m,"arm",1d).Ok&&Move(m,"needle",.5d).Ok,"needle position saves continuously over powered record");
            Rejected(m,"arm",.3d,"raised arm cannot sweep with needle down");
            Rejected(m,"disc",0d,"disc cannot be removed while playing hardware is engaged");
            Check(Move(m,"needle",1d).Ok&&D.B(Snapshot(m),"ready")&&!D.B(Snapshot(m),"playing")&&!D.B(Snapshot(m),"charged"),"prepared hardware awaits existing music action");
            m=Fresh();Enable(m);foreach(object value in new object[]{-1d,1.1d,double.NaN,double.PositiveInfinity,double.NegativeInfinity,".5",true,null})Rejected(m,"volume",value,"invalid numeric input is atomic: "+(value??"null"));
            Rejected(m,"volume",.5d,"source cannot spoof another physical object","map_inspection");Rejected(m,"unknown",.5d,"unknown part does not mutate state");
            Check(Move(m,"power",1d).Ok&&Move(m,"arm",1d).Ok,"empty player allows safe arm positioning and power switch");Rejected(m,"needle",1d,"needle cannot lower onto an empty platter");
            m=Fresh();Enable(m);Check(Move(m,"arm",.05d).Ok&&Move(m,"needle",.05d).Ok&&Move(m,"power",.05d).Ok&&Move(m,"disc",1d).Ok,"safe parked upper threshold permits disc installation");
            Check(Move(m,"power",.94d).Ok&&Move(m,"arm",.94d).Ok,"continuous controls preserve values below ready threshold");Rejected(m,"needle",.1d,"needle protection remains until power and arm reach open threshold");
            var disabled=Fresh();Rejected(disabled,"disc",1d,"move before enabling does not materialize player");
            m=Fresh();Enable(m);before=Json.Stringify(m.State);Check(!m.Perform("music").Ok&&before==Json.Stringify(m.State),"enabled flow rejects direct music bypass without costs");
            m=Fresh();Check(Prepare(m),"physical sequence prepares disc");double sanity=D.F(m.State,"sanity"),energy=m.Energy;int minute=D.I(m.State,"minute");int notes=C.L(m.State,"log").Count;
            Check(m.Perform("music").Ok&&D.F(m.State,"sanity")==sanity+6&&D.I(m.State,"minute")==minute+20&&m.Energy==energy&&C.L(m.State,"log").Count==notes+1,"existing music applies original six sanity twenty minutes and journal once");
            Check(D.B(Snapshot(m),"charged")&&D.B(Snapshot(m),"playing"),"successful original music marks installed-disc session charged and playing");
            before=Json.Stringify(m.State);Check(!m.Perform("music").Ok&&before==Json.Stringify(m.State),"repeated music cannot farm original benefit or costs");
            story=Story(m);Check(Move(m,"volume",0d).Ok&&!D.B(Snapshot(m),"playing")&&!D.B(Snapshot(m),"ready")&&D.B(Snapshot(m),"charged")&&Move(m,"volume",.36d).Ok&&D.B(Snapshot(m),"playing")&&Story(m)==story,"volume silence and audible resume preserve billed session without costs");
            story=Story(m);Check(Move(m,"power",.3d).Ok&&!D.B(Snapshot(m),"playing")&&Move(m,"power",1d).Ok&&D.B(Snapshot(m),"playing")&&Story(m)==story,"same-disc power stop and resume is free");
            Check(Move(m,"needle",0d).Ok&&!D.B(Snapshot(m),"playing")&&Move(m,"needle",1d).Ok&&D.B(Snapshot(m),"playing")&&Story(m)==story,"same-disc needle stop and resume is free");
            Flags(m)["tutorial_active"]=true;Flags(m)["generator_started"]=false;before=Json.Stringify(m.State);
            Check(!D.B(Snapshot(m),"has_power")&&!D.B(Snapshot(m),"playing")&&D.B(Snapshot(m),"charged")&&before==Json.Stringify(m.State),"house power loss stops audible playback without clearing billed session or snapshot mutation");
            Flags(m)["generator_started"]=true;before=Json.Stringify(m.State);Check(D.B(Snapshot(m),"playing")&&before==Json.Stringify(m.State),"house power return automatically resumes charged prepared hardware without farming");Flags(m)["generator_started"]=false;
            Check(Move(m,"needle",0d).Ok,"needle can lift after power failure");Rejected(m,"needle",1d,"needle cannot lower without house power");
            Flags(m)["generator_started"]=true;Check(Move(m,"needle",1d).Ok&&D.B(Snapshot(m),"playing"),"returned house power permits already charged playback without original action");
            Check(Move(m,"needle",0d).Ok&&Move(m,"arm",0d).Ok&&Move(m,"power",0d).Ok&&Move(m,"disc",0d).Ok&&!D.B(Snapshot(m),"charged")&&!D.B(Snapshot(m),"playing"),"safe physical removal clears installed-disc charge");
            Check(Move(m,"disc",1d).Ok&&Move(m,"power",1d).Ok&&Move(m,"arm",1d).Ok&&Move(m,"needle",1d).Ok&&m.Perform("music").Ok,"newly installed session can invoke one new original music action");
            m=Fresh();Enable(m);Move(m,"disc",1d);Move(m,"volume",.27d);Move(m,"arm",.45d);Move(m,"power",.7d);
            string save=Path.Combine(directories[directories.Count-1],"partial.json");Check(m.SaveGame(save),"partial hardware is serializable");var loaded=Fresh();Check(loaded.LoadGame(save)&&Json.Stringify(Snapshot(loaded))==Json.Stringify(Snapshot(m)),"save reload preserves partial arm power volume and installed disc");
            Move(m,"power",1d);Move(m,"arm",1d);Move(m,"needle",.43d);save=Path.Combine(directories[directories.Count-2],"needle.json");Check(m.SaveGame(save),"partial needle movement is serializable");loaded=Fresh();Check(loaded.LoadGame(save)&&D.F(Snapshot(loaded),"needle")==.43d&&!D.B(Snapshot(loaded),"playing"),"reload retains partial lifted needle without granting music effect");
            m=Fresh();Prepare(m);m.Perform("music");save=Path.Combine(directories[directories.Count-1],"charged.json");m.SaveGame(save);loaded=Fresh();Check(loaded.LoadGame(save)&&D.B(Snapshot(loaded),"playing")&&D.B(Snapshot(loaded),"charged")&&!loaded.Perform("music").Ok,"reload keeps charged session and prevents duplicate original benefit");
            var legacy=Fresh();minute=D.I(legacy.State,"minute");sanity=D.F(legacy.State,"sanity");Check(legacy.Perform("music").Ok&&D.I(legacy.State,"minute")==minute+20&&D.F(legacy.State,"sanity")==sanity+6&&!D.B(Snapshot(legacy),"enabled"),"legacy saves retain original direct music action");
            foreach(string gate in new[]{"pending","ending","mainline"})
            {
                m=Fresh();Enable(m);if(gate=="pending")m.State["pending_event"]=C.Obj("id","blocked");if(gate=="ending")m.State["ending"]="death";if(gate=="mainline"){Flags(m)["mainline_enabled"]=true;Flags(m)["mainline_operation_active"]=true;}
                before=Json.Stringify(m.State);Check(!Enable(m)&&!Move(m,"volume",.2d).Ok&&!m.Perform("music").Ok&&before==Json.Stringify(m.State),gate+" existing global gate precedes physical player");
            }
            m=Fresh();TimeCycleSystem.Begin(m.State,m.Content);Flags(m)["cycle_phase"]="night";Flags(m)["cycle_rain_forecast"]=true;Flags(m)["energy"]=0d;m.State["minute"]=1200;story=Story(m);
            Check(Prepare(m)&&Move(m,"volume",.3d).Ok&&story==Story(m),"all physical preparation stays free and does not tick night rain at zero energy");
            Flags(m)["cycle_phase"]="evening";m.State["minute"]=1190;before=Json.Stringify(m.State);Check(!m.Perform("music").Ok&&before==Json.Stringify(m.State)&&!D.B(Snapshot(m),"charged"),"prepared player respects existing insufficient-phase-time gate");
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{foreach(string path in directories)if(Directory.Exists(path))Directory.Delete(path,true);}
        Console.WriteLine("RecordPlayer: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
