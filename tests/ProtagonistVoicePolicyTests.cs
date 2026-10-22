using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using AfterTheKnock;

public static class ProtagonistVoicePolicyTests
{
    static int checks,failures;
    static void Check(bool condition,string label){checks++;if(!condition){failures++;Console.WriteLine("FAIL: "+label);}}
    static Dictionary<string,object> Fixture()
    {
        var input=D.Map(Json.Parse(File.ReadAllText("reports/inner-voice-harry-2026-10-13/input.json")));
        var clips=D.List(D.Get(input,"samples")).Select(D.Map).Select(s=>(object)new Dictionary<string,object>{{"id",D.S(s,"id")},{"text",D.S(s,"text")},{"context",D.S(s,"context")},{"resource","Audio/InnerVoice/"+D.S(s,"id")}}).ToList();
        return new Dictionary<string,object>{{"clips",clips}};
    }
    static ProtagonistVoicePolicy Fresh()=>ProtagonistVoicePolicy.Parse(Json.Stringify(Fixture()));
    static string Text(int index)=>D.S(D.Map(D.List(D.Get(Fixture(),"clips"))[index]),"text");
    static void CatalogAndNarration()
    {
        var policy=Fresh();Check(policy.Clips.Count==7,"all seven approved fixture resources form the whitelist");
        Check(policy.Clips.Select(c=>c.Resource).Distinct().Count()==7&&policy.Clips.All(c=>c.Resource.StartsWith("Audio/InnerVoice/",StringComparison.Ordinal)),"every approved text has its own Resources path");
        string hero=Text(0),full=hero+"\n\nВера вслушалась в эфир: «Там был адрес. Поверни ручку — медленно».";
        var play=policy.PlayPrologue(0,full);Check(play.Command==ProtagonistVoiceCommand.Start&&play.Clip!=null&&play.Clip.Id=="01-bunker"&&play.Clip.Text==hero,"full opening with Vera tail voices only the exact approved hero prefix");
        Check(policy.PlayPrologue(1,hero).Command==ProtagonistVoiceCommand.Stop,"dialogue-led prologue one never voices NPC speech");
        Check(policy.PlayPrologue(0,"Вера: «"+hero+"»").Clip==null,"approved words placed inside an NPC quote cannot become inner narration");
        Check(policy.PlayPrologue(0,hero.Replace("вода заканчивается","вода есть")).Clip==null,"changed narration cannot use a stale recording");
        Check(policy.PlayPrologue(2,Text(1)).Clip!=null,"actual forest text with normal paragraph newlines is supported");
        Check(policy.PlayPrologue(3,Text(2)).Clip!=null,"actual arrival paragraph is supported");
        Check(policy.PlayPrologue(2,Text(1).Replace("\n"," ")).Clip==null,"different paragraph text does not silently match a recording");
        Check(Fresh().ObserveThought("Вера: «"+Text(3)+"»",true,false).Clip==null,"thought API cannot voice quoted NPC speech");
    }
    static void VisibilityAndLifecycle()
    {
        var policy=Fresh();string first=Text(3),second=Text(4);
        Check(policy.ObserveThought(first,false,false).Command==ProtagonistVoiceCommand.None,"queued text is silent before it becomes visible");
        Check(policy.ObserveThought(second,false,true).Command==ProtagonistVoiceCommand.None,"skipped hidden text is never queued for audio");
        var result=policy.ObserveThought(second,true,false);Check(result.Command==ProtagonistVoiceCommand.Start&&result.Clip!=null&&result.Clip.Id=="05-infirmary","only the actually visible current thought starts");
        int repeats=0;for(int i=0;i<100;i++)if(policy.ObserveThought(second,true,false).Command!=ProtagonistVoiceCommand.None)repeats++;Check(repeats==0,"render frames never restart the same thought");
        Check(policy.ObserveThought(second,false,true).Command==ProtagonistVoiceCommand.Pause,"blocking hides and pauses the current voice");
        Check(policy.ObserveThought(second,false,true).Command==ProtagonistVoiceCommand.None,"continued blocking never repeats Pause");
        Check(policy.ObserveThought(second,false,false).Command==ProtagonistVoiceCommand.None,"unblocking still waits for actual text visibility");
        Check(policy.ObserveThought(second,true,false).Command==ProtagonistVoiceCommand.Resume,"visible thought resumes the same clip without restarting");
        result=policy.ObserveThought(first,true,false);Check(result.Command==ProtagonistVoiceCommand.Start&&result.Clip.Id=="04-kitchen","changing thought replaces stale audio");
        Check(policy.ObserveThought("",false,false).Command==ProtagonistVoiceCommand.Stop,"leaving a thought stops stale audio");
        policy.ObserveThought(first,true,false);Check(policy.Stop().Command==ProtagonistVoiceCommand.Stop&&policy.ActiveId=="","scene or menu stop clears the active source");
        Check(policy.ObserveThought(first,true,false).Command==ProtagonistVoiceCommand.None,"explicit stop cannot resurrect the same stale thought next frame");
        Check(policy.ObserveThought(second,true,false).Command==ProtagonistVoiceCommand.Start,"a new thought can start after the scene stop");
        policy.Finished();Check(policy.ObserveThought(second,true,false).Command==ProtagonistVoiceCommand.None,"naturally finished or missing clips are attempted only once");
        policy=Fresh();policy.PlayPrologue(0,Text(0));Check(policy.ObserveThought("",false,true).Command==ProtagonistVoiceCommand.None&&policy.ActiveId=="01-bunker","blocked thought queue cannot silence the prologue owner");
        var sequence=new ThoughtSequence();sequence.Enqueue(first,()=>false);sequence.Enqueue(second,()=>true);sequence.Advance(.1,false);policy=Fresh();result=policy.ObserveThought(sequence.Current,sequence.IsVisible,false);Check(result.Clip!=null&&result.Clip.Id=="05-infirmary","real ThoughtSequence relevance skips obsolete audio as well as text");
        policy=Fresh();policy.ObserveThought(first,true,false);result=policy.ObserveThought("Непроверенная новая фраза",true,false);Check(result.Command==ProtagonistVoiceCommand.Stop&&policy.ActiveId=="","unknown next text also stops the previous recording");
    }
    static void UnsafeCatalogsAndVolume()
    {
        foreach(string damage in new[]{"speaker","quoted","context","duplicate","traversal","missing_text","too_many"})
        {
            var fixture=Fixture();var clips=D.List(D.Get(fixture,"clips"));var row=D.Map(clips[0]);
            switch(damage){case "speaker":row["text"]="Вера: Поверни ручку";break;case "quoted":row["text"]="«Поверни ручку»";break;case "context":row["context"]="npc:vera";break;case "duplicate":row["id"]=D.S(D.Map(clips[1]),"id");break;case "traversal":row["resource"]="Audio/InnerVoice/../NPC";break;case "missing_text":row.Remove("text");break;case "too_many":clips.Add(clips[0]);break;}
            Check(ProtagonistVoicePolicy.Parse(Json.Stringify(fixture)).Clips.Count==0,"unsafe catalog fails silently as a whole: "+damage);
        }
        Check(ProtagonistVoicePolicy.Parse("").Clips.Count==0&&ProtagonistVoicePolicy.Parse("{ broken").Clips.Count==0,"missing or malformed catalog leaves text usable without audio");
        Check(ProtagonistVoicePolicy.Volume(0,.72f)==0&&ProtagonistVoicePolicy.Volume(.8f,0)==0,"master and effects mute both silence the narrator");
        Check(Math.Abs(ProtagonistVoicePolicy.Volume(.8f,.72f)-.576f)<.0001,"inner voice uses the existing effects-and-voices volume bus");
        Check(ProtagonistVoicePolicy.Volume(2,-1)==0&&Math.Abs(ProtagonistVoicePolicy.Volume(float.NaN,float.PositiveInfinity)-.576f)<.0001,"volume remains finite and clamps malformed settings");
    }
    static void InstalledManifest()
    {
        string path="Assets/Resources/Audio/InnerVoice/catalog.json";
        if(!File.Exists(path)){Console.WriteLine("RESOURCE_READINESS_PENDING: fixture policy checked; imported catalog and recordings are absent.");return;}
        var policy=ProtagonistVoicePolicy.Parse(File.ReadAllText(path));var expected=Fresh();Check(policy.Clips.Count==7,"installed catalog contains all seven approved hero clips");
        foreach(var clip in expected.Clips)
        {
            Check(policy.Clips.Any(c=>c.Id==clip.Id&&c.Resource==clip.Resource&&c.Text==clip.Text&&c.Context==clip.Context),"installed catalog preserves exact approved text and context: "+clip.Id);
            string file="Assets/Resources/"+clip.Resource+".mp3";Check(File.Exists(file)&&new FileInfo(file).Length>1024,"recording exists at the real Resources path: "+clip.Id);
        }
    }
    public static int Main()
    {
        CatalogAndNarration();VisibilityAndLifecycle();UnsafeCatalogsAndVolume();InstalledManifest();Console.WriteLine("Protagonist voice policy: "+checks+" checks, "+failures+" failures. Real Unity audio readiness is a separate Editor smoke.");return failures==0?0:1;
    }
}
