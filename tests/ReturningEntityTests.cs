using System;
using System.Collections.Generic;
using System.IO;
using AfterTheKnock;
public static class ReturningEntityTests
{
    static int checks,failures;
    static readonly string RunDirectory=Path.Combine(".runtime","test-temp","returning-entity",Guid.NewGuid().ToString("N"));
    static void Check(bool ok,string message){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+message);}}
    static GameModel Fresh()
    {
        var content=GameContent.Load("Assets/StreamingAssets");content["horror"]=C.Obj("enabled",false);content["events"]=new List<object>();
        var model=new GameModel(content,Path.Combine(RunDirectory,Guid.NewGuid().ToString("N")));model.NewGame();model.State["day"]=5;model.State["minute"]=480;
        var copy=D.Clone(C.Npc(model.State,"lev"));copy["id"]="copy_lev_return";copy["entity_id"]="copy_lev_return";copy["character_id"]="lev";copy["origin"]="copy";copy["status"]="resident";copy["location"]="bedroom";copy["health"]=100d;copy["fatigue"]=0d;C.M(model.State,"entities")["copy_lev_return"]=copy;return model;
    }
    public static int Main()
    {
        try
        {
            var model=Fresh();string original=Json.Stringify(C.Npc(model.State,"lev"));
            Check(model.Perform("expedition_prepare",C.Obj("npc","copy_lev_return","password","Синяя чашка","detail","cup")).Ok,"copy can prepare the same expedition command through entity ID");
            Check(model.ExpeditionPreparation("copy_lev_return").Count>0&&model.ExpeditionPreparation("lev").Count==0,"password belongs only to the departing entity");
            Check(model.Perform("expedition",C.Obj("npc","copy_lev_return")).Ok,"copy can begin an actual expedition");
            string path=Path.Combine(RunDirectory,"away.json");Check(model.SaveGame(path),"away copy with actual task can save");var loaded=Fresh();Check(loaded.LoadGame(path),"away copy and preparation reload");
            // Direct task completion isolates returning identity from unrelated authored timed crises.
            var task=D.Map(C.L(model.State,"tasks")[0]);task["prepared_return"]=true;task["return_preparation"]=C.Obj("password","Синяя чашка","detail","cup","detail_answer","У синей чашки у ручки трещина.","prepared_at",C.Now(model.State),"used",false,"in_use",true);task["complication"]=true;
            C.M(C.M(model.State,"modernization"),"preparations")["copy_lev_return"]=D.Clone(C.M(task,"return_preparation"));int finish=D.I(task,"finish_at");model.State["day"]=finish/1440+1;model.State["minute"]=finish%1440;
            TaskSystem.Finish(model.State,model.Content);ReturningSystem.Tick(model.State,model.Content);
            Check(D.S(model.ReturningEncounter(),"entity_id")=="copy_lev_return"&&D.S(model.ReturningEncounter(),"character_id")=="lev","existing copy returns as itself with the original appearance ID");
            Check(C.M(model.State,"entities").Count==1&&Json.Stringify(C.Npc(model.State,"lev"))==original,"copy expedition never creates a replacement record or overwrites genuine Lev");
            Check(model.SaveGame(path)&&loaded.LoadGame(path),"waiting copy-return encounter saves and reloads");
            Check(loaded.Perform("return_question",C.Obj("question","password")).Ok&&loaded.Perform("return_admit").Ok,"returning copy can be questioned and admitted independently");
            Check(D.S(loaded.EntitySnapshot("copy_lev_return"),"status")=="resident"&&Json.Stringify(C.Npc(loaded.State,"lev"))==original,"admitting the returning copy does not move or mutate the genuine person");
            Check(!loaded.EntitySnapshot("copy_lev_return").ContainsKey("origin")&&!loaded.ReturningEncounter().ContainsKey("origin"),"public command snapshots keep private origin hidden");
        }
        catch(Exception error){failures++;Console.WriteLine("FAIL exception: "+error);}
        Console.WriteLine("Returning entity checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}
