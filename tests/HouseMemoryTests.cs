using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using AfterTheKnock;

public static class HouseMemoryTests
{
    static int checks, failures;
    static Type system;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static object Call(string name,params object[] args){return system.GetMethod(name,BindingFlags.Public|BindingFlags.Static).Invoke(null,args);}
    static List<Dictionary<string,object>> Entries(GameModel m,string room){return (List<Dictionary<string,object>>)Call("Snapshot",m.State,m.Content,room);}
    static Dictionary<string,object> Act(GameModel m,string id,string choice,string room){return D.Map(Call("Act",m.State,m.Content,id,choice,room));}
    static GameModel Fresh(int day=6)
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),Path.Combine(Path.GetTempPath(),"house-memory-"+Guid.NewGuid().ToString("N")));m.NewGame();MainlineSystem.Begin(m.State,m.Content);
        var definition=File.Exists("Assets/StreamingAssets/house-memory.json")?D.Map(Json.Parse(File.ReadAllText("Assets/StreamingAssets/house-memory.json"))):C.Obj("version",1,"entries",new List<object>());Call("Register",m.Content,definition);
        m.State["day"]=day;m.State["minute"]=1000;m.State["visitor"]="";var f=C.M(m.State,"flags");
        foreach(string id in new[]{"vera","lev","nina","mark","pavel"}){var p=C.Npc(m.State,id);p["status"]="resident";p["current_task"]="";f["visitor_identified_"+id]=true;}C.Npc(m.State,"mark")["location"]="kitchen";
        f["mainline_pavel_useful"]=true;f["mainline_pavel_numbered_notebook"]=true;f["mainline_pharmacy_verified"]=true;f["mainline_codex_verified"]=true;f["basement_unlocked"]=true;RoomPlacementSystem.Normalize(m.State,m.Content);return m;
    }
    static void ContentAndBoundaries()
    {
        var m=Fresh();string before=Json.Stringify(m.State),contentBefore=Json.Stringify(m.Content);var entries=Entries(m,"kitchen");
        Check(entries.Any(e=>D.S(e,"id")=="mark_small_help"),"living Mark gets an optional human moment before departure");
        Check(before==Json.Stringify(m.State)&&contentBefore==Json.Stringify(m.Content),"preview changes neither state nor shared definitions");
        var definition=C.M(m.Content,"house_memory");var all=C.L(definition,"entries").Select(D.Map).ToList();
        Check(all.Count(e=>D.S(e,"kind")=="human")==6,"six short human scenes are authored");
        Check(all.Count(e=>D.S(e,"kind")=="history")==2,"two sourced house-history observations are authored");
        Check(all.Count(e=>D.S(e,"kind")=="incident")==4,"two causal incidents require observation and verification");
        Check(all.All(e=>D.S(e,"source")!=""&&D.S(e,"body")!=""&&C.L(e,"choices").Count>0),"every moment has a readable source and choice");
        Check(all.SelectMany(e=>C.L(e,"choices").Select(D.Map)).All(c=>D.I(c,"time_cost")>=0&&D.I(c,"time_cost")<=5&&C.M(c,"cost").Count==0),"all displayed times fit five minutes with no concealed supplies");
        if(entries.Count>0)entries[0]["body"]="mutated preview";Check(contentBefore==Json.Stringify(m.Content),"preview records are detached from authored content");
        foreach(string blocked in new[]{"early","dead","away","isolated","busy","unknown","other_room","guest","event","operation","ending"})
        {
            m=Fresh();var p=C.Npc(m.State,"mark");var f=C.M(m.State,"flags");
            switch(blocked){case "early":m.State["day"]=2;break;case "dead":p["status"]="dead";p["health"]=0d;break;case "away":p["status"]="away";break;case "isolated":p["status"]="isolated";break;case "busy":p["current_task"]="watch";break;case "unknown":f.Remove("visitor_identified_mark");break;case "other_room":p["location"]="bedroom";break;case "guest":m.State["visitor"]="pavel";break;case "event":m.State["pending_event"]=C.Obj("id","fixture");break;case "operation":f["mainline_operation_active"]=true;break;case "ending":m.State["ending"]="mainline_round";break;}
            before=Json.Stringify(m.State);Check(!Entries(m,"kitchen").Any(e=>D.S(e,"id")=="mark_small_help"),"Mark scene hidden in invalid context: "+blocked);
            var answer=Act(m,"mark_small_help","sit","kitchen");Check(!D.B(answer,"ok")&&before==Json.Stringify(m.State),"invalid context rejected atomically: "+blocked);
        }
        m=Fresh(8);Check(!Entries(m,"kitchen").Any(e=>D.S(e,"id")=="mark_small_help"),"no Mark scene after authored departure day even with artificial resident status");
        m=Fresh();before=Json.Stringify(m.State);Check(!D.B(Act(m,"mark_small_help","sit","storage"),"ok")&&before==Json.Stringify(m.State),"wrong room rejected atomically");
        Check(!D.B(Act(m,"missing","sit","kitchen"),"ok")&&before==Json.Stringify(m.State),"unknown entry rejected atomically");
        Check(!D.B(Act(m,"mark_small_help","missing","kitchen"),"ok")&&before==Json.Stringify(m.State),"unknown answer rejected atomically");
        m=Fresh();C.M(m.State,"flags")["manual_cycle"]=true;C.M(m.State,"flags")["cycle_phase"]="evening";m.State["minute"]=1198;before=Json.Stringify(m.State);
        Check(!D.B(Act(m,"mark_small_help","sit","kitchen"),"ok")&&before==Json.Stringify(m.State),"three-minute memory cannot silently clip to one minute of the phase");
        Check(Entries(m,"kitchen").SelectMany(e=>C.L(e,"choices").Select(D.Map)).Any(c=>D.S(c,"id")=="sit"&&!D.B(c,"available")&&D.S(c,"problem")!=""),"preview gives phase shortage before the choice");
    }
    static void CausalityAndPersistence()
    {
        var m=Fresh();string before=Json.Stringify(m.State),resources=Json.Stringify(C.M(m.State,"resources"));int minute=D.I(m.State,"minute");double fatigue=D.F(C.Npc(m.State,"mark"),"fatigue");
        Check(!D.B(Act(m,"water_joint_check","tighten","basement"),"ok")&&before==Json.Stringify(m.State),"a single wet mark cannot skip the second water test");
        var definition=D.Clone(C.M(m.Content,"house_memory"));var verification=C.L(definition,"entries").Select(D.Map).First(e=>D.S(e,"id")=="water_joint_check");verification["after_entry"]="water_joint_trace";verification["wait_minutes"]=1;Call("Register",m.Content,definition);
        C.M(m.State,"flags")["house_memory_water_trace"]=true;before=Json.Stringify(m.State);Check(!D.B(Act(m,"water_joint_check","tighten","basement"),"ok")&&before==Json.Stringify(m.State),"a bare flag cannot forge the first actual observation");C.M(m.State,"flags").Remove("house_memory_water_trace");
        Check(D.B(Act(m,"water_joint_trace","record","basement"),"ok"),"record first water observation");
        Check(!D.B(C.M(m.State,"flags"),"house_memory_water_repaired"),"observation alone neither accuses nor repairs");
        before=Json.Stringify(m.State);Check(!D.B(Act(m,"water_joint_check","tighten","basement"),"ok")&&before==Json.Stringify(m.State),"the controlled trace cannot produce a second timed result immediately");m.State["minute"]=minute+2;minute+=2;
        Check(D.B(Act(m,"water_joint_check","tighten","basement"),"ok")&&D.B(C.M(m.State,"flags"),"house_memory_water_repaired"),"second controlled test establishes cause and leaves visible repair memory");
        Check(D.B(Act(m,"ledger_gap_trace","record","storage"),"ok"),"record a ledger mismatch without naming a thief");
        Check(D.B(Act(m,"ledger_gap_check","share","storage"),"ok")&&D.B(C.M(m.State,"flags"),"house_memory_ledger_public"),"receipts and physical stock explain the mismatch and retain shared ledger");
        var result=Act(m,"mark_small_help","sit","kitchen");Check(D.B(result,"ok")&&D.I(result,"time_cost")==3,"human scene returns its displayed three-minute quote");
        Check(D.F(C.Npc(m.State,"mark"),"fatigue")==fatigue-3&&D.B(C.M(m.State,"flags"),"house_memory_mark_sat"),"human help has both a small need effect and remembered object/decision");
        Check(D.I(m.State,"minute")==minute&&resources==Json.Stringify(C.M(m.State,"resources")),"system never owns the clock or spends undeclared resources");
        Check(C.L(m.State,"journal").Select(D.Map).Any(e=>D.S(e,"id")=="house_memory_mark_small_help"&&D.S(e,"source")!=""&&D.S(e,"kind")=="observation"),"ordinary help remains a sourced observation rather than automatic proof");
        before=Json.Stringify(m.State);Check(!D.B(Act(m,"mark_small_help","carry","kitchen"),"ok")&&before==Json.Stringify(m.State),"other choice cannot repeat a completed moment");
        Check((bool)Call("Validate",m.State,m.Content),"legitimate memory state validates");
        string save=Path.Combine(Path.GetTempPath(),"house-memory-save-"+Guid.NewGuid().ToString("N")+".json");
        try{Check(m.SaveGame(save)&&m.LoadGame(save),"actual save/load retains memory in an isolated path");Check(!Entries(m,"kitchen").Any(e=>D.S(e,"id")=="mark_small_help"),"saved completion remains unavailable after load");Check(((string)Call("Epilogue",m.State,m.Content)).Contains("Марк"),"epilogue remembers the chosen human action after load");}
        finally{foreach(string path in new[]{save,save+".bak"})if(File.Exists(path))File.Delete(path);}
        var corrupted=D.Clone(m.State);C.L(C.M(corrupted,"house_memory_state"),"completed").Add("unknown");Check(!(bool)Call("Validate",corrupted,m.Content),"unknown completion cannot enter a valid memory save");
        corrupted=D.Clone(m.State);C.M(C.M(corrupted,"house_memory_state"),"decisions")["mark_small_help"]="unknown";Check(!(bool)Call("Validate",corrupted,m.Content),"unknown saved answer is rejected");
        corrupted=D.Clone(m.State);C.L(C.M(corrupted,"house_memory_state"),"completed").Add("mark_small_help");Check(!(bool)Call("Validate",corrupted,m.Content),"duplicate completion is rejected");
    }
    static void CanonAndEpilogue()
    {
        var m=Fresh(14);var f=C.M(m.State,"flags");f["mainline_rescue_returned"]=true;
        foreach(string id in new[]{"denis","mikhail","olga"}){var p=ModernizationSystem.Entity(m.State,id);p["status"]="resident";p["current_task"]="";p["location"]=id=="mikhail"?"bedroom":"kitchen";}
        Check(Entries(m,"kitchen").Any(e=>D.S(e,"id")=="denis_workbench"),"rescued Denis gets a workshop memory without a new mainline stage");
        Check(D.B(Act(m,"denis_workbench","clear_corner","kitchen"),"ok"),"Denis decides what to do with the cleared work corner");
        Check(D.B(Act(m,"mikhail_path_notes","check","bedroom"),"ok")&&D.B(Act(m,"olga_cups","together","kitchen"),"ok"),"Mikhail and Olga get distinct useful post-rescue scenes");
        string originalStage=D.S(C.M(m.State,"mainline_state"),"stage");var authored=C.L(C.M(m.Content,"mainline"),"stages").Select(D.Map).First(s=>D.S(s,"id")=="recording_dispute");var option=C.L(authored,"actions").Select(D.Map).First(a=>D.S(a,"id")=="agree_to_check_source");
        string before=Json.Stringify(m.State);Call("AfterMainline",m.State,m.Content,authored,option);Check(before==Json.Stringify(m.State),"memory cannot invent an uncompleted mainline decision");
        C.L(C.M(m.State,"mainline_state"),"completed").Add("recording_dispute:agree_to_check_source");Call("AfterMainline",m.State,m.Content,authored,option);before=Json.Stringify(m.State);Call("AfterMainline",m.State,m.Content,authored,option);Check(before==Json.Stringify(m.State),"actual mainline memory hook is idempotent");
        string epilogue=(string)Call("Epilogue",m.State,m.Content);Check(epilogue.Contains("Денис")&&epilogue.Contains("Михаил")&&epilogue.Contains("Ольг")&&epilogue.Contains("дату"),"epilogue remembers help and the actual source-check decision");
        Check(D.S(C.M(m.State,"mainline_state"),"stage")==originalStage&&!D.B(f,"mainline_round_finished"),"optional memories never advance or finish the canonical chapter");
        var legacy=Fresh();legacy.State.Remove("house_memory_state");Check((bool)Call("Validate",legacy.State,legacy.Content),"old save without memory remains valid");
    }
    static void ContractAndDispatcher()
    {
        var m=Fresh(6);Check(!Entries(m,"storage").Any(e=>D.S(e,"id")=="contract_lantern_check"),"a promise without the received lantern cannot prove the contract");C.M(m.State,"flags")["mainline_lantern_received"]=true;
        Check(D.B(Act(m,"contract_lantern_check","compare","storage"),"ok")&&D.B(C.M(m.State,"flags"),"story_contract_observed"),"comparison of real reward and written condition establishes the observed-contract flag");
        m=Fresh(13);C.M(m.State,"flags")["mainline_lantern_received"]=true;C.M(m.State,"flags")["mainline_rescue_contract_agreed"]=true;Check(!Entries(m,"storage").Any(e=>D.S(e,"id")=="contract_lantern_check"),"teaching observation is not newly offered after the rescue contract");
        m=Fresh();string stage=D.S(C.M(m.State,"mainline_state"),"stage");int minute=D.I(m.State,"minute");var result=m.Perform("house_memory_choice",C.Obj("id","mark_small_help","choice","sit","room","kitchen"));Check(result.Ok&&D.I(m.State,"minute")==minute+3,"real GameModel dispatcher advances the quoted time once");string before=Json.Stringify(m.State);Check(!m.Perform("house_memory_choice",C.Obj("id","mark_small_help","choice","sit","room","kitchen")).Ok&&before==Json.Stringify(m.State),"real dispatcher cannot duplicate the scene or bill its time again");Check(D.S(C.M(m.State,"mainline_state"),"stage")==stage,"real dispatcher leaves mainline progression intact");
        var definition=D.Clone(C.M(m.Content,"house_memory"));var all=C.L(definition,"entries").Select(D.Map).ToList();Check(all.Count(e=>C.M(e,"adapted_from").Count>0)==1&&D.S(C.M(all.First(e=>C.M(e,"adapted_from").Count>0),"adapted_from"),"scene_id")=="pavel_01","only one compatible old scene is adapted with its exact source id");
        C.M(C.M(D.Map(C.L(all.First(),"choices")[0]),"effects"),"flags")["mainline_mark_dead"]=true;bool rejected=false;try{Call("Register",m.Content,definition);}catch(TargetInvocationException e){rejected=e.InnerException is ArgumentException;}Check(rejected,"content cannot smuggle a rewrite of a canonical mainline flag into a small memory");
    }
    static void SourceKindsAndStateEpilogue()
    {
        var m=Fresh(14);var f=C.M(m.State,"flags");f["mainline_rescue_returned"]=true;var person=ModernizationSystem.Entity(m.State,"mikhail");person["status"]="resident";person["current_task"]="";person["location"]="bedroom";
        Act(m,"mikhail_path_notes","listen","bedroom");Check(C.L(m.State,"journal").Select(D.Map).Any(j=>D.S(j,"id")=="house_memory_mikhail_path_notes"&&D.S(j,"kind")=="rumor"),"unverified Mikhail testimony retains its source kind");
        m=Fresh(14);f=C.M(m.State,"flags");f["mainline_rescue_returned"]=true;person=ModernizationSystem.Entity(m.State,"mikhail");person["status"]="resident";person["current_task"]="";person["location"]="bedroom";Act(m,"mikhail_path_notes","check","bedroom");Check(C.L(m.State,"journal").Select(D.Map).Any(j=>D.S(j,"id")=="house_memory_mikhail_path_notes"&&D.S(j,"kind")=="fact"),"comparison with my actual route mark is checked evidence");
        foreach(string plan in new[]{"water","medicine","light"})
        {
            m=Fresh(14);f=C.M(m.State,"flags");f["story_rescue_plan"]=plan;Check((string)Call("Epilogue",m.State,m.Content)=="","selecting supplies alone cannot invent their later use: "+plan);
            f["mainline_rescue_returned"]=true;C.L(C.M(m.State,"mainline_state"),"completed").Add("rescue_return:return_with_three");
            string text=(string)Call("Epilogue",m.State,m.Content);Check(text.Contains(plan=="water"?"фляг":plan=="medicine"?"пакет":"лёгкий"),"epilogue names the actual return preparation: "+plan);
            if(plan=="medicine"){Check(text.Contains("ещё не"),"unspent medicine is not described as already applied before Nina's injury");f["mainline_nina_injured"]=true;C.L(C.M(m.State,"mainline_state"),"completed").Add("nina_injury:treat_nina");text=(string)Call("Epilogue",m.State,m.Content);Check(text.Contains("Нин")&&!text.Contains("ещё не"),"Nina's actual treatment replaces the pending-package memory");}
        }
        m=Fresh(14);f=C.M(m.State,"flags");f["story_evidence_verified"]=true;f["story_host_date_challenged"]=true;Check((string)Call("Epilogue",m.State,m.Content)=="","evidence flags without completed confrontation do not fabricate a scene");C.L(C.M(m.State,"mainline_state"),"completed").Add("dated_evidence:compare_dated_evidence");C.L(C.M(m.State,"mainline_state"),"completed").Add("host_admission:confront_recording_lie");string proof=(string)Call("Epilogue",m.State,m.Content);Check(proof.Contains("четырёх")&&proof.Contains("предъявил")&&proof.IndexOf("подделку голоса",StringComparison.OrdinalIgnoreCase)>=0,"epilogue remembers evidence and confrontation with the limited proven claim");
        foreach(string id in new[]{"lev","nina","pavel"})foreach(string agreement in new[]{"outside","isolated"})
        {
            m=Fresh(14);f=C.M(m.State,"flags");f["residence_agreement_"+id]=agreement;person=ModernizationSystem.Entity(m.State,id);person["status"]=agreement;Check((string)Call("Epilogue",m.State,m.Content)=="","housing alone cannot invent operation participation: "+id+"/"+agreement);
            f["mainline_rescue_returned"]=true;f[id=="lev"?"mainline_kitchen_guard":id=="pavel"?"mainline_radio_guard":"mainline_rescue_escort"]=id=="nina"?"hero,vera,nina":id;var completed=C.L(C.M(m.State,"mainline_state"),"completed");completed.Add("rescue_departure:begin_rescue");completed.Add("rescue_return:return_with_three");string before=Json.Stringify(m.State);string text=(string)Call("Epilogue",m.State,m.Content);Check(text.Contains(id=="lev"?"Лев":id=="nina"?"Нина":"Павел")&&text.Contains(agreement=="outside"?"за дверью":"наблюдением")&&text.Contains("проживание"),"concrete helper participation preserves the housing agreement: "+id+"/"+agreement);Check(before==Json.Stringify(m.State)&&D.S(person,"status")==agreement,"reading housing memory cannot admit or relocate a helper: "+id+"/"+agreement);
        }
    }
    static void OperationAgreementPersistence()
    {
        var m=Fresh(14);var f=C.M(m.State,"flags");f["residence_agreement_pavel"]="outside";f["mainline_radio_guard"]="pavel";f["mainline_rescue_returned"]=true;var completed=C.L(C.M(m.State,"mainline_state"),"completed");completed.Add("rescue_departure:begin_rescue");completed.Add("rescue_return:return_with_three");var stage=C.L(C.M(m.Content,"mainline"),"stages").Select(D.Map).First(s=>D.S(s,"id")=="rescue_return");var option=C.L(stage,"actions").Select(D.Map).First();Call("AfterMainline",m.State,m.Content,stage,option);
        f["residence_agreement_pavel"]="refused";C.Npc(m.State,"pavel")["status"]="refused";string before=Json.Stringify(m.State);Call("AfterMainline",m.State,m.Content,stage,option);string text=(string)Call("Epilogue",m.State,m.Content);Check(text.Contains("Павел")&&text.Contains("за дверью"),"later expulsion cannot erase Pavel's actual prior operation agreement");Check(before==Json.Stringify(m.State),"repeated return hook cannot rewrite the old agreement from a later status");Check((bool)Call("Validate",m.State,m.Content),"recorded operation agreement remains valid after a lawful later residence decision");Check(C.L(m.State,"journal").Select(D.Map).Any(j=>D.S(j,"id")=="house_memory_operation_agreements"&&D.S(j,"source")!=""),"operation agreement memory keeps its actual source in the journal");var corrupt=D.Clone(m.State);C.M(C.M(corrupt,"house_memory_state"),"operation_agreements")["mark"]="outside";Check(!(bool)Call("Validate",corrupt,m.Content),"unknown operation participant cannot enter agreement memory");
    }
    public static int Main()
    {
        system=typeof(GameModel).Assembly.GetType("AfterTheKnock.HouseMemorySystem");Check(system!=null,"live house memory system exists");
        if(system!=null){ContentAndBoundaries();CausalityAndPersistence();CanonAndEpilogue();ContractAndDispatcher();SourceKindsAndStateEpilogue();OperationAgreementPersistence();}
        Console.WriteLine("House memory: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}

