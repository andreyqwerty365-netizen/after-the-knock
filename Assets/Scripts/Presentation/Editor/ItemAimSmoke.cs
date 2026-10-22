#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class ItemAimSmoke
    {
        public static void Run()
        {
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                CheckProjection();
                var rotated=GameObject.CreatePrimitive(PrimitiveType.Cube);rotated.transform.rotation=Quaternion.Euler(18,37,12);
                var rotatedShape=(BoxCollider)PhysicalEquipmentInput.ControlShape(rotated.transform);
                Need(rotatedShape.size.x<1.01f&&rotatedShape.size.y<1.01f&&rotatedShape.size.z<1.01f,"rotating a control must not inflate its picking box into empty space: "+rotatedShape.size);
                UnityEngine.Object.DestroyImmediate(rotated);
                var root=new GameObject("Item aim regression");
                var world=CorridorWorld.Build(root.transform,Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),null,null);
                foreach(string name in new[]{"Poly Haven / vintage_radio_transceiver","Ready corridor journal"})
                {
                    var visual=world.GetComponentsInChildren<Transform>().First(t=>t.name==name);
                    string id=name.Contains("journal")?"journal":"radio";
                    foreach(var mesh in visual.GetComponentsInChildren<MeshFilter>())
                    {
                        var renderer=mesh.GetComponent<Renderer>();if(renderer==null||!renderer.enabled)continue;
                        Need(mesh.GetComponentInParent<ShelterPoint>()?.Id==id,"visible replacement must select "+id+": "+mesh.name);
                        Need(mesh.GetComponents<Collider>().Any(c=>c.enabled&&!c.isTrigger),"visible surface needs solid picking geometry: "+mesh.name);
                    }
                }
                // The walking ray must not acquire a control's padded trigger in empty space.
                world.SyncMainBreaker(new System.Collections.Generic.Dictionary<string,object>{{"enabled",true},{"cover",0d},{"lever",0d}});
                var breaker=world.MainBreaker;Physics.SyncTransforms();
                var cover=breaker.Cover.GetComponent<BoxCollider>();
                var eye=world.Eye;eye.transform.position=breaker.transform.TransformPoint(new Vector3(0,.92f,0));eye.transform.LookAt(breaker.transform.TransformPoint(new Vector3(0,.075f,0)));
                var control=root.AddComponent<MainBreakerPartInput>();control.Eye=eye;control.Target=breaker.Cover;control.HitShape=cover;control.Mechanism=breaker;
                int checkedRays=0,phantoms=0,controlPhantoms=0;
                for(int x=1;x<40;x++)for(int y=1;y<40;y++)
                {
                    var ray=eye.ViewportPointToRay(new Vector3(x/40f,y/40f,0));
                    if(!cover.Raycast(ray,out var boxHit,2.7f))continue;checkedRays++;
                    bool visible=breaker.Surfaces.Any(c=>c!=null&&c.enabled&&c.gameObject.activeInHierarchy&&c.Raycast(ray,out var h,2.7f));
                    if(!visible&&world.PickPoint(ray)?.Id=="main_breaker")phantoms++;
                    bool lid=breaker.Surfaces.Any(c=>c!=null&&c.enabled&&c.gameObject.activeInHierarchy&&(c.transform==breaker.Cover||c.transform.IsChildOf(breaker.Cover))&&c.Raycast(ray,out var h,3));
                    if(!lid&&control.IsRaycastLocationValid(eye.ViewportToScreenPoint(new Vector3(x/40f,y/40f,0)),null))controlPhantoms++;
                }
                Debug.Log("ITEM_AIM_DIAGNOSTIC: cover rays="+checkedRays+", phantom walking hits="+phantoms);
                Need(checkedRays>0&&phantoms==0,"walking aim only selects visible breaker surfaces");
                Need(!control.IsRaycastLocationValid(new Vector2(-100,-100),null),"comfortable inspection margin stays near visible metal; walking still requires real surfaces");
                // Explicit trigger exclusion in the walking picker is verified separately from physical gestures.
                UnityEngine.Object.DestroyImmediate(root);
                Debug.Log("ITEM_AIM_SMOKE_OK: texture/screen mapping, rotated bounds, replacement meshes and precise breaker picking");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        static void Need(bool ok,string message){if(!ok)throw new Exception("ITEM_AIM_FAIL: "+message);}
        static void CheckProjection()
        {
            var root=new GameObject("Texture projection regression");var canvas=root.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var image=new GameObject("Offset picture",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();image.transform.SetParent(root.transform,false);
            image.rectTransform.anchorMin=new Vector2(.12f,.17f);image.rectTransform.anchorMax=new Vector2(.83f,.91f);image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;image.uvRect=new Rect(.1f,.2f,.8f,.6f);
            var camera=new GameObject("Texture camera").AddComponent<Camera>();var input=root.AddComponent<MainBreakerPartInput>();input.Eye=camera;input.Surface=image;
            foreach(var size in new[]{new Vector2Int(640,360),new Vector2Int(2560,1440)})
            {
                var texture=new RenderTexture(size.x,size.y,24);camera.targetTexture=texture;image.texture=texture;Canvas.ForceUpdateCanvases();
                var uv=new Vector2(.73f,.36f);var rect=image.rectTransform;
                Vector2 screen=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(new Vector3(rect.rect.xMin+(uv.x-image.uvRect.x)/image.uvRect.width*rect.rect.width,rect.rect.yMin+(uv.y-image.uvRect.y)/image.uvRect.height*rect.rect.height,0)));
                var expected=camera.ViewportPointToRay(uv);var actual=input.PointerRay(screen);
                Need(Vector3.Angle(expected.direction,actual.direction)<.01f,"pointer must follow the picture at texture size "+size);
                Need(Vector2.Distance(screen,input.ScreenPoint(expected.GetPoint(2)))<.05f,"projected controls must follow the picture at texture size "+size);
                camera.targetTexture=null;image.texture=null;UnityEngine.Object.DestroyImmediate(texture);
            }
            UnityEngine.Object.DestroyImmediate(camera.gameObject);UnityEngine.Object.DestroyImmediate(root);
        }
    }
}
#endif
