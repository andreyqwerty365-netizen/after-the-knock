#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AfterTheKnock.EditorTools
{
    public static class EnvironmentRevisionSmoke
    {
        public static void Check()
        {
            var root=new GameObject("Requested environment regression");
            try
            {
                var world=CorridorWorld.Build(root.transform,Font.CreateDynamicFontFromOSFont("Cambria",22),null,null);
                var cellar=world.Basement.transform;
                foreach(string name in new[]{"Damp left wall","Water streak","Floor water stain"})
                    Need(cellar.Find(name)==null,"opaque black rectangle removed: "+name);
                Need(cellar.Find("Corner cabinet/Cabinet body").GetComponent<Renderer>().enabled,"previous cabinet body visible");
                Need(cellar.Find("Corner cabinet/Ready model: painted_wooden_cabinet")==null,"previous cabinet retained");
                Need(cellar.Find("Sealed technical hatch").GetComponent<Renderer>().enabled,"previous technical hatch visible");
                var pump=cellar.Find("Old water pump/Ready model: Artec3D water pump");
                Need(pump!=null,"detailed pump preserved");
                var material=pump.GetComponentInChildren<Renderer>().sharedMaterial;
                var steel=cellar.Find("Pump pressure vessel").GetComponent<Renderer>().sharedMaterial;
                Need(material==steel&&material.color.maxColorComponent<.8f,"previous neutral steel finish shared by pump and vessel");
                Need(material.mainTexture==Resources.Load<Texture2D>("Art/Surfaces/metal/Diffuse"),"previous photographed steel texture restored");
                world.Lighting.SetTime(23*60,"acid_rain");
                var window=world.GetComponentsInChildren<Renderer>().Select(r=>r.sharedMaterial).First(m=>m!=null&&m.shader.name=="AfterTheKnock/UnlitWindow");
                Need(window.HasProperty("_Rain")&&window.GetFloat("_Rain")>.99f,"rain follows actual weather");
                var image=RenderWindow(window);
                try
                {
                    Need(!ShaderUtil.ShaderHasError(window.shader),"window shader compiles for the actual graphics device");
                    double brightness=image.GetPixels().Average(c=>(double)(c.r*.2126f+c.g*.7152f+c.b*.0722f));
                    Need(brightness>.075&&brightness<.35,"rainy night landscape remains distinguishable: "+brightness);
                    Directory.CreateDirectory("tests/artifacts/environment-revision");
                    File.WriteAllBytes("tests/artifacts/environment-revision/window-rain.png",image.EncodeToPNG());
                }
                finally{UnityEngine.Object.DestroyImmediate(image);}
                world.Lighting.SetTime(23*60,"clear");
                Need(window.GetFloat("_Rain")==0,"rain stops in clear weather");
                world.Lighting.SetTime(12*60,"clear");
                world.PlacePlayer(new Vector3(1.9f,BasementWorld.Floor+.03f,13.4f),-40,37);
                CaptureCamera(world.Eye,"water-pump.png");
                world.PlacePlayer(new Vector3(4.50f,BasementWorld.Floor+.03f,12.10f),41,4);
                CaptureCamera(world.Eye,"cabinet.png");
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("ENVIRONMENT_REVISION_OK: previous steel, cabinet and hatch; clean cellar surfaces; readable weather-driven rainy window");
        }
        static Texture2D RenderWindow(Material material)
        {
            var target=RenderTexture.GetTemporary(724,1086,0,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            try
            {
                Graphics.Blit(Texture2D.whiteTexture,target,material);
                RenderTexture.active=target;
                var image=new Texture2D(724,1086,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,724,1086),0,0);image.Apply();return image;
            }
            finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);}
        }
        static void CaptureCamera(Camera camera,string name)
        {
            var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;var oldTarget=camera.targetTexture;
            try
            {
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
                File.WriteAllBytes("tests/artifacts/environment-revision/"+name,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
            }
            finally{camera.targetTexture=oldTarget;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);}
        }
        static void Need(bool value,string detail){if(!value)throw new InvalidOperationException("ENVIRONMENT_REVISION_FAIL: "+detail);}
        public static void Run()
        {
            try{Check();EditorApplication.Exit(0);}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif
