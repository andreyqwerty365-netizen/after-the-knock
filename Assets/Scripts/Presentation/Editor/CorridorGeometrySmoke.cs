#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class CorridorGeometrySmoke
    {
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var parent=new GameObject("Geometry verification");
                var font=Font.CreateDynamicFontFromOSFont("Cambria",22);
                var world=CorridorWorld.Build(parent.transform,font,null,null);
                int floors=0;
                foreach(var renderer in world.GetComponentsInChildren<MeshRenderer>())if(renderer.name=="Floorboards"||renderer.name=="Woven runner")floors++;
                if(floors!=2)throw new Exception("CORRIDOR_GEOMETRY_FAIL: solid floorboards and runner meshes required");
                Physics.SyncTransforms();
                if(!Physics.Raycast(new Vector3(0,1,-4),Vector3.down,out var hit,2)||Vector3.Dot(hit.normal,Vector3.up)<.98f)throw new Exception("CORRIDOR_GEOMETRY_FAIL: actual walking floor must face upward");
                if(world.DoorCount!=4)throw new Exception("CORRIDOR_GEOMETRY_FAIL: four actual hinges required");
                foreach(string room in new[]{"kitchen","bedroom","infirmary","storage"})
                    if(world.DoorAngle(room)>.01f)throw new Exception("CORRIDOR_GEOMETRY_FAIL: doors must begin closed");
                foreach(var door in world.GetComponentsInChildren<CorridorDoor>())
                {
                    Vector3 openedLeaf=door.Hinge.TransformDirection(Quaternion.Euler(0,door.OpenAngle,0)*Vector3.right);
                    if(Vector3.Dot(openedLeaf,Vector3.right*Mathf.Sign(door.Hinge.position.x))<.8f)
                        throw new Exception("CORRIDOR_GEOMETRY_FAIL: door should open into room, away from walking capsule: "+door.RoomId);
                }
                UnityEngine.Object.DestroyImmediate(parent);Debug.Log("CORRIDOR_GEOMETRY_OK: textured surfaces face upward, four closed physical hinges");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
#endif
