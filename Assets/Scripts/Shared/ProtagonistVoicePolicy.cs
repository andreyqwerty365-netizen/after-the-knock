using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace AfterTheKnock
{
    public enum ProtagonistVoiceCommand {None,Start,Pause,Resume,Stop}
    public sealed class ProtagonistVoiceClip
    {
        public string Id {get;}public string Text {get;}public string Resource {get;}public string Context {get;}
        public ProtagonistVoiceClip(string id,string text,string resource,string context){Id=id;Text=text;Resource=resource;Context=context;}
    }
    public sealed class ProtagonistVoiceDecision
    {
        public ProtagonistVoiceCommand Command {get;}public ProtagonistVoiceClip Clip {get;}
        public ProtagonistVoiceDecision(ProtagonistVoiceCommand command=ProtagonistVoiceCommand.None,ProtagonistVoiceClip clip=null){Command=command;Clip=clip;}
    }
    /// <summary>Whitelist and visible-text lifecycle only. No queue, clock, save or Unity dependencies.</summary>
    public sealed class ProtagonistVoicePolicy
    {
        static readonly Regex ResourcePath=new Regex(@"^Audio/InnerVoice/[A-Za-z0-9_-]+$");
        static readonly Regex SpeakerLine=new Regex(@"(?:^|\n)\s*(?:Вера|Денис|Михаил|Ольга|Сергей|Раиса|Лев|Нина|Марк|Павел|Хозяин|Виктор)\s*:",RegexOptions.CultureInvariant);
        readonly List<ProtagonistVoiceClip> clips=new List<ProtagonistVoiceClip>();
        string thought="";bool attempted;int owner; // 0 none, 1 thought, 2 prologue.
        public IReadOnlyList<ProtagonistVoiceClip> Clips=>clips.AsReadOnly();
        public string ActiveId {get;private set;}="";
        public bool Paused {get;private set;}
        public static ProtagonistVoicePolicy Parse(string json)
        {
            var empty=new ProtagonistVoicePolicy();
            try
            {
                var raw=D.Get(D.Map(Json.Parse((json??"").TrimStart('\uFEFF'))),"clips");if(!(raw is List<object>))return empty;
                var rows=D.List(raw);if(rows.Count!=7)return empty;var loaded=new ProtagonistVoicePolicy();
                foreach(var value in rows)
                {
                    var row=D.Map(value);string id=D.S(row,"id"),text=D.S(row,"text"),resource=D.S(row,"resource"),context=D.S(row,"context");
                    if(id==""||text.Trim()!=text||text==""||text.Contains("«")||text.Contains("»")||SpeakerLine.IsMatch(text)||!ResourcePath.IsMatch(resource)||!new[]{"prologue:0","prologue:2","prologue:3","thought"}.Contains(context)||loaded.clips.Any(c=>c.Id==id||c.Resource==resource||c.Context==context&&c.Text==text))return empty;
                    loaded.clips.Add(new ProtagonistVoiceClip(id,text,resource,context));
                }
                if(loaded.clips.Count(c=>c.Context=="thought")!=4||new[]{0,2,3}.Any(i=>loaded.clips.Count(c=>c.Context=="prologue:"+i)!=1))return empty;
                return loaded;
            }
            catch(FormatException){return empty;}
        }
        static bool HeroOccurrence(string description,string text)
        {
            int start=0;
            while(start<=description.Length-text.Length)
            {
                int index=description.IndexOf(text,start,StringComparison.Ordinal);if(index<0)return false;
                string before=description.Substring(0,index);int quote=before.LastIndexOf('«'),close=before.LastIndexOf('»');
                int line=before.LastIndexOf('\n')+1;string linePrefix=before.Substring(line);
                if(quote<=close&&!SpeakerLine.IsMatch(linePrefix))return true;
                start=index+1;
            }
            return false;
        }
        public ProtagonistVoiceDecision PlayPrologue(int index,string description)
        {
            Stop();if(!new[]{0,2,3}.Contains(index)||string.IsNullOrEmpty(description))return new ProtagonistVoiceDecision(ProtagonistVoiceCommand.Stop);
            var clip=clips.FirstOrDefault(c=>c.Context=="prologue:"+index&&HeroOccurrence(description,c.Text));
            if(clip==null)return new ProtagonistVoiceDecision(ProtagonistVoiceCommand.Stop);
            owner=2;ActiveId=clip.Id;return new ProtagonistVoiceDecision(ProtagonistVoiceCommand.Start,clip);
        }
        public ProtagonistVoiceDecision ObserveThought(string current,bool visible,bool blocked)
        {
            if(owner==2)return new ProtagonistVoiceDecision(); // Prologue has its own scene-level Stop hook.
            current=current??"";bool stopped=false;
            if(current!=thought){stopped=ActiveId!="";Finished();thought=current;attempted=false;}
            if(current=="")return new ProtagonistVoiceDecision(stopped?ProtagonistVoiceCommand.Stop:ProtagonistVoiceCommand.None);
            if(blocked||!visible)
            {
                if(ActiveId!=""&&!Paused){Paused=true;return new ProtagonistVoiceDecision(ProtagonistVoiceCommand.Pause);}
                return new ProtagonistVoiceDecision(stopped?ProtagonistVoiceCommand.Stop:ProtagonistVoiceCommand.None);
            }
            if(ActiveId!=""&&Paused){Paused=false;return new ProtagonistVoiceDecision(ProtagonistVoiceCommand.Resume);}
            if(attempted)return new ProtagonistVoiceDecision(stopped?ProtagonistVoiceCommand.Stop:ProtagonistVoiceCommand.None);
            attempted=true;var clip=clips.FirstOrDefault(c=>c.Context=="thought"&&c.Text==current);
            if(clip==null)return new ProtagonistVoiceDecision(stopped?ProtagonistVoiceCommand.Stop:ProtagonistVoiceCommand.None);
            owner=1;ActiveId=clip.Id;return new ProtagonistVoiceDecision(ProtagonistVoiceCommand.Start,clip);
        }
        public ProtagonistVoiceDecision Stop(){Finished();return new ProtagonistVoiceDecision(ProtagonistVoiceCommand.Stop);}
        public void Finished(){ActiveId="";Paused=false;owner=0;}
        public static float Volume(float master,float effects)
        {
            if(float.IsNaN(master)||float.IsInfinity(master))master=.8f;if(float.IsNaN(effects)||float.IsInfinity(effects))effects=.72f;
            return Math.Max(0,Math.Min(1,master))*Math.Max(0,Math.Min(1,effects));
        }
    }
}
