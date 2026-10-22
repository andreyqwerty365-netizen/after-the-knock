using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;
public static class EntityStoryCommandTests
{
    static int checks,failures;
    static void Check(bool condition,string label){checks++;if(!condition){failures++;Console.WriteLine("FAIL: "+label);}}
    static GameModel New()
    {var content=GameContent.Load("Assets/StreamingAssets");content["events"]=new List<object>();content["horror"]=C.Obj("enabled",false);var model=new GameModel(content,Path.Combine("tests/artifacts/entity-stories",Guid.NewGuid().ToString("N")));model.NewGame();return model;}
    static Dictionary<string,object> Copy(GameModel model,string entityId,string character)
    {var copy=D.Clone(C.Npc(model.State,character));copy["id"]=entityId;copy["entity_id"]=entityId;copy["character_id"]=character;copy["origin"]="copy";copy["status"]="resident";copy["location"]="bedroom";copy["current_task"]="";copy.Remove("room_slot");C.M(model.State,"entities")[entityId]=copy;return copy;}
    static void ScopedStory()
    {
        var model=New();string id="copy_vera_story";var copy=Copy(model,id,"vera");double trust=D.F(C.Npc(model.State,"vera"),"trust");
        var method=typeof(GameModel).GetMethod("PersonalStoryDefinition");var definition=method==null?C.Obj():D.Map(method.Invoke(model,new object[]{id}));
        Check(method!=null&&D.S(definition,"npc")==id&&C.L(definition,"scenes").Count==7,"public copy definition exposes the same authored arc with scoped identity");
        Check(!Json.Stringify(definition).Contains("origin")&&!Json.Stringify(definition).Contains("is_double"),"personal story definition contains no private origin");
        Check(model.Perform("talk",C.Obj("npc",id)).Ok&&D.S(model.LastSceneResult,"id")==id+"_01","copy talk starts the same personal scene interface");
        Check(model.Perform("story_choice",C.Obj("npc",id,"choice","listen")).Ok,"copy can answer personal scene");
        Check(D.F(ModernizationSystem.Entity(model.State,id),"trust")>trust&&D.F(C.Npc(model.State,"vera"),"trust")==trust,"story effects target copy without changing genuine resident");
        var flags=C.M(model.State,"flags");Check(D.B(flags,"story_done_"+id+"_"+id+"_01")&&!D.B(flags,"story_done_vera_vera_01"),"story progress flags are entity scoped");
        model.State["day"]=2;Check(model.Perform("story_begin",C.Obj("npc",id)).Ok&&D.S(model.LastSceneResult,"id")==id+"_02","copy advances its own personal arc");
        Check(model.Perform("story_begin",C.Obj("npc","vera")).Ok&&D.S(model.LastSceneResult,"id")=="vera_01","genuine resident keeps independent unplayed scene");
        string path="tests/artifacts/entity-stories/scoped.save.json";Check(model.SaveGame(path),"independent personal arcs save");var restored=New();Check(restored.LoadGame(path)&&D.B(C.M(restored.State,"flags"),"story_done_"+id+"_"+id+"_01")&&!D.B(C.M(restored.State,"flags"),"story_done_vera_vera_01"),"independent arcs restore without merging progress");
    }
    static void EvidenceAndTreatment()
    {
        var model=New();string id="copy_vera_evidence";var copy=Copy(model,id,"vera");
        Check(model.Perform("inspect_clue",C.Obj("source","radio")).Ok,"first observation exists");model.State["day"]=2;Check(model.Perform("inspect_clue",C.Obj("source","storage")).Ok,"different second observation exists");
        var clues=C.L(model.State,"journal").Select(D.Map).Where(e=>D.S(e,"id").StartsWith("evidence_")).ToList();
        Check(model.Perform("compare_evidence",C.Obj("first",D.S(clues[0],"id"),"second",D.S(clues[1],"id"))).Ok,"actual observations are linked");
        Check(model.Perform("confront",C.Obj("npc",id,"evidence",D.S(clues[0],"id"))).Ok,"copy can be questioned about linked evidence");
        Check(D.S(model.LastSceneResult,"text").Contains(D.S(clues[0],"text")),"testimony explicitly concerns the selected observation");
        string radioAnswer=D.S(model.LastSceneResult,"text");Check(model.Perform("confront",C.Obj("npc",id,"evidence",D.S(clues[1],"id"))).Ok&&D.S(model.LastSceneResult,"text").Contains(D.S(clues[1],"text"))&&D.S(model.LastSceneResult,"text")!=radioAnswer,"another selected observation receives a different specific answer");
        string before=Json.Stringify(model.State);Check(!model.Perform("confront",C.Obj("npc",id,"evidence",D.S(clues[0],"id"))).Ok&&Json.Stringify(model.State)==before,"repeat copy confrontation is atomic");
        Check(model.Perform("confront",C.Obj("npc","vera","evidence",D.S(clues[0],"id"))).Ok,"genuine resident can answer the same evidence independently");
        string path="tests/artifacts/entity-stories/confrontation.save.json";Check(model.SaveGame(path),"independent confrontations save");var restored=New();Check(restored.LoadGame(path),"independent confrontations restore");before=Json.Stringify(restored.State);
        Check(!restored.Perform("confront",C.Obj("npc",id,"evidence",D.S(clues[0],"id"))).Ok&&Json.Stringify(restored.State)==before,"reloaded confrontation cannot repeat trust gain or time cost");
        C.Npc(model.State,"nina")["status"]="resident";C.Npc(model.State,"nina")["location"]="infirmary";copy["health"]=40d;double genuineHealth=D.F(C.Npc(model.State,"vera"),"health");
        Check(model.Perform("assign",C.Obj("npc","nina","task","treat","target",id)).Ok,"copy can be treated by genuine medic");
        foreach(var task in C.L(model.State,"tasks").Select(D.Map))task["finish_at"]=C.Now(model.State)+1;model.Perform("wait",C.Obj("minutes",2));
        Check(D.F(copy,"health")>40&&D.F(C.Npc(model.State,"vera"),"health")==genuineHealth,"treatment targets copy without modifying genuine appearance");
        string medic="copy_nina_medic";var copiedMedic=Copy(model,medic,"nina");Check(model.Perform("assign",C.Obj("npc",medic,"task","treat","target","vera")).Ok,"copy can receive the same medic task");
        Check(D.S(copiedMedic,"current_task")=="treat"&&D.S(C.Npc(model.State,"nina"),"current_task")=="","copy and genuine medic tasks remain independent");
    }
    static void CompleteScopedArcs()
    {
        var content=GameContent.Load("Assets/StreamingAssets");object raw=D.Get(content,"character_stories");var stories=(raw is List<object>?D.List(raw):C.L(D.Map(raw),"stories")).Select(D.Map).ToList();
        Check(stories.Count==16,"all sixteen authored arcs participate in entity command regression");
        foreach(var authored in stories)
        {
            string character=D.S(authored,"npc"),id="returning_resident_"+character;var model=New();Copy(model,id,character);
            foreach(string key in SaveStore.Resources)C.M(model.State,"resources")[key]=1000d;
            for(int stage=1;stage<=5;stage++)
            {
                model.State["day"]=stage;
                Check(model.Perform("story_begin",C.Obj("npc",id)).Ok&&D.S(model.LastSceneResult,"id")==id+"_0"+stage,character+" copy reaches scoped scene "+stage);
                Check(model.Perform("story_choice",C.Obj("npc",id,"choice",stage==1?"listen":"act")).Ok,character+" copy resolves its own decision "+stage);
            }
            model.State["day"]=6;
            Check(model.Perform("story_begin",C.Obj("npc",id)).Ok&&D.S(model.LastSceneResult,"id")==id+"_ending_action",character+" copy late choices choose independent action ending");
            Check(model.Perform("story_choice",C.Obj("npc",id,"choice","close")).Ok&&D.B(C.M(model.State,"flags"),"story_ending_"+id+"_action"),character+" copy completes scoped ending");
            var flags=C.M(model.State,"flags");
            Check(!flags.ContainsKey("story_path_"+character+"_action")&&!flags.ContainsKey("story_ending_"+character+"_action")&&!flags.ContainsKey("story_visible_"+character),character+" genuine story and visible consequences stay independent");
            string before=Json.Stringify(model.State);Check(!model.Perform("story_choice",C.Obj("npc",id,"choice","close")).Ok&&Json.Stringify(model.State)==before,character+" repeat ending is rejected without another cost");
            string path="tests/artifacts/entity-stories/complete-"+character+".save.json";Check(model.SaveGame(path),character+" scoped ending saves");var restored=New();
            Check(restored.LoadGame(path)&&D.B(C.M(restored.State,"flags"),"story_ending_"+id+"_action")&&!D.B(C.M(restored.State,"flags"),"story_ending_"+character+"_action"),character+" scoped ending survives save/load without changing genuine person");
        }
    }
    static void CopyExpedition()
    {
        var model=New();string id="returning_resident_lev";Copy(model,id,"lev");model.State["day"]=5;model.State["weather"]=C.Obj("id","clear","safe",true,"temperature",14d);
        Check(model.Perform("expedition_prepare",C.Obj("npc",id,"password","Медный ключ","detail","cloth")).Ok,"copy can agree to the same preparation before its own expedition");
        Check(model.Perform("expedition",C.Obj("npc",id)).Ok&&D.S(ModernizationSystem.Entity(model.State,id),"status")=="away","copy can leave on its own expedition");
        string path="tests/artifacts/entity-stories/copy-away.save.json";Check(model.SaveGame(path),"copy expedition saves while away");var restored=New();bool loaded=restored.LoadGame(path);Check(loaded&&D.S(ModernizationSystem.Entity(restored.State,id),"status")=="away","copy expedition restores while away with its own task and preparation");
        if(loaded)model=restored;
        foreach(var task in C.L(model.State,"tasks").Select(D.Map))task["finish_at"]=C.Now(model.State)+1;model.Perform("wait",C.Obj("minutes",2));
        Check(D.S(model.ReturningEncounter(),"entity_id")==id&&D.S(model.ReturningEncounter(),"character_id")=="lev","returning copy keeps its own identity and authored appearance");
        Check(D.S(C.Npc(model.State,"lev"),"status")=="outside"&&D.S(C.Npc(model.State,"lev"),"current_task")=="","copy expedition never turns the genuine person into its returned self");
        Check(model.Perform("return_admit").Ok&&D.S(ModernizationSystem.Entity(model.State,id),"status")=="resident","returning copy can be admitted to its own record");
        Check(C.M(model.State,"entities").Count==1&&D.S(C.Npc(model.State,"lev"),"status")=="outside","copy return does not duplicate a copy or replace genuine record");
    }
    static void CopyDayHelper()
    {
        var model=New();string helper="returning_resident_lev_helper";Copy(model,helper,"lev");var job=model.DayJobs().First(j=>C.M(j,"reward").ContainsKey("food"));
        Check(model.Perform("day_job",C.Obj("id",D.S(job,"id"),"helper",helper)).Ok,"copy can help with the same daily work as a genuine resident");
        Check(D.S(C.Npc(model.State,"lev"),"status")=="outside"&&D.S(C.Npc(model.State,"lev"),"current_task")=="","copy helper does not assign work to the genuine person");
    }
    static GameModel Departure()
    {
        var model=New();model.State["day"]=14;model.Content["campaign"]=C.Obj("finale",C.Obj("start_day",14,"end_day",16,"routes",new List<object>{C.Obj("id","boardwalk","title","Настил","description","Вы идёте по настилу.","requirements",C.Obj("resources",C.Obj("materials",2)))}));return model;
    }
    static void EntityDeparture()
    {
        var current=Departure();C.M(current.State,"modernization")["returning"]=C.Obj("id","awaited_person","entity_id","vera","character_id","vera");string before=Json.Stringify(current.State);
        Check(!current.Perform("leave",C.Obj("route","boardwalk")).Ok&&Json.Stringify(current.State)==before,"direct departure cannot abandon a current returning encounter");
        var queued=Departure();C.L(C.M(queued.State,"modernization"),"returns").Add(C.Obj("id","return_soon","entity_id","vera","character_id","vera","at",C.Now(queued.State)+30));before=Json.Stringify(queued.State);
        Check(!queued.Perform("leave",C.Obj("route","boardwalk")).Ok&&Json.Stringify(queued.State)==before,"direct departure cannot abandon a person whose return is queued");
        var survivor=Departure();C.Npc(survivor.State,"vera")["status"]="refused";string entity="returning_resident_lev_survivor";var copy=Copy(survivor,entity,"lev");
        Check(survivor.Perform("leave",C.Obj("route","boardwalk")).Ok,"a resident copy can participate in departure without genuine person");
        var ending=C.L(survivor.State,"collection").Select(D.Map).FirstOrDefault(e=>D.S(e,"id")=="evacuation")??C.Obj();
        Check(C.L(ending,"survivors").Count==1&&C.L(ending,"survivors").Contains(D.S(copy,"name")),"survivor collection records actual resident entity instead of dropping its appearance");
        Check(D.S(survivor.State,"ending_text").Contains("С вами уходят: "+D.S(copy,"name")),"departure participant list includes resident entity");
    }
    static void OverloadRollback()
    {
        var model=New();C.M(C.M(model.State,"modernization"),"variants")["generator"]="line_overload";C.M(model.State,"flags")["power_route"]="corridor";
        model.Perform("interaction_begin",C.Obj("kind","generator"));
        foreach(var input in new[]{C.Obj("operation","diagnose","fault","overload"),C.Obj("operation","isolate"),C.Obj("operation","load","circuit","infirmary")})model.Perform("interaction_input",input);
        for(int i=0;i<5;i++)model.Perform("interaction_input",C.Obj("operation","pump"));model.Perform("interaction_input",C.Obj("operation","start"));
        string session=D.S(model.InteractionSnapshot(),"id");C.M(model.State,"resources")["materials"]=0d;string before=Json.Stringify(model.State);
        Check(!model.Perform("interaction_finish",C.Obj("session",session)).Ok&&Json.Stringify(model.State)==before,"unaffordable overload repair restores route, ready operation, resources and time atomically");
        Check(D.S(C.M(model.State,"flags"),"power_route")=="corridor"&&D.S(model.InteractionSnapshot(),"load_route")=="infirmary","failed overload retains choice without prematurely switching live circuit");
        string path="tests/artifacts/entity-stories/overload.save.json";Check(model.SaveGame(path),"ready unaffordable overload saves");var restored=New();Check(restored.LoadGame(path),"ready overload reloads");
        C.M(restored.State,"resources")["materials"]=2d;Check(restored.Perform("interaction_finish",C.Obj("session",session)).Ok&&D.S(C.M(restored.State,"flags"),"power_route")=="infirmary","retry commits preserved chosen route once resources are available");
    }
    static void TutorialFaultFacts()
    {
        var model=New();C.M(C.M(model.State,"modernization"),"variants")["generator"]="line_overload";
        Check(model.Perform("tutorial_start").Ok&&D.S(model.ModernizationSnapshot("generator"),"id")=="loose_mount","arrival establishes loose mount before any generator observation");
        Check(model.Perform("variant_observe",C.Obj("family","generator")).Ok&&model.Perform("interaction_begin",C.Obj("kind","generator")).Ok&&D.S(model.InteractionSnapshot(),"fault")=="fastening","recorded tutorial clue and diagnosed fault concern the same fastening");
        string path="tests/artifacts/entity-stories/tutorial-fault.save.json";Check(model.SaveGame(path),"tutorial observation and operation save together");var restored=New();
        Check(restored.LoadGame(path)&&D.S(restored.ModernizationSnapshot("generator"),"id")=="loose_mount"&&D.S(restored.InteractionSnapshot(),"fault")=="fastening","reload keeps the established tutorial fault and observed evidence");
        foreach(var fault in new[]{new[]{"loose_mount","fastening"},new[]{"fuel_feed","fuel"},new[]{"line_overload","overload"}})
        {
            var maintenance=New();C.M(C.M(maintenance.State,"modernization"),"variants")["generator"]=fault[0];
            Check(maintenance.Perform("interaction_begin",C.Obj("kind","generator")).Ok&&D.S(maintenance.InteractionSnapshot(),"fault")==fault[1],"ordinary maintenance supports authored fault "+fault[0]);
        }
        var started=New();started.Perform("interaction_begin",C.Obj("kind","generator"));string before=Json.Stringify(started.State);
        Check(!started.Perform("tutorial_start").Ok&&Json.Stringify(started.State)==before,"arrival cannot rewrite a generator operation that the player has already begun");
    }
    public static int Main()
    {Directory.CreateDirectory("tests/artifacts/entity-stories");try{ScopedStory();EvidenceAndTreatment();CompleteScopedArcs();CopyExpedition();CopyDayHelper();EntityDeparture();OverloadRollback();TutorialFaultFacts();}catch(Exception error){failures++;Console.WriteLine("FAIL exception: "+error);}Console.WriteLine("Entity story commands: "+checks+" checks, "+failures+" failures");return failures==0?0:1;}
}
