using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace AfterTheKnock
{
    [DefaultExecutionOrder(10000)]
    public sealed class ReferenceCorridorCapture : MonoBehaviour
    {
        CorridorWorld world;int minute=720;float generator=1;bool recording;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {if(Array.IndexOf(Environment.GetCommandLineArgs(),"-referenceCapture")>=0)new GameObject("Reference corridor runtime acceptance").AddComponent<ReferenceCorridorCapture>();}
        IEnumerator Start()
        {
            yield return null;yield return null;
            var view=UnityEngine.Object.FindFirstObjectByType<ShelterView>();view.BeginGame();world=view.World;
            foreach(var canvas in view.GetComponentsInChildren<Canvas>(true))canvas.enabled=false;
            world.SetInputEnabled(false);QualitySettings.pixelLightCount=12;QualitySettings.shadowResolution=ShadowResolution.VeryHigh;QualitySettings.shadowDistance=30;
            string directory=Path.Combine(Application.dataPath,"../../..","docs/corridor-reference/runtime");
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-captureDir");if(index>=0&&index+1<args.Length)directory=args[index+1];Directory.CreateDirectory(directory);
            Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(1);
            recording=true;world.PlacePlayer(new Vector3(0,.04f,2.65f),180,-2);
            foreach(string phase in new[]{"day","night","ceiling","reverse","generator_off","neighbor_day","mirror_night","generator_on_night","generator_off_night"})
            {
                minute=phase.Contains("night")?1380:720;generator=phase.StartsWith("generator_off")?0:1;world.Lighting.SetDay(2);
                world.PlacePlayer(new Vector3(0,.04f,2.65f),180,-2);
                if(phase=="ceiling")world.PlacePlayer(new Vector3(0,.04f,-2),180,-25);
                if(phase=="reverse")world.PlacePlayer(new Vector3(0,.04f,-9.9f),0,-2);
                if(phase=="neighbor_day")world.FocusPointForCapture("neighbor");
                if(phase=="mirror_night")world.FocusPointForCapture("mirror");
                yield return new WaitForSecondsRealtime(.8f);yield return new WaitForEndOfFrame();
                CaptureCamera(Path.Combine(directory,phase+".png"));
                if(phase=="neighbor_day")Need(world.Lighting.SecondWindowDayIntensity>.1f,"second window supplies daylight");
                Need(world.MainLamp.enabled&&world.MainLamp.intensity>.5f,"visible candles must burn in "+phase);
                var ceilings=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(world.GetComponentsInChildren<Light>(true),l=>l.name.StartsWith("Generator chandelier pool")));
                Need(ceilings.Length==3&&System.Linq.Enumerable.All(ceilings,l=>generator>0?l.enabled&&l.intensity>2f:!l.enabled&&l.intensity<.001f),"ceiling light follows generator in "+phase);
                Need(RenderSettings.ambientLight.maxColorComponent<.0001f,"ambient fill stays zero");
                Need(!world.Eye.GetComponent<HorrorCameraEffect>().LocalVisibilityLamp.enabled,"camera contributes no hidden fill");
                Need(world.Eye.GetComponent<HorrorCameraEffect>().PixelGridWidth==Screen.width,"native-resolution texture detail: grid="+world.Eye.GetComponent<HorrorCameraEffect>().PixelGridWidth+", screen="+Screen.width+"x"+Screen.height+", eye="+world.Eye.pixelWidth+"x"+world.Eye.pixelHeight+", supported="+world.Eye.GetComponent<HorrorCameraEffect>().IsSupported);
            }
            world.PlacePlayer(new Vector3(0,.04f,2.65f),180,-2);
            Need(world.DoorCount==4,"all gameplay hinges retained");
            Need(world.Points["neighbor"].transform.position.x< -1,"second window remains on right wall");
            Need(world.Lighting.SecondWindowNightIntensity>0,"second window retains faint moonlight at night");
            Need(world.Points.ContainsKey("window")&&world.Points.ContainsKey("clock")&&world.Points.ContainsKey("radio"),"reference objects retain their interactions");
            Debug.Log("REFERENCE_RUNTIME_OK: native 1920x1080 camera, original window view, both right-wall windows, candles without generator, second-window daylight, no ambient or camera fill, four physical doors");Application.Quit(0);
        }
        void LateUpdate(){if(recording&&world!=null){world.Lighting.SetTime(minute,"clear");world.Lighting.SetAtmosphere(generator,0);world.SetInputEnabled(false);}}
        void CaptureCamera(string path)
        {
            // Hidden Windows players skip presenting to the desktop; explicitly render the production camera.
            var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGBHalf);target.Create();
            var previous=RenderTexture.active;var original=world.Eye.targetTexture;
            var pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try
            {
                world.Eye.targetTexture=target;world.Eye.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,1920,1080),0,0);pixels.Apply();File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally{world.Eye.targetTexture=original;RenderTexture.active=previous;target.Release();Destroy(target);Destroy(pixels);}
        }
        static void Need(bool condition,string message){if(!condition){Debug.LogError("REFERENCE_RUNTIME_FAIL: "+message);Application.Quit(1);throw new InvalidOperationException(message);}}
    }
}
