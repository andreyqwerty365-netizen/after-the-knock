#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class AtmosphereSmoke
    {
        static void Need(bool ok,string text){if(!ok)throw new InvalidOperationException("ATMOSPHERE_FAIL: "+text);}
        static MonoBehaviour[] Dust(GameObject owner)=>owner.GetComponentsInChildren<MonoBehaviour>(true).Where(x=>x!=null&&x.GetType().Name=="AtmosphericLightDust").ToArray();
        static void VerifyDust(GameObject owner)
        {
            var dust=Dust(owner);Need(dust.Length>0,"real illuminated dust component must be installed");
            foreach(var effect in dust)
            {
                var particles=effect.GetComponentInChildren<ParticleSystem>(true);Need(particles!=null,"dust is a real ParticleSystem");
                Need(particles.main.maxParticles<=160,"dust has a bounded particle budget");
                var renderer=particles.GetComponent<ParticleSystemRenderer>();Need(renderer!=null&&renderer.sharedMaterial!=null&&renderer.sharedMaterial.shader.isSupported,"dust shader supports current render pipeline");
            }
        }
        static void VerifyStopped(GameObject owner)
        {
            foreach(var effect in Dust(owner))
            {
                var particles=effect.GetComponentInChildren<ParticleSystem>(true);Need(!particles.isPlaying&&particles.particleCount==0,"unpowered dust stops and clears immediately");
                var rays=effect.GetType().GetProperty("ActiveRayCount");Need(rays!=null&&(int)rays.GetValue(effect)==0,"unpowered haze rays are hidden");
            }
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Atmospheric lighting acceptance");
                var world=CorridorWorld.Build(root.transform,Font.CreateDynamicFontFromOSFont("Cambria",22),null,null);
                world.Lighting.SetTime(720,"clear");world.Lighting.SetAtmosphere(1,0);VerifyDust(world.gameObject);
                // The new residential grade uses neutral ivory sunlight instead of saturated amber
                // and an invented teal fill. Exterior daylight and wax survive a generator outage.
                var sun=world.GetComponentsInChildren<Light>(true).First(x=>x.name=="Window / late sun");Need(sun.color.r>sun.color.b*1.25f&&sun.color.g>sun.color.r*.85f,"sun key is neutral ivory-gold and preserves material color");
                var moon=world.GetComponentsInChildren<Light>(true).First(x=>x.name=="Window / moon");Need(moon.color.b>moon.color.r*1.4f,"night exterior is cool blue");
                Need(world.Lighting.DayBounceIntensity==0&&world.Lighting.EntranceNavigationIntensity==0,"no artificial teal fill or unmotivated navigation light");
                world.Basement.SetPower(false);world.Lighting.SetAtmosphere(0,0);VerifyStopped(world.Basement.gameObject);Need(world.Lighting.SunIntensity>0&&world.Lighting.ActiveSunBeamCount>0,"natural daylight survives generator outage");
                Need(world.MainLamp.enabled&&world.MainLamp.intensity>0,"wax candle light survives electrical outage");
                world.Basement.SetPower(true);world.Basement.SetSwitch(true);VerifyDust(world.Basement.gameObject);
                Need(world.Basement.GetComponentsInChildren<Light>(true).Length==1,"cellar still has exactly one physical bulb");world.Basement.SetSwitch(false);VerifyStopped(world.Basement.gameObject);
                var surface=new GameObject("Room dust test surface",typeof(RectTransform),typeof(RawImage));surface.transform.SetParent(root.transform,false);
                var room=RoomStage.Create(root.transform,"bedroom",surface.GetComponent<RawImage>());
                var game=GameContent.Load(Application.streamingAssetsPath);var model=new GameModel(game,Application.temporaryCachePath);model.NewGame();room.SetState(model.State);VerifyDust(room.gameObject);
                model.State["generator"]=0d;room.SetState(model.State);VerifyStopped(room.gameObject);
                Debug.Log("ATMOSPHERE_SMOKE_OK: ivory-gold daylight, cool moonlight, motivated light sources, bounded dust, electrical outage gating, single switched cellar bulb");
                UnityEngine.Object.DestroyImmediate(root);root=null;EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);if(root!=null)UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(1);}
        }
        public static void RunBrightness()
        {
            GameObject root=null;RenderTexture target=null;Texture2D read=null;
            float oldBrightness=PlayerPrefs.GetFloat("image_brightness",.5f),oldEffects=PlayerPrefs.GetFloat("camera_effects",.65f);
            try
            {
                PlayerPrefs.SetFloat("image_brightness",.5f);PlayerPrefs.SetFloat("camera_effects",.65f);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);root=new GameObject("Powered daylight luminance acceptance");
                var world=CorridorWorld.Build(root.transform,Font.CreateDynamicFontFromOSFont("Cambria",22),null,null);
                world.Lighting.SetTime(720,"clear");world.Lighting.SetAtmosphere(.68f,0);world.PlacePlayer(new Vector3(.20f,.06f,-1.8f),-34,4);
                target=new RenderTexture(768,432,24,RenderTextureFormat.ARGB32);target.Create();world.Eye.targetTexture=target;world.Eye.aspect=16f/9f;world.Eye.Render();
                var previous=RenderTexture.active;RenderTexture.active=target;read=new Texture2D(768,432,TextureFormat.RGB24,false);read.ReadPixels(new Rect(0,0,768,432),0,0);read.Apply();RenderTexture.active=previous;
                var luminance=new System.Collections.Generic.List<float>();
                for(int y=65;y<389;y++)for(int x=123;x<645;x++){var c=read.GetPixel(x,y);luminance.Add(c.r*.2126f+c.g*.7152f+c.b*.0722f);}luminance.Sort();
                float median=luminance[luminance.Count/2],highlight=luminance[(int)(luminance.Count*.95f)];
                Debug.Log("ATMOSPHERE_BRIGHTNESS_DIAGNOSTIC: median="+median+" p95="+highlight);
                string output=System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(),"tests/artifacts/polyhaven-style/brightness_probe.png");System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));System.IO.File.WriteAllBytes(output,read.EncodeToPNG());
                Need(highlight>.35f,"powered daylight must have a clearly visible ivory-gold lit patch: p95="+highlight);
                Need(median<.25f,"lighting keeps shaded areas dark enough for contrast: median="+median);
                Need(highlight>median*1.7f,"light and shadow retain contrast");
                Debug.Log("ATMOSPHERE_BRIGHTNESS_SMOKE_OK: visible daylight patch, dark shadow median");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
            finally
            {
                PlayerPrefs.SetFloat("image_brightness",oldBrightness);PlayerPrefs.SetFloat("camera_effects",oldEffects);
                if(target!=null){target.Release();UnityEngine.Object.DestroyImmediate(target);}if(read!=null)UnityEngine.Object.DestroyImmediate(read);if(root!=null)UnityEngine.Object.DestroyImmediate(root);
            }
        }
    }
}
#endif
