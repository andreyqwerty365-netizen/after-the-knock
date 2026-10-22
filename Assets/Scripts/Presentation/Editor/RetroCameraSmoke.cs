#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class RetroCameraSmoke
    {
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException("RETRO_CAMERA_FAIL: "+message);}
        public static void Run()
        {
            var preferences=GamePreferences.Capture();
            try
            {
                PlayerPrefs.DeleteKey("camera_retro");PlayerPrefs.SetFloat("camera_effects",0);PlayerPrefs.SetFloat("camera_grade",0);PlayerPrefs.SetFloat("camera_grain",0);PlayerPrefs.SetFloat("camera_vignette",0);PlayerPrefs.SetFloat("camera_blur",0);PlayerPrefs.SetFloat("camera_distortion",0);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var go=new GameObject("Retro camera acceptance");var camera=go.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1;camera.aspect=16f/9;camera.nearClipPlane=.03f;camera.farClipPlane=10;camera.allowMSAA=false;camera.backgroundColor=Color.black;camera.clearFlags=CameraClearFlags.SolidColor;
                var pattern=new Texture2D(960,540,TextureFormat.RGB24,false,true);pattern.filterMode=FilterMode.Point;
                var colors=new Color32[960*540];uint random=17891;
                for(int n=0;n<colors.Length;n++){random=random*1664525u+1013904223u;byte value=(byte)(40+(random>>16)%170);colors[n]=new Color32(value,value,value,255);}
                pattern.SetPixels32(colors);pattern.Apply();
                var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.transform.position=new Vector3(0,0,2);quad.transform.localScale=new Vector3(32f/9,2,1);
                var material=new Material(Shader.Find("Unlit/Texture"));material.mainTexture=pattern;quad.GetComponent<Renderer>().sharedMaterial=material;
                var effect=go.AddComponent<HorrorCameraEffect>();
                var target=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
                var off=Capture(camera,target);float offRepeated=RepeatedNeighbors(off);
                Need(effect.NativeResolution&&effect.PixelGridWidth==target.width,"native resolution is the default");
                PlayerPrefs.SetInt("camera_retro",1);var on=Capture(camera,target);float onRepeated=RepeatedNeighbors(on);
                Debug.Log("RETRO_CAMERA_DIAGNOSTIC: nativeRepeat="+offRepeated+" retroRepeat="+onRepeated);
                Need(offRepeated<.10f,"default profile preserves native image detail: "+offRepeated);
                Need(onRepeated>.40f,"enabled retro optics produce coherent small pixel cells: "+onRepeated);
                Need(onRepeated>offRepeated+.30f,"pixel grid is controlled independently by the retro preference");
                PlayerPrefs.SetInt("camera_retro",0);PlayerPrefs.SetFloat("camera_effects",1);var reset=Capture(camera,target);Need(effect.PixelGridWidth==target.width,"detail intensity cannot turn on pixelization");Need(RepeatedNeighbors(reset)<.10f,"disabling retro restores native texture detail");
                camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(off);UnityEngine.Object.DestroyImmediate(on);UnityEngine.Object.DestroyImmediate(reset);UnityEngine.Object.DestroyImmediate(material);UnityEngine.Object.DestroyImmediate(pattern);
                GamePreferences.Restore(preferences);
                Debug.Log("RETRO_CAMERA_SMOKE_OK: sharp default, independent retro setting, reversible profile");EditorApplication.Exit(0);
            }
            catch(Exception error){GamePreferences.Restore(preferences);Debug.LogException(error);EditorApplication.Exit(1);}
        }
        static Texture2D Capture(Camera camera,RenderTexture target){camera.Render();var old=RenderTexture.active;RenderTexture.active=target;var texture=new Texture2D(target.width,target.height,TextureFormat.RGB24,false,true);texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);texture.Apply();RenderTexture.active=old;return texture;}
        public static void RunShadows()
        {
            var preferences=GamePreferences.Capture();
            try
            {
                PlayerPrefs.SetInt("camera_retro",1);PlayerPrefs.SetFloat("camera_grade",.45f);PlayerPrefs.SetFloat("camera_grain",.08f);PlayerPrefs.SetFloat("camera_distortion",0);PlayerPrefs.SetFloat("camera_blur",0);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var go=new GameObject("Dark palette acceptance");var camera=go.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1;camera.aspect=16f/9;camera.nearClipPlane=.03f;camera.farClipPlane=10;camera.allowMSAA=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
                var bands=new Texture2D(3,1,TextureFormat.RGBAFloat,false,true);bands.filterMode=FilterMode.Point;bands.SetPixels(new[]{new Color(.006f,.006f,.006f,1),new Color(.012f,.012f,.012f,1),new Color(.025f,.025f,.025f,1)});bands.Apply();
                var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.transform.position=new Vector3(0,0,2);quad.transform.localScale=new Vector3(32f/9,2,1);
                var material=new Material(Shader.Find("Unlit/Texture"));material.mainTexture=bands;quad.GetComponent<Renderer>().sharedMaterial=material;
                var effect=go.AddComponent<HorrorCameraEffect>();var target=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
                PlayerPrefs.SetFloat("camera_effects",.65f);var image=Capture(camera,target);var pixels=image.GetPixels32();float variation=0;
                // Read displayed byte values: a linear-space error becomes a conspicuous gamma-space dot.
                foreach(int start in new[]{190,450,710})for(int y=210;y<330;y++)for(int x=start;x<start+50;x++)
                {
                    var a=pixels[y*960+x];var b=pixels[y*960+x+1];variation=Mathf.Max(variation,Mathf.Abs((int)a.r-b.r)/255f,Mathf.Abs((int)a.g-b.g)/255f,Mathf.Abs((int)a.b-b.b)/255f);
                }
                Debug.Log("RETRO_SHADOW_DIAGNOSTIC: maxDisplayNeighborDelta="+variation+", colorSpace="+QualitySettings.activeColorSpace);
                Need(variation<.025f,"dark palette stays subtle instead of producing bright colored dots: "+variation);
                effect.ForceDarkness=true;var black=Capture(camera,target);var center=black.GetPixel(480,270);Need(Mathf.Max(center.r,center.g,center.b)<.005f,"palette dithering preserves unlit black");
                camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(black);UnityEngine.Object.DestroyImmediate(material);UnityEngine.Object.DestroyImmediate(bands);
                GamePreferences.Restore(preferences);Debug.Log("RETRO_SHADOW_SMOKE_OK: perceptual shadow palette and neutral black");EditorApplication.Exit(0);
            }
            catch(Exception error){GamePreferences.Restore(preferences);Debug.LogException(error);EditorApplication.Exit(1);}
        }
        static float RepeatedNeighbors(Texture2D texture)
        {
            var pixels=texture.GetPixels32();int repeated=0,count=0;
            for(int y=180;y<360;y++)for(int x=320;x<640;x++){var a=pixels[y*texture.width+x];var b=pixels[y*texture.width+x+1];if(a.r==b.r&&a.g==b.g&&a.b==b.b)repeated++;count++;}
            return (float)repeated/count;
        }
    }
}
#endif
