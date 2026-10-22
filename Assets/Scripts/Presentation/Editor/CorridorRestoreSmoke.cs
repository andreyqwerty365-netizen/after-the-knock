#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class CorridorRestoreSmoke
    {
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Restore requested corridor behavior");
                var world=CorridorWorld.Build(root.transform,Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),null,null);
                var failures=new List<string>();
                var original=Resources.Load<Texture2D>("Art/Textures/window");
                foreach(string id in new[]{"window","neighbor"})
                {
                    var view=world.GetComponentsInChildren<Renderer>().Single(r=>r.name==id+" outdoor view");
                    Check(view.sharedMaterial.mainTexture==original,"original gameplay window view retained: "+id,failures);
                    Check(world.Points[id].transform.position.x< -1,"both windows occupy the arrival camera's right wall: "+id,failures);
                }
                world.Lighting.SetTime(720,"clear");world.Lighting.SetAtmosphere(0,0);world.Lighting.SetThreatPulse(0);
                var candles=world.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Candle pool")).ToArray();
                Check(candles.Length==4&&candles.All(l=>l.enabled&&l.intensity>.5f),"four real wall candles illuminate the actual generator-off opening state",failures);
                var stairs=world.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Candle / stair approach")).ToArray();
                Check(stairs.Length==3&&stairs.All(l=>l.enabled&&l.intensity>.5f),"all stair and cellar candle sconces survive the opening power outage",failures);
                var ceiling=world.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Generator chandelier pool")).ToArray();
                Check(ceiling.Length==3&&ceiling.All(l=>!l.enabled&&l.intensity<.001f),"three ceiling chandeliers remain dark without a running generator",failures);
                Check(world.GetComponentsInChildren<Light>().Any(l=>l.name=="Window / neighbor sun"&&l.enabled&&l.intensity>.1f),"second window supplies real daytime light",failures);
                var opening=world.Points["neighbor"].transform.position;
                Physics.SyncTransforms();
                Check(!Physics.RaycastAll(opening+Vector3.right*.4f,Vector3.left,.75f).Any(hit=>hit.collider.name=="Shell plaster"),"second right-wall aperture is physically open",failures);
                foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))light.enabled=false;
                RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=Color.black;RenderSettings.ambientIntensity=0;RenderSettings.reflectionIntensity=0;RenderSettings.fog=false;
                var mirror=world.GetComponentsInChildren<Renderer>().Single(r=>r.name=="Зеркало surface");
                var probe=GameObject.CreatePrimitive(PrimitiveType.Quad);probe.layer=27;probe.GetComponent<Renderer>().sharedMaterial=mirror.sharedMaterial;
                var eye=new GameObject("Dark mirror probe").AddComponent<Camera>();eye.transform.position=new Vector3(0,0,-2);eye.orthographic=true;eye.orthographicSize=.5f;eye.cullingMask=1<<27;eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=Color.black;
                var target=new RenderTexture(64,64,24,RenderTextureFormat.ARGBHalf);target.Create();eye.targetTexture=target;eye.Render();var previous=RenderTexture.active;RenderTexture.active=target;
                var pixels=new Texture2D(64,64,TextureFormat.RGBAFloat,false,true);pixels.ReadPixels(new Rect(0,0,64,64),0,0);pixels.Apply();
                float lightness=pixels.GetPixels().Average(c=>Mathf.Max(c.r,c.g,c.b));
                Check(lightness<.001f,"mirror cannot emit its baked artwork in a source-free room: "+lightness,failures);
                RenderTexture.active=previous;eye.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(pixels);UnityEngine.Object.DestroyImmediate(probe);UnityEngine.Object.DestroyImmediate(eye.gameObject);UnityEngine.Object.DestroyImmediate(root);
                if(failures.Count>0)throw new InvalidOperationException("CORRIDOR_RESTORE_FAIL: "+string.Join("; ",failures));
                Debug.Log("CORRIDOR_RESTORE_OK: original views, both right-wall windows, daytime candle light without generator, second-window sun, dark mirror pixel probe");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        static void Check(bool condition,string label,List<string> failures){if(!condition)failures.Add(label);}
    }
}
#endif
