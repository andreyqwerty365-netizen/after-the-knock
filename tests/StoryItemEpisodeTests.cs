using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class StoryItemEpisodeTests
{
    static int checks,failures;
    static readonly List<string> folders=new List<string>();
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(string stage="early_facts",bool enabled=true)
    {
        string folder=Path.Combine(Path.GetTempPath(),"story-items-"+Guid.NewGuid().ToString("N"));folders.Add(folder);
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),folder);m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("mainline_start",C.Obj("item_episodes",enabled));
        foreach(string flag in new[]{"opening_complete","opening_prologue_finished","mainline_bunker_windows","mainline_clue_lev","mainline_clue_nina","mainline_clues_compared","generator_started"})F(m)[flag]=true;
        m.State["day"]=2;m.State["minute"]=1230;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();F(m)["cycle_phase"]="night";F(m)["energy"]=10d;
        C.M(m.State,"mainline_state")["stage"]=stage;
        foreach(string id in new[]{"vera","lev","nina","mark"}){C.Npc(m.State,id)["status"]="resident";C.Npc(m.State,id)["location"]="infirmary";F(m)["visitor_identified_"+id]=true;}
        if(stage=="upper_route")F(m)["mainline_early_facts"]=true;
        return m;
    }
    static string Economy(GameModel m)=>Json.Stringify(C.Obj("resources",C.M(m.State,"resources"),"day",D.I(m.State,"day"),"minute",D.I(m.State,"minute"),"energy",m.Energy));
    static ActionResult Begin(GameModel m,string kind,string room=null)=>m.Perform("story_item_begin",C.Obj("stage",D.S(m.MainlineSnapshot(),"id"),"kind",kind,"room",room??(kind=="medicine"?"infirmary":"map")));
    static ActionResult Commit(GameModel m,string stage,string action)=>m.Perform("mainline_action",C.Obj("stage",stage,"action",action,"room",stage=="early_facts"?"infirmary":"map"));
    static bool Medicine(GameModel m,string action,params object[] payload)=>m.Perform("medicine_cabinet_"+action,C.Obj(new object[]{"source","medicine_cabinet"}.Concat(payload).ToArray())).Ok;
    static void PrepareMedicine(GameModel m)
    {
        m.Perform("medicine_cabinet_enable");Medicine(m,"move","part","latch","value",1d);Medicine(m,"move","part","door","value",1d);
        int index=D.I(m.MedicineCabinetSnapshot(),"target_index");Medicine(m,"pick","index",index);Medicine(m,"rotate","index",index,"value",.5d);Medicine(m,"observe","index",index,"angle",.5d);Medicine(m,"place","index",index);
        Medicine(m,"move","part","door","value",0d);Medicine(m,"move","part","latch","value",0d);
    }
    static bool MapMove(GameModel m,string part,double value)=>m.Perform("map_inspection_move",C.Obj("source","map_inspection","part",part,"value",value)).Ok;
    static ActionResult Mark(GameModel m,string point)=>m.Perform("story_map_mark",C.Obj("stage","upper_route","point",point,"source","map_inspection"));
    public static int Main()
    {
        try
        {
            var m=Fresh();Check(D.B(F(m),"story_item_flow"),"explicit new-story opt-in enables item episodes");
            var directed=Fresh();F(directed)["mainline_clue_nina"]=false;var lead=directed.Perform("mainline_clue",C.Obj("npc","nina","clue","stretcher_count","room","infirmary"));Check(lead.Ok&&lead.Message.Contains("шкаф")&&C.L(directed.State,"journal").Select(D.Map).Any(j=>D.S(j,"id")=="mainline_clue_nina"&&D.S(j,"text").Contains("шкаф")),"Nina's real conversation directs to the cabinet and preserves that lead in the journal");
            string before=Json.Stringify(m.State);Check(!Commit(m,"early_facts","check_early_facts").Ok&&Json.Stringify(m.State)==before,"author treatment cannot bypass actual cabinet preparation");
            before=Json.Stringify(m.State);Check(!Begin(m,"medicine","map").Ok&&Json.Stringify(m.State)==before,"briefing requires the actual episode room");
            string economy=Economy(m);Check(Begin(m,"medicine").Ok&&D.B(F(m),"story_items_medicine_briefed")&&Economy(m)==economy,"Nina's preparation lead is free and remembered");if(Economy(m)!=economy)Console.WriteLine("MEDICAL_BEGIN_ECONOMY before="+economy+" after="+Economy(m));
            Check(C.L(m.State,"journal").Select(D.Map).Any(j=>D.S(j,"id")=="story_item_lead_medicine"&&D.S(j,"text").Contains("шкаф")),"medical direction is available in the journal");
            m.Perform("medicine_cabinet_enable");Medicine(m,"move","part","latch","value",1d);Medicine(m,"move","part","door","value",1d);
            int wrong=(D.I(m.MedicineCabinetSnapshot(),"target_index")+1)%3;Medicine(m,"pick","index",wrong);Medicine(m,"rotate","index",wrong,"value",.5d);Medicine(m,"observe","index",wrong,"angle",.5d);
            before=Json.Stringify(m.State);Check(!Medicine(m,"place","index",wrong)&&!Commit(m,"early_facts","check_early_facts").Ok&&Json.Stringify(m.State)==before,"an inspected unsuitable bottle cannot treat or spend medicine");
            string save=Path.Combine(folders.Last(),"bottle-partial.json");m.SaveGame(save);var restored=Fresh();Check(restored.LoadGame(save)&&D.I(restored.MedicineCabinetSnapshot(),"held")==wrong&&D.B(F(restored),"story_items_medicine_briefed"),"partial bottle inspection and briefing survive reload");
            Medicine(m,"return");PrepareMedicine(m);Check(MedicineCabinetSystem.Ready(m.State)&&Economy(m)==economy,"physical latch door label and tray preparation do not spend anything");
            double medicine=D.F(C.M(m.State,"resources"),"medicine");int minute=D.I(m.State,"minute");var treatment=Commit(m,"early_facts","check_early_facts");
            Check(treatment.Ok&&D.S(m.MainlineSnapshot(),"id")=="upper_route"&&D.F(C.M(m.State,"resources"),"medicine")==medicine-1&&D.I(m.State,"minute")==minute+20,"original treatment commits exactly its original medicine and twenty minutes");
            Check(D.B(F(m),"story_items_medicine_used")&&!MedicineCabinetSystem.Ready(m.State)&&D.I(m.MedicineCabinetSnapshot(),"selected",-1)==-1&&treatment.Message.Contains("проверенн"),"issued bottle leaves preparation tray and has a visible consequence");
            before=Economy(m);Check(Commit(m,"early_facts","check_early_facts").Ok&&Economy(m)==before,"repeated completed action never treats or bills again");
            m=Fresh();PrepareMedicine(m);before=Json.Stringify(m.MedicineCabinetSnapshot());Check(Begin(m,"medicine").Ok&&Json.Stringify(m.MedicineCabinetSnapshot())==before&&Commit(m,"early_facts","check_early_facts").Ok,"cabinet work done before the briefing is honoured without a forced reset");
            m=Fresh("upper_route");before=Json.Stringify(m.State);Check(!Commit(m,"upper_route","map_upper_route").Ok&&!Mark(m,"upper_trail").Ok&&Json.Stringify(m.State)==before,"route cannot be invented before briefing and unfolding");
            economy=Economy(m);Check(Begin(m,"map").Ok&&D.B(F(m),"story_items_map_briefed")&&Economy(m)==economy,"Lev and Vera's map briefing is free");
            m.Perform("map_inspection_enable");MapMove(m,"clip",1);MapMove(m,"first",.4);save=Path.Combine(folders.Last(),"map-partial.json");m.SaveGame(save);restored=Fresh("upper_route");Check(restored.LoadGame(save)&&D.F(restored.MapInspectionSnapshot(),"first")==.4&&D.B(F(restored),"story_items_map_briefed"),"partly unfolded story map survives reload");
            before=Json.Stringify(m.State);Check(!Mark(m,"unchecked_supports").Ok&&Json.Stringify(m.State)==before,"folded notes cannot be marked through the paper");
            MapMove(m,"first",1);MapMove(m,"second",1);F(m)["map_inspection_route"]="boardwalk";
            before=Json.Stringify(m.State);Check(!m.Perform("map_inspection_select",C.Obj("source","map_inspection","route","service_hatch")).Ok&&!Mark(m,"service_hatch").Ok&&Json.Stringify(m.State)==before,"early upper trail cannot be confused with final escape routes");
            Check(Mark(m,"unchecked_supports").Ok&&!Commit(m,"upper_route","map_upper_route").Ok,"unverified supports alone do not identify the upper trail");
            Check(Mark(m,"upper_trail").Ok&&D.S(m.MapInspectionSnapshot(),"route")=="boardwalk"&&!D.B(F(m),"mainline_upper_route_available")&&Economy(m)==economy,"story annotations are separate from final route selection and do not make the trail checked early");
            save=Path.Combine(folders.Last(),"map-ready.json");m.SaveGame(save);var baseline=Fresh("upper_route",false);baseline.LoadGame(save);F(baseline)["story_item_flow"]=false;
            var mapResult=Commit(m,"upper_route","map_upper_route");var baselineResult=Commit(baseline,"upper_route","map_upper_route");
            Check(mapResult.Ok&&baselineResult.Ok&&Economy(m)==Economy(baseline)&&D.B(F(m),"mainline_upper_route_available")&&D.B(F(m),"story_items_map_compared")&&D.S(m.MainlineSnapshot(),"id")=="delayed_departure","confirmed map work retains exact original cost timing and story transition");
            Check(mapResult.Message.Contains("опор")&&C.L(m.State,"journal").Select(D.Map).Any(j=>D.S(j,"id")=="story_item_result_map"),"checked trail and still-unchecked stretcher supports have a readable consequence");
            before=Json.Stringify(m.State);Check(!Mark(m,"upper_trail").Ok&&Json.Stringify(m.State)==before,"stale annotations cannot alter a later story episode");
            var choices=C.L(m.MainlineSnapshot(),"actions").Select(D.Map).Select(a=>D.S(a,"id")).ToArray();Check(choices.SequenceEqual(new[]{"delay_for_house","delay_without_confession"}),"stay and go remain the original two independent story choices");
            Check(C.L(m.MainlineSnapshot(),"actions").Select(D.Map).All(a=>!D.B(a,"available"))&&D.I(m.MainlineSnapshot(),"wait_minutes")>0,"the next decision still waits until its authored third day");
            m.State["day"]=3;m.State["minute"]=1230;F(m)["cycle_phase"]="night";save=Path.Combine(folders.Last(),"choice.json");m.SaveGame(save);
            foreach(string choice in choices)
            {
                var option=Fresh();option.LoadGame(save);var original=Fresh();original.LoadGame(save);F(original)["story_item_flow"]=false;
                var result=Commit(option,"delayed_departure",choice);var control=Commit(original,"delayed_departure",choice);
                Check(result.Ok&&control.Ok&&Economy(option)==Economy(original)&&D.B(F(option),"mainline_route_rehearsed")==D.B(F(original),"mainline_route_rehearsed"),"original delay/outing consequences unchanged: "+choice);if(!result.Ok||!control.Ok)Console.WriteLine("DEPARTURE_OPTION "+choice+" current="+result.Message+" original="+control.Message);
            }
            m=Fresh();C.Npc(m.State,"mark")["status"]="refused";F(m)["mainline_contact_mark"]=false;before=Json.Stringify(m.State);Check(!Begin(m,"medicine").Ok&&Json.Stringify(m.State)==before&&C.L(m.MainlineSnapshot(),"actions").Select(D.Map).Any(a=>D.S(a,"id")=="contact_mark"),"refused guest keeps the original contact alternative without forced admission");
            foreach(string status in new[]{"isolated","outside"}){m=Fresh();C.Npc(m.State,"mark")["status"]=status;F(m)["mainline_contact_mark"]=true;Check(Begin(m,"medicine").Ok,"treatment preparation respects authorised helper status: "+status);}
            m=Fresh();C.M(m.State,"resources")["medicine"]=0d;Check(Begin(m,"medicine").Ok,"inspection remains available with an empty medicine counter");PrepareMedicine(m);before=Json.Stringify(m.State);Check(!Commit(m,"early_facts","check_early_facts").Ok&&Json.Stringify(m.State)==before,"physical preparation cannot waive the authored medicine cost");
            m=Fresh("early_facts",false);Check(Commit(m,"early_facts","check_early_facts").Ok&&!D.B(F(m),"story_item_flow"),"older stories retain their existing treatment path");
            m=Fresh("early_facts",false);F(m)["night_preparation_flow"]=true;save=Path.Combine(folders.Last(),"existing-night-episode.json");m.SaveGame(save);restored=Fresh("early_facts",false);Check(restored.LoadGame(save)&&D.B(F(restored),"story_item_flow")&&!Commit(restored,"early_facts","check_early_facts").Ok,"existing first-night-episode saves receive the next episodes without restarting their story");
        }
        finally{foreach(string folder in folders)if(Directory.Exists(folder))Directory.Delete(folder,true);}
        Console.WriteLine("StoryItemEpisodeTests: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
