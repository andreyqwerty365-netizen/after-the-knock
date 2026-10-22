using System;
using System.Collections.Generic;
using System.Linq;
using AfterTheKnock;

public static class ResidenceAgreementTests
{
    static int checks,failures,serial;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel model)=>C.M(model.State,"flags");
    // BASELINE compiles the same behavioural tests against the unmodified game.
    // It omits only the proposed integration calls, so RED is a failed behaviour,
    // not a missing-type or compilation error.
    static void Capture(Dictionary<string,object> state)
    {
#if !BASELINE
        ResidenceAgreementSystem.Capture(state);
#endif
    }
    static void Restore(Dictionary<string,object> state,string stage,string action)
    {
#if !BASELINE
        ResidenceAgreementSystem.Restore(state,stage,action);
#endif
    }
    static void Decision(Dictionary<string,object> state,string npc,string action)
    {
#if !BASELINE
        ResidenceAgreementSystem.RecordDecision(state,npc,action);
#endif
    }
    static string Topic(Dictionary<string,object> state,string npc,string topic,string reply)
    {
#if BASELINE
        return reply;
#else
        return ResidenceAgreementSystem.TopicReply(state,npc,topic,reply);
#endif
    }
    static Dictionary<string,object> Scene(Dictionary<string,object> state,string npc,Dictionary<string,object> scene)
    {
#if BASELINE
        return scene;
#else
        return ResidenceAgreementSystem.ResolveScene(state,npc,scene);
#endif
    }
    static bool Escorted(Dictionary<string,object> state,Dictionary<string,object> person)
    {
#if BASELINE
        return RoomPlacementSystem.StoryPlacementActive(state,person);
#else
        return ResidenceAgreementSystem.IsEscortedParticipant(state,person);
#endif
    }
    static GameModel Fresh()
    {
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),"reports/design-review-2026-10-12/residence-tests/profiles/"+(++serial));
        m.NewGame();m.Perform("opening_start",C.Obj("manual_cycle",true));m.Perform("mainline_start");
        F(m)["opening_complete"]=true;F(m)["opening_prologue_finished"]=true;F(m)["cycle_phase"]="night";
        m.State["day"]=5;m.State["minute"]=1200;C.M(m.State,"mainline_state")["stage"]="early_facts";
        foreach(string id in new[]{"vera","lev","nina","mark","pavel"})
        {var npc=C.Npc(m.State,id);npc["status"]="resident";npc["location"]="bedroom";npc["current_task"]="";}
        foreach(string key in C.M(m.State,"resources").Keys.ToList())C.M(m.State,"resources")[key]=100d;
        foreach(var raw in C.L(MainlineSystem.Definition(m.Content),"arrivals"))
        {string id=D.S(D.Map(raw),"id");F(m)["event_"+id]=true;F(m)["campaign_arrival_"+id]=true;C.L(C.M(m.State,"campaign_state"),"claimed_arrivals").Add(id);}
        F(m)["mainline_host_waiting"]=false;return m;
    }
    static void Apply(GameModel m,string stageId,string actionId)
    {
        C.M(m.State,"mainline_state")["stage"]=stageId;
        var stage=MainlineSystem.Stage(m.State,m.Content);
        var action=MainlineSystem.Options(m.State,stage).First(a=>D.S(a,"id")==actionId);
        Capture(m.State);MainlineSystem.Apply(m.State,m.Content,stage,action);Restore(m.State,stageId,actionId);
        RoomPlacementSystem.Normalize(m.State,m.Content);
    }
    static void Door(GameModel m,string id,string action)
    {
        m.State["visitor"]=id;C.Npc(m.State,id)["status"]="outside";F(m)["mainline_host_waiting"]=false;
        var result=m.Perform(action);Check(result.Ok,"actual door action "+id+"/"+action+": "+result.Message);
        if(result.Ok)Decision(m.State,id,action);
    }
    static void Participation()
    {
        foreach(string id in new[]{"lev","nina","pavel"})foreach(string choice in new[]{"door_supply","door_isolate","door_admit"})
        {
            var m=Fresh();Door(m,id,choice);string expected=choice=="door_supply"?"outside":choice=="door_isolate"?"isolated":"resident";
            Check(D.S(C.Npc(m.State,id),"status")==expected,"door decision established "+expected);
            Apply(m,"rescue_departure","begin_rescue");
            Check(D.S(C.Npc(m.State,id),"status")==expected,"rescue departure keeps housing choice "+id+"/"+choice);
            if(expected!="resident")
            {
                // Inspect the authored placement before the normalizer is invoked by the real integration hook.
                C.Npc(m.State,id)["location"]=id=="nina"?"upper_route":id=="lev"?"kitchen_post":"hall_radio";
                Check(Escorted(m.State,C.Npc(m.State,id)),"outside/isolated helper can keep a supervised operation position "+id+"/"+choice);
            }
            Apply(m,"bunker_entrance","reach_bunker");
            Check(D.S(C.Npc(m.State,id),"status")==expected,"bunker arrival keeps housing choice "+id+"/"+choice);
            Apply(m,"rescue_return","return_with_three");
            Check(D.S(C.Npc(m.State,id),"status")==expected,"rescue return keeps housing choice "+id+"/"+choice);
            if(expected!="resident")Check(D.S(C.Npc(m.State,id),"location")== (expected=="isolated"?"storage":"outside"),"return restores agreed placement "+id+"/"+choice);
            if(id=="nina")
            {Apply(m,"nina_injury","treat_nina");Check(D.S(C.Npc(m.State,id),"status")==expected,"medical care does not admit Nina");Check(D.F(C.Npc(m.State,id),"health")==55,"medical effects remain applied");}
            Apply(m,"morning_recovery","redistribute_after_rescue");
            Check(D.S(C.Npc(m.State,id),"status")==expected,"morning recovery preserves agreement "+id+"/"+choice);
            if(id=="pavel")
            {Apply(m,"pavel_exile","expel_pavel");Restore(m.State,"morning_recovery","redistribute_after_rescue");Check(D.S(C.Npc(m.State,id),"status")=="refused"&&D.S(C.Npc(m.State,id),"location")=="covered_shelter","Pavel exile is never undone by saved agreement");}
        }
    }
    static void ExplicitAdmissionAndMigration()
    {
        var m=Fresh();Door(m,"nina","door_supply");Capture(m.State);
        C.Npc(m.State,"nina")["status"]="resident";Capture(m.State);Restore(m.State,"rescue_departure","begin_rescue");
        Check(D.S(C.Npc(m.State,"nina"),"status")=="outside","an incidental resident patch cannot replace recorded outside agreement");
        Door(m,"nina","door_admit");Apply(m,"rescue_departure","begin_rescue");
        Check(D.S(C.Npc(m.State,"nina"),"status")=="resident","explicit admission can replace outside agreement");

        var old=Fresh();C.Npc(old.State,"nina")["status"]="isolated";C.Npc(old.State,"nina")["location"]="storage";
        Capture(old.State);Apply(old,"rescue_departure","begin_rescue");Apply(old,"rescue_return","return_with_three");
        Check(D.S(C.Npc(old.State,"nina"),"status")=="isolated","old pre-operation save migrates from actual placement");
        var late=Fresh();F(late)["mainline_rescue_started"]=true;F(late)["mainline_operation_active"]=true;C.M(late.State,"mainline_state")["stage"]="bunker_entrance";
        string before=Json.Stringify(C.Npc(late.State,"nina"));Capture(late.State);Restore(late.State,"rescue_return","return_with_three");
        Check(!F(late).ContainsKey("residence_agreement_nina")&&Json.Stringify(C.Npc(late.State,"nina"))==before,"old in-operation save is not guessed from already overwritten status");
        var completed=Fresh();C.M(completed.State,"mainline_state")["stage"]="denis_after";
        Capture(completed.State);Check(!F(completed).ContainsKey("residence_agreement_nina"),"old post-operation save is not guessed without started flag");
        var cooperation=Fresh();Door(cooperation,"nina","door_refuse");
        Apply(cooperation,"early_facts","contact_nina");Apply(cooperation,"rescue_departure","begin_rescue");
        Check(D.S(C.Npc(cooperation.State,"nina"),"status")=="outside","renewed cooperation after refusal never silently admits Nina");

        var returned=Fresh();Door(returned,"nina","door_supply");Capture(returned.State);
        string save="reports/design-review-2026-10-12/residence-tests/agreement.save.json";
        Check(returned.SaveGame(save),"agreement scalars pass real save validation");var loaded=Fresh();Check(loaded.LoadGame(save),"agreement restores through real save loader");
        Apply(loaded,"rescue_departure","begin_rescue");Apply(loaded,"rescue_return","return_with_three");
        Check(D.S(C.Npc(loaded.State,"nina"),"status")=="outside","save/load retains non-resident agreement");
    }
    static void LateReplies()
    {
        var m=Fresh();var authored=CharacterStorySystem.Definition(m.State,m.Content,"nina");
        var original=C.L(authored,"scenes").Select(D.Map).First(s=>D.S(s,"id")=="nina_04");
        string unchanged=Json.Stringify(original);C.Npc(m.State,"mark")["status"]="dead";
        var late=Scene(m.State,"nina",original);var listen=C.L(late,"choices").Select(D.Map).First(c=>D.S(c,"id")=="listen");
        Check(!D.S(listen,"text").Contains("каждого отдельно")&&!D.S(listen,"npc_reply").Contains("не подсказывайте ему"),"Nina never promises a new interview with dead Mark");
        Check(D.S(late,"opening").Contains("Марк погиб")&&D.S(listen,"npc_reply").ToLowerInvariant().Contains("запис"),"Nina explains the remaining source after Mark death");
        Check(Json.Stringify(original)==unchanged,"late scene does not mutate shared authored content");
        Check(Json.Stringify(C.M(listen,"effects"))==Json.Stringify(C.M(C.L(original,"choices").Select(D.Map).First(c=>D.S(c,"id")=="listen"),"effects")),"late scene preserves existing effects");
        foreach(string topic in new[]{"mark","followup_04"})
        {string reply=Topic(m.State,"nina",topic,"Спросите его снова");Check(reply.Contains("погиб")&&!reply.Contains("Спросите его снова"),"Nina late topic uses retained evidence: "+topic);}
        C.Npc(m.State,"mark")["status"]="resident";Check(Json.Stringify(Scene(m.State,"nina",original))==unchanged,"living Mark retains authored scene");
        Check(Topic(m.State,"nina","mark","Спросите его снова")=="Спросите его снова","living Mark keeps the authored topic");

        string oldReply=D.S(C.L(C.M(C.M(C.M(m.Content,"narrative"),"characters"),"vera"),"topics").Select(D.Map).First(t=>D.S(t,"id")=="bunker"),"reply");
        Check(Topic(m.State,"vera","bunker",oldReply)==oldReply,"before rescue Vera keeps the original obligation");
        foreach(string id in new[]{"denis","mikhail","olga"})MainlineSystem.UpdatePerson(m.State,id,C.Obj("status","resident","location","infirmary"));
        F(m)["mainline_three_rescued"]=true;string revised=Topic(m.State,"vera","bunker",oldReply);
        Check(revised.Contains("Сергей")&&revised.Contains("Раиса")&&!revised.Contains("Денис, Михаил, Ольга, Сергей, Раиса"),"Vera names only the two remaining people after rescue");
        Check(revised.Contains("не обещали")&&revised.Contains("раци"),"Vera preserves limited promise and working radio");
        foreach(string topic in new[]{"followup_04","followup_05"})Check(Topic(m.State,"vera",topic,"старый список").Contains("Сергей")&&Topic(m.State,"vera",topic,"старый список").Contains("Раиса"),"Vera followup names the remaining people: "+topic);
        Check(Topic(m.State,"vera","unrelated","authored reply")=="authored reply","unrelated topic stays authored");
        F(m)["mainline_enabled"]=false;Check(Topic(m.State,"vera","bunker",oldReply)==oldReply,"legacy campaign reply remains unchanged");
    }
    public static int Main()
    {
        try{Participation();ExplicitAdmissionAndMigration();LateReplies();}catch(Exception ex){failures++;Console.WriteLine(ex);}
        Console.WriteLine("Residence agreements: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
