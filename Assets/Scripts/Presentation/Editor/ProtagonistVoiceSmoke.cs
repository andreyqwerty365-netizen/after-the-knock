#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace AfterTheKnock
{
    /// <summary>Separate real-engine acceptance. Run only after the seven recordings are imported.</summary>
    public static class ProtagonistVoiceSmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        public static void Run()
        {
            GameObject root=null;bool success=false;
            try
            {
                var catalog=Resources.Load<TextAsset>("Audio/InnerVoice/catalog");Need(catalog!=null,"inner voice catalog imported");var policy=ProtagonistVoicePolicy.Parse(catalog.text);Need(policy.Clips.Count==7,"exactly seven valid hero recordings");
                foreach(var entry in policy.Clips)
                {
                    var clip=Resources.Load<AudioClip>(entry.Resource);Need(clip!=null&&clip.length>0&&clip.channels>0&&clip.samples>0,"real AudioClip imported: "+entry.Id);Need(clip.LoadAudioData()&&clip.loadState==AudioDataLoadState.Loaded,"decoded audio data ready: "+entry.Id);
                    var data=new float[clip.samples*clip.channels];Need(clip.GetData(data,0)&&data.All(v=>!float.IsNaN(v)&&!float.IsInfinity(v))&&data.Any(v=>Mathf.Abs(v)>.001f),"finite audible PCM: "+entry.Id);
                }
                root=new GameObject("Protagonist voice acceptance");var atmosphere=root.AddComponent<AmbientAudio>();var voice=ProtagonistVoicePlayer.Install(root,atmosphere);Need(voice==ProtagonistVoicePlayer.Install(root,atmosphere),"Install is idempotent");Need(voice.LoadedCatalogCount==7&&voice.MissingClipCount==0,"runtime resolves all seven clips");
                Need(voice.VoiceSource!=null&&voice.VoiceSource.gameObject!=root&&voice.VoiceSource.spatialBlend==0&&!voice.VoiceSource.playOnAwake&&!voice.VoiceSource.loop&&!voice.VoiceSource.ignoreListenerPause,"dedicated nonspatial voice source respects global pause");Need(root.GetComponentsInChildren<AudioSource>(true).Count(s=>s.gameObject.name=="Protagonist inner voice")==1,"one narrator source prevents overlapping voices");
                var opening=policy.Clips.Single(c=>c.Context=="prologue:0");Need(voice.PlayPrologue(0,opening.Text+"\n\nВера вслушалась в эфир: «Там был адрес»."),"full opening permits its exact hero prefix");Need(voice.VoiceSource.clip==Resources.Load<AudioClip>(opening.Resource)&&voice.ActiveClipId==opening.Id,"AudioSource holds only the approved hero clip");
                Need(!voice.PlayPrologue(1,"Денис: «Не тяни»." )&&voice.VoiceSource.clip==null,"NPC prologue never loads a voice");
                var thought=policy.Clips.First(c=>c.Context=="thought");voice.ObserveThought(thought.Text,false,false);Need(voice.ActiveClipId=="","hidden thought is silent");voice.ObserveThought(thought.Text,true,false);var selected=voice.VoiceSource.clip;Need(selected!=null&&voice.ActiveClipId==thought.Id,"visible thought is assigned to the real source");voice.ObserveThought(thought.Text,false,true);Need(voice.IsVoicePaused&&voice.VoiceSource.clip==selected,"blocking retains and pauses the same source clip");voice.ObserveThought(thought.Text,false,false);Need(voice.IsVoicePaused,"hidden reading pause does not resume early");voice.ObserveThought(thought.Text,true,false);Need(!voice.IsVoicePaused&&voice.VoiceSource.clip==selected,"resume preserves the same source clip");
                atmosphere.SetVolumes(0,.42f,.72f);voice.RefreshVolume();Need(voice.VoiceSource.volume==0,"master mute reaches the actual narrator source");atmosphere.SetVolumes(.8f,.42f,0);voice.RefreshVolume();Need(voice.VoiceSource.volume==0,"effects-and-voices mute reaches the actual narrator source");atmosphere.SetVolumes(.8f,.42f,.72f);voice.RefreshVolume();Need(Mathf.Abs(voice.VoiceSource.volume-.576f)<.0001f,"narration uses the existing master/effects gains");
                voice.ObserveThought("",false,false);Need(voice.VoiceSource.clip==null&&voice.ActiveClipId=="","leaving thought clears the real source");voice.PlayPrologue(0,opening.Text);voice.Stop();Need(voice.VoiceSource.clip==null&&voice.ActiveClipId=="","scene/menu Stop clears the real source");
                Debug.Log("PROTAGONIST_VOICE_SMOKE_OK: 7 real decoded clips, one dedicated source, whitelist, visible thought, pause/resume, master/effects mute, scene stop");success=true;
            }
            catch(Exception error){Debug.LogException(error);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
            EditorApplication.Exit(success?0:1);
        }
    }
}
#endif
