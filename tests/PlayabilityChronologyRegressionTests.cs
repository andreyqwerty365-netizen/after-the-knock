using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AfterTheKnock;

public static class PlayabilityChronologyRegressionTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static GameModel Fresh()
    {
        var model=new GameModel(GameContent.Load("Assets/StreamingAssets"),".runtime/playability-chronology");
        model.NewGame();return model;
    }
    static string[] Log(GameModel model)=>C.L(model.State,"log").Select(Convert.ToString).ToArray();
    static void OpeningJournal()
    {
        var model=Fresh();
        Check(D.I(model.State,"minute")==480&&Log(model).Any(l=>l.Contains("Усадьба найдена")&&l.Contains("до вечера")),"legacy new game retains its morning arrival");
        JournalSystem.Note(model.State,"Сохранённая отдельная заметка");
        Check(model.Perform("opening_start",C.Obj("manual_cycle",true)).Ok,"authored opening begins");
        Check(D.I(model.State,"day")==1&&D.I(model.State,"minute")==1220,"authored arrival is first evening");
        Check(!Log(model).Any(l=>l.StartsWith("День 1, 08:00")&&l.Contains("Усадьба найдена")),"evening arrival removes only incompatible legacy arrival");
        Check(Log(model).Any(l=>l.Contains("Сохранённая отдельная заметка")),"authored opening preserves unrelated journal notes");
        var breaker=model.Perform("opening_main_breaker_enable");
        Check(breaker.Ok&&FirstDaysSystem.GeneratorRunning(model.State),"physical opening has a running engine");
        Check(breaker.Message.Contains("Двигатель")&&breaker.Message.Contains("работает"),"breaker guidance explains that the engine already runs");
        Check(!Log(model).Any(l=>l.Contains("запустим генератор")),"running-engine route never retains a promise of its initial start");
        Check(Log(model).Any(l=>l.Contains("Двигатель уже работает")&&l.Contains("рубильник")),"running engine and separate house connection are recorded");
        var legacy=Fresh();Check(legacy.Perform("opening_start").Ok,"legacy opening remains available");
        Check(!FirstDaysSystem.GeneratorRunning(legacy.State)&&!MainBreakerSystem.Enabled(legacy.State),"legacy opening does not invent a running engine");
        Check(legacy.Perform("prologue_step",C.Obj("index",3)).Ok&&legacy.Perform("conversation_question",C.Obj("npc","vera","topic","sit")).Ok&&legacy.Perform("conversation_question",C.Obj("npc","vera","topic","plan")).Ok&&legacy.Perform("opening_check_water").Ok&&legacy.Perform("opening_check_fuel").Ok,"legacy route keeps its pre-start inspections");
        var startup=legacy.Perform("opening_generator_start");
        Check(startup.Ok&&FirstDaysSystem.GeneratorRunning(legacy.State)&&D.S(legacy.LastSceneResult,"title")=="Запуск генератора","legacy first startup keeps its actual engine-start result");
    }
    static void EvidenceChronology()
    {
        var model=Fresh();model.Perform("opening_start");
        var docs=C.L(C.M(model.Content,"story_evolution"),"documents").Select(D.Map).ToList();
        string journal=D.S(docs.First(d=>D.S(d,"id")=="journal"),"body");
        var dated=Regex.Matches(journal,@"День (\d+), (?:до )?(\d{2}):(\d{2})\.(.*?)(?=День \d+,|$)",RegexOptions.Singleline).Cast<Match>().ToList();
        var invitation=dated.First(m=>m.Groups[4].Value.Contains("Передано приглашение"));
        int invitationAt=(int.Parse(invitation.Groups[1].Value)-1)*1440+int.Parse(invitation.Groups[2].Value)*60+int.Parse(invitation.Groups[3].Value);
        Check(invitationAt<=C.Now(model.State),"first invitation cannot postdate arrival by its address");
        Check(journal.Contains("День 2, 06:40. Принято сообщение Дениса"),"Denis message keeps its established second-day date");
        var order=D.S(docs.First(d=>D.S(d,"id")=="order"),"body");
        var report=D.S(docs.First(d=>D.S(d,"id")=="report"),"body");
        var reply=D.S(docs.First(d=>D.S(d,"id")=="reply"),"body");
        Check(order.Contains("День 5, 21:10")&&report.Contains("День 6, 23:30")&&reply.Contains("День 7, 08:15"),"order, delivery and acknowledged report retain their dated proof chain");
        Check(reply.Contains("Доклад о доставке")&&report.Contains("В бункер доставлены"),"later acknowledgement still refers to a real earlier delivery");
    }
    public static int Main()
    {
        try{OpeningJournal();EvidenceChronology();}catch(Exception error){failures++;Console.WriteLine(error);}
        Console.WriteLine("Playability chronology: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
