using System;
using AfterTheKnock;
public static class SurvivalBalanceRegressionTests
{
    static int checks,failures,serial;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static GameModel Fresh(string ration)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/survival-balance/"+(++serial));m.NewGame();TimeCycleSystem.Begin(m.State,m.Content);
        m.State["ration"]=ration;m.State["minute"]=720;C.M(m.State,"resources")["food"]=20d;C.M(m.State,"resources")["water"]=20d;
        var vera=C.Npc(m.State,"vera");vera["health"]=60d;vera["hunger"]=60d;vera["fatigue"]=40d;C.M(m.State,"player")["health"]=90d;return m;
    }
    static void Meal(GameModel m)=>TaskSystem.Hourly(m.State,false,m.Content);
    static void Rations()
    {
        var full=Fresh("full");var economy=Fresh("economy");Meal(full);Meal(economy);
        Check(D.F(C.M(full.State,"resources"),"food")<D.F(C.M(economy.State,"resources"),"food"),"full ration still costs more food");
        Check(D.F(C.Npc(full.State,"vera"),"health")>D.F(C.Npc(economy.State,"vera"),"health"),"full ration provides better physical recovery");
        Check(D.F(C.Npc(full.State,"vera"),"fatigue")<D.F(C.Npc(economy.State,"vera"),"fatigue"),"full ration provides better fatigue recovery");
        Check(D.F(C.Npc(full.State,"vera"),"hunger")<D.F(C.Npc(economy.State,"vera"),"hunger"),"full ration satisfies hunger better");
        full.State["day"]=economy.State["day"]=2;TimeCycleSystem.Morning(full.State);TimeCycleSystem.Morning(economy.State);
        Check(full.EnergyLimit>economy.EnergyLimit,"a sufficient full meal gives a visible next-morning energy benefit");
    }
    static void ShortageCause()
    {
        foreach(string expected in new[]{"food","water","food_water"})
        {
            var m=Fresh("economy");if(expected.Contains("food"))C.M(m.State,"resources")["food"]=0d;if(expected.Contains("water"))C.M(m.State,"resources")["water"]=0d;
            Meal(m);Check(D.S(C.M(m.State,"flags"),"deprivation_cause")==expected,"meal records actual damaging shortage: "+expected);
            Check(D.F(C.M(m.State,"player"),"health")==70,"shortage still damages the player once");
            C.M(m.State,"resources")["food"]=20d;C.M(m.State,"resources")["water"]=20d;Meal(m);
            Check(D.S(C.M(m.State,"flags"),"deprivation_cause")=="","adequate meal clears the old shortage cause");
        }
    }
    static void IntegratedDeath()
    {
        foreach(string expected in new[]{"food","water","food_water"})
        {
            var m=Fresh("economy");m.State["minute"]=715;C.M(m.State,"player")["health"]=20d;
            if(expected.Contains("food"))C.M(m.State,"resources")["food"]=0d;if(expected.Contains("water"))C.M(m.State,"resources")["water"]=0d;
            Check(m.Perform("wait",C.Obj("minutes",5)).Ok,"clock can reach the damaging meal: "+expected);
            Check(D.S(m.State,"ending_reason")=="deprivation"&&D.S(C.M(m.State,"flags"),"deprivation_cause")==expected,"complete simulation preserves deprivation cause: "+expected);
            string text=D.S(m.State,"ending_text").ToLowerInvariant();Check(expected=="food"?text.StartsWith("голод "):expected=="water"?text.StartsWith("жажда "):text.StartsWith("голод и жажда "),"terminal tick does not overwrite the concrete shortage explanation: "+expected+"; "+text);
        }
    }
    public static int Main()
    {
        try{Rations();ShortageCause();IntegratedDeath();}catch(Exception e){failures++;Console.WriteLine(e);}
        Console.WriteLine("Survival balance regression checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}
