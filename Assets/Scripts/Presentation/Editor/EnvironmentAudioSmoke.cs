#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace AfterTheKnock
{
    public static class EnvironmentAudioSmoke
    {
        public static void Run()
        {
            try {
                foreach(string asset in AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Resources/Audio/Mixkit"}))AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(asset),ImportAssetOptions.ForceUpdate);
                var bankType=Type.GetType("AfterTheKnock.EnvironmentAudioBank, Assembly-CSharp");
                Need(bankType!=null,"real environment recording bank must exist");
                var catalog=Resources.Load<TextAsset>("Audio/Mixkit/catalog");Need(catalog!=null,"Mixkit catalog available in Resources");
                var rows=D.List(D.Get(D.Map(Json.Parse(catalog.text.TrimStart('\uFEFF'))),"clips"));Need(rows.Count>=38,"selected environment recordings are installed");
                var csv=new System.Text.StringBuilder("id,role,seconds,peak,rms\n");
                foreach(var raw in rows){var e=D.Map(raw);string id=D.S(e,"id"),role=D.S(e,"role");var clip=Resources.Load<AudioClip>(D.S(e,"resource"));Need(clip!=null&&clip.length>0,"decode "+id);clip.LoadAudioData();var data=new float[clip.samples*clip.channels];Need(clip.GetData(data,0),"read audio "+id);double sum=0;float peak=0;foreach(float v in data){Need(!float.IsNaN(v)&&!float.IsInfinity(v),"finite audio "+id);peak=Mathf.Max(peak,Mathf.Abs(v));sum+=v*v;}Need(peak>.001f,"audible recording "+id);if(role=="footstep_hard"||role=="footstep_wood")Need(clip.length>=.1f&&clip.length<=.45f,"steps are individual impacts rather than entire walks");csv.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,"{0},{1},{2:F3},{3:F5},{4:F5}\n",id,role,clip.length,peak,Math.Sqrt(sum/data.Length));}
                var bank=Activator.CreateInstance(bankType);var take=bankType.GetMethod("Take");
                var first=(AudioClip)take.Invoke(bank,new object[]{"footstep_hard"});var second=(AudioClip)take.Invoke(bank,new object[]{"footstep_hard"});Need(first!=null&&second!=null&&first!=second,"consecutive footsteps use different impacts");Need(take.Invoke(bank,new object[]{"unknown"})==null,"unknown roles preserve fallback");
                var root=new GameObject("Environment audio acceptance");var audio=AmbientAudio.Install(root);if(!Application.isPlaying)root.SendMessage("Awake");
                var play=typeof(AmbientAudio).GetMethod("PlayFootstepOn");Need(play!=null,"walking supports different surfaces");
                var last=typeof(AmbientAudio).GetProperty("LastEnvironmentRecording");Need(last!=null,"actual selected clip can be verified");
                play.Invoke(audio,new object[]{true,1f});Need(Convert.ToString(last.GetValue(audio)).Contains("footstep_hard"),"concrete chooses real hard surface recording");
                play.Invoke(audio,new object[]{false,1f});Need(Convert.ToString(last.GetValue(audio)).Contains("footstep_wood"),"wood chooses prepared recording");
                audio.PlayDoor(true);Need(Convert.ToString(last.GetValue(audio)).Contains("door_open"),"opening uses its own recording");audio.PlayDoor(false);Need(Convert.ToString(last.GetValue(audio)).Contains("door_close"),"closing uses a different recording");
                typeof(AmbientAudio).GetMethod("PlayEnvironment").Invoke(audio,new object[]{"switch",1f});Need(Convert.ToString(last.GetValue(audio)).Contains("switch"),"switch uses actual electric switch");
                audio.SetVolumes(0,1,1);Need(root.GetComponentsInChildren<AudioSource>().All(s=>s.volume==0),"master zero immediately mutes every new source");
                UnityEngine.Object.DestroyImmediate(root);Directory.CreateDirectory(".runtime");File.WriteAllText(".runtime/environment-audio-analysis.csv",csv.ToString());
                Debug.Log("ENVIRONMENT_AUDIO_SMOKE_OK: "+rows.Count+" decoded clips, surface variation, doors, switch, mute");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    }
}
#endif
