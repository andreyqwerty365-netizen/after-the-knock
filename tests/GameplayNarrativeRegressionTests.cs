using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AfterTheKnock;

public static class GameplayNarrativeRegressionTests
{
    const string Root="tests/artifacts/gameplay-fixes-20261011/narrative";
    static int checks,failures;
    static readonly List<string> trace=new List<string>();
    static void Check(bool value,string label){checks++;trace.Add((value?"PASS ":"FAIL ")+label);if(!value){failures++;Console.WriteLine("FAIL: "+label);}}
    static GameModel Fresh(Dictionary<string,object> content,string id)
    {
        var m=new GameModel(content,Root+"/profile");m.NewGame();m.State["minute"]=980;
        var npc=ModernizationSystem.Entity(m.State,id);npc["status"]="resident";npc["location"]="kitchen";npc["fatigue"]=20d;
        return m;
    }
    static Dictionary<string,object> Flags(GameModel m)=>C.M(m.State,"flags");
    static bool Offered(GameModel m,string id,string topic)=>NarrativeSystem.Topics(m.State,m.Content,id).Any(t=>D.S(t,"id")==topic);
    static Dictionary<string,object> Current(GameModel m,string id)
    {
        var method=typeof(NarrativeSystem).GetMethod("CurrentDialogue",BindingFlags.Public|BindingFlags.Static);
        return method==null?C.M(ModernizationSystem.Entity(m.State,id),"current_dialogue"):D.Map(method.Invoke(null,new object[]{m.State,m.Content,id}));
    }
    static string Text(GameModel m,string id)
    {
        var method=typeof(NarrativeSystem).GetMethod("CurrentText",BindingFlags.Public|BindingFlags.Static);
        return method==null?D.S(Current(m,id),"text",NarrativeSystem.Greeting(m.State,m.Content,id)):Convert.ToString(method.Invoke(null,new object[]{m.State,m.Content,id}));
    }
    static void Answer(GameModel m,string id,string topic){Check(D.B(NarrativeSystem.Answer(m.State,m.Content,id,topic),"ok"),id+" answer "+topic+" succeeds");}
    static void ManualCycle(GameModel m,string phase){TimeCycleSystem.Begin(m.State,m.Content);Flags(m)["cycle_phase"]=phase;}
    static void Preparation(GameModel m)
    {foreach(string flag in new[]{"opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported"})Flags(m)[flag]=true;}
    static void InitialChoices(Dictionary<string,object> content)
    {
        var m=Fresh(content,"vera");Answer(m,"vera","plan");
        Check(Offered(m,"vera","rest_offer")&&Offered(m,"vera","keep_moving"),"Vera initial answers remain available before preparation");
        Preparation(m);
        Check(!Offered(m,"vera","rest_offer")&&!Offered(m,"vera","keep_moving"),"completed preparation closes initial Vera choices");
        Check(!D.B(NarrativeSystem.Answer(m.State,m.Content,"vera","keep_moving"),"ok"),"obsolete Vera choice cannot be invoked directly");
        Check(D.B(Flags(m),"conversation_heard_vera_plan"),"preparation preserves the heard plan");
        Flags(m)["opening_profile"]=true;OpeningSystem.FirstNightFailure(m.State);
        Check(!D.B(Flags(m),"generator_started")&&D.B(Flags(m),"opening_arrival_reported"),"real first-night failure stops the engine but keeps the arrival report");
        Check(!Offered(m,"vera","rest_offer")&&!Offered(m,"vera","keep_moving"),"a stopped engine never reopens the reported initial Vera choices");
        string stopped=Json.Stringify(m.State);
        Check(!D.B(NarrativeSystem.Answer(m.State,m.Content,"vera","keep_moving"),"ok")&&Json.Stringify(m.State)==stopped,"direct obsolete Vera choice remains rejected after the first-night failure");
        m=Fresh(content,"vera");Answer(m,"vera","plan");m.State["day"]=2;
        Check(!Offered(m,"vera","rest_offer")&&!Offered(m,"vera","keep_moving"),"Vera initial choice does not survive into day two");
        m=Fresh(content,"vera");Answer(m,"vera","plan");Answer(m,"vera","keep_moving");Preparation(m);
        Check(!Offered(m,"vera","settled"),"completed preparation closes the initial task promise");
        Flags(m)["opening_profile"]=true;OpeningSystem.FirstNightFailure(m.State);
        Check(!Offered(m,"vera","settled"),"a stopped engine never reopens the reported initial task promise");
        Check(m.SaveGame(Root+"/reported-stopped.json"),"reported preparation with a stopped engine saves");var stoppedReload=Fresh(content,"vera");
        Check(stoppedReload.LoadGame(Root+"/reported-stopped.json")&&!Offered(stoppedReload,"vera","settled"),"legacy load does not reopen the reported preparation promise");
        Flags(m)["story_done_vera_vera_01"]=true;
        Check(Offered(m,"vera","followup_02"),"initial scope does not hide a personal story followup");
    }
    static void LevGuidance(Dictionary<string,object> content)
    {
        var m=Fresh(content,"lev");Flags(m)["lev_guide_admitted"]=true;
        Check(Offered(m,"lev","generator_repair"),"repair teaching remains available before it is heard");
        Flags(m)["lev_generator_guidance_heard"]=true;
        Check(!Offered(m,"lev","generator_repair"),"legacy automatic guidance suppresses repeated repair teaching");
        var method=typeof(NarrativeSystem).GetMethod("RememberGeneratorGuidance",BindingFlags.Public|BindingFlags.Static);
        if(method!=null)method.Invoke(null,new object[]{m.State});
        Check(D.B(Flags(m),"conversation_heard_lev_generator_repair"),"automatic guidance records the question memory");
        m=Fresh(content,"lev");Flags(m)["lev_guide_admitted"]=true;Flags(m)["generator_repaired"]=true;
        Check(!Offered(m,"lev","generator_repair"),"completed generator repair closes the first lesson");
        Check(!D.B(NarrativeSystem.Answer(m.State,m.Content,"lev","generator_repair"),"ok"),"completed generator repair rejects direct first lesson");
        string line=NarrativeSystem.Greeting(m.State,m.Content,"lev");
        Check(!line.Contains("Спасибо, что пустили")&&!line.Contains("покажу, куда смотреть"),"repaired generator receives a current Lev greeting");
        m.State["generator"]=0d;Flags(m)["generator_failed"]=true;
        Check(!NarrativeSystem.Greeting(m.State,m.Content,"lev").Contains("работающему двигателю"),"later generator failure does not reuse the repaired greeting");
    }
    static void Guards(Dictionary<string,object> content)
    {
        var m=Fresh(content,"lev");ManualCycle(m,"night");Flags(m)["lev_guide_admitted"]=true;Flags(m)["lev_generator_guidance_heard"]=true;
        var topics=NarrativeSystem.Topics(m.State,m.Content,"lev");
        Check(topics.Count>0&&topics.All(t=>new[]{"generator_repair","first_night","world"}.Contains(D.S(t,"id"))),"night exposes only the Lev guidance exception");
        Check(topics.Any(t=>D.B(t,"contextual")),"allowed night question is immediately visible as contextual");
        string before=Json.Stringify(m.State);
        Check(!D.B(NarrativeSystem.Answer(m.State,m.Content,"lev","work"),"ok")&&Json.Stringify(m.State)==before,"night work rejection does not alter memory");
        var vera=Fresh(content,"vera");ManualCycle(vera,"night");Check(NarrativeSystem.Topics(vera.State,vera.Content,"vera").Count==0,"Vera topics respect the night guard");
        m=Fresh(content,"lev");Check(TaskSystem.Assign(m.State,m.Content,"lev","rest","","bedroom")=="","Lev rest assignment succeeds");
        Check(NarrativeSystem.Topics(m.State,m.Content,"lev").Count==0,"busy resting person offers no rejected questions");
        m=Fresh(content,"lev");Check(TaskSystem.Assign(m.State,m.Content,"lev","watch","","bedroom")=="","Lev watch assignment succeeds");
        Check(Offered(m,"lev","work"),"watch preserves the existing conversation exception");
        Check(NarrativeSystem.Greeting(m.State,m.Content,"lev").Contains("дежур"),"watch greeting acknowledges the current assignment");
        m=Fresh(content,"lev");ManualCycle(m,"evening");Flags(m)["energy"]=0d;
        Check(NarrativeSystem.Topics(m.State,m.Content,"lev").Count==0,"no energy hides the first conversation of the day");
        before=Json.Stringify(m.State);
        Check(!D.B(NarrativeSystem.Answer(m.State,m.Content,"lev","work"),"ok")&&Json.Stringify(m.State)==before,"direct question respects energy without recording a reply");
        Flags(m)["energy_talk_day_lev"]=D.I(m.State,"day");
        Check(Offered(m,"lev","work"),"zero energy permits an already paid conversation");
        foreach(var topic in NarrativeSystem.Topics(m.State,m.Content,"lev"))
            Check(TimeCycleSystem.Problem(m.State,"conversation_question",C.Obj("npc","lev","topic",D.S(topic,"id")))=="","offered question passes the same time-cycle guard: "+D.S(topic,"id"));
    }
    static void StoryMorningObservation(Dictionary<string,object> content)
    {
        var m=Fresh(content,"vera");ManualCycle(m,"night");var f=Flags(m);f["mainline_enabled"]=true;Do(m,"story_progression_enable");
        foreach(string key in new[]{"opening_profile","opening_prologue_finished","opening_visitor_resolved","first_night_generator_fixed","generator_started","story_record_flow"})f[key]=true;
        m.State["minute"]=1200;m.State["visitor"]="";m.State["tasks"]=new List<object>();
        C.M(C.M(m.State,"campaign_state"),"outcomes")["lev"]="admit";
        C.Npc(m.State,"vera")["current_dialogue"]=C.Obj("topic","question","text","Yesterday's plan.");
        C.Npc(m.State,"lev")["status"]="resident";
        C.Npc(m.State,"lev")["current_dialogue"]=C.Obj("topic","question","text","Old engine reply.","context","expired-context");
        Do(m,"story_advance");
        Check(D.I(m.State,"day")==2&&D.B(f,"opening_complete")&&D.B(f,"first_morning_observed"),"story transition records the first morning and releases opening gameplay");
        Check(D.S(Current(m,"vera"),"topic")=="first_morning"&&Text(m,"vera")==D.S(f,"first_morning_vera_line"),"story transition replaces yesterday's plan with the saved current morning reply");
        Check(Text(m,"vera").Contains("проигрывателя")&&Text(m,"vera").Contains("1 энергии"),"story morning introduces music with its actual energy cost");
        Check(Current(m,"lev").Count==0&&D.S(C.M(C.Npc(m.State,"lev"),"current_dialogue"),"context")=="expired-context","story transition does not refresh another person's expired speech");
    }
    static void FirstNightVisitorAdvice(Dictionary<string,object> content)
    {
        var m=Fresh(content,"lev");ManualCycle(m,"night");var f=Flags(m);
        f["mainline_enabled"]=true;f["lev_guide_admitted"]=true;f["lev_generator_guidance_heard"]=true;f["generator_repaired"]=true;
        m.State["visitor"]="nina";
        Check(Offered(m,"lev","first_night")&&Offered(m,"lev","world"),"first-night visitor leaves Lev's relevant night advice visible");
        Check(!Offered(m,"lev","work")&&!Offered(m,"lev","generator_repair"),"pending visitor does not restore work or completed repair questions");
        var reply=m.Perform("conversation_question",C.Obj("npc","lev","topic","first_night"));
        Check(reply.Ok&&D.B(f,"conversation_heard_lev_first_night")&&D.S(m.State,"visitor")=="nina","visible night advice executes without resolving or losing the visitor");
        Check(!m.Perform("wait",C.Obj("minutes",30)).Ok,"night advice does not permit ignoring the waiting guest");
        m.State["day"]=2;
        Check(!Offered(m,"lev","world"),"first-night advice exception expires on later nights");
    }
    static void Freshness(Dictionary<string,object> content)
    {
        var m=Fresh(content,"nina");var npc=C.Npc(m.State,"nina");npc["status"]="isolated";Answer(m,"nina","work");
        string remembered=D.S(C.M(npc,"current_dialogue"),"text");int evidence=C.L(m.State,"journal").Count;
        Check(Text(m,"nina")==remembered,"reply stays current in its original context");
        Flags(m)["unrelated_debug_flag"]=true;Check(Text(m,"nina")==remembered,"unrelated flag does not expire a current reply");
        Check(m.Perform("entity_release",C.Obj("entity","nina")).Ok,"Nina release succeeds");
        Check(Current(m,"nina").Count==0&&!Text(m,"nina").Contains("пока я заперта"),"released Nina uses a current greeting");
        Check(D.S(C.M(npc,"current_dialogue"),"text")==remembered&&D.B(Flags(m),"conversation_heard_nina_work")&&C.L(m.State,"journal").Count>=evidence,"expired answer preserves text, heard flag and journal");
        m=Fresh(content,"lev");Answer(m,"lev","work");remembered=Text(m,"lev");
        Check(TaskSystem.Assign(m.State,m.Content,"lev","rest","","bedroom")=="","rest after a conversation succeeds");
        Check(Current(m,"lev").Count==0&&Text(m,"lev")!=remembered,"task change expires the current repair reply");
        m=Fresh(content,"lev");ManualCycle(m,"evening");Answer(m,"lev","work");Flags(m)["cycle_phase"]="morning";
        Check(Current(m,"lev").Count==0,"phase change expires the current reply");
        string oldText=D.S(C.M(C.Npc(m.State,"lev"),"current_dialogue"),"text");Flags(m)["cycle_phase"]="evening";
        Check(Current(m,"lev").Count==0,"returning to the original phase does not resurrect the expired reply");
        string expiredPath=Root+"/expired.json";Check(m.SaveGame(expiredPath),"expired reply and original text save together");var expiredReload=Fresh(content,"lev");
        Check(expiredReload.LoadGame(expiredPath)&&Current(expiredReload,"lev").Count==0&&D.S(C.M(C.Npc(expiredReload.State,"lev"),"current_dialogue"),"text")==oldText
            &&D.B(Flags(expiredReload),"conversation_heard_lev_work")&&C.L(expiredReload.State,"journal").Select(D.Map).Any(j=>D.S(j,"text")==oldText),"expired save keeps history and never restores the old speech as current");
        Answer(expiredReload,"lev","road");Check(Current(expiredReload,"lev").Count>0,"a new answer clears the earlier expiry marker");
        m=Fresh(content,"lev");Answer(m,"lev","work");m.State["mainline_state"]=C.Obj("stage","changed","status","active");
        Check(Current(m,"lev").Count==0,"mainline stage change expires the current reply");
        m=Fresh(content,"lev");m.State["mainline_state"]=C.Obj("stage","same_stage","status","active","completed",new List<object>());Answer(m,"lev","work");
        C.L(C.M(m.State,"mainline_state"),"completed").Add("same_stage:new_action");
        Check(Current(m,"lev").Count==0,"mainline action completion expires speech even before the stage changes");
        m=Fresh(content,"lev");Answer(m,"lev","work");Flags(m)["story_done_lev_lev_01"]=true;
        Check(Current(m,"lev").Count==0,"personal story progress expires the current reply");
        m=Fresh(content,"lev");Answer(m,"lev","work");Flags(m)["story_visible_lev"]="new_detail";
        Check(Current(m,"lev").Count==0,"personal story visible detail expires the current reply");
        m=Fresh(content,"vera");Answer(m,"vera","plan");Preparation(m);
        Check(Current(m,"vera").Count==0,"completed preparation expires the first preparation speech");
    }
    static void SavesAndGreeting(Dictionary<string,object> content)
    {
        var m=Fresh(content,"nina");Answer(m,"nina","work");string line=Text(m,"nina"),path=Root+"/current.json";
        Check(m.SaveGame(path),"context-stamped reply saves");var restored=Fresh(content,"nina");
        Check(restored.LoadGame(path)&&Text(restored,"nina")==line,"unchanged saved context keeps the reply current");
        var current=C.M(C.Npc(restored.State,"nina"),"current_dialogue");current.Remove("context");
        Check(restored.SaveGame(Root+"/legacy.json"),"legacy reply without context saves");m=Fresh(content,"nina");
        Check(m.LoadGame(Root+"/legacy.json")&&Current(m,"nina").Count==0,"legacy reply remains loadable and falls back to a current greeting");
        Check(D.S(C.M(C.Npc(m.State,"nina"),"current_dialogue"),"text")==line&&D.B(Flags(m),"conversation_heard_nina_work"),"legacy fallback preserves old text and heard memory");
        m=Fresh(content,"vera");Preparation(m);m.State["day"]=2;Flags(m)["first_morning_observed"]=true;Flags(m)["first_morning_vera_line"]="Утро после первой ночи.";
        Check(NarrativeSystem.Greeting(m.State,m.Content,"vera")=="Утро после первой ночи.","first morning greeting does not append the arrival greeting");
        m.State["day"]=3;Check(!NarrativeSystem.Greeting(m.State,m.Content,"vera").Contains("Утро после первой ночи."),"first morning greeting does not repeat on later days");
    }
    static void Metadata(Dictionary<string,object> content)
    {
        var m=Fresh(content,"lev");var root=C.M(C.M(C.M(m.Content,"narrative"),"characters"),"lev");
        C.L(root,"topics").Add(C.Obj("id","scoped_probe","label","Проверка контекста","reply","Ответ","day_max",1,"excludes",new List<object>{"probe_closed"},"statuses",new List<object>{"resident"},"phases",new List<object>{"evening"}));
        ManualCycle(m,"evening");Check(Offered(m,"lev","scoped_probe"),"metadata scope permits matching context");
        Flags(m)["probe_closed"]=true;Check(!Offered(m,"lev","scoped_probe"),"metadata excludes a completed flag");Flags(m)["probe_closed"]=false;
        m.State["day"]=2;Check(!Offered(m,"lev","scoped_probe"),"metadata day_max closes a later question");m.State["day"]=1;
        C.Npc(m.State,"lev")["status"]="isolated";Check(!Offered(m,"lev","scoped_probe"),"metadata status scope prevents physical mismatch");C.Npc(m.State,"lev")["status"]="resident";
        Flags(m)["cycle_phase"]="morning";Check(!Offered(m,"lev","scoped_probe"),"metadata phase scope closes a different phase");
    }
    static void Do(GameModel m,string action,Dictionary<string,object> payload=null)
    {var result=m.Perform(action,payload);Check(result.Ok,"actual narrative flow "+action);if(!result.Ok)throw new Exception(action+": "+result.Message);}
    static GameModel ReportedArrival(Dictionary<string,object> content,string id)
    {
        var m=new GameModel(content,Root+"/reported-plan-"+id);m.NewGame();
        Do(m,"opening_start",C.Obj("manual_cycle",true));Do(m,"prologue_tune",C.Obj("value",.64));Do(m,"prologue_signal",C.Obj("seconds",1.5));
        Do(m,"prologue_reply");Do(m,"prologue_step",C.Obj("index",3));
        foreach(string action in new[]{"opening_check_water","opening_check_fuel","opening_generator_start","opening_bunker_contact","opening_arrive"})Do(m,action);
        Check(new[]{"opening_water_checked","opening_fuel_checked","generator_started","opening_arrival_reported"}.All(k=>D.B(Flags(m),k)),"canonical prologue performs preparation and report before Vera's plan");
        Do(m,"conversation_question",C.Obj("npc","vera","topic","sit"));return m;
    }
    static void PreparedPlan(Dictionary<string,object> content)
    {
        var oldContent=D.Clone(content);var plan=C.L(C.M(C.M(C.M(oldContent,"narrative"),"characters"),"vera"),"topics").Select(D.Map).First(t=>D.S(t,"id")=="plan");
        // Legacy authored content has only the initial instructions and no preparation variant.
        plan["reply"]="«Сначала проверим цистерну, запас топлива и двигатель. Когда будет питание, свяжемся с бункером».";
        plan["variants"]=new List<object>();plan.Remove("prepared_reply");plan.Remove("prepared_stopped_reply");
        foreach(bool stopped in new[]{false,true})
        {
            var m=ReportedArrival(oldContent,stopped?"stopped":"running");if(stopped)OpeningSystem.FirstNightFailure(m.State);
            Do(m,"conversation_question",C.Obj("npc","vera","topic","plan"));string reply=Text(m,"vera");
            Check(!reply.Contains("Сначала проверим цистерну")&&!reply.Contains("Когда будет питание, свяжемся"),"reported plan never repeats the initial preparation: "+stopped);
            Check(reply.Contains("уже провер")&&reply.Contains("переда"),"reported plan remembers actual checks and contact: "+stopped);
            Check(reply.Contains("сводку")&&reply.Contains("окна")&&reply.Contains("Дениса"),"reported plan leads to the actual bulletin, windows and Denis route: "+stopped);
            Check(!stopped||reply.Contains("двигатель сейчас остановлен")&&reply.IndexOf("генератор запущен",StringComparison.OrdinalIgnoreCase)<0,"stopped prepared plan acknowledges the current lack of power");
            Check(reply==D.S(C.M(C.Npc(m.State,"vera"),"current_dialogue"),"text")&&D.S(m.LastSceneResult,"text")==reply,"reported plan response is current and matches the action outcome: "+stopped);
        }
        plan["prepared_reply"]="Проверки и отчёт уже выполнены. Осталось принять сводку, проверить окна и путь для Дениса.";
        var authored=ReportedArrival(oldContent,"authored");Do(authored,"conversation_question",C.Obj("npc","vera","topic","plan"));
        Check(Text(authored,"vera")==D.S(plan,"prepared_reply"),"reported running plan uses the optional authored prepared_reply");
        var off=ReportedArrival(oldContent,"authored-stopped");OpeningSystem.FirstNightFailure(off.State);Do(off,"conversation_question",C.Obj("npc","vera","topic","plan"));
        Check(Text(off,"vera").Contains("двигатель сейчас остановлен"),"running prepared_reply cannot mask a later stopped engine");
        var authoredPlan=C.L(C.M(C.M(C.M(content,"narrative"),"characters"),"vera"),"topics").Select(D.Map).First(t=>D.S(t,"id")=="plan");
        var reportedVariant=C.L(authoredPlan,"variants").Select(D.Map).First(v=>D.S(v,"flag")=="opening_arrival_reported");
        var currentContent=ReportedArrival(content,"reported-variant");Do(currentContent,"conversation_question",C.Obj("npc","vera","topic","plan"));
        Check(Text(currentContent,"vera")==D.S(reportedVariant,"reply"),"reported plan preserves the author's already matched preparation variant");
        var isolatedVariant=C.L(authoredPlan,"variants").Select(D.Map).First(v=>D.S(v,"status")=="isolated");
        var isolated=ReportedArrival(content,"isolated-variant");C.Npc(isolated.State,"vera")["status"]="isolated";
        Do(isolated,"conversation_question",C.Obj("npc","vera","topic","plan"));
        Check(Text(isolated,"vera")==D.S(isolatedVariant,"reply")&&!Text(isolated,"vera").Contains("ставит чашку"),"reported isolated plan preserves the author's reply through the door");
    }
    static void ActionIntegration(Dictionary<string,object> content)
    {
        var m=new GameModel(content,Root+"/manual-flow");m.NewGame();
        Do(m,"opening_start",C.Obj("manual_cycle",true));Do(m,"mainline_start");Do(m,"opening_arrive");
        foreach(string topic in new[]{"sit","plan"})
        {
            Do(m,"conversation_question",C.Obj("npc","vera","topic",topic));
            Check(Text(m,"vera")==D.S(C.M(C.Npc(m.State,"vera"),"current_dialogue"),"text"),"Perform keeps the new "+topic+" reply current after all effects");
        }
        foreach(string action in new[]{"opening_check_water","opening_check_fuel","opening_generator_start","opening_bunker_contact","radio","window"})Do(m,action);
        Do(m,"window_close",C.Obj("view","window"));Do(m,"window_close",C.Obj("view","neighbor"));Do(m,"ration",C.Obj("mode","economy"));
        Do(m,"opening_prepare",C.Obj("watch","player"));Do(m,"read_book");Do(m,"door_admit");
        Check(D.B(Flags(m),"conversation_heard_lev_generator_repair")&&!Offered(m,"lev","generator_repair"),"actual admission records and closes the automatic repair lesson");
        Do(m,"generator_sequence",C.Obj("steps",new List<object>{"isolate","tighten","prime","start"}));Do(m,"sleep_until",C.Obj("target","morning"));
        if(D.S(m.State,"visitor")!=""){Do(m,"door_admit");Do(m,"sleep_until",C.Obj("target","morning"));}
        Check(D.I(m.State,"day")==2&&D.S(Current(m,"vera"),"topic")=="first_morning"&&Text(m,"vera")==D.S(Flags(m),"first_morning_vera_line"),"actual sleep transition stamps the first morning reply after Tick");
        Check(!Offered(m,"vera","keep_moving")&&!Offered(m,"lev","generator_repair"),"actual first morning does not restore completed preparation or repair instructions");
        Do(m,"conversation_question",C.Obj("npc","lev","topic","work"));
        var old=C.M(C.Npc(m.State,"lev"),"current_dialogue");string stamp=D.S(old,"context");Flags(m)["cycle_phase"]="evening";
        Check(Current(m,"lev").Count==0,"other person's old reply has expired before the story clone");
        Do(m,"story_begin",C.Obj("npc","nina"));Do(m,"story_choice",C.Obj("npc","nina","choice","listen"));
        var cloned=C.M(C.Npc(m.State,"lev"),"current_dialogue");
        Check(!object.ReferenceEquals(old,cloned)&&D.S(cloned,"context")==stamp&&Current(m,"lev").Count==0,"personal story state clone does not refresh another person's expired reply");
        Check(Current(m,"nina").Count>0&&Text(m,"nina")==D.S(C.M(C.Npc(m.State,"nina"),"current_dialogue"),"text"),"story choice reply stays current after choice flags, clone and time effects");
        string ninaStamp=D.S(C.M(C.Npc(m.State,"nina"),"current_dialogue"),"context");
        m.Changed+=()=>Current(m,"nina");
        Do(m,"assign",C.Obj("npc","nina","task","rest","room","bedroom"));
        Check(Current(m,"nina").Count==0&&D.S(C.M(C.Npc(m.State,"nina"),"current_dialogue"),"context")==ninaStamp,"presentation expiry during Notify is not mistaken for a new reply by Perform");
        Do(m,"cancel_task",C.Obj("npc","nina"));Check(Current(m,"nina").Count==0,"cancelled rest does not restore the previous story speech");
    }
    public static int Main()
    {
        Directory.CreateDirectory(Root);var content=GameContent.Load("Assets/StreamingAssets");
        try{InitialChoices(content);LevGuidance(content);Guards(content);FirstNightVisitorAdvice(content);StoryMorningObservation(content);Freshness(content);SavesAndGreeting(content);Metadata(content);ActionIntegration(content);PreparedPlan(content);}
        catch(Exception error){failures++;trace.Add(error.ToString());Console.WriteLine(error);}
        File.WriteAllLines(Root+"/regression.trace.txt",trace);
        Console.WriteLine("Gameplay narrative regressions: "+checks+" checks, "+failures+" failures; "+Root+"/regression.trace.txt");return failures==0?0:1;
    }
}
