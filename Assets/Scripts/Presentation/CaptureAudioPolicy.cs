using System;
using System.IO;
using UnityEngine;
namespace AfterTheKnock
{
    public static class CaptureAudioPolicy
    {
        public static bool IsCapture=>Array.IndexOf(Environment.GetCommandLineArgs(),"-captureDir")>=0;
        static bool deviceSessionMuted;static string captureDirectory;static float nextPoll;
        public static bool Muted=>IsCapture&&(AudioListener.volume==0||deviceSessionMuted);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void MuteCaptureOutput()
        {
            if(!IsCapture)return;
            // Keep output silent until the launcher verifies an OS mute for this process.
            AudioListener.volume=0;
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-captureDir");captureDirectory=at>=0&&at+1<args.Length?args[at+1]:"";
            Debug.Log("CAPTURE_AUDIO_MUTED: listener volume=0 before scene load");
            var monitor=new GameObject("Muted capture output monitor");UnityEngine.Object.DontDestroyOnLoad(monitor);monitor.AddComponent<CaptureAudioMonitor>();
        }
        internal static void CheckDeviceSession()
        {
            if(deviceSessionMuted||string.IsNullOrEmpty(captureDirectory)||Time.realtimeSinceStartup<nextPoll)return;nextPoll=Time.realtimeSinceStartup+.1f;
            string path=Path.Combine(captureDirectory,"audio-muted-confirmed.json");if(!File.Exists(path))return;
            try
            {
                var proof=D.Map(Json.Parse(File.ReadAllText(path)));
                if(!D.B(proof,"muted")||D.I(proof,"process_id")!=System.Diagnostics.Process.GetCurrentProcess().Id)return;
                deviceSessionMuted=true;AudioListener.volume=1;
                Debug.Log("CAPTURE_AUDIO_MUTED: verified Windows process session mute; source buffers enabled");
            }
            catch(Exception){/* A partial or invalid proof never enables listener output. */}
        }
    }
    public sealed class CaptureAudioMonitor:MonoBehaviour
    {void Update(){CaptureAudioPolicy.CheckDeviceSession();}}
}
