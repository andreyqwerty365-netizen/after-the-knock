using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AfterTheKnock;

public static class ModernizationTests
{
    static int checks, failures;
    static string root = "tests/artifacts/modernization";
    static void Check(bool condition, string message) { checks++; if(!condition){ failures++; Console.WriteLine("FAIL: "+message); } }
    static object Call(GameModel model,string method,params object[] args)
    {
        var info=typeof(GameModel).GetMethods().FirstOrDefault(m=>m.Name==method&&m.GetParameters().Length==args.Length);
        return info==null?null:info.Invoke(model,args);
    }
    static GameModel Fresh(bool campaign=false)
    {
        var content=campaign?GameContent.Load("Assets/StreamingAssets"):D.Map(Json.Parse(File.ReadAllText("Assets/StreamingAssets/content.json")));
        content["events"]=new List<object>();content["horror"]=C.Obj("enabled",false);
        var model=new GameModel(content,Path.Combine(root,Guid.NewGuid().ToString("N"))); model.NewGame();return model;
    }
    static void FinishExpedition(GameModel model)
    {
        foreach(var task in C.L(model.State,"tasks").Select(D.Map)){task["complication"]=true;task["finish_at"]=C.Now(model.State)+2;task["midpoint"]=C.Now(model.State);}
        model.Perform("wait",C.Obj("minutes",3));
    }
    static Dictionary<string,object> Encounter(GameModel model)=>D.Map(Call(model,"ReturningEncounter"));
    static void SchemaMigration()
    {
        var model=Fresh();C.Npc(model.State,"vera")["trust"]=37d;
        string path=Path.Combine(root,"schema.save.json");Check(model.SaveGame(path),"new save written");
        var envelope=SaveStore.Read(path);Check(D.I(envelope,"schema")==2,"new saves use schema 2");
        var state=C.M(envelope,"state");envelope["schema"]=1;state.Remove("modernization");state.Remove("entities");state.Remove("interaction_state");
        foreach(var npc in C.M(state,"npcs").Values.Select(D.Map)){npc.Remove("entity_id");npc.Remove("character_id");}
        File.WriteAllText(path,Json.Stringify(envelope));var restored=Fresh();Check(restored.LoadGame(path),"schema1 save migrates");
        Check(D.F(C.Npc(restored.State,"vera"),"trust")==37&&D.S(C.Npc(restored.State,"vera"),"entity_id")=="vera","migration keeps runtime progress and assigns stable entity identity");
        Check(C.M(restored.State,"entities").Count==0&&C.M(restored.State,"modernization").Count>0,"legacy migration never creates retroactive copies or encounters");
        restored.SaveGame(path);var modern=SaveStore.Read(path);C.M(C.M(modern,"state"),"modernization")["variants"]=C.Obj("return",new List<object>());File.WriteAllText(path,Json.Stringify(modern));File.WriteAllText(path+".bak",Json.Stringify(modern));string before=Json.Stringify(restored.State);
        Check(!restored.LoadGame(path)&&Json.Stringify(restored.State)==before,"malformed modern state without a valid backup is rejected atomically");
    }
    static void ReturnTutorial()
    {
        var model=Fresh();string before=Json.Stringify(model.State);
        Check(!model.Perform("expedition_prepare",C.Obj("npc","missing","password","Стекло","detail","cup")).Ok&&Json.Stringify(model.State)==before,"preparation rejects unknown resident atomically");
        Check(model.Perform("expedition_prepare",C.Obj("npc","vera","password","Стекло","detail","cup")).Ok,"password and home detail can be agreed before expedition");
        Check(model.Perform("expedition",C.Obj("npc","vera")).Ok,"prepared Vera leaves");FinishExpedition(model);
        var encounter=Encounter(model);Check(D.S(encounter,"character_id")=="vera"&&D.S(C.Npc(model.State,"vera"),"status")=="outside","prepared return stops at locked door");
        string json=Json.Stringify(encounter);Check(!json.Contains("is_double")&&!json.Contains("origin")&&!json.Contains("variant")&&!json.Contains("Стекло"),"encounter snapshot does not reveal identity or password before question");
        Check(model.Perform("return_question",C.Obj("question","password")).Ok&&D.S(Encounter(model),"last_answer").Contains("Стекло"),"returnee answers agreed password");
        int now=C.Now(model.State);before=Json.Stringify(model.State);Check(!model.Perform("return_question",C.Obj("question","password")).Ok&&C.Now(model.State)==now&&Json.Stringify(model.State)==before,"repeat question costs no time");
        string path=Path.Combine(root,"return.save.json");Check(model.SaveGame(path)&&Fresh().LoadGame(path),"return encounter and questions save and load");
        Check(model.Perform("return_admit").Ok&&D.S(C.Npc(model.State,"vera"),"status")=="resident"&&D.B(C.M(model.State,"flags"),"return_tutorial_complete"),"normal Vera return completes tutorial");
        now=C.Now(model.State);double food=D.F(C.M(model.State,"resources"),"food");Check(!model.Perform("return_admit").Ok&&C.Now(model.State)==now&&D.F(C.M(model.State,"resources"),"food")==food,"return rewards cannot be claimed twice");
    }
    static void CopiesRemainIndependent()
    {
        var model=Fresh();model.State["day"]=6;C.M(model.State,"flags")["return_tutorial_complete"]=true;
        var modernization=C.M(model.State,"modernization");if(modernization.Count>0)C.M(modernization,"variants")["return"]="borrowed_voice";
        Check(model.Perform("expedition_prepare",C.Obj("npc","vera","password","Фонарь","detail","cloth")).Ok,"later expedition prepares");model.Perform("expedition",C.Obj("npc","vera"));FinishExpedition(model);
        var encounter=Encounter(model);string entityId=D.S(encounter,"entity_id");Check(entityId!=""&&entityId!="vera","later return can use separate copy entity");
        Check(model.Perform("return_admit").Ok,"copy can be admitted without identity reveal");Check(D.S(C.Npc(model.State,"vera"),"status")=="outside","admitting copy never overwrites genuine resident");
        Check(C.M(model.State,"entities").ContainsKey(entityId)&&D.S(C.M(C.M(model.State,"entities"),entityId),"status")=="resident","copy is a separately persisted resident");
        model.Perform("wait",C.Obj("minutes",45));Check(D.S(Encounter(model),"entity_id")=="vera","genuine return queues after copy");model.Perform("return_isolate");
        Check(D.S(C.Npc(model.State,"vera"),"status")=="isolated"&&D.S(C.M(C.M(model.State,"entities"),entityId),"status")=="resident","genuine and copy support independent isolation");
        string path=Path.Combine(root,"copies.save.json");Check(model.SaveGame(path),"two equal appearances saved");var restored=Fresh();Check(restored.LoadGame(path)&&C.M(restored.State,"entities").ContainsKey(entityId),"copy identity survives reload");
        double generator=D.F(model.State,"generator");model.Perform("wait",C.Obj("minutes",180));Check(D.F(model.State,"generator")<generator-5,"unchecked copy causes delayed equipment interference");
        Check(C.L(C.M(model.State,"modernization"),"incidents").Select(D.Map).Any(x=>D.B(x,"applied")),"delayed sabotage is recorded for investigation");
        var safe=D.Map(Call(model,"EntitySnapshot",entityId));Check(!Json.Stringify(safe).Contains("origin")&&!Json.Stringify(safe).Contains("is_double"),"public entity presentation hides true origin");
    }
    static void SaveSlots()
    {
        var model=Fresh();Check(Call(model,"SaveSlot",1) is bool&&(bool)Call(model,"SaveSlot",1),"manual slot works");model.State["sanity"]=31d;Check(Call(model,"LoadSlot",1) is bool&&(bool)Call(model,"LoadSlot",1)&&D.F(model.State,"sanity")==80,"manual slot restores saved run");
        Check(Call(model,"SaveSlot",0) is bool&&!(bool)Call(model,"SaveSlot",0),"out of range slot rejected");
        for(int i=0;i<5;i++)Check(Call(model,"AutoSave") is bool&&(bool)Call(model,"AutoSave"),"rotating automatic save "+i);
        var slots=D.List(Call(model,"SlotSnapshot",true));Check(slots.Count==3&&slots.Select(D.Map).All(s=>D.B(s,"exists")),"automatic save inventory contains exactly three occupied slots");
        var prop=typeof(GameModel).GetProperty("PresentationTransitionActive");if(prop!=null)prop.SetValue(model,true,null);
        Check(Call(model,"SaveSlot",2) is bool&&!(bool)Call(model,"SaveSlot",2),"manual save disabled during scene transition");
    }
    static Dictionary<string,object> AddCopy(GameModel model,string id,string room,string status="resident")
    {
        var entity=D.Clone(C.Npc(model.State,"vera"));entity["id"]=id;entity["entity_id"]=id;entity["character_id"]="vera";entity["origin"]="copy";entity["location"]=room;entity["status"]=status;entity["current_task"]="";entity.Remove("room_slot");C.M(model.State,"entities")[id]=entity;return entity;
    }
    static void EntityPlacementAndTasks()
    {
        var model=Fresh(true);foreach(string id in new[]{"lev","nina","mark","arkady","asya","tamara","savva"}){C.Npc(model.State,id)["status"]="resident";C.Npc(model.State,id)["location"]="bedroom";}
        AddCopy(model,"copy_vera_test","bedroom");RoomPlacementSystem.Normalize(model.State,model.Content);
        var residents=ModernizationSystem.AllEntities(model.State).Where(C.IsResident).ToList();
        Check(residents.Count==9&&residents.All(r=>D.S(r,"room_slot")!="")&&residents.Select(r=>D.S(r,"location")+"/"+D.S(r,"room_slot")).Distinct().Count()==9,"nine actual entities receive distinct room slots");
        var snapshots=new[]{"bedroom","kitchen","infirmary","storage","basement"}.Select(room=>RoomPlacementSystem.Snapshot(model.State,model.Content,room)).ToList();
        Check(snapshots.Sum(s=>C.L(s,"occupants").Count)==9,"room snapshots include copy as independent occupant");
        Check(snapshots.All(s=>!Json.Stringify(C.L(s,"occupants")).Contains("origin")),"room snapshots hide private copy origin");
        var capacity=Fresh(true);int slots=RoomPlacementSystem.Slots(capacity.Content,"kitchen").Count;for(int i=0;i<slots;i++)AddCopy(capacity,"copy_capacity_"+i,"kitchen");
        Check(RoomPlacementSystem.Problem(capacity.State,capacity.Content,"vera","kitchen")!="","room capacity includes copies");
        var isolated=Fresh(true);AddCopy(isolated,"copy_isolated","storage","isolated");Check(RoomPlacementSystem.Problem(isolated.State,isolated.Content,"vera","storage")!="","isolation of copy blocks ordinary storage work");
        var taskModel=Fresh(true);var working=AddCopy(taskModel,"copy_worker","bedroom");
        Check(taskModel.Perform("assign",C.Obj("npc","copy_worker","task","rest")).Ok,"copy can receive own ordinary assignment");
        Check(D.S(working,"current_task")=="rest"&&D.S(C.Npc(taskModel.State,"vera"),"current_task")=="","copy assignment does not consume genuine identity");
        string path=Path.Combine(root,"copy-task.save.json");Check(taskModel.SaveGame(path)&&Fresh(true).LoadGame(path),"entity-aware assignment validates through save/load");
        foreach(var task in C.L(taskModel.State,"tasks").Select(D.Map))task["finish_at"]=C.Now(taskModel.State)+1;taskModel.Perform("wait",C.Obj("minutes",2));
        Check(C.L(taskModel.State,"tasks").Count==0&&D.S(ModernizationSystem.Entity(taskModel.State,"copy_worker"),"current_task")=="","copy task completes independently");
    }
    static void AuthoredInvestigations()
    {
        var model=Fresh();model.Content["modernization"]=C.Obj("variant_families",new List<object>{C.Obj("id","supplies","variants",new List<object>{C.Obj("id","broken_seal","clue","На пломбе две разные нити.","probe","Сверить узел с записью.","result","Вчерашняя нить лежит внутри шкафа.","visual_effect","seal_threads")})});
        C.M(C.M(model.State,"modernization"),"variants")["supplies"]="broken_seal";
        string before=Json.Stringify(model.State);Check(!model.Perform("variant_probe",C.Obj("family","supplies")).Ok&&before==Json.Stringify(model.State),"probe requires observing its authored clue");
        Check(model.Perform("variant_observe",C.Obj("family","supplies")).Ok&&C.L(model.State,"journal").Select(D.Map).Any(e=>D.S(e,"text").Contains("две разные нити")),"observe records the persisted authored clue");
        before=Json.Stringify(model.State);Check(!model.Perform("variant_observe",C.Obj("family","supplies")).Ok&&before==Json.Stringify(model.State),"same observation cannot farm time or journal entries");
        Check(model.Perform("variant_probe",C.Obj("family","supplies")).Ok&&C.L(model.State,"journal").Select(D.Map).Any(e=>D.S(e,"text").Contains("нить лежит внутри")),"probe records specific test result as new evidence");
        before=Json.Stringify(model.State);Check(!model.Perform("variant_probe",C.Obj("family","supplies")).Ok&&before==Json.Stringify(model.State),"same probe resolves exactly once");
        Check(model.Perform("mark_object",C.Obj("object","generator")).Ok&&D.B(C.M(C.M(model.State,"modernization"),"world_changes"),"generator_marked"),"mark generator changes persisted visible condition");
        Check(model.Perform("mark_object",C.Obj("object","storage")).Ok&&D.B(C.M(C.M(model.State,"modernization"),"world_changes"),"storage_sealed"),"seal storage changes persisted visible condition");
        before=Json.Stringify(model.State);Check(!model.Perform("mark_object",C.Obj("object","missing")).Ok&&before==Json.Stringify(model.State),"unknown marker target is rejected atomically");
        string path=Path.Combine(root,"investigation.save.json");Check(model.SaveGame(path),"investigation saves");var restored=Fresh();restored.Content["modernization"]=D.Clone(C.M(model.Content,"modernization"));Check(restored.LoadGame(path)&&Json.Stringify(C.M(C.M(restored.State,"modernization"),"investigations"))==Json.Stringify(C.M(C.M(model.State,"modernization"),"investigations")),"investigation evidence and authored variant survive load");
        var envelope=SaveStore.Read(path);C.M(C.M(C.M(C.M(envelope,"state"),"modernization"),"investigations"),"supplies")["probed"]="yes";File.WriteAllText(path,Json.Stringify(envelope));before=Json.Stringify(restored.State);Check(!restored.LoadGame(path)&&before==Json.Stringify(restored.State),"malformed investigation save rejected atomically");
    }
    public static int Main()
    {
        Directory.CreateDirectory(root);try{SchemaMigration();ReturnTutorial();CopiesRemainIndependent();SaveSlots();EntityPlacementAndTasks();AuthoredInvestigations();}catch(Exception e){failures++;Console.WriteLine("FAIL exception: "+e);}
        Console.WriteLine("Modernization checks: "+checks+"; failures: "+failures);return failures==0?0:1;
    }
}
