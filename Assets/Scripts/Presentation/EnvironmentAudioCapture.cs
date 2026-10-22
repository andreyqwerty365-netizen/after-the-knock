using System;
using System.Collections;
using System.Linq;
using UnityEngine;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        IEnumerator CaptureEnvironmentAudio()
        {
            BeginGame();Model.NewGame();yield return new WaitForSecondsRealtime(.5f);
            if(!CaptureCheck(atmosphere.EnvironmentClipCount==66,"all 48 existing and 18 user environment clips loaded in standalone"))yield break;
            var samples=new float[512];atmosphere.SetVolumes(.8f,0,.72f);
            foreach(string role in new[]{"door_open","door_close","switch","knock","primer","wrench","page","drip","cloth","bandage","dish","footstep_wood","footstep_hard","glass_break","wall_knock","wall_scratch","wall_impact","window_knock","window_move","bed_creak"}){
                foreach(var s in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(s=>!s.loop))s.Stop();
                atmosphere.PlayEnvironment(role,.85f);string recording=atmosphere.LastEnvironmentRecording;
                var clip=Resources.Load<AudioClip>("Audio/Mixkit/"+recording)??Resources.Load<AudioClip>("Audio/UserEnvironment/"+recording);
                var source=UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).FirstOrDefault(s=>s.clip==clip&&s.isPlaying);
                if(!CaptureCheck(source!=null,"actual source plays "+role))yield break;
                double peakRms=0;for(int i=0;i<12;i++){yield return new WaitForSecondsRealtime(.025f);if(source==null)break;source.GetOutputData(samples,0);peakRms=Math.Max(peakRms,Math.Sqrt(samples.Sum(v=>(double)v*v)/samples.Length));}
                if(!CaptureCheck(peakRms>.00001,"real output for "+role))yield break;
                atmosphere.SetVolumes(.8f,0,0);if(!CaptureCheck(source==null||source.volume==0,"effects mute "+role))yield break;
                atmosphere.SetVolumes(0,0,.72f);if(!CaptureCheck(source==null||source.volume==0,"master mute "+role))yield break;
                if(source!=null)source.Stop();atmosphere.SetVolumes(.8f,0,.72f);Debug.Log("ENVIRONMENT_EFFECT_PLAYER_OK: "+role+" rms="+peakRms.ToString("F6"));
            }
            World.SetInputEnabled(true);World.PlacePlayer(new Vector3(0,.06f,-4),0);atmosphere.SetRoom("corridor",0);atmosphere.SetWeather("clear");
            World.MovePlayer(new Vector2(0,1),.2f);World.MovePlayer(new Vector2(0,1),.2f);
            if(!CaptureCheck(atmosphere.LastEnvironmentRecording.Contains("footstep_wood_kenney"),"corridor movement plays actual wood steps"))yield break;
            World.PlacePlayer(new Vector3(4.1f,BasementWorld.Floor+.04f,11.6f),0);
            World.MovePlayer(new Vector2(0,1),.2f);World.MovePlayer(new Vector2(0,1),.2f);
            Debug.Log("ENVIRONMENT_MOVE_PROBE: "+World.Controller.transform.position+" "+World.Eye.transform.position+" "+atmosphere.LastEnvironmentRecording);
            if(!CaptureCheck(atmosphere.LastEnvironmentRecording.Contains("footstep_hard_kenney"),"cellar movement plays actual concrete steps"))yield break;
            Debug.Log("ENVIRONMENT_SURFACES_PLAYER_OK: physical corridor and cellar footsteps");
            World.SetInputEnabled(false);World.PlacePlayer(new Vector3(0,.06f,-4),0);atmosphere.SetWeather("red_rain");yield return new WaitForSecondsRealtime(1);
            foreach(string role in new[]{"rain_light","rain_heavy","rain_roof","wind","clock"}){
                var source=UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).FirstOrDefault(s=>s.clip!=null&&s.clip.name==role&&s.loop&&s.volume>.00001f);
                if(!CaptureCheck(source!=null,"weather/clock loop is active: "+role))yield break;
                double rms=0;for(int i=0;i<8;i++){yield return new WaitForSecondsRealtime(.04f);source.GetOutputData(samples,0);rms=Math.Max(rms,Math.Sqrt(samples.Sum(v=>(double)v*v)/samples.Length));}
                if(!CaptureCheck(rms>.000001,"loop has actual output: "+role))yield break;
                Debug.Log("ENVIRONMENT_LOOP_PLAYER_OK: "+role+" rms="+rms.ToString("F6"));
            }
            World.PlacePlayer(new Vector3(3.25f,BasementWorld.Floor+.04f,11),0);atmosphere.SetCellarLampPowered(true);yield return new WaitForSecondsRealtime(.6f);
            var hum=UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).First(s=>s.clip!=null&&s.clip.name=="lamp_hum");
            if(!CaptureCheck(hum.volume>0,"powered cellar lamp hum"))yield break;
            atmosphere.SetCellarLampPowered(false);yield return new WaitForSecondsRealtime(1.5f);
            if(!CaptureCheck(hum.volume<.004,"switched off bulb fades out"))yield break;
            atmosphere.SetState(false,false,.2f,0);yield return new WaitForSecondsRealtime(.1f);
            atmosphere.SetState(false,false,.2f,.75f);
            var engine=atmosphere.GetComponentsInChildren<AudioSource>().First(s=>s.clip!=null&&s.clip.name=="generator_run");
            var phase=atmosphere.GetComponentsInChildren<AudioSource>().First(s=>s.clip!=null&&s.clip.name=="generator_start");
            if(!CaptureCheck(phase.isPlaying&&!engine.isPlaying,"engine starts with recorded ignition before loop"))yield break;
            yield return new WaitForSecondsRealtime(4.5f);
            if(!CaptureCheck(engine.isPlaying,"engine loop starts after ignition"))yield break;
            engine.GetOutputData(samples,0);if(!CaptureCheck(Math.Sqrt(samples.Sum(v=>(double)v*v)/samples.Length)>.000001,"recorded engine has real output"))yield break;
            atmosphere.SetState(false,false,.2f,.75f);if(!CaptureCheck(!phase.isPlaying,"refresh does not replay ignition"))yield break;
            atmosphere.SetGeneratorIsolated(true);if(!CaptureCheck(!engine.isPlaying&&phase.isPlaying&&phase.clip.name=="generator_stop","isolation plays recorded shutdown and stops loop"))yield break;
            atmosphere.SetVolumes(.8f,0,0);if(!CaptureCheck(phase.volume==0&&engine.volume==0,"engine phases obey effects mute"))yield break;
            atmosphere.SetState(false,false,.2f,0);atmosphere.SetGeneratorIsolated(false);atmosphere.SetVolumes(.8f,0,.72f);
            yield return new WaitForSecondsRealtime(.3f);if(!CaptureCheck(!engine.isPlaying,"unpowered engine stays silent"))yield break;
            Debug.Log("ENVIRONMENT_GENERATOR_PLAYER_OK: recorded ignition, delayed loop, no duplicate starts, shutdown, power and mute");
            World.PlacePlayer(new Vector3(.95f,BasementWorld.Floor+.04f,13.6f),0);
            atmosphere.SetPumpWorking(true);yield return new WaitForSecondsRealtime(.65f);
            var pump=atmosphere.GetComponentsInChildren<AudioSource>().First(s=>s.clip!=null&&s.clip.name=="pump_water");
            double pumpRms=0;for(int i=0;i<8;i++){pump.GetOutputData(samples,0);pumpRms=Math.Max(pumpRms,Math.Sqrt(samples.Sum(v=>(double)v*v)/samples.Length));yield return new WaitForSecondsRealtime(.04f);}
            if(!CaptureCheck(pump.isPlaying&&pumpRms>.000001,"working pump has real water output"))yield break;
            atmosphere.SetPumpWorking(false);if(!CaptureCheck(!pump.isPlaying&&pump.volume==0,"released pump immediately stops"))yield break;
            atmosphere.SetPumpWorking(true);yield return new WaitForSecondsRealtime(.1f);CloseModal();if(!CaptureCheck(!pump.isPlaying,"closing equipment stops pump"))yield break;
            Debug.Log("ENVIRONMENT_PUMP_PLAYER_OK: actual water loop, hold/release and modal cleanup");
            bool firstGlass=atmosphere.PlayHouseDisturbance("glass",World.Eye.transform.position,.4f),duplicateGlass=atmosphere.PlayHouseDisturbance("glass",World.Eye.transform.position,.4f);
            if(!CaptureCheck(firstGlass&&!duplicateGlass&&atmosphere.LastEnvironmentRecording.StartsWith("glass_"),"glass scare uses real break and respects cooldown"))yield break;
            Debug.Log("ENVIRONMENT_HOUSE_PLAYER_OK: recorded glass scare with cooldown");
            atmosphere.SetVolumes(0,1,1);yield return new WaitForSecondsRealtime(.35f);AudioListener.GetOutputData(samples,0);
            if(!CaptureCheck(Math.Sqrt(samples.Sum(v=>(double)v*v)/samples.Length)<.00001,"master mutes real listener including new loops"))yield break;
            RestoreCapturePreferences();Debug.Log("ENVIRONMENT_AUDIO_PLAYER_OK: 66 recordings, actual output, surfaces, weather, lamp, generator, pump, rare glass, master/effects mute");Application.Quit(0);
        }
    }
}
