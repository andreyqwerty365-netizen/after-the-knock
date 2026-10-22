using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class MainlinePlaythroughTests
{
    static int checks, failures;
    sealed class Run
    {
        public GameModel Model;
        public string Name;
        public bool Synthetic;
        public bool Alternate, RetryTrial, Retried;
        public int AlternateChoices;
        public int Steps, Jobs, Saves;
        public HashSet<int> Worked = new HashSet<int>();
        public HashSet<string> Saved = new HashSet<string>();
        public List<string> Trace = new List<string>();
    }
    static void Check(bool ok, string label) { checks++; if (!ok) { failures++; Console.WriteLine("FAIL: " + label); } }
    static Dictionary<string,object> F(GameModel m) { return C.M(m.State,"flags"); }
    static string Summary(GameModel m)
    {
        return "day="+D.I(m.State,"day")+" minute="+D.I(m.State,"minute")+" stage="+D.S(C.M(m.State,"mainline_state"),"stage")
            +" visitor="+D.S(m.State,"visitor")+" ending="+D.S(m.State,"ending")+" stock="+Json.Stringify(C.M(m.State,"resources"));
    }
    static bool Do(Run run,string action,Dictionary<string,object> args=null)
    {
        var result=run.Model.Perform(action,args);
        run.Trace.Add(action+" "+Json.Stringify(args??C.Obj())+" => "+result.Ok+" "+result.Message.Replace('\n',' ') + " | "+Summary(run.Model));
        if (!result.Ok) run.Trace.Add("FAILED SNAPSHOT "+Json.Stringify(run.Model.MainlineSnapshot()));
        return result.Ok;
    }
    static bool Require(Run run,string action,Dictionary<string,object> args=null)
    { bool ok=Do(run,action,args);Check(ok,run.Name+" opening/house action "+action);return ok; }
    public static int Main()
    {
        Directory.CreateDirectory("tests/artifacts/mainline");
        try { Play("synthetic-clock",true); Play("real-wait-household",false); Play("alternate-choices",false,true); Play("missed-trial-recovery",false,false,true); }
        catch(Exception error) { Check(false,"Unexpected playthrough error: "+error); }
        Console.WriteLine("Mainline playthrough: "+checks+" checks; "+failures+" failures");
        return failures==0?0:1;
    }
    static void Play(string name,bool synthetic,bool alternate=false,bool retryTrial=false)
    {
        var run=new Run { Name=name,Synthetic=synthetic,Alternate=alternate,RetryTrial=retryTrial,Model=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline/"+name+"-profile") };
        run.Model.NewGame();
        try
        {
            if(!Opening(run))return;
            if(synthetic)foreach(string resource in new[]{"food","water","medicine","fuel","materials","ammo"})C.M(run.Model.State,"resources")[resource]=500d;
            while(run.Steps++<180 && D.S(run.Model.State,"ending")=="")
            {
                if(!Guests(run))break;
                var stage=run.Model.MainlineSnapshot();string id=D.S(stage,"id");
                if(id==""){Check(false,name+" has a current scene");break;}
                if(!synthetic && !D.B(F(run.Model),"mainline_operation_active") && D.I(run.Model.State,"day")<14
                    && D.I(run.Model.State,"minute")>=480 && D.I(run.Model.State,"minute")<980)
                {if(!Household(run))break;stage=run.Model.MainlineSnapshot();}
                if(run.RetryTrial&&!run.Retried&&id=="lantern_deliver")
                {
                    run.Retried=true;int deadline=D.I(F(run.Model),"mainline_trial_deadline");
                    if(!Require(run,"mainline_host_defer"))break;
                    while(C.Now(run.Model.State)<=deadline)
                    {
                        string phase=TimeCycleSystem.Phase(run.Model.State);
                        if(phase=="morning"){if(!Require(run,"sleep_until",C.Obj("target","evening")))break;}
                        else if(phase=="evening"){if(!Require(run,"read_book"))break;}
                        else if(deadline-C.Now(run.Model.State)>360){if(!Require(run,"sleep_until",C.Obj("target","morning")))break;}
                        else if(!Require(run,"wait",C.Obj("minutes",deadline-C.Now(run.Model.State)+1)))break;
                        if(!Guests(run))break;
                    }
                    string before=Json.Stringify(run.Model.State);bool accepted=Do(run,"mainline_action",C.Obj("stage",id,"action","deliver_journal_page","room",D.S(stage,"room")));
                    Check(!accepted&&before==Json.Stringify(run.Model.State),name+" rejects the missed delivery atomically");stage=run.Model.MainlineSnapshot();
                }
                if(id=="early_facts"){foreach(string person in new[]{"lev","nina"})foreach(var clue in MainlineSystem.ClueOptions(run.Model.State,stage,person))if(!D.B(F(run.Model),D.S(clue,"flag")))Require(run,"mainline_clue",C.Obj("npc",person,"clue",D.S(clue,"id"),"room",D.S(C.Npc(run.Model.State,person),"location"))); if(D.B(F(run.Model),"mainline_clue_lev")&&D.B(F(run.Model),"mainline_clue_nina"))Require(run,"mainline_compare",C.Obj("room","infirmary")); stage=run.Model.MainlineSnapshot();}
                var available=C.L(stage,"actions").Select(D.Map).Where(a=>D.B(a,"available")).ToList();
                var choice=run.Alternate?available.LastOrDefault():available.FirstOrDefault();
                if(run.Alternate&&available.Count>1)run.AlternateChoices++;
                if(choice==null)
                {
                    if(synthetic) { if(!Seek(run,stage))break; }
                    else
                    {
                        if(D.B(F(run.Model),"mainline_operation_active")) { Blocked(run,stage);break; }
                        var waiting=C.L(stage,"actions").Select(D.Map).First(a=>!D.B(a,"after_deadline"));
                        int today=D.I(run.Model.State,"day"),at=D.I(run.Model.State,"minute");
                        int requiredDay=Math.Max(D.I(stage,"day_min",1),D.I(waiting,"at_day",1));
                        bool laterToday=requiredDay<=today
                            && D.I(waiting,"at_minute",D.B(stage,"night_only")?1200:480)>at;
                        if(requiredDay>today && TimeCycleSystem.Phase(run.Model.State)=="evening")
                        {if(!Require(run,"read_book"))break;}
                        else if(requiredDay>today && TimeCycleSystem.Phase(run.Model.State)=="morning")
                        {if(!Require(run,"sleep_until",C.Obj("target","evening")))break;}
                        else if((at>=1200||at<480)&&!laterToday)
                        {if(!Require(run,"sleep_until",C.Obj("target","morning")))break;}
                        else if(!Do(run,"mainline_wait")){Blocked(run,stage);break;}
                    }
                    continue;
                }
                if(id=="after_round")Check(D.S(run.Model.State,"ending")==""&&D.B(stage,"world_host"),name+" final knock remains pending until an explicit door answer");
                if(id=="dated_evidence")
                {
                    var proof=C.Obj("stage",id,"action",D.S(choice,"id"),"room","radio");
                    if(!Require(run,"story_evolution_begin",proof))break;
                    string[] documents={"journal","order","report","reply"};
                    for(int n=0;n<documents.Length;n++){proof["document"]=documents[n];proof["slot"]=n;Require(run,"story_evolution_inspect",proof);Require(run,"story_evolution_place",proof);}
                    proof["answer"]="old_and_known";if(!Require(run,"story_evolution_conclude",proof))break;
                }
                if(!Do(run,"mainline_action",C.Obj("stage",id,"action",D.S(choice,"id"),"room",D.S(choice,"room",D.S(stage,"room")))))
                {Blocked(run,stage);break;}
                Check(D.S(C.M(run.Model.State,"mainline_state"),"stage")!=id || D.B(choice,"finish"),name+" advances "+id);
                Observe(run,id);
            }
            Check(D.S(run.Model.State,"ending")=="mainline_round",name+" reaches the canonical limited victory; "+Summary(run.Model));
            if(D.S(run.Model.State,"ending")=="mainline_round")Final(run);
            if(!synthetic)Check(run.Jobs>=8,name+" uses actual daily supply jobs without resource seeding");
            if(run.Alternate)Check(run.AlternateChoices==5,name+" plays every authored alternative narrative decision");
            if(run.RetryTrial)Check(run.Retried&&D.B(F(run.Model),"mainline_trial_retried")&&D.B(F(run.Model),"mainline_lantern_received"),name+" earns the lantern after renewing the missed trial");
            run.Trace.Add("FINAL "+Summary(run.Model));
        }
        finally
        {
            File.WriteAllLines("tests/artifacts/mainline/"+name+".trace.txt",run.Trace);
            Console.WriteLine("PLAYTHROUGH "+name+": steps="+run.Steps+" jobs="+run.Jobs+" saves="+run.Saves+" "+Summary(run.Model));
        }
    }
    static bool Opening(Run run)
    {
        if(!Require(run,"opening_start",C.Obj("manual_cycle",true))||!Require(run,"mainline_start"))return false;
        foreach(string action in new[]{"pin","turn","turn","slide"})
            if(!Require(run,"prologue_latch",C.Obj("operation",action,"delta",55)))return false;
        if(!Require(run,"prologue_open",C.Obj("delta",55))||!Require(run,"prologue_tune",C.Obj("value",.64))
            ||!Require(run,"prologue_signal",C.Obj("seconds",1.5))||!Require(run,"prologue_reply")||!Require(run,"opening_arrive"))return false;
        if(!Require(run,"conversation_question",C.Obj("npc","vera","topic","sit"))||!Require(run,"conversation_question",C.Obj("npc","vera","topic","plan")))return false;
        foreach(string action in new[]{"opening_check_water","opening_check_fuel","opening_generator_start","opening_bunker_contact","radio","window"})if(!Require(run,action))return false;
        if(!Require(run,"window_close",C.Obj("view","window"))||!Require(run,"window_close",C.Obj("view","neighbor")))return false;
        if(!Require(run,"ration",C.Obj("mode","economy"))||!Require(run,"opening_prepare",C.Obj("watch","player"))||!Require(run,"read_book"))return false;
        if(!Guests(run))return false;
        if(D.S(C.Npc(run.Model.State,"lev"),"status")!="resident")return false;
        if(!Require(run,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"})))return false;
        if(D.I(run.Model.State,"minute")<1320 && !Require(run,"wait",C.Obj("minutes",1320-D.I(run.Model.State,"minute"))))return false;
        if(!Guests(run)||!Require(run,"sleep_until",C.Obj("target","morning")))return false;
        Check(D.B(F(run.Model),"opening_complete")&&D.I(run.Model.State,"day")==2,run.Name+" starts mainline after the real first morning");
        Check(D.S(C.Npc(run.Model.State,"nina"),"status")=="resident",run.Name+" admits Nina during the first night");
        return true;
    }
    static bool Guests(Run run)
    {
        if(D.S(run.Model.State,"visitor")=="")return true;
        string id=D.S(run.Model.State,"visitor");
        Check(new[]{"lev","nina","mark","pavel"}.Contains(id),run.Name+" only meets a canonical newcomer "+id);
        return Require(run,"door_admit");
    }
    static bool Seek(Run run,Dictionary<string,object> stage)
    {
        var m=run.Model;int day=Math.Max(D.I(m.State,"day"),D.I(stage,"day_min",1));
        int minute=day>D.I(m.State,"day")?(D.B(stage,"night_only")?1200:480):D.I(m.State,"minute");
        if(D.B(stage,"night_only")&&minute>=480&&minute<1200)minute=1200;
        var first=C.L(stage,"actions").Select(D.Map).First();
        day=Math.Max(day,D.I(first,"at_day",day));minute=Math.Max(minute,D.I(first,"at_minute",minute));
        int target=(day-1)*1440+minute;
        if(target<=C.Now(m.State)){Blocked(run,stage);return false;}
        m.State["day"]=target/1440+1;m.State["minute"]=target%1440;
        F(m)["cycle_phase"]=minute>=1200||minute<480?"night":minute>=980?"evening":"morning";
        m.CampaignStatus();EventSystem.Tick(m.State,m.Content,false);return true;
    }
    static bool Household(Run run)
    {
        var m=run.Model;int day=D.I(m.State,"day");if(!run.Worked.Add(day))return true;
        if(!Require(run,"sleep_until",C.Obj("target","evening")))return false;
        var stock=C.M(m.State,"resources");
        if(D.F(m.State,"generator")<45 && D.F(stock,"materials")>=2 && D.F(stock,"fuel")>=1)
            if(!Require(run,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"})))return false;
        var jobs=m.DayJobs().Where(j=>C.M(j,"reward").ContainsKey("food")||C.M(j,"reward").ContainsKey("water"))
            .OrderBy(j=>C.M(j,"reward").ContainsKey("water")?D.F(stock,"water")/.5:D.F(stock,"food")/.385).ToList();
        if(jobs.Count>0 && D.I(jobs[0],"duration",180)<=1200-D.I(m.State,"minute"))
        {if(!Require(run,"day_job",C.Obj("id",D.S(jobs[0],"id"))))return false;run.Jobs++;}
        return true;
    }
    static void Blocked(Run run,Dictionary<string,object> stage)
    {
        string blockers=string.Join(" | ",C.L(stage,"actions").Select(D.Map).Select(a=>D.S(a,"id")+": "+D.S(a,"problem")));
        Check(false,run.Name+" blocker at "+D.S(stage,"id")+": "+blockers);
        run.Trace.Add("BLOCKER "+blockers+" "+Summary(run.Model));
    }
    static void Observe(Run run,string justFinished)
    {
        var m=run.Model;
        if(justFinished=="bunker_windows")Check(D.I(F(m),"opening_bunker_contact_count")==2,run.Name+" keeps exactly two true radio windows");
        if(justFinished=="rescue_return")
        {
            Check(D.I(m.State,"day")==14&&D.I(m.State,"minute")==108,run.Name+" returns at 01:48");
            Check(D.I(F(m),"mainline_protection_until")==13*1440+1200,run.Name+" earns protection until day 14 20:00");
        }
        if(justFinished=="pavel_exile")Check(D.I(m.State,"minute")<480&&D.I(F(m),"mainline_pavel_protection_until")==13*1440+1200,run.Name+" expels Pavel in darkness with protection intact");
        if(new[]{"early_facts","vera_pharmacy","mark_departure","mark_return","mark_quarantine","mark_body","mark_confirm","rescue_contract","rescue_return","pavel_exile"}.Contains(justFinished)&&run.Saved.Add(justFinished))
        {
            string path="tests/artifacts/mainline/"+run.Name+"-"+justFinished+".json";
            Check(m.SaveGame(path),run.Name+" saves after "+justFinished);
            var loaded=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline/"+run.Name+"-restored");loaded.NewGame();
            bool ok=loaded.LoadGame(path);Check(ok,run.Name+" loads after "+justFinished);
            if(ok){Check(D.S(loaded.MainlineSnapshot(),"id")==D.S(m.MainlineSnapshot(),"id"),run.Name+" resumes the same next stage");run.Model=loaded;run.Saves++;}
        }
    }
    static void Final(Run run)
    {
        var m=run.Model;var actors=m.Entities();
        foreach(string id in new[]{"denis","mikhail","olga"})Check(D.S(ModernizationSystem.Entity(m.State,id),"status")=="resident",run.Name+" rescues "+id);
        foreach(string id in new[]{"sergey","raisa"})Check(D.S(ModernizationSystem.Entity(m.State,id),"status")=="bunker"&&D.F(ModernizationSystem.Entity(m.State,id),"health")>0,run.Name+" leaves "+id+" alive in the bunker");
        Check(actors.Count(C.IsResident)+1==7,run.Name+" ends with seven people in the house including the hero");
        Check(D.S(C.Npc(m.State,"mark"),"status")=="dead",run.Name+" records Mark's death");
        Check(D.S(C.Npc(m.State,"pavel"),"status")=="refused",run.Name+" excludes living Pavel from house tasks");
        Check(D.F(C.Npc(m.State,"nina"),"health")>0&&D.F(C.Npc(m.State,"nina"),"health")<100&&D.B(F(m),"mainline_nina_recovery_needed"),run.Name+" preserves Nina's injury");
        Check(D.B(F(m),"mainline_post_two_no_attack")&&D.B(F(m),"mainline_earned_rest_enforced"),run.Name+" has no attack when 02:00 passes");
        Check(D.I(m.State,"day")==14&&D.I(m.State,"minute")==1200,run.Name+" starts the next round exactly at 20:00");
        Check(run.Trace.Count(line=>line.StartsWith("mainline_action {\"stage\":\"after_round\"",StringComparison.Ordinal))==1,
            run.Name+" completes the final knock through exactly one explicit door answer");
        string save="tests/artifacts/mainline/"+run.Name+"-completed.json";Check(m.SaveGame(save),run.Name+" saves the finished chapter");
        var loaded=new GameModel(GameContent.Load("Assets/StreamingAssets"),"tests/artifacts/mainline/"+run.Name+"-finished-restored");loaded.NewGame();
        Check(loaded.LoadGame(save)&&D.S(loaded.State,"ending")=="mainline_round",run.Name+" reloads the canonical completed ending");
    }
}
