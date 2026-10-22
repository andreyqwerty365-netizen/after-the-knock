using UnityEngine;
using System.Collections.Generic;

namespace AfterTheKnock
{
    /// <summary>Room soundscape with supplied recordings and procedural fallback.</summary>
    public sealed partial class AmbientAudio : MonoBehaviour
    {
        public float MasterVolume { get; private set; } = .8f;
        public float MusicVolume { get; private set; } = .42f;
        public float EffectsVolume { get; private set; } = .72f;
        public bool HasAudibleSignal => MusicAtmosphereSignalLevel > .00001f || EffectSpeechSignalLevel > .00001f;
        /// <summary>RMS measured from live AudioSource output buffers, including source volume.</summary>
        public float MusicAtmosphereSignalLevel => Mathf.Max(Mathf.Max(musicSignal, ambienceSignal), conversationSignal);
        /// <summary>RMS of the actual effects and character voice output buffers.</summary>
        public float EffectSpeechSignalLevel => Mathf.Max(Mathf.Max(effectSignal, voiceSignal), spatialEffectSignal);
        public float AudibleSignalLevel => Mathf.Max(MusicAtmosphereSignalLevel, EffectSpeechSignalLevel);

        AudioSource dayAirSource, nightAirSource, musicSource, conversationSource, effectsSource, voiceSource, rainSource, pulseSource, generatorSource, roomSource;
        AudioSource tuningNoise,tuningSignal;float tuningStrength;bool tuning;
        float generatorPower=.68f,roomOccupation;string roomId="corridor";
        readonly Dictionary<string,AudioClip> horrorClips=new Dictionary<string,AudioClip>();
        ImportedHorrorAudio imported;
        float walkingAudioTime,nextExteriorAudio=110,lastImportedCue=-100;
        public int ImportedClipCount=>imported?.Count??0;
        public int ImportedCueCount(string cue)=>imported?.CueCount(cue)??0;
        public string LastImportedRecording { get; private set; }="";
        float rainTarget, silenceUntil;
        AudioClip nightBed, dayBed, musicBed, conversationBed, footstep, door, creak, rustle;
        float night = 1f, conversation, tension, targetMusic, targetBed, musicSignal, conversationSignal, ambienceSignal, effectSignal, voiceSignal, spatialEffectSignal;
        bool recordMusicActive;
        public void SetRecordMusicActive(bool active){recordMusicActive=active;}
        readonly float[] signalSamples = new float[256];
        readonly List<AudioSource> spatialEmitters = new List<AudioSource>();
        readonly Dictionary<AudioSource,float> spatialGains = new Dictionary<AudioSource,float>();
        int voiceIndex;
        readonly Dictionary<int,AudioClip> voiceClips = new Dictionary<int,AudioClip>();
        const int Rate = 22050;

        public static AmbientAudio Install(GameObject owner)
        {
            var existing = owner.GetComponent<AmbientAudio>();
            return existing != null ? existing : owner.AddComponent<AmbientAudio>();
        }

        void Awake()
        {
            nightBed = NoiseBed("Night air", 6f, .24f, .18f);
            dayBed = NoiseBed("Day air", 6f, .11f, .15f);
            musicBed = Drone("Manor / uneasy drone", new[] { 55f, 82.41f, 110f }, .055f);
            conversationBed = Drone("Conversation / uncertain undertone", new[] { 65.4f, 68f, 98f }, .026f);
            footstep = NoiseHit("Footstep", .13f, 78f, .32f);
            door = NoiseHit("Old door", .46f, 52f, .34f);
            creak = NoiseHit("Wood creak", .72f, 310f, .19f);
            rustle = NoiseHit("Wall rustle", .40f, 1250f, .09f);
            dayAirSource = Source("Day air", true); nightAirSource = Source("Night air", true);
            musicSource = Source("Music", true); conversationSource = Source("Conversation music", true);
            effectsSource = Source("Effects", false); voiceSource = Source("Visitor voice", false);
            effectsSource.volume=MasterVolume*EffectsVolume;voiceSource.volume=MasterVolume*EffectsVolume;
            dayAirSource.clip=dayBed;nightAirSource.clip=nightBed;musicSource.clip=musicBed;conversationSource.clip=conversationBed;
            dayAirSource.volume=0;nightAirSource.volume=0;musicSource.volume=0;conversationSource.volume=0;
            dayAirSource.Play();nightAirSource.Play();musicSource.Play();conversationSource.Play();
            rainSource=Source("Rain on the roof",true);rainSource.clip=NoiseBed("Uneven roof rain",7f,.28f,.42f);rainSource.Play();
            pulseSource=Source("Body / low pulse",true);pulseSource.clip=HorrorClip("heartbeat");pulseSource.Play();
            foreach(string cue in new[]{"knock","breath","glass","radio","footsteps","whisper"})horrorClips[cue]=HorrorClip(cue);
            generatorSource=Source("Generator / machinery",true);generatorSource.clip=Drone("Generator uneven belt",new[]{43f,87f,132f},.11f);generatorSource.Play();
            roomSource=Source("Room / occupied air",true);roomSource.clip=NoiseBed("Soft cloth and breath",6f,.13f,.16f);roomSource.Play();
            imported=new ImportedHorrorAudio();
            SetupEnvironmentAudio();
        }

        AudioSource Source(string label, bool loop)
        { var source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=loop;source.spatialBlend=0;source.volume=0;return source; }

        /// <summary>Call on day/night, conversation, tension, and generator state changes (or each UI refresh).</summary>
        public void SetState(bool isNight, bool inConversation, float eventTension, float generatorPower)
        {
            night = isNight ? 1f : 0f; conversation = inConversation ? 1f : 0f; tension = Mathf.Clamp01(eventTension);
            targetBed = Mathf.Lerp(.13f, .24f, night) * Mathf.Lerp(.55f, 1f, Mathf.Clamp01(generatorPower));
            this.generatorPower=Mathf.Clamp01(generatorPower);targetMusic = .36f + .13f * conversation + .10f * tension;
            UpdateGeneratorRecording(this.generatorPower);
        }

        public void SetVolumes(float master, float music, float effects)
        {
            MasterVolume=SafeVolume(master,.8f);MusicVolume=SafeVolume(music,.42f);EffectsVolume=SafeVolume(effects,.72f);
            if(dayAirSource!=null)dayAirSource.volume=targetBed*(1-night)*MasterVolume*EffectsVolume;if(nightAirSource!=null)nightAirSource.volume=targetBed*night*MasterVolume*EffectsVolume;
            if(generatorSource!=null)generatorSource.volume=(!recordedGenerator||generatorRunning&&TesterPresentationPause.Time(this)>=generatorLoopReadyAt?generatorPower*.22f:0)*MasterVolume*EffectsVolume;if(roomSource!=null)roomSource.volume=roomOccupation*.08f*MasterVolume*EffectsVolume;
            if(effectsSource!=null)effectsSource.volume=MasterVolume*EffectsVolume;if(voiceSource!=null)voiceSource.volume=MasterVolume*EffectsVolume;
            foreach(var emitter in spatialEmitters)if(emitter!=null&&spatialGains.TryGetValue(emitter,out var gain))emitter.volume=gain*MasterVolume*EffectsVolume;
            if(MasterVolume==0){if(dayAirSource!=null)dayAirSource.volume=0;if(nightAirSource!=null)nightAirSource.volume=0;}
            if(rainSource!=null)rainSource.volume=rainTarget*.24f*MasterVolume*EffectsVolume;
            if(pulseSource!=null)pulseSource.volume=Mathf.Max(0,tension-.25f)*.23f*MasterVolume*EffectsVolume;
            if(MasterVolume==0||MusicVolume==0){if(musicSource!=null)musicSource.volume=0;if(conversationSource!=null)conversationSource.volume=0;}
            MuteEnvironmentImmediately();
            UpdateRadioAudio();
        }
        static float SafeVolume(float value,float fallback)=>float.IsNaN(value)||float.IsInfinity(value)?fallback:Mathf.Clamp01(value);
        public void SetRoom(string room,int residents){roomId=room??"corridor";roomOccupation=roomId=="corridor"?0:Mathf.Clamp01(residents/4f);}
        public void SetRadio(float strength)
        {
            InitializeRadioAudio();tuning=true;tuningStrength=Mathf.Clamp01(strength);UpdateRadioAudio();
        }
        public void StopRadioTuning(){tuning=false;UpdateRadioAudio();if(radioVoice!=null)radioVoice.Stop();if(radioClick!=null)radioClick.Stop();foreach(var source in RadioSources())if(source!=null)source.spatialBlend=0;}
        public void TestSound(){OneShot(effectsSource,door,.95f);PlaySpeechPulse("sound_test",1f);PlayImported(imported?.Take("glass"),transform.position,.8f,false);}

        public void PlayFootstep(float gain=1f) => PlayFootstepOn(InCellar,gain);
        public void PlayDoor(bool opening, float gain=1f) {var clip=EnvironmentClip(opening?"door_open":"door_close",door);LastEnvironmentRecording=clip.name;OneShot(effectsSource,clip,(opening?.68f:.52f)*gain);}
        public void PlayCreak(float gain=1f) {var clip=EnvironmentClip("creak",creak);LastEnvironmentRecording=clip.name;OneShot(effectsSource,clip,.38f*gain);}
        public void PlayRustle(float gain=1f) => OneShot(effectsSource, rustle, .32f * gain);
        public void StopSpeech(){if(voiceSource!=null)voiceSource.Stop();}
        public void PlayCreakAt(Vector3 position,float gain=1f) {var clip=EnvironmentClip("creak",creak);LastEnvironmentRecording=clip.name;SpatialOneShot(clip,position,.38f*gain);}
        public void PlayRustleAt(Vector3 position,float gain=1f) => SpatialOneShot(rustle,position,.32f*gain);
        public void SetWeather(string weather){environmentWeather=weather??"clear";rainTarget=(weather??"").Contains("rain")?weather=="red_rain"?1f:.65f:(weather??"").Contains("storm")?.8f:0;}
        public void DuckFor(float seconds){silenceUntil=Mathf.Max(silenceUntil,TesterPresentationPause.Time(this)+seconds);}
        public void PlayHorrorCue(string cue,Vector3 position,float gain=.75f)
        {var recording=imported?.Take(cue);if(recording!=null){PlayImported(recording,position,gain);return;}var real=EnvironmentClip(cue);if(real!=null){LastEnvironmentRecording=real.name;SpatialOneShot(real,position,gain);return;}if(horrorClips.TryGetValue(cue??"",out var clip))SpatialOneShot(clip,position,gain);}
        public void PlayHorrorPeak(int chapter,Vector3 position,float gain=.75f)=>PlayImported(imported?.Peak(chapter),position,gain,false);
        void PlayImported(ImportedHorrorAudio.Recording recording,Vector3 position,float gain,bool spatial=true)
        {if(recording==null)return;LastImportedRecording=recording.Id;lastImportedCue=TesterPresentationPause.Time(this);SpatialOneShot(recording.Clip,position,recording.Gain*Mathf.Clamp01(gain),spatial);}
        public void AdvanceWalkingAudio(float seconds,Vector3 position)
        {
            walkingAudioTime+=Mathf.Clamp(seconds,0,.2f);
            if(night<.5f||roomId!="corridor"||walkingAudioTime<nextExteriorAudio||TesterPresentationPause.Time(this)-lastImportedCue<20)return;
            nextExteriorAudio=walkingAudioTime+UnityEngine.Random.Range(110f,170f);PlayImported(imported?.Take("night_exterior"),position,1);
        }

        /// <summary>Soft synthetic syllable tied to current speaker ID; call per phrase/typing burst, not per character.</summary>
        public void PlaySpeechPulse(string speakerId, float gain=.36f)
        {
            if (voiceSource == null) return;
            int hash=17;unchecked{foreach(char c in speakerId??"")hash=hash*31+c;}
            float fundamental=105f+(hash&127)*1.45f+(voiceIndex++%3)*17f;
            int voiceKey=Mathf.RoundToInt(fundamental);
            if(!voiceClips.TryGetValue(voiceKey,out var clip)) voiceClips[voiceKey]=clip=VoicePulse("Voice pulse",fundamental,.12f);
            voiceSource.pitch=1f+((hash>>8)&15)*.008f; OneShot(voiceSource,clip,.21f*gain);
        }

        void OneShot(AudioSource source, AudioClip clip, float gain)
        { if(source==null||clip==null)return;source.PlayOneShot(clip,Mathf.Clamp01(gain)); }

        void Update()
        {
            UpdateRadioAudio();
            float dt=Time.unscaledDeltaTime, fade=1f-Mathf.Exp(-dt*1.7f);
            float duck=TesterPresentationPause.Time(this)<silenceUntil?.08f:1f;
            UpdateEnvironmentAudio(dt,duck);
            if(dayAirSource!=null)dayAirSource.volume=Mathf.Lerp(dayAirSource.volume,targetBed*(1-night)*MasterVolume*EffectsVolume*duck,fade);
            if(nightAirSource!=null)nightAirSource.volume=Mathf.Lerp(nightAirSource.volume,targetBed*night*MasterVolume*EffectsVolume*duck,fade);
            if(generatorSource!=null){generatorSource.volume=Mathf.Lerp(generatorSource.volume,generatorPower*(InCellar?.36f:.16f)*MasterVolume*EffectsVolume*duck,fade);generatorSource.pitch=recordedGenerator?1:.70f+generatorPower*.30f;}
            UpdateUserMachinery(duck);
            if(roomSource!=null)roomSource.volume=Mathf.Lerp(roomSource.volume,roomOccupation*.08f*MasterVolume*EffectsVolume*duck,fade);
            if(musicSource!=null)musicSource.volume=Mathf.Lerp(musicSource.volume,targetMusic*MusicVolume*MasterVolume*duck*(recordMusicActive?.12f:1f),fade);
            if(conversationSource!=null)conversationSource.volume=Mathf.Lerp(conversationSource.volume,conversation*.11f*MusicVolume*MasterVolume*duck,fade);
            if(rainSource!=null)rainSource.volume=Mathf.Lerp(rainSource.volume,rainTarget*(InCellar?.015f:.16f)*MasterVolume*EffectsVolume*duck,fade);
            if(pulseSource!=null){pulseSource.volume=Mathf.Lerp(pulseSource.volume,Mathf.Max(0,tension-.25f)*.23f*MasterVolume*EffectsVolume,fade);pulseSource.pitch=.82f+tension*.65f;}
            musicSignal=Measure(musicSource);conversationSignal=Measure(conversationSource);ambienceSignal=Mathf.Max(Mathf.Max(Measure(dayAirSource),Measure(nightAirSource)),Mathf.Max(Measure(rainSource),Measure(pulseSource)));
            effectSignal=Mathf.Max(Measure(effectsSource),Mathf.Max(Measure(generatorSource),Measure(roomSource)));voiceSignal=Measure(voiceSource);
            spatialEffectSignal=0;
            for(int i=spatialEmitters.Count-1;i>=0;i--)
            {
                var emitter=spatialEmitters[i];
                if(emitter==null){spatialGains.Remove(emitter);spatialEmitters.RemoveAt(i);continue;}
                spatialEffectSignal=Mathf.Max(spatialEffectSignal,Measure(emitter));
            }
            // Independent rare events make the soundscape reproducible in normal play while never stacking loudly.
            if(Random.value < dt*(night>.5f ? .028f : .012f)) PlayCreakAt(transform.position+new Vector3(Random.Range(-1.4f,1.4f),.3f,Random.Range(-3.5f,3.5f)),.55f);
            if(Random.value < dt*(night>.5f ? .036f : .008f)) PlayRustleAt(transform.position+new Vector3(Random.Range(-1.4f,1.4f),.2f,Random.Range(-3.5f,3.5f)),.48f);
        }

        float Measure(AudioSource source)
        {
            if(source==null||!source.isPlaying||source.volume<.0001f)return 0;
            source.GetOutputData(signalSamples,0);double sum=0;
            for(int i=0;i<signalSamples.Length;i++)sum+=(double)signalSamples[i]*signalSamples[i];
            return Mathf.Sqrt((float)(sum/signalSamples.Length));
        }

        void SpatialOneShot(AudioClip clip,Vector3 position,float gain,bool spatial=true)
        {
            if(clip==null)return;
            var emitter=new GameObject("Atmosphere / spatial transient");emitter.transform.position=position;
            var source=emitter.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=spatial?.82f:0;source.minDistance=1f;source.maxDistance=8f;
            source.maxDistance=18f;source.rolloffMode=AudioRolloffMode.Logarithmic;source.volume=Mathf.Clamp01(gain)*EffectsVolume*MasterVolume;
            source.clip=clip;source.Play();spatialEmitters.Add(source);spatialGains[source]=Mathf.Clamp01(gain);Destroy(emitter,clip.length+.1f);
        }

        static AudioClip NoiseBed(string name,float seconds,float level,float smooth)
        {
            int n=Mathf.RoundToInt(Rate*seconds);var data=new float[n];uint s=(uint)(name.GetHashCode()*397+71);float filter=0;
            for(int i=0;i<n;i++){s=s*1664525+1013904223;float white=((s>>8)/8388607.5f)-1f;filter=Mathf.Lerp(filter,white,smooth);data[i]=filter*level;}
            return Clip(name,data,true);
        }
        static AudioClip Drone(string name,float[] tones,float level)
        {
            int n=Rate*5;var data=new float[n];for(int i=0;i<n;i++){float t=(float)i/Rate,fade=.5f-.5f*Mathf.Cos(2*Mathf.PI*i/n),sum=0;
                for(int j=0;j<tones.Length;j++)sum+=Mathf.Sin(2*Mathf.PI*tones[j]*t+j*.9f)/(j+1);
                data[i]=sum*level*fade;}
            return Clip(name,data,true);
        }
        static AudioClip NoiseHit(string name,float seconds,float cutoff,float level)
        {
            int n=Mathf.RoundToInt(Rate*seconds);var data=new float[n];uint s=(uint)(name.GetHashCode()*73+13);float filter=0;
            for(int i=0;i<n;i++){s=s*1664525+1013904223;float white=((s>>8)/8388607.5f)-1f;filter=Mathf.Lerp(filter,white,cutoff/Rate*6f);
                float t=(float)i/n,env=Mathf.Pow(1-t,2.4f);data[i]=filter*env*level;}
            return Clip(name,data,false);
        }
        static AudioClip VoicePulse(string name,float hz,float seconds)
        {
            int n=Mathf.Max(1,Mathf.RoundToInt(Rate*seconds));var data=new float[n];
            for(int i=0;i<n;i++){float t=(float)i/Rate,edge=Mathf.Sin(Mathf.PI*i/n);float formant=Mathf.Sin(2*Mathf.PI*hz*t)+.36f*Mathf.Sin(2*Mathf.PI*hz*2.7f*t);
                data[i]=formant*edge*edge*.12f;}
            return Clip(name,data,false);
        }
        static AudioClip HorrorClip(string kind)
        {
            float seconds=kind=="footsteps"?2.2f:kind=="breath"?2.8f:kind=="heartbeat"?1.1f:1.65f;
            int n=Mathf.RoundToInt(Rate*seconds);var data=new float[n];uint seed=47031;float low=0,mid=0;
            float[] hits=kind=="knock"?new[]{.06f,.34f,.68f,1.31f}:kind=="heartbeat"?new[]{.04f,.20f}:new[]{.08f,.61f,1.15f,1.82f};
            for(int i=0;i<n;i++)
            {
                float t=(float)i/Rate;seed=seed*1664525+1013904223;float noise=((seed>>8)/8388607.5f)-1;low=Mathf.Lerp(low,noise,.025f);mid=Mathf.Lerp(mid,noise,.24f);float value=0;
                if(kind=="knock"||kind=="footsteps"||kind=="heartbeat")
                {
                    float hz=kind=="knock"?108:kind=="heartbeat"?49:73;
                    foreach(float at in hits){float x=t-at;if(x>=0&&x<.22f)value+=(Mathf.Sin(x*hz*Mathf.PI*2)*.31f+low*.55f)*Mathf.Exp(-x*(kind=="heartbeat"?22:32))*Mathf.Min(1,x*180);}
                }
                else if(kind=="glass")value=(Mathf.Sin(2*Mathf.PI*731*t)+.35f*Mathf.Sin(2*Mathf.PI*1213*t))*Mathf.Exp(-t*3.6f)*.085f*Mathf.Min(1,t*100);
                else if(kind=="radio")value=(mid-low)*(.15f+.25f*Mathf.Sin(t*31)*Mathf.Sin(t*19))*.5f;
                else if(kind=="breath")value=mid*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t/seconds*Mathf.PI)),2)*(.12f+.06f*Mathf.Sin(t*7));
                else value=(mid-low)*Mathf.Sin(t*29)*(.3f+.2f*Mathf.Sin(t*9))*.30f;
                float edge=Mathf.Min(1,Mathf.Min(t*40,(seconds-t)*15));data[i]=Mathf.Clamp(value*edge,-.65f,.65f);
            }
            return Clip("House / "+kind,data,kind=="heartbeat");
        }
        static AudioClip Clip(string name,float[] samples,bool loop)
        {var clip=AudioClip.Create(name,samples.Length,1,Rate, false);clip.SetData(samples,0);clip.name=name;return clip;}
    }
}
