#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace AfterTheKnock
{
    public static class ImportedAudioSmoke
    {
        public static void Run()
        {
            try{
                var catalog=Resources.Load<TextAsset>("Audio/HorrorImported/catalog");Need(catalog!=null,"recording catalog present");
                var entries=D.List(D.Get(D.Map(Json.Parse(catalog.text.TrimStart('\uFEFF'))),"clips"));Need(entries.Count==16,"all sixteen supplied recordings imported");
                var report=new System.Text.StringBuilder("id,seconds,channels,frequency,peak,rms\n");
                foreach(var raw in entries){var e=D.Map(raw);string id=Convert.ToString(D.Get(e,"id"));var clip=Resources.Load<AudioClip>(Convert.ToString(D.Get(e,"resource")));Need(clip!=null&&clip.length>0,"valid imported recording: "+id);clip.LoadAudioData();var data=new float[clip.samples*clip.channels];Need(clip.GetData(data,0),"readable recording: "+id);double sum=0;float peak=0;foreach(float v in data){Need(!float.IsNaN(v)&&!float.IsInfinity(v),"finite signal: "+id);peak=Mathf.Max(peak,Mathf.Abs(v));sum+=v*v;}Need(peak>.001f,"non-silent recording: "+id);report.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,"{0},{1:F3},{2},{3},{4:F5},{5:F5}\n",id,clip.length,clip.channels,clip.frequency,peak,Math.Sqrt(sum/data.Length));}
                Directory.CreateDirectory(".runtime");File.WriteAllText(".runtime/imported-audio-analysis.csv",report.ToString());
                var root=new GameObject("Imported audio acceptance");var audio=AmbientAudio.Install(root);if(!Application.isPlaying)root.SendMessage("Awake");
                var count=typeof(AmbientAudio).GetProperty("ImportedClipCount");Need(count!=null&&Convert.ToInt32(count.GetValue(audio))==16,"runtime bank must contain sixteen imported clips");
                var cue=typeof(AmbientAudio).GetMethod("ImportedCueCount");Need(cue!=null,"runtime routes imported recordings");foreach(string kind in new[]{"breath","glass","radio","whisper","climax"})Need(Convert.ToInt32(cue.Invoke(audio,new object[]{kind}))>0,"imported cue: "+kind);
                var bank=new ImportedHorrorAudio();var first=bank.Take("whisper");var second=bank.Take("whisper");Need(first.Id!=second.Id,"successive whispers use different recordings");Need(bank.Peak(4).Id=="female_scream","fourth chapter has its own peak");Need(bank.Take("absent")==null,"unknown cues retain procedural fallback");
                audio.SetVolumes(0,1,1);foreach(var source in root.GetComponents<AudioSource>())Need(source.volume==0,"master zero immediately mutes every layer");
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("IMPORTED_AUDIO_SMOKE_OK: 16 decoded recordings, runtime routing, master mute");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    }
}
#endif
