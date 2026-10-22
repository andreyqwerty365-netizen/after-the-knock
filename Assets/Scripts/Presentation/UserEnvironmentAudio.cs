using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class AmbientAudio
    {
        AudioSource generatorPhaseSource;bool recordedGenerator,generatorStateKnown,generatorRunning,generatorIsolated,pumpWorking;
        float generatorLoopReadyAt,nextHouseDisturbance;int houseKnockIndex;
        void SetupUserMachinery()
        {
            var clip=EnvironmentClip("generator_run");if(clip==null)return;
            generatorSource.Stop();generatorSource.volume=0;
            var owner=new GameObject("Environment / diesel generator");owner.transform.SetParent(transform,false);owner.transform.position=new Vector3(1.7f,-2.19f,11.3f);
            generatorSource=owner.AddComponent<AudioSource>();generatorSource.playOnAwake=false;generatorSource.loop=true;generatorSource.clip=clip;
            generatorSource.volume=0;generatorSource.spatialBlend=1;generatorSource.minDistance=1.8f;generatorSource.maxDistance=24;
            generatorPhaseSource=owner.AddComponent<AudioSource>();generatorPhaseSource.playOnAwake=false;generatorPhaseSource.volume=0;
            generatorPhaseSource.spatialBlend=1;generatorPhaseSource.minDistance=1.8f;generatorPhaseSource.maxDistance=24;recordedGenerator=true;
            AddEnvironmentLoop("pump_water",.18f,new Vector3(.95f,-2.26f,14.52f));SetPumpWorking(false);
        }
        void UpdateGeneratorRecording(float power)
        {
            if(!recordedGenerator)return;bool running=power>0&&!generatorIsolated;
            if(generatorStateKnown&&running!=generatorRunning){
                generatorSource.Stop();var phase=EnvironmentClip(running?"generator_start":"generator_stop");
                generatorPhaseSource.Stop();generatorPhaseSource.clip=phase;
                generatorLoopReadyAt=TesterPresentationPause.Time(this)+(running&&phase!=null?phase.length-.18f:0);
                if(phase!=null){generatorPhaseSource.volume=.32f*MasterVolume*EffectsVolume;generatorPhaseSource.Play();LastEnvironmentRecording=phase.name;}
            }
            generatorStateKnown=true;generatorRunning=running;
            if(!running){generatorSource.Stop();generatorSource.volume=0;}
        }
        public void SetGeneratorIsolated(bool isolated){generatorIsolated=isolated;UpdateGeneratorRecording(generatorPower);}
        public void SetPumpWorking(bool working)
        {
            pumpWorking=working;
            foreach(var loop in environmentLoops)if(loop.Role=="pump_water"){
                if(working){if(!loop.Source.isPlaying)loop.Source.Play();}
                else {loop.Source.Stop();loop.Source.volume=0;}
            }
        }
        void UpdateUserMachinery(float duck)
        {
            if(!recordedGenerator)return;
            if(generatorRunning&&TesterPresentationPause.Time(this)>=generatorLoopReadyAt&&!generatorSource.isPlaying)generatorSource.Play();
            if(!generatorRunning||TesterPresentationPause.Time(this)<generatorLoopReadyAt)generatorSource.volume=0;
            generatorSource.pitch=1;
            generatorPhaseSource.volume=.32f*MasterVolume*EffectsVolume*duck;
        }
        public bool PlayHouseDisturbance(string kind,Vector3 position,float gain=.55f)
        {
            string role=kind=="glass"?"glass_break":kind=="knock"?(++houseKnockIndex%4==0?"window_knock":"wall_knock"):kind=="scratch"?"wall_scratch":kind=="impact"?"wall_impact":kind=="window"?"window_move":"";
            if(role.Length==0||TesterPresentationPause.Time(this)<nextHouseDisturbance)return false;
            var clip=EnvironmentClip(role);if(clip==null)return false;
            nextHouseDisturbance=TesterPresentationPause.Time(this)+45;LastEnvironmentRecording=clip.name;SpatialOneShot(clip,position,Mathf.Clamp01(gain));return true;
        }
    }
}
