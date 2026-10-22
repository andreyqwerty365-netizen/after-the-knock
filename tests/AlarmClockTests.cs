using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class AlarmClockTests
{
    const double Target=2d/3d;
    static int checks,failures;static readonly List<string> directories=new List<string>();
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Flags(GameModel m)=>C.M(m.State,"flags");
    static Dictionary<string,object> Snapshot(GameModel m)
    {var method=m.GetType().GetMethod("AlarmClockSnapshot");return method==null?C.Obj():D.Map(method.Invoke(m,null));}
    static GameModel Fresh(bool cycle=false)
    {
        var content=D.Clone(GameContent.Load("Assets/StreamingAssets"));content["events"]=new List<object>();content["horror"]=C.Obj("enabled",false);content["pacing"]=C.Obj("enabled",false);content["campaign"]=C.Obj("chapters",new List<object>(),"rules",C.Obj(),"daily_work",new List<object>(),"finale",C.Obj());
        string directory=Path.Combine(Path.GetTempPath(),"alarm-clock-"+Guid.NewGuid().ToString("N"));directories.Add(directory);var m=new GameModel(content,directory);m.NewGame();m.State["day"]=2;m.State["minute"]=1000;m.CampaignStatus();if(cycle)TimeCycleSystem.Begin(m.State,m.Content);return m;
    }
    static ActionResult Enable(GameModel m)=>m.Perform("alarm_clock_enable");
    static ActionResult Move(GameModel m,string part,object value,string source="alarm_clock")=>m.Perform("alarm_clock_move",C.Obj("source",source,"part",part,"value",value));
    static ActionResult Tick(GameModel m,object lever,object dt,string source="alarm_clock")=>m.Perform("alarm_clock_tick",C.Obj("source",source,"lever",lever,"dt",dt));
    static ActionResult Dismiss(GameModel m,string source="alarm_clock")=>m.Perform("alarm_clock_dismiss",C.Obj("source",source));
    static bool WindAndSet(GameModel m)=>Enable(m).Ok&&Move(m,"wind",1d).Ok&&Move(m,"setting",Target).Ok;
    static bool Test(GameModel m)
    {if(!WindAndSet(m)||!Move(m,"lever",1d).Ok)return false;for(int i=0;i<9;i++)if(!Tick(m,1d,.1d).Ok)return false;return D.B(Snapshot(m),"tested");}
    static bool Arm(GameModel m)=>Test(m)&&Move(m,"lever",0d).Ok;
    static string Story(GameModel m)
    {var state=D.Clone(m.State);var flags=C.M(state,"flags");foreach(string key in flags.Keys.Where(k=>k.StartsWith("alarm_clock_",StringComparison.Ordinal)).ToArray())flags.Remove(key);C.M(state,"modernization").Remove("next_auto_slot");return Json.Stringify(state);}
    static string SleepEffects(GameModel m)=>Json.Stringify(C.Obj("day",D.I(m.State,"day"),"minute",D.I(m.State,"minute"),"resources",C.M(m.State,"resources"),"player",C.M(m.State,"player"),"generator",D.F(m.State,"generator"),"sanity",D.F(m.State,"sanity"),"energy",m.Energy,"phase",m.Phase(),"slept",D.B(Flags(m),"slept")));
    static void Rejected(GameModel m,string part,object value,string label,string source="alarm_clock")
    {string before=Json.Stringify(m.State);Check(!Move(m,part,value,source).Ok&&before==Json.Stringify(m.State),label);}
    static void RejectedTick(GameModel m,object lever,object dt,string label,string source="alarm_clock")
    {string before=Json.Stringify(m.State);Check(!Tick(m,lever,dt,source).Ok&&before==Json.Stringify(m.State),label);}
    public static int Main()
    {
        try
        {
            var emptyContent=GameContent.Load("Assets/StreamingAssets");var unopened=new GameModel(emptyContent,Path.Combine(Path.GetTempPath(),"alarm-never-written"));Snapshot(unopened);Check(unopened.State.Count==0,"snapshot is safe and read-only before new game");
            var m=Fresh();string before=Json.Stringify(m.State);Snapshot(m);Check(before==Json.Stringify(m.State)&&!D.B(Snapshot(m),"enabled"),"legacy snapshot does not opt into alarm");Rejected(m,"wind",1d,"move before enabling is atomic");RejectedTick(m,1d,.1d,"tick before enabling is atomic");
            Check(Enable(m).Ok&&D.B(Snapshot(m),"enabled")&&D.F(Snapshot(m),"wind")==0&&D.F(Snapshot(m),"setting")==.25d&&D.F(Snapshot(m),"lever")==0&&D.F(Snapshot(m),"progress")==0&&!D.B(Snapshot(m),"tested")&&!D.B(Snapshot(m),"armed")&&!D.B(Snapshot(m),"ringing")&&!D.B(Snapshot(m),"ready"),"explicit opt-in initializes safe unwound alarm");
            Check(D.F(Snapshot(m),"target")==Target&&D.I(Snapshot(m),"target_minute")==480,"alarm explicitly targets eight on twelve-hour face and 08:00 morning");
            string story=Story(m);Check(Move(m,"wind",.4d).Ok&&Move(m,"setting",.5d).Ok&&story==Story(m),"physical adjustments have no time resource energy sanity or story costs");before=Json.Stringify(m.State);Check(Move(m,"wind",.2d).Ok&&before==Json.Stringify(m.State),"backward winding cannot unwind spring or mutate state");
            before=Json.Stringify(m.State);Check(Enable(m).Ok&&before==Json.Stringify(m.State),"reopen preserves partial winding and dial");Rejected(m,"lever",1d,"unprepared spring and time block ringing lever");
            Check(Move(m,"wind",.95d).Ok,"winding threshold is inclusive");Rejected(m,"lever",1d,"wrong dial still blocks ringing");
            Check(Move(m,"setting",Target-.025d).Ok&&D.F(Snapshot(m),"setting")==Target,"lower inclusive snap boundary centers eight exactly");Check(Move(m,"setting",Target+.025d).Ok&&D.F(Snapshot(m),"setting")==Target,"upper inclusive double snap boundary centers eight exactly");
            Check(Move(m,"setting",Target+.0251d).Ok&&D.F(Snapshot(m),"setting")!=Target,"dial outside snap remains freely positioned");Rejected(m,"lever",1d,"dial outside snap cannot ring");
            Check(Move(m,"setting",0d).Ok&&D.F(Snapshot(m),"setting")==0&&Move(m,"setting",1d).Ok&&D.F(Snapshot(m),"setting")==1&&Move(m,"setting",Target).Ok,"entire twelve-hour dial including endpoints remains legal");
            Check(Tick(m,1d,.1d).Ok&&D.F(Snapshot(m),"progress")==0,"actual lever alone cannot fake saved released lever");
            Check(Move(m,"lever",.95d).Ok&&D.B(Snapshot(m),"ringing")&&!D.B(Snapshot(m),"armed"),"manual lever rings at inclusive threshold without arming");Rejected(m,"wind",1d,"cannot wind while release lever is open");Rejected(m,"setting",Target,"cannot touch dial while lever is open");
            int notifications=0;m.Changed+=()=>notifications++;string auto=Json.Stringify(C.M(m.State,"modernization"));story=Story(m);
            Check(Tick(m,.9499d,.1d).Ok&&D.F(Snapshot(m),"progress")==0,"physical lever must reach real release before test accumulates");Check(Tick(m,.95d,.1d).Ok&&Math.Abs(D.F(Snapshot(m),"progress")-.125d)<.000001,"actual lever threshold accumulates test time");Check(Tick(m,1d,0d).Ok&&Math.Abs(D.F(Snapshot(m),"progress")-.125d)<.000001,"zero tick duration never advances test");
            Check(notifications==0&&auto==Json.Stringify(C.M(m.State,"modernization"))&&story==Story(m),"test ticks neither notify autosave nor advance world or dialogues");
            Check(Move(m,"lever",0d).Ok&&!D.B(Snapshot(m),"armed")&&!D.B(Snapshot(m),"ringing")&&Math.Abs(D.F(Snapshot(m),"progress")-.125d)<.000001,"early manual stop pauses progress without arming alarm");
            string save=Path.Combine(directories[directories.Count-1],"partial.json");Check(m.SaveGame(save),"partial spring and interrupted test save");var loaded=Fresh();Check(loaded.LoadGame(save)&&Json.Stringify(Snapshot(loaded))==Json.Stringify(Snapshot(m)),"partial winding setting and test progress survive reload");m=loaded;
            Check(Move(m,"lever",1d).Ok,"manual test can resume after partial reload");for(int i=0;i<9;i++)Tick(m,1d,.1d);Check(D.F(Snapshot(m),"progress")==1&&D.B(Snapshot(m),"tested")&&!D.B(Snapshot(m),"ready"),"test caps at one and still needs lever returned");
            Check(Move(m,"lever",0d).Ok&&D.B(Snapshot(m),"armed")&&D.B(Snapshot(m),"ready")&&!D.B(Snapshot(m),"ringing")&&D.I(Snapshot(m),"due_at")==3360,"returning fully tested lever arms strictly next morning");before=Json.Stringify(m.State);Check(Move(m,"lever",0d).Ok&&D.I(Snapshot(m),"due_at")==3360,"repeating lever stop does not move existing deadline");
            save=Path.Combine(directories[directories.Count-1],"armed.json");Check(m.SaveGame(save),"armed deadline saves");loaded=Fresh();Check(loaded.LoadGame(save)&&D.B(Snapshot(loaded),"armed")&&D.I(Snapshot(loaded),"due_at")==3360&&D.B(Snapshot(loaded),"ready"),"armed alarm reloads without reinitializing deadline");m=loaded;
            m.State["day"]=3;m.State["minute"]=479;before=Json.Stringify(m.State);Check(!D.B(Snapshot(m),"ringing")&&D.B(Snapshot(m),"ready")&&before==Json.Stringify(m.State),"day rollover before deadline is read-only and silent");m.State["minute"]=480;before=Json.Stringify(m.State);Check(D.B(Snapshot(m),"ringing")&&!D.B(Snapshot(m),"ready")&&D.F(Snapshot(m),"lever")==1&&before==Json.Stringify(m.State),"08:00 due rings and releases visual lever without state mutation or event");
            Rejected(m,"wind",1d,"cannot wind during due alarm");Rejected(m,"setting",.2d,"cannot change dial during due alarm");before=Json.Stringify(m.State);Check(!Dismiss(m,"radio").Ok&&before==Json.Stringify(m.State),"due dismiss validates source");story=Story(m);
            Check(Dismiss(m).Ok&&!D.B(Snapshot(m),"ringing")&&!D.B(Snapshot(m),"armed")&&D.I(Snapshot(m),"due_at")==0&&D.F(Snapshot(m),"wind")==0&&D.F(Snapshot(m),"progress")==0&&!D.B(Snapshot(m),"tested")&&story==Story(m),"automatic dismiss consumes alarm spring and stops due signal for free");before=Json.Stringify(m.State);Check(!Dismiss(m).Ok&&before==Json.Stringify(m.State),"repeated dismiss is atomic when not due");
            m=Fresh();Arm(m);m.State["day"]=3;m.State["minute"]=481;Check(Move(m,"lever",0d).Ok&&!D.B(Snapshot(m),"ringing")&&D.F(Snapshot(m),"wind")==0&&!D.B(Snapshot(m),"tested")&&!D.B(Snapshot(m),"armed"),"manual lever stop after deadline consumes same spring as dismiss");
            foreach(int minute in new[]{479,480,481}){m=Fresh();m.State["minute"]=minute;Check(Arm(m)&&D.I(Snapshot(m),"due_at")== (minute<480?1920:3360),"strict next 08:00 deadline for minute "+minute);}
            m=Fresh();Arm(m);double wind=D.F(Snapshot(m),"wind");Check(Move(m,"setting",.3d).Ok&&!D.B(Snapshot(m),"armed")&&!D.B(Snapshot(m),"tested")&&D.F(Snapshot(m),"progress")==0&&D.I(Snapshot(m),"due_at")==0&&D.F(Snapshot(m),"wind")==wind,"changing alarm time clears test and deadline while retaining spring winding");
            m=Fresh();Arm(m);before=Json.Stringify(m.State);Check(Move(m,"setting",Target+.01d).Ok&&D.B(Snapshot(m),"armed")&&D.B(Snapshot(m),"tested")&&D.I(Snapshot(m),"due_at")==3360,"dial motion snapped to same setting never clears valid armed test");
            foreach(object value in new object[]{-.1d,1.1d,double.NaN,double.PositiveInfinity,double.NegativeInfinity,".5",true,null})Rejected(m,"setting",value,"invalid move is atomic: "+(value??"null"));Rejected(m,"other",.5d,"unknown control is atomic");Rejected(m,"wind",1d,"move validates source","radio");
            foreach(object value in new object[]{-.01d,.1001d,double.NaN,double.PositiveInfinity,".1",true,null})RejectedTick(m,1d,value,"invalid tick dt is atomic: "+(value??"null"));foreach(object value in new object[]{-.01d,1.01d,double.NaN,double.NegativeInfinity,"1",true,null})RejectedTick(m,value,.1d,"invalid actual lever is atomic: "+(value??"null"));RejectedTick(m,1d,.1d,"tick validates source","radio");
            before=Json.Stringify(m.State);Check(!m.Perform("alarm_clock_other").Ok&&before==Json.Stringify(m.State),"unknown alarm action cannot mutate state");
            m=Fresh(true);Enable(m);Flags(m)["cycle_phase"]="night";Flags(m)["cycle_rain_forecast"]=true;Flags(m)["energy"]=0d;m.State["minute"]=1200;story=Story(m);Check(Arm(m)&&story==Story(m),"night alarm setup and test are free and never tick rain or storyline");
            foreach(string gate in new[]{"pending","ending","mainline"}){m=Fresh();Arm(m);m.State["day"]=3;m.State["minute"]=480;if(gate=="pending")m.State["pending_event"]=C.Obj("id","blocked");if(gate=="ending")m.State["ending"]="death";if(gate=="mainline"){Flags(m)["mainline_enabled"]=true;Flags(m)["mainline_operation_active"]=true;}before=Json.Stringify(m.State);Check(!Enable(m).Ok&&!Move(m,"lever",0d).Ok&&!Tick(m,1d,.1d).Ok&&!Dismiss(m).Ok&&before==Json.Stringify(m.State),gate+" original guards precede every physical alarm action");}
            var legacy=Fresh();m=Fresh();Enable(m);Check(legacy.Perform("sleep",C.Obj("hours",1)).Ok&&m.Perform("sleep",C.Obj("hours",1)).Ok&&SleepEffects(m)==SleepEffects(legacy),"ordinary sleep remains available with unwound alarm and unchanged original effects");
            legacy=Fresh(true);m=Fresh(true);Flags(legacy)["cycle_phase"]="night";Flags(m)["cycle_phase"]="night";legacy.State["minute"]=1230;m.State["minute"]=1230;Arm(m);Check(legacy.Perform("sleep_until",C.Obj("target","morning")).Ok&&m.Perform("sleep_until",C.Obj("target","morning")).Ok&&SleepEffects(m)==SleepEffects(legacy)&&D.B(Snapshot(m),"ringing"),"original morning sleep has same effects and only due snapshot differs");
        }
        catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        finally{foreach(string directory in directories)if(Directory.Exists(directory))Directory.Delete(directory,true);}
        Console.WriteLine("AlarmClock: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
