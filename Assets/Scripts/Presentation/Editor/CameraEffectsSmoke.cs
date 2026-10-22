#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class CameraEffectsSmoke
    {
        static void Need(bool value,string message){if(!value)throw new InvalidOperationException("CAMERA_EFFECTS_FAIL: "+message);}
        public static void Run()=>RunDepthVisibility("CAMERA_EFFECTS_SMOKE_OK");
        public static void RunGeometry()=>RunDepthVisibility("CAMERA_GEOMETRY_SMOKE_OK");
        static void RunDepthVisibility(string marker)
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var shader=Resources.Load<Shader>("Shaders/HorrorCamera");
                Need(shader!=null,"camera shader is shipped");Need(!ShaderUtil.ShaderHasError(shader),"camera shader compiles");
                var type=typeof(CorridorWorld).Assembly.GetType("AfterTheKnock.HorrorCameraEffect");Need(type!=null,"depth camera effect exists");
                var go=new GameObject("Lens acceptance camera");var camera=go.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.nearClipPlane=.03f;camera.farClipPlane=10;camera.fieldOfView=60;camera.allowHDR=true;
                var effect=go.AddComponent(type);
                Need((camera.depthTextureMode&DepthTextureMode.DepthNormals)!=0,"depth-aware visibility has geometry depth normals");
                var material=new Material(Shader.Find("Standard"));material.color=Color.white;material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",Color.white);
                Panel("near",new Vector3(-.18f,0,.60f),new Vector3(.18f,.25f,.02f),material);
                Panel("far",new Vector3(.72f,0,3),new Vector3(.9f,1.1f,.02f),material);
                var texture=new RenderTexture(256,256,24,RenderTextureFormat.ARGBHalf);texture.Create();camera.targetTexture=texture;
                var darkness=type.GetProperty("ForceDarkness");Need(darkness!=null,"forced darkness supports repeatable scene verification");
                var far=camera.WorldToViewportPoint(new Vector3(.72f,0,2.99f));
                camera.Render();var baseline=Read(texture);float baselineFar=Luma(baseline.GetPixel((int)(far.x*256),(int)(far.y*256)));UnityEngine.Object.DestroyImmediate(baseline);
                Need(baselineFar>.18f,"far geometry is visible before blackout: "+baselineFar);
                darkness.SetValue(effect,true,null);
                camera.Render();
                var pixels=Read(texture);
                var near=camera.WorldToViewportPoint(new Vector3(-.18f,0,.59f));
                float nearValue=Luma(pixels.GetPixel((int)(near.x*256),(int)(near.y*256))),farValue=Luma(pixels.GetPixel((int)(far.x*256),(int)(far.y*256)));
                Need(nearValue>.18f,"near geometry remains visible within one meter: "+nearValue);
                Need(farValue<.035f,"distant emissive geometry disappears into darkness: "+farValue);
                Need(Convert.ToSingle(type.GetProperty("DarkVisibility").GetValue(effect,null))<=1.4f,"dark cutoff is about one meter");
                Need(Convert.ToBoolean(type.GetProperty("IsSupported").GetValue(effect,null)),"camera material is supported");
                var lens=new Material(shader);Need(lens.passCount>=5,"geometry, soft blur, bloom and optical composition passes");
                UnityEngine.Object.DestroyImmediate(lens);camera.targetTexture=null;texture.Release();UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(pixels);UnityEngine.Object.DestroyImmediate(material);
                Debug.Log(marker+": shader, normals, near visibility and distant darkness (near="+nearValue+", far="+farValue+")");EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static Texture2D Read(RenderTexture texture){var old=RenderTexture.active;RenderTexture.active=texture;var pixels=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);pixels.Apply();RenderTexture.active=old;return pixels;}
        static float Luma(Color c){return c.r*.2126f+c.g*.7152f+c.b*.0722f;}
        static void Panel(string name,Vector3 position,Vector3 size,Material material){var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.name=name;cube.transform.position=position;cube.transform.localScale=size;cube.GetComponent<Renderer>().sharedMaterial=material;}
    }
}
#endif
