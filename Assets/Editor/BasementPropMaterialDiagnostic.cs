using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace AfterTheKnock.EditorTools
{
    public static class BasementPropMaterialDiagnostic
    {
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Prop material diagnostic");
                var world=CorridorWorld.Build(root.transform,Font.CreateDynamicFontFromOSFont("Cambria",22),null,null);
                foreach(var light in root.GetComponentsInChildren<Light>())light.enabled=light==world.Basement.Bulb;
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.black;
                RenderSettings.ambientIntensity=0;RenderSettings.reflectionIntensity=0;RenderSettings.fog=false;RenderSettings.skybox=null;
                var camera=new GameObject("Single-bulb material capture").AddComponent<Camera>();camera.transform.SetParent(root.transform,false);
                camera.transform.position=new Vector3(3.65f,-1.08f,12.4f);camera.transform.LookAt(new Vector3(3.15f,-1.85f,14.75f));
                camera.fieldOfView=65;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
                camera.nearClipPlane=.05f;camera.farClipPlane=20;camera.allowHDR=false;
                foreach(var filter in world.Basement.GetComponentsInChildren<MeshFilter>().Where(f=>f.transform.IsChildOf(world.Points["pump"].transform)))
                    Debug.Log("PUMP_VERTEX_INPUTS: "+filter.sharedMesh.name+" UV="+filter.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord0)+" tangent="+filter.sharedMesh.HasVertexAttribute(VertexAttribute.Tangent)+" normal="+filter.sharedMesh.HasVertexAttribute(VertexAttribute.Normal));
                Capture(camera,".runtime/prop-material-runtime-fixed.png");
                var pump=world.Points["pump"].transform.GetComponentInChildren<Renderer>().sharedMaterial;
                var clones=new System.Collections.Generic.List<Material>();
                foreach(var renderer in world.Basement.GetComponentsInChildren<Renderer>())
                {
                    bool target=renderer.name=="Pump pressure vessel"||renderer.name=="Pump feed"||renderer.transform.IsChildOf(world.Points["pump"].transform)||renderer.transform.IsChildOf(world.Basement.transform.Find("Ready environment replacements/Ready model: CC0 inspection hatch"));
                    if(!target||!renderer.enabled)continue;
                    var slots=renderer.sharedMaterials;
                    for(int i=0;i<slots.Length;i++)
                    {
                        var clone=new Material(slots[i]);clones.Add(clone);clone.SetFloat("_Metallic",.12f);
                        var c=clone.GetColor("_Color");clone.SetColor("_Color",new Color(Mathf.Max(.85f,c.r),Mathf.Max(.88f,c.g),Mathf.Max(.84f,c.b)));clone.SetFloat("_NormalStrength",0);
                        slots[i]=clone;
                    }
                    renderer.sharedMaterials=slots;
                }
                Capture(camera,".runtime/prop-material-painted.png");
                foreach(var material in clones)
                {
                    material.SetFloat("_AlbedoDetailStrength",1f);material.SetFloat("_RoughnessScale",1.2f);
                    material.SetFloat("_Metallic",.08f);material.SetFloat("_NormalStrength",.08f);
                    material.SetColor("_Color",new Color(1.9f,1.9f,1.9f));
                }
                Capture(camera,".runtime/prop-material-preserved-detail.png");
                foreach(var material in clones)UnityEngine.Object.DestroyImmediate(material);
                Debug.Log("BASEMENT_PROP_DIAGNOSTIC_OK: single existing bulb, zero ambient, before/painted captured");
                UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);if(root!=null)UnityEngine.Object.DestroyImmediate(root);EditorApplication.Exit(1);}
        }
        static void Capture(Camera camera,string path)
        {
            var target=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);camera.targetTexture=target;camera.Render();
            var previous=RenderTexture.active;RenderTexture.active=target;var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
            pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply();File.WriteAllBytes(path,pixels.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(pixels);RenderTexture.active=previous;camera.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);
        }
    }
}
