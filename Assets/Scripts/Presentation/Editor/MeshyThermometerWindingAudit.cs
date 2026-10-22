#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class MeshyThermometerWindingAudit
    {
        public static void Run()
        {
            try
            {
                AudioListener.volume=0;EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                RenderSettings.ambientLight=Color.white*.6f;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
                var root=new GameObject("Winding audit");var prop=ThermometerMechanism.Create(root.transform);prop.SetTemperature(12);prop.InspectionLight.enabled=true;
                var eye=new GameObject("Audit camera").AddComponent<Camera>();eye.transform.position=new Vector3(.16f,.29f,.85f);eye.transform.LookAt(new Vector3(0,.215f,.015f));eye.fieldOfView=34;eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=Color.gray;
                var target=new RenderTexture(800,1000,24);eye.targetTexture=target;var folder="docs/meshy-interactive-props-v2/unity";Directory.CreateDirectory(folder);
                foreach(var filter in prop.GetComponentsInChildren<MeshFilter>())
                {var mesh=filter.sharedMesh;var vertices=mesh.vertices;var normals=mesh.normals;var indices=mesh.triangles;float sum=0;for(int i=0;i<indices.Length;i+=3){int a=indices[i],b=indices[i+1],c=indices[i+2];sum+=Vector3.Dot(Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]),normals[a]+normals[b]+normals[c]);}Debug.Log("WINDING_NORMAL_SIGN "+filter.name+"="+sum);}
                foreach(var mode in new[]{"original","reversed"})
                {
                    if(mode=="reversed")foreach(var filter in prop.GetComponentsInChildren<MeshFilter>())
                    {var mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);var indices=mesh.triangles;for(int i=0;i<indices.Length;i+=3){int first=indices[i];indices[i]=indices[i+2];indices[i+2]=first;}mesh.triangles=indices;filter.sharedMesh=mesh;}
                    eye.Render();RenderTexture.active=target;var texture=new Texture2D(800,1000,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,800,1000),0,0);texture.Apply();File.WriteAllBytes(folder+"/winding-"+mode+".png",texture.EncodeToPNG());int red=0;foreach(var color in texture.GetPixels32())if(color.r>color.g*2&&color.r>color.b*2&&color.r>50)red++;Debug.Log("WINDING_AUDIT "+mode+" redPixels="+red);UnityEngine.Object.DestroyImmediate(texture);
                }
                RenderTexture.active=null;Debug.Log("MESHY_WINDING_AUDIT_OK");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
#endif
