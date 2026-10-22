#if UNITY_EDITOR
using System;
using System.Linq;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AfterTheKnock
{
    public static class FeedbackWorldSmoke
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        static void WithStove(Action<ShelterView,RoomStage> inspect)
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("Stove composition acceptance");var view=root.AddComponent<ShelterView>();root.SendMessage("Start");
                view.Model.NewGame();view.Model.Perform("opening_start",new System.Collections.Generic.Dictionary<string,object>{{"manual_cycle",true}});view.Model.Perform("opening_arrive");view.BeginGame();
                MechanicGuideSystem.Read(view.Model.State,"cooking");view.OpenRoom("kitchen");var kitchen=view.GetComponentInChildren<RoomStage>();
                Need(kitchen.GetComponentsInChildren<RoomResident>().Any(r=>r.Id=="vera"),"Real kitchen fixture must include Vera.");
                kitchen.ObjectTarget("Печь").Click();Canvas.ForceUpdateCanvases();inspect(view,kitchen);
            }
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
        static void StoveScreenshot(ShelterView view,RoomStage kitchen,string name)
        {
            kitchen.Eye.aspect=16f/9;Canvas.ForceUpdateCanvases();
            string path=Path.GetFullPath("tests/artifacts/user-feedback/stove-candidates/"+name+".png");Directory.CreateDirectory(Path.GetDirectoryName(path));
            var canvas=view.GetComponentInChildren<Canvas>();var surface=view.GetComponentsInChildren<RawImage>().Single(i=>i.name=="Room artwork");
            var roomTarget=new RenderTexture(1920,1080,24);roomTarget.Create();var target=new RenderTexture(1920,1080,24);target.Create();
            var oldRoomTarget=kitchen.Eye.targetTexture;var oldSurface=surface.texture;var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;float oldDistance=canvas.planeDistance;
            var layers=new System.Collections.Generic.Dictionary<GameObject,int>();var uiObject=new GameObject("Stove editor capture UI");var ui=uiObject.AddComponent<Camera>();
            ui.enabled=false;ui.transform.position=new Vector3(2000,2000,2000);ui.clearFlags=CameraClearFlags.SolidColor;ui.backgroundColor=Color.black;ui.cullingMask=1<<5;ui.orthographic=true;ui.orthographicSize=5;ui.nearClipPlane=.1f;ui.farClipPlane=10;ui.targetTexture=target;
            var oldActive=RenderTexture.active;Texture2D pixels=null;
            try
            {
                kitchen.Eye.targetTexture=roomTarget;surface.texture=roomTarget;kitchen.Eye.Render();
                foreach(var t in canvas.GetComponentsInChildren<Transform>(true)){layers[t.gameObject]=t.gameObject.layer;t.gameObject.layer=5;}
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=ui;canvas.planeDistance=1;Canvas.ForceUpdateCanvases();ui.Render();
                RenderTexture.active=target;pixels=new Texture2D(1920,1080,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,1920,1080),0,0);pixels.Apply();File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=oldActive;canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;canvas.planeDistance=oldDistance;foreach(var pair in layers)pair.Key.layer=pair.Value;surface.texture=oldSurface;kitchen.Eye.targetTexture=oldRoomTarget;ui.targetTexture=null;Canvas.ForceUpdateCanvases();
                roomTarget.Release();target.Release();UnityEngine.Object.DestroyImmediate(roomTarget);UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(uiObject);if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);
            }
            Debug.Log("STOVE_CANDIDATE: "+name+" camera="+kitchen.Eye.transform.localPosition+" target="+kitchen.ObjectTarget("Печь").Bounds+" Vera="+kitchen.GetComponentsInChildren<RoomResident>().Single(r=>r.Id=="vera").transform.localPosition);
        }
        static void StoveFraming(RoomStage kitchen)
        {
            Physics.SyncTransforms();var stove=kitchen.ObjectTarget("Печь");var eye=kitchen.Eye;var center=eye.WorldToViewportPoint(stove.Bounds.center);
            Need(center.x>.15f&&center.x<.43f,"Stove must be centered in the free left side of the screen; x="+center.x);
            foreach(float x in new[]{-.8f,0f,.8f})foreach(float y in new[]{-.6f,0f,.6f})
            {
                var point=stove.Bounds.center+new Vector3(stove.Bounds.extents.x*x,stove.Bounds.extents.y*y,stove.Bounds.extents.z);
                var viewport=eye.WorldToViewportPoint(point);Need(viewport.z>0&&viewport.x>.01f&&viewport.x<.59f&&viewport.y>.03f&&viewport.y<.96f,"The stove front must fit left of the panel: "+viewport);
                var ray=new Ray(eye.transform.position,point-eye.transform.position);
                foreach(var hit in Physics.RaycastAll(ray,Vector3.Distance(ray.origin,point),1<<RoomStage.StageLayer))Need(hit.collider.GetComponentInParent<RoomResident>()==null,"A resident must not cover the stove front.");
            }
        }
        public static void RunStove()
        {
            try{WithStove((view,kitchen)=>{StoveScreenshot(view,kitchen,"candidate-a");StoveFraming(kitchen);});Debug.Log("FEEDBACK_STOVE_SMOKE_OK: real Vera kitchen, entire stove front left of the panel, no resident occlusion");EditorApplication.Exit(0);}
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        public static void RunStoveCandidates()
        {
            try
            {
                WithStove((view,kitchen)=>
                {
                    var aim=kitchen.ObjectTarget("Печь").Bounds.center;aim.y=kitchen.ObjectTarget("Печь").Bounds.max.y-.20f;
                    foreach(var entry in new[]{new {Name="candidate-a",Offset=new Vector3(.9f,.75f,1.2f),Fov=54f,Shift=.60f},new {Name="candidate-b",Offset=new Vector3(1.1f,.85f,1.45f),Fov=48f,Shift=.66f}})
                    {
                        var position=aim+kitchen.transform.TransformDirection(entry.Offset);var straight=Quaternion.LookRotation(aim-position,Vector3.up);var right=straight*Vector3.right;
                        kitchen.Eye.transform.position=position;kitchen.Eye.transform.rotation=Quaternion.LookRotation(aim+right*entry.Shift-position,Vector3.up);kitchen.Eye.fieldOfView=entry.Fov;
                        StoveScreenshot(view,kitchen,entry.Name);
                    }
                });Debug.Log("FEEDBACK_STOVE_CANDIDATES_OK: two actual kitchen camera candidates captured");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
        }
        public static void Run()
        {
            GameObject root=null;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                root=new GameObject("World feedback regression");
                var world=CorridorWorld.Build(root.transform,Font.CreateDynamicFontFromOSFont("Cambria",20),null,null);
                world.Lighting.SetTime(1320,"clear");world.Lighting.SetAtmosphere(0,0);
                world.PlacePlayer(new Vector3(3.25f,BasementWorld.Floor+.04f,10.3f),0);world.Basement.ForceOutage();
                world.Basement.SendMessage("Update");var optics=world.Eye.GetComponent<HorrorCameraEffect>();optics.SendMessage("OnPreCull");
                Need(optics.DarkVisibility>=2.4f,"Cellar darkness must reveal steps and the floor beyond the old one metre radius.");
                Need(optics.LocalVisibilityLamp.range>=3f&&optics.LocalVisibilityLamp.transform.localPosition.y<-.4f,"Visibility light must reach the player's feet.");
                var reserve=world.GetComponentsInChildren<Light>().SingleOrDefault(l=>l.name=="Candle / stair approach / cellar");
                Need(reserve!=null&&reserve.enabled&&reserve.range>=7f,"A physical reserve flame must weakly reveal generator and tool search area during an outage.");
                var image=new GameObject("Room image",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();image.transform.SetParent(root.transform);
                var kitchen=RoomStage.Create(root.transform,"kitchen",image);kitchen.RegisterObject("Печь");kitchen.RegisterObject("Пайки");
                var table=kitchen.ObjectTarget("Пайки");Need(table!=null&&table.name.Replace('_',' ').StartsWith("Kitchen carved dining table"),"Rations must bind the whole dining table.");
                Physics.SyncTransforms();
                foreach(float x in new[]{-.65f,0f,.65f})foreach(float z in new[]{-.65f,0f,.65f})
                {
                    var p=table.Bounds.center+new Vector3(table.Bounds.extents.x*x,0,table.Bounds.extents.z*z);p.y=table.Bounds.max.y+.75f;
                    Need(Physics.Raycast(p,Vector3.down,out var hit,1.8f,1<<RoomStage.StageLayer),"Dining tabletop must receive pointer rays across its full surface.");
                    var part=hit.collider.GetComponentInParent<RoomObjectPart>();
                    Need((part!=null?part.Target:hit.collider.GetComponentInParent<RoomObjectTarget>())==table,"Tableware must route pointer selection to rations.");
                }
                kitchen.FocusObject("Печь");var stove=kitchen.ObjectTarget("Печь");var camera=kitchen.Eye;
                Need(camera.transform.position.y>stove.Bounds.max.y+.15f&&Vector3.Dot(camera.transform.up,Vector3.up)>.8f,"Stove camera must remain upright, above the hob and on the room side.");
                var domestic=kitchen.GetComponent<ShelterWorldConsequences>();var cloth=domestic.PatchedTowel.GetComponentInChildren<MeshRenderer>();
                Need(cloth.bounds.min.y>=table.Bounds.max.y&&cloth.bounds.min.y-table.Bounds.max.y<.035f,"Kitchen towel must rest on the dining tabletop.");
                var bedroom=RoomStage.Create(root.transform,"bedroom",image);bedroom.RegisterObject("Кровать");bedroom.ConfigureManualCycle(()=>{},()=>{});bedroom.OpenPrayerBook(()=>{});
                var book=bedroom.ObjectTarget("Молитвенник");book.SetHover(true);
                Need(!book.GetComponentsInParent<RoomPrayerBook>().Single().GetComponentsInChildren<MeshRenderer>().Any(r=>r.name.StartsWith("Object contour")&&r.enabled),"Held prayer book must not keep the closed-book outline across moving pages.");
                Debug.Log("FEEDBACK_WORLD_SMOKE_OK: wider floor visibility, cellar candle route, whole-table rations, upright stove, supported towel, stable prayer book outline");EditorApplication.Exit(0);
            }
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);}
            finally{if(root!=null)UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
#endif
