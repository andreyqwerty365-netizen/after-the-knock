#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class ObjectInteractionSmoke
    {
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("Object interaction acceptance");var view=root.AddComponent<ShelterView>();root.SendMessage("Start");view.BeginGame();view.OpenRoom("kitchen");
                var stage=root.GetComponentInChildren<RoomStage>();
                Require(!root.GetComponentsInChildren<Button>().Any(x=>x.name.StartsWith("Hotspot: ")),"Room must expose physical objects without floating label buttons");
                Require(stage.GetComponentsInChildren<Component>().Any(x=>x!=null&&x.GetType().Name=="RoomObjectTarget"),"Physical object targets exist");
                var target=stage.ObjectTarget("Печь");Require(target!=null,"Stove target bound to visible cooker");
                var contours=stage.GetComponentsInChildren<ObjectContour>();
                Require(contours.All(c=>c.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Object contour")).All(r=>!r.enabled)),"Room interaction contours are hidden before hover");
                target.Contour.SetHover(true);
                Require(contours.Where(c=>c!=target.Contour).All(c=>c.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Object contour")).All(r=>!r.enabled)),"Hover reveals only the selected object");
                target.Contour.SetHover(false);
                Require(view.World.GetComponentsInChildren<ObjectContour>().Length==0,"Corridor door and mirror have no interaction contours");
                var pointer=root.GetComponentInChildren<RoomObjectInput>();Canvas.ForceUpdateCanvases();var rect=pointer.GetComponent<RectTransform>();var uv=stage.Eye.WorldToViewportPoint(target.Bounds.center);
                bool visible=false;Vector2 pixel=Vector2.zero;
                for(int x=-5;x<=5&&!visible;x++)for(int y=-5;y<=5&&!visible;y++)
                {var at=stage.Eye.WorldToViewportPoint(target.Bounds.center+new Vector3(target.Bounds.extents.x*x/5f,target.Bounds.extents.y*y/5f,0));pixel=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(new Vector2(Mathf.LerpUnclamped(rect.rect.xMin,rect.rect.xMax,at.x),Mathf.LerpUnclamped(rect.rect.yMin,rect.rect.yMax,at.y))));visible=pointer.Pick(pixel)==target;}
                if(!visible){var ray=stage.Eye.ViewportPointToRay(uv);Physics.Raycast(ray,out var hit,stage.Eye.farClipPlane,1<<RoomStage.StageLayer);Debug.Log("OBJECT_RAY_DIAGNOSTIC: target="+target.name+" bounds="+target.Bounds+" uv="+uv+" rect="+rect.rect+" eye="+stage.Eye.transform.position+" hit="+(hit.collider==null?"none":hit.collider.name)+" allowed="+pointer.Allowed());}
                Require(visible,"Raycast on a visible cooker surface selects the cooker");
                int minute=D.I(view.Model.State,"minute");target.Click();
                Require(root.GetComponentsInChildren<Button>().Any(x=>x.name=="Choice: Выбрать повара"),"First click immediately opens the stove action without a guide prerequisite");
                Require(!MechanicGuideSystem.NeedsIntroduction(view.Model.State,"cooking"),"First-use explanation is remembered without a modal confirmation");
                Require(!root.GetComponentsInChildren<Button>().Any(x=>x.name=="Guide continue"),"No guide continue prerequisite exists");
                Require(D.I(view.Model.State,"minute")==minute,"First-use guide does not advance world time");
                Require(stage.Eye.fieldOfView<48,"Interacting focuses the camera on the object");
                Require(root.GetComponentsInChildren<Button>().Any(x=>x.name=="Guide reopen"),"Manual can be reopened from activity");
                root.SendMessage("CloseModal");Require(stage.Eye.fieldOfView>=48,"Closing restores the room view");
                view.ReturnToCorridor();var original=view.World.Eye.transform.position;view.SelectObject("basement_cabinet");
                Require(Vector3.Distance(view.World.Eye.transform.position,original)>.1f,"Cabinet examination focuses world camera");root.SendMessage("CloseModal");
                Require(Vector3.Distance(view.World.Eye.transform.position,original)<.001f,"Closing cabinet restores world camera");
                UnityEngine.Object.DestroyImmediate(root);Debug.Log("OBJECT_INTERACTION_SMOKE_OK: physical targets, book, camera focus and return");EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void Require(bool value,string message){if(!value)throw new Exception("OBJECT_INTERACTION_SMOKE_FAIL: "+message);}
    }
}
#endif
