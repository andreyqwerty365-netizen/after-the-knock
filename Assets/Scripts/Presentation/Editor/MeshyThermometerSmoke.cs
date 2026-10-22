#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace AfterTheKnock
{
    public static class MeshyThermometerSmoke
    {
        static void Need(bool ok,string text){if(!ok)throw new Exception("MESHY_THERMOMETER_FAIL: "+text);}
        public static void Run()
        {
            GameObject root=null;
            try
            {
                AudioListener.volume=0;
                var prefab=Resources.Load<GameObject>("Environment/MeshyInteractiveV2/Thermometer");
                Need(prefab!=null,"approved native thermometer prefab exists");
                var type=typeof(CorridorWorld).Assembly.GetType("AfterTheKnock.ThermometerMechanism");
                Need(type!=null,"physical thermometer mechanism exists");
                root=new GameObject("Thermometer acceptance");
                var mechanism=(Component)type.GetMethod("Create").Invoke(null,new object[]{root.transform});
                var body=mechanism.GetComponentsInChildren<Transform>().Single(t=>t.name=="ThermometerBody");
                Need(body.GetComponent<MeshFilter>().sharedMesh.triangles.Length>3000,"Meshy housing retains detailed source geometry");
                Need(body.GetComponent<Renderer>().sharedMaterial.mainTexture.width>=2048,"housing retains 2K source PBR");
                Need(mechanism.GetComponent<Collider>()!=null,"wall target remains selectable");
                var column=mechanism.GetComponentsInChildren<Transform>().Single(t=>t.name=="TemperatureColumn");
                var setter=type.GetMethod("SetTemperature");
                setter.Invoke(mechanism,new object[]{-30f});var cold=column.localScale.y;
                setter.Invoke(mechanism,new object[]{30f});Need(column.localScale.y>cold+.5f,"separate liquid follows actual temperature");
                setter.Invoke(mechanism,new object[]{150f});Need(Mathf.Abs(column.localScale.y-1)<.001f,"temperature column clamps inside physical tube");
                setter.Invoke(mechanism,new object[]{-150f});Need(column.localScale.y>0&&column.localScale.y<.02f,"cold limit keeps bulb visible without negative geometry");
                foreach(var name in new[]{"GlassCapillary","GlassBulb"})
                {var glass=mechanism.GetComponentsInChildren<Transform>().Single(t=>t.name==name).GetComponent<Renderer>().sharedMaterial;Need(glass.mainTexture==null&&glass.color.a<.22f&&glass.shader.name=="AfterTheKnock/PropGlass","separate transparent "+name);}
                var world=CorridorWorld.Build(root.transform,Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),id=>{},id=>{});
                Need(world.Thermometer!=null&&world.Points["thermometer"].transform==world.Thermometer.transform,"actual production corridor binds imported thermometer");
                Need(!world.GetComponentsInChildren<Renderer>().Any(r=>r.name=="Thermometer case"||r.name=="Thermometer graduation"),"old architecture case and primitive ticks cannot overlap native model");
                world.FocusPointForCapture("thermometer");Physics.SyncTransforms();
                Need(world.PickPoint(world.Eye.ViewportPointToRay(new Vector3(.5f,.5f)))?.Id=="thermometer","production first-person ray selects native wall thermometer");
                Debug.Log("MESHY_THERMOMETER_SMOKE_OK: source PBR housing, selectable physical geometry, independent glass and live clamped column; muted");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
