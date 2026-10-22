#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AfterTheKnock
{
    public static class PhysicalPointerHitSmoke
    {
        static void Need(bool value,string message){if(!value)throw new InvalidOperationException(message);}
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var eye=new GameObject("Pointer test eye").AddComponent<Camera>();eye.transform.position=new Vector3(0,0,-2);eye.fieldOfView=45;
                var part=GameObject.CreatePrimitive(PrimitiveType.Cube);part.transform.localScale=new Vector3(.035f,.025f,.02f);var shape=part.GetComponent<Collider>();Physics.SyncTransforms();
                Vector2 center=eye.WorldToScreenPoint(part.transform.position);var bounds=PhysicalPointerHit.ScreenBounds(eye,part.transform,shape);
                Need(PhysicalPointerHit.Accept(eye,part.transform,shape,new[]{shape},center),"Actual small control centre remains clickable");
                Vector2 padded=new Vector2(bounds.xMax+8,center.y);
                Need(PhysicalPointerHit.Accept(eye,part.transform,shape,new[]{shape},padded),"Visible tiny control must accept a first press eight pixels outside metal");
                Need(!PhysicalPointerHit.Accept(eye,part.transform,shape,new[]{shape},center+Vector2.right*100),"Distant empty space must not activate control");
                var cover=GameObject.CreatePrimitive(PrimitiveType.Cube);cover.transform.position=new Vector3(0,0,-.2f);cover.transform.localScale=new Vector3(.4f,.4f,.04f);Physics.SyncTransforms();
                Need(!PhysicalPointerHit.Accept(eye,part.transform,shape,new[]{shape,cover.GetComponent<Collider>()},center),"Opaque cover must block actual control");
                Need(!PhysicalPointerHit.Accept(eye,part.transform,shape,new[]{shape,cover.GetComponent<Collider>()},padded),"Padding must not reach through opaque cover");
                Debug.Log("PHYSICAL_POINTER_HIT_SMOKE_OK: actual tiny metal, generous first press, bounded padding and opaque occlusion");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
#endif
