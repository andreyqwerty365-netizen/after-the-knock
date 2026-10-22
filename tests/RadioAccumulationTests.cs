using System;
using System.IO;
using System.Collections.Generic;
using AfterTheKnock;
public static class RadioAccumulationTests
{
    static int checks,failures;
    static void Check(bool value,string label){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
    static GameModel New(){var content=GameContent.Load("Assets/StreamingAssets");content["events"]=new List<object>();var model=new GameModel(content,Path.Combine(Path.GetTempPath(),"radio-"+Guid.NewGuid().ToString("N")));model.NewGame();model.Perform("tutorial_start");model.Perform("interaction_begin",C.Obj("kind","radio"));return model;}
    static void Tune(GameModel model,double offset=0){model.Perform("interaction_input",C.Obj("operation","tune","value",D.F(model.InteractionSnapshot(),"frequency")+offset));}
    static void Tick(GameModel model,double seconds){model.Perform("interaction_tick",C.Obj("seconds",seconds));}
    static double Progress(GameModel model)=>D.F(model.InteractionSnapshot(),"stability");
    static double Receive(GameModel model,double offset,int steps){for(int i=0;i<steps;i++){Tune(model,offset);Tick(model,.1d);}return Progress(model);}
    static GameModel LoadLegacy(double progress,string status)
    {
        var old=New();var operation=C.M(C.M(C.M(old.State,"interaction_state"),"operations"),"radio");operation.Remove("progress_version");operation["stability"]=progress;operation["status"]=status;operation["tuning"]=0d;
        string path=Path.Combine(Path.GetTempPath(),"legacy-radio-"+Guid.NewGuid().ToString("N")+".json");
        try{Check(old.SaveGame(path),"legacy "+status+" radio save validates");var loaded=New();Check(loaded.LoadGame(path),"legacy "+status+" radio loads through the real save path");return loaded;}
        finally{if(File.Exists(path))File.Delete(path);if(File.Exists(path+".bak"))File.Delete(path+".bak");}
    }
    public static int Main()
    {
        var model=New();Receive(model,0,20);double received=Progress(model);
        Check(received>0&&received<1,"partial report accumulates");
        model.Perform("interaction_input",C.Obj("operation","tune","value",0d));
        Check(Progress(model)==received,"detuning preserves words already received");
        Tick(model,5d);Check(Progress(model)==received,"poor signal pauses without erasing report");
        int autoSlot=D.I(C.M(model.State,"modernization"),"next_auto_slot",1);
        model.Perform("interaction_cancel");Check(model.LoadAutoSlot(autoSlot),"closing radio writes a recoverable automatic save");model.Perform("interaction_begin",C.Obj("kind","radio"));
        Check(Progress(model)==received,"closing and reopening keeps partial report");
        var weak=New();double weakProgress=Receive(weak,.021d,30);
        var strong=New();double strongProgress=Receive(strong,0,30);
        Check(weakProgress>0,"85 to 86 percent signal still contributes");
        Check(strongProgress>weakProgress*1.5,"clearer reception accumulates faster");
        Check(strongProgress<.5d,"report does not rush through in a few seconds");
        var drift=New();double station=D.F(drift.InteractionSnapshot(),"frequency");Tick(drift,1d);
        Check(Math.Abs(D.F(drift.InteractionSnapshot(),"frequency")-station)<.012d,"frequency drifts slowly enough for fine corrections");
        string save=Path.Combine(Path.GetTempPath(),"radio-progress-"+Guid.NewGuid().ToString("N")+".json");
        try{Check(model.SaveGame(save),"partial report can be saved");var loaded=New();Check(loaded.LoadGame(save)&&Progress(loaded)==received,"save reload preserves report exactly");Receive(loaded,0,120);Check(D.S(loaded.InteractionSnapshot(),"status")=="ready","listening resumes towards completion");loaded.Perform("interaction_input",C.Obj("operation","tune","value",0d));Check(Progress(loaded)==1&&D.S(loaded.InteractionSnapshot(),"status")=="ready","completed report stays ready even if reception later drops");}
        finally{if(File.Exists(save))File.Delete(save);if(File.Exists(save+".bak"))File.Delete(save+".bak");}
        var shortFrame=New();var longFrame=New();Tune(shortFrame);Tune(longFrame);for(int i=0;i<50;i++)Tick(shortFrame,.1d);Tick(longFrame,5d);
        Check(Math.Abs(Progress(shortFrame)-Progress(longFrame))<.000001d,"elapsed-time integration gives identical reception across slow frames");
        Check(D.I(New().InteractionSnapshot(),"progress_version")==2,"new radio operations identify normalized cumulative progress");
        var legacy=LoadLegacy(1.25d,"active");Check(Progress(legacy)==.5d&&D.I(legacy.InteractionSnapshot(),"progress_version")==2,"loaded active radio migrates old seconds to normalized progress before any begin");
        Tick(legacy,1d);Check(Progress(legacy)==.5d,"loaded active radio resumes without mistaking legacy seconds for a complete report");
        InteractionSystem.Initialize(legacy.State);InteractionSystem.Initialize(legacy.State);Check(Progress(legacy)==.5d,"migration runs only once even when initialization repeats");
        string migratedPath=Path.Combine(Path.GetTempPath(),"migrated-radio-"+Guid.NewGuid().ToString("N")+".json");
        try{Check(legacy.SaveGame(migratedPath),"migrated report can be saved again");var reloaded=New();Check(reloaded.LoadGame(migratedPath)&&Progress(reloaded)==.5d&&D.I(reloaded.InteractionSnapshot(),"progress_version")==2,"reloading a migrated report never divides progress a second time");}
        finally{if(File.Exists(migratedPath))File.Delete(migratedPath);if(File.Exists(migratedPath+".bak"))File.Delete(migratedPath+".bak");}
        legacy=LoadLegacy(2.5d,"ready");Check(Progress(legacy)==1d&&D.S(legacy.InteractionSnapshot(),"status")=="ready","old ready radio displays exactly 100 percent");
        Tune(legacy);Check(Progress(legacy)==1d&&D.S(legacy.InteractionSnapshot(),"status")=="ready","old ready radio stays complete when its dial moves");
        legacy=LoadLegacy(.25d,"paused");legacy.Perform("interaction_begin",C.Obj("kind","radio"));Check(Progress(legacy)==.1d,"paused legacy radio resumes the same proportion of received report");
        Console.WriteLine("Radio accumulation: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
