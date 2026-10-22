#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class CameraSoftFocusSmoke
    {
        static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException("CAMERA_SOFT_FOCUS_FAIL: "+message);}
        public static void Run()
        {
            var preferences=GamePreferences.Capture();
            try
            {
                PlayerPrefs.SetInt("camera_retro",0);PlayerPrefs.SetFloat("camera_effects",0);PlayerPrefs.SetFloat("camera_grade",0);PlayerPrefs.SetFloat("camera_grain",0);PlayerPrefs.SetFloat("camera_vignette",0);PlayerPrefs.SetFloat("camera_blur",0);PlayerPrefs.SetFloat("camera_distortion",0);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var go=new GameObject("Soft lens acceptance");var camera=go.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1;camera.aspect=16f/9;camera.nearClipPlane=.03f;camera.farClipPlane=10;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.allowMSAA=false;go.AddComponent<HorrorCameraEffect>();
                var target=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
                var pattern=new Texture2D(960,540,TextureFormat.RGB24,false,true);pattern.filterMode=FilterMode.Point;var pixels=new Color[960*540];
                for(int y=0;y<540;y++)for(int x=0;x<960;x++)pixels[y*960+x]=((x/8+y/8)&1)==0?new Color(.03f,.03f,.03f):new Color(.65f,.65f,.65f);
                pattern.SetPixels(pixels);pattern.Apply();var material=new Material(Shader.Find("Unlit/Texture"));material.mainTexture=pattern;
                var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.transform.position=new Vector3(0,0,2);quad.transform.localScale=new Vector3(32f/9,2,1);quad.GetComponent<Renderer>().sharedMaterial=material;
                var sharp=Capture(camera,target);float nativeContrast=Contrast(sharp);
                PlayerPrefs.SetFloat("camera_blur",1);var soft=Capture(camera,target);float softContrast=Contrast(soft);
                Debug.Log("CAMERA_SOFT_FOCUS_DIAGNOSTIC: nativeContrast="+nativeContrast+", softenedContrast="+softContrast);
                Need(softContrast<nativeContrast*.90f,"explicit blur softens fine texture contrast: "+softContrast+" / "+nativeContrast);
                for(int y=0;y<540;y++)for(int x=0;x<960;x++)pixels[y*960+x]=x>=804&&x<828?Color.red:Color.black;pattern.SetPixels(pixels);pattern.Apply();
                PlayerPrefs.SetFloat("camera_blur",0);var straight=Capture(camera,target);float nativeCenter=RedCenter(straight);
                PlayerPrefs.SetFloat("camera_distortion",1);var curved=Capture(camera,target);float lensCenter=RedCenter(curved);
                Debug.Log("CAMERA_LENS_DIAGNOSTIC: nativeBar="+nativeCenter+", distortedBar="+lensCenter);
                Need(nativeCenter-lensCenter>5,"off-axis lines have noticeable controlled lens curvature: "+(nativeCenter-lensCenter));
                PlayerPrefs.SetFloat("camera_distortion",0);PlayerPrefs.SetFloat("camera_grade",1);
                quad.transform.localScale=new Vector3(.25f,.50f,1);var emissive=new Material(Shader.Find("Standard"));emissive.color=Color.black;emissive.EnableKeyword("_EMISSION");emissive.SetColor("_EmissionColor",Color.white*6);quad.GetComponent<Renderer>().sharedMaterial=emissive;
                var glowing=Capture(camera,target);float halo=0;for(int y=252;y<288;y++)for(int x=520;x<524;x++)halo+=Luma(glowing.GetPixel(x,y));halo/=144;
                Debug.Log("CAMERA_BLOOM_DIAGNOSTIC: outsideEmissiveGeometry="+halo);
                Need(halo>.01f&&halo<.75f,"bright fixture has a restrained halo without washing the frame: "+halo);
                camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);foreach(var image in new[]{sharp,soft,straight,curved,glowing})UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(pattern);UnityEngine.Object.DestroyImmediate(material);UnityEngine.Object.DestroyImmediate(emissive);
                GamePreferences.Restore(preferences);Debug.Log("CAMERA_SOFT_FOCUS_SMOKE_OK: independent blur, distortion and restrained bloom");EditorApplication.Exit(0);
            }
            catch(Exception error){GamePreferences.Restore(preferences);Debug.LogException(error);EditorApplication.Exit(1);}
        }
        static Texture2D Capture(Camera camera,RenderTexture target){camera.Render();var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false,true);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();RenderTexture.active=old;return image;}
        static float Luma(Color color){return color.r*.2126f+color.g*.7152f+color.b*.0722f;}
        static float Contrast(Texture2D image){float min=1,max=0;for(int y=235;y<305;y++)for(int x=420;x<540;x++){float value=Luma(image.GetPixel(x,y));min=Mathf.Min(min,value);max=Mathf.Max(max,value);}return (max-min)/Mathf.Max(.001f,max+min);}
        static float RedCenter(Texture2D image){float weighted=0,total=0;for(int y=250;y<290;y++)for(int x=730;x<875;x++){var color=image.GetPixel(x,y);float weight=Mathf.Max(0,color.r-Mathf.Max(color.g,color.b));weighted+=x*weight;total+=weight;}return weighted/Mathf.Max(.001f,total);}
    }
}
#endif
