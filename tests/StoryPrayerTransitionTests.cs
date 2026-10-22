using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AfterTheKnock;

public static class StoryPrayerTransitionTests
{
    static int checks,failures;
    static readonly List<string> dirs=new List<string>();
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> F(GameModel m)=>C.M(m.State,"flags");
    static GameModel Fresh(bool story=true)
    {
        string dir=Path.Combine(Path.GetTempPath(),"prayer-transition-"+Guid.NewGuid().ToString("N"));dirs.Add(dir);
        var m=new GameModel(GameContent.Load("Assets/StreamingAssets"),dir);m.NewGame();
        m.Content["events"]=new List<object>();m.Content["horror"]=C.Obj("enabled",false);
        m.Perform("opening_start",C.Obj("manual_cycle",true,"story_progression",story,"record_episodes",true));m.Perform("mainline_start");
        F(m)["opening_complete"]=true;F(m)["opening_prologue_finished"]=true;F(m)["cycle_phase"]="evening";F(m)["energy_day"]=3;F(m)["generator_started"]=true;
        m.State["day"]=3;m.State["minute"]=980;m.State["visitor"]="";m.State["pending_event"]=C.Obj();m.State["tasks"]=new List<object>();
        m.State["generator"]=100d;C.M(m.State,"mainline_state")["stage"]="early_facts";
        foreach(string resource in C.M(m.State,"resources").Keys.ToList())C.M(m.State,"resources")[resource]=100d;
        var vera=C.Npc(m.State,"vera");vera["status"]="resident";vera["location"]="kitchen";vera["health"]=100d;vera["fatigue"]=0d;vera["trust"]=100d;
        return m;
    }
    static void PrayerTaskFeedback()
    {
        // Discover the presentation seam at runtime so the original missing
        // behavior fails an assertion, while this core-only suite still compiles.
        var feedback=typeof(D).Assembly.GetType("AfterTheKnock.StoryPrayerNightFeedback");
        Check(feedback!=null,"prayer night controls describe the actual story transition");if(feedback==null)return;
        Func<string,object[],object> call=(name,args)=>feedback.GetMethod(name).Invoke(null,args);
        var m=Fresh();C.M(m.State,"mainline_state")["stage"]="bunker_windows";
        Check(m.Perform("assign",C.Obj("npc","vera","task","cook","room","kitchen")).Ok,"real evening cooking starts");
        var plan=m.StoryProgressionSnapshot();Check(D.S(plan,"kind")=="tasks"&&D.B(plan,"can_advance"),"snapshot exposes completion of cooking, not night");
        Check((string)call("ActionLabel",new object[]{true,plan})=="Завершить поручения","prayer button does not promise night while cooking is unfinished");
        string action=(string)call("Action",new object[]{true,plan});int now=C.Now(m.State),serial=D.I(F(m),"story_transition_index");double energy=m.Energy;
        var result=m.Perform(action);Check(result.Ok&&C.Now(m.State)==now&&m.Phase()=="Вечер"&&m.Energy==energy,"one prayer click completes work without starting night or charging energy");
        Check(C.L(m.State,"tasks").Count==0&&D.I(F(m),"story_transition_index")==serial+1,"only one explicit transition completes the actual assignment");
        string notice=(string)call("ResultMessage",new object[]{true,plan,m.Phase(),result.Message});
        Check(notice==result.Message&&notice.Contains("Поручения завершены")&&!notice.Contains("прерван"),"successful cooking is reported as completed work");
        var next=m.StoryProgressionSnapshot();Check(!D.B(next,"can_advance")&&D.S(next,"problem").Contains("сюжетное дело"),"completing cooking retains the real story gate");
        Check((string)call("Action",new object[]{true,next})=="read_book"&&!m.Perform("read_book").Ok,"a second explicit click still checks the night and story gates");
        var preparation=Fresh();F(preparation)["story_prayer_flow"]=true;
        Check(preparation.Perform("assign",C.Obj("npc","vera","task","cook","room","kitchen")).Ok,"cooking can coexist with unfinished night preparation");
        var taskPlan=preparation.StoryProgressionSnapshot();
        Check(preparation.Perform((string)call("Action",new object[]{true,taskPlan})).Ok&&preparation.Phase()=="Вечер","task completion does not implicitly complete physical night preparation");
        Check(!D.B(preparation.StoryProgressionSnapshot(),"can_advance")&&!preparation.Perform("read_book").Ok,"the next explicit night choice retains the prayer preparation gate");
        Check((string)call("ActionLabel",new object[]{false,plan})=="Начать ночную смену · к 20:00","legacy night caption keeps its actual clock");
        Check(((string)call("ResultMessage",new object[]{false,plan,"Вечер","ok"})).Contains("прерван"),"legacy interrupted night retains its result");
    }
    static void RuntimeNarrative()
    {
        var story=Fresh();var legacy=Fresh(false);
        foreach(var m in new[]{story,legacy})
        {
            m.State["day"]=2;m.State["minute"]=480;F(m)["cycle_phase"]="morning";
            C.Npc(m.State,"mark")["status"]="outside";F(m)["mainline_contact_mark"]=false;
        }
        string objective=MainlineSystem.Objective(story.State,MainlineSystem.Stage(story.State,story.Content));
        Check(!objective.Contains("20:00")&&objective.Contains("смен"),"story objective names an explicit phase boundary");
        Check(MainlineSystem.Objective(legacy.State,MainlineSystem.Stage(legacy.State,legacy.Content)).Contains("20:00"),"legacy objective retains its timed appointment");
        foreach(var m in new[]{story,legacy})
        {
            C.M(C.M(m.State,"campaign_state"),"outcomes")["lev"]="admit";
            C.M(m.State,"campaign_state")["outcome_day_lev"]=1;C.M(m.State,"campaign_state")["outcome_at_lev"]=1200;
            F(m)["first_morning_observed"]=false;MorningAftermathSystem.Tick(m.State);
        }
        Check(!D.S(F(story),"first_morning_vera_line").Contains("двадцать минут"),"story first-morning rest does not promise minute waiting");
        Check(D.S(F(legacy),"first_morning_vera_line").Contains("двадцать минут"),"legacy first-morning rest retains its actual duration");
        Check(!MainlineSystem.RecordGuestDecision(story.State,"mark","door_refuse").Contains("полчаса"),"story guest refusal does not charge a nonexistent half hour");
        Check(MainlineSystem.RecordGuestDecision(legacy.State,"mark","door_refuse").Contains("полчаса"),"legacy guest negotiation retains its actual duration");
        foreach(var m in new[]{story,legacy})F(m)["mainline_host_waiting"]=true;
        var result=story.Perform("mainline_host_defer");Check(result.Ok&&!result.Message.Contains("срок договора продолжает идти"),"story host deferral does not invent an expiring deadline");
        result=legacy.Perform("mainline_host_defer");Check(result.Ok&&result.Message.Contains("срок договора продолжает идти"),"legacy host deferral keeps its timer warning");
        var content=D.Map(Json.Parse(File.ReadAllText("Assets/StreamingAssets/mainline.json")));
        var decision=C.L(content,"stages").Select(D.Map).First(s=>D.S(s,"id")=="denis_decision");
        string invitation=D.S(C.L(decision,"actions").Select(D.Map).First(a=>D.S(a,"id")=="invite_denis"),"result");
        Check(!invitation.Contains("До двух")&&invitation.Contains("до возвращения"),"Denis hears the agreed return boundary");
        string memory=File.ReadAllText("Assets/StreamingAssets/house-memory.json");
        Check(!memory.Contains("В записи указан отдельный лист и срок")&&!memory.Contains("оговорённый срок и фонарь"),"lantern memory records the fulfilled condition without inventing a deadline");
    }
    public static int Main()
    {
        try{PrayerTaskFeedback();RuntimeNarrative();}catch(Exception e){failures++;Console.WriteLine(e);}
        finally{foreach(string dir in dirs)if(Directory.Exists(dir))Directory.Delete(dir,true);}
        Console.WriteLine("Story prayer transition: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
