#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AfterTheKnock
{
    public static class MeshyCabinetSmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException("MESHY_CABINET_FAIL: "+message);}
        public static void Run()
        {
            GameObject root=null;
            try
            {
                AudioListener.volume=0;
                root=new GameObject("Meshy cabinet geometry acceptance");
                var actor=MedicineCabinetMechanism.Install(root.transform,Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
                var body=actor.GetComponentsInChildren<Transform>().SingleOrDefault(t=>t.name=="CabinetBody_Shelves");
                Need(body!=null,"actual imported Meshy cabinet body replaces procedural cabinet");
                var frame=actor.Part("door");var latch=actor.Part("latch");
                Need(frame.name=="DoorFrame_LeftHinge"&&latch.name=="Latch_Slide","articulated Meshy frame and latch are bound to existing controls");
                Need(frame.GetComponentsInChildren<MeshFilter>().Any(f=>f.sharedMesh.vertexCount>100)&&latch.GetComponentsInChildren<MeshFilter>().Any(),"source door and latch geometry retained");
                var panes=frame.GetComponentsInChildren<Renderer>().Where(r=>r.name=="GlassPane").ToArray();
                Need(panes.Length==1,"one separate reconstructed clear glass pane");
                Need(panes[0].sharedMaterial.color.a<.22f&&panes[0].sharedMaterial.mainTexture==null&&panes[0].sharedMaterial.renderQueue>=3000,"glass has a transparent material without baked Meshy background");
                var pbr=body.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Where(m=>m!=null&&m.mainTexture!=null).ToArray();
                Need(pbr.Length>0&&pbr.All(m=>m.mainTexture.width>=2048&&m.mainTexture.height>=2048),"cabinet retains actual 2K Meshy base colour");
                var bottle=Resources.Load<GameObject>("Environment/MeshyInteractive/Bottle");
                var bottleMeshes=bottle.GetComponentsInChildren<MeshFilter>().Select(f=>f.sharedMesh).ToArray();
                for(int index=0;index<3;index++)Need(actor.Part("bottle_"+index).GetComponentsInChildren<MeshFilter>().Any(f=>bottleMeshes.Contains(f.sharedMesh)),"existing Meshy-v1 bottle remains at slot "+index);
                for(int step=0;step<=21;step++)
                {
                    actor.Apply(new Dictionary<string,object>{{"door",step/21d},{"latch",1d},{"target_index",0},{"held",-1},{"selected",-1}},true);
                    Need(actor.CheckClearances(),"door sweep clears body and all original bottles at step "+step);
                }
                Need(Mathf.Abs(Mathf.DeltaAngle(frame.localEulerAngles.y,105))<.01f,"full existing 105 degree door travel");
                Debug.Log("MESHY_CABINET_GEOMETRY_OK: imported source body/frame/latch, separate transparent pane, 2K PBR, v1 bottles and 22-pose clearances");
                UnityEngine.Object.DestroyImmediate(root);root=null;
                // Reuse the actual pointer/rotation/tray/save/load/cost regression against the newly bound cabinet.
                MedicineMeshySmoke.Run();
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
