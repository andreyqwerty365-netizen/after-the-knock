using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UIEventSystem=UnityEngine.EventSystems.EventSystem;
namespace AfterTheKnock
{
    public sealed partial class ShelterView
    {
        void CaptureBasementFrame(string path)
        {
            // A hidden Windows swapchain does not render. Use the actual cameras and
            // a second UI camera so the final image still keeps interface text crisp.
            var target=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);target.Create();
            var oldTarget=World.Eye.targetTexture;var oldMode=canvas.renderMode;var oldCamera=canvas.worldCamera;float oldDistance=canvas.planeDistance;
            var layers=new Dictionary<GameObject,int>();var uiObject=new GameObject("Capture UI camera");var ui=uiObject.AddComponent<Camera>();ui.enabled=false;ui.transform.position=new Vector3(2000,2000,2000);ui.clearFlags=CameraClearFlags.Depth;ui.cullingMask=1<<5;ui.orthographic=true;ui.orthographicSize=5;ui.nearClipPlane=.1f;ui.farClipPlane=10;ui.targetTexture=target;
            Texture2D pixels=null;
            try
            {
                if(menuBackdrop!=null&&menuBackdrop.gameObject.activeInHierarchy)menuBackdrop.Eye.Render();
                if(modalUI!=null){modalUI.GetComponent<BunkerPrologueStage>()?.Render();modalUI.GetComponent<PrologueArrivalCamera>()?.Render();modalUI.GetComponentInChildren<DoorBoltStage>()?.Render();}
                roomStage?.Eye.Render();World.Eye.targetTexture=target;World.Eye.Render();
                foreach(var t in canvasRoot.GetComponentsInChildren<Transform>(true)){layers[t.gameObject]=t.gameObject.layer;t.gameObject.layer=5;}
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=ui;canvas.planeDistance=1;Canvas.ForceUpdateCanvases();ui.Render();
                var previous=RenderTexture.active;RenderTexture.active=target;pixels=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0);pixels.Apply();RenderTexture.active=previous;
                Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally
            {canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;canvas.planeDistance=oldDistance;foreach(var p in layers)p.Key.layer=p.Value;Canvas.ForceUpdateCanvases();World.Eye.targetTexture=oldTarget;ui.targetTexture=null;target.Release();Destroy(target);Destroy(uiObject);if(pixels!=null)Destroy(pixels);}
        }
        IEnumerator CaptureBasement(string dir)
        {
            Directory.CreateDirectory(dir);Screen.SetResolution(1920,1080,FullScreenMode.Windowed);yield return new WaitForSecondsRealtime(1);
            ShowIntro();yield return new WaitForSecondsRealtime(.9f);CaptureBasementFrame(Path.Combine(dir,"prologue.png"));yield return new WaitForSecondsRealtime(.25f);
            FinishPrologue();Model.Content["events"]=new List<object>();Refresh();World.PlacePlayer(new Vector3(0,.06f,2.4f),0);yield return new WaitForSecondsRealtime(.6f);
            CaptureBasementFrame(Path.Combine(dir,"stairs_entry.png"));yield return new WaitForSecondsRealtime(.3f);
            foreach(var target in new[]{new Vector3(0,0,3.88f),new Vector3(3.25f,0,3.88f),new Vector3(3.25f,0,10.0f)})
            {
                Debug.Log("BASEMENT_WALK_PROBE: input="+World.InputEnabled+" overlay="+modalKind+" direction="+World.Controller.transform.forward+" dt="+Time.unscaledDeltaTime+" focused="+Application.isFocused+" minMove="+World.Controller.minMoveDistance);
                float timeout=Time.realtimeSinceStartup+9;
                while(Time.realtimeSinceStartup<timeout)
                {var d=target-World.Controller.transform.position;d.y=0;if(d.magnitude<.09f)break;World.MovePlayer(new Vector2(d.x,d.z).normalized,Mathf.Min(.025f,Time.unscaledDeltaTime));yield return null;}
                var distance=target-World.Controller.transform.position;distance.y=0;if(distance.magnitude>=.12f){Debug.Log("BASEMENT_WALK_STALL: input="+World.InputEnabled+" overlay="+modalKind+" direction="+World.Controller.transform.forward+" dt="+Time.unscaledDeltaTime);foreach(var blocker in Physics.OverlapCapsule(World.Controller.transform.position+Vector3.up*.25f,World.Controller.transform.position+Vector3.up*1.50f,.40f))Debug.Log("BASEMENT_BLOCKER: "+blocker.name+" bounds="+blocker.bounds);}if(!CaptureCheck(distance.magnitude<.12f,"walk downstairs without teleport or overlay: "+target+" actual "+World.Controller.transform.position))yield break;
            }
            if(!CaptureCheck(Mathf.Abs(World.Controller.transform.position.y-BasementWorld.Floor)<.12f,"basement reached through actual controller collision"))yield break;
            World.FocusPointForCapture("generator");SelectObject("generator");yield return new WaitForSecondsRealtime(.5f);
            if(!CaptureCheck(CaptureClick(CaptureButton("Choice: Подготовить запуск")?.gameObject),"open generator from physical object"))yield break;yield return null;
            if(!CaptureCheck(CaptureClick(CaptureButton("Choice: Проверить крепление")?.gameObject),"inspect actual loose mounting"))yield break;yield return null;
            if(!CaptureCheck(PhysicalBreakerPull(),"actual isolator dragged down"))yield break;yield return null;
            yield return PhysicalFetchWrench();for(int stroke=0;stroke<6;stroke++)yield return PhysicalWrenchStroke(true);
            if(!CaptureCheck(Float(Model.InteractionSnapshot(),"tightening")>=240,"clockwise strokes and regrip tighten actual mounting"))yield break;
            yield return new WaitForSecondsRealtime(.3f);CaptureBasementFrame(Path.Combine(dir,"generator_minigame.png"));yield return new WaitForSecondsRealtime(.3f);
            for(int pump=0;pump<5;pump++){if(!CaptureCheck(PhysicalPress("Physical primer input"),"actual primer pressure stroke"))yield break;yield return new WaitForSecondsRealtime(.15f);}
            if(!CaptureCheck(PhysicalPress("Physical starter input")&&FirstDaysSystem.PowerOn(Model.State),"successful real minigame starts power"))yield break;yield return null;
            ReturnToCorridor();World.PlacePlayer(new Vector3(3.25f,BasementWorld.Floor+.03f,9.72f),17,5);yield return new WaitForSecondsRealtime(.7f);CaptureBasementFrame(Path.Combine(dir,"basement_lit.png"));yield return new WaitForSecondsRealtime(.3f);
            World.PlacePlayer(new Vector3(1.9f,BasementWorld.Floor+.03f,13.4f),-40,37);yield return new WaitForSecondsRealtime(.4f);CaptureBasementFrame(Path.Combine(dir,"water_pump.png"));
            World.PlacePlayer(new Vector3(3.25f,BasementWorld.Floor+.03f,9.72f),17,5);yield return new WaitForSecondsRealtime(.3f);
            if(!CaptureCheck(World.Basement.GetComponentsInChildren<Light>().Length==1&&World.Basement.Bulb.enabled,"only one working cellar bulb"))yield break;
            Physics.SyncTransforms();if(!CaptureCheck(Physics.Linecast(World.Eye.transform.position,World.Basement.Reserve.position,out var hidden)&&hidden.collider.transform.IsChildOf(World.Basement.transform.Find("Corner cabinet")),"cabinet hides reserve from entry"))yield break;
            World.Basement.ForceOutage();yield return new WaitForSecondsRealtime(.4f);CaptureBasementFrame(Path.Combine(dir,"basement_dark.png"));yield return new WaitForSecondsRealtime(.3f);
            var optics=World.Eye.GetComponent<HorrorCameraEffect>();if(!CaptureCheck(optics!=null&&optics.IsSupported&&optics.EffectiveDarkness>.95f,"blackout activates metre-scale depth darkness"))yield break;
            var nearby=World.Eye.GetComponentInChildren<Light>(true);if(!CaptureCheck(nearby!=null&&nearby.enabled,"blackout illuminates nearby ordinary surfaces"))yield break;
            World.PlacePlayer(new Vector3(1.27f,BasementWorld.Floor+.03f,12.30f),-90,5);yield return new WaitForSecondsRealtime(.3f);
            string nearFrame=Path.Combine(dir,"dark_near_wall.png");CaptureBasementFrame(nearFrame);
            var nearImage=new Texture2D(2,2,TextureFormat.RGB24,false);nearImage.LoadImage(File.ReadAllBytes(nearFrame));float nearbyBrightness=0;
            for(int y=600;y<780;y+=23)for(int x=690;x<1160;x+=23){var c=nearImage.GetPixel(x,y);nearbyBrightness+=c.r*.2126f+c.g*.7152f+c.b*.0722f;}
            nearbyBrightness/=168f;Destroy(nearImage);if(!CaptureCheck(nearbyBrightness>.055f,"ordinary concrete within a metre is actually lit: "+nearbyBrightness))yield break;
            World.PlacePlayer(new Vector3(1.27f,BasementWorld.Floor+.03f,13.00f),-90,5);yield return new WaitForSecondsRealtime(.3f);CaptureBasementFrame(Path.Combine(dir,"dark_near_wall_moved.png"));
            if(!CaptureCheck(nearby.enabled&&Vector3.Distance(nearby.transform.position,World.Eye.transform.position+Vector3.down*.65f)<.12f,"nearby illumination follows walking camera with its floor visibility offset"))yield break;
            World.PlacePlayer(new Vector3(3.25f,BasementWorld.Floor+.03f,9.72f),17,5);
            SelectObject("basement_switch");yield return new WaitForSecondsRealtime(.5f);if(!CaptureCheck(World.Basement.SwitchOn&&World.Basement.Bulb.enabled,"manual switch restores bulb"))yield break;
            World.PlacePlayer(new Vector3(4.50f,BasementWorld.Floor+.03f,12.10f),41,4);yield return new WaitForSecondsRealtime(.4f);CaptureBasementFrame(Path.Combine(dir,"cabinet.png"));yield return new WaitForSecondsRealtime(.3f);
            if(!CaptureCheck(!nearby.enabled,"normal lighting disables darkness proximity illumination"))yield break;
            World.PlacePlayer(new Vector3(3.25f,BasementWorld.Floor+.03f,10f),0);
            foreach(var target in new[]{new Vector3(3.25f,0,3.88f),new Vector3(0,0,3.88f),new Vector3(0,0,2.4f)})
            {
                float timeout=Time.realtimeSinceStartup+9;while(Time.realtimeSinceStartup<timeout){var d=target-World.Controller.transform.position;d.y=0;if(d.magnitude<.09f)break;World.MovePlayer(new Vector2(d.x,d.z).normalized,Mathf.Min(.025f,Time.unscaledDeltaTime));yield return null;}
                var d2=target-World.Controller.transform.position;d2.y=0;if(!CaptureCheck(d2.magnitude<.12f,"walk back upstairs: "+target))yield break;
            }
            if(!CaptureCheck(World.Controller.transform.position.y>-.12f,"returned upstairs"))yield break;
            World.PlacePlayer(new Vector3(0,.06f,-3.1f),180);yield return new WaitForSecondsRealtime(.4f);CaptureBasementFrame(Path.Combine(dir,"corridor_effects.png"));yield return new WaitForSecondsRealtime(.3f);
            World.PlacePlayer(new Vector3(.20f,.06f,-1.8f),-34,4);yield return new WaitForSecondsRealtime(.6f);CaptureBasementFrame(Path.Combine(dir,"window_light.png"));yield return new WaitForSecondsRealtime(.8f);CaptureBasementFrame(Path.Combine(dir,"window_light_motion.png"));
            OpenRoom("kitchen");yield return new WaitForSecondsRealtime(.5f);CaptureBasementFrame(Path.Combine(dir,"kitchen_style.png"));ReturnToCorridor();yield return null;
            OpenRoom("infirmary");yield return new WaitForSecondsRealtime(.5f);CaptureBasementFrame(Path.Combine(dir,"infirmary_style.png"));ReturnToCorridor();yield return null;
            OpenRoom("storage");yield return new WaitForSecondsRealtime(.5f);CaptureBasementFrame(Path.Combine(dir,"storage_style.png"));ReturnToCorridor();yield return null;
            OpenRoom("bedroom");yield return new WaitForSecondsRealtime(.4f);CaptureBasementFrame(Path.Combine(dir,"bedroom_effects.png"));yield return new WaitForSecondsRealtime(.3f);
            if(!CaptureCheck(!OpeningSystem.Active(Model.State),"patrol capture follows the equipment scenario outside the opening tutorial"))yield break;
            Canvas.ForceUpdateCanvases();var notebookInput=roomUI.GetComponentInChildren<RoomObjectInput>();var notebook=roomStage.ObjectTarget("Дежурство");
            if(!CaptureCheck(notebookInput!=null&&notebook!=null,"physical duty notebook exists in the bedroom"))yield break;
            var notebookRect=notebookInput.GetComponent<RectTransform>();var notebookUv=roomStage.Eye.WorldToViewportPoint(notebook.GetComponent<Renderer>().bounds.center);
            var notebookPoint=notebookRect.TransformPoint(new Vector3(notebookRect.rect.xMin+notebookUv.x*notebookRect.rect.width,notebookRect.rect.yMin+notebookUv.y*notebookRect.rect.height,0));
            var notebookPointer=new PointerEventData(UIEventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,notebookPoint),button=PointerEventData.InputButton.Left};var notebookHits=new List<RaycastResult>();UIEventSystem.current.RaycastAll(notebookPointer,notebookHits);
            if(!CaptureCheck(notebookInput.Pick(notebookPointer.position)==notebook&&notebookHits.Count>0&&notebookHits[0].gameObject==notebookInput.gameObject,"real bedroom pointer reaches the duty notebook"))yield break;
            ExecuteEvents.Execute(notebookInput.gameObject,notebookPointer,ExecuteEvents.pointerClickHandler);yield return null;
            if(!CaptureCheck(CaptureClick(CaptureNode("Choice: Пересчитать людей")),"physical room patrol control"))yield break;yield return new WaitForSecondsRealtime(.4f);CaptureBasementFrame(Path.Combine(dir,"patrol.png"));yield return new WaitForSecondsRealtime(.3f);ReturnToCorridor();
            ShowImageSettings();yield return new WaitForSecondsRealtime(.4f);CaptureBasementFrame(Path.Combine(dir,"camera_settings.png"));yield return new WaitForSecondsRealtime(.3f);ReturnToCorridor();
            Debug.Log("BASEMENT_PLAYER_OK: actual stairs both directions, physical generator, clockwise wrench and manual pressure, single bulb, occluded reserve, manual switch, depth darkness, room optics and patrol");RestoreCapturePreferences();Application.Quit(0);
        }
    }
}
