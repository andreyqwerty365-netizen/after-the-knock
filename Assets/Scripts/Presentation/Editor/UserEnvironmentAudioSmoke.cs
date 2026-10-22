#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace AfterTheKnock
{
    public static class UserEnvironmentAudioSmoke
    {
        public static void Run()
        {
            try {
                var catalog=Resources.Load<TextAsset>("Audio/UserEnvironment/catalog");Need(catalog!=null,"user environment catalog is installed");
                var rows=D.List(D.Get(D.Map(Json.Parse(catalog.text)),"clips"));Need(rows.Count>=13,"generator phases and supplied effects available");
                foreach(var row in rows){var e=D.Map(row);var clip=Resources.Load<AudioClip>(D.S(e,"resource"));Need(clip!=null&&clip.length>0,"decode "+D.S(e,"id"));clip.LoadAudioData();var data=new float[clip.samples*clip.channels];Need(clip.GetData(data,0),"read recording");Need(data.All(v=>!float.IsNaN(v)&&!float.IsInfinity(v))&&data.Max(v=>Mathf.Abs(v))>.001,"finite audible recording");if(D.B(e,"loop"))Need(Mathf.Abs(data[0]-data[data.Length-1])<.02f,"loop joins without a click");}
                var bank=new EnvironmentAudioBank();foreach(string role in new[]{"generator_start","generator_run","generator_stop","pump_water","glass_break","wall_knock","wall_scratch","wall_impact","window_knock","window_move"})Need(bank.Take(role)!=null,"role wired: "+role);
                Need(bank.Take("glass_break")!=bank.Take("glass_break"),"different glass impacts alternate");
                var root=new GameObject("User audio acceptance");var audio=AmbientAudio.Install(root);if(!Application.isPlaying)root.SendMessage("Awake");
                Need(root.GetComponentsInChildren<AudioSource>().Any(s=>s.clip!=null&&s.clip.name=="generator_run"),"recorded engine replaces drone");
                var pump=typeof(AmbientAudio).GetMethod("SetPumpWorking");Need(pump!=null,"pump follows handle hold/release");pump.Invoke(audio,new object[]{true});audio.SetVolumes(0,1,1);Need(root.GetComponentsInChildren<AudioSource>().All(s=>s.volume==0),"new loops obey master mute");pump.Invoke(audio,new object[]{false});
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("USER_ENVIRONMENT_AUDIO_SMOKE_OK: "+rows.Count+" decoded clips, generator phases, loop joins, glass variation, pump, mute");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    }
}
#endif
