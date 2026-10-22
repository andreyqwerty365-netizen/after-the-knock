using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AfterTheKnock;

public static class StoryProgressionNarrativeTests
{
    static int checks,failures;
    static void Check(bool ok,string label){checks++;if(!ok){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Read(string name)=>D.Map(Json.Parse(File.ReadAllText("Assets/StreamingAssets/"+name+".json")));
    static Dictionary<string,object> Stage(Dictionary<string,object> content,string id)=>C.L(content,"stages").Select(D.Map).First(s=>D.S(s,"id")==id);
    static Dictionary<string,object> Action(Dictionary<string,object> content,string stage,string id="")=>C.L(Stage(content,stage),"actions").Select(D.Map).First(a=>id==""||D.S(a,"id")==id);
    static IEnumerable<string> Texts(object value)
    {
        if(value is string){yield return (string)value;yield break;}
        if(value is Dictionary<string,object>)foreach(var pair in D.Map(value))foreach(string text in Texts(pair.Value))yield return text;
        else if(value is List<object>)foreach(var item in D.List(value))foreach(string text in Texts(item))yield return text;
    }
    static void CurrentStoryHasNoMinuteSchedule(Dictionary<string,object> content)
    {
        var exactClock=new Regex(@"\b\d{1,2}:\d{2}\b");
        foreach(var stage in C.L(content,"stages").Select(D.Map))
        {
            Check(!Texts(stage).Any(t=>exactClock.IsMatch(t)),D.S(stage,"id")+" is described by story events rather than a wall-clock appointment");
            Check(!Texts(stage).Any(t=>Regex.IsMatch(t,@"примерно час|за час|\d+ минут|четыре часа",RegexOptions.IgnoreCase)),D.S(stage,"id")+" and its alternate results never promise a timed journey");
        }
        foreach(string id in new[]{"lantern_offer","lantern_deliver","rescue_contract","rescue_departure","bunker_entrance","rescue_return","enforce_contract","after_round"})
            Check(!Texts(Stage(content,id)).Any(t=>Regex.IsMatch(t,@"четыре часа|четырёхчас|до двух|к двум|до восьми|до девяти|девять вечера|таймер|двенадцать минут",RegexOptions.IgnoreCase)),id+" never promises an expiring minute timer");
        Check(D.S(Action(content,"rescue_contract"),"result").IndexOf("до возвращения",StringComparison.OrdinalIgnoreCase)>=0,"rescue protection has an observable story boundary");
        Check(D.S(Action(content,"rescue_contract"),"result").Contains("ни я, ни мои подчинённые"),"rescue agreement still binds the host and his subordinates");
        Check(D.S(Action(content,"enforce_contract"),"result").Contains("тех, кто согласится"),"earned rest still depends on the agreed willing survivors");
        Check(D.S(Action(content,"after_round"),"result").Contains("ночная смена"),"the final knock belongs to the next night");
    }
    static void ArchivedDatesRemainEvidence(Dictionary<string,object> content)
    {
        string recording=D.S(Action(content,"denis_recording"),"result");
        Check(!recording.Contains("с сегодняшнего утра")&&recording.Contains("девятый"),"the host states an archived day-nine claim instead of an unrelated current date");
        var docs=C.L(Read("story-evolution"),"documents").Select(D.Map).ToList();
        Check(docs.Count==4,"all four historical sources remain readable");
        foreach(string date in new[]{"День 2, 06:40","День 5, 21:10","День 6, 23:30","День 7, 08:15"})
            Check(docs.Any(d=>D.S(d,"body").Contains(date)),date+" remains a historical clue");
        Check(D.S(Action(content,"dated_evidence"),"result").Contains("второй день"),"the actual day of Denis's recording remains provable");
    }
    static void BasicDialogueDoesNotPromiseTimedRest()
    {
        var raw=Read("content");
        foreach(var npc in C.L(raw,"npcs").Select(D.Map))
            Check(!Regex.IsMatch(D.S(C.M(npc,"reactions"),"tired"),@"(?:Нужен час|Пять минут)",RegexOptions.IgnoreCase),D.S(npc,"id")+" describes rest without a timed mechanic");
        var campaign=Read("campaign");
        Check(!Texts(C.M(campaign,"host_arc")).Any(t=>Regex.IsMatch(t,@"на пять минут раньше",RegexOptions.IgnoreCase)),"host schedule is no longer framed as a minute deadline");
        foreach(string source in new[]{"content","campaign","character-stories","narrative","expanded-events","development","horror","modernization"})
            Check(!Texts(Read(source)).Any(t=>Regex.IsMatch(t,@"через минуту|через час|ещё минуту|ждать несколько часов",RegexOptions.IgnoreCase)),source+" uses observable events instead of timed future promises");
    }
    public static int Main()
    {
        try{var content=Read("mainline");CurrentStoryHasNoMinuteSchedule(content);ArchivedDatesRemainEvidence(content);BasicDialogueDoesNotPromiseTimedRest();}
        catch(Exception error){failures++;Console.WriteLine(error);}
        Console.WriteLine("Story progression narrative: "+checks+" checks, "+failures+" failures");return failures==0?0:1;
    }
}
