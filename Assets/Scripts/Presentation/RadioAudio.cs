using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class AmbientAudio
    {
        AudioSource radioVoice,radioClick;AudioClip radioSyllable,radioTick;float nextRadioClick;int syllableIndex;
        AudioSource[] radioEmitters=new AudioSource[0];
        public float RadioOutputLevel=>Mathf.Max(Measure(tuningNoise),Mathf.Max(Measure(tuningSignal),Measure(radioVoice)));
        AudioSource RadioSource(string label,bool loop)
        {
            var owner=new GameObject(label);owner.transform.SetParent(transform,false);var source=owner.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=loop;source.volume=0;source.dopplerLevel=0;source.minDistance=2;source.maxDistance=8;
            var low=owner.AddComponent<AudioLowPassFilter>();low.cutoffFrequency=1900;var high=owner.AddComponent<AudioHighPassFilter>();high.cutoffFrequency=280;
            return source;
        }
        AudioSource[] RadioSources()=>radioEmitters;
        void InitializeRadioAudio()
        {
            if(tuningNoise!=null)return;
            tuningNoise=RadioSource("Radio / tuning hiss",true);tuningNoise.clip=EnvironmentClip("radio_static",NoiseBed("Dial hiss",4,.3f,.75f));
            tuningSignal=RadioSource("Radio / carrier",true);tuningSignal.clip=Drone("Weak emergency carrier",new[]{360f,720f},.018f);
            radioVoice=RadioSource("Radio / broken syllables",false);radioSyllable=VoicePulse("Unintelligible radio syllable",137,.14f);
            radioClick=RadioSource("Radio / dial detents",false);
            const int count=661;var samples=new float[count];for(int i=0;i<count;i++){float t=(float)i/22050;samples[i]=Mathf.Sin(t*2400)*Mathf.Exp(-t*190)*.36f;}
            radioTick=AudioClip.Create("Metal dial tick",count,1,22050,false);radioTick.SetData(samples,0);radioClick.clip=radioTick;
            radioEmitters=new[]{tuningNoise,tuningSignal,radioVoice,radioClick};
            tuningNoise.Play();tuningSignal.Play();
        }
        void UpdateRadioAudio()
        {
            float gain=tuning?MasterVolume*EffectsVolume:0;
            if(tuningNoise!=null)tuningNoise.volume=(.025f+(1-tuningStrength)*.15f)*gain;
            if(tuningSignal!=null)tuningSignal.volume=tuningStrength*.13f*gain;
            if(radioVoice!=null)radioVoice.volume=.46f*gain;
            if(radioClick!=null)radioClick.volume=.22f*gain;
        }
        public void SetRadioDirection(Camera picturedEye,Vector3 picturedSpeaker)
        {
            if(picturedEye==null||acousticListener==null)return;var local=picturedEye.transform.InverseTransformPoint(picturedSpeaker).normalized*1.4f;
            Vector3 position=acousticListener.TransformPoint(local);
            foreach(var source in RadioSources())if(source!=null){source.transform.position=position;source.spatialBlend=.85f;}
        }
        public void PlayRadioSyllable()
        {
            if(!tuning||radioVoice==null)return;radioVoice.pitch=.89f+(syllableIndex++%5)*.047f;radioVoice.PlayOneShot(radioSyllable,.6f);
        }
        public void PlayRadioDialClick()
        {
            if(!tuning||radioClick==null||TesterPresentationPause.Time(this)<nextRadioClick)return;nextRadioClick=TesterPresentationPause.Time(this)+.055f;radioClick.PlayOneShot(radioTick,.65f);
        }
    }
}
