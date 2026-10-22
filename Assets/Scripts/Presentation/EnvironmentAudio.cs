using System.Collections.Generic;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class AmbientAudio
    {
        EnvironmentAudioBank environment;
        Transform acousticListener;float nextDrip=5,nextThunder=25,woodCreakCooldown,toolSoundCooldown;
        string environmentWeather="clear";bool cellarLampPowered=true;
        sealed class EnvironmentLoop {public AudioSource Source;public string Role;public float Level;}
        readonly List<EnvironmentLoop> environmentLoops=new List<EnvironmentLoop>();
        public int EnvironmentClipCount=>environment?.Count??0;
        public string LastEnvironmentRecording {get;private set;}="";
        public void SetAcousticListener(Transform listener){acousticListener=listener;}
        public void SetCellarLampPowered(bool powered){cellarLampPowered=powered;}
        bool InCellar=>roomId=="basement"||roomId=="pump"||(roomId=="corridor"&&acousticListener!=null&&acousticListener.position.z>3);
        Vector3 ListenerPosition=>acousticListener!=null?acousticListener.position:transform.position;
        AudioClip EnvironmentClip(string role,AudioClip fallback=null)=>environment?.Take(role)??fallback;
        public AudioClip GetEnvironmentRecording(string role)=>EnvironmentClip(role);
        void SetupEnvironmentAudio()
        {
            environment=new EnvironmentAudioBank();
            rainSource.clip=EnvironmentClip("rain_light",rainSource.clip);rainSource.Play();
            pulseSource.clip=EnvironmentClip("heartbeat",pulseSource.clip);pulseSource.Play();
            rustle=EnvironmentClip("cloth",rustle);
            AddEnvironmentLoop("rain_heavy",.07f);AddEnvironmentLoop("rain_roof",.035f);
            AddEnvironmentLoop("wind",.045f);AddEnvironmentLoop("draft",.02f);
            AddEnvironmentLoop("garden_day",.023f);AddEnvironmentLoop("garden_night",.023f);
            AddEnvironmentLoop("clock",.055f,new Vector3(1.42f,2.13f,.4f));
            AddEnvironmentLoop("lamp_hum",.045f,new Vector3(4.1f,-.12f,12.2f));
            AddEnvironmentLoop("sleep_breath",.025f);
            SetupUserMachinery();
        }
        void AddEnvironmentLoop(string role,float level,Vector3? position=null)
        {
            var clip=EnvironmentClip(role);if(clip==null)return;
            var owner=new GameObject("Environment / "+role);owner.transform.SetParent(transform,false);
            if(position.HasValue)owner.transform.position=position.Value;
            var source=owner.AddComponent<AudioSource>();source.clip=clip;source.playOnAwake=false;source.loop=true;source.volume=0;
            if(position.HasValue){source.spatialBlend=1;source.minDistance=1;source.maxDistance=12;source.rolloffMode=AudioRolloffMode.Logarithmic;}
            source.Play();environmentLoops.Add(new EnvironmentLoop{Source=source,Role=role,Level=level});
        }
        public void PlayEnvironment(string role,float gain=1f)
        {
            if(role=="wrench"){if(TesterPresentationPause.Time(this)<toolSoundCooldown)return;toolSoundCooldown=TesterPresentationPause.Time(this)+.28f;}
            var clip=EnvironmentClip(role);if(clip==null)return;LastEnvironmentRecording=clip.name;
            SpatialOneShot(clip,ListenerPosition,Mathf.Clamp01(gain)*.55f,false);
        }
        public void PlayFootstepOn(bool concrete,float gain=1f)
        {
            var clip=EnvironmentClip(concrete?"footstep_hard":"footstep_wood",footstep);LastEnvironmentRecording=clip.name;
            OneShot(effectsSource,clip,.58f*gain);
            if(!concrete&&TesterPresentationPause.Time(this)>woodCreakCooldown&&Random.value<.13f){woodCreakCooldown=TesterPresentationPause.Time(this)+2;PlayCreak(.25f);LastEnvironmentRecording=clip.name;}
        }
        public void PlayEnvironmentAt(string role,Vector3 at,float gain=.4f)
        {var clip=EnvironmentClip(role);if(clip==null)return;LastEnvironmentRecording=clip.name;SpatialOneShot(clip,at,gain);}
        void UpdateEnvironmentAudio(float dt,float duck)
        {
            bool cellar=InCellar;float fade=1-Mathf.Exp(-dt*2);
            foreach(var loop in environmentLoops){
                float activity=0;
                switch(loop.Role){
                    case "rain_heavy":activity=rainTarget*(environmentWeather=="red_rain"||environmentWeather.Contains("storm")?1:.35f)*(cellar?.1f:1);break;
                    case "rain_roof":activity=rainTarget*(cellar?.04f:1);break;
                    case "wind":activity=cellar?.02f:environmentWeather.Contains("storm")?1:.35f;break;
                    case "draft":activity=cellar?.8f:.35f;break;
                    case "garden_day":activity=(1-night)*(cellar?.01f:1)*(1-rainTarget*.7f);break;
                    case "garden_night":activity=night*(cellar?.01f:1)*(1-rainTarget*.7f);break;
                    case "clock":activity=roomId=="corridor"&&!cellar?1:0;break;
                    case "lamp_hum":activity=cellar&&cellarLampPowered?generatorPower:0;break;
                    case "sleep_breath":activity=roomId=="bedroom"?night*roomOccupation:0;break;
                    case "pump_water":activity=pumpWorking?1:0;break;
                }
                loop.Source.volume=Mathf.Lerp(loop.Source.volume,activity*loop.Level*MasterVolume*EffectsVolume*duck,fade);
            }
            if(cellar&&roomId=="corridor"&&TesterPresentationPause.Time(this)>nextDrip){nextDrip=TesterPresentationPause.Time(this)+Random.Range(4f,9f);PlayEnvironmentAt("drip",new Vector3(6.2f,-2.65f,13.7f),.23f);}
            if(rainTarget>0&&environmentWeather.Contains("storm")&&TesterPresentationPause.Time(this)>nextThunder){nextThunder=TesterPresentationPause.Time(this)+Random.Range(35f,75f);PlayEnvironmentAt("thunder",ListenerPosition+new Vector3(5,4,-12),cellar?.03f:.13f);}
        }
        void MuteEnvironmentImmediately()
        {
            if(MasterVolume==0||EffectsVolume==0)foreach(var loop in environmentLoops)if(loop.Source!=null)loop.Source.volume=0;
            if(generatorPhaseSource!=null)generatorPhaseSource.volume=.32f*MasterVolume*EffectsVolume;
        }
    }
}
