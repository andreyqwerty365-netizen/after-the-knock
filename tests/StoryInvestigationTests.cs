using System;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class StoryInvestigationTests
{
    static int checks,failures;
    static void Check(bool value,string name){checks++;if(!value){failures++;Console.WriteLine("FAIL: "+name);}}
    static GameModel Fixture(){var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.Combine(Path.GetTempPath(),"story-investigation-"+Guid.NewGuid().ToString("N")));m.NewGame();MainlineSystem.Begin(m.State,m.Content);m.State["day"]=11;m.State["minute"]=600;var f=C.M(m.State,"flags");f["opening_complete"]=true;f["opening_prologue_finished"]=true;f["mainline_viktor_folder_found"]=true;f["mainline_recording_heard"]=true;f["mainline_recording_claimed_day"]=9;f["cycle_phase"]="morning";foreach(string id in new[]{"vera","nina","lev"}){C.Npc(m.State,id)["status"]="resident";C.Npc(m.State,id)["location"]="bedroom";}C.M(m.State,"mainline_state")["stage"]="dated_evidence";return m;}
    static bool Act(GameModel m,string op,string doc="",int slot=0,string answer="")=>m.Perform("story_evolution_"+op,C.Obj("stage","dated_evidence","action","compare_dated_evidence","room","radio","document",doc,"slot",slot,"answer",answer)).Ok;
    public static int Main(){
        var m=Fixture();string before=Json.Stringify(m.State);
        Check(!m.Perform("mainline_action",C.Obj("stage","dated_evidence","action","compare_dated_evidence","room","radio")).Ok&&Json.Stringify(m.State)==before,"claim cannot be proven without comparing sources");
        Check(Act(m,"begin"),"investigation begins at the real radio desk");
        int now=C.Now(m.State);string stock=Json.Stringify(C.M(m.State,"resources"));
        foreach(string id in new[]{"reply","order","journal","report"})Check(Act(m,"inspect",id),"read primary fragment: "+id);
        Check(!D.B(C.M(m.State,"flags"),"mainline_recording_lie_proven"),"reading alone does not grant the conclusion");
        Check(Act(m,"place","reply",0),"a mistaken chronology remains editable");
        Check(Act(m,"conclude",answer:"forged"),"wrong hypothesis returns recoverable feedback");
        Check(!D.B(C.M(m.State,"flags"),"story_evidence_verified"),"wrong hypothesis does not manufacture knowledge");
        foreach(var x in new[]{new {Id="journal",Slot=0},new {Id="order",Slot=1},new {Id="report",Slot=2},new {Id="reply",Slot=3}})Check(Act(m,"place",x.Id,x.Slot),"editable sequence: "+x.Id);
        Check(Act(m,"conclude",answer:"old_and_known"),"source date and prior knowledge prove the limited claim");
        Check(Act(m,"conclude",answer:"forged")&&!D.B(C.M(m.State,"flags"),"story_evidence_verified"),"changing to unsupported claim disables commitment");
        Check(Act(m,"conclude",answer:"old_and_known"),"sound argument can be recovered after unsupported claim");
        Check(C.Now(m.State)==now&&Json.Stringify(C.M(m.State,"resources"))==stock,"inspection and errors do not silently consume time or supplies");
        string path=Path.Combine(Path.GetTempPath(),"story-evidence-"+Guid.NewGuid().ToString("N")+".json");Check(m.SaveGame(path),"reasoning progress saves");var r=Fixture();Check(r.LoadGame(path),"reasoning progress reloads");
        Check(D.B(C.M(r.State,"flags"),"story_evidence_verified"),"verified conclusion survives reload");
        var result=r.Perform("mainline_action",C.Obj("stage","dated_evidence","action","compare_dated_evidence","room","radio"));Check(result.Ok,"proof commits the canonical story");
        string committed=Json.Stringify(r.State);Check(r.Perform("mainline_action",C.Obj("stage","dated_evidence","action","compare_dated_evidence","room","radio")).Ok&&Json.Stringify(r.State)==committed,"repeated conclusion cannot pay twice");
        Check(!Act(r,"place","journal",0),"stale desk cannot mutate the next story stage");
        Console.WriteLine("Story investigation: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
