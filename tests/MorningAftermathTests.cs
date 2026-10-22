using System;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;
public static class MorningAftermathTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    public static int Main()
    {
        var content=GameContent.Load("Assets/StreamingAssets");
        foreach(string decision in new[]{"admit","refuse","help","isolate"})
        {
            var model=new GameModel(content,"tests/artifacts/morning-"+Guid.NewGuid().ToString("N"));model.NewGame();var state=model.State;
            C.M(C.M(state,"campaign_state"),"outcomes")["lev"]=decision;state["day"]=2;state["minute"]=419;
            MorningAftermathSystem.Tick(state);Check(!D.B(C.M(state,"flags"),"first_morning_observed"),"night does not reveal morning: "+decision);
            state["minute"]=480;string stock=Json.Stringify(C.M(state,"resources"));int now=C.Now(state);MorningAftermathSystem.Tick(state);
            Check(C.Now(state)==now&&Json.Stringify(C.M(state,"resources"))==stock,"observation is free: "+decision);
            Check(C.L(state,"journal").Select(D.Map).Count(e=>D.S(e,"id")=="first_morning_after_lev")==1&&D.S(C.M(C.M(state,"modernization"),"world_changes"),"first_visitor_decision")==decision,"saved scene and journal agree: "+decision);
            string once=Json.Stringify(state);MorningAftermathSystem.Tick(state);Check(Json.Stringify(state)==once,"repeated frame does not repeat observation: "+decision);
            state=D.Map(Json.Parse(once));MorningAftermathSystem.Tick(state);Check(Json.Stringify(state)==once,"load does not repeat observation: "+decision);
        }
        var oldModel=new GameModel(content,"tests/artifacts/morning-old-"+Guid.NewGuid().ToString("N"));oldModel.NewGame();oldModel.State["day"]=7;C.M(C.M(oldModel.State,"campaign_state"),"outcomes")["lev"]="refuse";
        var old=C.Obj("schema",1,"state",D.Clone(oldModel.State));SaveStore.UpgradeModernization(old,content);var restored=C.M(old,"state");string before=Json.Stringify(restored);MorningAftermathSystem.Tick(restored);
        Check(Json.Stringify(restored)==before,"schema1 migration does not replay a historical morning");
        Console.WriteLine("Morning aftermath: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
