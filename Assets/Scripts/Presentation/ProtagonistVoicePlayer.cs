using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace AfterTheKnock
{
    /// <summary>Plays only catalogued protagonist narration. Text, game time and saves remain owned by their existing views.</summary>
    public sealed class ProtagonistVoicePlayer : MonoBehaviour
    {
        const string CatalogResource="Audio/InnerVoice/catalog";
        readonly Dictionary<string,AudioClip> recordings=new Dictionary<string,AudioClip>();
        ProtagonistVoicePolicy policy;AmbientAudio atmosphere;AudioSource voice;Coroutine loading;
        bool initialized,started;int generation;
        public int LoadedCatalogCount=>policy==null?0:policy.Clips.Count;
        public int MissingClipCount {get;private set;}
        public string ActiveClipId=>policy==null?"":policy.ActiveId;
        public bool IsVoicePaused=>policy!=null&&policy.Paused;
        public AudioSource VoiceSource=>voice;
        public static ProtagonistVoicePlayer Install(GameObject owner,AmbientAudio atmosphere=null)
        {
            if(owner==null)return null;var existing=owner.GetComponent<ProtagonistVoicePlayer>();var player=existing!=null?existing:owner.AddComponent<ProtagonistVoicePlayer>();player.atmosphere=atmosphere;player.Initialize();player.RefreshVolume();return player;
        }
        void Awake(){Initialize();}
        void Initialize()
        {
            if(initialized)return;initialized=true;var catalog=Resources.Load<TextAsset>(CatalogResource);policy=ProtagonistVoicePolicy.Parse(catalog!=null?catalog.text:"");
            var audioObject=new GameObject("Protagonist inner voice");audioObject.transform.SetParent(transform,false);voice=audioObject.AddComponent<AudioSource>();voice.playOnAwake=false;voice.loop=false;voice.spatialBlend=0;voice.priority=32;voice.ignoreListenerPause=false;
            foreach(var entry in policy.Clips)
            {
                var clip=Resources.Load<AudioClip>(entry.Resource);if(clip==null||clip.length<=0){MissingClipCount++;continue;}recordings[entry.Id]=clip;clip.LoadAudioData();
            }
            RefreshVolume();
        }
        public bool PlayPrologue(int index,string fullDescription){Initialize();return Apply(policy.PlayPrologue(index,fullDescription));}
        public void ObserveThought(string current,bool visible,bool blocked){Initialize();Apply(policy.ObserveThought(current,visible,blocked));}
        public void Stop(){if(policy!=null)policy.Stop();StopPlayback();}
        public void RefreshVolume()
        {
            if(voice==null)return;float master=atmosphere!=null?atmosphere.MasterVolume:PlayerPrefs.GetFloat("volume_master",.8f),effects=atmosphere!=null?atmosphere.EffectsVolume:PlayerPrefs.GetFloat("volume_effects",.72f);voice.volume=ProtagonistVoicePolicy.Volume(master,effects);
        }
        bool Apply(ProtagonistVoiceDecision decision)
        {
            switch(decision.Command)
            {
                case ProtagonistVoiceCommand.Stop:StopPlayback();break;
                case ProtagonistVoiceCommand.Pause:if(voice!=null)voice.Pause();break;
                case ProtagonistVoiceCommand.Resume:if(voice!=null&&started)voice.UnPause();break;
                case ProtagonistVoiceCommand.Start:
                    StopPlayback();if(decision.Clip==null||!recordings.TryGetValue(decision.Clip.Id,out var clip)){policy.Finished();return false;}
                    voice.clip=clip;RefreshVolume();if(clip.loadState==AudioDataLoadState.Loaded){StartReadyClip();return true;}
                    if(clip.loadState==AudioDataLoadState.Failed||!Application.isPlaying){policy.Finished();StopPlayback();return false;}
                    loading=StartCoroutine(TesterPresentationPause.Run(this,AwaitAudioData(clip,decision.Clip.Id,generation)));return true;
            }
            return false;
        }
        void StartReadyClip(){voice.Play();started=true;if(policy.Paused)voice.Pause();}
        IEnumerator AwaitAudioData(AudioClip clip,string id,int request)
        {
            float deadline=Time.realtimeSinceStartup+10f;
            while(clip!=null&&clip.loadState!=AudioDataLoadState.Loaded&&clip.loadState!=AudioDataLoadState.Failed&&Time.realtimeSinceStartup<deadline){if(request!=generation||policy.ActiveId!=id)yield break;yield return null;}
            if(request!=generation||policy.ActiveId!=id)yield break;loading=null;
            if(clip==null||clip.loadState!=AudioDataLoadState.Loaded){policy.Finished();StopPlayback();yield break;}
            StartReadyClip();
        }
        void StopPlayback()
        {
            generation++;if(loading!=null){StopCoroutine(loading);loading=null;}started=false;if(voice!=null){voice.Stop();voice.clip=null;}
        }
        void Update()
        {
            RefreshVolume();if(started&&loading==null&&!policy.Paused&&!AudioListener.pause&&voice!=null&&!voice.isPlaying){policy.Finished();voice.clip=null;started=false;}
        }
        void OnDisable(){if(TesterPresentationPause.IsPaused(this))return;Stop();}
        void OnDestroy(){Stop();if(voice!=null){if(Application.isPlaying)Destroy(voice.gameObject);else DestroyImmediate(voice.gameObject);}}
    }
}
