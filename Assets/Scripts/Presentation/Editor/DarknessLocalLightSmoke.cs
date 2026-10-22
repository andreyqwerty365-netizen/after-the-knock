#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace AfterTheKnock
{
    public static class DarknessLocalLightSmoke
    {
        const int Layer=18;
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException("DARK_LOCAL_LIGHT_FAIL: "+message);}
        public static void Run()
        {
            float previous=PlayerPrefs.GetFloat("camera_effects",.65f);bool hadSetting=PlayerPrefs.HasKey("camera_effects");
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);ZeroAmbient();
                var root=new GameObject("Nonemissive darkness camera");var camera=root.AddComponent<Camera>();camera.fieldOfView=60;camera.aspect=16f/9;camera.nearClipPlane=.03f;camera.farClipPlane=8;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.cullingMask=1<<Layer;
                var effect=root.AddComponent<HorrorCameraEffect>();var texture=Checker();var material=Diffuse(texture);
                var near=Panel("Unlit textured near surface",new Vector3(-.15f,0,.55f),new Vector2(.16f,.24f),material);
                var edge=Panel("Unlit textured one meter surface",new Vector3(0,0,.90f),new Vector2(.17f,.25f),material);
                var far=Panel("Unlit distant surface",new Vector3(.80f,0,2.4f),new Vector2(.50f,.60f),material);
                var target=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
                foreach(float strength in new[]{0f,.65f})
                {
                    PlayerPrefs.SetFloat("camera_effects",strength);effect.ForceDarkness=true;var image=Capture(camera,target);
                    var a=Measure(image,camera,near.transform.position);var b=Measure(image,camera,edge.transform.position);var c=Measure(image,camera,far.transform.position);
                    Debug.Log("DARK_LOCAL_LIGHT_DIAGNOSTIC: effects="+strength+", near="+a.Mean+", edge="+b.Mean+", far="+c.Maximum+", textureVariation="+a.Variation);
                    Need(a.Mean>.025f,"actual diffuse near surface is illuminated without any scene light: "+a.Mean);
                    Need(a.Variation>.015f,"near surface retains real checker texture detail: "+a.Variation);
                    Need(b.Mean>.012f,"diffuse detail is still visible around one meter: "+b.Mean);
                    Need(c.Maximum<.008f,"geometry outside the radius remains black: "+c.Maximum);
                    UnityEngine.Object.DestroyImmediate(image);
                }
                camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(material);
                Restore(hadSetting,previous);Debug.Log("DARK_LOCAL_LIGHT_SMOKE_OK: nonemissive near texture, one meter visibility, distant black, effects zero and default");EditorApplication.Exit(0);
            }
            catch(Exception error){Restore(hadSetting,previous);Debug.LogException(error);EditorApplication.Exit(1);}
        }
        public static void RunWorld()
        {
            float previous=PlayerPrefs.GetFloat("camera_effects",.65f);bool hadSetting=PlayerPrefs.HasKey("camera_effects");
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Ordinary cellar outage acceptance");var world=CorridorWorld.Build(root.transform,Font.CreateDynamicFontFromOSFont("Cambria",20),null,null);
                world.Lighting.SetTime(1320,"clear");world.PlacePlayer(new Vector3(3.25f,BasementWorld.Floor+.04f,10.3f),0);
                world.Basement.SendMessage("Update");
                var camera=world.Eye;camera.transform.localRotation=Quaternion.identity;camera.aspect=16f/9;camera.cullingMask=1<<Layer;
                var effect=camera.GetComponent<HorrorCameraEffect>();Need(effect!=null,"world walking camera has darkness effect");effect.ForceDarkness=false;
                foreach(var lamp in world.GetComponentsInChildren<Light>(true))if(lamp!=world.Basement.Bulb&&lamp.name!="Darkness proximity light")lamp.enabled=false;
                ZeroAmbient();var texture=Checker();var material=Diffuse(texture);Vector3 origin=camera.transform.position;
                var near=Panel("Cellar unlit nearby checker",origin+new Vector3(-.15f,0,.55f),new Vector2(.16f,.24f),material);
                var edge=Panel("Cellar one meter checker",origin+new Vector3(0,0,.90f),new Vector2(.17f,.25f),material);
                var far=Panel("Cellar distant checker",origin+new Vector3(.80f,0,3.8f),new Vector2(.50f,.60f),material);
                var target=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
                world.Basement.SetPower(true);world.Basement.ForceOutage();Need(world.Basement.IsDark&&!world.Basement.Bulb.enabled,"ordinary outage really disables the only cellar bulb");
                foreach(float strength in new[]{0f,.65f})
                {
                    PlayerPrefs.SetFloat("camera_effects",strength);var image=Capture(camera,target);var a=Measure(image,camera,near.transform.position);var b=Measure(image,camera,edge.transform.position);var c=Measure(image,camera,far.transform.position);
                    Debug.Log("DARK_LOCAL_WORLD_DIAGNOSTIC: effects="+strength+", near="+a.Mean+", edge="+b.Mean+", far="+c.Maximum+", textureVariation="+a.Variation+", darkness="+effect.EffectiveDarkness);
                    Need(effect.EffectiveDarkness>.95f,"local visibility help must not count as environmental illumination");
                    Need(a.Mean>.025f&&a.Variation>.015f,"ordinary cellar outage retains illuminated nearby texture");Need(b.Mean>.012f,"ordinary outage retains one meter visibility");Need(c.Maximum<.008f,"ordinary outage hides distant geometry");
                    UnityEngine.Object.DestroyImmediate(image);
                }
                var local=LocalLamp(effect);Need(local!=null&&local.enabled,"ordinary outage enables camera proximity light");Need(local.type==LightType.Point&&local.range>=3f&&local.range<=4.3f&&effect.DarkVisibility>=2.4f&&effect.DarkVisibility<=3f,"cellar falloff reveals the floor and remains bounded");
                world.Basement.SetSwitch(true);var recovered=Capture(camera,target);Need(world.Basement.Bulb.enabled&&!world.Basement.IsDark,"manual switch restores real cellar light");Need(!local.enabled&&effect.EffectiveDarkness<.05f,"restoring bulb disables the artificial near visibility assist");
                camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(recovered);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(material);UnityEngine.Object.DestroyImmediate(root);
                Restore(hadSetting,previous);Debug.Log("DARK_LOCAL_WORLD_SMOKE_OK: real cellar outage, diffuse nearby texture, distant black, recovery disables assist");EditorApplication.Exit(0);
            }
            catch(Exception error){Restore(hadSetting,previous);Debug.LogException(error);EditorApplication.Exit(1);}
        }
        static Light LocalLamp(HorrorCameraEffect effect){foreach(var lamp in effect.GetComponentsInChildren<Light>(true))if(lamp.name=="Darkness proximity light")return lamp;return null;}
        static void Restore(bool had,float previous){if(had)PlayerPrefs.SetFloat("camera_effects",previous);else PlayerPrefs.DeleteKey("camera_effects");}
        static void ZeroAmbient(){RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.black;RenderSettings.ambientIntensity=0;RenderSettings.reflectionIntensity=0;RenderSettings.skybox=null;RenderSettings.fog=false;}
        static Texture2D Checker(){var texture=new Texture2D(16,16,TextureFormat.RGB24,false,true);texture.filterMode=FilterMode.Point;var colors=new Color[256];for(int y=0;y<16;y++)for(int x=0;x<16;x++)colors[y*16+x]=((x+y)&1)==0?new Color(.18f,.18f,.18f):new Color(.75f,.75f,.75f);texture.SetPixels(colors);texture.Apply();return texture;}
        static Material Diffuse(Texture2D texture){var material=new Material(Shader.Find("Standard"));material.color=Color.white;material.mainTexture=texture;material.SetFloat("_Glossiness",0);material.SetFloat("_Metallic",0);material.DisableKeyword("_EMISSION");material.SetColor("_EmissionColor",Color.black);return material;}
        static GameObject Panel(string name,Vector3 position,Vector2 size,Material material){var panel=GameObject.CreatePrimitive(PrimitiveType.Quad);panel.name=name;panel.layer=Layer;panel.transform.position=position;panel.transform.localScale=new Vector3(size.x,size.y,1);panel.GetComponent<Renderer>().sharedMaterial=material;return panel;}
        static Texture2D Capture(Camera camera,RenderTexture target){camera.Render();var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false,true);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();RenderTexture.active=old;return image;}
        struct Stats{public float Mean,Maximum,Variation;}
        static Stats Measure(Texture2D image,Camera camera,Vector3 point)
        {
            var p=camera.WorldToViewportPoint(point);int x=(int)(p.x*image.width),y=(int)(p.y*image.height);float sum=0,min=1,max=0;
            for(int dy=-12;dy<=12;dy++)for(int dx=-12;dx<=12;dx++){var color=image.GetPixel(x+dx,y+dy);float luma=color.r*.2126f+color.g*.7152f+color.b*.0722f;sum+=luma;min=Mathf.Min(min,luma);max=Mathf.Max(max,luma);}
            return new Stats{Mean=sum/625,Maximum=max,Variation=max-min};
        }
    }
}
#endif
