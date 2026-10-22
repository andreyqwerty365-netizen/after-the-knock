using System.Collections;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        ProtagonistVoicePlayer protagonistVoice;
        ProtagonistVoicePlayer HeroVoicePlayer=>protagonistVoice!=null?protagonistVoice:(protagonistVoice=ProtagonistVoicePlayer.Install(gameObject,atmosphere));
        void PlayHeroPrologue(int index,string description)=>HeroVoicePlayer.PlayPrologue(index,description);
        void ObserveHeroThought(string current,bool visible,bool blocked)=>HeroVoicePlayer.ObserveThought(current,visible,blocked);
        void PlayPrologueRadioSyllable(){if(protagonistVoice==null||protagonistVoice.ActiveClipId.Length==0)atmosphere?.PlayRadioSyllable();}
        void StopHeroVoice(){if(protagonistVoice!=null)protagonistVoice.Stop();}
        IEnumerator CaptureHeroVoiceOutput(string expectedId)
        {
            var source=protagonistVoice!=null?protagonistVoice.VoiceSource:null;
            if(!CaptureCheck(source!=null&&protagonistVoice.ActiveClipId==expectedId&&source.clip!=null,"Harry narration is selected by the actual opening view: "+expectedId))yield break;
            int start=source.timeSamples;float peak=0,deadline=Time.realtimeSinceStartup+1.5f;var samples=new float[512];
            while(Time.realtimeSinceStartup<deadline)
            {
                source.GetOutputData(samples,0);foreach(float sample in samples)peak=Mathf.Max(peak,Mathf.Abs(sample));
                if(source.isPlaying&&source.timeSamples>start&&peak>.000001f)break;
                yield return null;
            }
            if(!CaptureCheck(source.isPlaying&&source.timeSamples>start&&peak>.000001f,"Harry narration advances through a nonzero live output buffer: "+expectedId))yield break;
            Debug.Log("PROTAGONIST_VOICE_PLAYER_OK: "+expectedId+" samples="+source.timeSamples+" peak="+peak+" gain="+source.volume);
        }
    }
}
