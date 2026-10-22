#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace AfterTheKnock
{
    // Run with graphics enabled: unreadable sprite coverage exercises the GPU alpha-copy path.
    public static class ResidentOcclusionSmoke
    {
        static void Need(bool value,string message){if(!value)throw new Exception("RESIDENT_OCCLUSION_FAIL: "+message);}
        public static void Run()
        {
            GameObject root=null;bool ok=false;
            try
            {
                Need(!Application.isPlaying,"Run outside PlayMode");
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Resident occlusion acceptance");var view=root.AddComponent<ShelterView>();root.SendMessage("Start");view.BeginGame();view.OpenRoom("bedroom");
                if(EventSystem.current==null)typeof(EventSystem).GetMethod("OnEnable",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(root.GetComponentInChildren<EventSystem>(),null);
                Canvas.ForceUpdateCanvases();var input=root.GetComponentsInChildren<RoomObjectInput>().Single();input.Allowed=()=>true;
                var stage=input.Stage;stage.ClearResidents();
                // Keep real EventSystem/GraphicRaycaster dispatch, but isolate authored UI and furniture.
                foreach(var c in stage.GetComponentsInChildren<Collider>())c.enabled=false;
                foreach(var graphic in root.GetComponentsInChildren<Graphic>())graphic.raycastTarget=false;
                var surface=input.GetComponent<RawImage>();surface.raycastTarget=true;
                foreach(bool unreadable in new[]{false,true})SpriteCases(stage,input,surface,unreadable);
                foreach(var appearance in new[]{"vera","nina","mark","stranger","host","lev"})ModelCases(stage,surface,appearance);
                Debug.Log("RESIDENT_OCCLUSION_OK: UI alpha holes, opaque body, foreground depth, cropped/offset surface, unreadable alpha and animated model geometry");ok=true;
            }
            catch(Exception e){Debug.LogException(e);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
            EditorApplication.Exit(ok?0:1);
        }
        static Image Portrait(RawImage surface,Sprite sprite)
        {
            var go=new GameObject("Resident synthetic UI",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));go.transform.SetParent(surface.transform.parent,false);
            var image=go.GetComponent<Image>();image.sprite=sprite;image.raycastTarget=true;image.color=Color.white;return image;
        }
        static Vector2 Screen(RawImage surface,Camera eye,Vector3 world)
        {
            var uv=eye.WorldToViewportPoint(world);var crop=surface.uvRect;var rect=surface.rectTransform;
            return RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(new Vector3(rect.rect.xMin+(uv.x-crop.x)/crop.width*rect.rect.width,rect.rect.yMin+(uv.y-crop.y)/crop.height*rect.rect.height,0)));
        }
        static void SpriteCases(RoomStage stage,RoomObjectInput input,RawImage surface,bool unreadable)
        {
            var texture=new Texture2D(64,64,TextureFormat.RGBA32,false,true);texture.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[4096];for(int y=0;y<64;y++)for(int x=0;x<64;x++)pixels[y*64+x]=new Color32(255,255,255,(byte)(x<16?255:x<32?30:x<48?31:255));
            texture.SetPixels32(pixels);texture.Apply(false,unreadable);var sprite=Sprite.Create(texture,new Rect(0,0,64,64),new Vector2(.5f,.5f),64,0,SpriteMeshType.FullRect);
            var image=Portrait(surface,sprite);stage.AddResident(image,"alpha-test",0,1,"synthetic-alpha-test");
            var resident=stage.GetComponentsInChildren<RoomResident>().Single();var visual=resident.GetComponent<SpriteRenderer>();
            image.gameObject.AddComponent<Button>().onClick.AddListener(()=>{});
            var filter=image.gameObject.AddComponent<ResidentRoomHover>();filter.image=image;filter.stage=stage;filter.residentId="alpha-test";
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.name="Synthetic visible object";cube.transform.SetParent(stage.transform,false);cube.layer=RoomStage.StageLayer;
            var target=cube.AddComponent<RoomObjectTarget>();target.Activate=()=>{};
            try
            {
                for(int pass=0;pass<2;pass++)
                {
                    if(pass==1){stage.SwitchView();surface.rectTransform.offsetMin=new Vector2(61,37);surface.rectTransform.offsetMax=new Vector2(-83,-49);surface.uvRect=new Rect(.07f,.04f,.86f,.92f);}
                    var center=visual.bounds.center;stage.Eye.transform.position=center+Vector3.back*4;stage.Eye.transform.LookAt(center);resident.Sync();
                    center=visual.bounds.center;stage.Eye.transform.position=center+Vector3.back*4;stage.Eye.transform.LookAt(center);resident.Sync();
                    Canvas.ForceUpdateCanvases();
                    foreach(float u in new[]{.125f,.375f,.625f,.875f})
                    {
                        bool solid=u<.25f||u>.5f;var point=visual.transform.TransformPoint(new Vector3(u-.5f,0,0));var screen=Screen(surface,stage.Eye,point);
                        Need(stage.PointerRay(screen,null,out var ray),"surface point maps to ray");
                        cube.transform.position=point+ray.direction*.35f;cube.transform.rotation=stage.Eye.transform.rotation;cube.transform.localScale=Vector3.one*.12f;Physics.SyncTransforms();
                        Need((input.Pick(screen)==target)==!solid,"alpha cutoff and object behind body; u="+u+" unreadable="+unreadable);
                        Need(filter.IsRaycastLocationValid(screen,null)==solid,"dialogue accepts only visible body");
                        if(solid)Need(RectTransformUtility.RectangleContainsScreenPoint(image.rectTransform,screen,null),"dialogue rectangle covers opaque sprite in offset view");
                        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=screen},hits);
                        Need(image.depth<0||hits.Count>0&&hits[0].gameObject==(solid?image.gameObject:surface.gameObject),"real UI routes body/hole correctly u="+u+" pass="+pass+" hits="+string.Join(",",hits.Select(h=>h.gameObject.name))+" rect="+image.rectTransform.rect+" point="+screen+" culled="+image.canvasRenderer.cull);
                        cube.transform.position=point-ray.direction*.35f;Physics.SyncTransforms();
                        Need(input.Pick(screen)==target&&!filter.IsRaycastLocationValid(screen,null),"foreground object wins over resident");
                    }
                }
            }
            finally
            {
                stage.ClearResidents();UnityEngine.Object.DestroyImmediate(image.gameObject);UnityEngine.Object.DestroyImmediate(cube);UnityEngine.Object.DestroyImmediate(sprite);UnityEngine.Object.DestroyImmediate(texture);
                surface.rectTransform.offsetMin=surface.rectTransform.offsetMax=Vector2.zero;surface.uvRect=new Rect(0,0,1,1);
            }
        }
        static void ModelCases(RoomStage stage,RawImage surface,string appearance)
        {
            var texture=new Texture2D(2,2);var sprite=Sprite.Create(texture,new Rect(0,0,2,2),Vector2.one*.5f);var image=Portrait(surface,sprite);
            stage.AddResident(image,"model-probe",0,1,appearance);var resident=stage.GetComponentsInChildren<RoomResident>().Single();
            image.gameObject.AddComponent<Button>();var filter=image.gameObject.AddComponent<ResidentRoomHover>();filter.image=image;filter.stage=stage;filter.residentId="model-probe";
            var probes=new List<MeshCollider>();var baked=new List<Mesh>();
            try
            {
                resident.transform.localScale=new Vector3(1.15f,.85f,1.1f);
                var renderers=resident.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&!r.name.StartsWith("Object contour")).ToArray();Need(renderers.Length>0,appearance+" actual model");
                foreach(var renderer in renderers)
                {
                    var skin=renderer as SkinnedMeshRenderer;var mesh=skin!=null?skin.sharedMesh:renderer.GetComponent<MeshFilter>().sharedMesh;
                    Need(mesh.isReadable,appearance+" mesh readable: "+AssetDatabase.GetAssetPath(mesh));
                    if(skin!=null){mesh=new Mesh();skin.BakeMesh(mesh,true);baked.Add(mesh);}
                    var probe=new GameObject("Independent model probe"){layer=2};probe.transform.SetParent(renderer.transform,false);var collider=probe.AddComponent<MeshCollider>();collider.cookingOptions=MeshColliderCookingOptions.None;collider.sharedMesh=mesh;probes.Add(collider);
                }
                Physics.SyncTransforms();var bounds=probes[0].bounds;foreach(var probe in probes)bounds.Encapsulate(probe.bounds);
                var origin=bounds.center+Vector3.back*4;stage.Eye.transform.position=origin;stage.Eye.transform.LookAt(bounds.center);resident.Sync();Canvas.ForceUpdateCanvases();int count=0;
                for(int y=0;y<17;y++)for(int x=0;x<17;x++)
                {
                    var point=new Vector3(Mathf.Lerp(bounds.min.x,bounds.max.x,(x+.5f)/17),Mathf.Lerp(bounds.min.y,bounds.max.y,(y+.5f)/17),bounds.center.z);
                    var ray=new Ray(origin,(point-origin).normalized);float nearest=float.PositiveInfinity;foreach(var probe in probes)if(probe.Raycast(ray,out var hit,20))nearest=Mathf.Min(nearest,hit.distance);
                    bool expected=!float.IsPositiveInfinity(nearest),actual=resident.VisibleHit(ray,out var depth);Need(expected==actual,appearance+" visual/probe silhouette x="+x+" y="+y+" expected="+expected+" actual="+actual+" referenceDepth="+nearest+" actualDepth="+depth+" ray="+ray);
                    if(expected){count++;Need(Mathf.Abs(nearest-depth)<.003f,appearance+" visual/probe depth including scale expected="+nearest+" actual="+depth+" x="+x+" y="+y);if(count==1){var screen=Screen(surface,stage.Eye,ray.GetPoint(depth));Need(RectTransformUtility.RectangleContainsScreenPoint(image.rectTransform,screen,null),appearance+" dialogue rectangle covers actual mesh screen="+screen+" rect="+image.rectTransform.rect+" anchor="+image.rectTransform.anchorMin+" position="+image.rectTransform.position+" bounds="+bounds);var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=screen},hits);Need(filter.IsRaycastLocationValid(screen,null)&&(image.depth<0||hits.Count>0&&hits[0].gameObject==image.gameObject),appearance+" opaque model retains UI dialogue");}}
                }
                Need(count>10,appearance+" reference has sufficient body samples count="+count+" bounds="+bounds);
            }
            finally{foreach(var p in probes)UnityEngine.Object.DestroyImmediate(p.gameObject);foreach(var m in baked)UnityEngine.Object.DestroyImmediate(m);stage.ClearResidents();UnityEngine.Object.DestroyImmediate(image.gameObject);UnityEngine.Object.DestroyImmediate(sprite);UnityEngine.Object.DestroyImmediate(texture);}
        }
    }
}
#endif
