#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class ReferenceCorridorSmoke
    {
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException("REFERENCE_CORRIDOR_FAIL: "+message);}
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Reference corridor acceptance");
                var world=CorridorWorld.Build(root.transform,Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),null,null);
                Need(world.transform.Find("Reference architecture")!=null,"reference architecture with timber ceiling and panelled walls must replace the old wallpaper hall");
                Need(world.DoorCount==4,"all four animated gameplay doors remain available");
                Need(world.Points["window"].transform.position.x< -1,"reference main window is on the production camera's right");
                Need(world.Points["clock"].transform.position.x>1,"reference clock is on the production camera's left");
                foreach(string key in new[]{"Plaster","Timber","Floor"})
                {
                    var tex=Resources.Load<Texture2D>("Art/Corridor/"+key+"/Diffuse");
                    Need(tex!=null&&tex.width>=4096,"4K albedo retained for "+key);
                    Need(Resources.Load<Texture2D>("Art/Corridor/"+key+"/Normal")!=null,"PBR normal retained for "+key);
                }
                var lamps=world.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Candle pool")).ToArray();
                Need(lamps.Length==4,"four downloaded wall sconces with real reserve wax candles");
                var powered=world.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Generator chandelier pool")).ToArray();
                Need(powered.Length==3,"three downloaded generator-powered ceiling chandeliers");
                world.Lighting.SetAtmosphere(1,0);
                foreach(int minute in new[]{720,1380})
                {
                    world.Lighting.SetTime(minute,"clear");
                    Need(lamps.All(l=>l.enabled&&l.intensity>.5f&&l.shadows!=LightShadows.None),"warm shadow-casting candles burn at "+minute);
                    Need(powered.All(l=>l.enabled&&l.intensity>2f),"generator powers visible ceiling fixtures at "+minute);
                    world.Lighting.SetAtmosphere(0,0);
                    Need(powered.All(l=>!l.enabled&&l.intensity<.001f)&&lamps.All(l=>l.enabled&&l.intensity>.5f),"generator outage darkens chandeliers while real wall candles remain at "+minute);
                    world.Lighting.SetAtmosphere(1,0);
                    Need(RenderSettings.ambientLight.maxColorComponent<.0001f,"no room-wide ambient fill");
                    Need(world.Lighting.DayBounceIntensity<.0001f,"no detached bounce lights");
                    Need(world.Lighting.EntranceNavigationIntensity<.0001f,"no light without a visible source at the door");
                }
                world.Lighting.SetDay(2);world.Lighting.SetTime(1380,"clear");
                Need(world.Lighting.MoonIntensity>0&&world.Lighting.MoonIntensity<.2f,"moon is a faint secondary source");
                Need(world.Lighting.SunIntensity==0,"sun vanishes at night");
                var effect=world.Eye.GetComponent<HorrorCameraEffect>();
                typeof(HorrorCameraEffect).GetMethod("OnPreCull",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(effect,null);
                Need(effect.LocalVisibilityLamp==null||!effect.LocalVisibilityLamp.enabled,"hallway camera carries no invisible fill lamp");
                Need(world.GetComponentsInChildren<Renderer>().Any(r=>r.name.Contains("Ceiling beams")),"real ceiling crossbeams");
                Physics.SyncTransforms();
                Need(Physics.Raycast(new Vector3(0,1,-4),Vector3.down,out var floor,2)&&floor.point.y>-.02f,"walkable floor collision");
                Need(Physics.Raycast(new Vector3(0,1.8f,-4),Vector3.right,2),"sealed wall collision");
                UnityEngine.Object.DestroyImmediate(root);
                Debug.Log("REFERENCE_CORRIDOR_OK: 4K PBR, reference composition, real beams, four hinges, reserve wall candles and generator chandeliers, source-only lighting, collisions");
                EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        public static void Render()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Reference production camera");
                var world=CorridorWorld.Build(root.transform,Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),null,null);
                world.Lighting.SetAtmosphere(1,0);world.PlacePlayer(new Vector3(0,.04f,2.65f),180,-2);
                world.Eye.fieldOfView=66;world.Eye.aspect=16f/9;
                QualitySettings.pixelLightCount=12;QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowResolution=ShadowResolution.VeryHigh;QualitySettings.shadowDistance=30;
                Directory.CreateDirectory("docs/corridor-reference/renders");
                foreach(string phase in new[]{"day","night","unlit","ceiling","reverse","ceiling_up","ceiling_reverse","corner_front_left","corner_front_right","corner_back_left","corner_back_right"})
                {
                    world.PlacePlayer(new Vector3(0,.04f,2.65f),180,-2);
                    world.Lighting.SetTime(phase=="day"||phase=="ceiling"||phase=="reverse"?720:1380,"clear");
                    if(phase=="ceiling")world.PlacePlayer(new Vector3(0,.04f,-2),180,-64);
                    if(phase=="reverse")world.PlacePlayer(new Vector3(0,.04f,-9.9f),0,-2);
                    if(phase=="ceiling_up")world.PlacePlayer(new Vector3(0,.04f,-4),180,-90);
                    if(phase=="ceiling_reverse")world.PlacePlayer(new Vector3(0,.04f,-8.8f),0,-54);
                    if(phase.StartsWith("corner_")){bool front=phase.Contains("front"),left=phase.EndsWith("left");world.PlacePlayer(new Vector3(left?1.12f:-1.12f,.04f,front?2.50f:-10.35f),front?(left?196:164):(left?344:16),-2);world.Eye.fieldOfView=100;}
                    else world.Eye.fieldOfView=66;
                    if(phase=="unlit")foreach(var light in root.GetComponentsInChildren<Light>())light.enabled=false;
                    var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGBHalf);target.Create();world.Eye.targetTexture=target;world.Eye.Render();
                    var previous=RenderTexture.active;RenderTexture.active=target;
                    var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();
                    File.WriteAllBytes("docs/corridor-reference/renders/"+phase+".png",image.EncodeToPNG());
                    RenderTexture.active=previous;world.Eye.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);
                }
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("REFERENCE_RENDER_OK: production day/night, source-off test, four corners and three ceiling views");EditorApplication.Exit(0);
            }catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
#endif
