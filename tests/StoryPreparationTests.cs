using System;
using System.IO;
using AfterTheKnock;
public static class StoryPreparationTests
{
    static int checks,failures;static void Check(bool ok,string name){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+name);}}
    static GameModel New(){var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.Combine(Path.GetTempPath(),"story-preparation-"+Guid.NewGuid().ToString("N")));m.NewGame();MainlineSystem.Begin(m.State,m.Content);var f=C.M(m.State,"flags");f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["mainline_rescue_route_checked"]=true;f["mainline_rescue_evidence_ready"]=true;f["cycle_phase"]="night";C.M(m.State,"mainline_state")["stage"]="rescue_ready";foreach(string id in new[]{"vera","lev","nina","pavel"})C.Npc(m.State,id)["status"]="resident";return m;}
    public static int Main(){var m=New();string original=Json.Stringify(m.State);Check(!m.Perform("story_evolution_rescue_plan",C.Obj("room","storage","plan","water")).Ok&&Json.Stringify(m.State)==original,"optional gear cannot bypass rescue day or appointment");m.State["day"]=13;m.State["minute"]=1200;
        C.M(m.State,"resources")["medicine"]=0d;original=Json.Stringify(m.State);Check(!m.Perform("story_evolution_rescue_plan",C.Obj("room","storage","plan","medicine")).Ok&&Json.Stringify(m.State)==original,"unaffordable optional medicine does not consume time or stock");
        C.M(m.State,"resources")["medicine"]=2d;
        double water=D.F(C.M(m.State,"resources"),"water");Check(m.Perform("story_evolution_rescue_plan",C.Obj("room","storage","plan","water")).Ok&&D.F(C.M(m.State,"resources"),"water")==water-1,"visible additional water is paid once");original=Json.Stringify(m.State);Check(!m.Perform("story_evolution_rescue_plan",C.Obj("room","storage","plan","water")).Ok&&Json.Stringify(m.State)==original,"double choice is atomic");
        string save=Path.Combine(Path.GetTempPath(),"rescue-optional-"+Guid.NewGuid().ToString("N")+".json");Check(m.SaveGame(save),"optional kit can save");var r=New();Check(r.LoadGame(save)&&D.S(C.M(r.State,"flags"),"story_rescue_plan")=="water","optional kit survives loading");
        double fatigue=D.F(C.Npc(r.State,"denis"),"fatigue");StoryEvolutionSystem.AfterMainline(r.State,"rescue_return");Check(D.F(C.Npc(r.State,"denis"),"fatigue")<=Math.Max(0,fatigue-8),"extra water changes actual recovery");
        r.State["day"]=9;r.State["generator"]=40d;C.M(r.State,"mainline_state")["stage"]="recording_dispute";int now=C.Now(r.State);string stock=Json.Stringify(C.M(r.State,"resources"));Check(r.Perform("story_evolution_diagnose",C.Obj("room","basement","answer","load")).Ok&&C.Now(r.State)==now&&Json.Stringify(C.M(r.State,"resources"))==stock,"incorrect diagnostic check consumes no hidden repair costs");Check(!C.M(r.State,"flags").ContainsKey("story_diagnosis_day"),"wrong repair hypothesis records no verified cause");Check(r.Perform("story_evolution_diagnose",C.Obj("room","basement","answer","contact")).Ok&&D.I(C.M(r.State,"flags"),"story_diagnosis_day")==9,"right symptom can be verified");
        Console.WriteLine("Story preparation: "+checks+" checks, "+failures+" failures");return failures==0?0:1;}
}
