using System;
using System.Collections.Generic;
using AfterTheKnock;
public static class NeighborOnboardingRegressionTests
{
    static int checks,failures;
    static void Check(bool condition,string message){checks++;if(!condition){failures++;Console.WriteLine("FAIL: "+message);}}
    public static int Main()
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/neighbor-onboarding");m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true));
        var f=C.M(m.State,"flags");f["opening_prologue_finished"]=true;f["opening_vera"]=true;f["opening_water_checked"]=true;f["opening_fuel_checked"]=true;f["generator_started"]=true;f["opening_arrival_reported"]=true;f["opening_radio"]=true;f["opening_sky"]=true;f["opening_neighbor_seen"]=true;
        m.State["day"]=1;m.State["minute"]=900;
        string before=Json.Stringify(m.State);var early=m.Perform("interaction_begin",C.Obj("kind","neighbor_signal"));
        Check(!early.Ok,"day one observation cannot open the later response minigame");Check(before==Json.Stringify(m.State),"early lamp interaction is atomic");
        before=Json.Stringify(m.State);var greeting=m.Perform("opening_greet");
        Check(!greeting.Ok&&!D.B(f,"opening_neighbor_greeted"),"early greeting cannot bypass lamp event timing");Check(before==Json.Stringify(m.State),"early greeting does not move time or spend resources");
        f["opening_complete"]=true;m.State["day"]=2;m.State["minute"]=650;
        Check(m.Perform("interaction_begin",C.Obj("kind","neighbor_signal")).Ok,"request on the second day opens physical lamp controls");
        foreach(double seconds in new[]{.65d,.22d,.65d})Check(m.Perform("interaction_input",C.Obj("operation","pulse","seconds",seconds)).Ok,"actual light pulse");
        var snapshot=m.InteractionSnapshot();Check(m.Perform("interaction_finish",C.Obj("session",D.S(snapshot,"id"))).Ok,"real completed pulses answer the real request");
        Check(D.B(C.M(m.State,"exterior"),"neighbor_signaled"),"answer recorded for this request");
        before=Json.Stringify(m.State);Check(!m.Perform("interaction_begin",C.Obj("kind","neighbor_signal")).Ok,"already answered request does not ask for a second pass");Check(before==Json.Stringify(m.State),"reopening completed request has no hidden effects");
        Console.WriteLine("Neighbor onboarding: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
